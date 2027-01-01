extends "res://tools/MissionSmoke.gd"

func run():
	var record = "--motion" in OS.get_cmdline_user_args() and DisplayServer.get_name()!="headless"
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	var goal = current_scene.get_node(MENU + "Actions/Goal")
	goal.select(5)
	goal.item_selected.emit(5)
	await frames()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	var world = current_scene
	var player = world.get_node("Player")
	var start = player.position
	# Random containers can break under either landing at the start. Keep
	# their delayed drops out of the controlled cargo-loss test.
	for prop in get_nodes_in_group("breakables"):
		if prop.has_method("CollectAndShatter") and absf(prop.global_position.x-start.x)<128:
			prop.queue_free()
	await frames(15)
	# Stay outside the first crystal's attraction radius at x=240.
	player.position.x += 30
	# Die with an existing scorch while its texture would still be visible.
	var suit = root.get_camera_3d().get_parent().get_node("Rider")
	var armor = suit.find_children("*","MeshInstance3D",true,false)
	var marked = func(part):
		var wear = part.get_instance_shader_parameter("impact_state")
		return wear!=null and wear.x>0
	player.ReceiveHit(1,null,false,false,true)
	await frames(ceili(player.RecoveryProtection*60)+2)
	assert(armor.any(marked))
	player.ReceiveHit(999,null,true,false,false)
	assert(player.IsDead)
	await frames(3)
	assert(world.get_node("Hud/Notice").text.contains("Projectile"))
	assert(world.get_node("Hud/Objective").accessibility_description.contains("Last wreck"))
	await accept()
	assert(player.IsDead)
	await frames(60)
	assert(current_scene == world and not player.IsDead)
	assert(is_equal_approx(player.position.x, start.x))
	assert(not armor.any(marked))
	assert(world.GetTotalCollectedMinerals() == 0 and world.ScrapCollected == 0)
	await frames(60)

	var generator = world.get_node("LevelRoot/TileLevelIndustrial/TileGenerator")
	var beacons = get_nodes_in_group("route_beacons")
	assert(generator.BeaconInterval == 6)
	var extra = generator.get_children().filter(func(t): return "IsRailCourse" in t and t.IsRailCourse and (roundi(t.position.x/1280)+1)%6!=0)
	assert(beacons.size() == floori((generator.GeneratedTileCount - 1) / 6.0)+extra.size())
	var beacon = beacons[0]
	var view = root.get_camera_3d().get_parent()
	var gate = view.get_node("ExtractionGate")
	var post = view.get_node("Checkpoint")
	var beam = post.get_node("On/Beam")
	assert(post.get_node("Off").visible)
	var actors = world.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 106
	# Clip the foreground ledges out of this inspection lens.
	camera.near = 450
	camera.rotation_degrees.x = -13
	world.add_child(camera)
	camera.current = true
	for layer in world.find_children("*","CanvasLayer",true,false):
		layer.visible = false
	var trap = load("res://scenes/world/ShockHazard.tscn").instantiate()
	var devices = [RAIDER.instantiate(), load("res://scenes/enemies/Drone.tscn").instantiate(),
		trap, load("res://scripts/world/LootPickup.cs").new(), load("res://scenes/world/MineralPickup.tscn").instantiate()]
	devices[3].PickupType = 1
	var models = []
	for i in devices.size():
		var index = view.get_child_count()
		devices[i].process_mode = Node.PROCESS_MODE_DISABLED
		actors.add_child(devices[i])
		devices[i].global_position = Vector2([-71,-28,17,48,74][i],-5000-[0,22,5,12,12][i])
		models.append(view.get_child(index))
	await frames(3)
	assert(models[2].get_node("On").visible and models[3].name == "ScrapGear")
	camera.position = Vector3(0,5016,0)+camera.basis.z*500
	await capture("patrol")
	trap.Suppressed = 2
	await frames(3)
	assert(models[2].get_node("Off").visible and not models[2].get_node("On").visible)
	var rack = models[2].get_node("Insulators")
	assert(rack.position.y<0 and rack.position.y>-5.3)
	await frames(17)
	assert(is_equal_approx(rack.position.y,-5.3))
	await capture("suppressed")
	var options = load("res://tools/MobFixtures.cs").new()
	world.add_child(options)
	options.SetVisualOptions(true)
	trap.Suppressed = 0
	await frames(2)
	assert(models[2].get_node("On").visible and is_zero_approx(rack.position.y))
	trap.Suppressed = 2
	var rotor = models[1].get_node("PortRotor")
	var angle = rotor.rotation
	await frames(5)
	assert(models[2].get_node("Off").visible and is_equal_approx(rack.position.y,-5.3))
	assert(rotor.rotation == angle and models[3].rotation == Vector3.ZERO)
	options.SetVisualOptions(false)
	await frames(3)
	assert(rotor.rotation != angle)
	# Reversing the mechanism mid-stroke must not delay the live warning.
	trap.Suppressed = 0
	await frames(8)
	var half = rack.position.y
	assert(models[2].get_node("On").visible and half<0 and half>-5.3)
	trap.Suppressed = 2
	await frames(2)
	assert(models[2].get_node("Off").visible and rack.position.y<half and rack.position.y>-5.3)
	await frames(8)
	if record:
		camera.size = 24
		camera.position = models[2].position+camera.basis.z*500
		for tick in 60:
			if tick==6: trap.Suppressed = 0
			if tick==34: trap.Suppressed = 2
			if tick%2==0: await motion_frame("signal",1,tick)
			await physics_frame
		camera.size = 106
		camera.position = Vector3(0,5016,0)+camera.basis.z*500
	for device in devices:
		device.queue_free()
	for i in 3:
		var kind = ["BoostPad", "LaunchPad", "GrindBoost"][i]
		var pad = load("res://scripts/world/%s.cs" % kind).new()
		pad.position = Vector2(61*(i-1),-5016)
		var index = view.get_child_count()
		actors.add_child(pad)
		var body = view.get_child(index).get_child(0)
		assert(is_equal_approx(body.scale.x,pad.PadWidth))
		assert(is_equal_approx(body.scale.y,pad.PadHeight))
		assert(body.get_parent().get_node("PadHardware").multimesh.instance_count > 0)
	await frames(2)
	await capture("pads")
	camera.position = post.position+Vector3.UP*32+camera.basis.z*500
	# Move into the checkpoint's lighting and weather before the close-up.
	player.global_position = beacon.global_position + Vector2(-10,-140)
	await frames(3)
	assert(not beacon.Activated and post.get_node("Off").visible)
	assert(not beam.is_visible_in_tree())
	var fin = post.get_node("PortFin")
	var folded = fin.rotation.z
	await capture("checkpoint-idle")
	# The first Crystal Run pickup is 130 px beyond the beacon. Coast only
	# a short distance so it stays outside the kit's attraction radius.
	player.global_position = beacon.global_position + Vector2(4,-30)
	player.velocity = Vector2(48,0)
	await frames(4)
	assert(beacon.Activated)
	assert(post.get_node("On").visible)
	check_beam(beacon,beam,camera)
	assert(beam.get_instance_shader_parameter("age")<.12 and fin.rotation.z<folded)
	camera.current = false
	await frames(6)
	await capture("beacon-firing")
	await frames(13)
	check_beam(beacon,beam,root.get_camera_3d())
	assert(is_equal_approx(fin.rotation.z,.79))
	await capture("beacon-sky")
	await check_sky(root.get_camera_3d(),beam)
	options.SetFeedback(true,false)
	await frames(3)
	check_beam(beacon,beam,root.get_camera_3d())
	assert(beam.get_instance_shader_parameter("steady") and not beam.get_instance_shader_parameter("dim"))
	assert(beam.get_instance_shader_parameter("age")==1.)
	await check_sky(root.get_camera_3d(),beam)
	options.SetFeedback(false,true)
	await frames(3)
	assert(not beam.get_instance_shader_parameter("steady") and beam.get_instance_shader_parameter("dim"))
	await check_sky(root.get_camera_3d(),beam)
	options.SetVisualOptions(false)
	# Frame both the saved marker and the passing rider in the close-up.
	camera.position.x = (post.position.x+player.global_position.x)*.5
	camera.current = true
	await capture("checkpoint-on")
	assert(world.GetTotalCollectedMinerals()==0 and world.ScrapCollected==0,world.EventStatus())
	# Bring the scenery to the gate for the close-up. Freeze the level and
	# rider during the cut so we keep the original checkpoint and cargo.
	var level = actors.get_parent()
	var level_mode = level.process_mode
	var rider_mode = player.process_mode
	level.process_mode = Node.PROCESS_MODE_DISABLED
	player.process_mode = Node.PROCESS_MODE_DISABLED
	player.velocity = Vector2.ZERO
	player.global_position = Vector2(gate.position.x-128,-gate.position.y-22)
	world.MissionMaterialTarget = 4
	assert(not world.CanExtract())
	camera.size = 120
	camera.position = gate.position+Vector3.UP*20+camera.basis.z*500
	await frames(2)
	assert(gate.get_node("Off").visible)
	await capture("gate-locked")
	if record:
		for tick in 12:
			if tick%2==0: await motion_frame("signal",2,tick)
			await physics_frame
	world.CollectMineral(0, 3)
	world.CollectMineral(1, 1)
	world.CollectScrap(5)
	assert(world.CanExtract())
	for tick in range(12,60 if record else 32):
		if record and tick%2==0: await motion_frame("signal",2,tick)
		await physics_frame
		if tick==13:
			assert(gate.get_node("On").visible and not gate.get_node("Off").visible)
			assert(gate.get_node("RightLock2").position.x>gate.get_node("RightLock0").position.x)
	assert(is_equal_approx(gate.get_node("LeftLock0").position.x,-12.5))
	await capture("gate-ready")
	camera.size = 106
	player.global_position = beacon.global_position+Vector2(4,-80)
	player.process_mode = rider_mode
	level.process_mode = level_mode
	camera.current = false
	assert(world.GetTotalCollectedMinerals() == 4 and world.ScrapCollected == 5)
	player.TakeDamage(999)
	assert(player.IsDead)
	# Sample the respawn itself before the next stretch of terrain can move Ren.
	for tick in 65:
		await physics_frame
		if not player.IsDead: break
	assert(not player.IsDead and player.CurrentHealth == player.MaxHealth and player.HullDamaged)
	assert(player.global_position.distance_to(beacon.global_position+Vector2.UP*30)<.01,str(player.global_position,beacon.global_position))
	assert(world.GetTotalCollectedMinerals() == 2 and world.ScrapCollected == 3)
	assert(world.CanExtract())
	assert(world.get_node("Hud/Objective").accessibility_description.contains("Last wreck"))
	player.position.x += 12
	await frames(2)
	assert(world.get_node("Hud/Objective").accessibility_description.is_empty())
	player.TakeDamage(999)
	assert(not player.IsDead)
	player.position.y += 2000
	await frames(4)
	assert(player.global_position.y < beacon.global_position.y)
	assert(world.GetTotalCollectedMinerals() == 2 and world.ScrapCollected == 3)
	camera.current = true
	camera.position = Vector3(0,5218,0)+camera.basis.z*500
	var props = []
	var salvage = []
	for i in 3:
		var prop = load("res://scripts/world/LootProp.cs").new()
		prop.Initialize(i,30,24,3,3,5)
		prop.SetMinerals(1,2)
		prop.position = Vector2(57*(i-1),-5200)
		var index = view.get_child_count()
		actors.add_child(prop)
		props.append(prop)
		salvage.append(view.get_child(index))
		var batch = salvage[i].get_node("Intact/"+("OreSplinters" if i == 2 else "SalvageHardware"))
		assert(batch.multimesh.instance_count >= 6 and batch.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_ON)
	await frames(3)
	await capture("salvage")
	for prop in props:
		prop.CollectAndShatter(player)
	await frames(11)
	for i in 3:
		assert(not salvage[i].get_node("Intact").visible)
		assert(salvage[i].get_child_count() == 1+[6,8,5][i])
	var splinters = salvage[2].get_node("Intact/OreSplinters")
	for i in 5:
		var fragment = salvage[2].get_child(i+1)
		assert(fragment.mesh == splinters.multimesh.mesh and fragment.material_override == splinters.material_override)
		if DisplayServer.get_name()!="headless":
			assert(fragment.get_instance_shader_parameter("raw_ore").w == (3 if i==2 else 2))
	# Leave room for the outer slats and the highest launched drops.
	camera.size = 128
	camera.position.y += 7
	await capture("fragments")
	options.SetVisualOptions(true)
	await frames(3)
	assert(not salvage[0].visible)
	options.SetVisualOptions(false)
	await frames(65)
	assert(not is_instance_valid(salvage[0]))
	camera.size = 146
	camera.position = Vector3(0,5407,0)+camera.basis.z*500
	# The three columns share the same X remainder, selecting the same
	# design in each row. Check the actual hull materials behind the seals.
	for row in 3:
		for i in 3:
			var prop = load("res://scripts/world/LootProp.cs").new()
			prop.Initialize(i,30,24,3,3,5)
			prop.SetMinerals(2*row,2*row+1)
			prop.position = Vector2(66*(i-1)+row,-5400+(row-1)*42)
			var index = view.get_child_count()
			actors.add_child(prop)
			var model = view.get_child(index).get_node("Intact")
			if i == 0:
				var mat = model.get_child(0).material_override
				assert(mat.get_shader_parameter("finish_layer") == [5,17,6][row]) # Carbon, canvas, copper.
			if i == 2:
				var batch = model.get_node("OreSplinters")
				var shards = batch.multimesh
				assert(shards.instance_count >= 15)
				assert(model.get_child(0).material_override.get_shader_parameter("finish_layer") == 32) # Rock fissures.
				assert(batch.material_override.get_shader_parameter("finish_layer") == 34) # Quartz.
				for j in 3:
					var shard = model.get_child(j+1)
					assert(shard.mesh == shards.mesh and shard.material_override == batch.material_override)
					if DisplayServer.get_name()!="headless":
						assert(shard.get_instance_shader_parameter("raw_ore").w == 2*row+(2 if j==2 else 1))
				if DisplayServer.get_name()!="headless":
					var types = {}
					for j in shards.instance_count: types[roundi(shards.get_instance_color(j).a*255)] = true
					assert(types.size()==2 and types.has(2*row+1) and types.has(2*row+2))
	await frames(3)
	await capture("salvage-types")
	await finish("Respawn smoke passed")
