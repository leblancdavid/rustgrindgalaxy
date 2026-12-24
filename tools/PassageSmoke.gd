extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PreparePassages(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	assert(fixtures.CheckDeck(current_scene))
	var rider = current_scene.get_node("Player")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	# Try the upper path before riding the same hatch into the cache.
	rider.position = tiles[5].position + Vector2(70,160)
	await frames(10)
	Input.action_press("ui_right")
	Input.action_press("ride_jump")
	for tick in 120:
		await physics_frame
		if rider.position.x-tiles[5].position.x>=292: break
	Input.action_release("ride_jump")
	# Holding right in the air can trigger a slide and remount before the exit.
	for tick in 240:
		await physics_frame
		if rider.position.x-tiles[5].position.x>740: break
	assert(rider.position.x-tiles[5].position.x>740 and rider.position.y-tiles[5].position.y<170, str(rider.position-tiles[5].position))
	assert(tiles[5].Travel == 0)
	Input.action_release("ui_right")
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = tiles[1].position + Vector2(80,160)
	await frames(10)
	Input.action_press("ui_right")
	for index in range(1,6):
		var tile = tiles[index]
		var seen = false
		for tick in 600:
			await physics_frame
			var p = rider.position-tile.position
			if not seen and [false,p.y>300,tile.Travel>.4,abs(rider.rotation)>3,p.x>690,p.y>330][index]:
				seen = true
				await capture("passage-"+str(index))
			if p.x>1230: break
		print("Passage ",index," exit ",rider.position-tile.position," activated ",seen)
		assert(seen and rider.position.x-tile.position.x>1230)
		assert(abs(rider.position.y-tile.position.y-tile.GetGroundYAt(1240))<12)
	Input.action_release("ui_right")
	fixtures.queue_free()
	await finish("PASSAGE SMOKE PASSED")
