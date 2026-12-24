extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/TrickFixtures.cs").new()
	root.add_child(fixtures)
	var state = root.get_node("GameState")
	assert(fixtures.CheckSubmodules())
	assert(fixtures.CheckWorkshop(state))
	state.LoadData()
	assert(fixtures.CheckReload(state))
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU + "Navigation/Gear").pressed.emit()
	await frames()
	var loadout = current_scene.get_node("Loadout")
	loadout.find_child("Slot5", true, false).pressed.emit()
	await capture("tail")
	loadout.find_child("Workshop", true, false).pressed.emit()
	await frames()
	var bench = loadout.get_node("TrickWorkshop")
	assert(bench.visible and bench.find_child("Inject", true, false).visible)
	await capture("workshop")
	var tune = bench.find_children("*","Button",true,false).filter(func(b): return b.text == "Tuning")[0]
	tune.pressed.emit()
	await frames()
	assert(bench.find_child("Power",true,false).is_visible_in_tree())
	assert(not bench.find_child("BuyExtractor",true,false))
	assert(not bench.find_child("Inject",true,false).is_visible_in_tree())
	await capture("workshop-tools")
	bench.find_child("Back", true, false).pressed.emit()
	await frames()
	loadout.find_child("Back", true, false).pressed.emit()
	await frames()
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	await frames()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var player = current_scene.get_node("Player")
	var probe = dummy(player, Vector2(100, 0), 50)
	assert(fixtures.CheckRider(probe))
	probe.queue_free()
	for mob in get_nodes_in_group("mobs"):
		mob.process_mode = Node.PROCESS_MODE_DISABLED
	fixtures.EquipSocketTest(player)
	# Keep the extra minimum-power cast in the air with the same target in reach.
	player.GravityScale = 0.05
	player.position = Vector2(80, -140)
	player.velocity = Vector2.ZERO
	await frames(3)
	var lightning_target = dummy(player, Vector2(110, 0), 20)
	Input.action_press("trick_grab")
	await frames(12)
	assert(lightning_target.CurrentHealth == 18)
	var initial = player.ChannelPower
	assert(initial >= 1.0 and initial < 1.2)
	await frames(42)
	assert(player.ChannelPower > initial + 0.6)
	Input.action_release("trick_grab")
	await frames(2)
	assert(player.ChannelPower == 0.0)
	await frames(10)
	assert(not player.IsGrabbing)
	var repeated_damage = 0.0
	for scale in [0.5, 0.25, 0.25]:
		Input.action_press("trick_grab")
		await frames(12)
		assert(is_equal_approx(player.ChannelPower, initial * scale))
		repeated_damage += 2 * scale
		assert(lightning_target.CurrentHealth == 18 - floori(repeated_damage))
		Input.action_release("trick_grab")
		await frames(12)
	lightning_target.queue_free()
	Input.action_press("trick_slot_4")
	await frames(3)
	Input.action_release("trick_slot_4")
	assert(player.IsFlipping and player.ChannelPower > 0)
	await frames(27)
	assert(not player.IsFlipping)
	await capture("trick-movement")
	# Switching tricks restores full power, as does leaving the combo window idle.
	player.GravityScale = 0.001
	player.velocity = Vector2.ZERO
	for delay in [0, 130]:
		await frames(delay)
		Input.action_press("trick_grab")
		await frames(12)
		assert(is_equal_approx(player.ChannelPower, initial))
		Input.action_release("trick_grab")
		await frames(12)
	player.GravityScale = 1
	player.position = Vector2(470, 80)
	player.velocity = Vector2(180, 100)
	Input.action_press("grind")
	await frames(10)
	assert(player.IsGrinding and player.ChannelPower > 0)
	Input.action_release("grind")
	Input.action_press("ride_jump")
	await frames(16)
	var target = dummy(player, Vector2(45, -25), 10)
	Input.action_release("ride_jump")
	await frames(3)
	assert(not player.IsGrinding and player.ChannelPower == 0)
	assert(target.SlowRemaining > 0 and target.CurrentHealth == 8)
	target.queue_free()
	# The boost earned in midair must still be pending after a long rail transfer.
	player.position = Vector2(75, -250)
	player.velocity = Vector2.ZERO
	player.GravityScale = 0.001
	await frames(100)
	player.position = Vector2(75, 100)
	player.GravityScale = 1
	await frames(35)
	assert(player.is_on_floor())
	Input.action_press("ui_right")
	await frames(27)
	Input.action_release("ui_right")
	assert(player.velocity.x > player.MoveSpeed * 1.15)
	player.ResetTransientState()
	player.position = Vector2(470, 80)
	player.velocity = Vector2(180, 100)
	await frames(2)
	Input.action_press("grind")
	await frames(26)
	assert(player.IsGrinding)
	var witness = dummy(player, Vector2(40, -45), 10)
	var correction = player.BalanceCorrectionSpeed
	player.BalanceCorrectionSpeed = 150
	Input.action_press("ui_right")
	await frames(2)
	Input.action_release("ui_right")
	Input.action_release("grind")
	player.BalanceCorrectionSpeed = correction
	assert(not player.IsGrinding and player.ChannelPower == 0)
	assert(witness.SlowRemaining == 0 and witness.CurrentHealth == 10)
	witness.queue_free()
	player.ResetTransientState()
	player.position = Vector2(80, -300)
	player.velocity = Vector2.ZERO
	player.GravityScale = 0.001
	await frames(3)
	var battery = dummy(player, Vector2(70, 0), 100)
	for i in 9:
		if player.UltimateCharge >= 1.0:
			break
		Input.action_press("trick_grab")
		await frames(2)
		Input.action_release("trick_grab")
		await frames(20)
		Input.action_press("trick_slot_4")
		await frames(2)
		Input.action_release("trick_slot_4")
		await frames(30)
	assert(player.UltimateCharge == 1.0)
	battery.position = player.position + Vector2(110, 0)
	Input.action_press("trick_grab")
	await frames(10)
	var hp = battery.CurrentHealth
	Input.action_press("ultimate")
	await frames(6)
	Input.action_release("ultimate")
	assert(player.OverclockActive and player.UltimateChannelPower == 3.0)
	assert(player.ChannelPower > 1 and battery.CurrentHealth == hp - 6)
	var view = root.get_camera_3d().get_parent()
	var lights = view.get_node("CombatLighting").get_children()
	assert(lights.any(func(l): return l.visible and l.light_color.r > l.light_color.b))
	await capture("ultimate")
	Input.action_release("trick_grab")
	# Switch both options during Blast Furnace. Its rim should hold at the
	# full damage radius while the attack continues to fade.
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	options.SetVisualOptions(true)
	await frames(2)
	var geometry = view.get_node("AttackGeometry").mesh
	assert(geometry.get_surface_count() == 1)
	assert(lights.all(func(l): return not l.visible))
	await capture("ultimate-reduced")
	if DisplayServer.get_name() != "headless":
		var diameter = geometry.get_aabb().size.x
		# Starter passives: +10% from Kickflip and +20% from Overclock.
		assert(abs(diameter - 2*80*1.8*1.30) < 3, str(diameter))
		await frames(3)
		assert(abs(geometry.get_aabb().size.x - diameter) < 1)
	options.SetVisualOptions(false)
	options.queue_free()
	await frames(10 if DisplayServer.get_name() != "headless" else 14)
	assert(player.ChannelPower == 0 and player.UltimateChannelPower == 3)
	await frames(225)
	assert(not player.OverclockActive and player.UltimateChannelPower == 0)
	assert(battery.SlowRemaining > 0 and battery.CurrentHealth == hp - 12)
	battery.queue_free()
	# A held reflection must not be blocked by the repair cooldown on the same grab.
	player.ResetTransientState()
	fixtures.EquipDefenseTest(player)
	player.position = Vector2(80, -300)
	player.velocity = Vector2.ZERO
	await frames(4)
	var attacker = dummy(player, Vector2(100, 0), 10)
	Input.action_press("trick_alt_flip")
	await frames(12)
	var life = player.Life
	player.ReceiveHit(1, attacker, true, false, false)
	await frames(2)
	assert(player.IsGrabbing and player.ActiveTrickKey == 3)
	assert(player.Life == life and attacker.CurrentHealth == 9)
	assert(fixtures.IndependentCooldowns(player))
	await capture("trick-defense")
	Input.action_release("trick_alt_flip")
	attacker.queue_free()
	await frames(12)
	fixtures.EquipSocketTest(player)
	# Aim above the raider's floor origin and reach beyond the old 310 px limit.
	player.ResetTransientState()
	var tile = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_child(0)
	var floor_y = tile.position.y + tile.GetGroundYAt(80 - tile.position.x)
	player.position = Vector2(80, floor_y - 85)
	player.velocity = Vector2.ZERO
	await frames(25)
	var ground_target = dummy(player, Vector2(330, 0), 12)
	ground_target.position.y = tile.position.y + tile.GetGroundYAt(ground_target.position.x - tile.position.x)
	Input.action_press("trick_slot_4")
	await frames(7)
	Input.action_release("trick_slot_4")
	assert(player.IsFlipping and ground_target.CurrentHealth < 12)
	assert(lights.any(func(l): return l.visible and abs(l.position.x-player.position.x) < 40))
	assert(lights.any(func(l): return l.visible and abs(l.position.x-ground_target.position.x) < 20))
	await capture("flamethrower")
	ground_target.queue_free()
	await frames(35)
	if "--all-effects" in OS.get_cmdline_user_args():
		var samples = {"ice_lance": "ice-lance", "chain_lightning": "lightning",
			"velocity_cannon": "velocity-cannon", "prism_beam": "prism"}
		for i in 72:
			player.ResetTransientState()
			var active: String = fixtures.EquipEffect(player, i)
			# Let the preceding flip's completion effect and damage number fade.
			if active in samples:
				await frames(40)
			player.position = Vector2(80, -300)
			player.velocity = Vector2.ZERO
			await frames(2)
			var mob = dummy(player, Vector2(25, 0), 500)
			if active in samples:
				mob.position.x += 120
			Input.action_press("trick_slot_4")
			await frames(3)
			Input.action_release("trick_slot_4")
			assert(player.IsFlipping and player.ChannelPower > 0)
			if active in samples:
				assert(mob.CurrentHealth < 500, active)
				await capture(samples[active])
			if i == 10:
				await capture("trick-utility")
			await frames(32)
			assert(not player.IsFlipping and player.ChannelPower == 0)
			mob.queue_free()
		print("ALL EFFECTS DISPATCHED")
	fixtures.queue_free()
	await finish("SOCKET SMOKE PASSED")
