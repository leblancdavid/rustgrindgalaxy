extends "res://tools/MissionSmoke.gd"

func saved():
	return JSON.parse_string(FileAccess.get_file_as_string(SAVE))

func find(id):
	return current_scene.find_child(id,true,false)

func organize(state):
	await tap(KEY_I)
	find("Slot2").grab_focus()
	await tap(KEY_F)
	assert(find("MainModule").has_focus())
	await tap(KEY_E)
	var pin = find("PinRecipe")
	assert(pin.is_visible_in_tree())
	await tap(KEY_ENTER)
	assert(pin.has_focus())
	await tap(KEY_ENTER)
	assert(saved().PinnedChip=="basic-Flip" and pin.text=="Unpin")
	await capture("mastery-recipe")
	await tap(KEY_ESCAPE)
	await tap(KEY_ESCAPE)
	find("Materials").pressed.emit()
	await frames()
	assert(find("RecipeProgress").text.contains("6 Azure"))
	await tap(KEY_ESCAPE)
	await tap(KEY_M)
	find("Filter").pressed.emit()
	await frames()
	assert(find("Kind").has_focus())
	for field in ["Kind","Quality","Mineral","Status"]:
		assert(find(field).has_focus())
		await tap(KEY_RIGHT)
		if field=="Status": await tap(KEY_RIGHT)
		await tap(KEY_DOWN)
	assert(find("Apply").has_focus())
	await capture("mastery-filters")
	await tap(KEY_ENTER)
	await frames()
	assert(find("BagCounts").text=="Chips 1")
	await tap(KEY_M)
	find("Filter").pressed.emit()
	await frames()
	find("Status").grab_focus()
	await tap(KEY_LEFT)
	await tap(KEY_LEFT)
	find("Apply").pressed.emit()
	await frames()
	assert(find("BagCounts").text=="Chips 25",find("BagCounts").text)
	assert(find("NextPage").visible)
	var before = saved()
	for cancel in [true,false]:
		await tap(KEY_M)
		find("Bulk").pressed.emit()
		await frames()
		assert(find("Review").disabled and find("All").has_focus())
		await tap(KEY_ENTER)
		assert(find("Review").text.contains("23 spares"),find("Review").text)
		await capture("mastery-bulk")
		await tap(KEY_UP)
		assert(find("Review").has_focus())
		await tap(KEY_ENTER)
		await frames()
		var confirm = current_scene.find_children("*","ConfirmationDialog",true,false)[0]
		assert(confirm.get_cancel_button().has_focus())
		await tap(KEY_ENTER if cancel else KEY_F)
		if cancel: assert(saved()==before)
	var after = saved()
	assert(after.Scrap==before.Scrap+23 and after.Loose.size()==2 and after.Inventory==before.Inventory)
	assert(state.SalePrice("test-1")==0 and state.SalePrice("test-2")==0)
	await tap(KEY_I)
	await open_bridge()
	var menu = current_scene.get_node(MENU)
	menu.get_node("Navigation/Discovery").pressed.emit()
	menu.get_node("ProbeButtons/SurveyButton").pressed.emit()
	await frames()
	assert(find("Destination").has_focus())
	await tap(KEY_RIGHT)
	await tap(KEY_ESCAPE)
	assert(saved()==after)
	menu.get_node("ProbeButtons/DeepScanButton").pressed.emit()
	await frames()
	assert(find("Mineral").text.contains("Azure"))
	await tap(KEY_RIGHT)
	await tap(KEY_ENTER)
	await capture("mastery-probe")
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	await frames()
	var data = saved()
	assert(data.Scrap==after.Scrap-25 and data.Discoveries.size()==2)
	var site = data.Discoveries[1]
	assert(site.DestinationType==1 and site.PrimaryMineral==2)
	for area in site.Areas: assert(area.Visits==0)
	assert(menu.get_node("Browse/Areas/Area1").text=="Unknown")
	var chart = menu.get_node("Browse/Sites/CatalogList")
	var row = chart.get_selected_items()[0]
	assert(chart.get_item_text(row).begins_with("◆"))
	await capture("mastery-pinned")
	state.LoadData()
	assert(state.SaveError=="" and saved().PinnedChip=="basic-Flip")
	await tap(KEY_I)
	find("Materials").pressed.emit()
	await frames()
	find("Unpin").pressed.emit()
	await tap(KEY_ESCAPE)
	await tap(KEY_I)
	assert(saved().PinnedChip=="" and not chart.get_item_text(row).begins_with("◆"))

func retry():
	current_scene.CollectScrap(9)
	current_scene.CollectMineral(0,2)
	current_scene._process(600)
	await frames()
	assert(current_scene.TimedOut)
	await accept()
	assert(current_scene.name=="MissionResults")
	assert(find("DetailsLabel").text.contains("9 scrap") and find("SummaryLabel").text.contains(" m to gate"))
	var data = saved()
	assert(data.FailedMissionCount==1 and data.Objective==6)
	await tap(KEY_LEFT)
	assert(find("Retry").has_focus())
	await capture("mastery-retry")
	await tap(KEY_ENTER)
	await frames(12)
	assert(current_scene.name=="World" and current_scene.ScrapCollected==0)
	assert(saved().Discoveries[1].Areas.any(func(a): return a.Visits==2 and a.Goal==1))
	assert(saved().Scrap==data.Scrap and saved().Style==data.Style)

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
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames()
	await organize(state)
	for sector in [0,0,1,2,3,4,5]:
		var steps = 2 if saved().Objective==1 else 3
		assert(fixture.StageSignal(state,sector,steps))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		await frames(12)
		if steps==2:
			await retry()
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
