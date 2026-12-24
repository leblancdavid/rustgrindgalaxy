extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareCrossings(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(30)
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	assert(rider.is_on_floor())
	var floor_y = rider.position.y
	var contact = current_scene.find_child("RiderContact",true,false)
	var deck = current_scene.find_child("PlatformLip",true,false)
	assert(contact is Decal and contact.cull_mask & deck.layers)
	assert(not contact.cull_mask & current_scene.find_child("EnergyBoard",true,false).layers)
	# Isolate contact spray from the perfect-landing attack below.
	rider.position.y -= 72
	rider.velocity = Vector2(0, 210)
	await frames(2)
	assert(not rider.is_on_floor())
	if DisplayServer.get_name() != "headless":
		paused = true
		contact.hide()
		await capture("jump-no-contact")
		contact.show()
		await capture("jump-contact")
		paused = false
	for i in 45:
		if rider.is_on_floor(): break
		await physics_frame
	assert(rider.is_on_floor())
	await frames(6)
	await capture("touchdown")
	await frames(24)
	# An early tap must expire. A tap just before touchdown must launch once.
	for early in [true, false]:
		Input.action_press("ride_jump")
		await frames(20)
		Input.action_release("ride_jump")
		await frames(4)
		assert(rider.velocity.y < 0)
		for i in 90:
			if rider.velocity.y > 0 and (early or rider.position.y > floor_y - 18): break
			await physics_frame
		assert(not rider.is_on_floor())
		Input.action_press("ride_jump")
		await frames(1)
		Input.action_release("ride_jump")
		await frames(8)
		if not early: assert(rider.velocity.y < 0)
		await frames(45)
		assert(rider.is_on_floor() and rider.JumpCharge == 0)

	# A level moving flip earns the bonus once, on contact.
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	rider.velocity.x = 120
	var incoming = 0.0
	for i in 100:
		if rider.is_on_floor(): break
		incoming = rider.velocity.x
		await physics_frame
	assert(rider.is_on_floor() and rider.LastLandingPerfect)
	assert(is_equal_approx(rider.velocity.x, incoming + rider.PerfectSpeedBonus))
	assert(current_scene.get_node("Hud/Notice").text.contains("Perfect landing"))
	await capture("perfect")

	# Charge through the edge, then release inside or outside the grace window.
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
	var gap = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.CrossingHint != "")[0]
	for late in [false, true]:
		rider.ResetTransientState()
		rider.position = gap.position + Vector2(60,154)
		rider.velocity = Vector2.ZERO
		await frames(24)
		assert(rider.is_on_floor())
		Input.action_press("ride_jump")
		Input.action_press("ui_right")
		for i in 240:
			await physics_frame
			if not rider.is_on_floor(): break
		Input.action_release("ui_right")
		assert(not rider.is_on_floor() and rider.JumpCharge > 0)
		await frames(9 if late else 3)
		Input.action_release("ride_jump")
		await frames(2)
		if late:
			assert(rider.velocity.y > 0)
		else:
			assert(rider.velocity.y < -200)
			await frames(10)
			assert(root.get_camera_3d().global_position.x > rider.position.x + 80)
			await capture("edge-jump")

	# Descend just below a rail, beyond its normal underside tolerance.
	rider.ResetTransientState()
	rider.position = Vector2(160, 20)
	rider.velocity = Vector2(0, 10)
	await frames(2)
	var rail = load("res://scenes/world/GrindRail.tscn").instantiate()
	rail.Width = 320
	rider.velocity.x = 260
	rail.position = rider.get_node("BoardContact").global_position - Vector2(0, rail.SnapDistanceBelow + 1)
	current_scene.add_child(rail)
	Input.action_press("grind")
	await frames(2)
	assert(rider.IsGrinding)
	await frames(24)
	assert(rider.IsGrinding)
	await capture("rail-contact")
	Input.action_release("grind")
	fixtures.queue_free()
	await finish("RIDING SMOKE PASSED")
