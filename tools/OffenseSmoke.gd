extends "res://tools/MissionSmoke.gd"

# Compare equal-power sockets on a real Nose grab, without contact
# damage from the board. Keep the campaign's 10 HP per damage unit.
var rider
var kit
var start: Vector2

func equip(id, during := ""):
	for mob in get_nodes_in_group("mobs"): mob.queue_free()
	rider.ResetTransientState()
	rider.position = start
	rider.velocity = Vector2.ZERO
	kit.EquipGuard(rider,id,during,false)
	await frames(3)

func cast(ticks := 3):
	Input.action_press("trick_grab")
	await frames(ticks)
	Input.action_release("trick_grab")
	assert(rider.IsGrabbing)

func target(x, y := 0, live := false):
	# The raider's aim point is 16 px above its origin.
	var mob = dummy(rider,Vector2(x,y+16),200)
	if live:
		mob.KnockbackResistance = 1
		mob.GravityScale = 0
		mob.Distract(6)
		mob.process_mode = Node.PROCESS_MODE_INHERIT
	return mob

func compare(id, offsets, expected, hold_frames := 0):
	if hold_frames > 0: await equip("",id)
	else: await equip(id)
	var group = []
	for p in offsets: group.append(target(p.x,p.y))
	await cast(hold_frames if hold_frames > 0 else 3)
	await frames(28)
	var damage = group.map(func(m): return 200-m.CurrentHealth)
	print(id," held " if hold_frames > 0 else " ",damage)
	assert(damage == expected,"%s: %s, expected %s" % [id,damage,expected])

func ranged():
	# Deliberately spawn the distant neighbor before the nearer relay.
	var pack = [Vector2(90,0),Vector2(160,52),Vector2(145,-35),Vector2(219,-75)]
	await compare("chain_lightning",pack,[15,0,11,8])
	await compare("ice_lance",pack,[25,0,0,0])
	# The last enemy is behind the rider. Only the middle one can relay to it.
	var arc = [Vector2(72,0),Vector2(40,-78),Vector2(-55,-90)]
	await compare("chain_lightning",arc,[15,11,8])
	await compare("halo_blades",arc,[21,0,0])
	await compare("chain_lightning",arc,[5,3,2],12)
	await compare("chain_lightning",arc,[12,9,6],38)

	# A lethal first hit can still relay. The last jump can't double back.
	await equip("chain_lightning")
	var fragile = dummy(rider,Vector2(72,16),6)
	var neighbor = target(110)
	await cast()
	assert(not is_instance_valid(fragile) and neighbor.CurrentHealth == 189)

	await equip("chain_lightning")
	var barrier = StaticBody2D.new()
	var wall = CollisionShape2D.new()
	wall.shape = RectangleShape2D.new()
	wall.shape.size = Vector2(8,80)
	barrier.add_child(wall)
	barrier.position = start+Vector2(120,0)
	current_scene.add_child(barrier)
	var visible = target(85)
	var hidden = target(155)
	await frames(2)
	await cast()
	assert(visible.CurrentHealth == 185 and hidden.CurrentHealth == 200)
	barrier.queue_free()

	var line = [Vector2(90,0),Vector2(155,0),Vector2(240,0),Vector2(390,0)]
	await compare("ice_lance",line,[25,10,10,0])
	await compare("prism_beam",line,[18,18,18,18])
	var distances = [Vector2(90,0),Vector2(330,0)]
	await compare("flamethrower",distances,[26,13])
	# Four ticks, including the hold ramp. Flame wins up close, beam at range.
	await compare("flamethrower",distances,[26,13],38)
	await compare("prism_beam",distances,[22,22],38)
	await compare("halo_blades",line,[21,21,21,0])
	await equip("halo_blades")
	var walker = target(115,104)
	walker.MoveSpeed = 0
	walker.ChaseSpeed = 0
	walker.process_mode = Node.PROCESS_MODE_INHERIT
	await frames(6)
	assert(walker.is_on_floor())
	await cast()
	assert(walker.CurrentHealth == 188)
	await compare("velocity_cannon",[Vector2(110,0)],[10])
	await equip("velocity_cannon")
	var fast = target(200)
	rider.velocity.x = 380
	await cast()
	assert(fast.CurrentHealth == 166)
	await equip("","velocity_cannon")
	var moving = target(260)
	rider.velocity.x = 380
	Input.action_press("trick_grab")
	await frames(17)
	assert(moving.CurrentHealth == 200) # Travel before grip doesn't count.
	await frames(13)
	Input.action_release("trick_grab")
	assert(moving.CurrentHealth == 182,str(moving.CurrentHealth))

	await equip("cinder_mortar")
	var fleeing = target(115)
	fleeing.velocity.x = 180
	var splash = target(215) # Only in range if the shell leads by 45 px.
	await cast()
	assert(fleeing.CurrentHealth == 200 and splash.CurrentHealth == 200)
	fleeing.position.x -= 100
	await frames(20)
	assert(fleeing.CurrentHealth == 200 and splash.CurrentHealth == 178)
	await compare("cinder_mortar",[Vector2(180,0),Vector2(234,0),Vector2(260,0)],[7,7,0],20)

	await equip("executioner")
	var healthy = target(90)
	var weak = target(240)
	weak.TakeDamage(150,rider)
	await cast()
	assert(weak.CurrentHealth == 5 and healthy.CurrentHealth == 200)
	await equip("executioner")
	var threshold = target(90)
	threshold.TakeDamage(140,rider)
	await cast()
	assert(threshold.CurrentHealth == 42) # Exactly 30% HP still takes the base hit.
	await equip("judgment_mark","ice_lance")
	var marked = target(120)
	Input.action_press("trick_grab")
	await frames(3)
	assert(marked.CurrentHealth == 200)
	await frames(10)
	Input.action_release("trick_grab")
	assert(marked.CurrentHealth == 157) # 35 stored + 8.75 from the first pulse
	await equip("judgment_mark","target_lock")
	var expired = target(120,0,true)
	await cast(195)
	# Target Lock stays up, but the detonation has timed out.
	rider.ResetTransientState()
	kit.EquipGuard(rider,"ice_lance","",false)
	await frames(3)
	await cast()
	assert(expired.CurrentHealth == 175)

func close_range():
	var ring = [Vector2(32,0),Vector2(68,0),Vector2(95,0)]
	await compare("blast_furnace",ring,[33,22,0])
	# Pulses reach the outer enemy; the closer one also takes repeated cuts.
	await compare("blast_furnace",ring,[11,7,0],20)
	await compare("blast_furnace",ring,[26,17,0],38)
	await compare("blast_furnace",ring,[45,30,0],49)
	await compare("halo_blades",ring,[12,0,0],20)
	await compare("halo_blades",ring,[29,0,0],38)
	await compare("shatter",ring,[0,0,0],38)
	# Shatter keeps its separate 0.65 s chill/detonation cycle.
	await compare("shatter",ring,[71,71,0],49)
	# In the benchmark's inner ring, a longer hold adds one orbit tick
	# between the third fire pulse and the fourth.
	var inner = [Vector2(-28,0),Vector2(10,-30),Vector2(26,0)]
	await compare("halo_blades",inner,[39,39,39],49)
	await compare("halo_blades",inner,[49,49,49],55)
	await compare("blast_furnace",inner,[45,45,45],55)
	await compare("shatter",inner,[71,71,71],55)
	await compare("static_discharge",[Vector2(25,0),Vector2(10,0),Vector2(60,0)],[16,28,16])
	await equip("static_discharge")
	var late = target(100)
	await cast()
	await frames(93)
	late.position.x = rider.position.x+10
	await frames(3)
	assert(late.CurrentHealth == 200)
	await compare("void_rupture",[Vector2(60,0)],[20])
	rider.GodMode = false
	rider.TakeDamage(5)
	rider.GodMode = true
	assert(rider.CurrentHealth == 50)
	await compare("void_rupture",[Vector2(60,0)],[36])
	rider.ReviveAt(start)
	await equip("frost_nova","shatter")
	var near = target(60)
	var edge = target(94)
	await cast(12)
	assert(near.CurrentHealth == 137 and near.SlowRemaining == 0)
	# This paused target should have exactly the base chill, with no gear bonus.
	assert(edge.CurrentHealth == 180 and edge.SlowRemaining == 2,
		"Frost Nova: %d HP left, %.3f s chill" % [edge.CurrentHealth,edge.SlowRemaining])

	await equip("gravity_well")
	var center = target(110)
	var escaping = target(165)
	await cast()
	assert(center.CurrentHealth == 195 and escaping.CurrentHealth == 195)
	escaping.position.x += 100
	await frames(62)
	assert(center.CurrentHealth == 175 and escaping.CurrentHealth == 195)

func corrosion():
	await equip("acid_spit")
	var heavy = target(120,0,true)
	await cast()
	assert(heavy.CurrentHealth == 190 and heavy.AcidTicks == 9)
	await frames(185)
	assert(heavy.CurrentHealth == 163 and heavy.AcidTicks == 0)
	await equip("acid_spit","acid_spit")
	var dosed = target(120,0,true)
	await cast(12)
	await frames(175)
	# The weaker During pulse adds 3.5 on contact. The original nine ticks
	# remain at 3 damage each and expire on the original schedule.
	assert(dosed.CurrentHealth == 160 and dosed.AcidTicks == 0)
	await equip("spore_bloom")
	# At base Power a runner can start a bloom, but an unhurt 20 HP flyer survives.
	var host = dummy(rider,Vector2(75,16),18)
	var exposed = target(150,0,true)
	var outside = target(225)
	await cast()
	assert(not is_instance_valid(host) and exposed.AcidTicks == 6 and outside.AcidTicks == 0)
	await frames(125)
	assert(exposed.CurrentHealth == 182)
	exposed.TakeDamage(200,rider)
	await frames(2)
	assert(outside.AcidTicks == 0)
	await equip("spore_bloom")
	var flyer = dummy(rider,Vector2(75,16),20)
	exposed = target(150,0,true)
	await cast()
	assert(flyer.CurrentHealth == 2 and exposed.AcidTicks == 0)
	# Corrosion on the host must not dilute the infection it spreads.
	await equip("spore_bloom","acid_spit")
	host = target(90)
	exposed = target(155,0,true)
	await cast(12)
	assert(host.AcidTicks == 9 and exposed.AcidTicks == 0)
	host.TakeDamage(200,rider)
	await frames(125)
	assert(exposed.CurrentHealth == 182)

func wake():
	await equip("caustic_wake")
	var flying = target(0,52)
	var below = target(0,104)
	var late = target(125,104)
	await cast()
	await frames(7)
	assert(flying.CurrentHealth == 185 and below.CurrentHealth == 200)
	await frames(32)
	# Three drops hit the same spot. Their damage must not triple.
	assert(below.CurrentHealth == 177 and flying.CurrentHealth == 185,str(below.CurrentHealth))
	late.position.x = below.position.x+30
	await frames(3)
	assert(late.CurrentHealth == 196)
	late.position.x += 100
	await frames(138)
	var left = below.CurrentHealth
	await frames(24)
	assert(left == below.CurrentHealth and left == 145 and late.CurrentHealth == 196)
	print("Caustic Wake: fall ",200-flying.CurrentHealth,", full dwell ",200-left,", crossing ",200-late.CurrentHealth)

	await equip("caustic_wake")
	var ahead = target(88,104)
	rider.velocity.x = 230
	await cast()
	await frames(40)
	assert(ahead.CurrentHealth == 181) # Only the third splash reaches it.

	await equip("","caustic_wake")
	var first = target(20,104)
	var last = target(160,104)
	rider.velocity.x = 230
	await cast(50)
	await frames(12)
	assert(first.CurrentHealth < 190 and last.CurrentHealth < 190 and rider.position.x > last.position.x)
	await capture("offense-wake")
	rider.ResetTransientState()
	left = last.CurrentHealth
	await frames(35)
	assert(last.CurrentHealth == left)

	# A sloping platform above the main floor catches the acid, then moves.
	await equip("caustic_wake")
	var ledge = AnimatableBody2D.new()
	ledge.sync_to_physics = false
	ledge.rotation = .4
	ledge.position = start+Vector2(0,60)
	var shape = CollisionShape2D.new()
	shape.shape = RectangleShape2D.new()
	shape.shape.size = Vector2(120,8)
	shape.position.y = 4
	ledge.add_child(shape)
	current_scene.add_child(ledge)
	var slope = target(32,58)
	var lower = target(0,104)
	await frames(2)
	await cast()
	await frames(35)
	assert(slope.CurrentHealth < 185 and lower.CurrentHealth == 200)
	ledge.position.y -= 30
	left = slope.CurrentHealth
	await frames(20)
	assert(slope.CurrentHealth == left)
	slope.position.y -= 30
	await frames(20)
	assert(slope.CurrentHealth < left and lower.CurrentHealth == 200)
	ledge.queue_free()
	left = slope.CurrentHealth
	await frames(20)
	assert(slope.CurrentHealth == left and lower.CurrentHealth == 200)

	# An uninterrupted fall expires before it can hit a distant lower deck.
	await equip("caustic_wake")
	var distant = target(0,104)
	rider.position.y -= 800
	await cast()
	await frames(95)
	assert(distant.CurrentHealth == 200)

func wake_on_grades():
	# Real upright colliders touch a grade at the uphill corner. Both of
	# these aim points sit more than 24 px above the acid at the same X.
	var mobs = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(mobs)
	mobs.Prepare()
	var view = root.get_camera_3d().get_parent()
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	for heavy in [false,true]:
		await equip("caustic_wake")
		var ramp = StaticBody2D.new()
		ramp.rotation = deg_to_rad(-37 if heavy else 60)
		ramp.position = start+Vector2(0,80)
		var shape = CollisionShape2D.new()
		shape.shape = RectangleShape2D.new()
		shape.shape.size = Vector2(180,8)
		shape.position.y = 4
		ramp.add_child(shape)
		current_scene.add_child(ramp)
		var index = view.get_child_count()
		var enemy
		if heavy:
			enemy = mobs.SpawnAt(mobs.SpeciesIndex("Foundry Plow"),actors,ramp.position+Vector2.UP*38,-1,220)
		else:
			enemy = dummy(rider,Vector2(0,58),200)
			enemy.MoveSpeed = 0
			enemy.ChaseSpeed = 0
			enemy.process_mode = Node.PROCESS_MODE_INHERIT
		enemy.KnockbackResistance = 1
		var model = view.get_child(index)
		await frames(18)
		assert(enemy.is_on_floor(),str([heavy,enemy.position,enemy.velocity]))
		enemy.Distract(2)
		var normal = Vector2.UP.rotated(ramp.rotation)
		assert(model.basis.y.dot(Vector3(normal.x,-normal.y,0))>.999)
		var body = enemy.get_node("CollisionShape2D")
		var foot = model.position-model.basis.y*(body.position.y+body.shape.size.y*.5)
		assert(absf(normal.dot(Vector2(foot.x,-foot.y)-ramp.position))<1)
		await cast()
		await frames(32)
		var hp = enemy.CurrentHealth
		assert(hp <= enemy.MaxHealth-19,str([heavy,hp]))
		await frames(18)
		assert(enemy.CurrentHealth<hp,"Acid stopped ticking on a slope")
		ramp.queue_free()
	mobs.queue_free()
	print("Caustic Wake: uphill heavy and downhill raider grounded, tilted and taking repeat hits")

func charge_grab_jump(id, during := ""):
	await equip(id,during)
	rider.GravityScale = 1
	rider.GodMode = false
	rider.position.y = start.y+116
	await frames(12)
	assert(rider.is_on_floor())
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")

func positioning_passes():
	# Same takeoff, speed and tap. Delaying the grab by ten frames moves
	# the rider 37.5 px. Use ordinary raider dummies to check the benchmark.
	for attack in ["chain_lightning","flamethrower","caustic_wake","blast_furnace"]:
		var damage = []
		for press in [5,15]:
			await charge_grab_jump(attack)
			var offset = Vector2(120,-72) if attack == "blast_furnace" else Vector2(150,0)
			var mob = dummy(rider,offset,200)
			rider.velocity.x = 225
			await frames(press)
			await cast()
			await frames(68-press-3)
			assert(rider.is_on_floor() and rider.LastLandingPerfect)
			if attack == "caustic_wake": await frames(112) # Let the coating expire.
			damage.append(200-mob.CurrentHealth)
		print(attack," early / delayed grab: ",damage)
		match attack:
			"chain_lightning": assert(damage == [15,15])
			"flamethrower": assert(damage == [25,25])
			"caustic_wake": assert(damage == [0,47])
			"blast_furnace": assert(damage == [0,22])

func start_shatter_jump():
	await charge_grab_jump("","shatter")
	await physics_frame
	var near = target(48,-55,true)
	await frames(4) # Leave a little time to steer after takeoff.
	Input.action_press("trick_grab")
	await frames(12)
	assert(rider.IsGrabbing and near.CurrentHealth == 200 and near.SlowRemaining > 0)
	return near

func charged_jump():
	# A shot 12 frames into the same grab cancels the detonation.
	var near = await start_shatter_jump()
	var hull = rider.CurrentHealth
	rider.ReceiveHit(1,null,true,false,false)
	assert(not rider.IsGrabbing and rider.CurrentHealth == hull-10)
	await frames(35)
	Input.action_release("trick_grab")
	await frames(23)
	assert(near.CurrentHealth == 200 and rider.is_on_floor() and not rider.LastLandingPerfect)

	# With five frames spent lining up, test both edges of the release window.
	# Early release misses the second pulse. A crash still leaves the damage.
	for hold in range(46,51):
		near = await start_shatter_jump()
		await frames(26)
		assert(near.CurrentHealth == 200 and near.SlowRemaining > 0)
		await frames(hold-38)
		Input.action_release("trick_grab")
		assert(rider.IsGrabbing and (near.SlowRemaining == 0) == (hold >= 47))
		await frames(23)
		print("Shatter hold ",hold,": ",200-near.CurrentHealth," HP, perfect landing ",rider.LastLandingPerfect)
		assert(near.CurrentHealth == (129 if hold >= 47 else 200))
		assert(not rider.IsGrabbing and rider.LastLandingPerfect == (hold <= 49))
		if hold <= 49:
			assert(rider.is_on_floor())
		else:
			assert(rider.LastLandedComboSummary.is_empty())

func prepare_offense():
	assert(root.get_node("GameState").PrepareReplay(false,"731",false))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(35)
	rider = current_scene.get_node("Player")
	kit = load("res://tools/TrickFixtures.cs").new()
	current_scene.add_child(kit)
	start = Vector2(240,rider.position.y-120)
	rider.GravityScale = .001
	rider.GodMode = true

func run():
	await prepare_offense()
	await ranged()
	await close_range()
	await corrosion()
	await wake()
	await wake_on_grades()
	await positioning_passes()
	await charged_jump()
	await finish("OFFENSE SMOKE PASSED")
