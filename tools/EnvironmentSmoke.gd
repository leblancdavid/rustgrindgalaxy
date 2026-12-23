extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	var board = current_scene.find_child("EnergyBoard",true,false) as MeshInstance3D
	assert(board != null and board.mesh is ArrayMesh)
	var bounds = board.mesh.get_aabb().size
	assert(bounds.x > bounds.z and bounds.z > bounds.y and bounds.y > 0)
	assert(board.get_node("BoardLight").light_energy > 0)
	var clock = board.material_override.get_shader_parameter("clock")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	assert(tiles.size() == 40)
	assert(current_scene.find_child("StairAscent",true,false) != null)
	assert(current_scene.find_child("StairDescent",true,false) != null)
	var rig = current_scene.find_child("MissionLighting",true,false)
	var lights = rig.find_children("*","OmniLight3D",false,false)
	assert(lights.size() == 8)
	var sun = rig.get_node("PlanetSun")
	var sun_angle = sun.rotation
	var energies = []
	for layer in ["MiddleDistance","HighCrossings","NearRidge","ForegroundFringe","LocalTraffic","CatwalkColumns","FoundationRelief","PlatformLip","BayFrames"]:
		assert(current_scene.find_child(layer,true,false) != null)
	var props = current_scene.find_child("DeckEdgeProps",true,false).multimesh
	assert(props.instance_count > 0)
	# The headless renderer doesn't retain per-instance transforms.
	if DisplayServer.get_name() != "headless":
		var front := false
		var rear := false
		for i in props.instance_count:
			var z = props.get_instance_transform(i).origin.z
			front = front or z > 12
			rear = rear or z < -12
		assert(front and rear)
	for zone in 10:
		for offset in range(4):
			var tile = tiles[zone*4+offset]
			rider.ResetTransientState()
			rider.position = tile.position + Vector2(570, tile.GetGroundYAt(570)-20)
			rider.velocity = Vector2.ZERO
			await frames(12)
			assert(board.material_override.get_shader_parameter("clock") > clock)
			clock = board.material_override.get_shader_parameter("clock")
			assert(current_scene.SegmentIndex == zone*4+offset)
			assert(sun.shadow_enabled and sun.rotation == sun_angle)
			assert(lights.any(func(l): return l.visible and l.light_energy > 0 and not l.shadow_enabled))
			if offset == 0: energies.append(sun.light_energy)
			if offset == 0 and zone in [0,7] and DisplayServer.get_name() != "headless":
				paused = true
				for light in lights: light.light_cull_mask = 0
				await capture("ambient-%02d" % zone)
				for light in lights: light.light_cull_mask = 0xfffff
			await capture("environment-%02d-%d" % [zone,offset])
			paused = false
	assert(energies[4] > energies[7]) # Desert versus caves on the same planet.
	for direction in ["StairDescent","StairAscent"]:
		var index = current_scene.find_child(direction,true,false).get_meta("tile_index")
		var tile = tiles[index]
		rider.ResetTransientState()
		rider.position = tile.position + Vector2(350,tile.GetGroundYAt(350)-20)
		rider.velocity = Vector2.ZERO
		await frames(18)
		Input.action_press("ui_right")
		var air = 0
		for tick in 360:
			await physics_frame
			if not rider.is_on_floor(): air += 1
			if rider.position.x > tile.position.x+900: break
		Input.action_release("ui_right")
		print("Slope ",index," end X ",rider.position.x-tile.position.x," airborne frames ",air)
		assert(rider.position.x > tile.position.x+900 and air == 0)
	fixtures.queue_free()
	await finish("ENVIRONMENT SMOKE PASSED")
