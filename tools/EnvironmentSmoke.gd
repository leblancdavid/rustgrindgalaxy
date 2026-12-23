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
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	assert(tiles.size() == 40)
	assert(current_scene.find_child("StairAscent",true,false) != null)
	assert(current_scene.find_child("StairDescent",true,false) != null)
	for layer in ["MiddleDistance","HighCrossings","NearRidge","ForegroundFringe","LocalTraffic","CatwalkColumns","FoundationRelief","PlatformLip","BayFrames"]:
		assert(current_scene.find_child(layer,true,false) != null)
	for zone in 10:
		for offset in range(4):
			var tile = tiles[zone*4+offset]
			rider.ResetTransientState()
			rider.position = tile.position + Vector2(570, tile.GetGroundYAt(570)-20)
			rider.velocity = Vector2.ZERO
			await frames(12)
			assert(current_scene.SegmentIndex == zone*4+offset)
			await capture("environment-%02d-%d" % [zone,offset])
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
