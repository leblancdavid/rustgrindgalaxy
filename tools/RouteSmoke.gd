extends "res://tools/MissionSmoke.gd"

func hold(action, down):
	if down != Input.is_action_pressed(action):
		if down: Input.action_press(action)
		else: Input.action_release(action)

func ride(player, gaps, grind_only := false):
	var charge = false
	var grind = grind_only
	for gap in gaps:
		var distance = gap.x-player.position.x
		if distance > 12 and distance < 260 and player.is_on_floor():
			charge = true
		if gap.y-gap.x > 400 and distance < 100 and player.position.x < gap.y+50:
			grind = true
	hold("ride_jump",charge)
	hold("grind",grind)
	hold("ui_right",not player.IsGrinding or player.GrindBalance < -.04)
	hold("ui_left",player.IsGrinding and player.GrindBalance > .04)

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.CheckRoutes())
	for choice in [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 1]:
		change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
		await scene_changed
		await open_bridge()
		current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
		var goal = current_scene.get_node(MENU+"Actions/Goal")
		goal.select(choice)
		goal.item_selected.emit(choice)
		current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
		await scene_changed
		await frames(8)
		var world = current_scene
		var level = world.get_node("LevelRoot/TileLevelIndustrial")
		var gate = level.get_node("ExtractionZone")
		var player = world.get_node("Player")
		assert(fixtures.CheckDeck(world))
		assert(gate.monitoring == (choice < 2))
		var data = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
		if choice == 0 and "--ride" in OS.get_cmdline_user_args():
			player.GodMode = true
			var gaps = fixtures.Gaps(world)
			var start = Engine.get_physics_frames()
			while not world.IsMissionComplete():
				ride(player,gaps)
				await physics_frame
				if Engine.get_physics_frames()-start > 36000:
					push_error("Ride stalled at "+str(player.position)+" "+world.ProgressText())
					quit(1)
					return
			Input.action_release("ui_right")
			print("Ride: ",(Engine.get_physics_frames()-start)/60.0," seconds; gaps: ",gaps.size()," ",world.ProgressText())
			break
		if choice == 0:
			var seam = fixtures.RailSeam(world)
			for direction in [1,-1]:
				player.ResetTransientState()
				player.position = seam + Vector2(-60*direction,-13)
				player.velocity = Vector2(220*direction,40)
				Input.action_press("grind")
				await frames(6)
				for step in 22:
					assert(player.IsGrinding)
					var x = player.position.x
					await physics_frame
					var movement = (player.position.x-x)*direction
					assert(abs(movement-abs(player.velocity.x)/60.0) < .05)
				assert((player.position.x-seam.x)*direction > 0)
				Input.action_release("grind")
				await frames(2)
			player.ResetTransientState()
			player.position = Vector2(100,100)
			player.velocity = Vector2.ZERO
			await frames(24)
			print("Rail seam crossed in both directions")
		if choice == 1:
			await tap(KEY_I)
			var remaining = world.Remaining
			await frames()
			assert(world.Remaining == remaining)
			await tap(KEY_I)
			if data.CompletedMissionCount > 4:
				world._process(600.0)
				await frames()
				assert(world.TimedOut and not world.CanExtract())
				await accept()
				assert(current_scene.name == "MissionResults")
				break
		if choice in [2,6,8,10]:
			for enemy in level.get_node("SpawnedActors").get_children():
				if enemy.has_method("TakeDamage") and enemy.name != "Guardian":
					enemy.TakeDamage(999, player)
					if world.Defeated >= 6+2*world.GetMissionDifficulty(): break
			assert(world.Defeated == 6+2*world.GetMissionDifficulty())
			if choice in [6,10]: assert(not world.CanExtract())
		if choice in [3,4,9,10]:
			var boss = level.get_node("SpawnedActors/Guardian")
			player.position = gate.position - Vector2(660,0)
			await frames(24)
			assert(boss.can_process() and boss.IsWarden == (choice == 4))
			boss.TakeDamage(int(boss.MaxHealth * .6), player)
			await frames(85)
			assert(not gate.monitoring)
			await capture("guardian-"+str(choice))
			boss.TakeDamage(999,player)
		if choice in [5,6,7,9]:
			assert(not world.CanExtract())
			world.CollectMineral(0,world.MissionMaterialTarget)
		await frames()
		assert(gate.monitoring)
		player.position = gate.position + Vector2(0,12)
		player.velocity = Vector2.ZERO
		await frames()
		assert(world.IsMissionComplete())
		var result = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
		assert(result.Scrap > data.Scrap)
		print("Completed scenario ",choice)
	fixtures.queue_free()
	await finish("ROUTE SMOKE PASSED")
