extends "res://tools/MissionSmoke.gd"

# Windowed stress case. Hold the camera and the six targets in place while
# live shots, blasts and elemental hits contend for the same effects budget.
func run():
	assert(DisplayServer.get_name() != "headless")
	var route = load("res://tools/RouteFixtures.cs").new()
	var options = load("res://tools/MobFixtures.cs").new()
	root.add_child(route)
	root.add_child(options)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(30)
	Engine.max_fps = 0
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	root.scaling_3d_scale = 1.0
	root.msaa_3d = Viewport.MSAA_4X
	options.SetVisualOptions(false)
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	# Pause just the rider's movement. CanProcess() must stay true for
	# the normal camera, impact timers and projectile trails to advance.
	rider.set_physics_process(false)
	rider.position = Vector2(420,50)
	rider.velocity = Vector2.ZERO
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	for enemy in get_nodes_in_group("mobs"): enemy.process_mode = Node.PROCESS_MODE_DISABLED
	var victims = []
	for i in 6:
		victims.append(dummy(rider, Vector2(92+64*(i%3), -22+112*(i/3)), 10000))
	var view = root.get_camera_3d().get_parent()
	var smoke = view.get_node("SmokeGeometry").mesh
	var blast = preload("res://scenes/effects/ExplosionEffect.tscn")
	var start = rider.position
	# Begin all three passes on the same settled lens after the arrival flyby.
	await frames(120)
	assert(not view.get_node("CourierShuttle").visible)
	assert(absf(root.get_camera_3d().size-400)<.05)
	var focus = root.get_camera_3d().global_position
	print(RenderingServer.get_video_adapter_name(), " ", root.size)
	for run_index in 3:
		var timings = []
		var draws = 0
		var rounds = 0
		var last = Time.get_ticks_usec()
		for tick in 300:
			if tick % 15 == 0:
				for i in 5:
					var shot = options.SampleShot(actors, start+Vector2(-200,-94+46*i), i, rider)
					shot.MaxLifetime = 1.18
			if tick % 18 == 0:
				for i in 3:
					var effect = blast.instantiate()
					actors.add_child(effect)
					effect.global_position = start+Vector2(-125+i*138, -88+91*((tick/18+i)%3))
			if tick % 15 == 8:
				for i in 6:
					assert(options.HitFrom(rider, victims[i], i, 1 if i%2==0 else -1))
			await process_frame
			var now = Time.get_ticks_usec()
			if tick >= 60: timings.append((now-last)*.001)
			last = now
			draws = maxi(draws, int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)))
			rounds = maxi(rounds, get_node_count_in_group("hostile_bullets"))
		timings.sort()
		assert(start.is_equal_approx(rider.position))
		assert(root.get_camera_3d().global_position.distance_to(focus) < .05)
		assert(smoke.get_surface_count() == 1 and rounds >= 20)
		var plumes = smoke.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()/6
		assert(plumes == 96)
		print("Run ", run_index+1, " p50/95/99 ms ", [timings[119], timings[227], timings[237]],
			" peak draws ", draws, " peak rounds ", rounds, " final plumes ", plumes)
		if run_index == 0: await capture("effect-volley")
		await frames(156)
		assert(get_node_count_in_group("hostile_bullets") == 0)
		assert(smoke.get_surface_count() == 0 and view.get_node("ImpactGeometry").mesh.get_surface_count() == 0)
	route.queue_free()
	options.queue_free()
	await finish("EFFECT BENCHMARK PASSED")
