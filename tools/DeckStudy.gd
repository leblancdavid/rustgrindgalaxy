extends "res://tools/MissionSmoke.gd"

# Use a second lens for the guide. Timing runs use the player's normal camera
# throughout, without any image readbacks.
const STOPS := ["Foundry","Augments","Bridge","Systems","Hangar"]

func run():
	assert(DisplayServer.get_name() != "headless" and root.size == Vector2i(1920,1080))
	var args = OS.get_cmdline_user_args()
	var timings = "--timings" in args
	var motion = "--motion" in args
	var refit = "--refit" in args
	var campaign = "--campaign" in args
	assert(not (timings and (motion or refit or campaign)) and not (refit and campaign))
	var prefix = "refit" if refit else ("campaign-bench" if campaign else "bench")
	if refit:
		var fixture = load("res://tools/TrickFixtures.cs").new()
		assert(fixture.FitDeck(root.get_node("GameState")))
		fixture.free()
	elif campaign:
		# Load a paid hull upgrade with no ollie upgrades from the staged save.
		var fixture = load("res://tools/CampaignFixtures.cs").new()
		assert(fixture.StageExploration(root.get_node("GameState")))
		fixture.free()
	if timings:
		Engine.max_fps = 0
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	root.scaling_3d_scale = 1.0
	root.msaa_3d = Viewport.MSAA_4X
	print(RenderingServer.get_video_adapter_name(), " ", root.size)
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames(60)
	var ship = current_scene.get_node("Deck")
	if refit or campaign: check_refit(ship.get_node("ShipInterior"),campaign)
	var player = ship.get_node("Player")
	var camera = root.get_camera_3d()
	var lens: Camera3D
	if not timings:
		lens = Camera3D.new()
		lens.environment = camera.environment
		lens.near = camera.near
		lens.far = camera.far
		lens.fov = rad_to_deg(2*atan(156./2400.))
		ship.add_child(lens)
	for i in STOPS.size():
		var bay = STOPS[i]
		var goal = station_stop(bay)
		player.position = goal
		player.velocity = Vector2.ZERO
		await frames(60)
		assert(player.position.distance_to(goal)<.1 and ship.get_node("UseStation").visible)
		assert(absf(camera.position.x-goal.x)<.1)
		if timings:
			await measure(bay)
			continue
		lens.transform = camera.transform
		lens.position.y -= 43
		lens.make_current()
		await frames(8)
		await capture(prefix+"-"+bay.to_lower())
		if motion:
			for tick in 120:
				await physics_frame
				if tick%2: continue
				await RenderingServer.frame_post_draw
				var image = root.get_texture().get_image().get_region(Rect2i(84,96,1752,744))
				image.resize(876,372,Image.INTERPOLATE_LANCZOS)
				var path = "user://smoke-%s-%d-%02d.png"%[prefix,i,tick/2]
				assert(image.save_png(path)==OK)
		camera.make_current()
	if refit:
		var hangar = ship.get_node("ShipInterior/Hangar")
		await check_clearance(hangar,camera)
		root.size = Vector2i(960,540)
		await frames(8)
		assert(root.size==Vector2i(960,540))
		await capture("refit-docked-540p")
		await check_clearance(hangar,camera)
	await finish("DECK STUDY PASSED")

func check_refit(deck,campaign):
	var systems = deck.get_node("Systems")
	var levels = [3,0] if campaign else [5,5]
	for side in 2:
		var meter = "Hull" if side==0 else "Ollie"
		var fitting = "Armor" if side==0 else "Reactor"
		for i in 5: assert(systems.get_node(meter+str(i)).is_visible_in_tree()==(i<levels[side]))
		for i in 3:
			var coil = systems.get_node(fitting+str(i))
			assert(coil.is_visible_in_tree())
			var bar = systems.get_node(meter+str(2*i)).get_child(0)
			var a = coil.global_transform*coil.get_aabb()
			var b = bar.global_transform*bar.get_aabb()
			assert(a.end.x<b.position.x or b.end.x<a.position.x)
	var tug = deck.get_node("Hangar/Equipment")
	assert(is_equal_approx(tug.scale.x,1.24 if campaign else 1.4) and tug.is_visible_in_tree())
	assert(deck.get_node("Hangar/ReturnedCargo/Canisters").is_visible_in_tree()==(not campaign))
	assert(not deck.get_node("Hangar/InTransit").visible)
	assert(deck.get_node("Augments/Equipment").scale.is_equal_approx(Vector3.ONE))

func check_clearance(hangar,camera):
	# The ship bobs nine times in five swings. Sample the combined cycle so
	# the tail passes the cargo at several heights, using the riding camera.
	var hull = hangar.get_node("Equipment/Drillship")
	var cutter = hangar.get_node("Equipment/Auger")
	var cases = hangar.get_node("ReturnedCargo/Canisters")
	var top = INF
	for v in cases.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
		top = minf(top,camera.unproject_position(cases.to_global(v)).y)
	var bottom = -INF
	var vertices = hull.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var flights = cutter.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	for sample in 5*64:
		await frames(6)
		for v in hull.global_transform*vertices:
			bottom = maxf(bottom,camera.unproject_position(v).y)
		for v in cutter.global_transform*flights:
			bottom = maxf(bottom,camera.unproject_position(v).y)
	# Camera projection returns canvas coordinates. Measure in window pixels.
	var gap = (top-bottom)*root.get_final_transform().y.y
	print("Hangar clearance at ",root.size.y,"p: ",gap," px")
	assert(gap>=2.)

func measure(bay):
	var times = []
	var draws = 0
	var primitives = 0
	await process_frame
	var prior = Time.get_ticks_usec()
	for tick in 240:
		await process_frame
		var now = Time.get_ticks_usec()
		times.append((now-prior)*.001)
		prior = now
		draws = maxi(draws,int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)))
		primitives = maxi(primitives,int(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)))
	times.sort()
	print("SAMPLE ",bay," ",JSON.stringify({"p50":times[119],"p95":times[227],"max":times.back(),
		"samples":times.size(),"slow":times.filter(func(t): return t>1000./60).size(),
		"draws":draws,"primitives":primitives}))
