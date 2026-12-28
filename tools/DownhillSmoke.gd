extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	var zones = ["Hills", "Desert", "Mountain", "Jungle"]
	# Also check the other planet starts that use the rolling ridge profile.
	if "--all-biomes" in OS.get_cmdline_user_args():
		zones.append_array(["Caves", "Underwater", "Ruins", "City", "Industrial"])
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
		rider.GodMode = true
		# On manufactured approaches start on the runout after any rail line.
		var x_start = 12 if approach.NaturalGround else 1190
		rider.position = approach.position + Vector2(x_start,approach.GetGroundYAt(x_start)-4)
		rider.velocity = Vector2.ZERO
		await frames(12)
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
		for i in 1650:
			await physics_frame
			# Losing window focus clears held actions during a long capture.
			if not Input.is_action_pressed("ui_right"):
				print(zone," restoring right input at tick ",i)
				Input.action_press("ui_right")
			heights = check_backdrop_height(camera,heights)
			peak = max(peak,rider.velocity.x)
			var dx = rider.position.x-beacon.position.x
			if beacon.Activated and dx<155:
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
		assert(drop > 300 and drift > 0 and drift < 11)
		assert(beam_frames>22)
		root.get_node("GameState").FailActiveMission()
	fixtures.queue_free()
	await finish("DOWNHILL SMOKE PASSED")
