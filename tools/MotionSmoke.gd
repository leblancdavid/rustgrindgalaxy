extends "res://tools/MissionSmoke.gd"

var camera
var player
var origin
var view
var actors
var kit
var record := false

func frame(take,tick,prefix="flight"):
	if record and take>=0 and tick<60 and tick%2==0:
		await RenderingServer.frame_pre_draw
		camera.force_update_transform()
		await motion_frame(prefix,take,tick)
	await physics_frame

func aim(point,height):
	camera.size = height
	camera.position = Vector3(point.x,-point.y,0)+camera.basis.z*520

func reversals():
	kit.SetFeedback(false,false)
	var rider = view.get_node("Rider")
	var board = view.get_node("EnergyBoard")
	var helmet = rider.find_child("Visor",true,false).get_parent()
	for take in 4:
		var model = rider
		var actor
		player.velocity = Vector2.ZERO
		player.position = origin
		if take:
			var index = view.get_child_count()
			player.position.x += 340
			match take:
				1:
					actor = dummy(player,Vector2(-264,0),100)
					actor.process_mode = Node.PROCESS_MODE_INHERIT
				2: actor = add_mob("Briar Hare",Vector2(-264,-12))
				3:
					actor = preload("res://scenes/enemies/CombatDrone.tscn").instantiate()
					actor.position = player.position+Vector2(-264,-78)
					actors.add_child(actor)
			model = view.get_child(index)
		await frames(20)
		var previous = model.basis.x.normalized()
		var front = 0.
		var steps = 0
		for tick in 36:
			if tick in [2,20]:
				var side = -1 if tick==2 else 1
				if take:
					player.position.x = actor.position.x+side*264
				else:
					player.velocity.x = 0
					Input.action_press("ui_left" if side<0 else "ui_right")
				front = 0.
				steps = 0
			if record:
				await RenderingServer.frame_pre_draw
				camera.size = [77,52,55,62][take]
				camera.position = model.position+camera.basis.z*520+Vector3.UP*[-4,16,3,0][take]
				camera.force_update_transform()
				await motion_frame("reversal",take,2*tick)
			await physics_frame
			var forward = model.basis.z if take==3 else model.basis.x.normalized()
			assert(model.basis.determinant()>.8 and model.basis.x.normalized().dot(previous)>.9)
			previous = model.basis.x.normalized()
			front = maxf(front,forward.z)
			if absf(forward.x)<(.32 if take==3 else .9): steps += 1
			if take:
				assert(model.get_node("EnemyContact").global_basis.is_equal_approx(Basis.IDENTITY))
			else:
				assert(board.basis.x.x>.97 and absf(board.position.x-rider.position.x)<4)
				if tick==6: assert(player.velocity.x<0 and helmet.global_basis.x.x<forward.x)
			if tick in [17,35]:
				assert(front>.96 and steps>=4,str("turn ",take," ",tick," ",front," ",steps))
				assert(forward.x*(-1 if tick==17 else 1)>(.3 if take==3 else .93))
				if not take: Input.action_release("ui_left" if tick==17 else "ui_right")
		if take: await clear_shooter(actor)
	# Turn back halfway through the arc, then switch Reduced Motion on mid-turn.
	player.position = origin
	player.velocity.x = -60
	await frames(5)
	var partial = rider.basis.x.normalized()
	assert(partial.z>.7 and partial.x>0)
	player.velocity.x = 60
	await physics_frame
	assert(rider.basis.x.x>partial.x and rider.basis.x.normalized().dot(partial)>.9)
	await frames(6)
	assert(rider.basis.x.x>.98)
	player.velocity.x = -80
	await frames(4)
	kit.SetFeedback(true,false)
	await physics_frame
	assert(rider.basis.x.x<-.98)
	player.velocity = Vector2.ZERO
	await frames(26)
	assert(rider.basis.x.x<-.98,"Turning back at rest")
	player.velocity.x = 90
	await physics_frame
	assert(rider.basis.x.x>.98)
	player.velocity = Vector2.ZERO
	player.position = origin
	kit.SetFeedback(false,false)
	await frames(15)

func jump(side,reduced):
	kit.SetFeedback(reduced,false)
	player.ResetTransientState()
	player.position = origin
	player.velocity = Vector2.ZERO
	Input.action_press("ride_jump")
	await frames(21)
	player.velocity.x = 142*side
	Input.action_release("ride_jump")
	var board = view.get_node("EnergyBoard")
	var anchor = player.get_node("VisualContainer/BoardSprite")
	var pack = view.get_node("Rider/Torso/Pack")
	var pin = Vector3(-10,4,0)
	var fingers = view.get_node("Rider/Torso/RearArm/Elbow/Glove/Fingers")
	var swing = 0.
	var curl = 0.
	var high = 0.
	var low = 0.
	var gap = 0.
	var roll = 0.
	var slide = 0.
	for tick in 60:
		aim(Vector2(player.position.x+side*16,origin.y-65),162)
		await frame(0 if side==1 and not reduced else -1,tick)
		var pivot = anchor.global_position
		var drift = board.position-Vector3(pivot.x,-pivot.y+6,5)
		assert(drift.is_finite() and drift.length()<6)
		assert((pack.transform*pin).is_equal_approx(pin))
		swing = maxf(swing,absf(pack.rotation.z))
		curl = maxf(curl,absf(fingers.rotation.x))
		if reduced:
			assert(drift.length()<.001 and absf(board.basis.y.z)<.001)
		if player.is_on_floor(): continue
		high = maxf(high,side*board.basis.x.y)
		low = minf(low,side*board.basis.x.y)
		gap = maxf(gap,-drift.y)
		roll = maxf(roll,absf(board.basis.y.z))
		slide = maxf(slide,absf(drift.x))
	print("Deck: ",[side,reduced,high,low,gap,roll,slide])
	assert(player.is_on_floor() and not player.IsRecovering)
	if not reduced:
		assert(high>.18 and low<-.07 and gap>2 and roll>.055 and slide>1)
		assert(swing>.06 and swing<=.261 and curl>.22)
	else:
		assert(swing==0 and curl==0)
	await frames(22)
	assert(absf(board.basis.x.y)<.04 and absf(board.basis.y.z)<.02)

func stagger(side,reduced):
	kit.SetFeedback(reduced,false)
	var index = view.get_child_count()
	var victim = dummy(player,Vector2(78*side,0),10)
	victim.process_mode = Node.PROCESS_MODE_INHERIT
	var model = view.get_child(index)
	await frames(7)
	assert(victim.is_on_floor())
	var start = victim.position
	var speed = 0.
	var tilt = 0.
	aim(origin+Vector2(57*side,-26),101)
	for tick in 60:
		if tick==6 or tick==33:
			assert(not kit.Staggering(victim))
			assert(kit.Strike(player,victim,0,side,1 if tick==6 else 6,false))
			speed = victim.velocity.x*side
		await frame(1 if side==1 and not reduced else -1,tick)
		if tick==14:
			assert(kit.Staggering(victim) and victim.position.x*side>start.x*side)
			assert(victim.velocity.x*side>=0 and victim.velocity.x*side<speed)
			assert(model.basis.y.y>.8)
		if tick>=33:
			tilt = maxf(tilt,side*model.basis.y.x)
			assert(model.transform.is_finite() and model.get_node("EnemyContact").global_basis.is_equal_approx(Basis.IDENTITY))
			if tick==45 and not reduced:
				assert(absf(model.basis.y.y)<.2 and victim.is_on_floor())
				var bottom = INF
				for mesh in model.find_children("*","MeshInstance3D",true,false):
					if mesh.cast_shadow: bottom = minf(bottom,(mesh.global_transform*mesh.get_aabb()).position.y)
				assert(absf(bottom+victim.position.y)<.3,str(bottom+victim.position.y))
	assert(not kit.Staggering(victim) and model.basis.y.y>.95)
	assert(tilt<.01 if reduced else tilt>.85)
	victim.queue_free()
	await frames(5)

func melee():
	var index = view.get_child_count()
	var guard = dummy(player,Vector2(22,0),100)
	guard.process_mode = Node.PROCESS_MODE_INHERIT
	var area = guard.get_node("MeleeHitbox")
	var model = view.get_child(index)
	var swings = []
	for side in [-1,1]:
		var arm = model.get_node("Guard" if side<0 else "Gauntlet")
		var fist = arm.get_node("Fist")
		for tick in 110:
			await physics_frame
			if area.monitoring: break
		assert(area.monitoring and area.position.x*side>0)
		# Cross behind the committed swing, staying inside attack range.
		player.position.x = guard.position.x-22*side
		await frames(7)
		assert(area.monitoring and model.basis.x.x*side>0)
		var knuckles = fist.get_node("Knuckles").global_position
		assert(knuckles.z>model.global_position.z+10)
		assert(knuckles.x*side>model.global_position.x*side and absf(fist.rotation.z)>.08)
		swings.append(arm.rotation.z)
		var turned = false
		for tick in 22:
			await physics_frame
			if area.monitoring: assert(model.basis.x.x*side>.8)
			if model.basis.x.z>.9: turned = true
		assert(not area.monitoring and turned and model.basis.x.x*side<-.9)
	assert(absf(swings[0]-swings[1])>.3)
	# The hinged boots detach with the other painted panels on destruction.
	var boot = model.get_node("LeftLeg/Boot").mesh
	index = view.get_child_count()
	guard.TakeDamage(guard.CurrentHealth,player)
	var detached = 0
	for node in view.get_children().slice(index):
		for part in node.get_children():
			if part is MeshInstance3D and part.mesh==boot: detached += 1
	assert(detached==2)
	player.position = origin
	await frames(40)

func clear_shooter(unit):
	for bullet in get_nodes_in_group("hostile_bullets"):
		if bullet.Shooter==unit: bullet.queue_free()
	unit.queue_free()
	await frames(4)

func burst(steady,dim,take,interrupt=false):
	kit.SetFeedback(steady,dim)
	var index = view.get_child_count()
	var drone = preload("res://scenes/enemies/CombatDrone.tscn").instantiate()
	var side = -1 if take>=0 else 1
	drone.position = origin+Vector2(170*side,-78)
	actors.add_child(drone)
	var model = view.get_child(index)
	var left = model.get_node("Port/BurstLens")
	var right = model.get_node("Starboard/BurstLens")
	assert(not model.get_children().any(func(n): return n is MeshInstance3D and n.mesh is TorusMesh))
	aim(drone.position+Vector2(-16*side,8),94)
	await frames(4)
	var previous = -1.
	var start = -1
	var shots = 0
	for tick in 66:
		await frame(take,tick,"burst")
		var charge = left.get_instance_shader_parameter("charge")
		assert(charge==right.get_instance_shader_parameter("charge") and (charge>=0)==drone.BurstWarning)
		assert(left.get_instance_shader_parameter("dim")==dim)
		if charge>=0:
			if start<0: start = tick
			assert(charge>=previous and charge<=1)
			if interrupt and charge>.5:
				drone.TakeDamage(1,player)
				await frames(2)
				assert(not drone.BurstWarning and left.get_instance_shader_parameter("charge")<0)
				break
		var count = get_nodes_in_group("hostile_bullets").filter(func(b): return b.Shooter==drone).size()
		if count==1 and shots==0:
			assert(tick-start in [33,34,35] and previous>.95)
		if count>0 and count<drone.BurstCount: assert(charge==1)
		shots = count
		previous = charge
	assert(start>=0 and not drone.BurstWarning)
	assert(shots==(0 if interrupt else drone.BurstCount))
	if interrupt: await rearm(drone,left)
	await clear_shooter(drone)

func rearm(drone,lens):
	var warning = root.get_node("GameState/Sounds/Warning") if DisplayServer.get_name()!="headless" else null
	for i in 40:
		await physics_frame
		if drone.BurstWarning: break
	var charge = lens.get_instance_shader_parameter("charge")
	assert(charge>=0 and charge<.04,"Stagger must restart the warning")
	for i in 8:
		kit.SlowWindup(drone)
		await physics_frame
	var slowed = lens.get_instance_shader_parameter("charge")
	assert(is_equal_approx(slowed-charge,4./33.))
	if warning: assert(warning.playing)
	paused = true
	await frames(5)
	assert(lens.get_instance_shader_parameter("charge")==slowed)
	if warning: assert(warning.stream_paused)
	paused = false
	# Stay inside the retreat radius, then let the drone get clear.
	for i in 12:
		drone.position = player.position+Vector2(9,-30)
		await physics_frame
		assert(not drone.BurstWarning and lens.get_instance_shader_parameter("charge")<0)
	if warning: assert(not warning.playing and not warning.stream_paused)
	drone.position = player.position+Vector2(141,-64)
	await frames(2)
	charge = lens.get_instance_shader_parameter("charge")
	assert(charge>=0 and charge<.07)
	if warning: assert(warning.playing)
	assert(not get_nodes_in_group("hostile_bullets").any(func(b): return b.Shooter==drone))

func volley(species,offset,take):
	var index = view.get_child_count()
	var unit = add_mob(species,offset)
	var model = view.get_child(index)
	var lens = model.get_node("Shell/Sensor/BurstLens")
	assert(not model.get_children().any(func(n): return n is MeshInstance3D and n.mesh is TorusMesh))
	var charging = false
	var firing = false
	for tick in 72:
		aim(unit.position+Vector2(-signf(offset.x)*18,5),84)
		await frame(take,tick,"burst")
		if kit.Warning():
			charging = true
			assert(lens.visible and lens.get_instance_shader_parameter("charge")==unit.Charge)
		elif lens.visible:
			assert(charging and lens.get_instance_shader_parameter("charge")==1)
			firing = true
	assert(firing and not lens.visible and kit.Resolved(),kit.AttackReport())
	await clear_shooter(unit)

func add_mob(species,offset):
	var index = kit.SpeciesIndex(species)
	assert(index>=0)
	return kit.SpawnAt(index,actors,player.position+offset,-1,100)

func impact_limits():
	# Campaign-sized health pools. Test damage over time, body class and
	# closing speed independently of the elemental particles.
	for species in ["Dune Pincer","Glacier Scarab","Briar Hare","Canopy Ox","Kiln Lobber"]:
		var index = view.get_child_count()
		var unit = add_mob(species,Vector2(116,-20))
		var shell = view.get_child(index)
		for tick in 18:
			await physics_frame
			if kit.Warning(): break
		assert(unit.is_on_floor() and kit.Warning(),kit.AttackReport())
		var planted = unit.position
		unit.TakeDamage(roundi(unit.MaxHealth*.6),player)
		var light = species not in ["Canopy Ox","Kiln Lobber"]
		assert(kit.Toppling(unit)==light and not kit.Warning(),species)
		await frames(11)
		assert(shell.transform.is_finite() and (absf(shell.basis.y.z)>.75)==light,species)
		if species=="Kiln Lobber": assert(unit.position.distance_to(planted)<.1)
		var speed = unit.velocity.x
		if light:
			assert(kit.Strike(player,unit,1,1,1,true))
			assert(is_equal_approx(unit.velocity.x,speed))
		await frames(15)
		assert(not kit.Staggering(unit) and not kit.Toppling(unit) and shell.basis.y.y>.95)
		unit.queue_free()
		await frames(2)
	for periodic in [false,true]:
		var target = dummy(player,Vector2(112,0),40)
		target.process_mode = Node.PROCESS_MODE_INHERIT
		await frames(7)
		target.velocity.x = -140
		assert(kit.Strike(player,target,1,1,16,periodic))
		assert(kit.Toppling(target)!=periodic)
		target.queue_free()
		await frames(2)

func patrol():
	# Two matching scouts should accelerate and choose different heights,
	# but replaying the same mission and spawn must reproduce the route.
	var paths = []
	for x in [135,200,135]:
		var scout = preload("res://scenes/enemies/Drone.tscn").instantiate()
		scout.position = origin+Vector2(x,-78)
		var index = view.get_child_count()
		actors.add_child(scout)
		var rig = view.get_child(index)
		var path = PackedVector2Array()
		for tick in 135:
			await physics_frame
			for joint in ["PortRotor","StarboardRotor"]:
				var rotor = rig.get_node(joint)
				var spindle = rotor.get_node("Spindle")
				var shaft_bottom = rotor.transform*spindle.transform*(Vector3.DOWN*.5)
				assert(shaft_bottom.y<=8.01 and rotor.position.y>10.5)
				assert(is_equal_approx(absf(shaft_bottom.x),15.) and is_zero_approx(shaft_bottom.z))
			if tick==3: assert(absf(scout.velocity.x)<scout.ChaseSpeed)
			if tick%12==0: path.append(scout.position)
		paths.append(path)
		scout.queue_free()
		await frames(3)
	var vertical = 0.
	var difference = 0.
	for i in paths[0].size():
		assert(paths[0][i].distance_to(paths[2][i])<.05)
		vertical = maxf(vertical,absf(paths[0][i].y-paths[0][0].y))
		difference = maxf(difference,absf(paths[0][i].y-paths[1][i].y))
	assert(vertical>8 and difference>8)

func pounce():
	var index = view.get_child_count()
	var unit = add_mob("Briar Hare",Vector2(118,-12))
	var shell = view.get_child(index).get_node("Shell")
	var foot = shell.get_node("Left")
	var rise
	var drop
	var impact
	aim(origin+Vector2(40,-36),118)
	for tick in 60:
		await frame(2,tick)
		if unit.velocity.y < -120: rise = foot.rotation.z
		if unit.velocity.y > 120: drop = foot.rotation.z
		if drop!=null and unit.is_on_floor():
			impact = minf(impact if impact!=null else 0.,shell.position.y)
	assert(rise!=null and drop!=null and absf(rise-drop)>.26)
	assert(impact!=null and impact<-1)
	unit.queue_free()
	await frames(6)

func flight():
	var index = view.get_child_count()
	var unit = add_mob("Pursuit Dart",Vector2(173,-82))
	var shell = view.get_child(index).get_node("Shell")
	aim(origin+Vector2(85,-62),158)
	var lock
	for tick in 60:
		await frame(3,tick)
		if kit.Warning():
			if lock==null: lock = unit.position
			assert(unit.position.is_equal_approx(lock))
	assert(lock!=null and unit.position.distance_to(lock)>65)
	var start = unit.position
	var bank = shell.rotation.z
	var changing = false
	for tick in 60:
		var prior = unit.position
		await physics_frame
		assert(unit.position.distance_to(prior)<9,"Dive recovery jumped between frames")
		if absf(shell.rotation.z-bank)>.12: changing = true
	assert(changing and absf(unit.position.y-start.y)>3)
	unit.queue_free()

func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	kit = load("res://tools/MobFixtures.cs").new()
	root.add_child(route)
	root.add_child(kit)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	record = DisplayServer.get_name()!="headless" and "--motion" in OS.get_cmdline_user_args()
	kit.Prepare()
	player = current_scene.get_node("Player")
	player.GodMode = true
	actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	for enemy in get_nodes_in_group("mobs"): enemy.process_mode = Node.PROCESS_MODE_DISABLED
	for layer in current_scene.find_children("*","CanvasLayer",true,false): layer.visible = false
	player.position.x = 276
	await frames(55)
	assert(player.is_on_floor())
	origin = player.position
	view = root.get_camera_3d().get_parent()
	camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.rotation_degrees.x = -13
	current_scene.add_child(camera)
	camera.current = true
	await reversals()
	await jump(1,false)
	await jump(-1,false)
	await jump(1,true)
	player.ResetTransientState()
	player.position = origin
	player.velocity = Vector2.ZERO
	await frames(24)
	await stagger(1,false)
	await stagger(-1,false)
	await stagger(1,true)
	kit.SetFeedback(false,false)
	await pounce()
	await flight()
	await frames(8)
	await impact_limits()
	await patrol()
	await melee()
	await burst(false,false,0)
	await burst(true,false,-1,true)
	await burst(false,true,-1)
	await burst(true,true,3)
	kit.SetFeedback(false,false)
	await volley("Arc Welder",Vector2(142,-106),1)
	await volley("Shard Maw",Vector2(-153,-12),-1)
	await volley("Pollen Weevil",Vector2(-174,-78),2)
	await volley("Skyline Interceptor",Vector2(201,-110),-1)
	for node in [route,kit]: node.queue_free()
	await finish("MOTION SMOKE PASSED")
