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
	# Let the delivery beam clear the deck before comparing contact shadows.
	await frames(120)
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	# Jump timings and the camera travel below assume standard gravity.
	# PrepareCrossings also rolls destinations with low gravity.
	rider.GravityScale = 1.0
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
	assert(low < contact_height-.6 and low < -1.2,str([contact_height,low]))
	await frames(4)
	var dust = root.get_camera_3d().get_parent().get_node("SmokeGeometry").mesh
	assert(dust.get_surface_count()==1)
	if DisplayServer.get_name()!="headless":
		var data = dust.surface_get_arrays(0)
		var vertices = data[Mesh.ARRAY_VERTEX]
		var tangents = data[Mesh.ARRAY_TANGENT]
		var rolling = 0
		for i in range(0,vertices.size(),6):
			var across = vertices[i+4]-vertices[i]
			var down = vertices[i+1]-vertices[i]
			var axis = Vector3(tangents[i*4],tangents[i*4+1],tangents[i*4+2])
			assert(axis.dot(across.normalized())>.99)
			if down.length()<.65*across.length() and absf(axis.x)>.96: rolling+=1
		assert(rolling>0,"Landing dust should spread along the deck")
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

	# Separate the momentum multiplier from the flat perfect-trick bonus.
	var tall = shoulders.position.y
	Input.action_press("ride_jump")
	await frames(32)
	assert(shoulders.position.y<tall-3)
	await capture("jump-anticipation")
	var camera = root.get_camera_3d()
	var initial = check_backdrop_height(camera)
	var heights = initial
	var ridge = camera.get_parent().get_node("NearRidge").get_child(current_scene.SegmentIndex)
	var treeline = projected(camera,ridge.global_position).y
	var rise = 0.0
	Input.action_release("ride_jump")
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	rider.velocity.x = 120
	var incoming = 0.0
	var drive = 1.0
	for i in 100:
		if rider.is_on_floor(): break
		heights = check_backdrop_height(camera,heights)
		rise = maxf(rise,heights.x-initial.x)
		if heights.x-initial.x > 8:
			var near_drop = treeline-projected(camera,ridge.global_position).y
			var far_drop = initial.y-heights.y
			assert(near_drop > (heights.x-initial.x)*.5 and near_drop > far_drop and far_drop > 0)
		incoming = rider.velocity.x
		drive = 1+rider.MomentumBonus
		await physics_frame
	assert(rider.is_on_floor() and rider.LastLandingPerfect)
	assert(rider.RepeatSlot == -1 and rider.NextRepeatPower == 1)
	assert(rise > 8 and rise < 85,str("Camera rise: ",rise))
	assert(1+rider.MomentumBonus>drive)
	assert(is_equal_approx(rider.velocity.x, incoming*(1+rider.MomentumBonus)/drive + rider.PerfectSpeedBonus))
	var landing = current_scene.get_node("Hud/Style")
	assert(landing.visible and landing.accessibility_name.contains("PERFECT") and landing.accessibility_name.contains("+"))
	assert(not current_scene.get_node("Hud/Notice").text.contains("Perfect landing"))
	await capture("perfect")

	# Complete two different moves under the normal gravity clock.
	rider.velocity = Vector2.ZERO
	await frames(10)
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	await frames(28)
	Input.action_press("trick_grab")
	await frames(3)
	Input.action_release("trick_grab")
	for i in 60:
		if rider.is_on_floor(): break
		await physics_frame
	var chain = current_scene.get_node("Hud/Style")
	assert(rider.LastLandingPerfect and chain.visible and chain.text.contains("Kickflip") and
		chain.text.contains("grab") and chain.text.ends_with("×2"),chain.text)
	await frames(5)
	await capture("arcade-chain")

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
		var warned = false
		for i in 240:
			await physics_frame
			var signpost = current_scene.get_node("Hud/Edge")
			if signpost.visible and signpost.text=="DROP AHEAD" and rider.is_on_floor(): warned = true
			if not rider.is_on_floor(): break
		ride_button(JOY_BUTTON_DPAD_RIGHT,false)
		assert(not rider.is_on_floor() and warned)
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
	for i in 65:
		if current_scene.get_node("Hud/Edge").visible: break
		await physics_frame
	assert(rider.IsGrinding and current_scene.get_node("Hud/Edge").text=="RAIL END")
	await capture("arcade-rail-end")
	Input.action_release("grind")
	# A descending rail ends directly on the deck. Check the first frame off it.
	rider.ResetTransientState()
	var ramp = load("res://scenes/world/GrindRail.tscn").instantiate()
	ramp.Width = 120
	ramp.rotation = deg_to_rad(12)
	ramp.position = Vector2(240,floor_y + rider.get_node("BoardContact").position.y) - Vector2(60,0).rotated(ramp.rotation)
	var view = camera.get_parent()
	var index = view.get_child_count()
	current_scene.add_child(ramp)
	var ramp_model = view.get_child(index)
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
	if DisplayServer.get_name() != "headless":
		# Clear the static test span before the flat-deck landing.
		ramp_model.queue_free()
		ramp.queue_free()
		await check_sweep(rider,floor_y)
	fixtures.queue_free()
	await finish("RIDING SMOKE PASSED")

func check_sweep(rider,floor_y):
	# Drop into an unsocketed flip to isolate the two strokes from the
	# full-kit Ollie burst and Rocket Kick. Keep the original speed test above.
	var kit = load("res://tools/TrickFixtures.cs").new()
	root.add_child(kit)
	await frames(65)
	rider.ResetTransientState()
	kit.EquipForm(rider,"Flip",0,false)
	rider.position = Vector2(105,floor_y-235)
	rider.velocity = Vector2.ZERO
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	assert(rider.IsFlipping)
	for i in 90:
		if rider.is_on_floor(): break
		await physics_frame
	assert(rider.is_on_floor() and rider.LastLandingPerfect)
	var at = rider.position
	await frames(8)
	var mesh = root.get_camera_3d().get_parent().get_node("AttackGeometry").mesh
	var arrays = mesh.surface_get_arrays(0)
	var points = arrays[Mesh.ARRAY_VERTEX]
	var brushes = arrays[Mesh.ARRAY_TEX_UV2]
	var tips = {}
	for i in points.size():
		if brushes[i].x != 1 or points[i].z != 16: continue
		var dx = points[i].x-at.x
		if absf(dx)>45 and is_equal_approx(points[i].y+at.y,13):
			tips[signf(dx)] = true
	assert(tips.size()==2)
	await capture("perfect-sweep")
	kit.queue_free()
