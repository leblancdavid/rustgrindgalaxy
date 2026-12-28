extends "res://tools/MissionSmoke.gd"

func check_wake():
	if DisplayServer.get_name()=="headless": return
	var mesh = root.get_camera_3d().get_parent().get_node("AttackGeometry").mesh
	var arrays = mesh.surface_get_arrays(0)
	var vertices = arrays[Mesh.ARRAY_VERTEX]
	var uv = arrays[Mesh.ARRAY_TEX_UV]
	var brushes = arrays[Mesh.ARRAY_TEX_UV2]
	# Follow the two textured strips from the deck back through the jump.
	# Each bend must share both corners and the texture coordinate.
	var strips = 0
	var joins = 0
	var last = -1
	for i in range(0,vertices.size(),3):
		if brushes[i].x != 1 or vertices[i].z >= 16 or uv[i].y != -1: continue
		if is_zero_approx(uv[i].x):
			strips += 1
		else:
			assert(last >= 0 and uv[last+2].x == uv[i].x)
			assert(vertices[last+2] == vertices[i+1] and vertices[last+4] == vertices[i])
			joins += 1
		last = i
	assert(strips == 2 and joins >= 12)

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
	var shoulders = root.get_camera_3d().get_parent().get_node("Rider/Torso")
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
	# The rider also lands at spawn. Measure this landing from first
	# contact through the bottom of the stroke, rebound and idle band.
	var contact_height = shoulders.position.y
	await frames(2)
	var low = shoulders.position.y
	assert(low < contact_height-.6 and low < -1.2)
	await frames(4)
	var dust = root.get_camera_3d().get_parent().get_node("SmokeGeometry").mesh
	assert(dust.get_surface_count()==1)
	assert(shoulders.position.y>low+.8)
	await capture("touchdown")
	await frames(6)
	assert(shoulders.position.y>1.3)
	await frames(18)
	assert(absf(shoulders.position.y-1)<.5)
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
	var camera = root.get_camera_3d()
	var initial_y = camera.position.y
	var rise = 0.0
	Input.action_release("ride_jump")
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	rider.velocity.x = 120
	var incoming = 0.0
	for i in 100:
		if rider.is_on_floor(): break
		check_backdrop_height(camera)
		rise = maxf(rise,camera.position.y-initial_y)
		incoming = rider.velocity.x
		await physics_frame
	assert(rider.is_on_floor() and rider.LastLandingPerfect)
	assert(rider.RepeatSlot == -1 and rider.NextRepeatPower == 1)
	assert(rise > 8 and rise < 85)
	assert(is_equal_approx(rider.velocity.x, incoming + rider.PerfectSpeedBonus))
	assert(current_scene.get_node("Hud/Notice").text.contains("Perfect landing"))
	await capture("perfect")

	# Only a charge started before the edge can use the shared button's grace window.
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
	var gap = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.CrossingHint != "")[0]
	for edge in ["early release", "late release", "air trick"]:
		rider.ResetTransientState()
		rider.position = gap.position + Vector2(60,154)
		rider.velocity = Vector2.ZERO
		await frames(24)
		assert(rider.is_on_floor())
		if edge != "air trick": ride_button(JOY_BUTTON_A,true)
		ride_button(JOY_BUTTON_DPAD_RIGHT,true)
		for i in 240:
			await physics_frame
			if not rider.is_on_floor(): break
		ride_button(JOY_BUTTON_DPAD_RIGHT,false)
		assert(not rider.is_on_floor())
		if edge == "air trick":
			ride_button(JOY_BUTTON_A,true)
			await frames(2)
			ride_button(JOY_BUTTON_A,false)
			assert(rider.ActiveTrickKey == 1 and rider.JumpCharge == 0)
			continue
		assert(rider.JumpCharge > 0)
		await frames(9 if edge == "late release" else 3)
		ride_button(JOY_BUTTON_A,false)
		await frames(2)
		assert(rider.ActiveTrickKey == 0)
		if edge == "late release":
			assert(rider.velocity.y > 0)
		else:
			assert(rider.velocity.y < -200)
			await frames(10)
			assert(root.get_camera_3d().global_position.x > rider.position.x + 80)
			check_wake()
			# Let the collected mineral clear the helmet before photographing the wake.
			await frames(15)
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
	# A descending rail ends directly on the deck. Check the first frame off it.
	rider.ResetTransientState()
	var ramp = load("res://scenes/world/GrindRail.tscn").instantiate()
	ramp.Width = 120
	ramp.rotation = deg_to_rad(12)
	ramp.position = Vector2(240,floor_y + rider.get_node("BoardContact").position.y) - Vector2(60,0).rotated(ramp.rotation)
	current_scene.add_child(ramp)
	rider.position = ramp.StartPoint + Vector2(10,-9)
	rider.velocity = Vector2(230,20)
	Input.action_press("grind")
	await frames(3)
	Input.action_release("grind")
	assert(rider.IsGrinding and rider.RepeatSlot == 1)
	for i in 60:
		if not rider.IsGrinding: break
		await physics_frame
	assert(not rider.IsGrinding and rider.is_on_floor() and rider.NextRepeatPower == 1)
	# A fast descent can catch the very end of the same rail during the landing sweep.
	await frames(15)
	rider.ResetTransientState()
	rider.position = Vector2(ramp.EndPoint.x - 4, floor_y - 30)
	rider.velocity = Vector2.ZERO
	await frames(2)
	var before = rider.TrickStartSequence
	rider.velocity = Vector2(150,1850)
	Input.action_press("grind")
	await frames(1)
	Input.action_release("grind")
	assert(rider.TrickStartSequence == before + 1 and not rider.IsGrinding)
	assert(rider.is_on_floor() and rider.NextRepeatPower == 1)
	fixtures.queue_free()
	await finish("RIDING SMOKE PASSED")
