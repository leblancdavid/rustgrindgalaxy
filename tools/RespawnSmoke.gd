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
	player.TakeDamage(999)
	assert(player.IsDead)
	await accept()
	assert(player.IsDead)
	await frames(60)
	assert(current_scene == world and not player.IsDead)
	assert(is_equal_approx(player.position.x, start.x))
	assert(world.GetTotalCollectedMinerals() == 0 and world.ScrapCollected == 0)
	await frames(60)

	var generator = world.get_node("LevelRoot/TileLevelIndustrial/TileGenerator")
	var beacons = get_nodes_in_group("route_beacons")
	assert(generator.BeaconInterval == 6)
	assert(beacons.size() == floori((generator.GeneratedTileCount - 1) / 6.0))
	var beacon = beacons[0]
	player.global_position = beacon.global_position + Vector2(100, -100)
	await frames(2)
	assert(beacon.Activated)
	world.MissionMaterialTarget = 4
	assert(not world.CanExtract())
	world.CollectMineral(0, 3)
	world.CollectMineral(1, 1)
	world.CollectScrap(5)
	assert(world.CanExtract())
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
	await finish("Respawn smoke passed")
