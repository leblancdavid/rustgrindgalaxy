extends "res://tools/MissionSmoke.gd"

func run():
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
	await frames(15)
	player.position.x += 60
	# Die with an existing scorch while its texture would still be visible.
	var suit = root.get_camera_3d().get_parent().get_node("Rider")
	var armor = suit.find_children("*","MeshInstance3D",true,false)
	var marked = func(part):
		var wear = part.get_instance_shader_parameter("impact_state")
		return wear!=null and wear.x>0
	player.ReceiveHit(1,null,false,false,true)
	await frames(ceili(player.RecoveryProtection*60)+2)
	assert(armor.any(marked))
	player.TakeDamage(999)
	assert(player.IsDead)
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
	assert(beacons.size() == floori((generator.GeneratedTileCount - 1) / 6.0))
	var beacon = beacons[0]
	var view = root.get_camera_3d().get_parent()
	var gate = view.get_node("ExtractionGate")
	var post = view.get_node("Checkpoint")
	assert(post.get_node("Off").visible)
	var actors = world.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 106
	# This lens can be several segments away from the riding camera. Clip
	# the foreground ledges that follow the rider's elevation.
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
	await capture("suppressed")
	var options = load("res://tools/MobFixtures.cs").new()
	world.add_child(options)
	options.SetVisualOptions(true)
	await frames(2)
	var rotor = models[1].get_children().filter(func(n): return n.get_class() == "Node3D")[0]
	var angle = rotor.rotation
	await frames(5)
	assert(rotor.rotation == angle and models[3].rotation == Vector3.ZERO)
	options.SetVisualOptions(false)
	await frames(3)
	assert(rotor.rotation != angle)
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
	# Bring the parallax layers to the checkpoint before taking either
	# close-up. At spawn height a detached lens can see below the ridge.
	player.global_position = beacon.global_position + Vector2(-10,-140)
	await frames(3)
	assert(not beacon.Activated and post.get_node("Off").visible)
	await capture("checkpoint-idle")
	# Segment six can be a Crystal Run. Cross the beacon without pulling
	# the first event crystal (local x=170) into the fixed cargo sample.
	player.global_position = beacon.global_position + Vector2(10, -140)
	await frames(4)
	assert(beacon.Activated)
	assert(post.get_node("On").visible)
	await capture("checkpoint-on")
	world.MissionMaterialTarget = 4
	assert(not world.CanExtract())
	camera.position = gate.position+Vector3.UP*12+camera.basis.z*500
	await frames(2)
	assert(gate.get_node("Off").visible)
	await capture("gate-locked")
	world.CollectMineral(0, 3)
	world.CollectMineral(1, 1)
	world.CollectScrap(5)
	assert(world.CanExtract())
	await frames(2)
	assert(gate.get_node("On").visible and not gate.get_node("Off").visible)
	await capture("gate-ready")
	camera.current = false
	assert(world.GetTotalCollectedMinerals() == 4 and world.ScrapCollected == 5)
	player.TakeDamage(999)
	assert(player.IsDead)
	await frames(65)
	assert(player.CurrentHealth == player.MaxHealth and player.HullDamaged)
	assert(is_equal_approx(player.global_position.x, beacon.global_position.x))
	assert(world.GetTotalCollectedMinerals() == 2 and world.ScrapCollected == 3)
	assert(world.CanExtract())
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
	assert(salvage[2].get_child(1).mesh == salvage[2].get_node("Intact/OreSplinters").multimesh.mesh)
	await capture("fragments")
	options.SetVisualOptions(true)
	await frames(3)
	assert(not salvage[0].visible)
	options.SetVisualOptions(false)
	await frames(65)
	assert(not is_instance_valid(salvage[0]))
	camera.size = 126
	camera.position = Vector3(0,5400,0)+camera.basis.z*500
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
				assert(model.get_node("OreSplinters").multimesh.instance_count >= 15)
	await frames(3)
	await capture("salvage-types")
	await finish("Respawn smoke passed")
