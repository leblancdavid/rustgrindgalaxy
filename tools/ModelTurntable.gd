extends "res://tools/MissionSmoke.gd"

# Freeze one pose of the actual mission rigs, then inspect every side under
# the same light. Keep the original instances so paint, poses and optics match.
var view
var actors
var stage = Node3D.new()

func spawn(source, x := 0):
	source.position = Vector2(x,-2000)
	source.process_mode = Node.PROCESS_MODE_DISABLED
	var index = view.get_child_count()
	actors.add_child(source)
	return view.get_child(index)

func check_prints(torso, raider):
	if DisplayServer.get_name() == "headless": return
	# Shared ink stays on the material; the selection belongs to each shell.
	var prints
	for model in [torso,raider]:
		var layers = []
		for part in model.find_children("*","MeshInstance3D",true,false):
			var mat = part.material_override
			if not mat is ShaderMaterial: continue
			var sheet = mat.get_shader_parameter("armor_prints")
			if not sheet: continue
			if not prints:
				prints = sheet
				assert(prints.get_width() == 256 and prints.get_height() == 256)
				assert(prints.get_layers() == 12 and prints.has_mipmaps())
			assert(sheet == prints)
			var panel = part.get_instance_shader_parameter("panel_print")
			if panel is Vector3:
				for channel in [panel.x,panel.y,panel.z]:
					assert(channel >= 0 and channel <= prints.get_layers())
					if channel > 0: layers.append(int(channel))
		# Crown, chest, shoulder, vent, pack; raider crest and fist.
		for layer in ([1,2,3,4,11] if model == torso else [5,6]):
			assert(layer in layers, "Missing armor marking %d on %s" % [layer,model.name])

func sheet(label, models, columns, spacing):
	var camera = root.get_camera_3d()
	var rows = ceili(float(models.size())/columns)
	# The gallery crops use a fixed cell pitch at every depth.
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = spacing*maxf(rows,columns*9./16.)
	camera.global_position = stage.global_position+camera.global_basis.z*500
	var stands = []
	for i in models.size():
		var model = models[i]
		# Rotate about the middle of the model. Mission origins can be at
		# the feet, on a weapon joint or in front of the gate's track.
		var stand = Node3D.new()
		stage.add_child(stand)
		stands.append(stand)
		stand.position = Vector3(i%columns-(columns-1)*.5,(rows-1)*.5-floori(float(i)/columns),0)*spacing
		model.reparent(stand,false)
		# Keep the rider's stance relative to the board, including the turn
		# between the chest and helmet. Reset other actors' world facing.
		if model.name == "Torso": model.position = Vector3.DOWN*3
		else: model.transform = Transform3D.IDENTITY
		if model.has_node("Gauntlet"): model.position.y -= 16
		if model.name == "Checkpoint": model.position.y -= 12
		if model.name == "ExtractionGate": model.position = Vector3(0,-20,6)
		if model.has_node("Barrel"): model.position.y -= 6
		for part in model.find_children("*","GeometryInstance3D",true,false):
			if part.top_level or part.name in ["BurstLens","Halo"]: part.hide()
	for angle in range(0,360,45):
		for stand in stands:
			stand.basis = Basis(Vector3.UP,-deg_to_rad(angle))
		await capture("turn-%s-%d"%[label,angle])
	for pitch in [50,-75]:
		for stand in stands:
			stand.basis = Basis(Vector3.RIGHT,deg_to_rad(pitch))*Basis(Vector3.UP,-PI/4)
		await capture("turn-%s-%s"%[label,"top" if pitch>0 else "base"])
	for stand in stands: stand.hide()

func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	root.add_child(route)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	view = root.get_camera_3d().get_parent()
	actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var torso = view.get_node("Rider/Torso")
	var rear = torso.get_node("RearArm").position
	var lead = torso.get_node("LeadArm").position
	assert(rear.z > 0 and rear.is_equal_approx(Vector3(lead.x,lead.y,-lead.z)), "Uneven shoulder mounts")
	assert(torso.basis.x.z > .15 and torso.basis.x.x > .7, "Rider's chest should turn slightly toward the camera")
	var rigs = [torso,spawn(RAIDER.instantiate())]
	for kind in ["Drone","CombatDrone","BombBot"]:
		rigs.append(spawn(load("res://scenes/enemies/"+kind+".tscn").instantiate()))
	for sector in 6:
		var boss = load("res://scenes/enemies/CombatDrone.tscn").instantiate()
		boss.ConfigureBoss(true,1,sector)
		rigs.append(spawn(boss))
	var cargo = []
	for variant in 3:
		for kind in 3:
			var prop = load("res://scripts/world/LootProp.cs").new()
			prop.Initialize(kind,30,24,3,3,5)
			prop.SetMinerals(2*variant,2*variant+1)
			cargo.append(spawn(prop,variant).get_node("Intact"))
	var gear = load("res://scripts/world/LootPickup.cs").new()
	gear.PickupType = 1
	cargo.append(spawn(gear))
	cargo.append(spawn(load("res://scenes/world/MineralPickup.tscn").instantiate()))
	cargo.append(spawn(load("res://scenes/world/ShockHazard.tscn").instantiate()))
	var vent = load("res://scripts/world/Prop.cs").new()
	vent.PropWidth = 40
	vent.PropHeight = 32
	vent.IsLighting = true
	var signals = [view.get_node("ExtractionGate"),view.get_node("Checkpoint"),spawn(vent)]
	for kind in ["BoostPad","LaunchPad","GrindBoost"]:
		signals.append(spawn(load("res://scripts/world/"+kind+".cs").new()))
	await frames(3)
	paused = true
	check_prints(torso,rigs[1])
	# Disabled enemies outside the camera's pose range skip their aim update.
	for rig in rigs:
		if rig.has_node("Port"):
			assert(rig.get_node("Port").position.x < -10 and rig.get_node("Starboard").position.x > 10,
				"Unposed weapon pods on " + str(rig.name))
	for layer in current_scene.find_children("*","CanvasLayer",true,false): layer.hide()
	current_scene.add_child(stage)
	stage.position.y = 5000
	var fixtures = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(fixtures)
	var bodies = {}
	for i in fixtures.Prepare():
		var body = fixtures.BodyName(i)
		if bodies.has(body): continue
		var index = view.get_child_count()
		fixtures.Spawn(i,current_scene.get_node("Player"),actors)
		var shell = view.get_child(index).get_node("Shell")
		var optic = shell.get_node("Sensor/Optic")
		var bounds = optic.transform*optic.get_aabb()
		assert(bounds.position.z < -10.0 and bounds.end.z > 10.0, "Missing lens on " + str(body))
		bodies[body] = shell
	assert(bodies.size() == 19)
	if "--closeup" in OS.get_cmdline_user_args():
		# Give the helmet, moving fittings and curved paint enough pixels to
		# inspect under the mission lights without changing their materials.
		await sheet("armor",[torso,rigs[1]],2,54)
		await sheet("guns",[rigs[3],bodies.Cannon],2,56)
		await sheet("shells",[bodies.Beast,bodies.Beetle],2,54)
	else:
		await sheet("mobs",bodies.values(),5,62)
		await sheet("crew",rigs,4,92)
		await sheet("cargo",cargo,4,54)
		await sheet("signals",signals,3,114)
	paused = false
	await finish("MODEL TURNTABLE PASSED")
