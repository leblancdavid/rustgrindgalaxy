extends "res://tools/AudioSmoke.gd"

# Full-kit gallery. Hold the rider still and mute the backing tracks to compare
# the same impact and moving sources through the actual mission mixer.
const ZONES = ["Industrial","Station","Jungle","Hills","Desert","Mountain","Underwater","Caves","Ruins","City"]
var route = preload("res://tools/RouteFixtures.cs").new()
var kit = preload("res://tools/MobFixtures.cs").new()
var rider
var actors
var tiles
var view
var room
var echo
var tone
var reverb

func place(zone, x = 640):
	var tile = tiles[4*zone]
	rider.position = tile.position + Vector2(x, tile.GetGroundYAt(x)-32)
	await frames(55)

func snap(label):
	if not recorder: return
	begin_take()
	await frames(6)
	route.SnapRail(current_scene)
	await frames(99)
	end_take(label)

func regions():
	assert(echo.dry == 0 and not echo.feedback_active)
	var sizes = []
	for i in ZONES.size():
		await place(i)
		assert(sounds.get_node(ZONES[i]).playing)
		assert(absf(sounds.get_node(ZONES[i]).volume_db + 20) < .1)
		assert(echo.tap1_delay_ms == 47 and echo.tap2_delay_ms == 191)
		assert(reverb.wet > 0 and reverb.dry == 1)
		sizes.append(reverb.room_size)
		print(ZONES[i], "  taps %.1f / %.1f dB, size %.2f, wet %.2f, %.0f Hz" %
			[echo.tap1_level_db,echo.tap2_level_db,reverb.room_size,reverb.wet,tone.cutoff_hz])
		if i == 4:
			assert(echo.tap1_level_db < -30)
			AudioServer.set_bus_mute(room, true)
			await snap("dry")
			AudioServer.set_bus_mute(room, false)
		if i == 5: assert(echo.tap2_level_db > echo.tap1_level_db + 9)
		if i == 6: assert(tone.cutoff_hz < 1300 and reverb.wet > .8)
		if i == 7: assert(reverb.room_size > .7 and echo.tap1_level_db > -11)
		if i in [1,4,5,6,7]: await snap(ZONES[i])
	# The gallery normally has hard cuts. Insert a transition on the flat deck
	# into Caves and sample it in both directions with the camera free to lag.
	tiles[28].Transition = true
	var a = sounds.get_node("Underwater")
	var b = sounds.get_node("Caves")
	for x in [1,640,1279,640,1]:
		await place(7,x)
		var t = x/1280.0
		assert(absf(reverb.room_size - lerpf(sizes[6],sizes[7],t)) < .002)
		assert(absf(a.volume_linear**2 + b.volume_linear**2 - .01) < .0002)
		if x == 640: assert(absf(a.volume_db - b.volume_db) < .1)
	tiles[28].Transition = false
	await place(7)
	return true

func spawn(species, dx, power = 100):
	var index = kit.SpeciesIndex(species)
	assert(index >= 0)
	var mob = kit.SpawnAt(index, actors, rider.position + Vector2(dx,-48), -1, power)
	mob.set_process(false)
	return mob

func patrol(group):
	# Either player can be the current voice after a crossfade.
	var a = view.get_node(group)
	var b = view.get_node(group+"B")
	return b if b.playing and (not a.playing or b.volume_db > a.volume_db) else a

func sources():
	var air = view.get_node("AirMob")
	var wet = view.get_node("AirMobRoom")
	var ground = view.get_node("GroundMob")
	assert(view.get_node("RiderListener").is_current())
	var direct = "RadioPatrol" if radio_playing() else "SFX"
	assert(air is AudioStreamPlayer3D and air.bus == direct and wet.bus == "Reflections")
	if direct == "RadioPatrol": assert(AudioServer.get_bus_send(AudioServer.get_bus_index(direct)) == "SFX")
	var rotor = spawn("Rivet Rotor",480)
	var bat = spawn("Echo Bat",-590)
	var roller = spawn("Slag Roller",165)
	await frames(20)
	assert(air.playing and wet.playing and air.stream == wet.stream and air.stream.loop)
	assert(air.stream.resource_path.ends_with("Rotor.ogg") and ground.stream.resource_path.ends_with("Roll.ogg"))
	var far = air.volume_db
	var send = wet.volume_db - far
	var cutoff = air.attenuation_filter_cutoff_hz
	rotor.position.x = rider.position.x + 50
	await frames(22)
	assert(air.volume_db > far+9 and air.attenuation_filter_cutoff_hz > cutoff+5000)
	assert(wet.volume_db - air.volume_db < send - 6)
	if direct == "RadioPatrol":
		assert(absf(sounds.get_node("GrindRadio").volume_db + 5.5) < .1)
	paused = true
	await frames(5)
	assert(air.stream_paused and wet.stream_paused and reverb.dry == 0 and reverb.wet == 0)
	paused = false
	await frames(6)
	assert(air.playing and wet.playing and reverb.wet > 0)
	await tap(KEY_I)
	assert(air.stream_paused and wet.stream_paused and ground.stream_paused)
	await tap(KEY_I)
	await frames(6)
	assert(air.playing and wet.playing and ground.playing)
	rotor.queue_free()
	roller.queue_free()
	var turret = spawn("Kiln Lobber",180)
	bat.position.x = rider.position.x - 150
	await frames(4)
	var incoming = view.get_node("AirMobB")
	assert(air.playing and incoming.playing and air.position.x > incoming.position.x)
	assert(incoming.volume_db < -17 and air.volume_db < -16)
	await frames(9)
	assert(not air.playing and not wet.playing and not ground.playing)
	assert(incoming.stream.resource_path.ends_with("Flutter.ogg") and patrol("GroundMob").stream.resource_path.ends_with("Servo.ogg"))
	bat.position.x = rider.position.x - 650
	turret.process_mode = Node.PROCESS_MODE_DISABLED
	await frames(12)
	assert(not incoming.playing and not view.get_node("AirMobBRoom").playing and not patrol("GroundMob").playing)
	turret.queue_free()
	bat.queue_free()
	return true

func obstruction():
	var rotor = spawn("Rivet Rotor",210)
	await frames(26)
	var air = patrol("AirMob")
	assert(air.playing)
	var clear = air.volume_db
	# Keep the rotor stationary while the wall enters and leaves the path.
	if recorder:
		begin_take()
		await frames(60)
	var wall := StaticBody2D.new()
	var block := CollisionShape2D.new()
	block.shape = RectangleShape2D.new()
	block.shape.size = Vector2(24,160)
	wall.add_child(block)
	wall.position = rider.position + Vector2(105,-62)
	actors.add_child(wall)
	await frames(30)
	assert(air.playing and air.volume_db < clear-7 and air.attenuation_filter_cutoff_hz < 940)
	print("Patrol: %.1f dB behind cover, %.0f Hz" % [air.volume_db-clear,air.attenuation_filter_cutoff_hz])
	if recorder: await frames(60)
	wall.collision_layer = 0
	await frames(30)
	assert(absf(air.volume_db-clear) < .1 and air.attenuation_filter_cutoff_hz > 5000)
	if recorder:
		await frames(48)
		end_take("cover")
	wall.queue_free()
	rotor.velocity.x = -325
	await frames(25)
	var approaching = air.pitch_scale
	rotor.velocity.x = 325
	await frames(25)
	assert(approaching > air.pitch_scale*1.09 and approaching < air.pitch_scale*1.16)
	rotor.queue_free()
	await frames(20)
	return true

func pass_by(species, side, label):
	if not recorder: return
	var mob = spawn(species,side*600)
	mob.velocity.x = -side*240
	begin_take()
	for tick in 300:
		mob.position.x = rider.position.x + side*(600-4*tick)
		await physics_frame
		if tick in [60,150,240]:
			var air = patrol("AirMob")
			assert(air.playing and not air.stream_paused and air.volume_db > -30, str(label,tick,air.volume_db,paused,rider.can_process()))
	mob.queue_free()
	await frames(24)
	var clip = end_take(label)
	# Measure both halves of the stereo master. A centered/doubled source,
	# swapped axis or camera listener should fail the pass-by test.
	var data = clip.data
	# Use fractions of the actual take. The dummy driver's sample clock
	# can drift relative to the 324 physics ticks on a busy machine.
	var samples = data.size()/4.0
	var ratios = []
	for half in 2:
		var power = Vector2.ZERO
		var first = roundi((half*120+24)*samples/324.0)
		var last = roundi((half*120+138)*samples/324.0)
		for i in range(first,last):
			var frame = Vector2(data.decode_s16(4*i),data.decode_s16(4*i+2))
			power += frame*frame
		assert(power.x > 0 and power.y > 0, "Missing stereo audio: " + label)
		ratios.append(linear_to_db(sqrt(power.y/power.x)))
	print(label, " R/L %.1f then %.1f dB" % ratios)
	assert(side*ratios[0] > 2 and side*ratios[1] < -2)
	return true

func steps(species, prefix):
	var walker = spawn(species,230)
	walker.set_process(true)
	begin_take()
	var takes = {}
	for tick in 100:
		await physics_frame
		var feet = patrol("GroundMob")
		if feet.playing and feet.stream is AudioStreamWAV:
			var clip: String = feet.stream.resource_path.get_file()
			assert(clip.begins_with(prefix),str(clip))
			takes[clip] = true
	assert(takes.size() == 3, str(takes))
	walker.queue_free()
	await frames(22)
	assert(not patrol("GroundMob").playing)
	end_take(prefix)
	return true

func gallery():
	assert(DisplayServer.get_name() != "headless")
	root.add_child(route)
	root.add_child(kit)
	assert(route.PrepareGallery(root.get_node("GameState")))
	kit.Prepare()
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	sounds = root.get_node("GameState/Sounds")
	rider = current_scene.get_node("Player")
	rider.GodMode = true
	rider.set_physics_process(false)
	rider.velocity = Vector2.ZERO
	view = root.get_camera_3d().get_parent()
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	actors = level.get_node("SpawnedActors")
	tiles = level.get_node("TileGenerator").get_children().filter(func(t): return t.has_method("GetGroundYAt"))
	for enemy in get_nodes_in_group("mobs"): enemy.queue_free()
	room = AudioServer.get_bus_index("Reflections")
	tone = AudioServer.get_bus_effect(room,1)
	echo = AudioServer.get_bus_effect(room,2)
	reverb = AudioServer.get_bus_effect(room,3)
	if "--record-effects" in OS.get_cmdline_user_args():
		recorder = AudioEffectRecord.new()
		AudioServer.add_bus_effect(0,recorder)

func close_gallery(marker):
	if recorder: AudioServer.remove_bus_effect(0,AudioServer.get_bus_effect_count(0)-1)
	route.queue_free()
	kit.queue_free()
	await finish(marker)

func run():
	await gallery()
	for bus in ["Music","Ambience","Board","UI"]: AudioServer.set_bus_mute(AudioServer.get_bus_index(bus),true)
	assert(await regions())
	assert(await sources())
	assert(await obstruction())
	await frames(40)
	if recorder:
		assert(await pass_by("Rivet Rotor",1,"rotor"))
		assert(await pass_by("Echo Bat",-1,"wings"))
	assert(await steps("Canopy Ox","Step"))
	assert(await steps("Glow Grub","Skitter"))
	await close_gallery("ACOUSTICS SMOKE PASSED")
