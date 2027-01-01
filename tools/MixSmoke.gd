extends "res://tools/FieldAudioSmoke.gd"

var tricks = preload("res://tools/TrickFixtures.cs").new()

# Repeat the same three attacks against stationary shells. Use the real grab
# socket and let the mortar resolve on its normal delayed physics tick.
func duel(label):
	rider.GravityScale = .001
	var start = tiles[4].position + Vector2(590,-45)
	begin_take()
	for pair in [["chain_lightning","Rivet Rotor"],["ice_lance","Hail Prism"],["cinder_mortar","Foundry Plow"]]:
		rider.ResetTransientState()
		rider.position = start
		rider.velocity = Vector2.ZERO
		tricks.EquipGuard(rider,pair[0],"",false)
		rider.set_physics_process(true)
		# Keep the rotor alive for its metal hit; let the prism break.
		var mob = spawn(pair[1],145,150 if pair[0] == "chain_lightning" else 100)
		mob.position.y = rider.position.y-15
		var hp = mob.CurrentHealth
		await frames(15)
		Input.action_press("trick_grab")
		await frames(12)
		Input.action_release("trick_grab")
		match pair[0]:
			"chain_lightning":
				assert(sounds.get_node("ChainArc").bus == "Right" and takes("Hit").size() == 1)
			"ice_lance":
				assert(sounds.get_node("IceTrail").bus == "Right" and takes("BreakCrystal").size() == 1)
			"cinder_mortar":
				assert(mob.CurrentHealth == hp and takes("MortarBurst").is_empty())
				assert(sounds.get_node("MortarAir").bus == "Right")
		await frames(31)
		assert(not is_instance_valid(mob) or mob.CurrentHealth < hp,pair[0])
		if pair[0] == "cinder_mortar":
			assert(sounds.get_node("MortarBurst").bus == "Right" and takes("Debris").size() == 1)
			assert(takes("HitPlate").size() == 1)
		if is_instance_valid(mob): mob.queue_free()
		await frames(19)
	rider.set_physics_process(false)
	await frames(16)
	end_take(label)
	return true

func weapons():
	# Exercise Start through the actual grab socket. The three launches in
	# duel() already have their own timing, material and direction checks.
	var cues = {
		"flamethrower":["Ignite","Torch"], "blast_furnace":["Fire"],
		"acid_spit":["Acid","AcidSplash"], "spore_bloom":["Spores","BloomPop"], "caustic_wake":["Wake","WakeDrop"],
		"frost_nova":["Nova"], "shatter":["Shatter"], "velocity_cannon":["Cannon","BoltTrail"],
		"static_discharge":["Discharge"], "prism_beam":["Light","RayTrail"], "judgment_mark":["Mark"],
		"halo_blades":["Blades","BladeSweep"], "executioner":["Sever","VoidSlice"], "gravity_well":["Well"],
		"void_rupture":["Void"]
	}
	assert(tricks.OffenseIds().size() == cues.size()+3)
	begin_take()
	for id in cues:
		rider.ResetTransientState()
		rider.position = tiles[4].position + Vector2(590,-45)
		rider.velocity = Vector2.ZERO
		tricks.EquipGuard(rider,id,"",false)
		rider.set_physics_process(true)
		var target = dummy(rider,Vector2(20 if id == "static_discharge" else -145,16),200)
		await frames(6)
		Input.action_press("trick_grab")
		await frames(10)
		Input.action_release("trick_grab")
		if id == "caustic_wake": assert(takes("WakeDrop").is_empty())
		for cue in cues[id]:
			if cue != "WakeDrop": assert(not takes(cue).is_empty(),id+": "+cue)
		await frames(38)
		if id == "caustic_wake": assert(not takes("WakeDrop").is_empty())
		target.queue_free()
		rider.set_physics_process(false)
	await frames(28)
	assert(not sounds.get_node("Torch").playing)
	end_take("weapons")
	return true

# Cooldowns run on the playback clock. At uncapped render speeds the 41
# physics ticks between separate strikes can take less than 88 ms.
func impact_gap(ticks, cooldown_ms):
	var until = Time.get_ticks_msec() + cooldown_ms
	await frames(ticks)
	while Time.get_ticks_msec() < until: await physics_frame

func armor():
	var heavy = spawn("Foundry Plow",135)
	var plant = spawn("Barb Orchid",-150)
	var prism = spawn("Hail Prism",165)
	await impact_gap(30,88)
	begin_take()
	await frames(12)
	kit.Strike(rider,prism,0,1,.5,false)
	assert(takes("HitCrystal").size() == 1)
	prism.queue_free()
	await impact_gap(41,88)
	kit.Strike(rider,plant,0,1,.5,false)
	# An area hit on a second material shares the first impact's cooldown.
	var n = takes("HitPlate").size()
	kit.Strike(rider,heavy,0,1,.5,false)
	assert(takes("HitBloom").size() == 1 and takes("HitPlate").size() == n)
	assert(sounds.get_node("HitBloom").bus == "Left")
	await impact_gap(41,88)
	kit.Strike(rider,heavy,0,1,1,false)
	assert(heavy.CurrentHealth == 75 and takes("HitPlate").size() == n+1 and takes("Crack").is_empty())
	await frames(41)
	kit.Strike(rider,heavy,0,1,3,false)
	assert(heavy.CurrentHealth == 45 and sounds.get_node("Crack").bus == "Right")
	var hammer = sounds.get_node("Hammer")
	assert(hammer.playing and hammer.bus=="Right")
	await impact_gap(46,135)
	tricks.TuneBoard(rider)
	# Repeat the same real critical roll with the capped test passive.
	var roll = 0
	for i in 100:
		seed(i)
		if randf() < .55:
			roll = i
			break
	seed(roll)
	kit.Strike(rider,heavy,0,1,1,false)
	assert(heavy.CurrentHealth == 30 and sounds.get_node("Critical").bus == "Right",str(heavy.CurrentHealth))
	assert(hammer.playing and hammer.bus=="Right")
	await impact_gap(47,135)
	hammer.stop()
	kit.Strike(rider,heavy,0,1,100,true)
	assert(not hammer.playing)
	assert(not takes("BreakHeavy").is_empty() and takes("Debris").size() == 2)
	await impact_gap(85,330)
	plant.queue_free()
	end_take("armor")
	# A single hit can both crack armor and earn the critical accent.
	# Check the other side so a stale player cannot satisfy either test.
	var other = spawn("Foundry Plow",-135)
	seed(roll)
	kit.Strike(rider,other,0,-1,4,false)
	assert(other.CurrentHealth == 30 and sounds.get_node("Crack").bus == "Left")
	assert(sounds.get_node("Critical").bus == "Left" and hammer.bus=="Left")
	# A periodic hit on the left takes the impact slot. A simultaneous
	# critical on the right should still sound, without another shell hit.
	await impact_gap(46,235)
	var right = spawn("Hail Prism",165)
	kit.Strike(rider,other,0,-1,.5,true)
	seed(roll)
	kit.Strike(rider,right,0,1,1,false)
	assert(takes("HitCrystal").size() == 1 and sounds.get_node("Critical").bus == "Right")
	right.queue_free()
	other.queue_free()
	await frames(46)
	return true

func board():
	var ramp = tiles[3].get_node("Rail1_1")
	rider.GravityScale = 1
	rider.BalanceNoiseMagnitude = 0
	rider.BalanceDriftRate = 0
	rider.BalanceMaxDriftRate = 0
	rider.ResetTransientState()
	rider.position = ramp.StartPoint + Vector2(0,-40)
	rider.velocity = Vector2(0,10)
	rider.set_physics_process(true)
	await frames(4)
	rider.position = ramp.StartPoint + Vector2(8,-8)
	rider.velocity = Vector2(360,68)
	begin_take()
	Input.action_press("grind")
	await frames(3)
	Input.action_release("grind")
	assert(rider.IsGrinding and sounds.get_node("Coils").playing)
	for tick in 48:
		if rider.GrindBalance > .74: break
		Input.action_press("ui_right")
		await physics_frame
	Input.action_release("ui_right")
	await frames(5)
	assert(rider.IsGrinding and sounds.get_node("Unsteady").playing)
	assert(rider.velocity.y < -30 and sounds.get_node("Strain").playing,str(rider.velocity))
	await frames(48)
	rider.set_physics_process(false)
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	await frames(36)
	for voice in ["Coils","Strain","Unsteady"]: assert(not sounds.get_node(voice).playing,voice)
	end_take("climb")
	# Two empty grabs in a charged jump earn the linked landing accent.
	# With no visible target neither grab should fire the lance.
	tricks.EquipGuard(rider,"ice_lance","",false)
	rider.position = tiles[0].position+Vector2(210,160)
	rider.set_physics_process(true)
	await frames(15)
	assert(rider.is_on_floor())
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(4)
	for i in 2:
		Input.action_press("trick_grab")
		await frames(3)
		Input.action_release("trick_grab")
		await frames(17)
		assert(not sounds.get_node("Ice").playing)
	await frames(41)
	assert(rider.LastLandingPerfect and sounds.get_node("Combo").bus == "Board",rider.LastLandedComboSummary)
	rider.set_physics_process(false)
	# Hold speed constant while swapping the Board slot in the live loadout.
	rider.ResetTransientState()
	rider.velocity = Vector2(360,0)
	var motor = sounds.get_node("Board")
	await frames(48)
	var pitch = motor.pitch_scale
	var level = motor.volume_db
	for gear in [1,21,0]:
		tricks.FitBoard(rider,gear)
		await frames(36)
		assert(absf(motor.pitch_scale/pitch - (1-.056*gear/21)) < .001)
		assert(absf(motor.volume_db-level) < .1)
	return true

func deck_take():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames(20)
	var pilot = current_scene.get_node("Deck/Player")
	var deck = current_scene.get_node("Deck/ShipInterior")
	var bays = ["Foundry","Augments","Bridge","Systems","Hangar"]
	var motors = bays.map(func(b): return deck.get_node(b+"/Machinery"))
	assert(deck.get_node("DeckListener").is_current())
	pilot.position = station_stop("Foundry")
	await frames(24)
	begin_take()
	for bay in 5:
		pilot.position = station_stop(bays[bay])
		pilot.velocity = Vector2.ZERO
		await frames(80)
		var motor = motors[bay]
		assert(motor.playing and motor.bus == "Ambience" and motor.stream.loop)
		assert(motor.stream.resource_path.ends_with("Bay"+bays[bay]+".ogg"))
		assert(motor.global_position.x == pilot.position.x and motor.volume_db > -27)
		assert(motors.filter(func(m): return m.playing).size() <= 3)
		assert(absf(reverb.room_size-[.35,.18,.33,.27,.62][bay]) < .01)
	assert(deck.get_node("Maintenance").stream != null)
	await tap(KEY_E)
	assert(sounds.get_node("Hydraulic").bus == "Ambience" and not motors.any(func(m): return m.playing))
	assert(not deck.get_node("Maintenance").playing and reverb.wet == 0)
	await frames(69)
	assert(not current_scene.get_node("Deck").visible)
	await tap(KEY_ESCAPE)
	assert(sounds.get_node("Seal").bus == "Ambience")
	await frames(62)
	assert(current_scene.get_node("Deck").visible)
	assert(motors[4].playing)
	end_take("bays")
	return true

func rooms():
	var state = root.get_node("GameState")
	state.FailActiveMission()
	assert(route.PreparePassages(state))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	rider = current_scene.get_node("Player")
	rider.set_physics_process(false)
	var path = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	# Above and below the hatch and bridge, over the gap, in the basin,
	# and at the entrance to each of the three vertical transitions.
	for t in [[5,140,.72],[5,360,.48],[7,104,.32],[7,163,.22],[6,110,.262],
			[1,523,.69],[2,160,.51],[3,160,.51],[4,160,.51],
			[9,491,.16],[10,537,.72],[11,572,.37],[12,162,.51],[13,787,.69],[16,723,.37]]:
		rider.position = path[t[0]].position+Vector2(620,t[1])
		await frames(44)
		assert(absf(reverb.room_size-t[2]) < .004,str(t,": ",reverb.room_size))
		if t[0] == 9 or t[0] == 10:
			var flow = sounds.get_node("Current")
			assert(flow.playing and flow.bus == "Ambience" and flow.volume_db > -23)
			assert(absf(flow.pitch_scale-(.61 if t[0]==9 else .36)) < .01)
		if t[0] in [11,16]: assert(not sounds.get_node("Current").playing)
	return true

# Four laps of the same ten downhill rails. Keep the backing mix live and
# leave a second after each ride for friction and the upgraded drive to stop.
func long_grind():
	var players = sounds.get_children()
	var friction = ["Steel","Chain","Fiber","Stone"].map(func(c): return sounds.get_node(c))
	var coils = sounds.get_node("Coils")
	var seen = {}
	var busiest = 0
	rider.BalanceNoiseMagnitude = 0
	rider.BalanceDriftRate = 0
	rider.BalanceMaxDriftRate = 0
	tricks.EquipGuard(rider,"","",false)
	tricks.TuneBoard(rider)
	for lap in 4:
		begin_take()
		for zone in ZONES.size():
			var rail = tiles[4*zone+2].get_node("Rail1_1")
			rider.ReviveAt(rail.StartPoint + Vector2(0,-40))
			rider.velocity = Vector2(0,10)
			rider.set_physics_process(true)
			await frames(4)
			rider.position = rail.StartPoint+Vector2(8,-8)
			rider.velocity = Vector2(240,68)
			Input.action_press("grind")
			await frames(3)
			Input.action_release("grind")
			for tick in 110:
				if tick in [15,40,58]:
					var active = friction.filter(func(n): return n.playing and n.volume_db > -35)
					assert(rider.IsGrinding and coils.playing and active.size() == 1,str(lap,zone,tick))
					seen[active[0].name] = true
				if tick%6 == 0: busiest = maxi(busiest,players.filter(func(n): return n.playing).size())
				await physics_frame
			rider.set_physics_process(false)
			rider.ResetTransientState()
			rider.velocity = Vector2.ZERO
			await frames(63)
			assert(not friction.any(func(n): return n.playing))
			assert(not coils.playing and not sounds.get_node("Unsteady").playing)
		end_take("rail-lap-"+str(lap))
		assert(sounds.get_child_count() == players.size() and not current_scene.TimedOut)
	assert(seen.size() >= 3)
	print("Mix check: 40 grinds across ",seen.keys(),", busiest sample: ",busiest," active players")
	return true

# Optional endurance run: repeat the same crowded route in each mix. Ten
# 3.6-second passes per preset, including the quiet approach on either side.
func long_mix():
	var players = sounds.get_children()
	var spatial = view.find_children("*","AudioStreamPlayer3D",true,false)
	spatial.append_array(view.find_children("*","AudioStreamPlayer",true,false))
	var wind = AudioServer.get_bus_effect(AudioServer.get_bus_index("Wind"),0)
	for preset in 5:
		tricks.ListenWith(preset)
		begin_take()
		var busiest = 0
		for zone in ZONES.size():
			var direction = 1 if zone%2 == 0 else -1
			var tile = tiles[4*zone]
			var center = tile.position+Vector2(640,tile.GetGroundYAt(640)-25)
			rider.position = center-Vector2(540*direction,0)
			rider.velocity = Vector2(300*direction,0)
			var pack = []
			for species in ["Glow Grub","Foundry Plow","Rivet Rotor","Echo Bat"]:
				var mob = spawn(species,0)
				mob.position = center + Vector2((pack.size()-1)*100, -58 if pack.size() >= 2 else 7)
				mob.set_process(true)
				pack.append(mob)
			for tick in 216:
				await physics_frame
				rider.position.x += 5*direction
				if tick == 88:
					assert(wind.pan*direction > 0)
					assert(sounds.get_node(ZONES[zone]).playing and (radio_playing() or sounds.get_node("Orbit").playing))
					assert(sounds.get_node("Board").playing and not current_scene.TimedOut)
					route.SnapRail(current_scene)
				if tick in [95,113,131]:
					for mob in pack:
						if is_instance_valid(mob): kit.Strike(rider,mob,0,direction,35,false)
				if tick%6 == 0:
					var live = players.filter(func(n): return n.playing).size()
					live += spatial.filter(func(n): return n.playing).size()
					busiest = maxi(live,busiest)
			for mob in pack:
				if is_instance_valid(mob): mob.queue_free()
		end_take("preset-"+str(preset))
		assert(sounds.get_child_count() == players.size() and busiest >= 10 and busiest < 35)
		print("Mix check: preset ",preset,", busiest sample: ",busiest," active players")
	tricks.ListenWith(0)
	return true

# Listen to one layer at a time in the mission mixer. Include an exact
# depletion: the last panel can fail without the hull taking any damage.
func contacts():
	for bus in ["Music","Ambience","UI"]: AudioServer.set_bus_mute(AudioServer.get_bus_index(bus),true)
	await place(0,310)
	tricks.EquipGuard(rider,"hardlight_shield","",false)
	rider.GodMode = false
	rider.GravityScale = 1
	rider.position.y -= 84
	rider.velocity = Vector2(0,310)
	begin_take()
	rider.set_physics_process(true)
	await frames(25)
	assert(rider.is_on_floor() and sounds.get_node("Suspension").playing)
	await frames(43)
	var target = dummy(rider,Vector2(110,0),500)
	kit.Strike(rider,target,0,1,1,false)
	assert(not sounds.get_node("Hammer").playing)
	ride_button(JOY_BUTTON_DPAD_UP,true)
	await frames(2)
	ride_button(JOY_BUTTON_DPAD_UP,false)
	await frames(42)
	kit.Strike(rider,target,0,1,4,false)
	assert(sounds.get_node("Hammer").playing and sounds.get_node("Hammer").bus=="Right")
	assert(Input.get_joy_vibration_strength(0).is_equal_approx(Vector2(.24,.14)))
	await frames(46)
	rider.GravityScale = .001
	rider.position.y -= 30
	await frames(3)
	Input.action_press("trick_grab")
	await frames(35)
	assert(rider.Barrier==20)
	rider.ReceiveHit(1,target,true,false,false)
	assert(rider.Barrier==10 and sounds.get_node("Block").playing and not sounds.get_node("ShieldBreak").playing)
	await frames(29)
	rider.ReceiveHit(1,target,true,false,false)
	assert(rider.Barrier==0 and rider.Life==100)
	assert(sounds.get_node("ShieldBreak").playing and not sounds.get_node("Damage").playing)
	assert(Input.get_joy_vibration_strength(0).is_equal_approx(Vector2(.73,.24)))
	await impact_gap(36,175)
	rider.ReceiveHit(1,target,true,false,false)
	assert(rider.Life==90 and sounds.get_node("Damage").playing)
	assert(Input.get_joy_vibration_strength(0).is_equal_approx(Vector2(.28,.62)))
	Input.action_release("trick_grab")
	await frames(44)
	end_take("contacts")
	return true

func run():
	await gallery()
	root.add_child(tricks)
	if "--contacts" in OS.get_cmdline_user_args():
		assert(await contacts())
		tricks.queue_free()
		await close_gallery("CONTACT MIX PASSED")
		return
	if "--long-grind" in OS.get_cmdline_user_args():
		assert(await long_grind())
		tricks.queue_free()
		await close_gallery("REPEATED GRINDS PASSED")
		return
	await place(1)
	if "--long-mix" in OS.get_cmdline_user_args():
		assert(await long_mix())
		tricks.queue_free()
		await close_gallery("LONG MIX SMOKE PASSED")
		return
	assert(await duel("duel"))
	print("Mix check: launch, direction, shell material and delayed mortar")
	for bus in ["Music","Ambience","Board","UI"]: AudioServer.set_bus_mute(AudioServer.get_bus_index(bus),true)
	assert(await weapons())
	assert(await armor())
	AudioServer.set_bus_mute(AudioServer.get_bus_index("Board"),false)
	assert(await board())
	print("Mix check: all 18 attacks, plating, critical, coils, balance and uphill load")
	tricks.ListenWith(0)
	assert(await deck_take())
	print("Mix check: five stations, maintenance, door and return")
	assert(await rooms())
	print("Mix check: upper and lower routes, falls and lift")
	tricks.queue_free()
	await close_gallery("MIX SMOKE PASSED")
