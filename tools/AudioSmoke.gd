extends "res://tools/MenuSmoke.gd"

# Windowed only. With --record-effects use real time (no --fixed-fps). Tap
# the game's Master bus after the limiter; never open an input device.
var recorder: AudioEffectRecord
var sounds: Node

func begin_take():
	if recorder:
		recorder.set_recording_active(true)

func end_take(label):
	if not recorder: return
	recorder.set_recording_active(false)
	var clip = recorder.get_recording()
	assert(clip and clip.get_length() > 1)
	var pcm = clip.data
	var peak := 0
	for i in range(0,pcm.size(),2):
		peak = maxi(peak, absi(pcm.decode_s16(i)))
	assert(peak > 1000 and peak < 32767, "%s peak: %d" % [label, peak])
	var path = "user://smoke-sound-" + label + ".wav"
	assert(clip.save_to_wav(path) == OK)
	print(ProjectSettings.globalize_path(path), "  ", clip.get_length(), " s, peak %.1f dBFS" % linear_to_db(peak / 32768.0))

func bridge():
	# A real-time scene load can run several catch-up physics ticks before
	# the first deck draw. The station is selected in the deck's _Process.
	for i in 4: await process_frame
	await open_bridge()
	assert(not sounds.get_node("Board").playing)
	return true

func run():
	var args = OS.get_cmdline_user_args()
	assert("--campaign" in args and DisplayServer.get_name() != "headless")
	var state = root.get_node("GameState")
	sounds = state.get_node("Sounds")
	if "--record-effects" in args:
		recorder = AudioEffectRecord.new()
		AudioServer.add_bus_effect(0, recorder)
	for voice in sounds.get_children():
		assert(voice.stream and voice.stream.get_length() > .05, str(voice.name))
		if voice.stream is AudioStreamOggVorbis: assert(voice.stream.loop)
	for side in ["Left","Right"]:
		assert(AudioServer.get_bus_send(AudioServer.get_bus_index(side)) == "SFX")
	DirAccess.remove_absolute(SAVE)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	await press("Settings")
	await press("Sound and accessibility")
	check_settings()
	var chirps = current_scene.find_children("*","CheckBox",true,false).filter(func(b): return b.text == "Dialogue chirps")[0]
	chirps.button_pressed = false
	await press("Apply")
	var config = ConfigFile.new()
	assert(config.load("user://smoke-settings.cfg") == OK and config.get_value("settings","chirps") == 0)
	chirps.button_pressed = true
	await press("Apply")
	if recorder: await frames(14)
	begin_take()
	for test in ["Ren","Iva","crew"]:
		await press("Hear "+test)
		var line = current_scene.find_child("Dialogue",true,false)
		assert(line.playing and line.bus == "UI")
		if recorder: await frames(58)
	end_take("radio")
	await press("Back")
	await press("Back")
	await press("New game")
	begin_take()
	await press("Slot 1")
	var shot = current_scene.get_node("Prologue/Signal")
	assert(shot.get_node("Dialogue").playing and shot.get_node("Foley").playing)
	if recorder:
		await frames(1460)
	else:
		for i in 3: await tap(KEY_ENTER)
		await frames(12)
	assert(shot.get_node("RailSignal").playing and not shot.get_node("Foley").playing)
	if recorder: await frames(130)
	end_take("opening")
	await tap(KEY_ESCAPE)
	await frames(10)
	assert(not is_instance_valid(shot) and sounds.get_node("Ship").playing)
	assert(await bridge())
	assert(await ride_take())
	assert(await keeper_take(state))
	if recorder: AudioServer.remove_bus_effect(0,AudioServer.get_bus_effect_count(0)-1)
	DirAccess.remove_absolute("user://smoke-settings.cfg")
	await finish("AUDIO SMOKE PASSED")

func ride_take():
	begin_take()
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	await frames(58)
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var rider = current_scene.get_node("Player")
	assert(sounds.get_node("Board").playing and not sounds.get_node("Ship").playing)
	var target = dummy(rider,Vector2(190,0),2)
	Input.action_press("ride_jump")
	await frames(33)
	assert(sounds.get_node("Charge").playing and sounds.get_node("Charged").playing)
	Input.action_release("ride_jump")
	await frames(3)
	await tap(KEY_1)
	await frames(30)
	assert(sounds.get_node("Ice").playing and not is_instance_valid(target))
	await frames(40)
	assert(rider.is_on_floor() and not sounds.get_node("Charge").playing)
	current_scene.CollectMineral(1,1)
	await frames(30)
	# Catch a real rail on the first deck with the starter Hardlight Shield.
	rider.position = Vector2(470,80)
	rider.velocity = Vector2(180,100)
	Input.action_press("grind")
	await frames(10)
	assert(rider.IsGrinding and sounds.get_node("Shield").playing)
	var rails = ["Steel","Chain","Fiber","Stone"].filter(func(n): return sounds.get_node(n).playing)
	assert(rails.size() == 1)
	rider.TakeDamage(1)
	await frames(3)
	assert(sounds.get_node("Block").playing and not sounds.get_node("Damage").playing)
	if recorder: await frames(23)
	Input.action_release("grind")
	Input.action_press("ride_jump")
	await frames(13)
	Input.action_release("ride_jump")
	await frames(56)
	assert(not sounds.get_node(rails[0]).playing)
	await tap(KEY_I)
	for i in 4: await process_frame
	assert(current_scene.has_node("Hud/Loadout") and sounds.get_node("Board").stream_paused)
	await tap(KEY_I)
	for i in 4: await process_frame
	assert(not current_scene.has_node("Hud/Loadout"))
	assert(sounds.get_node("Board").playing and not sounds.get_node("Board").stream_paused)
	await frames(23)
	# Compare the shield ring with an unshielded hit and the low-hull pulse.
	for i in 40:
		if rider.Barrier == 0: break
		await physics_frame
	assert(rider.Barrier == 0)
	rider.TakeDamage(9)
	await frames(4)
	assert(not rider.IsDead and rider.Life <= .25*rider.Capacity)
	assert(sounds.get_node("Damage").playing and sounds.get_node("LowHull").playing)
	await frames(51)
	current_scene.TryCompleteMission()
	assert(sounds.get_node("Extract").playing)
	await frames(66)
	assert(not sounds.get_node("Board").playing and not sounds.get_node("Air").playing)
	end_take("ride")
	await tap(KEY_ENTER)
	await frames()
	assert(current_scene.get_node("Dialogue").playing)
	return true

func keeper_take(state):
	assert(state.StartNewCampaign())
	var fixture = load("res://tools/CampaignFixtures.cs").new()
	assert(fixture.StageGuardian(state,0,false))
	fixture.free()
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	assert(await bridge())
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(100)
	var rider = current_scene.get_node("Player")
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var boss = level.get_node("SpawnedActors/Guardian")
	var tiles = level.get_node("TileGenerator").get_children()
	var border = tiles.filter(func(t): return t.has_method("GetGroundYAt") and t.Transition)[0]
	rider.GodMode = true
	begin_take()
	rider.position = border.position + Vector2(80,130)
	for n in 160:
		if current_scene.has_node("Dialogue"): break
		await physics_frame
	assert(current_scene.has_node("Dialogue") and current_scene.get_node("Dialogue").stream.resource_path.ends_with("IvaQuick.wav"))
	await frames(44)
	rider.position = boss.position + Vector2(-110,85)
	for n in 350:
		if boss.PressWarning: break
		await physics_frame
	assert(boss.PressWarning)
	var floor_y = rider.position.y
	# Allow 200 ms after the first and last ticks for output and reaction.
	# An instantaneous scripted release would mask the third tick with the jump.
	const RESPONSE_FRAMES = 12
	var ticks = []
	var tick = sounds.get_node("Tick")
	while boss.PressWarning:
		await physics_frame
		if tick.playing and not tick.pitch_scale in ticks:
			ticks.append(tick.pitch_scale)
			if ticks.size() != 2: await frames(RESPONSE_FRAMES)
			if ticks.size() == 1: Input.action_press("ride_jump")
			if ticks.size() == 3: Input.action_release("ride_jump")
	assert(ticks.size()==3 and rider.position.y < floor_y-42, str(ticks))
	print("Keeper: %d ms response, %.1f px above the 42 px strike" % [RESPONSE_FRAMES*1000/60, floor_y-rider.position.y-42])
	assert(sounds.get_node("Press").playing)
	await frames(65)
	end_take("keeper")
	return true
