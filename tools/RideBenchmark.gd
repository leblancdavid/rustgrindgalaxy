extends "res://tools/MissionSmoke.gd"

# Fixed simulation step, uncapped presentation. Measure actual process-frame intervals.
const SAMPLES := 240
var report := {}

func measure(label, rider):
	await frames(60)
	var times = []
	var draws = 0
	var nodes = 0
	var prior = Time.get_ticks_usec()
	for i in SAMPLES:
		if label == "combat":
			match i % 100:
				0: Input.action_press("ride_jump")
				32: Input.action_release("ride_jump")
				35: Input.action_press("trick_flip")
				38: Input.action_release("trick_flip")
		await process_frame
		var now = Time.get_ticks_usec()
		times.append((now - prior) / 1000.0)
		prior = now
		draws = maxi(draws, int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)))
		nodes = maxi(nodes, get_node_count())
	times.sort()
	report[label] = {
		"p50_ms": times[119], "p95_ms": times[227], "p99_ms": times[237],
		"max_draws": draws, "max_nodes": nodes, "end_x": rider.position.x
	}
	print(label, ": ", report[label])

func run():
	var state = root.get_node("GameState")
	assert(state.PrepareReplay(false, "731", false))
	Engine.max_fps = 0
	var rendered = DisplayServer.get_name() != "headless"
	if rendered:
		root.mode = Window.MODE_WINDOWED
		root.size = Vector2i(1280,720)
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	root.scaling_3d_scale = 1.0
	root.msaa_3d = Viewport.MSAA_4X
	report = {"seed": 731, "samples": SAMPLES, "engine": Engine.get_version_info().string,
		"device": RenderingServer.get_video_adapter_name() if rendered else "headless"}
	var start = Time.get_ticks_usec()
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	report["scene_load_ms"] = (Time.get_ticks_usec()-start)/1000.0
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var tiles = level.get_node("TileGenerator").get_children().filter(func(t): return t.has_method("GetGroundYAt"))
	await frames(40)
	Input.action_press("ui_right")
	await measure("ride",rider)
	rider.ResetTransientState()
	rider.position = tiles[2].position + Vector2(48, tiles[2].GetGroundYAt(48)-2)
	rider.velocity = Vector2(225,0)
	await measure("downhill",rider)
	Input.action_release("ui_right")
	rider.ResetTransientState()
	rider.position = Vector2(200,150)
	rider.velocity = Vector2.ZERO
	for i in 20:
		var mob = RAIDER.instantiate()
		mob.MaxHealth = 10000
		mob.position = Vector2(265 + 16*i, 150)
		level.get_node("SpawnedActors").add_child(mob)
	await measure("combat", rider)
	var fixture = load("res://tools/RouteFixtures.cs").new()
	fixture.FillBenchmarkInventory(state)
	fixture.free()
	start = Time.get_ticks_usec()
	var event = InputEventAction.new()
	event.action = "inventory"
	event.pressed = true
	root.push_input(event,true)
	await process_frame
	assert(current_scene.has_node("Hud/Loadout"))
	report["inventory_open_ms"] = (Time.get_ticks_usec()-start)/1000.0
	await measure("inventory_500",rider)
	var path = "user://ride-benchmark%s.json" % ("" if rendered else "-headless")
	var output = FileAccess.open(path,FileAccess.WRITE)
	output.store_string(JSON.stringify(report,"\t"))
	output.close()
	print(ProjectSettings.globalize_path(path))
	await finish("RIDE BENCHMARK PASSED")
