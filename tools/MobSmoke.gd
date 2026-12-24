extends "res://tools/MissionSmoke.gd"

func run():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var player = current_scene.get_node("Player")
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var scene = "res://scenes/enemies/BiomeMob.tscn"
	assert(actors.get_children().any(func(n): return n.scene_file_path == scene))
	player.GodMode = true
	var fixtures = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(fixtures)
	var count = fixtures.Prepare()
	assert(count == 86)
	for i in count:
		var mob = fixtures.Spawn(i, player, actors)
		await frames(10)
		assert(fixtures.Warning(), mob.name)
		await frames(84)
		assert(fixtures.Resolved(), mob.name)
		mob.queue_free()
		await frames(2)
	var interrupt = fixtures.Spawn(0, player, actors)
	await frames(10)
	assert(fixtures.Warning())
	interrupt.TakeDamage(1, player)
	assert(not fixtures.Warning())
	await frames(18)
	assert(not fixtures.Resolved())
	interrupt.queue_free()
	var blade = fixtures.ThrowAtFloor(player, actors)
	var origin = blade.position
	await frames(6)
	assert(blade.position.y > origin.y)
	await frames(18)
	assert(is_instance_valid(blade) and blade.position.y < origin.y)
	assert(fixtures.CheckFormation(actors))
	await frames(4)
	await capture("packs")
	await finish("MOB SMOKE PASSED")
