extends "res://tools/MissionSmoke.gd"

func click(control):
	var point = control.get_global_rect().get_center()
	var motion = InputEventMouseMotion.new()
	motion.position = point
	root.push_input(motion,true)
	for down in [true,false]:
		var event = InputEventMouseButton.new()
		event.button_index = MOUSE_BUTTON_LEFT
		event.position = point
		event.pressed = down
		root.push_input(event,true)

func pad(button, pressed):
	var event = InputEventJoypadButton.new()
	event.button_index = button
	event.pressed = pressed
	Input.parse_input_event(event)
	await frames(3)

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
	await pad(JOY_BUTTON_X,true)
	assert(player.IsFlipping)
	await pad(JOY_BUTTON_X,false)
	await frames(65)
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
	await tap(KEY_I)
	current_scene.CollectScrap(300)
	assert(current_scene.ScrapCollected == 0)
	current_scene.TryCompleteMission()
	await scene_changed
	await frames(8)
	assert(FileAccess.get_file_as_string(SAVE) == before)
	assert(state.StartNewCampaign())
	for i in 21:
		assert(fixtures.LaunchFirstSector(state,i))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		await frames(5)
		player = current_scene.get_node("Player")
		var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
		if i == 20:
			var boss = actors.get_node("Guardian")
			assert(boss.IsWarden and boss.Sector == 0)
			player.position = boss.position + Vector2(-90,85)
			player.GodMode = true
			await frames(10)
			assert(boss.Engaged and not boss.Enraged)
			boss.TakeDamage(ceili(boss.MaxHealth * 0.51),player)
			assert(boss.Enraged)
			for n in 300:
				if boss.PressWarning: break
				await physics_frame
			assert(boss.PressWarning)
			await frames(24)
			await capture("keeper")
			await frames(45)
			assert(not boss.PressWarning)
		for enemy in actors.get_children():
			if enemy.has_method("TakeDamage"): enemy.TakeDamage(100000,player)
		current_scene.CollectMineral(0,8)
		await frames(3)
		assert(current_scene.CanExtract())
		current_scene.TryCompleteMission()
		assert(current_scene.IsMissionComplete())
		assert(fixtures.CheckStory(state,i+1))
		await frames(3)
	state.LoadData()
	assert(fixtures.FinishFirstSector(state))
	# Jump to each remaining guardian in the disposable campaign.
	for sector in range(1,6):
		assert(fixtures.LaunchGuardian(state,sector))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		player = current_scene.get_node("Player")
		var guardian = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors/Guardian")
		player.GodMode = true
		player.position = guardian.position + Vector2(-110,85)
		await frames(12)
		assert(guardian.Engaged and guardian.Sector == sector and not current_scene.CanExtract())
		guardian.TakeDamage(ceili(guardian.MaxHealth * 0.71),player)
		await frames(110)
		assert(guardian.Enraged)
		assert(current_scene.ProgressText().contains("Defeat the guardian"))
		assert(current_scene.Objective().ends_with(" HP"))
		await capture("guardian-"+str(sector))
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
	await capture("epilogue")
	fixtures.queue_free()
	await finish("SECTOR SMOKE PASSED")
