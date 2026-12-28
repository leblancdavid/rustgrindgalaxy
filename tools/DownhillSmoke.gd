extends "res://tools/MissionSmoke.gd"

func check_photo_grabs(rider,slope):
	var kit = load("res://tools/TrickFixtures.cs").new()
	current_scene.add_child(kit)
	var camera = root.get_camera_3d()
	var view = camera.get_parent()
	var hud = current_scene.get_node("Hud")
	for form in kit.Forms("Grab"):
		rider.ResetTransientState()
		kit.EquipForm(rider,"Grab",form,false)
		rider.position = slope.position+Vector2(421,slope.GetGroundYAt(421)-145)
		rider.velocity = Vector2(170,-20)
		await frames(6)
		Input.action_press("trick_grab")
		await frames(13)
		assert(rider.IsGrabbing and kit.CheckGrip(view,rider),str("Initial grip ",form))
		await tap(KEY_ESCAPE)
		assert(paused and kit.CheckGrip(view,rider))
		var location = rider.position
		var original = camera.transform
		var menu = current_scene.get_node("PauseMenu")
		menu.find_child("Photo",true,false).pressed.emit()
		var controls = menu.get_node("PhotoPanel/Controls")
		# A pose changes both arm rotations and piston lengths. Verify
		# the fingertips against the deck on Live, on exit and on resume.
		for i in 4:
			controls.get_node("Pose").pressed.emit()
			await physics_frame
		assert(controls.get_node("Pose").text=="Live" and kit.CheckGrip(view,rider),str("Live grip ",form))
		if form in [10,19]:
			var turn = "Right" if form==10 else "Left"
			for action in ["Zoom",turn,turn,turn,"Tilt","Light","Light"]:
				controls.get_node(action).pressed.emit()
			if form==19: controls.get_node("Light").pressed.emit()
			await capture("arcade-freeze-"+str(form))
		controls.get_node("Pose").pressed.emit()
		await tap(KEY_ESCAPE)
		assert(paused and rider.position==location and camera.transform.is_equal_approx(original))
		assert(not hud.visible and kit.CheckGrip(view,rider),str("Restored grip ",form))
		await tap(KEY_ESCAPE)
		assert(not paused and rider.IsGrabbing and kit.CheckGrip(view,rider),str("Resumed grip ",form))
		Input.action_release("trick_grab")
		await frames(4)
	print("Photo mode restored all ",kit.Forms("Grab")," grabs")

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	# Measure ground contact with scripted inputs even if the capture window gets keyboard focus.
	for action in ["ui_left","ui_right","ride_left","ride_right","ride_jump","grind"]:
		InputMap.action_erase_events(action)
		Input.action_release(action)
	var zones = ["Hills", "Desert", "Mountain", "Jungle"]
	# Include shared rolling ridges and the three new regional descents.
	if "--all-biomes" in OS.get_cmdline_user_args():
		zones.append_array(["Caves", "Underwater", "Ruins", "City", "Industrial", "Barrens", "SunDunes", "IceFjord"])
	for zone in zones:
		assert(fixtures.PrepareSlope(root.get_node("GameState"),zone))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		current_scene.get_node("Hud").hide()
		await frames(8)
		assert(fixtures.CheckDeck(current_scene))
		assert(current_scene.find_child("HillsideProps",true,false) != null)
		var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
		var grades = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.Downhill)
		var start = grades[0]
		# Move one real checkpoint into the middle of the grade for this fixture.
		var slope = grades[1]
		var beacon = get_nodes_in_group("route_beacons")[0]
		beacon.position = slope.position+Vector2(710,slope.GetGroundYAt(710))
		beacon.rotation = slope.GetGroundAngleAt(710)
		var approach = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.position.x == start.position.x-1280)[0]
		for tile in tiles:
			if tile.has_method("GetGroundYAt") and tile.NaturalGround:
				var bed = rock_bed(tile)
				assert(bed.get_aabb().size.y >= 1400)
				if DisplayServer.get_name() == "headless": continue
				var samples = {}
				var bottom = [0.0,0.0]
				for v in bed.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
					if v.z == 19:
						var x = roundi(v.x)
						samples[x] = minf(samples.get(x,INF),-v.y-1)
					if v.x <= 0: bottom[0] = maxf(bottom[0],-v.y)
					if v.x >= 1280: bottom[1] = maxf(bottom[1],-v.y)
				for x in range(0,1281,8):
					assert(samples.has(x) and is_equal_approx(samples[x],tile.GetGroundYAt(x)))
				for edge in 2:
					assert(bottom[edge] >= tile.GetGroundYAt(edge*1280)+1400)
		assert(current_scene.find_child("NaturalTrail",true,false) != null)
		assert(current_scene.find_child("TrailShoulder",true,false).multimesh.mesh is ArrayMesh)
		assert(approach.NaturalGround == (zone in ["Hills","Desert","Mountain","Jungle","Caves"]))
		if approach.NaturalGround:
			assert(not approach.get_children().any(func(n): return n.is_in_group("grind_rails")))
		var rider = current_scene.get_node("Player")
		var edge = current_scene.get_node("Hud/Edge")
		rider.GodMode = true
		if zone=="Mountain":
			# A 4 px drop at this gravity can settle exactly flush with a vertex.
			var gravity = rider.GravityScale
			rider.GravityScale = .78563517332077
			rider.position = approach.position+Vector2(12,approach.GetGroundYAt(12)-4)
			rider.velocity = Vector2.ZERO
			await frames(24)
			for tick in 60:
				if not Input.is_action_pressed("ui_right"): Input.action_press("ui_right")
				await physics_frame
			Input.action_release("ui_right")
			print("Flush ridge ",rider.position-approach.position," wall ",rider.is_on_wall()," floor ",rider.is_on_floor()," speed ",rider.velocity)
			assert(rider.position.x-approach.position.x>120 and rider.is_on_floor())
			rider.GravityScale = gravity
		# On manufactured approaches start on the runout after any rail line.
		var x_start = 12 if approach.NaturalGround else 1190
		# Use the beacon's 30 px respawn clearance for the entire descent.
		rider.position = approach.position + Vector2(x_start,approach.GetGroundYAt(x_start)-30)
		rider.velocity = Vector2.ZERO
		await frames(24)
		assert(rider.is_on_floor())
		Input.action_press("ui_right")
		var peak = 0.0
		var air = 0
		var shot = false
		var camera = root.get_camera_3d()
		var beam = camera.get_parent().get_node("Checkpoint/On/Beam")
		var beam_frames = 0
		var record = zone=="Hills" and "--motion" in OS.get_cmdline_user_args() and DisplayServer.get_name()!="headless"
		var tick = -1
		if DisplayServer.get_name() != "headless":
			check_layer_depth(camera.get_parent())
		var initial = check_backdrop_height(camera)
		var heights = initial
		# Follow one grove across the last grade. It should still respond
		# after the first two tiles have dropped by several screen heights.
		var last_grade = grades[2]
		var grove = camera.get_parent().get_node("NearRidge").get_child(roundi(last_grade.position.x/1280))
		var shoulder = Vector2.INF
		for i in 1650:
			await physics_frame
			assert(not edge.visible,str("False drop warning on ",zone," at ",rider.position))
			# Losing window focus clears held actions during a long capture.
			if not Input.is_action_pressed("ui_right"):
				print(zone," restoring right input at tick ",i)
				Input.action_press("ui_right")
			heights = check_backdrop_height(camera,heights)
			if rider.position.x >= last_grade.position.x and not shoulder.is_finite():
				shoulder = Vector2(camera.position.y,projected(camera,grove.global_position).y)
			peak = max(peak,rider.velocity.x)
			var dx = rider.position.x-beacon.position.x
			# The Barrens boost can carry the board 172.5 px in the 23
			# ticks needed for the uplink shot. Check the entire deployment.
			if beacon.Activated and (dx<155 or beam_frames<24):
				if beam_frames==0: assert(dx<16,zone+" checkpoint activated late")
				check_beam(beacon,beam,camera)
				beam_frames += 1
				# A still capture advances a tick. Keep clip sampling at 30 Hz.
				if beam_frames==23 and not record: await capture("uplink-"+zone)
			if record and dx > -85 and tick<59:
				tick += 1
				if tick%2==0: await motion_frame("signal",0,tick)
			if not rider.is_on_floor():
				if air < 4: print("Lost contact ",rider.position-start.position," v ",rider.velocity," snap ",rider.floor_snap_length," idx ",current_scene.SegmentIndex)
				air += 1
			if not shot and rider.position.x > start.position.x+1540:
				shot = true
				await capture(zone)
			if rider.position.x > start.position.x+3850:
				await capture("runout-" + zone)
				break
		Input.action_release("ui_right")
		var drop = initial.x-heights.x
		var drift = heights.y-initial.y
		print(zone," distance ",rider.position.x-start.position.x," peak ",peak," airborne frames ",air," camera drop ",drop," skyline rise ",drift)
		assert(rider.position.x > start.position.x+3840 and peak > 290 and air == 0)
		assert(drop > 300 and drift > .14*drop and drift < .30*drop)
		var grove_rise = projected(camera,grove.global_position).y-shoulder.y
		assert(grove_rise > .5*(shoulder.x-camera.position.y),str(zone," final ridge rise ",grove_rise))
		assert(beam_frames>=24,str(zone," beam checked for ",beam_frames," ticks"))
		if zone=="Mountain" and "--photo-grabs" in OS.get_cmdline_user_args():
			await check_photo_grabs(rider,slope)
		root.get_node("GameState").FailActiveMission()
	fixtures.queue_free()
	await finish("DOWNHILL SMOKE PASSED")
