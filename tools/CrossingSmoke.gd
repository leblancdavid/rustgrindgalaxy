extends "res://tools/RouteSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareCrossings(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	var player = current_scene.get_node("Player")
	var spawn_x = player.position.x
	assert(fixtures.CheckDeck(current_scene))
	var gaps = fixtures.Gaps(current_scene)
	var openings = 0
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
	var tested = {}
	for tile in tiles:
		if not tile.has_method("GetGroundYAt") or tile.CrossingHint == "" or tested.has(tile.CrossingHint): continue
		tested[tile.CrossingHint] = true
		# First crossing is a steel catwalk. The other four include two
		# unequal landings, a double gap and the long suspended span.
		if tested.size() > 1:
			for gap in gaps:
				if gap.x < tile.position.x or gap.x >= tile.position.x+1280: continue
				check_rock_gap(tile,gap)
				openings += 1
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
			# The first crossing precedes beacon six. A miss returns to spawn.
			assert(fell and abs(player.position.x-spawn_x) < 16)
			player.ResetTransientState()
			player.position = tile.position+Vector2(60,154)
			player.velocity = Vector2.ZERO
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
	assert(tested.size() == 5 and openings == 5)
	await check_seam(player, fixtures.RailSeam(current_scene))
	var worn = get_nodes_in_group("grind_rails").filter(func(r): return r.Suspended and r.IsWorn and r.global_position.x < 2560)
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
	var fragments = get_nodes_in_group("rail_fragments")
	assert(fragments.size() >= worn.size())
	for piece in fragments:
		assert(piece is RigidBody2D and is_equal_approx(piece.gravity_scale,player.GravityScale))
		piece.max_contacts_reported = 6
		piece.contact_monitor = true
	await frames(10)
	assert(fragments.any(func(p): return p.linear_velocity.y > 40))
	await frames(95)
	assert(fragments.any(func(p): return p.get_colliding_bodies().any(func(b): return b is StaticBody2D)))
	await frames(140)
	assert(get_nodes_in_group("rail_fragments").is_empty())
	assert(worn.all(func(r): return r.Strain == 0 and r.is_in_group("grind_rails")))
	player.ResetTransientState()
	player.position = worn[0].global_position + Vector2(0,-13)
	player.velocity = Vector2(220,40)
	hold("grind",true)
	await frames(6)
	assert(player.IsGrinding)
	hold("grind",false)
	print("Worn line collapsed and recovered")
	var decks = tiles.filter(func(t): return t.has_method("GetGroundYAt"))
	player.GodMode = true
	var gallery = decks.slice(-11,-1)
	assert(gallery.size() == 10)
	for index in gallery.size():
		var deck = gallery[index]
		var rails = deck.get_children().filter(func(r): return r.is_in_group("grind_rails"))
		assert(rails.size() >= 3)
		if index == 3: assert(rails.all(func(r): return r.IsWorn))
		if index == 6:
			rails = rails.slice(-3) # Upper route above the bowl
			assert(rails.all(func(r): return r.IsWorn))
		var first = rails[0]
		var target = rails[10] if first.Suspended else rails[1]
		var target_x = target.global_position.x-target.Width/2
		player.ResetTransientState()
		player.position = first.global_position + Vector2(-first.Width/2+12,-13)
		player.velocity = Vector2(220,40)
		hold("grind",true)
		await frames(7)
		assert(player.IsGrinding)
		await capture("grind-line-"+str(index))
		hold("ride_jump",true)
		# Descending shelves need a shorter hop; long vines need a later takeoff.
		var charge = [28,31,30,31,22,43,31,28,43,30][index]
		for step in charge:
			hold("ui_right",player.GrindBalance < -.04)
			hold("ui_left",player.GrindBalance > .04)
			await physics_frame
		hold("ride_jump",false)
		hold("ui_right",false)
		hold("ui_left",false)
		await frames(2)
		assert(not player.IsGrinding)
		for step in 90:
			await physics_frame
			if player.IsGrinding: break
		print("Line ",index," transfer x ",player.position.x-deck.position.x," grind ",player.IsGrinding)
		assert(player.IsGrinding and player.position.x >= target_x)
		if index in [5,8]: assert(player.position.y < deck.position.y+50)
		for action in ["ui_left","ui_right","grind"]: hold(action,false)
		player.ResetTransientState()
		player.position = deck.position + Vector2(42,148)
		player.velocity = Vector2.ZERO
		hold("ui_right",true)
		for step in 440:
			await physics_frame
			if player.position.x >= deck.position.x+1290: break
		assert(player.position.x >= deck.position.x+1290 and player.position.y < deck.position.y+400)
		hold("ui_right",false)
	print("Grind gallery: caught rails and rode lower decks in 10 biomes")
	fixtures.queue_free()
	await finish("CROSSING SMOKE PASSED")
