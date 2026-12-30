extends "res://tools/OffenseSmoke.gd"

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

func run():
	await prepare_offense()
	current_scene.get_node("Hud/ModuleBar").mouse_filter = Control.MOUSE_FILTER_IGNORE
	await air_flips()
	await finish("CHANNEL SMOKE PASSED")
