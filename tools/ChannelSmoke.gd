extends "res://tools/OffenseSmoke.gd"

func tap_grabs():
	# A two-frame press must still grip, cast During and finish releasing.
	await equip("")
	kit.EquipGrab(rider,"chain_lightning","ice_lance","prism_beam",false)
	var mob = target(135)
	var starts = rider.TrickStartSequence
	await cast(2)
	assert(mob.CurrentHealth == 185 and rider.ChannelPower == 0)
	await frames(6)
	assert(mob.CurrentHealth == 177 and rider.ChannelPower == 1)
	await cast(2)
	await frames(2)
	# Hold the last press through completion. Only the queued grab can use it.
	Input.action_press("trick_grab")
	await frames(6)
	assert(rider.TrickStartSequence == starts+1 and mob.CurrentHealth == 177 and rider.ChannelPower > 1)
	await frames(8)
	assert(rider.IsGrabbing and rider.ChannelPower == 0 and mob.CurrentHealth == 177)
	await frames(6)
	assert(rider.TrickStartSequence == starts+2 and rider.CurrentComboSummary == "Nose grab")
	# One Complete and one half-power Start, regardless of buffered press count.
	assert(mob.CurrentHealth == 151,str(mob.CurrentHealth))
	Input.action_release("trick_grab")
	await frames(30)
	assert(not rider.IsGrabbing and rider.TrickStartSequence == starts+2)

	# Interrupt both the grip and the release. Neither pays the finish.
	var protection = rider.InvulnerabilityDuration
	for tick in [15,25]:
		await equip("")
		kit.EquipGrab(rider,"","ice_lance","chain_lightning",false)
		mob = target(135)
		await cast(2)
		await frames(tick-2)
		assert(rider.IsGrabbing and mob.CurrentHealth == 192)
		rider.InvulnerabilityDuration = 0
		rider.GodMode = false
		rider.ReceiveHit(1,null,true,false,false)
		await frames(18)
		assert(not rider.IsGrabbing and rider.CurrentComboSummary.is_empty() and mob.CurrentHealth == 192)
	rider.InvulnerabilityDuration = protection

	# A tap late in a real jump reaches release but lands before Complete.
	await charge_grab_jump("")
	kit.EquipGrab(rider,"","ice_lance","chain_lightning",false)
	mob = target(110,-55)
	await frames(38)
	await cast(2)
	await frames(22)
	assert(rider.IsGrabbing and rider.ChannelPower == 0 and mob.CurrentHealth == 192)
	await frames(8)
	assert(rider.IsRecovering and not rider.IsGrabbing and mob.CurrentHealth == 192)
	assert(not rider.LastLandingPerfect and rider.LastLandedComboSummary.is_empty())
	rider.GravityScale = .001

func movement_chips():
	# Queue the slower Far edge behind Near edge. Only the first press
	# changes vertical speed, including after a midair loadout swap.
	await equip("")
	kit.EquipGrabPair(rider,"blast_lift","updraft",false,10)
	var starts = rider.TrickStartSequence
	Input.action_press("trick_flip")
	await frames(2)
	Input.action_release("trick_flip")
	var boosted = rider.velocity.y
	assert(boosted < -100)
	await cast(2)
	await frames(16)
	assert(rider.ActiveTrickKey == 1 and rider.TrickStartSequence == starts+1)
	await frames(6)
	assert(rider.ActiveTrickKey == 2 and rider.velocity.y >= boosted)
	kit.EquipGrabPair(rider,"updraft","blast_lift",false,15)
	await frames(30)
	assert(rider.ActiveTrickKey == 2)
	await frames(12)
	assert(not rider.IsGrabbing and rider.CurrentComboSummary.contains("Far edge"))
	await cast(2)
	assert(rider.velocity.y >= boosted)

	# Two triggers resolve on the same tick and see the same fall.
	await equip("")
	kit.EquipGrabPair(rider,"ghost_descent","ghost_descent",true,10)
	rider.velocity.y = 90
	Input.action_press("trick_flip")
	await frames(2)
	Input.action_release("trick_flip")
	await cast(2)
	await frames(22)
	assert(rider.ActiveTrickKey == 2 and rider.velocity.y >= 0 and rider.velocity.y < 1,str(rider.velocity))

	# Same-frame horizontal impulses share headroom in either direction.
	for direction in [-1,1]:
		await equip("")
		kit.EquipGrabPair(rider,"vector_jets","vector_jets",true,30)
		var action = "ui_left" if direction < 0 else "ui_right"
		Input.action_press(action)
		Input.action_press("trick_flip")
		await frames(2)
		Input.action_release("trick_flip")
		await cast(2)
		for tick in 22:
			await physics_frame
			if rider.ActiveTrickKey == 2: break
		Input.action_release(action)
		assert(rider.ActiveTrickKey == 2 and absf(direction*rider.velocity.x-rider.MaxRailSpeed) < 2,str(rider.velocity))

	# An overpowered second Flash Step cannot extend the first evade.
	await equip("")
	kit.EquipGrabPair(rider,"flash_step","flash_step",false,40)
	Input.action_press("trick_flip")
	await frames(2)
	Input.action_release("trick_flip")
	assert(rider.Evading)
	await cast(2)
	await frames(36)
	assert(rider.ActiveTrickKey == 2 and not rider.Evading)
	await frames(28)
	await cast(2)
	assert(rider.Evading)

	# A clean touchdown restores lift without changing the loadout.
	await charge_grab_jump("blast_lift")
	for jump in 2:
		if jump:
			Input.action_press("ride_jump")
			await frames(32)
			Input.action_release("ride_jump")
		await physics_frame
		await cast(2)
		assert(rider.velocity.y < -580,str(rider.velocity))
		await frames(90)
		assert(rider.is_on_floor() and rider.LastLandingPerfect)
	rider.GravityScale = .001

# Use a single target in range throughout. Keep the normal reach and release,
# and allow extra airtime only for the initial cap and interruption checks.
func grip():
	await equip("", "ice_lance")
	var mob = target(135)
	Input.action_press("trick_grab")
	for tick in 12:
		await physics_frame
		if rider.ChannelBuildup > 0: break
		assert(mob.CurrentHealth == 200 and rider.ChannelProgress < 0)
	assert(rider.ChannelBuildup == 1 and mob.CurrentHealth == 192)
	var hp = mob.CurrentHealth
	for total in [20,34,50,68]:
		await frames(17)
		assert(mob.CurrentHealth == hp and rider.ChannelProgress > .93)
		await physics_frame
		hp = 200-total
		assert(mob.CurrentHealth == hp and rider.ChannelProgress < .01, str([total,mob.CurrentHealth]))
	assert(is_equal_approx(rider.ChannelBuildup,2) and rider.NextRepeatPower == .5)
	await frames(11)
	await capture("during-grab")
	Input.action_release("trick_grab")
	await frames(20)
	assert(rider.ChannelBuildup == 0 and rider.ChannelProgress < 0 and mob.CurrentHealth == hp)
	Input.action_press("trick_grab")
	await frames(12)
	assert(rider.ChannelBuildup >= 1 and rider.ChannelBuildup < 1.1 and is_equal_approx(rider.ChannelPower,rider.ChannelBuildup*.5))
	rider.GodMode = false
	rider.ReceiveHit(1,null,true,false,false)
	Input.action_release("trick_grab")
	hp = mob.CurrentHealth
	await frames(24)
	assert(not rider.IsGrabbing and rider.ChannelPower == 0 and mob.CurrentHealth == hp)

func other_effects():
	await equip("","salvage_magnet")
	kit.BoostGrip(rider)
	var radius = rider.AttractionRadius
	Input.action_press("trick_grab")
	await frames(8)
	assert(is_equal_approx(rider.AttractionRadius,radius+25) and rider.ChannelProgress < 0)
	await frames(30)
	assert(is_equal_approx(rider.ChannelBuildup,1.6) and is_equal_approx(rider.AttractionRadius,radius+40))
	await frames(20)
	assert(is_equal_approx(rider.AttractionRadius,radius+50))
	Input.action_release("trick_grab")
	await frames(12)
	assert(is_equal_approx(rider.AttractionRadius,radius))

	await equip("","static_discharge")
	var first = target(15)
	var second = target(120)
	Input.action_press("trick_grab")
	await frames(37)
	assert(first.CurrentHealth == 172 and second.CurrentHealth == 200)
	second.position = first.position
	await frames(20)
	Input.action_release("trick_grab")
	assert(first.CurrentHealth == 172 and second.CurrentHealth == 158)

func stored_damage():
	# Each mark requires a separate hit. Additional pulses build one detonation.
	for entry in [[12,12],[38,28],[49,35],[80,35]]:
		await equip("")
		kit.EquipGrab(rider,"","judgment_mark","ice_lance",false)
		var marked = target(120)
		await cast(entry[0])
		assert(marked.CurrentHealth == 200)
		await frames(19)
		assert(not rider.IsGrabbing)
		assert(marked.CurrentHealth == 200-25-entry[1],str([entry,marked.CurrentHealth]))
	await equip("")
	kit.EquipGrab(rider,"","judgment_mark","ice_lance",false)
	var first = target(120)
	var second = target(170)
	await cast(38)
	await frames(12)
	assert(first.CurrentHealth == 163 and second.CurrentHealth == 175) # 25 + 12.25 and 10 + 15.925
	# A third pulse kills the host and spreads a full, capped infection once.
	await equip("","spore_bloom")
	var host = dummy(rider,Vector2(75,16),18)
	var exposed = target(150,0,true)
	Input.action_press("trick_grab")
	await frames(38)
	assert(host.CurrentHealth == 4 and exposed.AcidTicks == 0)
	await frames(11)
	Input.action_release("trick_grab")
	assert(not is_instance_valid(host) and exposed.AcidTicks == 6)
	await frames(125)
	assert(exposed.CurrentHealth == 182 and exposed.AcidTicks == 0)

func air_flips():
	# A single, unmodified charged jump on the flat starter deck.
	await charge_grab_jump("")
	rider.velocity.x = 145
	Input.action_press("ui_right")
	await frames(30)
	Input.action_press("trick_flip")
	await frames(2)
	Input.action_release("trick_flip")
	assert(rider.IsFlipping and rider.AirFlips == 0,str([rider.position,rider.velocity,rider.ActiveTrickKey]))
	await frames(18)
	var mob = target(135)
	for tick in 12:
		await physics_frame
		if rider.AirFlips > 0 or rider.is_on_floor() or rider.IsRecovering: break
	Input.action_release("ui_right")
	assert(rider.AirFlips == 1 and rider.IsFlipping and mob.CurrentHealth == 200)
	await frames(4)
	assert(not rider.is_on_floor() and rider.IsFlipping)
	await frames(12)
	assert(rider.is_on_floor() and not rider.IsRecovering and rider.AirFlips == 0 and
		rider.LastLandedComboSummary.contains("Front flip") and mob.CurrentHealth == 150,
		str([rider.LastLandedComboSummary, rider.LastLandingGrade, rider.LandingErrorDegrees, mob.CurrentHealth]))
	var readout: String = current_scene.get_node("Hud/Style").text
	assert(readout.contains("Front flip") and readout.contains("×2") and readout.contains("Kickflip"),readout)

	# Extra airtime for a channel spanning a turn. Pulse once at normal
	# strength, then once with the multiplier and the existing hold ramp.
	rider.GravityScale = .001
	await equip("", "ice_lance")
	Input.action_press("ui_right")
	await frames(43)
	mob = target(165)
	Input.action_press("trick_grab")
	await frames(19)
	Input.action_release("ui_right")
	assert(mob.CurrentHealth == 192 and rider.AirFlips == 1 and rider.NextRepeatPower == .5)
	assert(is_equal_approx(rider.ChannelPower,2*rider.ChannelBuildup))
	await frames(8)
	assert(mob.CurrentHealth == 169,str(mob.CurrentHealth))
	await capture("air-flip-power")
	Input.action_release("trick_grab")
	await frames(136)
	assert(rider.AirFlips == 0 and rider.CurrentComboSummary.is_empty())

	# The first turn awards momentum even without equipment. A second
	# turn adds one more copy of the output. All three rolls use real gear.
	var base_speed = 0.
	for geared in [false,true]:
		await equip("ice_lance")
		if geared: kit.AirFlipGear(rider)
		rider.velocity.x = 145
		Input.action_press("ui_right")
		for tick in 60:
			await physics_frame
			if rider.AirFlips > 0: break
		assert(rider.AirFlips == 1 and is_equal_approx(rider.Momentum,rider.AirFlipMomentum))
		if geared: assert(rider.velocity.x > base_speed + .06*rider.GroundSpeed)
		else: base_speed = rider.velocity.x
		for tick in 60:
			await physics_frame
			if rider.AirFlips > 1: break
		Input.action_release("ui_right")
		assert(rider.AirFlips == 2 and is_equal_approx(rider.Momentum,2*rider.AirFlipMomentum))
		mob = target(135)
		await cast()
		assert(mob.CurrentHealth == (116 if geared else 125),str([geared,mob.CurrentHealth]))
		var hp = rider.CurrentHealth
		rider.TakeDamage(2)
		assert(hp - rider.CurrentHealth == (17 if geared else 20) and rider.AirFlips == 0)
	print("Air flips: charged jump finish, live channel, expiry, two turns, gear and interruption")

func release_windows():
	# Same full-charge inputs as the execution benchmark.
	var landed = 0
	var two = 0
	var three = 0
	for press in [1,5,9]:
		for hold in [34,38,42,45,49,53]:
			await charge_grab_jump("","ice_lance")
			var mob = target(145,-55)
			await frames(press)
			await cast(hold)
			await frames(70-press-hold)
			assert(rider.LastLandingPerfect == (press+hold <= 54), str([press,hold]))
			if rider.LastLandingPerfect:
				landed += 1
				var damage = 200-mob.CurrentHealth
				assert(damage == (20 if hold < 44 else 34), str([press,hold,damage]))
				if damage >= 20: two += 1
				if damage >= 34: three += 1
	print("Nose grab: ",landed," landed, ",two," with 2+ pulses, ",three," with 3")
	assert(landed == 15 and two == 15 and three == 6)

func start_grind(id, second_width := 540., gap := 0., speed := 90.):
	await equip("")
	kit.EquipGrindChannel(rider,id)
	# Keep the needle still until a test deliberately applies a correction.
	rider.GodMode = true
	rider.BalanceDriftRate = 0
	rider.BalanceMaxDriftRate = 0
	rider.BalanceNoiseMagnitude = 0
	rider.GrindEntryBalanceMaxRatio = 0
	rider.BalancePhysicsForce = 0
	rider.RailFriction = 0
	rider.BalanceCorrectionSpeed = 0
	rider.velocity = Vector2(speed,20)
	var first = preload("res://scenes/world/GrindRail.tscn").instantiate()
	var second = preload("res://scenes/world/GrindRail.tscn").instantiate()
	first.Width = 100
	second.Width = second_width
	first.position = rider.get_node("BoardContact").global_position+Vector2(20,2)
	second.position = first.position+Vector2((first.Width+second.Width)/2+gap,0)
	current_scene.add_child(first)
	current_scene.add_child(second)
	first.SetChainLinks(null,second)
	second.SetChainLinks(first,null)
	var mob = target(175,-72)
	Input.action_press("grind")
	for tick in 8:
		await physics_frame
		if rider.IsGrinding: break
	Input.action_release("grind")
	assert(rider.IsGrinding and rider.ChannelPower == 1,
		str([id,rider.position,rider.velocity,rider.ChannelPower,rider.IsGrinding,rider.CurrentHealth]))
	return {"first":first,"second":second,"target":mob}

func finish_grind(setup):
	rider.ResetTransientState()
	setup.first.queue_free()
	setup.second.queue_free()

func fixed_coverage():
	var setup = await start_grind("threat_fade")
	assert(rider.ThreatReduced and rider.ChannelBuildup == 0 and rider.ChannelProgress < 0)
	await frames(24)
	rider.RailFriction = 12000
	await frames(24)
	assert(rider.velocity.x == 0 and rider.ThreatReduced and rider.ChannelPower == 1,
		str([rider.position,rider.velocity,rider.ThreatReduced,rider.ChannelPower,rider.IsGrinding,rider.CurrentHealth]))
	finish_grind(setup)
	assert(not rider.ThreatReduced)

func distance():
	var setup = await start_grind("velocity_cannon")
	var mob = setup.target
	await frames(12)
	var before = rider.ChannelProgress
	assert(mob.CurrentHealth == 200 and before > 0 and before < .25)
	# Translate the rail pair. Only travel relative to the moving spans counts.
	for rail in [setup.first,setup.second]: rail.position.x += 110
	await frames(8)
	assert(mob.CurrentHealth == 200 and rider.ChannelProgress < .4)
	rider.RailFriction = 12000
	await frames(2)
	before = rider.ChannelProgress
	await frames(72)
	assert(rider.ChannelProgress == before and mob.CurrentHealth == 200)
	rider.RailFriction = 0
	rider.BalancePhysicsForce = 18000
	rider.BalanceCorrectionSpeed = 18
	Input.action_press("ui_right")
	await physics_frame
	Input.action_release("ui_right")
	rider.BalancePhysicsForce = 0
	for tick in 60:
		await physics_frame
		if mob.CurrentHealth < 200: break
	assert(mob.CurrentHealth < 200 and rider.ChannelProgress < .04 and rider.position.x > setup.first.EndPoint.x)
	finish_grind(setup)

	# Start with 70 px left on the first rail. Only the second line reaches
	# 100 px of travel, on the very frame that the grind ends.
	for width in [29.,30.]:
		setup = await start_grind("velocity_cannon",width,12.)
		await frames(75)
		assert(not rider.IsGrinding and rider.ChannelProgress < 0)
		assert((setup.target.CurrentHealth < 200) == (width == 30.),str([width,setup.target.CurrentHealth]))
		finish_grind(setup)

	# Subtract ordinary rail charging. The first 100 px earns a buildup
	# bonus, while the seventh trigger cannot exceed the 12% cap.
	setup = await start_grind("dynamo",840.,0.,300.)
	var initial = rider.UltimateCharge
	await frames(21)
	var gained = rider.UltimateCharge-initial-.12*21/60
	assert(gained > .02 and gained < .021,str(gained))
	await frames(123)
	gained = rider.UltimateCharge-initial-.12*144/60
	assert(rider.IsGrinding and is_equal_approx(gained,.12),str(gained))
	finish_grind(setup)

func grind():
	var setup = await start_grind("ice_lance")
	var first = setup.first
	var mob = setup.target
	assert(mob.CurrentHealth == 192)
	var hp = mob.CurrentHealth
	for total in [17,27,37,48,59]:
		await frames(23)
		assert(mob.CurrentHealth == hp and rider.ChannelProgress > .95)
		await physics_frame
		hp = 200-total
		assert(mob.CurrentHealth == hp and rider.ChannelProgress < .01,str([total,mob.CurrentHealth]))
	assert(rider.position.x > first.EndPoint.x and is_equal_approx(rider.ChannelPower,1.25))
	await frames(10)
	await capture("during-grind")
	rider.BalanceCorrectionSpeed = 18
	Input.action_press("ui_right")
	await frames(2)
	Input.action_release("ui_right")
	await frames(24)
	assert(is_equal_approx(rider.GrindBalance,.6) and is_equal_approx(rider.ChannelPower,1.25))
	Input.action_press("ui_right")
	await physics_frame
	Input.action_release("ui_right")
	await frames(24)
	assert(is_equal_approx(rider.GrindBalance,.9) and is_equal_approx(rider.ChannelPower,1.2))
	Input.action_press("ui_left")
	await physics_frame
	Input.action_release("ui_left")
	var amber = rider.ChannelPower
	await frames(12)
	assert(is_equal_approx(rider.GrindBalance,.6) and rider.ChannelPower == amber)
	# Stall for three whole intervals, then use the needle's force to restart.
	rider.RailFriction = 12000
	await frames(2)
	var progress = rider.ChannelProgress
	var power = rider.ChannelPower
	hp = mob.CurrentHealth
	await frames(72)
	assert(rider.velocity.x == 0 and rider.ChannelPower == power and rider.ChannelProgress == progress)
	# Even a slow roll below MinimumRailEntrySpeed should stay paused.
	rider.RailFriction = 0
	rider.BalancePhysicsForce = 1500
	await physics_frame
	rider.BalancePhysicsForce = 0
	await frames(24)
	assert(rider.velocity.x > 0 and rider.velocity.x < rider.MinimumRailEntrySpeed)
	assert(rider.ChannelPower == power and rider.ChannelProgress == progress and mob.CurrentHealth == hp)
	rider.BalancePhysicsForce = 6000
	await physics_frame
	rider.BalancePhysicsForce = 0
	await frames(4)
	assert(mob.CurrentHealth == hp and is_equal_approx(rider.ChannelProgress,progress+4./24))
	await frames(23-roundi(24*rider.ChannelProgress))
	assert(mob.CurrentHealth == hp)
	await physics_frame
	assert(hp-mob.CurrentHealth in [10,11] and rider.ChannelProgress < .01)
	Input.action_press("ride_jump")
	await frames(3)
	Input.action_release("ride_jump")
	await frames(3)
	assert(not rider.IsGrinding and rider.ChannelPower == 0 and rider.ChannelProgress < 0)
	print("Linked 50-50: 59 HP at 2s, amber held, red drained, no pulses stored at rest")

func evasive_jumps():
	await charge_grab_jump("flash_step")
	kit.EquipEvasiveOllie(rider)
	await physics_frame
	assert(rider.Evading)
	await frames(68)
	# A 1.4× Evasive Lift lasts longer than an entire short hop.
	var exposed = 0
	for hop in 6:
		assert(rider.is_on_floor())
		Input.action_press("ride_jump")
		await physics_frame
		Input.action_release("ride_jump")
		await physics_frame
		assert(not rider.is_on_floor())
		for tick in 24:
			if not rider.Evading: exposed += 1
			if rider.is_on_floor(): break
			await physics_frame
	assert(exposed > 0, "Repeated short hops kept Evasive Lift active the entire time")
	await frames(40)
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await physics_frame
	assert(rider.Evading)
	await frames(22)
	assert(not rider.Evading)
	await cast(2)
	assert(not rider.Evading, "Flash Step bypassed takeoff evade recovery")

func run():
	await prepare_offense()
	current_scene.get_node("Hud/ModuleBar").mouse_filter = Control.MOUSE_FILTER_IGNORE
	await tap_grabs()
	await movement_chips()
	await grip()
	await other_effects()
	await stored_damage()
	await air_flips()
	await release_windows()
	await distance()
	await fixed_coverage()
	await grind()
	await evasive_jumps()
	await finish("CHANNEL SMOKE PASSED")
