extends "res://tools/MissionSmoke.gd"

var rider
var actors
var left := "ui_left"
var right := "ui_right"
var kit

func manual_key(down):
	var event = InputEventKey.new()
	event.keycode = KEY_CTRL
	event.pressed = down
	Input.parse_input_event(event)

func balance():
	for side in [left,right]:
		var steer = rider.GrindBalance>.04 if side==left else rider.GrindBalance<-.04
		if steer: Input.action_press(side)
		else: Input.action_release(side)

func charge(ticks):
	assert(rider.is_on_floor())
	Input.action_press("ride_jump")
	for tick in ticks:
		if rider.IsManual: balance()
		else: Input.action_press(right)
		await physics_frame
	Input.action_release(left)
	Input.action_release(right)
	Input.action_release("ride_jump")
	await physics_frame
	assert(not rider.is_on_floor() and rider.velocity.y<0 and not rider.IsManual)

func flip():
	Input.action_press("trick_flip")
	await frames(2)
	Input.action_release("trick_flip")

func land():
	for tick in 135:
		await physics_frame
		assert(not rider.IsRecovering,str([rider.position,rider.LastLandingGrade,rider.LandingErrorDegrees,tick]))
		if rider.is_on_floor(): return
	assert(false,"Missed deck")

func setup(tile):
	rider.ResetTransientState()
	rider.position = tile.position+Vector2(30,tile.LeftGroundY-3)
	rider.velocity = Vector2.ZERO
	await frames(8)
	assert(rider.is_on_floor() and not rider.IsManual and not rider.IsWallRiding and rider.Momentum==0)

func manuals():
	var deck = current_scene.find_child("TileGenerator",true,false).get_child(0)
	# Start at the left edge so all five jumps end before the training hill,
	# even when windowed captures add a physics tick between inputs.
	await setup(deck)
	for i in 5:
		await charge(20 if i<2 else 16)
		assert(not rider.StyleEnabled)
		var takeoff = rider.velocity.x
		await flip()
		ride_button(JOY_BUTTON_RIGHT_SHOULDER,true)
		if i==0:
			left = "ride_left"
			right = "ride_right"
		await frames(4)
		ride_button(JOY_BUTTON_RIGHT_SHOULDER,false)
		if i==0:
			var first = rider.Momentum
			assert(first>0 and first<13 and rider.velocity.x>takeoff)
			await frames(6)
			assert(rider.Momentum>first and rider.IsFlipping and not rider.is_on_floor())
			await capture("building-speed")
		await land()
		assert(rider.LastLandingPerfect and rider.IsManual and rider.Momentum>=minf((i+1)*30,100),
			str([i,rider.position,rider.Momentum,rider.LastLandingGrade,rider.LandingErrorDegrees,rider.IsManual]))
		await frames(3)
		assert(current_scene.get_node("Hud/Momentum").visible)
		var score = current_scene.get_node("Hud/StyleScore")
		assert(score.visible and score.accessibility_name.begins_with("Style ") and not score.accessibility_name.ends_with(": 0 points"))
		assert(not score.get_global_rect().intersects(current_scene.get_node("Hud/ModuleBar").get_global_rect()))
		if i>0:
			var style = current_scene.get_node("Hud/Style")
			assert(style.text.contains("×"+str(i+1)+" tricks"))
			assert(style.accessibility_name.contains("PERFECT  0°") and style.accessibility_name.contains("+"))
			assert(style.get_rect().end.y<current_scene.get_node("Hud/Momentum").position.y)
			assert(rider.velocity.x >= rider.GroundSpeed*(1+rider.MomentumBonus)-1)
			if i==1:
				for tick in 12:
					balance()
					await physics_frame
				await capture("manual")
			if i==3: kit.MomentumBoard(rider,"max_momentum")
	assert(is_equal_approx(rider.Momentum,112))
	var coast = rider.velocity.x / (1+rider.MomentumBonus)
	kit.MomentumBoard(rider,"")
	assert(absf(rider.velocity.x-coast*1.24)<.01)
	assert(is_equal_approx(rider.MomentumBonus,.24) and rider.Momentum==rider.MaxMomentum)
	await capture("full-speed")
	var landed = rider.LastLandedComboSummary
	Input.action_press(left)
	for tick in 46:
		var speed = rider.velocity.x
		await physics_frame
		if not rider.IsManual:
			assert(rider.velocity.x>=speed-1)
			break
	Input.action_release(left)
	assert(not rider.IsManual and not rider.StyleEnabled and not rider.IsRecovering)
	assert(rider.Momentum==rider.MaxMomentum and rider.LastLandedComboSummary==landed and not landed.is_empty())
	await frames(10)
	assert(not rider.IsManual and rider.Momentum==rider.MaxMomentum)
	await setup(deck)
	await tap(KEY_CTRL)
	assert(rider.StyleEnabled)
	await tap(KEY_CTRL)
	assert(not rider.StyleEnabled)
	left = "ui_left"
	right = "ui_right"
	await charge(30)
	await flip()
	manual_key(true)
	await frames(2)
	manual_key(false)
	await land()
	var initial = rider.Momentum
	assert(rider.IsManual and initial>25,str([rider.position,rider.velocity,rider.IsManual,initial]))
	for tick in 190:
		balance()
		await physics_frame
		assert(rider.IsManual and rider.Momentum>initial,str([tick,rider.position,rider.velocity,rider.GrindBalance,rider.Momentum]))
	Input.action_release(left)
	Input.action_release(right)
	await tap(KEY_CTRL)
	assert(not rider.IsManual and not rider.StyleEnabled)
	await frames(131)
	assert(rider.Momentum>0 and rider.Momentum<initial)
	await frames(54)
	assert(rider.Momentum==0 and not rider.IsManual)
	# A manual links the next trick even when the rider chooses to land
	# normally. Neither a latched toggle nor a held button can start another.
	for toggle in [true,false]:
		kit.StyleToggle(rider,toggle)
		await setup(deck)
		await charge(22)
		await flip()
		Input.action_press("ride_style")
		await land()
		if toggle: Input.action_release("ride_style")
		assert(rider.IsManual)
		await charge(22)
		assert(not rider.StyleEnabled)
		await flip()
		await land()
		await frames(3)
		assert(not rider.IsManual and not rider.StyleEnabled and rider.LastLandingPerfect)
		assert(current_scene.get_node("Hud/Style").text.contains("MANUAL LINK"))
		Input.action_release("ride_style")
		await charge(22)
		await flip()
		Input.action_press("ride_style")
		await land()
		assert(rider.IsManual and not current_scene.get_node("Hud/Style").text.contains("MANUAL LINK"))
		Input.action_release("ride_style")
		await frames(2)
	kit.StyleToggle(rider,false)
	await setup(deck)
	await charge(24)
	Input.action_press("ride_style")
	await land()
	assert(rider.IsManual)
	Input.action_release("ride_style")
	await frames(2)
	assert(not rider.IsManual and not rider.StyleEnabled)
	# Start the slip and second takeoff on a fresh stretch of flat deck.
	# Keeping Hold down after a slip must not start another manual.
	await setup(deck)
	await charge(24)
	await flip()
	Input.action_press("ride_style")
	await land()
	Input.action_press(right)
	await frames(4)
	assert(rider.IsManual)
	var earned = rider.Momentum
	await frames(55)
	Input.action_release(right)
	assert(not rider.IsManual and not rider.StyleEnabled and rider.Momentum>=earned)
	Input.action_release("ride_style")
	await frames(2)
	Input.action_press("ride_style")
	await frames(2)
	assert(rider.IsManual)
	await charge(24)
	await flip()
	Input.action_release("ride_style")
	await frames(2)
	Input.action_press("ride_style")
	await land()
	assert(rider.IsManual and not current_scene.get_node("Hud/Style").text.contains("MANUAL LINK"))
	Input.action_release("ride_style")
	await frames(2)
	kit.StyleToggle(rider,true)
	return true

func technique_gains():
	var deck = current_scene.find_child("TileGenerator",true,false).get_child(0)
	# No sockets on the tested technique. Compare a Nose grab, a two-handed
	# Cannonball and a multi-axis Corkscrew against the campaign Kickflip.
	for variant in [0,18]:
		kit.EquipForm(rider,"Grab",variant,false)
		await setup(deck)
		await charge(30)
		Input.action_press("trick_grab")
		await frames(14)
		var entry = rider.Momentum
		assert(rider.IsGrabbing and entry > (8 if variant==18 else 5))
		await frames(15)
		var held = rider.Momentum
		assert(absf(held-entry-4.5*(1.04 if variant==18 else 1))<.01)
		Input.action_release("trick_grab")
		await frames(12)
		assert(not rider.IsGrabbing and rider.Momentum>=held+(8 if variant==18 else 5))
		await land()
		assert(rider.LastLandingPerfect)
	kit.EquipForm(rider,"Flip",3,false)
	await setup(deck)
	await charge(30)
	await flip()
	await land()
	assert(absf(rider.Momentum-((7+3*8)*1.09+12))<.02,str(rider.Momentum))
	return true

func boardslide(first,second):
	rider.position = first.position+Vector2.UP*14
	rider.velocity = Vector2(250,35)
	await frames(2)
	Input.action_press("grind")
	var coast = rider.velocity.x
	var distance = 0.0
	for tick in 45:
		if tick==15: kit.MomentumBoard(rider,"momentum_speed")
		if tick==35: kit.MomentumBoard(rider,"")
		distance += rider.velocity.x/60
		await physics_frame
		assert(rider.IsGrinding and absf(rider.Momentum-distance*.04*1.1)<.01)
		assert(absf(rider.velocity.x-coast*(1+rider.MomentumBonus))<.01)
	assert(rider.position.x>second.StartPoint.x)
	Input.action_release("grind")
	Input.action_press(right)
	var earned = rider.Momentum
	var speed = rider.velocity.x
	for tick in 40:
		earned = rider.Momentum
		speed = rider.velocity.x
		await physics_frame
		if not rider.IsGrinding: break
	assert(not rider.IsGrinding and earned>0 and rider.Momentum==earned)
	assert(is_equal_approx(rider.velocity.x,speed))
	assert(rider.CurrentComboSummary=="Boardslide")
	assert(current_scene.get_node("Hud/Style").text.contains("Boardslide"))
	return earned

func grind_gains():
	var deck = current_scene.find_child("TileGenerator",true,false).get_child(0)
	kit.EquipForm(rider,"Grind",3,false) # Boardslide, 1.10 difficulty
	await setup(deck)
	var first = preload("res://scenes/world/GrindRail.tscn").instantiate()
	var second = preload("res://scenes/world/GrindRail.tscn").instantiate()
	first.Width = 200
	second.Width = 600
	first.position = deck.position+Vector2(250,deck.LeftGroundY-96)
	second.position = first.position+Vector2(400,0)
	current_scene.add_child(first)
	current_scene.add_child(second)
	first.SetChainLinks(null,second)
	second.SetChainLinks(first,null)
	# Isolate the momentum multiplier across the joint and a live gear change.
	var friction = rider.RailFriction
	var noise = rider.BalanceNoiseMagnitude
	rider.RailFriction = 0
	rider.BalanceNoiseMagnitude = 0
	# The old release must not latch onto the lower Practice rail or add
	# a second reward on touchdown. Keep holding the last correction.
	var earned = await boardslide(first,second)
	for tick in 45:
		await physics_frame
		assert(not rider.IsGrinding and not rider.IsRecovering and rider.Momentum==earned)
		if rider.is_on_floor(): break
	Input.action_release(right)
	assert(rider.is_on_floor() and rider.LastLandingGrade=="None" and not rider.LastLandingPerfect)
	assert(rider.CurrentComboSummary.is_empty() and rider.LastLandedComboSummary=="Boardslide")
	await capture("grind-dismount")
	await frames(65)
	assert(rider.Momentum==earned and not rider.IsManual)
	await frames(65)
	assert(rider.Momentum>0 and rider.Momentum<earned)
	# Repeat the drop with a fresh grind press. Catching the lower rail
	# before touching down keeps the line open.
	await setup(deck)
	earned = await boardslide(first,second)
	Input.action_release(right)
	Input.action_press("grind")
	for tick in 45:
		await physics_frame
		if rider.IsGrinding or rider.is_on_floor(): break
	Input.action_release("grind")
	assert(rider.IsGrinding and rider.CurrentComboSummary=="Boardslide" and rider.Momentum>=earned)
	# A new trick during the drop still needs enough airtime to finish.
	var correction = rider.BalanceCorrectionSpeed
	rider.BalanceCorrectionSpeed = 150
	Input.action_press(left)
	await physics_frame
	Input.action_release(left)
	rider.BalanceCorrectionSpeed = correction
	assert(not rider.IsGrinding and rider.Momentum>=earned)
	await flip()
	assert(rider.IsFlipping)
	for tick in 30:
		await physics_frame
		if rider.IsRecovering: break
	assert(rider.IsRecovering and rider.Momentum==0 and rider.LastLandingGrade=="Fall")
	rider.RailFriction = friction
	rider.BalanceNoiseMagnitude = noise
	first.queue_free()
	second.queue_free()
	return true

func landings():
	var deck = current_scene.find_child("TileGenerator",true,false).get_child(0)
	var ramp = rider.AirRotationRampUpTime
	var rotation = rider.RotationSpeedDegrees
	rider.AirRotationRampUpTime = .01
	for angle in [0,5,-6,15,16,20,-25,30,31,40,-41]:
		await setup(deck)
		await charge(30)
		rider.RotationSpeedDegrees = abs(angle)*6
		var steer = left if angle<0 else right
		Input.action_press(steer)
		await frames(11)
		Input.action_release(steer)
		await flip()
		await frames(32)
		var points = rider.Momentum
		assert(points>0 and not rider.IsFlipping and not rider.is_on_floor())
		for tick in 60:
			await physics_frame
			if rider.is_on_floor() or rider.IsRecovering: break
		var d = abs(angle)
		var grade = "Perfect" if d<=5 else "Good" if d<=15 else "OK" if d<=30 else "Bad" if d<=40 else "Fall"
		assert(absf(rider.LandingErrorDegrees-d)<.01 and rider.LastLandingGrade==grade,
			str([angle,grade,rider.LandingErrorDegrees,rider.LastLandingGrade]))
		if d>40:
			assert(rider.IsRecovering and rider.Momentum==0)
			var fall = current_scene.get_node("Hud/Style")
			assert(fall.visible and fall.text.contains("Tilt") and fall.accessibility_name.count("41°")==1)
			await capture("landing-Fall")
			continue
		assert(not rider.IsRecovering and absf(rider.Momentum-points-12*(1-d/20.0))<.02,
			str([angle,points,rider.Momentum]))
		if angle in [0,15,-25,40]:
			await frames(8)
			await capture("landing-"+grade)
	rider.RotationSpeedDegrees = rotation
	rider.AirRotationRampUpTime = ramp
	return true

func passives():
	var deck = current_scene.find_child("TileGenerator",true,false).get_child(0)
	for stat in ["max_momentum","momentum_gain","momentum_speed",""]:
		kit.MomentumBoard(rider,stat)
		await setup(deck)
		await charge(26)
		await flip()
		await land()
		assert(is_equal_approx(rider.MaxMomentum,112 if stat=="max_momentum" else 100))
		assert(absf(rider.Momentum-(29 if stat=="momentum_gain" else 25))<.05,str([stat,rider.Momentum]))
		assert(absf(rider.MomentumBonus-(.066 if stat=="momentum_speed" else rider.Momentum*.0024))<.0001)
	return true

func interruptions():
	var deck = current_scene.find_child("TileGenerator",true,false).get_child(0)
	for reason in ["damage","spring","fall","respawn"]:
		await setup(deck)
		await charge(20)
		await flip()
		Input.action_press("ride_style")
		await land()
		assert(rider.IsManual and rider.Momentum>25,reason)
		match reason:
			"damage":
				# Practice normally protects the rider.
				rider.GodMode = false
				var life = rider.Life
				rider.TakeDamage(2)
				rider.GodMode = true
				await frames(5)
				assert(rider.Life<life and not rider.IsManual and rider.Momentum==0)
			"spring":
				var pad = load("res://scripts/world/LaunchPad.cs").new()
				pad.position = rider.position+Vector2(56,-1)
				current_scene.add_child(pad)
				await frames(14)
				assert(not rider.is_on_floor() and rider.velocity.y<0 and not rider.IsManual and not rider.StyleEnabled)
				pad.queue_free()
				await flip()
				await land()
				assert(rider.Momentum>50 and not rider.IsManual and not current_scene.get_node("Hud/Style").text.contains("MANUAL LINK"))
			"fall":
				await charge(20)
				await frames(36)
				await flip()
				await frames(12)
				assert(rider.IsRecovering and not rider.IsManual and rider.Momentum==0)
			"respawn":
				rider.ReviveAt(rider.position)
				assert(not rider.IsManual and rider.Momentum==0)
		Input.action_release("ride_style")
	return true

func dodge(tile):
	await setup(tile)
	await charge(30)
	var kit = load("res://tools/MobFixtures.cs").new()
	# Two falling rounds pass just ahead of Ren during a real rising jump.
	var life = rider.Life
	var speed = rider.velocity.x
	for x in [60,67]:
		kit.SampleShot(actors,rider.position+Vector2(x,-110),5,rider)
	await frames(17)
	assert(rider.Life==life and rider.PerfectDodges==1 and rider.velocity.x>speed+45,str([rider.Life,rider.PerfectDodges,rider.velocity]))
	await capture("dodge")
	await land()
	kit.SampleShot(actors,rider.position+Vector2(120,-85),5,rider)
	await frames(25)
	assert(rider.PerfectDodges==1 and rider.Life==life,str([rider.Life,rider.PerfectDodges]))
	kit.free()
	return true

func wall_edges(tile):
	var floor_y = tile.position.y+tile.LeftGroundY
	await setup(tile)
	rider.position = Vector2(tile.position.x+429,floor_y-110)
	rider.velocity = Vector2(310,0)
	await frames(2)
	var approach = rider.velocity.x
	await tap(KEY_CTRL)
	assert(rider.IsWallRiding and rider.velocity.x>=approach,str([rider.position-tile.position,approach,rider.velocity,rider.StyleEnabled]))
	for i in 10:
		await physics_frame
		if not rider.IsWallRiding: break
	assert(not rider.IsWallRiding and rider.velocity.y>0 and rider.velocity.x>=approach)
	# A late jump just beyond the edge still works.
	Input.action_press("ride_jump")
	await frames(2)
	Input.action_release("ride_jump")
	assert(rider.velocity.y < -400)
	await setup(tile)
	rider.position = Vector2(tile.position.x+330,floor_y-142)
	rider.velocity = Vector2(64,-120)
	await frames(2)
	await tap(KEY_CTRL)
	Input.action_press(left)
	await frames(30)
	Input.action_release(left)
	assert(rider.IsWallRiding and rider.velocity.x < -70)
	Input.action_press("ride_jump")
	await frames(2)
	Input.action_release("ride_jump")
	await frames(5)
	var rising = rider.velocity.y
	# Still in the face. A second jump cannot reconnect or add another kick.
	assert(rising < 0 and floor_y-rider.position.y < 216)
	Input.action_press("ride_jump")
	await frames(2)
	Input.action_release("ride_jump")
	assert(not rider.IsWallRiding and rider.velocity.y>rising)
	await land()
	assert(rider.IsManual and rider.LastLandingGrade=="Perfect" and not tile.has_node("SkyRail"))
	await setup(tile)
	rider.position = Vector2(tile.position.x+275,floor_y-160)
	rider.velocity = Vector2(105,40)
	await frames(2)
	await tap(KEY_CTRL)
	await frames(25)
	assert(rider.IsWallRiding and is_equal_approx(rider.velocity.y,rider.WallFallSpeed))
	# Force a crossing of the entire bottom margin in one physics step.
	var earned = rider.Momentum
	rider.position.y = floor_y-9
	rider.velocity.y = 760
	await frames(2)
	assert(rider.is_on_floor() and not rider.IsWallRiding and not rider.IsManual and not rider.StyleEnabled)
	assert(rider.LastLandingGrade=="None" and rider.Momentum>earned and rider.Momentum<earned+1)
	assert(not rider.IsRecovering and rider.CurrentComboSummary.is_empty())
	# Ride an ordinary descent all the way out with Toggle left on. The
	# preceding flip settles once, with no automatic manual or grade.
	await setup(tile)
	await charge(30)
	await flip()
	await frames(32)
	await tap(KEY_CTRL)
	assert(rider.IsWallRiding and rider.CurrentComboSummary.contains("Kickflip"))
	for tick in 120:
		await physics_frame
		if not rider.IsWallRiding: break
	assert(not rider.IsWallRiding)
	earned = rider.Momentum
	await land()
	assert(not rider.StyleEnabled and not rider.IsManual and rider.Momentum==earned)
	assert(rider.LastLandingGrade=="None" and rider.LastLandedComboSummary.contains("Kickflip"))
	assert(rider.CurrentComboSummary.is_empty() and rider.RepeatSlot==-1)
	return true

func climb(tile,attempt):
	await setup(tile)
	if attempt=="hold": kit.StyleToggle(rider,false)
	await charge(31)
	Input.action_press("ride_style")
	await frames(2)
	if attempt!="hold": Input.action_release("ride_style")
	await frames(21)
	assert(rider.IsWallRiding and not rider.IsGrinding)
	var before = rider.Momentum
	assert(before>0)
	if attempt in ["early","hold"]:
		if attempt=="early": Input.action_press("ride_style")
		else: Input.action_release("ride_style")
		var vy = rider.velocity.y
		await frames(2)
		Input.action_release("ride_style")
		assert(not rider.IsWallRiding and rider.velocity.y>vy,str([attempt,rider.StyleEnabled,rider.IsWallRiding,rider.velocity.y,vy]))
		# The toggle press can arrive one physics tick after the last sample.
		var earned = rider.Momentum
		assert(earned>=before)
		await land()
		assert(not tile.has_node("SkyRail") and not rider.IsManual)
		assert(rider.Momentum==earned and rider.LastLandingGrade=="None" and rider.CurrentComboSummary.is_empty(),
			str([attempt,earned,rider.Momentum,rider.LastLandingGrade,rider.CurrentComboSummary,rider.LastLandedComboSummary]))
		kit.StyleToggle(rider,true)
		return true
	if attempt=="first": await capture("ride-wall")
	if attempt=="practice":
		await capture("practice-wall")
		ride_button(JOY_BUTTON_A,true)
		await frames(2)
		ride_button(JOY_BUTTON_A,false)
		assert(not rider.IsFlipping and not rider.IsWallRiding)
		await frames(2)
		assert(not rider.IsFlipping and not rider.IsWallRiding)
		ride_button(JOY_BUTTON_A,true)
		await frames(2)
		ride_button(JOY_BUTTON_A,false)
		assert(rider.IsFlipping)
		await tap(KEY_CTRL)
	else:
		await flip()
		Input.action_press("ride_jump")
		await frames(2)
		Input.action_release("ride_jump")
		assert(not rider.IsWallRiding and rider.velocity.y < -400)
		await frames(3)
		assert(rider.IsFlipping)
	Input.action_press("grind")
	for tick in 100:
		await physics_frame
		if rider.IsGrinding: break
	Input.action_release("grind")
	assert(tile.has_node("SkyRail") and rider.IsGrinding and not rider.IsManual,str([rider.position-tile.position,rider.velocity]))
	assert(absf(rider.position.y-tile.position.y-tile.get_node("SkyRail").position.y)<10)
	before = current_scene.GetTotalCollectedMinerals()
	var entry = rider.Momentum
	if attempt=="first": await capture("sky-rail")
	for tick in 66:
		balance()
		await physics_frame
	assert(rider.IsGrinding and current_scene.GetTotalCollectedMinerals()==before+(3 if attempt=="first" else 0))
	assert(rider.Momentum>entry+6)
	assert(rider.HasGrindBoost==(attempt!="repeat"))
	Input.action_release("ui_left")
	Input.action_release("ui_right")
	if attempt=="first":
		# Hold the correction through the entire drop. The Kickflip and the
		# grind should settle together without a second manual or a crash.
		var correction = rider.BalanceCorrectionSpeed
		rider.BalanceCorrectionSpeed = 150
		var earned = rider.Momentum
		var speed = rider.velocity.x
		Input.action_press("ui_left")
		await physics_frame
		rider.BalanceCorrectionSpeed = correction
		assert(not rider.IsGrinding and is_equal_approx(rider.velocity.x,speed))
		await land()
		Input.action_release("ui_left")
		assert(rider.Momentum==earned and not rider.IsManual and not rider.StyleEnabled)
		assert(rider.LastLandingGrade=="None" and rider.CurrentComboSummary.is_empty())
		assert(rider.LastLandedComboSummary.contains("Kickflip") and rider.LastLandedComboSummary.contains("50-50"),
			rider.LastLandedComboSummary)
		await capture("wall-combo-complete")
	return true

func run():
	var state = root.get_node("GameState")
	var campaign = load("res://tools/CampaignFixtures.cs").new()
	var arcade = load("res://tools/ArcadeFixtures.cs").new()
	assert(campaign.StageOrganizer(state) and arcade.CheckMastery())
	campaign.free()
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	await tap(KEY_ENTER)
	await open_arcade()
	current_scene.find_child("Train",true,false).pressed.emit()
	await scene_changed
	await frames(35)
	rider = current_scene.get_node("Player")
	kit = load("res://tools/TrickFixtures.cs").new()
	assert(await manuals())
	assert(await interruptions())
	assert(await passives())
	assert(await landings())
	var straight = current_scene.find_child("TileGenerator",true,false).get_child(3)
	assert(await wall_edges(straight))
	assert(await climb(straight,"practice"))
	assert(await technique_gains())
	assert(await grind_gains())
	# Ride through the Practice gate under our own power.
	await setup(straight)
	rider.position.x += 820
	Input.action_press(right)
	for tick in 160:
		await physics_frame
		if current_scene and current_scene.name=="MissionTerminal": break
	Input.action_release(right)
	assert(current_scene and current_scene.name=="MissionTerminal")
	assert(arcade.Revisit(state))
	arcade.free()
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(35)
	rider = current_scene.get_node("Player")
	actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var tile = current_scene.find_child("Overlook",true,false).get_parent()
	assert(await dodge(tile))
	for attempt in ["hold","early","first","repeat"]:
		assert(await climb(tile,attempt))
	await setup(tile)
	Input.action_press("ui_right")
	await frames(270)
	assert(rider.is_on_floor() and not rider.IsGrinding and not rider.IsWallRiding and rider.position.x>tile.position.x+900)
	Input.action_release("ui_right")
	kit.free()
	await finish("MOMENTUM SMOKE PASSED")
