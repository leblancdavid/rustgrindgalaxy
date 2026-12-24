extends SceneTree

const SAVE := "user://mission-smoke.json"
const RAIDER := preload("res://scenes/enemies/Raider.tscn")
const MENU := "Panel/Margin/Scroll/VBox/"

func _initialize():
	if not "--mission-smoke" in OS.get_cmdline_user_args():
		quit(1)
		return
	if FileAccess.file_exists(SAVE):
		DirAccess.remove_absolute(SAVE)
	start_smoke.call_deferred()

func start_smoke():
	# Saved display preferences can override Godot's command-line resolution.
	if "--1080p" in OS.get_cmdline_user_args() and DisplayServer.get_name() != "headless":
		root.mode = Window.MODE_WINDOWED
		await frames()
		root.size = Vector2i(1920,1080)
		await frames()
	await run()

func frames(count := 5):
	for i in count:
		await physics_frame

func finish(marker):
	unload_current_scene()
	# Fixed-step windowed runs can finish while the last hit or crash is still playing.
	# Release autoload voices while the mixer and scene tree can still process them.
	for voice in root.get_node("GameState/Sounds").get_children():
		if voice is AudioStreamPlayer:
			voice.stop()
	await frames(4)
	var cleanup = load("res://tools/TrickFixtures.cs").new()
	cleanup.DrainWrappers()
	cleanup.free()
	await frames(3)
	print(marker)
	quit()

func capture(label):
	if DisplayServer.get_name() != "headless":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("user://smoke-" + label + ".png")
		print(ProjectSettings.globalize_path("user://smoke-" + label + ".png"))
		await physics_frame

func tap(key):
	var event = InputEventKey.new()
	event.keycode = key
	event.pressed = true
	Input.parse_input_event(event)
	await frames(2)
	event = event.duplicate()
	event.pressed = false
	Input.parse_input_event(event)
	await frames(2)

func accept():
	Input.action_press("ui_accept")
	await frames(3)
	Input.action_release("ui_accept")
	await frames()

func dummy(player, offset, hp := 2):
	var mob = RAIDER.instantiate()
	mob.MaxHealth = hp
	mob.process_mode = Node.PROCESS_MODE_DISABLED
	mob.position = player.position + offset
	current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors").add_child(mob)
	return mob

func open_bridge():
	await frames()
	assert(current_scene.get_node("Deck").visible)
	await tap(KEY_E)
	assert(current_scene.get_node("Panel").visible)

func inspect_actor(actor, label, size := 62.0, offset := Vector3.ZERO):
	if DisplayServer.get_name() == "headless": return
	var main = root.get_camera_3d()
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = size
	lens.rotation = main.rotation
	var isolated = []
	# Look behind the rail and rider plane for the fixture detail sheet.
	if actor.has_meta("fixture"):
		lens.rotation = Vector3.ZERO
		lens.near = 486 if label == "fixture-Lantern" else 492
	else:
		# Keep player effects out of the fuse close-ups without changing their timing.
		lens.cull_mask = 1 << 19
		var subjects = actor.find_children("*","MeshInstance3D",true,false)
		subjects.append_array(current_scene.find_children("*","Light3D",true,false))
		for part in subjects:
			if not part.get_layer_mask_value(20):
				part.set_layer_mask_value(20,true)
				isolated.append(part)
	lens.position = actor.global_position + offset + lens.basis.z*500
	current_scene.add_child(lens)
	lens.current = true
	paused = true
	var layers = current_scene.find_children("*","CanvasLayer",true,false).filter(func(n): return n.visible)
	for layer in layers: layer.visible = false
	await capture(label)
	for part in isolated: part.set_layer_mask_value(20,false)
	for layer in layers: layer.visible = true
	paused = false
	main.current = true
	lens.queue_free()

func run():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await tap(KEY_C)
	assert(current_scene.has_node("Loadout/CharacterSheet"))
	await capture("stats")
	await tap(KEY_C)
	await open_bridge()
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	var goal = current_scene.get_node(MENU + "Actions/Goal")
	goal.select(5)
	goal.item_selected.emit(5)
	await frames()
	await capture("terminal")
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var player = current_scene.get_node("Player")
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var gate = level.get_node("ExtractionZone")
	assert(root.get_camera_3d() != null)
	assert(not gate.monitoring)
	await capture("mission")
	var health = current_scene.get_node("Hud/ModuleBar/Health")
	assert(health.text == "5/5")
	await tap(KEY_I)
	assert(not player.can_process() and current_scene.has_node("Hud/Loadout"))
	await capture("inventory")
	await tap(KEY_C)
	var sheet = current_scene.get_node("Hud/Loadout/CharacterSheet")
	var tabs = sheet.find_children("*", "Button", true, false)
	for tab in tabs:
		if tab.text == "Offense":
			tab.pressed.emit()
	await capture("offense")
	await tap(KEY_I)
	await tap(KEY_ESCAPE)
	assert(player.can_process() and not current_scene.has_node("Hud/Loadout"))
	await tap(KEY_ENTER)
	assert(player.JumpCharge == 0 and player.is_on_floor())
	player.TakeDamage(2)
	await frames()
	assert(health.text == "3/5")
	assert(level.has_node("SpawnedActors/CombatDrone") and level.has_node("SpawnedActors/BombBot"))
	Input.action_press("ride_jump")
	await frames(4)
	Input.action_release("ride_jump")
	await frames(48)
	assert(player.UltimateCharge == 0)
	var target = dummy(player, Vector2(46, 0))
	Input.action_press("ride_jump")
	await frames(4)
	Input.action_release("ride_jump")
	await frames(44)
	assert(not is_instance_valid(target))
	assert(player.UltimateCharge > 0)
	await frames(36)
	assert(current_scene.ScrapCollected >= 1)
	for i in 6:
		# This checks full-strength Frost Nova; SocketSmoke covers rapid repeats.
		if i > 0: await frames(130)
		Input.action_press("ride_jump")
		await frames(31)
		Input.action_release("ride_jump")
		await frames(3)
		if i == 0:
			var tough = dummy(player, Vector2(27, -15), 5)
			Input.action_press("trick_flip")
			await frames(3)
			Input.action_release("trick_flip")
			assert(player.IsFlipping and player.TrickArmor == 1)
			await frames(4)
			assert(tough.CurrentHealth == 3)
			tough.queue_free()
			Input.action_press("trick_grab")
			await frames(2)
			Input.action_release("trick_grab")
		else:
			Input.action_press("trick_grab")
			await frames(10)
			assert(player.IsGrabbing and player.TrickArmor == 1)
			player.TakeDamage(1)
			assert(player.CurrentHealth == 3)
			var victim = dummy(player, Vector2(45, -25))
			Input.action_release("trick_grab")
			await frames(11)
			assert(not is_instance_valid(victim))
		for tick in 110:
			if player.is_on_floor():
				break
			await frames(1)
		assert(player.is_on_floor())
		await frames(3)
		if i == 0:
			assert(player.LastLandingPerfect and is_equal_approx(player.UltimateCharge, 0.60))
		if i == 1:
			await capture("charging")
		if player.UltimateCharge == 1.0:
			break
	assert(player.UltimateCharge == 1.0)
	await capture("ready")
	Input.action_press("ultimate")
	await frames()
	Input.action_release("ultimate")
	assert(player.OverclockActive and player.UltimateCharge == 0.0)
	player.TakeDamage(2)
	await frames()
	assert(health.text == "3/5")
	await capture("active")
	var drone = level.get_node("SpawnedActors/CombatDrone")
	drone.position = player.position + Vector2(180, -70)
	var bomb = level.get_node("SpawnedActors/BombBot")
	bomb.SelfDestructTimer = 0.4
	bomb.position = player.position + Vector2(90, 0)
	await frames(6)
	var view = root.get_camera_3d().get_parent()
	var roller = view.get_node("Roller")
	var gunner = view.get_node("Gunner")
	var tread = roller.get_node("Tread")
	var fuse = roller.get_node("Fuse").get_children()
	var spin = tread.rotation.z
	var lit = fuse.filter(func(n): return n.visible).size()
	await inspect_actor(roller,"fuse-start")
	await frames(8)
	await inspect_actor(roller,"fuse-middle")
	await frames(6)
	assert(drone.BurstWarning and bomb.FuseRemaining > 0)
	assert(tread.rotation.z != spin)
	assert(fuse.filter(func(n): return n.visible).size() < lit)
	assert(gunner.get_node("Port").position.y < -7)
	assert(fuse[0].visible and not fuse[2].visible)
	await inspect_actor(gunner,"gunner")
	await inspect_actor(roller,"fuse-end")
	await capture("warnings")
	await frames(32)
	assert(not is_instance_valid(bomb))
	assert(level.get_node("SpawnedActors").get_children().any(func(n): return n.scene_file_path.ends_with("BulletProjectile.tscn")))
	drone.queue_free()
	await frames(190)
	assert(not player.OverclockActive)
	Input.action_press("ui_cancel")
	await frames()
	Input.action_release("ui_cancel")
	assert(not player.can_process())
	await frames()
	Input.action_press("ui_cancel")
	await frames()
	Input.action_release("ui_cancel")
	assert(player.can_process())
	assert(not current_scene.get_node("Hud/Notice").visible)
	for key in [3, 4]:
		Input.action_press("ride_jump")
		await frames(31)
		Input.action_release("ride_jump")
		await frames(5)
		var ranged = dummy(player, Vector2(130, -25), 30)
		var action = "trick_alt_flip" if key == 3 else "trick_slot_4"
		Input.action_press(action)
		await frames(15)
		assert(player.ActiveTrickKey == key and ranged.CurrentHealth < 30)
		assert(player.IsFlipping if key == 3 else player.IsGrabbing and player.ChannelPower > 1)
		Input.action_release(action)
		ranged.queue_free()
		await frames(90)
		assert(player.is_on_floor())
	Input.action_press("ui_right")
	await frames(90)
	Input.action_release("ui_right")
	assert(player.position.x > 200)
	player.position = Vector2(470, 80)
	player.velocity = Vector2(180, 100)
	Input.action_press("grind")
	await frames(10)
	assert(player.get_node("BalanceIndicator").visible)
	await capture("rail")
	var guard = level.get_node("SpawnedActors/Raider")
	guard.position = player.position
	await frames(4)
	assert(not is_instance_valid(guard))
	Input.action_release("grind")
	Input.action_press("ride_jump")
	await frames(12)
	Input.action_release("ride_jump")
	await frames()
	assert(player.velocity.y < 0 and not player.get_node("BalanceIndicator").visible)
	player.position = Vector2(100, 1000)
	await frames()
	assert(player.position.x < 120 and player.position.y < 200)
	for item in level.get_node("SpawnedActors").get_children():
		if item.scene_file_path.ends_with("MineralPickup.tscn"):
			player.position = item.position + Vector2(0, 12)
			player.velocity = Vector2.ZERO
			await frames()
			if gate.monitoring and current_scene.GetTotalCollectedMinerals() >= 4:
				break
	assert(gate.monitoring)
	for tile in level.get_node("TileGenerator").get_children():
		if tile.scene_file_path.contains("Ramp"):
			player.position = tile.position + Vector2(570, tile.GetGroundYAt(570) - 18)
			player.velocity = Vector2.ZERO
			await frames()
			await capture("ramp")
			break
	current_scene.CollectScrap(4)
	player.position = gate.position + Vector2(0, 12)
	await frames()
	assert(current_scene.IsMissionComplete())
	await accept()
	assert(current_scene.name == "MissionResults")
	await capture("results")
	var event := InputEventKey.new()
	event.keycode = KEY_SPACE
	event.pressed = true
	Input.parse_input_event(event)
	await scene_changed
	event.pressed = false
	Input.parse_input_event(event)
	await frames()
	assert(current_scene.name == "MissionTerminal")
	await open_bridge()
	var upgrade = current_scene.get_node(MENU + "Systems/Upgrade")
	assert(not upgrade.disabled)
	var recovered = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(recovered.Inventory.size() > 0)
	current_scene.get_node(MENU + "Navigation/Gear").pressed.emit()
	await frames()
	var screen = current_scene.get_node("Loadout")
	var actions = screen.find_child("Equip", true, false).get_parent()
	var loot = screen.find_children("*", "Button", true, false).filter(func(b): return b.get_meta("id", "") == recovered.Inventory[-1].Id)
	assert(loot.size() == 1)
	loot[0].pressed.emit()
	await capture("loadout")
	actions.get_node("Equip").pressed.emit()
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert((saved.Equipped.values() + saved.TrickKeys.values()).has(recovered.Inventory[-1].Id))
	root.get_node("GameState").LoadData()
	assert(actions.get_node("Equip").disabled)
	# Restore the displaced starter before checking the fixed six-HP hull.
	# Random socket passives can change maximum life, dodge and jump height.
	var spares = screen.find_child("SpareItems", true, false).get_children()
	var original = spares.filter(func(b): return b.get_meta("id", "").begins_with("starter-"))
	assert(original.size() == 1)
	original[0].pressed.emit()
	actions.get_node("Equip").pressed.emit()
	assert(actions.get_node("Equip").disabled)
	actions.get_node("Back").pressed.emit()
	await frames()
	assert(recovered.Scrap >= 4)
	current_scene.get_node(MENU + "Navigation/Upgrades").pressed.emit()
	assert(upgrade.is_visible_in_tree())
	assert(not current_scene.get_node(MENU + "Actions/LaunchButton").is_visible_in_tree())
	upgrade.pressed.emit()
	var ollie = current_scene.get_node(MENU + "Systems/Ollie")
	assert(not ollie.disabled)
	ollie.pressed.emit()
	current_scene.get_node(MENU + "Navigation/Missions").pressed.emit()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames()
	player = current_scene.get_node("Player")
	assert(player.MaxHealth == 6)
	var before = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(before.OllieLevel == 1)
	await frames(40)
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(1)
	if player.velocity.y >= 0:
		await frames(1)
	print("Upgraded takeoff: ", player.velocity.y)
	assert(player.velocity.y < player.JumpVelocity)
	current_scene.CollectScrap(17)
	await frames(30)
	var carried = current_scene.ScrapCollected
	player.TakeDamage(100)
	assert(player.IsDead)
	await frames(75)
	assert(current_scene.get_node("Player") == player and player.CurrentHealth == 6)
	assert(current_scene.ScrapCollected == ceili(carried / 2.0))
	var data = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(data.CompletedMissionCount == 1 and data.FailedMissionCount == before.FailedMissionCount and data.HullLevel == 1)
	assert(data.Scrap == before.Scrap and data.RecoveredMinerals == before.RecoveredMinerals)
	await finish("MISSION SMOKE PASSED")
