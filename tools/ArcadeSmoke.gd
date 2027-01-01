extends "res://tools/RouteSmoke.gd"

func find(id):
	var control = current_scene.find_child(id,true,false)
	assert(control and control.is_visible_in_tree(),id)
	return control

func saved():
	return JSON.parse_string(FileAccess.get_file_as_string(SAVE))

func course():
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator")
	return tiles.get_children().filter(func(t): return t.has_method("GetGroundYAt")).map(
		func(t): return [t.position,t.Zone,t.CrossingHint,t.GetGroundYAt(640)])

func press(button):
	ride_button(button,true)
	await frames(2)
	ride_button(button,false)
	await frames(2)

func ride_trial(player,panel,id):
	var fixture = load("res://tools/RouteFixtures.cs").new()
	var gaps = fixture.Gaps(current_scene)
	fixture.free()
	var start = Engine.get_physics_frames()
	var ghost = current_scene.find_child("Ghost",true,false)
	var split = current_scene.get_node("Hud/Style")
	var saw_split = false
	while not panel.visible:
		ride(player,gaps)
		await physics_frame
		if split.visible and split.text.contains("vs PB"): saw_split = true
		assert(Engine.get_physics_frames()-start < 18000,id+" rider stalled at "+str(player.position))
	assert(saw_split==(ghost!=null))
	for action in ["ui_left","ui_right","ride_jump","grind"]: hold(action,false)
	print(id," ridden to the gate in ",(Engine.get_physics_frames()-start)/60.0,"s")

func check_drops(fixtures,state):
	assert(fixtures.Revisit(state))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(115)
	var before = saved()
	var player = current_scene.get_node("Player")
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	# Deliberately start too close to the deck to finish.
	player.position.y -= 30
	await frames(2)
	hold("trick_flip",true)
	await frames(3)
	hold("trick_flip",false)
	assert(player.IsFlipping)
	await frames(15)
	var landing = find("Style")
	assert(landing.accessibility_name.begins_with("FALL\n") and landing.text.contains("Start earlier"))
	assert(not current_scene.get_node("Hud/Notice").text.contains("Start earlier"))
	await capture("arcade-recovery")
	await frames(90)
	for loose in [false,true]:
		options.SetVisualOptions(loose)
		fixtures.StageDrop(current_scene,loose)
		await frames(26)
		var label = find("DropLabel")
		assert(label.accessibility_name.begins_with("Unique" if loose else "Legendary"))
		var name = "ModuleCase" if loose else "VisorDrop"
		assert(find(name))
		await capture("arcade-unique" if loose else "arcade-legendary")
		await tap(KEY_I)
		var cargo = find("SpareItems").get_children().filter(func(b): return b.has_meta("cargo") and (b.get_meta("category")==7)==loose)
		assert(cargo.size()==1)
		cargo.front().grab_focus()
		await frames()
		await tap(KEY_R)
		await press(JOY_BUTTON_DPAD_UP)
		assert(find("View3D").has_focus())
		await press(JOY_BUTTON_A)
		await frames(15)
		var model = find("ItemViewer").find_child(name,true,false)
		assert(model)
		if loose:
			var still = model.transform
			await frames()
			assert(model.transform==still)
			find("ItemViewer").get_node("Right").pressed.emit()
			assert(model.transform!=still)
		await capture("arcade-part" if loose else "arcade-visor")
		await tap(KEY_ESCAPE)
		await tap(KEY_I)
		await frames(155)
		assert(not is_instance_valid(label))
	for reduced in [true,false]:
		options.SetVisualOptions(reduced)
		var victim = dummy(player,Vector2(80,-30),40)
		options.Strike(player,victim,0,1,500,false)
		await frames(2)
		assert(not is_instance_valid(victim))
		assert(Engine.time_scale==1 if reduced else Engine.time_scale<.12)
		await frames(6)
		assert(Engine.time_scale==1)
	state.FailActiveMission()
	var after = saved()
	assert(after.Style==before.Style and after.Inventory.size()==before.Inventory.size() and after.Loose.size()==before.Loose.size())

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	var state = root.get_node("GameState")
	var fixtures = load("res://tools/ArcadeFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.CheckMastery())
	assert(fixtures.CheckDailyCourses())
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	await frames(105)
	var player = current_scene.get_node("Player")
	var opening = course()
	await press(JOY_BUTTON_DPAD_UP)
	fixtures.Vibration(false)
	Input.stop_joy_vibration(0)
	player.ApplySpeedBoost(1.0,.01,Vector2.ZERO,1.0)
	assert(Input.get_joy_vibration_strength(0).is_zero_approx())
	fixtures.Vibration(true)
	player.ApplySpeedBoost(1.0,.01,Vector2.ZERO,1.0)
	assert(Input.get_joy_vibration_strength(0).is_equal_approx(Vector2(.68,.16)))
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	await frames(19)
	for frame in 80:
		if player.is_on_floor(): break
		await physics_frame
	assert(player.LastLandingPerfect and find("Style").text.contains("Kickflip"))
	assert(find("StyleScore").accessibility_name == "Style C: 175 points")
	var pulse = Input.get_joy_vibration_strength(0)
	assert(pulse.x>.09 and pulse.x<=.231 and pulse.y>.32 and pulse.y<=.651,str(pulse))
	player.ApplySpeedBoost(1.0,.01,Vector2.ZERO,1.0)
	assert(Input.get_joy_vibration_strength(0)==pulse) # Boost cannot cut off a hard landing.
	await capture("arcade-combo")
	await tap(KEY_ESCAPE)
	assert(paused)
	var camera = root.get_camera_3d()
	var torso = camera.get_parent().get_node("Rider/Torso")
	var joints = [torso,torso.get_node("RearArm"),torso.get_node("RearArm/Elbow/Glove"),torso.get_node("LeadArm")]
	var original = joints.map(func(joint): return joint.transform)
	var before = camera.transform
	var size = camera.size
	var fov = camera.fov
	var position = player.position
	var menu = current_scene.get_node("PauseMenu")
	await capture("arcade-pause")
	menu.find_child("Photo",true,false).pressed.emit()
	await frames()
	assert(not current_scene.get_node("Hud").visible)
	var controls = menu.get_node("PhotoPanel/Controls")
	for id in ["Right","Right","Pose","Light","Zoom","Tilt"]:
		controls.get_node(id).pressed.emit()
	await frames()
	assert(camera.size<size and camera.fov<fov and camera.transform!=before)
	await capture("arcade-camera")
	if DisplayServer.get_name()!="headless":
		controls.get_node("Save").pressed.emit()
		await frames()
		assert(FileAccess.file_exists("user://smoke-photo.png") and controls.is_visible_in_tree())
	for stance in ["Reach","Guard","Live"]:
		controls.get_node("Pose").pressed.emit()
		controls.get_node("Light").pressed.emit()
		await frames(2)
		assert(controls.get_node("Pose").text==stance)
		await capture("arcade-pose-"+stance)
	# Zoom back out and check both tilt limits at full yaw.
	for i in 2: controls.get_node("Zoom").pressed.emit()
	for i in 9: controls.get_node("Right").pressed.emit()
	for i in 2:
		controls.get_node("Tilt").pressed.emit()
		check_panorama(camera)
	# Back must unwind an active pose as well as the camera.
	controls.get_node("Pose").pressed.emit()
	controls.get_node("Pose").pressed.emit()
	assert(not joints[2].transform.is_equal_approx(original[2]))
	await tap(KEY_ESCAPE)
	for i in joints.size(): assert(joints[i].transform.is_equal_approx(original[i]))
	assert(paused and camera.transform.is_equal_approx(before) and camera.size==size and camera.fov==fov)
	assert(current_scene.get_node("Hud").visible and player.position==position)
	await tap(KEY_ESCAPE)
	assert(not paused)
	current_scene.TryCompleteMission()
	await frames()
	var stats = saved().Style
	assert(stats.HighScore==175 and stats.Mastered.size()==1 and stats.AirSeconds>.5,str(stats))
	await accept()
	await frames(55)
	assert(find("Podium").accessibility_name.contains("Unlocked"))
	await capture("arcade-results")
	await tap(KEY_ENTER)
	await frames(83)
	var bot = find("Mechanic0")
	assert(find("Freight0"))
	position = bot.position
	await frames(20)
	assert(bot.position!=position)
	await capture("arcade-deck")
	await tap(KEY_I)
	await capture("arcade-inventory")
	find("Slot2").grab_focus()
	await frames()
	await press(JOY_BUTTON_DPAD_UP)
	assert(root.gui_get_focus_owner().name == "Stats")
	await press(JOY_BUTTON_DPAD_RIGHT)
	assert(find("View3D").has_focus())
	await press(JOY_BUTTON_A)
	await frames(15)
	var sample = find("ModuleCase")
	var transform = sample.transform
	await frames(10)
	assert(transform!=sample.transform)
	await capture("arcade-model")
	find("Spin").pressed.emit()
	transform = sample.transform
	await frames()
	assert(transform==sample.transform)
	await press(JOY_BUTTON_B)
	assert(find("View3D").has_focus())
	await press(JOY_BUTTON_B)
	await open_arcade()
	await press(JOY_BUTTON_B)
	assert(find("Arcade").has_focus())
	await press(JOY_BUTTON_A)
	assert(find("Daily").has_focus())
	await move_axis(JOY_AXIS_TRIGGER_LEFT)
	assert(find("Family").has_focus())
	for family in [1,2,0]:
		await press(JOY_BUTTON_DPAD_RIGHT)
		assert(find("Family").selected==family and find("TrickRecords").item_count==24)
	await press(JOY_BUTTON_DPAD_DOWN)
	assert(find("TrickRecords").has_focus())
	await press(JOY_BUTTON_A)
	for choice in ["Paint","Trail"]:
		var selector = find(choice)
		assert(selector.has_focus() and selector.item_count==2 and selector.selected==0,choice)
		await press(JOY_BUTTON_DPAD_RIGHT)
		assert(selector.selected==1)
		await press(JOY_BUTTON_DPAD_DOWN)
	assert(find("ApplyColors").has_focus())
	await press(JOY_BUTTON_A)
	await tap(KEY_TAB)
	assert(find("Daily").has_focus())
	await press(JOY_BUTTON_DPAD_DOWN)
	assert(find("Routes").has_focus())
	await press(JOY_BUTTON_A)
	assert(find("Trial").has_focus())
	await press(JOY_BUTTON_DPAD_RIGHT)
	assert(find("Paint").has_focus())
	await move_axis(JOY_AXIS_TRIGGER_LEFT)
	assert(find("Daily").has_focus())
	await frames(15)
	state.LoadData()
	assert(state.SaveError=="" and saved().Style.Paint==1 and saved().Style.Trail==1)
	await capture("arcade")
	# When requested, earn a full-length record and race against it.
	# Otherwise cross the finish plane early to test both record paths.
	for id in ["Trial","Daily"]:
		var record = ""
		var layout
		for attempt in 2:
			if id!="Trial" or attempt>0:
				await open_arcade()
			if id=="Daily" and attempt==1:
				var date = find("SprintDay").text
				var day = int(saved().Daily.Day)
				assert(find("Daily").text.contains("Best"))
				fixtures.SprintDay(day+1)
				await frames(65)
				assert(find("SprintDay").text!=date and find("Daily").text.contains("No time yet"))
				fixtures.SprintDay(day)
				await frames(65)
				assert(find("SprintDay").text==date and find("Daily").text.contains("Best"))
			find(id).pressed.emit()
			assert(current_scene==null,id+" did not launch")
			await scene_changed
			await frames()
			var route = course()
			var gate = find("ExtractionGate")
			assert(gate.has_node("RaceFinish") and gate.get_node("On").visible)
			assert(not current_scene.find_child("EventFinish*",true,false))
			if id=="Trial": assert(route==opening)
			if attempt==0: layout = route
			else: assert(layout==route)
			player = current_scene.get_node("Player")
			var panel = find("RacePanel")
			if id=="Daily" and attempt==0: await capture("arcade-daily")
			await tap(KEY_ENTER)
			await frames(185)
			if attempt==1:
				var ghost = find("Ghost")
				assert(ghost.get_node("Marker").text=="PB")
				var start = ghost.position
				await frames(66 if "--ride" in OS.get_cmdline_user_args() and id=="Trial" else 42)
				assert(ghost.position.distance_to(start)>30)
				await capture("arcade-ghost-"+id)
			var flag = "--ride" if id=="Trial" else "--ride-daily"
			if flag in OS.get_cmdline_user_args():
				await ride_trial(player,panel,id)
			else:
				Input.action_press("ui_right")
				await frames(60)
				Input.action_release("ui_right")
				player.position = current_scene.get_node("LevelRoot/TileLevelIndustrial/ExtractionZone").position
			await frames()
			assert(panel.visible and panel.text.contains("personal best" if attempt==0 else "Finished"),panel.text)
			var data = saved()
			var best = data.Daily if id=="Daily" else data.Discoveries[0].Areas[0].Trial
			if attempt==0: record = best.Recording
			else: assert(record==best.Recording)
			assert(data.CompletedMissionCount==1 and data.Discoveries[0].Areas[0].Visits==1 and data.Style.HighScore==175)
			if attempt==1:
				assert(panel.text.contains("Retry"))
				await tap(KEY_R)
				await frames(15)
				assert(course()==layout and find("RacePanel").text.contains("Rider"))
				assert(saved()==data)
				await tap(KEY_ESCAPE)
			else:
				await tap(KEY_ENTER)
			await frames(10)
			state.LoadData()
			assert(state.SaveError.is_empty())
	# A stale, truncated or missing file must leave the time and career intact.
	assert(fixtures.CheckTrialCompatibility(state))
	var path = SAVE+".daily.ghost"
	var bytes = FileAccess.get_file_as_bytes(path)
	assert(bytes.size()>16)
	var best_time = saved().Daily
	for fault in ["stale","truncated","missing"]:
		if fault=="missing":
			assert(DirAccess.remove_absolute(path)==OK)
		else:
			var file = FileAccess.open(path,FileAccess.WRITE)
			file.store_buffer(FileAccess.get_file_as_bytes(SAVE+".0-0.ghost") if fault=="stale" else bytes.slice(0,bytes.size()/2))
			file.close()
		await open_arcade()
		find("Daily").pressed.emit()
		await scene_changed
		await frames()
		assert(find("RacePanel").text.contains("Best") and not current_scene.find_child("Ghost",true,false))
		if fault!="missing": await tap(KEY_ENTER)
		await tap(KEY_ESCAPE)
		await frames(12)
		assert(saved().Daily==best_time and current_scene.name=="MissionTerminal")
	await check_drops(fixtures,state)
	fixtures.queue_free()
	await finish("ARCADE SMOKE PASSED")
