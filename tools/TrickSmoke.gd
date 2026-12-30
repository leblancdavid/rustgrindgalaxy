extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/TrickFixtures.cs").new()
	root.add_child(fixtures)
	if "--catalog-only" in OS.get_cmdline_user_args():
		if not fixtures.CheckSubmodules():
			quit(1)
			return
		print("SUBMODULE CATALOG PASSED")
		quit()
		return
	assert(fixtures.CheckCatalog() == 72)
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	await frames()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var player = current_scene.get_node("Player")
	var start = player.position
	player.GravityScale = 1
	for mob in get_nodes_in_group("mobs"):
		mob.process_mode = Node.PROCESS_MODE_DISABLED
	for family in ["Cinder", "Verdant", "Azure", "Solar", "Lumen", "Umbra"]:
		fixtures.EquipFamily(player, family)
		player.ResetTransientState()
		player.position = start
		player.velocity = Vector2.ZERO
		await frames(45)
		assert(player.is_on_floor())
		if family == "Verdant":
			player.TakeDamage(3)
			assert(player.CurrentHealth == 2)
		var ground = dummy(player, Vector2(42, 0), 20)
		var hazard
		if family == "Cinder":
			hazard = load("res://scenes/world/ShockHazard.tscn").instantiate()
			hazard.position = start + Vector2(60, 0)
			current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors").add_child(hazard)
			# Landing in the middle of a flip must cancel the queued ollie burst.
			Input.action_press("ride_jump")
			await frames(3)
			Input.action_release("ride_jump")
			await frames(3)
			Input.action_press("trick_alt_flip")
			await frames(3)
			Input.action_release("trick_alt_flip")
			assert(player.IsFlipping)
			await frames(60)
			assert(ground.CurrentHealth == 20 and player.UltimateCharge == 0)
			assert(player.RepeatSlot == -1 and player.NextRepeatPower == 1)
			player.ResetTransientState()
			player.position = start
			player.velocity = Vector2.ZERO
			await frames(20)
		Input.action_press("ride_jump")
		await frames(31)
		Input.action_release("ride_jump")
		# Start the flip as soon as the jump leaves the deck so the full grab fits.
		await physics_frame
		if family == "Azure":
			assert(ground.CurrentHealth == 19 and player.velocity.y < -480)
		if family == "Solar":
			assert(player.Evading)
			player.TakeDamage(5)
			assert(not player.IsDead)
		var victim = dummy(player, Vector2(28, -12), 12)
		var follow = dummy(player, Vector2(80, -12), 12)
		Input.action_press("trick_flip")
		await frames(4)
		Input.action_release("trick_flip")
		assert(victim.CurrentHealth < 12)
		match family:
			"Cinder": assert(victim.CurrentHealth == 10 and player.TrickArmor == 1)
			"Verdant": assert(victim.AcidTicks == 3 and player.CurrentHealth == 3)
			"Azure": assert(player.StrikeRadius > 50)
			"Solar": assert(victim.CurrentHealth == 10)
			"Lumen": assert(follow.CurrentHealth == 10)
			"Umbra": assert(victim.DistractionRemaining > 0 and player.TrickArmor == 1)
		if family == "Verdant":
			victim.position = start + Vector2(210, 0)
			victim.process_mode = Node.PROCESS_MODE_INHERIT
		else:
			victim.queue_free()
		follow.queue_free()
		Input.action_press("trick_grab")
		await frames(36)
		assert(player.IsGrabbing)
		if family == "Verdant":
			assert(victim.CurrentHealth == 10 and victim.AcidTicks == 2)
			victim.queue_free()
		if family == "Lumen": assert(player.TrickArmor == 1)
		if family == "Verdant": assert(player.SalvagePower > 0)
		Input.action_release("trick_grab")
		await frames(12)
		assert(player.IsGrabbing)
		var release = dummy(player, Vector2(30, 22), 12)
		for tick in 10:
			await physics_frame
			if not player.IsGrabbing: break
		assert(not player.IsGrabbing and not player.is_on_floor())
		match family:
			"Verdant": assert(release.CurrentHealth == 10 and player.CurrentHealth == 4,str([release.CurrentHealth,player.CurrentHealth]))
			"Azure": assert(release.SlowRemaining > 0)
			"Umbra": assert(release.CurrentHealth < 12 and player.ThreatReduced)
		release.queue_free()
		await frames(30)
		assert(player.is_on_floor())
		if family != "Azure": assert(ground.CurrentHealth < 20)
		if family == "Cinder": assert(not is_instance_valid(hazard))
		if family == "Verdant": assert(player.CurrentHealth == 5)
		ground.queue_free()
		player.position = Vector2(470, 80)
		player.velocity = Vector2(180, 100)
		Input.action_press("grind")
		await frames(10)
		assert(player.IsGrinding)
		var contact = dummy(player, Vector2(14, 0), 12)
		await frames(4)
		assert(contact.CurrentHealth < 12)
		match family:
			"Cinder": assert(player.TrickArmor == 1)
			"Verdant": assert(player.SalvagePower > 0)
			"Solar": assert(player.velocity.x > 190)
			"Umbra": assert(contact.WeaknessRemaining > 0 and player.ThreatReduced)
		contact.queue_free()
		Input.action_release("grind")
		Input.action_press("ride_jump")
		await frames(6)
		Input.action_release("ride_jump")
		await frames(3)
		assert(not player.IsGrinding)
		print("Trick family passed: ", family)
	fixtures.queue_free()
	await finish("TRICK SMOKE PASSED")
