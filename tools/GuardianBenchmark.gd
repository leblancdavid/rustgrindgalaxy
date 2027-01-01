extends "res://tools/MissionSmoke.gd"

# Time the moving rigs in their campaign arenas and the six earned miniatures
# together. Keep loading, rewards, saving and screenshot readbacks out of the sample.
func run():
	assert(DisplayServer.get_name() != "headless" and "--campaign" in OS.get_cmdline_user_args())
	Engine.max_fps = 0
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	root.scaling_3d_scale = 1.0
	root.msaa_3d = Viewport.MSAA_4X
	print(RenderingServer.get_video_adapter_name(), " ", root.size)
	var state = root.get_node("GameState")
	var fixture = load("res://tools/CampaignFixtures.cs").new()
	root.add_child(fixture)
	for sector in 6:
		assert(fixture.StageGuardian(state,sector,true))
		change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
		await scene_changed
		await open_bridge()
		var launch = current_scene.get_node(MENU+"Actions/LaunchButton")
		assert(launch.text == "Follow the signal" and not launch.disabled)
		launch.pressed.emit()
		await scene_changed
		var rider = current_scene.get_node("Player")
		var boss = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors/Guardian")
		rider.GodMode = true
		await frames(100)
		rider.position = boss.position + Vector2(-110,85)
		await frames(20)
		assert(boss.Engaged and not boss.Enraged and boss.Sector == sector)
		await measure("guardian-"+str(sector),boss,rider)
		boss.TakeDamage(boss.MaxHealth,rider)
		await frames(4)
		current_scene.TryCompleteMission()
		assert(current_scene.IsMissionComplete() and fixture.CheckStory(state,21))
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames(60)
	for sector in 6:
		assert(current_scene.get_node("Deck/ShipInterior/Trophy%d"%sector).is_visible_in_tree())
	await measure("bridge")
	fixture.queue_free()
	await finish("GUARDIAN BENCHMARK PASSED")

func measure(label,boss=null,rider=null):
	var times = []
	var draws = 0
	var primitives = 0
	var warning = false
	var impact = false
	await process_frame
	var prior = Time.get_ticks_usec()
	for tick in 360:
		if boss:
			if tick==0: boss.TakeDamage(ceili(boss.MaxHealth*.51),rider)
			if tick==48 and boss.IsCrown: boss.TakeDamage(ceili(boss.MaxHealth*.20),rider)
			if boss.PressWarning: warning = true
			elif warning: impact = true
		await process_frame
		var now = Time.get_ticks_usec()
		times.append((now-prior)*.001)
		prior = now
		draws = maxi(draws,int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)))
		primitives = maxi(primitives,int(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)))
	if boss:
		assert(impact and boss.Enraged and boss.Engaged)
		var rig = root.get_camera_3d().get_parent().get_node("Warden")
		assert(not rig.get_node("LeftCover").visible and not rig.get_node("RightCover").visible)
		if boss.IsCrown: assert(rig.get_node("Mantle").position.y > 10)
	times.sort()
	print("SAMPLE ",label," ",JSON.stringify({"p50":times[179],"p95":times[341],"max":times.back(),
		"samples":times.size(),"slow":times.filter(func(t): return t>1000./60).size(),
		"draws":draws,"primitives":primitives}))
