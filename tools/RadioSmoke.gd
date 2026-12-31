extends "res://tools/AudioSmoke.gd"

# Use the real ship and pause menu. Seek near the ends to exercise the
# decoder's Finished signal without spending an hour on the first landing.
func current_track():
	assert(radio_playing())
	return sounds.get_node("GrindRadio").stream.resource_path.get_file().get_basename()

func card():
	return current_scene.get_node("PauseMenu").find_child("NextTrack",true,false)

func music_setting():
	return current_scene.find_children("*","OptionButton",true,false).filter(
		func(b): return b.accessibility_name == "Mission music")

func check_faders(view):
	await tap(KEY_ESCAPE)
	await press("Settings")
	await press("Sound and accessibility")
	var music_bus = AudioServer.get_bus_index("Music")
	var sliders = current_scene.find_children("*","HSlider",true,false)
	var music = sliders.filter(func(s): return s.accessibility_name == "Music")[0]
	var preset = root.gui_get_focus_owner()
	music.value = 0
	assert(not AudioServer.is_bus_mute(music_bus))
	await press("Apply")
	assert(AudioServer.is_bus_mute(music_bus) and not AudioServer.is_bus_mute(AudioServer.get_bus_index("SFX")))
	assert(view.get_node("AirMob").bus == "SFX" and view.get_node("AirMobB").bus == "SFX")
	music.value = 65
	preset.select(4)
	await press("Apply")
	assert(not AudioServer.is_bus_mute(music_bus))
	assert(AudioServer.get_bus_effect(music_bus,3).wet == 0) # Settings is still paused.
	assert(absf(AudioServer.get_bus_volume_db(music_bus) - linear_to_db(.65) + 3) < .01)
	assert(view.get_node("AirMob").bus == "RadioPatrol" and view.get_node("AirMobB").bus == "RadioPatrol")
	preset.select(0)
	await press("Apply")
	await tap(KEY_ESCAPE)
	await tap(KEY_ESCAPE)
	await tap(KEY_ESCAPE)
	assert(not paused)
	return true

func switch_score(radio):
	await tap(KEY_ESCAPE)
	assert(paused)
	await press("Settings")
	assert(not card())
	await press("Sound and accessibility")
	await tap(KEY_DOWN)
	var option = music_setting()[0]
	assert(option.has_focus() and option.selected == int(radio))
	check_settings()
	if not radio: await capture("radio-settings")
	await tap(KEY_RIGHT)
	await tap(KEY_F)
	var config = ConfigFile.new()
	assert(config.load("user://smoke-settings.cfg") == OK)
	assert(config.get_value("settings","grind_radio") == int(radio))
	await tap(KEY_ESCAPE)
	await tap(KEY_ESCAPE)
	assert(is_instance_valid(card()) == radio)
	await tap(KEY_ESCAPE)
	await frames(8)
	assert(not paused)
	return true

func run():
	var args = OS.get_cmdline_user_args()
	assert("--campaign" in args and DisplayServer.get_name() != "headless")
	sounds = root.get_node("GameState/Sounds")
	DirAccess.remove_absolute(SAVE)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	await press("New game")
	await press("Slot 1")
	await tap(KEY_ESCAPE)
	await frames(10)
	assert(sounds.get_node("Orbit").playing and not sounds.has_node("GrindRadio"))
	var music = AudioServer.get_bus_index("Music")
	assert(sounds.get_node("Orbit").bus == "Music")
	var room = check_music_bus()
	var wet = room.wet
	assert(await bridge())
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	await frames(58)
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	assert(is_equal_approx(room.wet,wet))
	if "--no-radio" in args:
		assert(not sounds.has_node("GrindRadio") and sounds.get_node("Orbit").playing)
		assert(sounds.get_node("Pulse").playing and sounds.get_node("Rail").playing)
		await tap(KEY_ESCAPE)
		assert(not card())
		await press("Settings")
		await press("Sound and accessibility")
		assert(music_setting().is_empty())
		paused = false
		await finish("FALLBACK SMOKE PASSED")
		return

	var player = sounds.get_node("GrindRadio")
	var first = current_track()
	var view = root.get_camera_3d().get_parent()
	var bus = AudioServer.get_bus_index("RadioPatrol")
	assert(bus > 0 and AudioServer.get_bus_send(bus) == "SFX")
	assert(view.get_node("AirMob").bus == "RadioPatrol" and view.get_node("AirMobB").bus == "RadioPatrol")
	assert(view.get_node("AirMobRoom").bus == "Reflections" and view.get_node("GroundMob").bus == "SFX")
	assert(player.bus == "Music" and absf(player.volume_db + 4.5) < .1)
	player.seek(12)
	await frames(10)
	assert(await check_faders(view))
	assert(current_track() == first and player.get_playback_position() >= 12)
	# A hit stop changes the simulation clock, while the song and mixer keep time.
	Engine.time_scale = .32
	await frames(5)
	assert(current_track() == first and is_equal_approx(AudioServer.playback_speed_scale,1))
	Engine.time_scale = 1
	assert(await switch_score(false))
	assert(not player.playing and sounds.get_node("Orbit").playing and sounds.get_node("Board").playing)
	assert(is_equal_approx(room.wet,wet))
	assert(view.get_node("AirMob").bus == "SFX")
	assert(await switch_score(true))
	assert(current_track() == first and player.get_playback_position() >= 12)
	assert(view.get_node("AirMobB").bus == "RadioPatrol")
	await tap(KEY_ESCAPE)
	assert(paused and player.stream_paused and room.wet == 0 and card().accessibility_name.contains(first))
	var position = player.get_playback_position()
	await capture("radio-pause")
	await frames(8)
	assert(absf(player.get_playback_position() - position) < .05)
	var seen = [first]
	for skip in 3:
		if skip == 0: await tap(KEY_F)
		if skip == 1: await pad(JOY_BUTTON_X)
		if skip == 2: await click_at(card().get_global_rect().get_center())
		assert(paused and not player.playing)
		var title = card().accessibility_name
		await tap(KEY_ESCAPE)
		var song = current_track()
		assert(title.contains(song) and not seen.has(song))
		seen.append(song)
		if skip < 2: await tap(KEY_ESCAPE)

	var library = Array(ResourceLoader.list_directory("res://assets/music/GrindRadio/")).filter(
		func(file): return file.ends_with(".ogg"))
	# The base set and expansion share one shuffle. Walk the actual library.
	assert(library.size() >= 25)
	if "--longplay" in args: assert(library.size() == 105)
	while seen.size() <= library.size():
		var previous = current_track()
		player.seek(player.stream.get_length() - .12)
		for frame in 120:
			await physics_frame
			if player.playing and player.stream and player.stream.resource_path.get_file().get_basename() != previous: break
		var song = current_track()
		assert(previous != song and player.get_playback_position() < 1)
		if seen.size() < library.size(): assert(not seen.has(song))
		seen.append(song)
	for file in library: assert(seen.has(file.get_basename()))
	print("Shuffle: ",seen)
	# Two skips before resume bypass the single prefetched song.
	await tap(KEY_ESCAPE)
	await tap(KEY_F)
	var skipped = card().accessibility_name
	await tap(KEY_F)
	assert(card().accessibility_name != skipped)
	var selected = card().accessibility_name
	await tap(KEY_ESCAPE)
	assert(selected.contains(current_track()))
	player.seek(8)
	await frames(10)
	await tap(KEY_ESCAPE)
	await press("Return to ship")
	await press("Abandon mission and")
	await frames(10)
	assert(sounds.get_node("Orbit").playing and not player.playing)
	assert(await bridge())
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(15)
	assert(selected.contains(current_track()) and player.get_playback_position() >= 8)
	assert(AudioServer.get_bus_effect_count(music) == 4 and is_equal_approx(room.wet,wet))
	DirAccess.remove_absolute("user://smoke-settings.cfg")
	await finish("RADIO SMOKE PASSED")
