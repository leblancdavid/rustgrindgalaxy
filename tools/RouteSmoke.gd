extends "res://tools/MissionSmoke.gd"

func hold(action, down):
	if down != Input.is_action_pressed(action):
		if down: Input.action_press(action)
		else: Input.action_release(action)

func grind_lines():
	var generator = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator")
	return generator.get_children().filter(func(t): return t.has_method("GetGroundYAt") and t.Event == 6)

func grind_line(tile):
	var player = current_scene.get_node("Player")
	player.position = tile.position + Vector2(210,103)
	player.velocity = Vector2(260,40)
	Input.action_press("grind")
	for tick in 220:
		await physics_frame
		if current_scene.CanExtract() or player.position.x >= tile.position.x+1050: break
		hold("ui_left",player.GrindBalance > .04)
		hold("ui_right",player.GrindBalance < -.04)
	for action in ["grind","ui_left","ui_right"]: Input.action_release(action)
	player.ResetTransientState()

func freestyle(player):
	# Stay on the first flat deck. Gravity varies by destination, so wait
	# for touchdown before charging the next jump or reversing direction.
	player.GodMode = true
	for tick in 60:
		if player.is_on_floor(): break
		await physics_frame
	var target = 4+current_scene.GetMissionDifficulty()
	for attempt in ceili(target/2.0):
		assert(player.is_on_floor())
		var direction = 1 if player.position.x < 640 else -1
		var action = "ui_right" if direction==1 else "ui_left"
		hold(action,true)
		hold("ride_jump",true)
		for tick in 90:
			await physics_frame
			if player.JumpCharge>=.99 and player.velocity.x*direction>=180: break
		var start = player.position.x
		hold("ride_jump",false)
		await physics_frame
		hold(action,false)
		assert(player.velocity.y<0)
		await frames(3)
		hold("trick_flip",true)
		await frames(3)
		hold("trick_flip",false)
		for tick in 150:
			if player.is_on_floor(): break
			await physics_frame
		assert(player.is_on_floor() and player.LastLandingPerfect and (player.position.x-start)*direction>=80,
			str([start,player.position,player.velocity,player.GravityScale]))
		assert(current_scene.CanExtract()==(2*(attempt+1)>=target),current_scene.ProgressText())
	return true

func ride(player, gaps, grind_only := false):
	var charge = false
	var grind = grind_only
	for i in gaps.size():
		var gap = gaps[i]
		var distance = gap.x-player.position.x
		if gap.y-gap.x>700:
			if distance<250 and player.position.x<gap.y+160:
				grind = true
				charge = player.TransferAhead and player.RailRemaining<195 and player.RailRemaining>58
			continue
		# At boost speed a full jump can overshoot the middle island.
		# Charge over one gap width for the first hop, then use the runway.
		var island = i+1<gaps.size() and gaps[i+1].x-gap.y < 500
		var windup = gap.y-gap.x if island else 260
		if distance > 12 and distance < windup and player.is_on_floor():
			charge = true
		if gap.y-gap.x > 400 and distance < 100 and player.position.x < gap.y+50:
			grind = true
	hold("ride_jump",charge)
	hold("grind",grind)
	# Release direction in free fall to keep the board level for the next jump.
	hold("ui_right",player.GrindBalance < -.04 if player.IsGrinding else player.is_on_floor() or player.BoostersActive)
	hold("ui_left",player.IsGrinding and player.GrindBalance > .04)

func check_seam(player, fixtures):
	var seam = fixtures.RailSeam(current_scene)
	for direction in [1,-1]:
		player.ResetTransientState()
		player.position = seam + Vector2(-60*direction,-13)
		player.velocity = Vector2(220*direction,40)
		Input.action_press("grind")
		await frames(6)
		for step in 22:
			assert(player.IsGrinding)
			var x = player.position.x
			var distance = fixtures.RailDistance
			await physics_frame
			var movement = (player.position.x-x)*direction
			assert(abs(movement-abs(player.velocity.x)/60.0) < .05)
			assert(abs(movement-(fixtures.RailDistance-distance)) < .05)
		assert((player.position.x-seam.x)*direction > 0)
		Input.action_release("grind")
		await frames(2)
	print("Rail seam crossed in both directions")

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.CheckRoutes())
	var scenarios = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 14, 1]
	if "--vault-sweep" in OS.get_cmdline_user_args():
		scenarios.resize(180)
		scenarios.fill(9)
	for choice in scenarios:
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
		var generator = level.get_node("TileGenerator")
		var beacons = get_nodes_in_group("route_beacons")
		var arena = choice in [3,4,9,10]
		var regular = floori((generator.GeneratedTileCount-1) / float(generator.BeaconInterval))
		var extra = generator.get_children().filter(func(t): return "IsRailCourse" in t and t.IsRailCourse and (roundi(t.position.x/1280)+1)%generator.BeaconInterval!=0)
		assert(beacons.size() == regular + extra.size() + int(arena))
		assert(gate.monitoring == (choice in [0,1,11,14]))
		assert(root.get_camera_3d().get_parent().has_node("EscapeFront") == (choice == 14))
		var data = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
		if choice == 0 and "--ride" in OS.get_cmdline_user_args():
			player.GodMode = true
			var gaps = fixtures.Gaps(world)
			var start = Engine.get_physics_frames()
			var peak = player.position.x
			while not world.IsMissionComplete():
				ride(player,gaps)
				# This run exercises traversal with an invulnerable rider. Clear
				# the mandatory wave so the route can continue past the dome.
				if world.EventStatus().begins_with("LOCKDOWN"):
					var barrier = level.get_node("SpawnedActors/DomeBarrier")
					var radius = absf(barrier.get_child(0).shape.segments[0].x)
					for mob in get_nodes_in_group("mobs"):
						if absf(mob.position.x-barrier.position.x) < radius:
							mob.TakeDamage(9999,player)
				await physics_frame
				peak = maxf(peak,player.position.x)
				if Engine.get_physics_frames()-start > 36000:
					push_error("Ride stalled at %s %s; reached x=%.1f, gaps %s, gravity %.3f" %
						[player.position,world.ProgressText(),peak,gaps,player.GravityScale])
					quit(1)
					return
			Input.action_release("ui_right")
			print("Ride: ",(Engine.get_physics_frames()-start)/60.0," seconds; gaps: ",gaps.size()," ",world.ProgressText())
			break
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
		if choice in [0,1]:
			var bin_path = "SpawnedActors/UpperCache" if choice == 0 else "SpawnedActors/LowerCache"
			var cache = level.get_node(bin_path)
			var lower = level.get_node("SpawnedActors/LowerCache")
			var choices = root.get_camera_3d().get_parent().find_child("CacheChoices",true,false)
			assert(choices.is_visible_in_tree() and choices.get_child_count()==3 and choices.has_node("Scrap"))
			assert(not cache.is_in_group("salvage") and lower.position.y > level.get_node("SpawnedActors/UpperCache").position.y)
			var guide = world.get_node("Hud/RideGuide")
			player.position = lower.position + Vector2(-125,-50)
			await frames(2)
			assert(guide.visible and guide.text.contains("Choose one cache") and guide.text.contains("3 scrap"))
			if DisplayServer.get_name() != "headless":
				await frames(8)
				await capture("route-cache-"+str(choice))
			player.position = cache.position
			player.velocity = Vector2.ZERO
			await frames(4)
			assert(world.GetTotalCollectedMinerals() == 2 and world.ScrapCollected == (3 if choice == 0 else 0))
			assert(not is_instance_valid(lower) and not level.has_node("SpawnedActors/UpperCache"))
			assert(not choices.visible and not guide.text.contains("Choose one cache"))
			if choice==0:
				var secret = level.get_node("SpawnedActors/HiddenCache")
				var overlook = generator.find_child("Overlook",true,false)
				assert(overlook and not secret.is_in_group("salvage"))
				# A crate on the takeoff deck can send magnetic ore to the
				# rider mid-grind. Isolate the cache's exact three-unit payout.
				for prop in get_nodes_in_group("breakables"):
					if prop.get_parent() == overlook.get_parent(): prop.set_process(false)
				player.ResetTransientState()
				player.GodMode = true
				player.position = secret.position+Vector2(-70,107)
				player.velocity = Vector2.ZERO
				await frames(9)
				assert(not current_scene.find_child("OverlookReward",true,false))
				# Ride the approach from the lower deck. Let go of right in
				# the air and wait until clear of the ordinary rail to catch.
				player.position = overlook.StartPoint+Vector2(-157,94)
				await frames(22)
				assert(player.is_on_floor())
				hold("ui_right",true)
				hold("ride_jump",true)
				await frames(33)
				hold("ride_jump",false)
				await physics_frame
				hold("ui_right",false)
				await frames(15)
				Input.action_press("grind")
				for i in 70:
					if player.IsGrinding: break
					await physics_frame
				assert(player.IsGrinding and absf(player.position.y-overlook.StartPoint.y)<15,
					str("Missed overlook: ",player.position-overlook.StartPoint))
				await frames(6)
				assert(current_scene.find_child("OverlookReward",true,false).visible)
				await capture("arcade-overlook")
				var minerals = world.GetTotalCollectedMinerals()
				for frame in 150:
					if not is_instance_valid(secret): break
					hold("ui_right",player.GrindBalance<-.04)
					hold("ui_left",player.GrindBalance>.04)
					await physics_frame
				for action in ["grind","ui_right","ui_left"]: hold(action,false)
				assert(not is_instance_valid(secret) and world.GetTotalCollectedMinerals()==minerals+3)
				await frames(3)
				await capture("arcade-cache")
				# Clear the rail before testing the gate. Releasing grind
				# buffers a catch; it doesn't end an active slide.
				for frame in 45:
					if not player.IsGrinding: break
					await physics_frame
				assert(not player.IsGrinding and world.get_node("Hud/Style").text.ends_with(" m"))
				player.ResetTransientState()
		if choice in [2,6,8,10]:
			for enemy in level.get_node("SpawnedActors").get_children():
				if enemy.has_method("TakeDamage") and enemy.name != "Guardian" and not enemy.is_in_group("mission_targets"):
					enemy.TakeDamage(999, player)
					if world.Defeated >= 3+floori(world.GetMissionDifficulty()/2.0): break
			assert(world.Defeated == 3+floori(world.GetMissionDifficulty()/2.0))
			assert(not world.CanExtract())
		if choice in [2,8,10]:
			var marks = get_nodes_in_group("mission_targets")
			assert(marks.size() == (1 if choice == 8 else 2 if choice == 10 else 3+floori(world.GetMissionDifficulty()/2.0)))
			if choice == 2:
				player.position = gate.position - Vector2(100,0)
				world.CollectScrap(3)
				player.TakeDamage(1)
				var health = player.CurrentHealth
				await frames(3)
				assert(world.EventStatus().contains("Return to unfinished task"))
				var last = get_nodes_in_group("route_beacons").back()
				assert(last.Activated)
				await tap(KEY_E)
				assert(player.position.x < marks[0].position.x and marks[0].position.x-player.position.x < 1300)
				assert(not last.Activated and player.CurrentHealth == health)
				assert(world.ScrapCollected == 3 and not world.CanExtract())
				var spawn = player.position
				player.position.y += 2000
				await frames(3)
				assert(absf(player.position.x-spawn.x)<2 and player.CurrentHealth == health)
				player.position = last.position + Vector2(20,-24)
				await frames(3)
				assert(last.Activated)
			if choice == 8:
				player.position = gate.position - Vector2(100,0)
				await frames(3)
				var clock = world.Remaining
				await tap(KEY_E)
				assert(world.Remaining < clock and player.position.x < marks[0].position.x)
				var start = marks[0].position
				player.position = start + Vector2(-60,55)
				await frames(25)
				assert(marks[0].position.x > start.x)
				await capture("bounty")
			for mark in marks:
				mark.TakeDamage(9999,player)
			if choice == 10: assert(not world.CanExtract())
		if arena:
			player.GodMode = choice != 3
			var boss = level.get_node("SpawnedActors/Guardian")
			var entrance = beacons.back()
			assert(not entrance.Activated)
			if choice == 4:
				player.position = entrance.position + Vector2(-2,-28)
				await frames(4)
				assert(not boss.Engaged and world.ProgressText().ends_with(" HP"))
			player.position = gate.position - Vector2(660,0)
			await frames(24)
			assert(entrance.Activated and boss.Engaged and boss.can_process() and boss.IsWarden == (choice == 4))
			boss.TakeDamage(int(boss.MaxHealth * .6), player)
			if choice == 4:
				var zoom = root.get_camera_3d().size
				var hp = boss.CurrentHealth
				world.CollectScrap(5)
				world.CollectMineral(0,4)
				var scrap = world.ScrapCollected
				var minerals = world.GetTotalCollectedMinerals()
				player.GodMode = false
				player.TakeDamage(999)
				assert(player.IsDead)
				await frames(75)
				assert(player.CurrentHealth == player.MaxHealth and not boss.Engaged)
				assert(is_equal_approx(player.position.x,entrance.position.x))
				assert(boss.CurrentHealth == hp and boss.Enraged and not world.CanExtract())
				assert(world.ScrapCollected == ceili(scrap*.5) and world.GetTotalCollectedMinerals() == ceili(minerals*.5))
				# The fight stays on the HUD through the respawn, even out of attack range.
				assert(world.ProgressText().contains("Defeat the guardian") and world.Objective().ends_with(" HP"))
				# The 24-frame sample still includes the introduction pan. By
				# respawn, the view has settled at 400 + 48 (arena) + 26 (Warden).
				var settled = root.get_camera_3d().size
				assert(absf(settled-474)<.2 and zoom>settled,str(zoom," -> ",settled))
				if DisplayServer.get_name() != "headless" and not radio_playing():
					for stem in ["Orbit","Pulse","Rail"]:
						assert(root.get_node("GameState/Sounds/"+stem).pitch_scale > 1.12)
				await capture("guardian-respawn")
				player.GodMode = true
				player.position = entrance.position - Vector2(260,65)
				await frames(4)
				assert(not boss.Engaged and world.ProgressText().ends_with(" HP"))
				player.position = gate.position - Vector2(660,0)
			await frames(85)
			assert(not gate.monitoring)
			await capture("guardian-"+str(choice))
			if choice == 3:
				boss.process_mode = Node.PROCESS_MODE_DISABLED
				player.position = Vector2(70,140)
				await frames(80)
				player.TakeDamage(999)
				assert(player.IsDead)
			boss.TakeDamage(9999,player)
			if choice == 3:
				assert(world.CanExtract())
				await frames(75)
				assert(not player.IsDead and world.CanExtract(), world.Objective())
		if choice in [5,6,7]:
			assert(not world.CanExtract())
			player.GodMode = true
			var crystals = get_nodes_in_group("salvage").filter(func(m): return m.Amount == 1)
			assert(crystals.size() >= world.MissionMaterialTarget)
			assert(crystals.filter(func(m): return m.position.x < 1280).size() == 1)
			for crystal in crystals:
				if world.CanExtract(): break
				if not is_instance_valid(crystal): continue
				player.position = crystal.position
				player.velocity = Vector2.ZERO
				await frames(4)
			assert(world.CanExtract())
		if choice == 9:
			world.CollectMineral(0,99)
			assert(not world.CanExtract())
			var keys = get_nodes_in_group("mission_targets")
			assert(keys.size() == 2)
			for i in keys.size():
				var key = keys[i]
				assert(not key.is_in_group("salvage"))
				var pos = key.position
				# Ride to each missed key from the locked gate's return point.
				player.position = gate.position - Vector2(100,0)
				player.velocity = Vector2.ZERO
				await frames(3)
				await tap(KEY_E)
				assert(player.position.x < pos.x and pos.x-player.position.x < 1280)
				for tick in 240:
					if not is_instance_valid(key): break
					hold("ui_right",player.is_on_floor())
					await physics_frame
				hold("ui_right",false)
				assert(not is_instance_valid(key), "Missed key %s at %s: %s" % [pos,player.position,world.ProgressText()])
				assert(world.CanExtract() == (i == 1),world.ProgressText())
		if choice == 11:
			var case_model = root.get_camera_3d().get_parent().get_node("Rider/Torso/Pack/FreightCase")
			var base = 7 + world.GetMissionDifficulty()*2
			assert(world.Objective().contains("%d scrap + 5 tip"%base) and case_model.get_child_count()==5)
			assert(case_model.get_children().all(func(l): return l.visible))
			var tricks = load("res://tools/TrickFixtures.cs").new()
			tricks.EquipGuard(player,"hardlight_shield","",false)
			tricks.free()
			await frames(30)
			player.position.y -= 88
			await frames(3)
			Input.action_press("trick_grab")
			await frames(4)
			Input.action_release("trick_grab")
			assert(player.Barrier==20)
			var intact = player.CurrentHealth
			player.TakeDamage(2) # EquipGuard uses the 100 Power campaign scale (10 HP per point).
			assert(player.Barrier==0 and player.CurrentHealth==intact)
			assert(case_model.get_node("Tip5").visible and world.Objective().contains("5 tip"))
			await frames(66)
			player.TakeDamage(1)
			assert(world.Objective().contains("%d scrap + 4 tip"%base) and not case_model.get_node("Tip5").visible)
			player.TakeDamage(1) # Recovery protection blocks this one.
			assert(case_model.get_node("Tip4").visible)
			for hit in 4:
				await frames(66)
				player.TakeDamage(1)
			assert(world.Objective().contains("%d scrap + 0 tip"%base) and case_model.get_children().all(func(l): return not l.visible))
		if choice == 12:
			assert(await freestyle(player))
		if choice == 13:
			await grind_line(grind_lines()[0])
		if choice == 14 and data.CompletedMissionCount == 15:
			var hazard = world.Objective().get_slice("  ·  ",0)
			world._process(16.0)
			assert(world.TimedOut and world.Remaining > 0 and not world.CanExtract())
			assert(world.Objective() == hazard+" caught you")
			await accept()
			assert(current_scene.name == "MissionResults")
			continue
		await frames()
		assert(gate.monitoring,world.ProgressText())
		player.position = gate.position + (Vector2(-5,-107) if choice == 0 else Vector2(0,12))
		player.velocity = Vector2(240,0) if choice == 0 else Vector2.ZERO
		await frames()
		assert(world.IsMissionComplete())
		if choice == 14: assert(not root.get_camera_3d().get_parent().get_node("EscapeFront").visible)
		var result = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
		assert(result.Scrap > data.Scrap)
		print("Completed scenario ",choice)
	fixtures.queue_free()
	await finish("ROUTE SMOKE PASSED")
