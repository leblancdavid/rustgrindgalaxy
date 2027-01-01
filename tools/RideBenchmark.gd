extends "res://tools/MissionSmoke.gd"

# Fixed simulation step, uncapped presentation. Measure actual process-frame intervals.
const SAMPLES := 240
var report := {}
var fixture

func measure(label, rider):
	await frames(60)
	var times = []
	var slow = []
	var compile_ms = []
	var draws = 0
	var nodes = 0
	var compiled = fixture.CompilationMs()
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
		var total = fixture.CompilationMs()
		if times.back()>1000.0/60:
			slow.append(i)
			compile_ms.append(snappedf(total-compiled,.001))
		compiled = total
		prior = now
		draws = maxi(draws, int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)))
		nodes = maxi(nodes, get_node_count())
	var attack_peaks = []
	if label=="combat":
		# Two complete cycles with identical jump and flip inputs. The final
		# 40 frames contain only the beginning of the third cycle.
		for first in [0,100]:
			attack_peaks.append(times.slice(first,first+100).max())
	times.sort()
	report[label] = {
		"p50_ms": times[119], "p95_ms": times[227], "p99_ms": times[237],
		"max_ms": times.back(), "over_budget": slow.size(), "slow_frames": slow,
		"slow_frame_jit_ms": compile_ms,
		"max_draws": draws, "max_nodes": nodes, "end_x": rider.position.x
	}
	if not attack_peaks.is_empty(): report[label]["attack_peak_ms"] = attack_peaks
	print(label, ": ", report[label])

func open_inventory():
	var event = InputEventAction.new()
	event.action = "inventory"
	event.pressed = true
	var compiled = fixture.CompilationMs()
	var start = Time.get_ticks_usec()
	root.push_input(event,true)
	var input_ms = (Time.get_ticks_usec()-start)/1000.0
	await process_frame
	var elapsed_ms = (Time.get_ticks_usec()-start)/1000.0
	assert(current_scene.has_node("Hud/Loadout"))
	return {"input_ms":input_ms,"elapsed_ms":elapsed_ms,"jit_ms":fixture.CompilationMs()-compiled}

func run():
	var state = root.get_node("GameState")
	assert(state.PrepareReplay(false, "731", false))
	fixture = load("res://tools/RouteFixtures.cs").new()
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
	fixture.FillBenchmarkInventory(state)
	var first = await open_inventory()
	report["inventory_open_ms"] = first.elapsed_ms
	report["inventory_input_ms"] = first.input_ms
	report["inventory_jit_ms"] = first.jit_ms
	await measure("inventory_500",rider)
	var inventory = current_scene.get_node("Hud/Loadout")
	var grid = inventory.find_child("SpareItems",true,false)
	var views = inventory.find_child("InspectorViews",true,false)
	var comparison = inventory.find_child("Comparison",true,false)
	var pages = []
	for page in 12:
		start = Time.get_ticks_usec()
		inventory.find_child("NextPage",true,false).pressed.emit()
		await process_frame
		pages.append((Time.get_ticks_usec()-start)/1000.0)
		assert(grid.get_child(0).has_focus() and views.get_node("Details").button_pressed)
		await frames(6)
	pages.sort()
	report["inventory_page_ms"] = {"median":(pages[5]+pages[6])/2, "max":pages.back()}
	start = Time.get_ticks_usec()
	views.get_node("Changes").pressed.emit()
	await process_frame
	report["inventory_comparison_ms"] = (Time.get_ticks_usec()-start)/1000.0
	var totals = comparison.get_node("Totals")
	assert(totals.is_visible_in_tree() and inventory.find_child("SwapPreview",true,false).accessibility_name.ends_with(grid.get_child(0).accessibility_name))
	await frames(6)
	await tap(KEY_I)
	assert(not current_scene.has_node("Hud/Loadout"))
	await process_frame
	report["inventory_reopen"] = await open_inventory()
	fixture.free()
	print("Inventory open: ",first,", page: ",report.inventory_page_ms,", first comparison ms: ",report.inventory_comparison_ms,", reopen: ",report.inventory_reopen)
	var path = "user://ride-benchmark%s.json" % ("" if rendered else "-headless")
	var output = FileAccess.open(path,FileAccess.WRITE)
	output.store_string(JSON.stringify(report,"\t"))
	output.close()
	print(ProjectSettings.globalize_path(path))
	await finish("RIDE BENCHMARK PASSED")
