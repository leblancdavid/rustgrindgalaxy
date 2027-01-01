extends "res://tools/MissionSmoke.gd"

const LOOKS := ["overdrive","orbit","ticket","original"]
var look_index := 0

func pad(index):
	for down in [true,false]:
		ride_button(index,down)
		await frames(2)

func click_at(position):
	for down in [true,false]:
		var click = InputEventMouseButton.new()
		click.position = position
		click.button_index = MOUSE_BUTTON_LEFT
		click.pressed = down
		root.push_input(click,true)
		await frames(2)

func switch_look():
	await tap(KEY_F6)
	look_index = (look_index+1)%LOOKS.size()
	await frames()

func check_settings():
	var widgets = current_scene.find_children("*","Control",true,false)
	for widget in widgets:
		if not widget.is_visible_in_tree(): continue
		if widget is BaseButton or widget is HSlider:
			assert(root.get_visible_rect().encloses(widget.get_global_rect()),str(widget,widget.get_global_rect()))
		if widget.name == "Binding":
			assert(widget.get_parent().get_global_rect().encloses(widget.get_global_rect()))
			assert(widget.position.x > widget.get_parent().get_minimum_size().x)

func restore_capture_size():
	if DisplayServer.get_name() != "headless":
		# Applying display settings during the test can restore fullscreen.
		root.mode = Window.MODE_WINDOWED
		await frames()
		root.size = Vector2i(1920,1080) if "--1080p" in OS.get_cmdline_user_args() else Vector2i(960,540)
		await frames()

func compare(page):
	if not "--menu-preview" in OS.get_cmdline_user_args(): return
	await restore_capture_size()
	var focused = root.gui_get_focus_owner()
	assert(focused is Button)
	if page in ["replace","abandon"]: assert(focused.text == "Cancel")
	for i in LOOKS.size():
		await switch_look()
		var look = LOOKS[look_index]
		assert(root.gui_get_focus_owner() == focused)
		for button in focused.get_parent().get_children():
			if button is Button:
				assert(button.get_node("ActionArt").is_visible_in_tree() == (look != "original"))
				assert(root.get_visible_rect().encloses(button.get_global_rect()), str(page, look, button.text, button.get_global_rect()))
		if page == "ride" and look != "original":
			await pad(JOY_BUTTON_DPAD_DOWN)
			assert(root.gui_get_focus_owner().text == "Settings")
			await pad(JOY_BUTTON_DPAD_UP)
			assert(root.gui_get_focus_owner() == focused)
		await capture("look-" + page + "-" + look)
	# Navigate to the next page with a different look active each time.
	await switch_look()

func press(prefix):
	var menu = current_scene.get_node_or_null("PauseMenu") if paused else current_scene
	for button in menu.find_children("*","Button",true,false):
		if button.is_visible_in_tree() and button.text.begins_with(prefix):
			assert(not button.disabled)
			var rect = button.get_global_rect()
			assert(root.get_visible_rect().encloses(rect), str(prefix, rect))
			if button.has_node("ActionArt"):
				await click_at(rect.get_center())
			else:
				button.pressed.emit()
			await frames()
			return
	assert(false, "Missing button: " + prefix)

func run():
	var path = "user://mission-smoke-2.json"
	var config = "user://smoke-settings.cfg"
	if "--verify-menu" in OS.get_cmdline_user_args():
		assert(InputMap.action_get_events("interact")[0].keycode == KEY_F)
		assert(InputMap.action_get_events("trick_flip")[1].button_index == JOY_BUTTON_Y)
		assert(InputMap.action_get_events("ride_jump")[1].button_index == JOY_BUTTON_Y)
		assert(InputMap.action_get_events("shared_jump")[0].button_index == JOY_BUTTON_Y)
		assert(InputMap.action_get_events("grind")[1].button_index == JOY_BUTTON_A)
		assert(InputMap.action_get_events("ride_style")[1].button_index == JOY_BUTTON_RIGHT_STICK)
		assert(AudioServer.is_bus_mute(AudioServer.get_bus_index("Music")))
		assert(AudioServer.is_bus_mute(AudioServer.get_bus_index("Board")))
		assert(AudioServer.is_bus_effect_enabled(0,0) and AudioServer.get_bus_effect(0,0) is AudioEffectCompressor)
		assert(is_equal_approx(AudioServer.get_bus_volume_linear(AudioServer.get_bus_index("Reflections")), .41))
		assert(is_equal_approx(root.scaling_3d_scale,0.75))
		change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
		await scene_changed
		await frames()
		# The fixture creates slot 1 at startup; keep only the saved campaign.
		DirAccess.remove_absolute(SAVE)
		reload_current_scene()
		await scene_changed
		await frames()
		await press("Settings")
		await press("Keyboard")
		assert(current_scene.find_child("RideStyleMode",true,false).selected == 1)
		await press("Back")
		await press("Back")
		await press("Continue")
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
	var first = root.gui_get_focus_owner()
	assert(first.text == "New game" and first.get_node("ActionArt").is_visible_in_tree())
	assert(is_equal_approx(first.get_global_rect().position.x,55))
	await capture("menu-title")
	await compare("title")
	await tap(KEY_DOWN)
	await tap(KEY_DOWN)
	await tap(KEY_ENTER)
	await compare("settings")
	assert(root.gui_get_focus_owner().text == "Keyboard")
	await press("Keyboard")
	check_settings()
	var style = current_scene.find_child("RideStyleMode",true,false)
	assert(style.selected==0 and style.get_item_text(0)=="Toggle")
	style.grab_focus()
	await tap(KEY_RIGHT)
	assert(style.selected==1 and style.get_item_text(1)=="Hold")
	assert(not InputMap.has_action("trick_slot_4"))
	assert(InputMap.action_get_events("ride_jump")[1].button_index == JOY_BUTTON_A)
	assert(InputMap.action_get_events("ride_style")[0].keycode == KEY_CTRL)
	assert(InputMap.action_get_events("ride_style")[1].button_index == JOY_BUTTON_RIGHT_SHOULDER)
	assert(InputMap.action_get_events("ultimate")[0].keycode == KEY_4)
	for i in 3:
		var events = InputMap.action_get_events(["trick_flip","trick_grab","trick_alt_flip"][i])
		assert(events[0].keycode == KEY_1+i)
		assert(events[1].button_index == [JOY_BUTTON_A,JOY_BUTTON_B,JOY_BUTTON_X][i])
	assert(InputMap.action_get_events("grind")[0].keycode == KEY_SHIFT)
	assert(InputMap.action_get_events("grind")[1].button_index == JOY_BUTTON_Y)
	assert(InputMap.action_get_events("ultimate")[1].button_index == JOY_BUTTON_LEFT_SHOULDER)
	assert(not current_scene.find_children("*","Button",true,false).any(func(b): return b.text == "Trick 4"))
	await capture("menu-controls")
	await press("Use station / gate")
	var binding = current_scene.find_children("*","Button",true,false).filter(func(b): return b.text == "Use station / gate")[0].get_node("Binding")
	assert(binding.text == "…")
	await tap(KEY_ESCAPE)
	assert(binding.text == "E")
	await press("Use station / gate")
	await tap(KEY_F)
	assert(binding.text == "F")
	await press("Inventory")
	await tap(KEY_Q)
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	assert(binding.text == "↓" and InputMap.action_get_events("interact")[0].keycode == KEY_E)
	await pad(JOY_BUTTON_LEFT_SHOULDER)
	assert(binding.text == "F")
	await press("Apply")
	await press("Back")
	await press("Controller")
	assert(current_scene.find_child("RideStyleMode",true,false).selected==1)
	await press("Trick 2")
	await pad(JOY_BUTTON_B)
	await capture("menu-controller")
	await press("Trick 1")
	# Split the shared jump/trick pair using a free button. RB now
	# belongs to the manual and gets swapped with stats below.
	await pad(JOY_BUTTON_LEFT_STICK)
	await press("Apply")
	assert(InputMap.action_get_events("shared_jump").is_empty())
	assert(InputMap.action_get_events("ride_jump")[1].button_index == JOY_BUTTON_A)
	await press("Trick 1")
	await pad(JOY_BUTTON_A)
	await press("Trick 1")
	await pad(JOY_BUTTON_Y)
	await press("Character stats")
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	check_settings()
	assert(current_scene.find_children("*","Button",true,false).any(func(b): return b.text == "Back [B]"))
	assert(current_scene.find_children("*","Button",true,false).any(func(b): return b.text == "Apply [X]"))
	await pad(JOY_BUTTON_X)
	assert(InputMap.action_get_events("ride_jump")[1].button_index == JOY_BUTTON_Y)
	assert(InputMap.action_get_events("ride_style")[1].button_index == JOY_BUTTON_RIGHT_STICK)
	await pad(JOY_BUTTON_B)
	assert(root.gui_get_focus_owner().text == "Controller")
	await press("Sound and accessibility")
	var preset = root.gui_get_focus_owner()
	assert(preset is OptionButton and preset.accessibility_name == "Listening preset")
	preset.select(3)
	await tap(KEY_LEFT)
	assert(preset.has_focus() and preset.selected == 2)
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	assert(root.gui_get_focus_owner().text == "Ride / balance left")
	await tap(KEY_Q)
	assert(preset.has_focus() and preset.selected == 2)
	await tap(KEY_RIGHT)
	assert(preset.selected == 3)
	assert(current_scene.find_children("*","Button",true,false).any(func(b): return b.text == "Back [Esc]"))
	var sliders = current_scene.find_children("*","HSlider",true,false)
	assert(sliders.size() == 6)
	sliders[0].value = 0
	check_settings()
	await capture("comfort")
	sliders[4].value = 0
	sliders[5].value = 41
	var chirps = current_scene.find_children("*","CheckBox",true,false).filter(func(b): return b.text == "Dialogue chirps")[0]
	chirps.button_pressed = false
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	assert(not AudioServer.is_bus_mute(AudioServer.get_bus_index("Music")))
	await tap(KEY_F)
	assert(AudioServer.is_bus_mute(AudioServer.get_bus_index("Music")))
	await pad(JOY_BUTTON_LEFT_SHOULDER)
	await tap(KEY_ESCAPE)
	assert(root.gui_get_focus_owner().text == "Sound and accessibility")
	await press("Display and volume")
	check_settings()
	var mode = root.gui_get_focus_owner()
	var initial_mode = mode.selected
	await pad(JOY_BUTTON_A)
	assert(mode.selected == (initial_mode+1)%3 and mode.has_focus() and not mode.get_popup().visible)
	await pad(JOY_BUTTON_DPAD_LEFT)
	assert(mode.selected == initial_mode and mode.has_focus())
	for value in [.85, .94, .73, 0.0]:
		var motion = InputEventJoypadMotion.new()
		motion.axis = JOY_AXIS_LEFT_X
		motion.axis_value = value
		Input.parse_input_event(motion)
		await frames(2)
	assert(mode.selected == (initial_mode+1)%3 and mode.has_focus(),str("Stick: ",initial_mode," to ",mode.selected))
	var rect = mode.get_global_rect()
	await click_at(Vector2(rect.position.x + 14,rect.get_center().y))
	assert(mode.selected == initial_mode and not mode.get_popup().visible)
	await click_at(rect.get_center())
	assert(mode.get_popup().visible)
	await pad(JOY_BUTTON_B)
	assert(not mode.get_popup().visible and mode.has_focus())
	var choices = mode.get_parent().find_children("*","OptionButton",true,false)
	for i in initial_mode: await pad(JOY_BUTTON_DPAD_LEFT)
	assert(not choices[1].disabled)
	await pad(JOY_BUTTON_DPAD_RIGHT)
	await pad(JOY_BUTTON_DPAD_DOWN)
	assert(choices[1].disabled and choices[2].has_focus())
	mode.grab_focus()
	mode.select(initial_mode)
	mode.item_selected.emit(initial_mode)
	choices[5].select(2)
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	assert(root.gui_get_focus_owner().accessibility_name == "Listening preset")
	await pad(JOY_BUTTON_LEFT_SHOULDER)
	assert(mode.has_focus() and choices[5].selected == 2)
	await capture("menu-display")
	await press("Apply")
	assert(FileAccess.file_exists(config))
	var saved_settings = FileAccess.get_file_as_string(config)
	await pad(JOY_BUTTON_DPAD_RIGHT)
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	await pad(JOY_BUTTON_DPAD_RIGHT)
	await pad(JOY_BUTTON_B)
	assert(root.gui_get_focus_owner().text == "Sound and accessibility")
	await pad(JOY_BUTTON_A)
	assert(root.gui_get_focus_owner().selected == 3)
	await pad(JOY_BUTTON_LEFT_SHOULDER)
	assert(root.gui_get_focus_owner().selected == initial_mode and FileAccess.get_file_as_string(config) == saved_settings)
	await pad(JOY_BUTTON_B)
	await press("Back")
	assert(root.gui_get_focus_owner().text == "Settings")
	if "--540p" in OS.get_cmdline_user_args() or "--1080p" in OS.get_cmdline_user_args():
		await restore_capture_size()
	await press("New game")
	await capture("menu-slots")
	await press("Slot 2")
	assert(FileAccess.file_exists(path))
	assert(current_scene.has_node("Prologue/Signal"))
	assert(not current_scene.has_node("Prologue/Signal/Dialogue"))
	await frames(140)
	await capture("prologue")
	await tap(KEY_ENTER)
	await frames(78)
	await capture("prologue-raid")
	if DisplayServer.get_name() != "headless":
		for part in ["Shell","Drillship","WarshipHull"]:
			var craft = current_scene.get_node("Prologue/Signal").find_child(part,true,false)
			var portrait = craft.get_viewport().get_texture().get_image()
			var bounds = portrait.get_used_rect()
			assert(bounds.has_area() and Rect2i(Vector2i.ZERO,portrait.get_size()).encloses(bounds.grow(2)),
				part+" clipped in the opening raid")
	await tap(KEY_ENTER)
	await frames(188)
	await capture("prologue-repair")
	await tap(KEY_ENTER)
	await frames(90)
	if DisplayServer.get_name() != "headless":
		assert(current_scene.get_node("Prologue/Signal/RailSignal").playing)
	await capture("prologue-signal")
	await tap(KEY_ESCAPE)
	await frames()
	assert(current_scene.name == "MissionTerminal")
	await tap(KEY_F)
	assert(current_scene.get_node("Panel").visible)
	# Inventory and stats win their remapped shortcuts on the Bridge and in gear.
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	assert(current_scene.has_node("Loadout/CharacterSheet"))
	await tap(KEY_Q)
	assert(current_scene.has_node("Loadout") and not current_scene.has_node("Loadout/CharacterSheet"))
	await tap(KEY_Q)
	assert(not current_scene.has_node("Loadout") and current_scene.get_node(MENU+"ProbeButtons/BasicButton").has_focus())
	await tap(KEY_ESCAPE)
	await tap(KEY_ESCAPE)
	assert(paused)
	await capture("menu-pause")
	await compare("ship")
	await press("Save game")
	await press("Save and return")
	await press("Save and continue")
	assert(not paused)
	await compare("continue")
	await press("New game")
	await compare("slots")
	await press("Slot 2")
	await compare("replace")
	await press("Cancel")
	assert(root.gui_get_focus_owner().text.begins_with("Slot 2"))
	await press("Back")
	await press("Load game")
	await compare("load")
	await press("Slot 2")
	assert(root.get_node("GameState").Slot == 2)
	await tap(KEY_F)
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames()
	await pad(JOY_BUTTON_START)
	assert(paused)
	await compare("ride")
	await pad(JOY_BUTTON_DPAD_DOWN)
	await pad(JOY_BUTTON_A)
	assert(root.gui_get_focus_owner().text == "Controller")
	await pad(JOY_BUTTON_A)
	# The custom stats button stays available for switching tabs inside Settings.
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	assert(root.gui_get_focus_owner().accessibility_name == "Display mode")
	await pad(JOY_BUTTON_B)
	assert(root.gui_get_focus_owner().text == "Display and volume")
	await pad(JOY_BUTTON_B)
	assert(paused and root.gui_get_focus_owner().text == "Settings")
	await press("Return to ship")
	await compare("abandon")
	await press("Cancel")
	assert(root.gui_get_focus_owner().text.begins_with("Return to ship"))
	await press("Resume")
	assert(not paused)
	await tap(KEY_ESCAPE)
	await press("Return to title")
	await press("Abandon mission and")
	assert(current_scene.name == "GameMenu" and not paused)
	assert(JSON.parse_string(FileAccess.get_file_as_string(path)).FailedMissionCount == 1)
	if not "--keep-menu" in OS.get_cmdline_user_args():
		DirAccess.remove_absolute(path)
		DirAccess.remove_absolute(config)
	await finish("MENU SMOKE PASSED")
