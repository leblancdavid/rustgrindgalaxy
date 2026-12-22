extends "res://tools/RouteSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(10)
	var player = current_scene.get_node("Player")
	var gaps = fixtures.Gaps(current_scene)
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
	var tested = {}
	for tile in tiles:
		if not tile.has_method("GetGroundYAt") or tile.CrossingHint == "" or tested.has(tile.CrossingHint): continue
		tested[tile.CrossingHint] = true
		player.ResetTransientState()
		player.position = tile.position+Vector2(60,154)
		player.velocity = Vector2.ZERO
		player.GravityScale = 1.05
		await frames(16)
		if tested.size() == 1:
			Input.action_press("ui_right")
			var fell = false
			for frame in 300:
				await physics_frame
				if player.position.y > tile.position.y+300: fell = true
				if fell and player.position.x < tile.position.x+100: break
			Input.action_release("ui_right")
			assert(fell and player.position.x < tile.position.x+160 and player.position.x >= tile.position.x)
			await frames(24)
			# Also check the alternate crossing from ground level without jumping.
			var caught = false
			for frame in 340:
				ride(player,[],true)
				await physics_frame
				caught = caught or player.IsGrinding
				if player.position.x > tile.position.x+1050: break
			assert(caught and player.position.x > tile.position.x+1050)
			for action in ["ui_left","ui_right","grind"]: hold(action,false)
			player.ResetTransientState()
			player.position = tile.position+Vector2(60,154)
			player.velocity = Vector2.ZERO
			await frames(24)
		var ground = false
		var rail = false
		var shot = false
		for i in 440:
			ride(player,gaps)
			await physics_frame
			rail = rail or player.IsGrinding
			var x = player.position.x-tile.position.x
			if x > 245 and not shot:
				shot = true
				await capture("crossing-"+str(tested.size()))
			if x > 1150 and player.is_on_floor():
				ground = true
				break
		for action in ["ui_left","ui_right","grind","ride_jump"]: hold(action,false)
		print(tile.CrossingHint," reached ",player.position.x-tile.position.x," grind ",rail)
		assert(ground and (tested.size() != 4 or rail))
	assert(tested.size() == 5)
	fixtures.queue_free()
	await finish("CROSSING SMOKE PASSED")
