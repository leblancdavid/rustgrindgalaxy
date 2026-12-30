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
	assert(mob.CurrentHealth == 165 and rider.ChannelPower == 1)
	await cast(2)
	await frames(2)
	# Hold the last press through completion. Only the queued grab can use it.
	Input.action_press("trick_grab")
	await frames(6)
	assert(rider.TrickStartSequence == starts+1 and mob.CurrentHealth == 165 and rider.ChannelPower > 1)
	await frames(8)
	assert(rider.IsGrabbing and rider.ChannelPower == 0 and mob.CurrentHealth == 165)
	await frames(6)
	assert(rider.TrickStartSequence == starts+2 and rider.CurrentComboSummary == "Nose grab")
	# One Complete and one half-power Start, regardless of buffered press count.
	assert(mob.CurrentHealth == 140,str(mob.CurrentHealth))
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
		assert(rider.IsGrabbing and mob.CurrentHealth == 180)
		rider.InvulnerabilityDuration = 0
		rider.GodMode = false
		rider.ReceiveHit(1,null,true,false,false)
		await frames(18)
		assert(not rider.IsGrabbing and rider.CurrentComboSummary.is_empty() and mob.CurrentHealth == 180)
	rider.InvulnerabilityDuration = protection

	# A tap late in a real jump reaches release but lands before Complete.
	await charge_grab_jump("")
	kit.EquipGrab(rider,"","ice_lance","chain_lightning",false)
	mob = target(110,-55)
	await frames(38)
	await cast(2)
	await frames(22)
	assert(rider.IsGrabbing and rider.ChannelPower == 0 and mob.CurrentHealth == 180)
	await frames(8)
	assert(rider.IsRecovering and not rider.IsGrabbing and mob.CurrentHealth == 180)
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
		str([rider.LastLandedComboSummary, rider.IsRecovering, mob.CurrentHealth]))
	var readout: String = current_scene.get_node("Hud/Style").text
	assert(readout.contains("Front flip") and readout.contains("×2") and readout.contains("Kickflip"),readout)

	# Extra airtime for a channel spanning a turn. Pulse once at normal
	# strength, then once with the multiplier and the existing hold ramp.
	rider.GravityScale = .001
	await equip("", "ice_lance")
	Input.action_press("ui_right")
	await frames(43)
	mob = target(245)
	Input.action_press("trick_grab")
	await frames(19)
	Input.action_release("ui_right")
	assert(mob.CurrentHealth == 180 and rider.AirFlips == 1 and rider.NextRepeatPower == .5)
	assert(rider.ChannelPower > 2 and rider.ChannelPower < 2.5)
	await frames(36)
	# Second pulse after 0.75 s: 20 base × 1.75 grip × 2 flip.
	assert(mob.CurrentHealth == 110,str(mob.CurrentHealth))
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
	await air_flips()
	await evasive_jumps()
	await finish("CHANNEL SMOKE PASSED")
