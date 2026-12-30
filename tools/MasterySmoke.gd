extends "res://tools/MissionSmoke.gd"

func saved():
	return JSON.parse_string(FileAccess.get_file_as_string(SAVE))

func find(id):
	return current_scene.find_child(id,true,false)

func freestyle(player):
	for i in 8:
		if i>=4: Input.action_press("ui_right")
		Input.action_press("ride_jump")
		await frames(33)
		Input.action_release("ride_jump")
		await physics_frame
		Input.action_release("ui_right")
		await frames(3)
		Input.action_press("trick_flip")
		await frames(3)
		Input.action_release("trick_flip")
		await frames(65)
		if i<4: assert(current_scene.Objective().contains("0/"),current_scene.Objective())
		if current_scene.CanExtract(): break
	assert(current_scene.CanExtract())

func hold(action,down):
	if down==Input.is_action_pressed(action): return
	if down: Input.action_press(action)
	else: Input.action_release(action)

func enter_signal(player,steps):
	var tile = find("TileGenerator").get_children().filter(func(t): return t.has_method("GetGroundYAt") and t.Event==9)[0]
	player.ResetTransientState()
	player.position = tile.position+Vector2(24,154)
	player.velocity = Vector2.ZERO
	await frames(12)
	assert(current_scene.EventStatus().contains("0/"+str(steps)))
	var rings = find("ParkourRings")
	assert(rings.visible and rings.get_child(0).get_node("Receiver").visible)
	assert(not rings.get_child(1).get_node("Receiver").visible)
	for i in steps:
		assert(rings.get_child(i).get_node("Step").text.begins_with(str(i+1)+"  "))
	return tile

func skip_signal(state,fixture):
	var player = current_scene.get_node("Player")
	player.GodMode = true
	var tile = await enter_signal(player,2)
	var before = current_scene.ScrapCollected
	# Stay on the deck instead of taking the rail. The campaign should
	# advance and the medal should still be obtainable after a reload.
	hold("ui_right",true)
	for tick in 420:
		await physics_frame
		if current_scene.EventStatus()=="": break
	hold("ui_right",false)
	assert(player.position.x-tile.position.x>=1160 and current_scene.ScrapCollected==before)
	current_scene.TryCompleteMission()
	await frames()
	assert(current_scene.IsMissionComplete() and fixture.CheckSignalTrial(state))
	state.LoadData()
	var data = saved()
	assert(data.Objective==7 and not data.Medals.any(func(m): return m.contains("×")))
	var site = data.Discoveries[1]
	var index = site.Areas.find_custom(func(a): return a.TrialSignal==2)
	assert(index>=0 and state.PrepareMission(site.Id,index))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(12)

func signal_run(sector,steps,player):
	var tile = await enter_signal(player,steps)
	var before = current_scene.ScrapCollected
	# Enter once, then use only ordinary riding controls for the entire line.
	# Read the next move from the HUD, including jumps off a previous grind.
	var answered = 0
	var charge = 0
	var jumped = false
	var flipped = false
	for tick in 420:
		await physics_frame
		var x = player.position.x-tile.position.x
		var hint = current_scene.EventStatus()
		if hint=="": break
		if hint.contains(str(answered+1)+"/"+str(steps)):
			answered += 1
			jumped = false
			flipped = false
			if answered==1 and steps==3: await capture("mastery-signal-"+str(sector))
		var distance = 300+answered*340-x
		assert(distance>-45,str([sector,hint,player.position-tile.position,player.velocity,player.GravityScale]))
		var grind = hint.contains("Grind")
		var on_rail = player.IsGrinding
		var supported = on_rail or player.is_on_floor()
		hold("ui_right",player.GrindBalance<-.04 if on_rail else supported)
		hold("ui_left",on_rail and player.GrindBalance>.04)
		hold("grind",grind)
		if not jumped and supported and not hint.contains("on deck") and not (grind and on_rail):
			var lead = 270 if on_rail else 220 if grind else 180
			if distance<=lead:
				charge = 17 if grind else 24 if on_rail else roundi(31*sqrt(player.GravityScale)-7)
				jumped = true
		hold("ride_jump",charge>0)
		charge = maxi(0,charge-1)
		var flip = hint.contains("grab") and distance<=70 and not flipped and not supported
		hold("trick_flip",flip)
		if flip: flipped = true
	for action in ["ride_jump","trick_flip","grind","ui_right","ui_left"]: Input.action_release(action)
	await frames(3)
	assert(answered==steps-1 and not player.IsRecovering)
	assert(current_scene.EventStatus()=="" and current_scene.ScrapCollected==before+2*steps)
	current_scene.TryCompleteMission()
	await frames()
	assert(current_scene.IsMissionComplete())
	assert(saved().Medals.any(func(m): return m.ends_with("×"+str(steps))))

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	var state = root.get_node("GameState")
	var fixture = load("res://tools/CampaignFixtures.cs").new()
	root.add_child(fixture)
	assert(fixture.StageOrganizer(state))
	for sector in [0,0,1,2,3,4,5]:
		var steps = 2 if saved().Objective==1 else 3
		assert(fixture.StageSignal(state,sector,steps))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		await frames(12)
		if steps==2:
			await skip_signal(state,fixture)
		var player = current_scene.get_node("Player")
		player.GodMode = true
		if sector==0 and steps==3: await freestyle(player)
		await signal_run(sector,steps,player)
		if steps==2: assert(saved().Objective==7)
		assert(fixture.CheckSignalTrial(state))
		state.LoadData()
		assert(state.SaveError=="")
	assert(saved().Medals.filter(func(m): return m.contains("×")).size()==7)
	fixture.queue_free()
	await finish("MASTERY SMOKE PASSED")
