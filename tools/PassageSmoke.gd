extends "res://tools/MissionSmoke.gd"

func check_bridge_clearance(tile):
	if DisplayServer.get_name() == "headless": return
	var camera = root.get_camera_3d()
	var view = camera.get_parent()
	var helmet = view.get_node("Rider").find_child("Visor",true,false).get_parent()
	var crown = camera.unproject_position(helmet.to_global(Vector3(0,8,0))).y
	var bottom = -INF
	var ground = tile.GetGroundYAt(0)
	for part in view.get_children():
		if not part is MeshInstance3D: continue
		var x = part.position.x-tile.position.x
		if part.get_meta("fixture","") == "DeckStrip" and x > 320 and x < 960:
			assert(-part.position.y >= tile.position.y+ground)
		if x != 0 or part.mesh.resource_name != "PlatformLip": continue
		for v in part.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
			if -v.y < ground-10 and v.z >= 0:
				bottom = maxf(bottom,camera.unproject_position(part.to_global(v)).y)
	assert(is_finite(bottom) and bottom < crown, "Bridge overlaps the helmet at ride height")

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PreparePassages(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	assert(fixtures.CheckDeck(current_scene))
	var view = root.get_camera_3d().get_parent()
	var cascade = current_scene.find_child("Cascade",true,false)
	var gates = current_scene.find_children("PhaseField","MeshInstance3D",true,false)
	assert(gates.size() == 2 and gates[0].material_override == gates[1].material_override)
	for gate in gates:
		assert(gate.get_parent().get_node("PhaseRim").multimesh.instance_count >= 16)
		assert(gate.get_parent().get_node("FieldCoils").multimesh.instance_count == 12)
	var lift = current_scene.find_child("LiftCar",true,false)
	var hatch = current_scene.find_child("HatchPanel",true,false)
	assert(lift.get_node("GuideRollers").cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_ON)
	assert(hatch.get_node("HatchHinge").multimesh.instance_count > 0)
	var hollow = current_scene.find_child("Hollow",true,false)
	assert(hollow.material_override.get_shader_parameter("finish_layer") == 7.0)
	assert(hollow.get_aabb().end.x > 960 and hollow.get_aabb().end.z + hollow.position.z < -15)
	assert(current_scene.find_child("ServiceBays",true,false).multimesh.instance_count > 0)
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	for reduced in [true,false]:
		options.SetVisualOptions(reduced)
		await frames(3)
		for field in [cascade,gates[0]]:
			assert((field.material_override.get_shader_parameter("clock") == 0.0) == reduced)
	var rider = current_scene.get_node("Player")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	check_rock_gap(tiles[6],fixtures.Gaps(current_scene)[0])
	var bridge = rock_bed(tiles[7])
	assert(current_scene.find_child("CliffFoot",true,false).multimesh.instance_count > 10)
	assert(rock_bed(tiles[1]).get_aabb().size.y > 1900)
	assert(rock_bed(tiles[5]).get_aabb().size.y > 1550)
	# The lower floor stays under the bridge, leaving its headroom unobstructed.
	assert(bridge.get_aabb().end.y <= -160)
	# Try the upper path before riding the same hatch into the cache.
	rider.position = tiles[5].position + Vector2(70,160)
	await frames(10)
	Input.action_press("ui_right")
	Input.action_press("ride_jump")
	for tick in 120:
		await physics_frame
		if rider.position.x-tiles[5].position.x>=292: break
	Input.action_release("ride_jump")
	# Holding right in the air can trigger a slide and remount before the exit.
	for tick in 240:
		await physics_frame
		if rider.position.x-tiles[5].position.x>740: break
	assert(rider.position.x-tiles[5].position.x>740 and rider.position.y-tiles[5].position.y<170, str(rider.position-tiles[5].position))
	assert(tiles[5].Travel == 0)
	Input.action_release("ui_right")
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = tiles[1].position + Vector2(80,160)
	await frames(10)
	Input.action_press("ui_right")
	var camera = root.get_camera_3d()
	var heights = check_backdrop_height(camera)
	for index in range(1,6):
		var tile = tiles[index]
		var seen = false
		var passed_mouth = false
		for tick in 600:
			await physics_frame
			heights = check_backdrop_height(camera,heights)
			var p = rider.position-tile.position
			if not seen and [false,p.y>300,tile.Travel>.4,abs(rider.rotation)>3,p.x>690,p.y>330][index]:
				seen = true
				if index == 5:
					# Held direction spins the rider head-first toward the chamber floor.
					var center = view.get_node("Rider").position
					var board = view.get_node("EnergyBoard").position
					assert(-center.y + 12 < tile.position.y + tile.GetGroundYAt(p.x))
					assert(center.distance_to(board) > 16 and center.distance_to(board) < 32)
				await capture("passage-"+str(index))
			if index == 5 and not passed_mouth and p.x >= 849:
				passed_mouth = true
				await capture("hollow-exit")
			if p.x>1230: break
		print("Passage ",index," exit ",rider.position-tile.position," activated ",seen)
		assert(seen and rider.position.x-tile.position.x>1230)
		if index == 5: assert(passed_mouth)
		assert(abs(rider.position.y-tile.position.y-tile.GetGroundYAt(1240))<12)
	Input.action_release("ui_right")
	# Photograph the exposed cliff and the lower bridge deck without message
	# overlays. Repositioning skips the time the crossing prompt takes to fade.
	current_scene.get_node("Hud").hide()
	rider.ResetTransientState()
	rider.position = tiles[6].position+Vector2(640,190)
	rider.velocity = Vector2.ZERO
	await frames(8)
	await capture("rock-gap")
	for tick in 120:
		await physics_frame
		if rider.position.y-tiles[6].position.y >= 526: break
	assert(rider.position.y-tiles[6].position.y >= 526)
	await capture("rock-fall")
	var up = root.get_camera_3d().basis.y
	var edge = up.dot(view.get_node("ForegroundFringe").position)
	assert(edge <= up.y*(view.get_node("Rider").position.y+20.01))
	rider.ResetTransientState()
	# Ride under the upper slab, with a pier directly behind the rider.
	rider.position = tiles[7].position+Vector2(380,160)
	rider.velocity = Vector2.ZERO
	await frames(10)
	assert(rider.is_on_floor() and abs(rider.position.y-tiles[7].position.y-164) < 2)
	Input.action_press("ui_right")
	for tick in 90:
		await physics_frame
		assert(rider.is_on_floor() and abs(rider.position.y-tiles[7].position.y-164) < 2)
		if rider.position.x > tiles[7].position.x+426: break
	Input.action_release("ui_right")
	assert(rider.position.x > tiles[7].position.x+426)
	check_bridge_clearance(tiles[7])
	await capture("rock-bridge")
	rider.ResetTransientState()
	rider.position = tiles[8].position+Vector2(-55,146)
	rider.velocity = Vector2.ZERO
	await frames(15)
	assert(rider.is_on_floor() and tiles[8].Transition)
	await capture("rock-transition")
	Input.action_press("ui_right")
	for tick in 75:
		await physics_frame
		assert(rider.is_on_floor())
		if rider.position.x > tiles[8].position.x+50: break
	Input.action_release("ui_right")
	assert(rider.position.x > tiles[8].position.x+50)
	fixtures.queue_free()
	await finish("PASSAGE SMOKE PASSED")
