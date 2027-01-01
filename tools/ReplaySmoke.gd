extends "res://tools/MissionSmoke.gd"

const SEED := "-8512345678123456789"

func layout():
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var result = [current_scene.get_node("Player").GravityScale, current_scene.GetMissionModifierSummary()]
	for tile in level.get_node("TileGenerator").get_children():
		if tile.has_method("GetGroundYAt"):
			result.append([tile.position, tile.Zone, tile.CrossingHint, tile.GetGroundYAt(600)])
			for rail in tile.get_children():
				if "IsSticky" in rail:
					result.append([rail.global_position, rail.MineralId, rail.IsWorn])
	for actor in level.get_node("SpawnedActors").get_children():
		result.append([actor.scene_file_path, actor.position])
	return result

func optional_rails():
	return get_nodes_in_group("grind_rails").filter(func(r):
		return r.MineralId>=0 and r.CourseLine == 0 and not r.PrevRail).map(func(r): return [r.global_position,r.MineralId])

func run():
	var state = root.get_node("GameState")
	assert(state.PrepareReplay(false, SEED, false))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	var original = layout()
	var variants = optional_rails()
	assert(not variants.is_empty())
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
	var flip = ride.Tricks["1"]
	assert(flip.Name == "Kickflip" and flip.Level == 1 and flip.Seconds == 0.5)
	assert(flip.Sockets.OnComplete == "ice_lance" and flip.Completed == 1 and flip.Attempts == 1)
	assert(state.PrepareReplay(true, "", true))
	reload_current_scene()
	await scene_changed
	assert(layout() == original)
	await frames(12)
	# Test delayed hits on separate targets. Neither should touch the board.
	var fixture = load("res://tools/TrickFixtures.cs").new()
	rider = current_scene.get_node("Player")
	fixture.EquipGuard(rider,"gravity_well","backdraft",false)
	fixture.free()
	rider.GravityScale = .001
	rider.position = Vector2(100,-220)
	rider.velocity = Vector2.ZERO
	await frames(3)
	target = dummy(rider,Vector2(95,0),500)
	Input.action_press("trick_grab")
	await frames(64)
	var close = dummy(rider,Vector2(-60,0),500)
	rider.ReceiveHit(1,close,true,false,false)
	await frames(3)
	assert(rider.IsGrabbing and close.CurrentHealth < 500)
	Input.action_release("trick_grab")
	await frames(15)
	var well_damage = 500-target.CurrentHealth
	var guard_damage = 500-close.CurrentHealth
	# Keys 1 and 3 share Kickflip. Only the second binding is interrupted.
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	await frames(32)
	# Keep the second gravity well clear of the delayed-damage targets.
	target.position.x += 1000
	close.position.x += 1000
	fixture = load("res://tools/TrickFixtures.cs").new()
	for grab in [true,false]:
		fixture.RebindFirst(rider,grab)
		Input.action_press("trick_flip")
		await frames(16 if grab else 3)
		Input.action_release("trick_flip")
		await frames(35)
	fixture.free()
	Input.action_press("trick_alt_flip")
	await frames(3)
	Input.action_release("trick_alt_flip")
	assert(rider.ActiveTrickKey == 3)
	rider.ReceiveHit(1,close,true,false,false)
	assert(not rider.IsFlipping)
	current_scene.TryCompleteMission()
	lines = FileAccess.get_file_as_string("user://smoke-rides.jsonl").strip_edges().split("\n")
	ride = JSON.parse_string(lines[-1]).Ride
	assert(well_damage > 0 and ride.Damage.gravity_well == well_damage and ride.Damage.backdraft == guard_damage)
	assert(not ride.Damage.has("periodic") and not ride.Damage.has("blast_furnace"))
	assert(ride.Attempts == 5 and ride.Completed == 4 and ride.Tricks["2"].Completed == 1)
	assert(ride.Tricks["2"].Holds == 1 and ride.Tricks["2"].HoldSeconds > .9 and ride.Tricks["2"].DuringAttacks == 0)
	assert(ride.Tricks["1"].Name == ride.Tricks["3"].Name and ride.Tricks["1"].Completed == 2)
	var swapped = ride.Tricks["1:"+ride.Tricks["2"].InstanceId]
	assert(swapped.Holds==1 and swapped.Key==1 and swapped.Completed==1 and ride.Tricks["1"].Holds==0)
	assert(ride.Tricks["3"].Attempts == 1 and ride.Tricks["3"].Completed == 0)
	assert(state.PrepareReplay(true, "42", true))
	reload_current_scene()
	await scene_changed
	assert(layout() != original)
	assert(optional_rails() != variants)
	await frames(12)
	# A contact channel checks distance every frame but strikes each target once.
	rider = current_scene.get_node("Player")
	fixture = load("res://tools/TrickFixtures.cs").new()
	fixture.EquipGuard(rider,"","static_discharge",false)
	fixture.free()
	rider.GravityScale = .001
	rider.position = Vector2(100,-220)
	rider.velocity = Vector2.ZERO
	await frames(3)
	target = dummy(rider,Vector2(28,0),500)
	close = dummy(rider,Vector2(-28,0),500)
	Input.action_press("trick_grab")
	await frames(24)
	var remaining = target.CurrentHealth + close.CurrentHealth
	assert(target.CurrentHealth < 500 and close.CurrentHealth < 500)
	await frames(30)
	Input.action_release("trick_grab")
	await frames(12)
	assert(target.CurrentHealth + close.CurrentHealth == remaining)
	current_scene.TryCompleteMission()
	lines = FileAccess.get_file_as_string("user://smoke-rides.jsonl").strip_edges().split("\n")
	ride = JSON.parse_string(lines[-1]).Ride
	assert(ride.Seed == "42" and ride.Tricks["2"].DuringAttacks == 2)
	assert(ride.Damage.static_discharge == 1000 - remaining)
	await finish("REPLAY SMOKE PASSED")
