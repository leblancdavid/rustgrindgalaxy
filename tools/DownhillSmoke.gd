extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	for zone in ["Hills", "Desert", "Mountain", "Jungle"]:
		assert(fixtures.PrepareSlope(root.get_node("GameState"),zone))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		await frames(8)
		assert(fixtures.CheckDeck(current_scene))
		assert(current_scene.find_child("HillsideProps",true,false) != null)
		var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
		var start = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.Downhill)[0]
		var approach = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.position.x == start.position.x-1280)[0]
		assert(approach.NaturalGround and current_scene.find_child("NaturalTrail",true,false) != null)
		assert(not approach.get_children().any(func(n): return n.is_in_group("grind_rails")))
		var rider = current_scene.get_node("Player")
		rider.GodMode = true
		rider.position = approach.position + Vector2(12,160)
		rider.velocity = Vector2.ZERO
		await frames(12)
		assert(rider.is_on_floor())
		Input.action_press("ui_right")
		var peak = 0.0
		var air = 0
		var shot = false
		for i in 1650:
			await physics_frame
			peak = max(peak,rider.velocity.x)
			if not rider.is_on_floor():
				if air < 4: print("Lost contact ",rider.position-start.position," v ",rider.velocity," snap ",rider.floor_snap_length," idx ",current_scene.SegmentIndex)
				air += 1
			if not shot and rider.position.x > start.position.x+1540:
				shot = true
				await capture(zone)
			if rider.position.x > start.position.x+3850: break
		Input.action_release("ui_right")
		print(zone," distance ",rider.position.x-start.position.x," peak ",peak," airborne frames ",air)
		assert(rider.position.x > start.position.x+3840 and peak > 290 and air == 0)
		root.get_node("GameState").FailActiveMission()
	fixtures.queue_free()
	await finish("DOWNHILL SMOKE PASSED")
