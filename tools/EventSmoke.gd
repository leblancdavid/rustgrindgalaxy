extends "res://tools/MissionSmoke.gd"

func launch():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(8)

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	await launch()
	var world = current_scene
	var rider = world.get_node("Player")
	var level = world.get_node("LevelRoot/TileLevelIndustrial")
	var tiles = level.get_node("TileGenerator").get_children().filter(func(t): return t.has_method("GetGroundYAt"))
	assert(tiles.size() == 12 and tiles[9].Event == 1)
	rider.position = tiles[9].position + Vector2(536,160)
	await frames(24)
	assert(world.EventStatus().begins_with("LOCKDOWN"))
	await capture("lockdown")
	await tap(KEY_I)
	var frozen = world.EventStatus()
	await frames(75)
	assert(world.EventStatus() == frozen)
	await tap(KEY_I)
	print("Resumed lockdown")
	Input.action_press("ui_right")
	await frames(140)
	assert(rider.position.x < tiles[9].position.x+910 and rider.position.x > tiles[9].position.x+820)
	print("Barrier stopped rider")
	await frames(390)
	Input.action_release("ui_right")
	assert(not rider.IsDead and world.EventStatus() == "" and world.ScrapCollected >= 4)
	assert(rider.position.x > tiles[9].position.x+910)
	rider.position = tiles[9].position + Vector2(560,160)
	await frames()
	assert(world.EventStatus() == "")
	print("Survived opening event")
	world.TryCompleteMission()
	await frames()
	await launch()
	world = current_scene
	rider = world.get_node("Player")
	rider.GodMode = true
	level = world.get_node("LevelRoot/TileLevelIndustrial")
	var checked = 0
	for tile in level.get_node("TileGenerator").get_children():
		if not tile.has_method("GetGroundYAt") or tile.Event == 0: continue
		checked += 1
		var before = world.ScrapCollected
		rider.ResetTransientState()
		rider.position = tile.position+Vector2(20,154)
		rider.velocity = Vector2.ZERO
		await frames(14)
		Input.action_press("ui_right")
		for i in 470:
			await physics_frame
			if i == 120: await capture("event-"+str(tile.Event))
			if tile.Event in [1,4] and world.EventStatus() != "":
				hold_wave(level,rider)
			if rider.position.x > tile.position.x+1190: break
		Input.action_release("ui_right")
		print("Event ",tile.Event," scrap delta ",world.ScrapCollected-before)
		assert(world.EventStatus() == "" and world.ScrapCollected > before)
		if tile.Event == 1:
			assert(world.ScrapCollected >= before + 5)
	assert(checked == 2)
	await finish("EVENT SMOKE PASSED")

func hold_wave(level,rider):
	for enemy in level.get_node("SpawnedActors").get_children():
		if enemy.has_method("TakeDamage") and abs(enemy.position.x-rider.position.x)<520:
			enemy.TakeDamage(9999,rider)
