extends "res://tools/MissionSmoke.gd"

func pad(button, pressed):
	ride_button(button,pressed)
	await frames(3)

func check_gantries():
	var view = root.get_camera_3d().get_parent()
	var rigs = view.find_children("SectorRig*","Node3D",false,false)
	assert(rigs.size() == 2)
	if DisplayServer.get_name() == "headless": return
	for rig in rigs:
		var solids = []
		for part in rig.find_children("*","MeshInstance3D",false,false):
			# Castings and hangers are scaled unit meshes. The combined fittings
			# mesh includes the empty space between the two posts.
			if part.get_aabb().size.is_equal_approx(Vector3.ONE):
				solids.append(part.global_transform*part.get_aabb())
		assert(solids.size() == 9) # Two posts, braces, beams and hangers, plus the sign.
		if rig.name == "SectorRig0":
			# Include the full travel of the entrance winch, even when paused.
			solids.append(AABB(rig.global_position+Vector3(1,112,4),Vector3(148,96,15)))
		var above_deck = AABB(rig.global_position+Vector3(-213,0,-10),Vector3(426,214,30))
		for part in view.find_children("*","MultiMeshInstance3D",true,false):
			if part.name == "Atmosphere": continue
			if not above_deck.intersects(part.global_transform*part.get_aabb()): continue
			var batch = part.multimesh
			var bounds = batch.mesh.get_aabb()
			for i in batch.instance_count:
				var piece = part.global_transform*batch.get_instance_transform(i)*bounds
				if not above_deck.intersects(piece): continue
				for solid in solids:
					assert(not solid.intersects(piece), "%s crosses %s at %s" % [part.name,rig.name,piece])

func run():
	var state = root.get_node("GameState")
	var fixtures = load("res://tools/CampaignFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.CheckOrganizer(state))
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames(20)
	await pad(JOY_BUTTON_BACK,true)
	await pad(JOY_BUTTON_BACK,false)
	var bag = current_scene.get_node("Loadout")
	await capture("organization")
	click(bag.find_child("Manage",true,false))
	await frames()
	assert(bag.get_node("Organizer").visible)
	await capture("organizer")
	bag.get_node("Organizer").hide()
	await frames()
	var before = FileAccess.get_file_as_string(SAVE)
	click(bag.find_child("Train",true,false))
	await scene_changed
	await frames(35)
	var player = current_scene.get_node("Player")
	assert(player.GodMode and current_scene.has_node("LevelRoot/TileLevelIndustrial/SpawnedActors/MovingTarget"))
	if DisplayServer.get_name() != "headless":
		for voice in ["Orbit","Pulse","Board","Air"]:
			assert(state.get_node("Sounds/"+voice).playing)
	await pad(JOY_BUTTON_A,true)
	assert(player.JumpCharge > 0)
	await frames(30)
	await pad(JOY_BUTTON_A,false)
	assert(player.velocity.y < 0 and player.ActiveTrickKey == 0 and player.RepeatSlot == -1)
	await pad(JOY_BUTTON_A,true)
	assert(player.IsFlipping and player.ActiveTrickKey == 1 and player.JumpCharge == 0)
	await pad(JOY_BUTTON_A,false)
	await frames(65)
	assert(player.is_on_floor() and player.NextRepeatPower == 1)
	await capture("training")
	await tap(KEY_I)
	var screen = current_scene.get_node("Hud/Loadout")
	var spare = screen.find_child("SpareItems",true,false).get_child(0)
	var id = spare.get_meta("id")
	spare.grab_focus()
	await frames()
	click(screen.find_child("Equip",true,false))
	await frames()
	assert(screen.find_child("Slot4",true,false).get_meta("id") == id)
	var library = screen.find_child("TrickLibrary",true,false)
	click(library)
	await frames()
	var grid = screen.find_child("SpareItems",true,false)
	var filter = screen.find_child("ItemFilter",true,false)
	var search = screen.find_child("Search",true,false)
	assert(grid.columns==1 and grid.get_child_count()==8)
	filter.grab_focus()
	await tap(KEY_LEFT)
	assert(filter.has_focus() and filter.text == "Grinds" and grid.get_child(0).get_meta("id") == "practice-Grind-0")
	await tap(KEY_RIGHT)
	assert(filter.has_focus() and filter.text == "Flips")
	grid.get_child(4).grab_focus()
	await pad(JOY_BUTTON_LEFT_SHOULDER,true)
	await pad(JOY_BUTTON_LEFT_SHOULDER,false)
	assert(grid.get_child(4).has_focus() and grid.get_child(4).get_meta("id")=="practice-Flip-20")
	await pad(JOY_BUTTON_RIGHT_SHOULDER,true)
	await pad(JOY_BUTTON_RIGHT_SHOULDER,false)
	assert(grid.get_child(4).has_focus() and grid.get_child(4).get_meta("id")=="practice-Flip-4")
	for tab in [2,3,4]:
		filter.select(tab)
		filter.item_selected.emit(tab)
		for page in 3:
			await frames(2)
			var next = screen.find_child("NextPage",true,false)
			assert(grid.get_child_count()==8 and next.disabled==(page==2))
			if page<2: click(next)
		var sample = grid.get_child(7)
		sample.grab_focus()
		await frames(2)
		var key = "practice-%s-23"%["Flip","Grab","Grind"][tab-2]
		assert(sample.get_meta("id")==key)
		if tab==3:
			# Both library samples have empty sockets. Skip Parts and keep the page.
			await capture("trick-library")
			var views = screen.find_child("InspectorViews",true,false)
			assert(views.get_node("Changes").button_pressed and not views.get_node("Parts").visible)
			await tap(KEY_ENTER)
			var target = root.gui_get_focus_owner()
			assert(target.name in ["Slot2","Slot3","Slot4"])
			await tap(KEY_E)
			assert(target.has_focus() and views.get_node("Details").button_pressed)
			assert(grid.get_child(7).get_meta("id") == key)
			await tap(KEY_ENTER)
		else:
			await pad(JOY_BUTTON_X,true)
			await pad(JOY_BUTTON_X,false)
		assert(screen.find_child("EquippedPanel",true,false))
		assert(root.gui_get_focus_owner().name.begins_with("Slot") and root.gui_get_focus_owner().get_meta("id")==key)
	search.text = "darkslide"
	search.text_changed.emit(search.text)
	await frames()
	assert(grid.get_child_count()==1 and grid.get_child(0).get_meta("id")=="practice-Grind-17")
	click(library)
	await frames()
	assert(grid.columns==4 and filter.selected==0 and search.text=="")
	# A temporary sample always goes back to its own library page, even from My gear.
	screen.find_child("Slot1",true,false).grab_focus()
	await tap(KEY_ENTER)
	assert(root.gui_get_focus_owner().name.begins_with("Return"))
	await tap(KEY_ENTER)
	assert(filter.text == "Grinds" and grid.columns == 1 and grid.get_child(7).has_focus())
	assert(grid.get_child(7).get_meta("id") == "practice-Grind-23" and screen.find_child("Slot1",true,false).get_meta("id") == "")
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	assert(grid.get_child_count() == 1 and grid.get_child(0).has_focus() and grid.get_child(0).text == "Return to trick library")
	await tap(KEY_ESCAPE)
	assert(grid.get_child_count() == 8 and screen.find_child("Slot1",true,false).has_focus())
	await tap(KEY_I)
	current_scene.CollectScrap(300)
	assert(current_scene.ScrapCollected == 0)
	current_scene.TryCompleteMission()
	await scene_changed
	await frames(8)
	assert(FileAccess.get_file_as_string(SAVE) == before)
	assert(state.StartNewCampaign())
	for i in 21:
		if i == 20:
			state.LoadData()
			change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
			await scene_changed
			await open_bridge()
			var signal_card = current_scene.get_node(MENU+"Areas/Area5")
			assert(signal_card.is_visible_in_tree() and signal_card.button_pressed and signal_card.text == "Unknown")
			assert(current_scene.get_node(MENU+"Browse/Brief/Rating").text.contains("Power unknown"))
			var launch = current_scene.get_node(MENU+"Actions/LaunchButton")
			assert(launch.text == "Follow the signal" and not launch.disabled)
			await capture("guardian-signal")
			launch.pressed.emit()
		else:
			assert(fixtures.LaunchFirstSector(state,i))
			change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		await frames(5)
		check_gantries()
		player = current_scene.get_node("Player")
		var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
		if i == 20:
			var boss = actors.get_node("Guardian")
			assert(boss.IsWarden and boss.Sector == 0)
			assert(current_scene.get_node("Hud/Notice").text.contains("Scrap Keeper"))
			player.position = boss.position + Vector2(-90,85)
			player.GodMode = true
			await frames(10)
			assert(boss.Engaged and not boss.Enraged)
			var momentum = boss.velocity
			boss.TakeDamage(ceili(boss.MaxHealth * 0.51),player)
			assert(boss.Enraged and not momentum.is_zero_approx() and boss.velocity==momentum)
			var lens = root.get_camera_3d().get_parent().get_node("Warden/Port/BurstLens")
			var charged = false
			for n in 300:
				if boss.PressWarning: break
				if lens.get_instance_shader_parameter("charge")>.9: charged = true
				await physics_frame
			assert(charged and boss.PressWarning and lens.get_instance_shader_parameter("charge")<0)
			await frames(24)
			await capture("keeper")
			await frames(45)
			assert(not boss.PressWarning)
		for enemy in actors.get_children():
			if enemy.has_method("TakeDamage"): enemy.TakeDamage(100000,player)
		for key in get_nodes_in_group("mission_targets"):
			if key is Area2D:
				key.body_entered.emit(player)
		fixtures.FinishScoreTasks(state,current_scene)
		current_scene.CollectMineral(0,8)
		await frames(3)
		assert(current_scene.CanExtract())
		current_scene.TryCompleteMission()
		assert(current_scene.IsMissionComplete())
		assert(fixtures.CheckStory(state,i+1))
		await frames(3)
	state.LoadData()
	assert(fixtures.FirstSectorCleared(state))
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	var travel = current_scene.get_node(MENU+"Travel")
	assert(travel.is_visible_in_tree() and not travel.disabled)
	travel.pressed.emit()
	await frames()
	var log_dialog = current_scene.find_children("*","AcceptDialog",true,false)[0]
	if DisplayServer.get_name() != "headless":
		assert(log_dialog.get_node("Dialogue").stream.resource_path.ends_with("Ren.wav"))
	assert(log_dialog.get_ok_button().has_focus())
	var transmissions = log_dialog.find_children("*","ScrollContainer",true,false)[0]
	await pad(JOY_BUTTON_DPAD_DOWN,true)
	await pad(JOY_BUTTON_DPAD_DOWN,false)
	assert(transmissions.scroll_vertical > 0 and log_dialog.get_ok_button().has_focus())
	var scrolled = transmissions.scroll_vertical
	await move_axis(JOY_AXIS_RIGHT_Y,-1)
	assert(transmissions.scroll_vertical < scrolled and log_dialog.get_ok_button().has_focus())
	await pad(JOY_BUTTON_B,true)
	await pad(JOY_BUTTON_B,false)
	var basic = current_scene.get_node(MENU+"ProbeButtons/BasicButton")
	assert(basic.is_visible_in_tree() and basic.has_focus() and basic.tooltip_text.begins_with("3 scrap"))
	assert(not current_scene.get_node(MENU+"Actions").visible)
	assert(JSON.parse_string(FileAccess.get_file_as_string(SAVE)).Sector == 1)
	await capture("next-sector")
	# Jump to each remaining guardian in the disposable campaign.
	for sector in range(1,6):
		assert(fixtures.LaunchGuardian(state,sector))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		player = current_scene.get_node("Player")
		var guardian = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors/Guardian")
		player.GodMode = true
		var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
		var change = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.Transition)[0]
		player.position = change.position + Vector2(80,130)
		await frames(4)
		assert(current_scene.get_node("Hud/Notice").text.contains(" / "))
		player.position = guardian.position + Vector2(-110,85)
		await frames(12)
		check_gantries()
		assert(guardian.Engaged and guardian.Sector == sector and not current_scene.CanExtract())
		guardian.TakeDamage(ceili(guardian.MaxHealth * 0.71),player)
		await frames(110)
		assert(guardian.Enraged)
		assert(current_scene.ProgressText().contains("Defeat the guardian"))
		assert(current_scene.Objective().ends_with(" HP"))
		await capture("guardian-"+str(sector))
		for n in 300:
			if guardian.PressWarning: break
			await physics_frame
		assert(guardian.PressWarning)
		assert(guardian.PressAdvice == ["", "STAY LOW", "HOLD CENTER", "LEAVE THE BEAM", "MOVE RIGHT", "JUMP OR MOVE"][sector])
		# Check that CHILL and the strike warning fit together on Glass Fang's bar.
		if sector == 1: guardian.Chill(.8)
		if sector == 5 and DisplayServer.get_name() != "headless":
			assert(is_equal_approx(state.get_node("Sounds/Tick").pitch_scale, .76))
		await frames(26)
		if DisplayServer.get_name() != "headless":
			var cue: String = ["", "Whistle", "Roots", "Lens", "Hollow", "Tick"][sector]
			var sound = state.get_node("Sounds/"+cue)
			# The Crown borrows the Keeper's press. Two short ticks have started
			# by now, but the real-time mixer can already have finished both.
			if sector == 5: assert(is_equal_approx(sound.pitch_scale, .99))
			else: assert(sound.playing, cue)
		if sector == 1: assert(guardian.PressWarning and guardian.SlowRemaining > 0)
		await capture("strike-"+str(sector))
		await frames(40)
		assert(not guardian.PressWarning and guardian.SlowRemaining == 0)
		guardian.TakeDamage(guardian.MaxHealth,player)
		await frames(4)
		assert(current_scene.CanExtract())
		current_scene.TryCompleteMission()
		assert(fixtures.CheckStory(state,21))
		await frames(4)
	change_scene_to_file("res://scenes/ui/MissionResults.tscn")
	await scene_changed
	await frames()
	assert(current_scene.find_child("SummaryLabel",true,false).text.contains("I waited"))
	await frames(20)
	if DisplayServer.get_name() != "headless":
		assert(current_scene.get_node("RailSignal").playing)
		await frames(48)
		assert(current_scene.get_node("DockLatches").playing)
	var loot = current_scene.find_child("Loot",true,false)
	assert(loot.get_parent().get_global_rect().encloses(loot.get_child(0).get_global_rect()))
	for card in loot.get_children():
		for label in card.get_children():
			assert(card.get_global_rect().encloses(label.get_global_rect()),
				"%s: %s outside %s" % [label.text,label.get_global_rect(),card.get_global_rect()])
	await capture("epilogue")
	fixtures.queue_free()
	await finish("SECTOR SMOKE PASSED")
