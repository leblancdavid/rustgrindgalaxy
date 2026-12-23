extends "res://tools/RouteSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareCrossings(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	var player = current_scene.get_node("Player")
	assert(fixtures.CheckDeck(current_scene))
	var gaps = fixtures.Gaps(current_scene)
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
	var tested = {}
	for tile in tiles:
		if not tile.has_method("GetGroundYAt") or tile.CrossingHint == "" or tested.has(tile.CrossingHint): continue
		tested[tile.CrossingHint] = true
		var cable = tile.CrossingHint.begins_with("Long gap")
		if cable:
			var spans = tile.get_children().filter(func(r): return r.is_in_group("grind_rails") and r.Suspended)
			assert(spans.size() > 2)
			for span in spans:
				assert(is_equal_approx(span.get_node("Area2D/CollisionShape2D").shape.size.x, span.Width))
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
			if cable and x > 590 and x < 690:
				assert(player.IsGrinding and player.position.y-tile.position.y > 145)
			if x > 245 and not shot:
				shot = true
				await capture("crossing-"+str(tested.size()))
			if x > 1150 and player.is_on_floor():
				ground = true
				break
		for action in ["ui_left","ui_right","grind","ride_jump"]: hold(action,false)
		print(tile.CrossingHint," reached ",player.position.x-tile.position.x," grind ",rail)
		assert(ground and (not tile.CrossingHint.begins_with("Long gap") or rail))
	assert(tested.size() == 5)
	await check_seam(player, fixtures.RailSeam(current_scene))
	var worn = get_nodes_in_group("grind_rails").filter(func(r): return r.Suspended and r.IsWorn)
	assert(worn.size() == 10)
	player.ResetTransientState()
	player.position = worn[0].global_position + Vector2(0,-13)
	player.velocity = Vector2(220,40)
	for tick in 90:
		ride(player,[],true)
		await physics_frame
		if tick == 40: await capture("worn-rail")
		if worn[0].IsCollapsed: break
		assert(tick < 75)
		if tick > 5: assert(player.IsGrinding)
	assert(not player.IsGrinding and player.velocity.x > 0)
	assert(worn.all(func(r): return r.IsCollapsed and not r.is_in_group("grind_rails")))
	for action in ["ui_left","ui_right","grind"]: hold(action,false)
	await frames(245)
	assert(worn.all(func(r): return r.Strain == 0 and r.is_in_group("grind_rails")))
	player.ResetTransientState()
	player.position = worn[0].global_position + Vector2(0,-13)
	player.velocity = Vector2(220,40)
	hold("grind",true)
	await frames(6)
	assert(player.IsGrinding)
	hold("grind",false)
	print("Worn line collapsed and recovered")
	fixtures.queue_free()
	await finish("CROSSING SMOKE PASSED")
