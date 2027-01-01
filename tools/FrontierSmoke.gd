extends "res://tools/MissionSmoke.gd"

func check_scenery(tiles):
	var view = root.get_camera_3d().get_parent()
	var landmarks = view.find_children("RegionalLandmark","MultiMeshInstance3D",true,false)
	assert(landmarks.size() == tiles.size())
	for i in tiles.size():
		assert(landmarks[i].get_meta("biome") == tiles[i].Zone)
		assert(landmarks[i].cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
	var jets = view.get_node("MiddleDistance").find_children("CradledInterceptor","MeshInstance3D",true,false)
	assert(jets.size()==tiles.filter(func(t): return t.Zone==13).size())
	for jet in jets:
		assert(jet.mesh==jets[0].mesh and jet.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
		assert(jet.get_parent().has_node("RegionalLandmark"))
	# Check the actual survey layout, with the patrol and pickups in place.
	var animals = view.get_node("AmbientProps/GroundWildlife").get_children()
	assert(not animals.is_empty())
	for animal in animals:
		var tile = tiles[floori(animal.position.x/1280)]
		assert(tile!=tiles[-1] and tile.Event==0 and tile.CrossingHint=="" and not tile.Transition)
		assert(not ("Kind" in tile or tile.has_node("UpperPlatform")))
		var x = animal.position.x-tile.position.x
		assert(tile.GetGroundYAt(x-26)!=-1 and tile.GetGroundYAt(x+26)!=-1)
		for prop in tile.get_children():
			if prop.get_script() and prop.get_script().resource_path.get_file() in [
					"LootProp.cs","BoostPad.cs","LaunchPad.cs","GrindBoost.cs"]:
				assert(absf(prop.position.x-x)>=61)
	if DisplayServer.get_name() == "headless": return
	var boarding = tiles[0].Zone in [13,14,15]
	var orbital = boarding or tiles.any(func(t): return t.Zone == 10)
	assert(view.get_node("CloudBank").visible != orbital)
	var sky = view.get_node("Horizon")
	assert(sky.material_override.get_shader_parameter("orbital") == orbital)
	assert(not sky.material_override.get_shader_parameter("ship_deck"))
	# Keep the disc in frame at the midpoint of the Lumen stretch, even
	# when that stretch is at the start of a long mission.
	var dunes = tiles.filter(func(t): return t.Zone == 18)
	if not dunes.is_empty():
		var center = (dunes[0].position.x+dunes[-1].position.x+1280)*.5
		var sun = sky.to_global(Vector3(sky.material_override.get_shader_parameter("sun_x"),120,0))
		assert(absf(sun.x-center)/sky.scale.x+33 < 200*root.size.x/root.size.y)
	check_layer_depth(view,boarding)
	# Check the individual cliff instances. Solar and Cinder share a
	# basalt material, but the heat and ore color belong to each tile.
	var beds = {}
	for node in view.get_children():
		if node is MeshInstance3D and node.mesh is ArrayMesh and node.mesh.resource_name == "RockBed":
			beds[node.position.x] = node
	for tile in tiles:
		if tile.Zone < 16: continue
		var ore = beds[tile.position.x].get_instance_shader_parameter("lode")
		assert(ore is Vector4 and is_equal_approx(ore.w,1.0 if tile.Zone == 16 else .38))
		if tile.Zone == 16: assert(ore.x > ore.y and ore.y > ore.z)
		if tile.Zone == 17: assert(ore.y > .5 and ore.z < .2)

func stick(axis,value):
	var motion = InputEventJoypadMotion.new()
	motion.axis = axis
	motion.axis_value = value
	Input.parse_input_event(motion)

func ride_to(rider,tile,distance):
	# Start on the level connector so Ren follows the grade into the shot.
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = tile.position + Vector2(48,tile.GetGroundYAt(48)-3)
	await frames(8)
	for tick in 590:
		if rider.position.x >= tile.position.x+distance: break
		# Coast after hitting a launch pad to keep the board level.
		if rider.is_on_floor(): Input.action_press("ui_right")
		else: Input.action_release("ui_right")
		await physics_frame
	Input.action_release("ui_right")
	assert(rider.position.x >= tile.position.x+distance and not rider.IsDead,
		str(current_scene.ProgressText()," stalled at ",rider.position-tile.position))

func flight(rider,tile):
	var gravity = rider.GravityScale
	rider.ResetTransientState()
	rider.position = tile.position + Vector2(83,162)
	rider.velocity = Vector2(198,0)
	Input.action_press("ui_right")
	await frames(7)
	assert(not rider.BoostersActive)
	await frames(17)
	assert(rider.BoostersActive and rider.velocity.y < 0 and not rider.is_on_floor())
	var start = Engine.get_physics_frames()
	assert(current_scene.EventStatus().contains("ZERO G"))
	Input.action_release("ui_right")
	Input.action_press("thrust_up")
	await frames(9)
	Input.action_release("thrust_up")
	var coast = rider.velocity
	await frames(11)
	assert(coast.x > 200 and coast.y < -78 and coast.is_equal_approx(rider.velocity))
	Input.action_press("ui_left")
	Input.action_press("thrust_down")
	await frames(12)
	assert(rider.velocity.x < coast.x-36 and rider.velocity.y > coast.y+36)
	await capture("booster-turn")
	Input.action_release("ui_left")
	Input.action_release("thrust_down")
	Input.action_press("grind")
	await frames(34)
	assert(rider.velocity.is_zero_approx() and not rider.IsGrinding)
	Input.action_release("grind")
	Input.action_press("thrust_up")
	await frames(78)
	assert(absf(rider.position.y-tile.position.y+10)<.5 and absf(rider.velocity.y)<.1)
	var minerals = current_scene.GetTotalCollectedMinerals()
	Input.action_press("ui_right")
	for tick in 150:
		await physics_frame
		if rider.position.x > tile.position.x+670: break
	assert(current_scene.GetTotalCollectedMinerals()==minerals+1)
	Input.action_release("ui_right")
	Input.action_release("thrust_up")
	Input.action_press("grind")
	await frames(34)
	Input.action_release("grind")
	Input.action_press("thrust_down")
	await frames(88)
	assert(absf(rider.position.y-tile.position.y-148)<.5)
	Input.action_release("thrust_down")
	Input.action_press("ui_right")
	for tick in 260:
		await physics_frame
		if not rider.BoostersActive: break
	assert(not rider.BoostersActive and rider.velocity.x>210 and rider.velocity.y>0 and rider.GravityScale==gravity)
	var powered = float(Engine.get_physics_frames()-start)/Engine.physics_ticks_per_second
	await frames(15)
	assert(rider.is_on_floor() and not rider.IsRecovering)
	Input.action_release("ui_right")
	# Backtracking must enter from the other side. Check death and beacon recovery.
	rider.position = tile.position + Vector2(1160,129)
	rider.velocity = Vector2(-240,0)
	await frames(6)
	assert(rider.BoostersActive and rider.velocity.x < -190)
	stick(JOY_AXIS_LEFT_X,1)
	stick(JOY_AXIS_LEFT_Y,-1)
	await frames(8)
	assert(rider.BoosterThrust.x > .6 and rider.BoosterThrust.y < -.6)
	stick(JOY_AXIS_LEFT_X,0)
	stick(JOY_AXIS_LEFT_Y,0)
	ride_button(JOY_BUTTON_Y,true)
	await frames(24)
	assert(rider.velocity.is_zero_approx())
	ride_button(JOY_BUTTON_Y,false)
	await frames(2)
	rider.GodMode = false
	rider.TakeDamage(99999)
	await frames(3)
	assert(rider.IsDead and not rider.BoostersActive and rider.BoosterThrust.is_zero_approx())
	await frames(180)
	assert(not rider.IsDead and not rider.BoostersActive and rider.GravityScale==gravity)
	rider.GodMode = true
	return powered

func raid(rider):
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var turrets = get_nodes_in_group("mission_targets")
	assert(turrets.size()==2)
	for turret in turrets: turret.TakeDamage(9999,rider)
	assert(not current_scene.CanExtract())
	rider.position = level.get_node("ExtractionZone").position-Vector2(660,0)
	await frames(28)
	var boss = level.get_node("SpawnedActors/Guardian")
	assert(boss.Engaged and not boss.IsWarden)
	boss.TakeDamage(9999,rider)
	await frames(10)
	assert(current_scene.CanExtract())
	current_scene.TryCompleteMission()
	assert(current_scene.IsMissionComplete())
	await frames(4)

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	var state = root.get_node("GameState")
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	if FileAccess.file_exists(SAVE): DirAccess.remove_absolute(SAVE)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	for button in current_scene.find_children("*","Button",true,false):
		if button.text == "New game": button.grab_focus()
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	await tap(KEY_ESCAPE)
	assert(fixtures.SurveyFrontier(state))
	var seen = {}
	var ridden = {}
	var sweep = "--ride" in OS.get_cmdline_user_args()
	var visits = [1,2,3,4,5,7,9]
	# Reverse each itinerary to exercise the other regional approach.
	if sweep: visits.append_array([1,2,3,4,5,7,9])
	for visit in visits.size():
		var index = visits[visit]
		var reverse = visit >= 7
		change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
		await scene_changed
		await open_bridge()
		var menu = current_scene.get_node(MENU)
		var site = fixtures.Landing(state,index,reverse)
		var catalog = menu.get_node("Browse/Sites/CatalogList")
		catalog.grab_focus()
		catalog.select(site.x)
		catalog.ensure_current_is_visible()
		catalog.item_selected.emit(site.x)
		var area = menu.get_node("Browse/Areas").get_child(site.y)
		area.grab_focus()
		area.pressed.emit()
		await frames()
		var patrol = menu.get_node("Browse/Brief/Patrol").text
		assert(patrol.contains("Patrol %d/6"%mini(4,index+1)))
		if not reverse: await capture("survey-%d"%index)
		menu.get_node("Actions/LaunchButton").pressed.emit()
		await scene_changed
		var rider = current_scene.get_node("Player")
		rider.GodMode = true
		await frames(10)
		assert(fixtures.CheckFrontier(state,current_scene,index,reverse))
		if index in [1,5,7]:
			var mineral = fixtures.PatrolSalvage(state,current_scene)
			assert(not mineral.is_empty() and patrol.contains(mineral+" drops"))
			await frames(95)
			assert(current_scene.GetCollectedMineralSummary()==mineral+":1" and current_scene.ScrapCollected>0)
		var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
			func(t): return t.has_method("GetGroundYAt"))
		check_scenery(tiles)
		for tile in tiles:
			if tile == tiles[0] or tile.Transition or tile.Zone in seen: continue
			# An island can have ground at the sample point but a gap on approach.
			if tile.CrossingHint!="" or tile.GetGroundYAt(540) == -1 or "Kind" in tile or tile.Event != 0: continue
			seen[tile.Zone] = true
			# Show the long natural approaches and clear the crest in front
			# of the reactor and magnetic coils.
			if tile == tiles[1] and tiles[2].Downhill:
				await ride_to(rider,tiles[2],1580)
			else:
				await ride_to(rider,tile,950 if tile.Zone in [15,17] else 460)
			await capture("frontier-%d"%tile.Zone)
		if sweep:
			var approach = tiles[-3]
			await ride_to(rider,approach,1240)
			ridden[approach.Zone] = true
		var fields = tiles.filter(func(t): return "Kind" in t and t.Kind == 6)
		assert(fields.size() == int(index in [4,9]))
		var powered = 0.0
		if fields and not reverse:
			assert(current_scene.find_child("FieldMarkers",true,false))
			powered = await flight(rider,fields[0])
		if index == 4 and not reverse:
			await raid(rider)
			# The long flight and brake test must not become a jump record.
			assert(JSON.parse_string(FileAccess.get_file_as_string(SAVE)).Style.AirSeconds < powered)
		else: state.FailActiveMission()
	assert(seen.size()==12)
	if sweep: assert(ridden.size()==12,str(ridden))
	fixtures.queue_free()
	await finish("FRONTIER SMOKE PASSED")
