extends "res://tools/MissionSmoke.gd"

func press(prefix):
	var menu = current_scene.get_node_or_null("PauseMenu") if paused else current_scene
	for button in menu.find_children("*","Button",true,false):
		if button.is_visible_in_tree() and button.text.begins_with(prefix):
			assert(not button.disabled)
			var rect = button.get_global_rect()
			assert(root.get_visible_rect().encloses(rect), str(prefix, rect))
			button.pressed.emit()
			await frames()
			return
	assert(false, "Missing button: " + prefix)

func run():
	var path = "user://mission-smoke-2.json"
	var config = "user://smoke-settings.cfg"
	if "--verify-menu" in OS.get_cmdline_user_args():
		assert(InputMap.action_get_events("interact")[0].keycode == KEY_F)
		assert(is_equal_approx(root.scaling_3d_scale,0.75))
		change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
		await scene_changed
		await frames()
		# The fixture creates slot 1 at startup; keep only the saved campaign.
		DirAccess.remove_absolute(SAVE)
		reload_current_scene()
		await scene_changed
		await frames()
		await tap(KEY_ENTER)
		assert(root.get_node("GameState").Slot == 2)
		await tap(KEY_F)
		assert(current_scene.get_node("Panel").visible)
		DirAccess.remove_absolute(path)
		DirAccess.remove_absolute(config)
		await finish("MENU RESTART PASSED")
		return
	for file in [SAVE,path,config]:
		if FileAccess.file_exists(file): DirAccess.remove_absolute(file)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	await capture("menu-title")
	await tap(KEY_DOWN)
	await tap(KEY_DOWN)
	await tap(KEY_ENTER)
	await press("Controls")
	await capture("menu-controls")
	await press("Use station")
	await tap(KEY_F)
	await press("Apply")
	await press("Back")
	await press("Graphics")
	current_scene.find_children("*","OptionButton",true,false)[5].select(2)
	await capture("menu-display")
	await press("Apply")
	assert(FileAccess.file_exists(config))
	await press("Back")
	await press("Back")
	await press("New game")
	await capture("menu-slots")
	await press("Slot 2")
	assert(FileAccess.file_exists(path))
	assert(current_scene.name == "MissionTerminal")
	await tap(KEY_F)
	assert(current_scene.get_node("Panel").visible)
	await tap(KEY_ESCAPE)
	await tap(KEY_ESCAPE)
	assert(paused)
	await capture("menu-pause")
	await press("Save game")
	await press("Save and return")
	await press("Save and continue")
	assert(not paused)
	await press("New game")
	await press("Slot 2")
	await press("Cancel")
	await press("Back")
	await press("Load game")
	await press("Slot 2")
	assert(root.get_node("GameState").Slot == 2)
	await tap(KEY_F)
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames()
	await tap(KEY_ESCAPE)
	assert(paused)
	await press("Abandon mission")
	await press("Cancel")
	await press("Resume")
	assert(not paused)
	await tap(KEY_ESCAPE)
	await press("Save and return")
	await press("Abandon mission and")
	assert(current_scene.name == "GameMenu" and not paused)
	assert(JSON.parse_string(FileAccess.get_file_as_string(path)).FailedMissionCount == 1)
	if not "--keep-menu" in OS.get_cmdline_user_args():
		DirAccess.remove_absolute(path)
		DirAccess.remove_absolute(config)
	await finish("MENU SMOKE PASSED")
