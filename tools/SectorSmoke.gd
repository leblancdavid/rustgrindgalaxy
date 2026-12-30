extends "res://tools/MissionSmoke.gd"

func pad(button, pressed):
	ride_button(button,pressed)
	await frames(3)

func guardian_receipt(sector):
	change_scene_to_file("res://scenes/ui/MissionResults.tscn")
	await scene_changed
	await frames()
	assert(current_scene.has_node("GuardianStory/Transmission") and not current_scene.get_node("Panel").visible)
	var caption = current_scene.get_node("GuardianStory/Transmission")
	assert(not caption.text.is_empty() and caption.text == current_scene.find_child("SummaryLabel",true,false).text)
	var camera = current_scene.get_node("GuardianStory").find_child("StoryCamera",true,false)
	var initial_size = camera.size
	var find = current_scene.find_child("FeaturedFind",true,false)
	await frames(74)
	# Iva's return runs with reduced motion. Other shots move in on the scene.
	assert(is_equal_approx(camera.size,initial_size) == (sector==2))
	# The pickup reveal should wait until the transmission is dismissed.
	assert(not find.is_visible_in_tree() and (find.scale == Vector2.ONE) == (sector==2))
	await capture("story-"+str(sector))
	if sector==1:
		await frames(405)
	elif sector==2:
		click(caption)
		await frames()
	elif sector==3:
		await pad(JOY_BUTTON_B,true)
		await pad(JOY_BUTTON_B,false)
	else:
		await tap(KEY_ESCAPE if sector==4 else KEY_ENTER)
	assert(current_scene.name=="MissionResults" and not current_scene.has_node("GuardianStory"))
	assert(current_scene.find_child("Return",true,false).has_focus())
	assert(find.is_visible_in_tree())
	assert(current_scene.find_child("Loot",true,false).get_children().any(func(item): return item.accessibility_name == find.tooltip_text))
	await frames(47)
	assert(find.scale.is_equal_approx(Vector2.ONE))

func check_crew(cleared):
	var deck = current_scene.get_node("Deck/ShipInterior")
	assert(deck.has_node("Iva") == (cleared>=3))
	assert(deck.has_node("Pa") == (cleared>=4))
	assert(deck.has_node("Ma") == (cleared>=6))

func check_gantries():
	var view = root.get_camera_3d().get_parent()
	var rigs = view.find_children("SectorRig*","Node3D",false,false)
	assert(rigs.size() == 2)
	var boss = current_scene.has_node("LevelRoot/TileLevelIndustrial/SpawnedActors/Guardian")
	for rig in rigs:
		var label = "START" if rig.name == "SectorRig0" else ("GUARDIAN" if boss else "EXTRACTION")
		assert(rig.get_node("Caption").text == label)
		if DisplayServer.get_name() == "headless": continue
		var solids = []
		for part in rig.find_children("*","MeshInstance3D",false,false):
			# Castings and hangers are scaled unit meshes. The combined fittings
			# mesh includes the empty space between the two posts.
			if part.get_aabb().size.is_equal_approx(Vector3.ONE):
				solids.append(part.global_transform*part.get_aabb())
		assert(solids.size() == 11) # Posts, braces, beams, hangers, sector sign, direction board and lens.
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
	await open_arcade()
	click(current_scene.find_child("Train",true,false))
	await scene_changed
	await frames(35)
	var player = current_scene.get_node("Player")
	assert(player.GodMode and current_scene.has_node("LevelRoot/TileLevelIndustrial/SpawnedActors/MovingTarget"))
	assert(not current_scene.find_child("CourierShuttle",true,false))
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
	var family = screen.find_child("Sort",true,false)
	assert(grid.columns==1 and grid.get_child_count()==8)
	family.grab_focus()
	await tap(KEY_LEFT)
	assert(family.has_focus() and family.text == "Grinds" and grid.get_child(0).get_meta("id") == "practice-Grind-0")
	await tap(KEY_RIGHT)
	assert(family.has_focus() and family.text == "Flips")
	var motion = screen.find_child("ItemMotion",true,false)
	grid.get_child(3).grab_focus() # Corkscrew uses all three axes.
	await frames(2)
	assert(motion.text == "X roll 720°  ·  Y spin 360°  ·  Z pitch 360°",motion.text)
	assert(screen.find_child("InspectorPanel",true,false).get_global_rect().encloses(motion.get_global_rect()))
	await capture("library-corkscrew")
	grid.get_child(6).grab_focus()
	assert(motion.text == "X roll −360°",motion.text)
	await capture("library-heelflip")
	grid.get_child(4).grab_focus()
	assert(motion.text == "Y spin 180°",motion.text)
	await pad(JOY_BUTTON_LEFT_SHOULDER,true)
	await pad(JOY_BUTTON_LEFT_SHOULDER,false)
	assert(grid.get_child(4).has_focus() and grid.get_child(4).get_meta("id")=="practice-Flip-20")
	await pad(JOY_BUTTON_RIGHT_SHOULDER,true)
	await pad(JOY_BUTTON_RIGHT_SHOULDER,false)
	assert(grid.get_child(4).has_focus() and grid.get_child(4).get_meta("id")=="practice-Flip-4")
	for tab in 3:
		family.select(tab)
		family.item_selected.emit(tab)
		var icons: Image
		if "--icon-guide" in OS.get_cmdline_user_args() and DisplayServer.get_name() != "headless":
			assert(root.size == Vector2i(960,540), "The icon guide uses --540p.")
			icons = Image.create_empty(900,480,false,Image.FORMAT_RGB8)
		for page in 3:
			await frames(2)
			var next = screen.find_child("NextPage",true,false)
			assert(grid.get_child_count()==8 and next.disabled==(page==2))
			if icons:
				# One inspector column per library page, in the catalog's save order.
				var origin = Vector2i(screen.find_child("ItemIcon",true,false).global_position)
				for row in 8:
					grid.get_child(row).grab_focus()
					await RenderingServer.frame_post_draw
					var frame = root.get_texture().get_image()
					frame.convert(Image.FORMAT_RGB8)
					icons.blit_rect(frame,Rect2i(origin-Vector2i(0,3),Vector2i(300,60)),Vector2i(page*300,row*60))
			if tab==1 and page==2:
				grid.get_child(2).grab_focus()
				await frames(2)
				assert(motion.text == "Both hands · both ends",motion.text)
				await capture("library-cannonball")
			if tab==2 and page==2:
				grid.get_child(1).grab_focus()
				assert(motion.text == "Center on rail · Inverted",motion.text)
				await capture("library-darkslide")
			if page<2: click(next)
		if icons:
			var path = "user://smoke-icons-"+family.text+".png"
			assert(icons.save_png(path)==OK)
			print(ProjectSettings.globalize_path(path))
		var sample = grid.get_child(7)
		sample.grab_focus()
		await frames(2)
		var key = "practice-%s-23"%["Flip","Grab","Grind"][tab]
		assert(sample.get_meta("id")==key)
		if tab==1:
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
		assert(screen.find_child("ItemGrade",true,false).text == "Practice")
	assert(grid.get_child(1).get_meta("id")=="practice-Grind-17")
	click(library)
	await frames()
	assert(grid.columns==4 and family.text=="Newest")
	# A temporary sample always goes back to its own library page, even from My gear.
	screen.find_child("Slot1",true,false).grab_focus()
	await tap(KEY_ENTER)
	if not screen.find_child("Unequip",true,false).has_focus(): await tap(KEY_UP)
	assert(screen.find_child("Unequip",true,false).has_focus())
	await tap(KEY_ENTER)
	assert(family.text == "Grinds" and grid.columns == 1 and grid.get_child(7).has_focus())
	assert(grid.get_child(7).get_meta("id") == "practice-Grind-23" and screen.find_child("Slot1",true,false).get_meta("id") == "")
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	assert(grid.get_child_count() == 8 and grid.get_child(0).has_focus())
	await tap(KEY_UP)
	assert(screen.find_child("Unequip",true,false).has_focus() and root.gui_get_focus_owner().text == "Return sample")
	await tap(KEY_ESCAPE)
	assert(grid.get_child_count() == 8 and screen.find_child("Slot1",true,false).has_focus())
	await tap(KEY_C)
	var stats = screen.get_node("CharacterSheet/StatScroll/Overview")
	assert(stats.find_children("*","Label",true,false).any(func(l): return l.text == "Practice"))
	await capture("library-stats")
	await tap(KEY_ESCAPE)
	await tap(KEY_I)
	await frames()
	var bar = current_scene.get_node("Hud/ModuleBar")
	assert(bar.get_tooltip(Vector2(550,40)).contains("Practice"))
	await capture("library-hud")
	current_scene.CollectScrap(300)
	assert(current_scene.ScrapCollected == 0)
	current_scene.TryCompleteMission()
	await scene_changed
	await frames(8)
	assert(FileAccess.get_file_as_string(SAVE) == before)
	# Restart from the Bridge and skip the mine before exercising the chapter.
	await open_bridge()
	current_scene.get_node(MENU+"Navigation/Log").pressed.emit()
	await frames()
	var logbook = current_scene.find_children("*","AcceptDialog",true,false)[0]
	logbook.custom_action.emit("restart")
	await frames()
	var confirm = current_scene.find_children("*","ConfirmationDialog",true,false).back()
	confirm.get_ok_button().pressed.emit()
	await frames()
	assert(current_scene.has_node("Prologue/Signal"))
	await tap(KEY_ESCAPE)
	await frames()
	assert(current_scene.name=="MissionTerminal")
	for i in 21:
		if i == 20:
			state.LoadData()
			change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
			await scene_changed
			await open_bridge()
			var signal_card = current_scene.get_node(MENU+"Browse/Areas/Area5")
			assert(signal_card.is_visible_in_tree() and signal_card.button_pressed and signal_card.text == "Unknown")
			assert(current_scene.get_node(MENU+"Browse/Brief/Rating").text.contains("Power unknown"))
			var advice: String = current_scene.get_node(MENU+"StatusLabel").text
			assert(advice.contains("Jump the press") and advice.contains("Ranged:"),advice)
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
			await capture("guardian-intro-0")
			var settings = load("res://tools/MobFixtures.cs").new()
			current_scene.add_child(settings)
			settings.SetFeedback(true,false)
			var momentum = boss.velocity
			boss.TakeDamage(ceili(boss.MaxHealth * 0.51),player)
			assert(boss.Enraged and not momentum.is_zero_approx() and boss.velocity==momentum)
			var keeper = root.get_camera_3d().get_parent().get_node("Warden")
			var lens = keeper.get_node("Port/BurstLens")
			var drive = keeper.get_node("LeftDrive").basis
			await frames(5)
			assert(keeper.get_node("LeftDrive").basis.is_equal_approx(drive))
			assert(not keeper.get_node("LeftCover").visible)
			settings.SetVisualOptions(false)
			var charged = false
			for n in 300:
				if boss.PressWarning: break
				if lens.get_instance_shader_parameter("charge")>.9: charged = true
				await physics_frame
			assert(charged and boss.PressWarning and lens.get_instance_shader_parameter("charge")<0)
			assert(not keeper.get_node("LeftDrive").basis.is_equal_approx(drive))
			await frames(24)
			await capture("keeper")
			await frames(37)
			await capture("impact-0")
			await frames(8)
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
		if i==0:
			var gate = current_scene.get_node("LevelRoot/TileLevelIndustrial/ExtractionZone")
			var arrows = root.get_camera_3d().get_parent().get_node("ExtractionGate/On/Arrows")
			player.position = gate.position - Vector2(95,0)
			await frames(65)
			assert(player.is_on_floor() and not current_scene.IsMissionComplete())
			assert(arrows.is_visible_in_tree() and arrows.get_instance_shader_parameter("signal_mark").y > .9)
			player.position.x = gate.position.x
			await frames(3)
			assert(arrows.get_instance_shader_parameter("signal_mark").y < .1)
		else:
			current_scene.TryCompleteMission()
		assert(current_scene.IsMissionComplete())
		assert(fixtures.CheckStory(state,i+1))
		if i==0:
			await frames(47)
			assert(current_scene.find_child("CourierShuttle",true,false).visible)
			assert(current_scene.find_child("FreightCase",true,false).scale.x>.8)
			await capture("transfer-out")
			await frames(65)
			assert(not current_scene.find_child("CourierShuttle",true,false).visible)
			assert(current_scene.IsMissionComplete() and not player.can_process())
		await frames(3)
	await guardian_receipt(0)
	state.LoadData()
	assert(fixtures.FirstSectorCleared(state))
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	assert(current_scene.find_child("Trophy0",true,false).visible)
	assert(not current_scene.find_child("Trophy1",true,false))
	check_crew(1)
	await frames(26)
	await capture("arcade-trophy")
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
	assert(basic.is_visible_in_tree() and basic.has_focus() and basic.tooltip_text.begins_with("5 scrap"))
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
		var home = guardian.position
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
		var rig = root.get_camera_3d().get_parent().get_node("Warden")
		var guard = rig.get_node("LeftCover")
		assert(guard.visible and not guard.top_level)
		await capture("guardian-intro-"+str(sector))
		guardian.TakeDamage(ceili(guardian.MaxHealth * (0.51 if sector==5 else 0.71)),player)
		await frames(15)
		assert(guard.visible and guard.top_level)
		if sector==5:
			await capture("guardian-shed")
			await frames(26)
			assert(not guard.visible and rig.get_node("Mantle").position.y<5)
			await capture("guardian-open")
			guardian.TakeDamage(ceili(guardian.MaxHealth * .20),player)
			await frames(69)
		else:
			await frames(95)
		assert(not guard.visible and not rig.get_node("RightCover").visible)
		if sector==5:
			var mantle = rig.get_node("Mantle")
			assert(mantle.position.y>10)
			assert(current_scene.get_node("Hud/Notice").text.contains("Phase 3"))
			var top = root.get_camera_3d().unproject_position(mantle.to_global(Vector3(0,35,8)))
			assert(top.y>48, str("crown behind health bar: ", top))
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
		var settings = load("res://tools/MobFixtures.cs").new()
		current_scene.add_child(settings)
		if sector==4:
			settings.SetContrast(true)
			settings.SetVisualOptions(true)
			await frames(6)
			assert(guardian.PressWarning and guardian.PressAdvice == "MOVE RIGHT")
			await capture("strike-guides")
			settings.SetContrast(false)
			settings.SetVisualOptions(false)
			await frames(30)
		else:
			await frames(36)
		await capture("impact-"+str(sector))
		await frames(4)
		assert(not guardian.PressWarning and guardian.SlowRemaining == 0)
		if sector == 5:
			# Reduced Motion keeps the regular lens. Check both ends of the
			# diadem at the top of the Crown's 35 px patrol arc.
			settings.SetFeedback(true,false)
			guardian.set_process(false)
			guardian.position = home + Vector2.UP*35
			await frames(60)
			var camera = root.get_camera_3d()
			assert(absf(camera.size-400)<.1)
			for x in [-18,18]:
				var tip = rig.get_node("Mantle").to_global(Vector3(x,35,-7))
				var projected = camera.unproject_position(tip)
				assert(projected.y>48,str("Reduced Motion crown behind health bar: ",projected))
			guardian.set_process(true)
			settings.SetVisualOptions(false)
		# The clock must also recover when a menu or settlement interrupts
		# the effect. Reduced motion bypasses both the zoom and time change.
		if sector==2: settings.SetVisualOptions(true)
		guardian.TakeDamage(guardian.MaxHealth,player)
		await frames(4)
		assert(current_scene.CanExtract())
		var burst = current_scene.find_child("GuardianBreakup",true,false)
		if sector==2:
			assert(Engine.time_scale==1 and not burst)
			settings.SetVisualOptions(false)
		else:
			assert(burst and Engine.time_scale<.12 and not burst.get_node("Detonation2").visible)
			if sector==3:
				await tap(KEY_I)
				assert(Engine.time_scale==1)
				await tap(KEY_I)
			elif sector==5:
				await frames(7)
				assert(Engine.time_scale>.12 and Engine.time_scale<1)
				await capture("arcade-finale-hit")
				for i in 45:
					if burst.get_node("Detonation2").visible: break
					await physics_frame
				assert(burst.get_node("Detonation2").visible and Engine.time_scale==1)
				await capture("arcade-finale")
				await frames(65)
				assert(not is_instance_valid(burst))
		current_scene.TryCompleteMission()
		assert(Engine.time_scale==1)
		assert(fixtures.CheckStory(state,21))
		await frames(4)
		if sector<5:
			if sector==2: settings.SetVisualOptions(true)
			await guardian_receipt(sector)
			await tap(KEY_ENTER)
			await frames(5)
			check_crew(sector+1)
			if sector==2:
				var reset = load("res://tools/MobFixtures.cs").new()
				root.add_child(reset)
				reset.SetVisualOptions(false)
				reset.queue_free()
	change_scene_to_file("res://scenes/ui/MissionResults.tscn")
	await scene_changed
	await frames()
	var finale = current_scene.find_child("SummaryLabel",true,false).text
	assert(current_scene.get_node("GuardianStory/Transmission").text==finale)
	assert(finale.contains("I waited") and finale.contains("Ma rode up") and finale.contains("All four of us"))
	await frames(20)
	if DisplayServer.get_name() != "headless":
		assert(current_scene.get_node("RailSignal").playing)
		await frames(48)
		assert(current_scene.get_node("DockLatches").playing)
	await capture("story-5")
	await tap(KEY_ENTER)
	assert(current_scene.name=="MissionResults" and not current_scene.has_node("GuardianStory"))
	await frames(47)
	var loot = current_scene.find_child("Loot",true,false)
	assert(loot.get_parent().get_global_rect().encloses(loot.get_child(0).get_global_rect()))
	for card in loot.get_children():
		for label in card.get_children():
			assert(card.get_global_rect().encloses(label.get_global_rect()),
				"%s: %s outside %s" % [label.text,label.get_global_rect(),card.get_global_rect()])
	await capture("epilogue")
	await tap(KEY_ENTER)
	await frames(62)
	assert(current_scene.name=="MissionTerminal")
	check_crew(6)
	if DisplayServer.get_name() != "headless":
		assert(current_scene.get_node("Deck/Dialogue").stream.resource_path.ends_with("Crew.wav"))
		assert(not current_scene.has_node("Deck/Receiver"))
	await capture("family-home")
	fixtures.queue_free()
	await finish("SECTOR SMOKE PASSED")
