extends "res://tools/AcousticsSmoke.gd"

func takes(prefix):
	return sounds.get_children().filter(func(n): return n.name.trim_suffix("2").trim_suffix("3") == prefix and n.volume_db > -60)

# Keep the score, weather and motor running. Use a real landing and mob AI,
# then move the board down the same straight at a controlled speed.
func encounter():
	await place(5, 120)
	rider.position.y -= 70
	rider.velocity = Vector2(0, 280)
	begin_take()
	rider.set_physics_process(true)
	await frames(35)
	assert(rider.is_on_floor() and not takes("LandSnow").is_empty())
	rider.set_physics_process(false)
	var grub = spawn("Glow Grub", 290)
	grub.set_process(true)
	await frames(124)
	assert(not takes("Spot").is_empty() and not takes("Snarl").is_empty())
	kit.Strike(rider,grub,0,1,1000,false)
	await frames(37)
	assert(not is_instance_valid(grub) and takes("BreakLight").size() == 1)
	rider.velocity = Vector2(360,0)
	var pass_position
	var puff = view.get_node("Slipstream")
	for i in 176:
		if i == 47:
			# Overtake a round travelling at 240 px/s.
			kit.SampleShot(actors,rider.position+Vector2(74,-42),0,rider)
		rider.position.x += 6
		await physics_frame
		if puff.playing:
			assert(puff.bus == "Ambience")
			if pass_position == null: pass_position = puff.position
		if i == 120: assert(sounds.get_node("Turbulence").volume_db > -30)
	assert(pass_position != null)
	assert(takes("Whiz").size() == 1 and takes("Whiz")[0].bus == "Left")
	# The pitch should reflect a 120 px/s overtake, including at high refresh rates.
	var pitch = takes("Whiz")[0].pitch_scale
	assert(absf(pitch - .904) < .02, str(pitch))
	rider.velocity = Vector2.ZERO
	await frames(56)
	assert(not sounds.get_node("Turbulence").playing)
	end_take("encounter")
	return true

func passes():
	# No whoosh for a hit, a distant shot, or a second pass by a returning blade.
	await place(7)
	for y in [-14,-84]:
		var shot = kit.SampleShot(actors,rider.position+Vector2(-92,y),0,rider)
		await frames(42)
		assert(is_instance_valid(shot) == (y == -84))
		if is_instance_valid(shot): shot.queue_free()
		assert(takes("Whiz").size() == 1)
	kit.SetVisualOptions(true)
	begin_take()
	var blade = kit.SampleShot(actors,rider.position+Vector2(-104,-42),2,rider)
	await frames(40)
	assert(takes("Whiz").size() == 2 and takes("Whiz")[1].bus == "Right")
	assert(absf(takes("Whiz")[1].pitch_scale - .978) < .02)
	var heard_at = Time.get_ticks_msec()
	await frames(64)
	assert(takes("Whiz").size() == 2)
	if is_instance_valid(blade): blade.queue_free()
	end_take("pass")
	# The mixer's cooldown uses real time, even in accelerated fixed-fps runs.
	while Time.get_ticks_msec() - heard_at < 225: await process_frame
	# A vertical shot has no horizontal exit direction. Pan to the side it passes.
	var drop = kit.SampleShot(actors,rider.position+Vector2(-32,-112),5,rider)
	await frames(41)
	assert(takes("Whiz").size() == 3 and takes("Whiz")[2].bus == "Left")
	assert(absf(takes("Whiz")[2].pitch_scale - .978) < .02)
	if is_instance_valid(drop): drop.queue_free()
	kit.SetVisualOptions(false)
	return true

func landings():
	begin_take()
	for entry in [[0,"Land"],[7,"LandRock"],[5,"LandSnow"],[2,"LandLeaf"],[4,"LandSand"],[6,"LandReef"]]:
		var tile = tiles[4*entry[0]]
		rider.ResetTransientState()
		rider.position = tile.position + Vector2(650,tile.GetGroundYAt(650)-102)
		rider.velocity = Vector2(0,280)
		rider.set_physics_process(true)
		var heard = false
		var suspension = sounds.get_node("Suspension")
		var thump = false
		for i in 60:
			await physics_frame
			if i in [16,21,26]:
				heard = heard or takes(entry[1]).any(func(n): return n.playing)
				thump = thump or (suspension.playing and suspension.bus=="Board")
		assert(rider.is_on_floor() and heard, str(entry))
		assert(thump,str(entry))
		rider.set_physics_process(false)
	end_take("surfaces")
	return true

func joints():
	var ramp = tiles[2].get_node("Rail1_1")
	assert(ramp.NextRail != null and ramp.NextRail.NextRail != null)
	# Keep a random balance failure from ending this take before the second joint.
	rider.BalanceNoiseMagnitude = 0
	rider.BalanceDriftRate = 0
	rider.BalanceMaxDriftRate = 0
	rider.ResetTransientState()
	rider.position = ramp.StartPoint + Vector2(0,-40)
	rider.velocity = Vector2(0,10)
	rider.set_physics_process(true)
	await frames(3)
	rider.position = ramp.StartPoint + Vector2(8,-8)
	rider.velocity = Vector2(240,68)
	begin_take()
	Input.action_press("grind")
	await frames(3)
	Input.action_release("grind")
	assert(rider.IsGrinding and takes("Joint").is_empty() and takes("JointSoft").is_empty())
	await frames(23)
	var clicks = takes("Joint")+takes("JointSoft")
	assert(rider.IsGrinding and clicks.size() == 1 and clicks[0].bus == "Board")
	assert(sounds.get_node("Turbulence").pitch_scale > 1.1)
	await frames(68)
	assert((takes("Joint")+takes("JointSoft")).size() == 2)
	end_take("joints")
	rider.set_physics_process(false)
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	return true

func reactions():
	await place(0, 480)
	var interrupted = spawn("Glow Grub",95)
	interrupted.set_process(true)
	for i in 60:
		if kit.Warning(): break
		await physics_frame
	assert(kit.Warning())
	interrupted.TakeDamage(1,rider)
	await frames(22)
	assert(takes("Snarl").size() == 1)
	interrupted.queue_free()
	await frames(25)
	begin_take()
	var unit = spawn("Foundry Plow", 295)
	unit.set_process(true)
	unit.TakeDamage(ceil(unit.MaxHealth*.71), rider)
	await frames(74)
	assert(takes("Sputter").size() == 1)
	kit.Strike(rider,unit,0,1,1000,false)
	await frames(68)
	assert(takes("BreakHeavy").size() == 1)
	var crystal = spawn("Hail Prism",-130)
	await frames(15)
	kit.Strike(rider,crystal,0,1,1000,false)
	await frames(55)
	assert(takes("BreakCrystal").size() == 1)
	end_take("breaks")
	# Let each guardian enter the arena; remove it before the first volley.
	begin_take()
	var drives = ["Keeper","Fang","Spore","Sun","Hollow","Crown"]
	for i in drives.size():
		var boss = load("res://scenes/enemies/CombatDrone.tscn").instantiate()
		boss.position = rider.position + Vector2(170,-92)
		boss.ConfigureBoss(true,1,i)
		actors.add_child(boss)
		await frames(9)
		assert(sounds.get_node(drives[i]+"Drive").playing,drives[i])
		await frames(44)
		boss.queue_free()
		await frames(18)
	end_take("guardians")
	return true

func sites():
	var source = view.get_node("Landmark")
	assert(source is AudioStreamPlayer3D and source.bus == "Ambience")
	# Discard any event already in progress from the guardian arena.
	source.stop()
	var last = 0
	for i in ZONES.size():
		# The gallery's Jungle and Underwater straights have no sound
		# source within 340 px of the center. Listen on the next ramp.
		var tile = tiles[i*4 + (1 if ZONES[i] in ["Jungle","Underwater"] else 0)]
		rider.position = tile.position + Vector2(620,tile.GetGroundYAt(620)-32)
		var capture_site = recorder and i in [1,2,6,7]
		if capture_site: begin_take()
		var start = Engine.get_physics_frames()
		for tick in 700:
			await physics_frame
			if source.playing and source.stream.resource_path.get_file().begins_with("Local"+ZONES[i]): break
		var elapsed = Engine.get_physics_frames() - start
		assert(elapsed < 700, ZONES[i])
		assert(i == 0 or Engine.get_physics_frames() - last > 240)
		last = Engine.get_physics_frames()
		var site = source.position
		print(source.stream.resource_path.get_file()," at ",site," after ",elapsed," ticks")
		assert(absf(site.x-rider.position.x) <= 340 and site.z < 0)
		if capture_site:
			await frames(140)
			end_take("site-"+ZONES[i])
		if i == 0:
			# A 3D player reports playing as soon as the sound is queued.
			# Let the following physics tick start it before checking pause.
			await frames(3)
			assert(source.has_stream_playback())
			paused = true
			await frames(3)
			assert(source.stream_paused)
			paused = false
			await frames(3)
			# Open inventory with one voice playing and another queued to start.
			var queued = view.get_node("Slipstream")
			await process_frame
			queued.play()
			await tap(KEY_I)
			assert(source.stream_paused and not queued.can_process())
			assert(queued.get_playback_position() == 0)
			await tap(KEY_I)
			await frames(3)
			assert(queued.can_process() and queued.playing)
			assert(not source.stream_paused and source.position == site)
			var near = source.volume_db
			rider.position.x += 860
			await frames(3)
			assert(source.position == site and source.volume_db < near-25)
	current_scene.TryCompleteMission()
	await frames(3)
	assert(current_scene.IsMissionComplete() and not source.playing and not view.get_node("Slipstream").playing)
	return true

func run():
	await gallery()
	assert(await encounter())
	for bus in ["Music","Ambience","Board","UI"]: AudioServer.set_bus_mute(AudioServer.get_bus_index(bus),true)
	assert(await passes())
	assert(await landings())
	AudioServer.set_bus_mute(AudioServer.get_bus_index("Board"),false)
	assert(await joints())
	AudioServer.set_bus_mute(AudioServer.get_bus_index("Board"),true)
	assert(await reactions())
	AudioServer.set_bus_mute(AudioServer.get_bus_index("Ambience"),false)
	assert(await sites())
	await close_gallery("FIELD AUDIO SMOKE PASSED")
