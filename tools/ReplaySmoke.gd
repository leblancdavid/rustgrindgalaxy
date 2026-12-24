extends "res://tools/MissionSmoke.gd"

const SEED := "-8512345678123456789"

func layout():
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var result = [current_scene.get_node("Player").GravityScale, current_scene.GetMissionModifierSummary()]
	for tile in level.get_node("TileGenerator").get_children():
		if tile.has_method("GetGroundYAt"):
			result.append([tile.position, tile.Zone, tile.CrossingHint, tile.GetGroundYAt(600)])
	for actor in level.get_node("SpawnedActors").get_children():
		result.append([actor.scene_file_path, actor.position])
	return result

func run():
	var state = root.get_node("GameState")
	assert(state.PrepareReplay(false, SEED, false))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	var original = layout()
	await frames(40)
	var panel = current_scene.get_node("Hud/RideDebug")
	assert(panel.visible and panel.text.contains(SEED))
	await capture("diagnostics")
	await tap(KEY_F3)
	assert(not panel.visible)
	var rider = current_scene.get_node("Player")
	var target = dummy(rider, Vector2(75, 0), 100)
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	await frames(70)
	assert(target.CurrentHealth < 100)
	target.queue_free()
	await tap(KEY_I)
	await frames(15)
	await tap(KEY_I)
	current_scene.TryCompleteMission()
	assert(current_scene.IsMissionComplete())
	var lines = FileAccess.get_file_as_string("user://smoke-rides.jsonl").strip_edges().split("\n")
	var ride = JSON.parse_string(lines[-1]).Ride
	assert(ride.Seed == SEED and ride.Outcome == "extracted")
	assert(ride.Jumps == 1 and ride.Completed == 1 and ride.Attempts == 1 and ride.MenuSeconds > 0)
	assert(ride.CleanLandings == 1 and ride.PerfectLandings == 1 and ride.Damage.ice_lance > 0)
	assert(state.PrepareReplay(true, "", true))
	reload_current_scene()
	await scene_changed
	assert(layout() == original)
	await frames(12)
	current_scene.TryCompleteMission()
	assert(state.PrepareReplay(true, "42", true))
	reload_current_scene()
	await scene_changed
	assert(layout() != original)
	await frames(12)
	await finish("REPLAY SMOKE PASSED")
