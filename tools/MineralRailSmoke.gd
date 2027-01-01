extends "res://tools/RouteSmoke.gd"

const CINDER = 0
const VERDANT = 1
const AZURE = 2
const SOLAR = 3
const LUMEN = 4
const UMBRA = 5
var rider
var tiles

func place(index):
	for key in ["grind","ride_jump","ui_left","ui_right"]: hold(key,false)
	rider.ResetTransientState()
	rider.position = tiles[index].position+Vector2(20,154)
	rider.velocity = Vector2.ZERO
	await frames(18)
	assert(rider.is_on_floor())

func catch_line(index,reverse=false):
	await place(index)
	var x = 702 if reverse else 207
	rider.position = tiles[index].position+Vector2(x,110)
	rider.velocity = Vector2(-220 if reverse else 220,24)
	hold("grind",true)
	await frames(3)
	hold("grind",false)
	assert(rider.IsGrinding and rider.StickyGrind==(index==6))

func balance(count):
	for i in count:
		assert(rider.IsGrinding)
		hold("ui_left",rider.GrindBalance>.04)
		hold("ui_right",rider.GrindBalance<-.04)
		await physics_frame
	hold("ui_left",false)
	hold("ui_right",false)

func check_caps():
	var colors = [Color("ff491c"),Color("36ff58"),Color("36beff"),Color("ffdf14"),Color("fffde7"),Color("b7dafa")]
	var expected = [CINDER,VERDANT,AZURE,SOLAR,LUMEN,UMBRA,-1,LUMEN]
	for i in expected.size():
		var spans = tiles[i+1].get_children().filter(func(r): return "MineralId" in r)
		assert(spans.size()==3)
		for rail in spans:
			assert(rail.MineralId==expected[i],str([i,rail.MineralId,expected[i]]))
			assert(rail.IsSticky==(expected[i]==UMBRA) and (expected[i]<0 or not rail.IsWorn))
	if DisplayServer.get_name()=="headless": return
	var count = 0
	for edge in root.get_camera_3d().get_parent().find_children("GrindEdge","MeshInstance3D",true,false):
		var i = floori(edge.get_parent().position.x/1280)-1
		if i<0 or i>=expected.size(): continue
		var steel = edge.get_instance_shader_parameter("substrate")
		var inlay = edge.get_instance_shader_parameter("inlay")
		if expected[i]>=0:
			var color = colors[expected[i]].srgb_to_linear()
			assert(inlay.distance_to(Vector3(color.r,color.g,color.b))<.001)
		else: assert(inlay==Vector3.ZERO and absf(steel.x-steel.z)<.07)
		assert((steel.length()<.035)==(expected[i]==UMBRA))
		count+=1
	assert(count==24)

func run_into_wave(direction, distance, ticks):
	# Staggered runners meet the front between physics ticks. One stays above it.
	var runners = []
	for i in 6:
		runners.append(dummy(rider,Vector2(direction*(distance+i*3),-24),500))
	var above = dummy(rider,Vector2(direction*(distance+5),-92),500)
	for tick in ticks:
		for mob in runners: mob.position.x-=5*direction
		above.position.x-=5*direction
		await balance(1)
	assert(above.SlowRemaining==0 and runners.all(func(m): return m.SlowRemaining>0),
		str(runners.map(func(m): return m.SlowRemaining)))
	for mob in runners: mob.queue_free()
	above.queue_free()

func check_attacks():
	await catch_line(1)
	var near = dummy(rider,Vector2(93,-19),500)
	var far = dummy(rider,Vector2(210,0),500)
	var flyer = preload("res://scenes/enemies/Drone.tscn").instantiate()
	flyer.MaxHealth = 500
	flyer.process_mode = Node.PROCESS_MODE_DISABLED
	flyer.position = rider.position+Vector2(-27,-57)
	near.get_parent().add_child(flyer)
	await balance(13)
	assert(near.CurrentHealth<500 and flyer.CurrentHealth<500 and far.CurrentHealth==500)
	await capture("rail-cinder")
	flyer.queue_free()
	near.queue_free()
	far.queue_free()
	await catch_line(3)
	var front = dummy(rider,Vector2(103,0),500)
	var behind = dummy(rider,Vector2(-86,0),500)
	await balance(16)
	assert(front.SlowRemaining>1.8 and behind.SlowRemaining==0 and front.CurrentHealth==500)
	await capture("rail-azure")
	front.queue_free()
	behind.queue_free()
	await catch_line(3,true)
	front = dummy(rider,Vector2(-189,0),500)
	behind = dummy(rider,Vector2(80,0),500)
	# A remount keeps the distance to the second wave. No free first pulse.
	await balance(21)
	assert(front.SlowRemaining==0)
	await run_into_wave(-1,176,23)
	assert(front.SlowRemaining>1.8 and behind.SlowRemaining==0)
	front.queue_free()
	behind.queue_free()
	await catch_line(3)
	await run_into_wave(1,298,41)
	print("Mineral attacks: ground and air sparks, forward and reverse Chill against moving targets")

func check_repair():
	await catch_line(2)
	var spans = tiles[2].get_children().filter(func(r): return "RepairsRemaining" in r)
	await balance(24)
	assert(rider.Life==rider.Capacity and spans.size()==3 and spans.all(func(r): return r.RepairsRemaining==5))
	# Get through the starter grind's Hardlight Shield.
	rider.TakeDamage(4)
	var low = rider.Life
	assert(low<rider.Capacity*.89)
	await balance(19)
	assert(is_equal_approx(rider.Life-low,rider.Capacity*.02))
	assert(spans.all(func(r): return r.RepairsRemaining==4))
	await capture("rail-verdant")
	await balance(82)
	assert(is_equal_approx(rider.Life-low,rider.Capacity*.10))
	await catch_line(2,true)
	await balance(30)
	assert(is_equal_approx(rider.Life-low,rider.Capacity*.10) and spans.all(func(r): return r.RepairsRemaining==0))
	print("Mineral healing: ",rider.Life-low," across joints and reverse remount")

func check_speed():
	await catch_line(7)
	await balance(21)
	assert(rider.velocity.x<245)
	await capture("rail-steel")
	await catch_line(4)
	await balance(44)
	assert(rider.velocity.x>470 and rider.velocity.x<540)
	await capture("rail-solar")
	hold("ride_jump",true)
	await balance(15)
	var launch = rider.velocity.x
	hold("ride_jump",false)
	await physics_frame
	assert(not rider.IsGrinding and rider.velocity.y<0 and absf(rider.velocity.x-launch)<1)
	await catch_line(4,true)
	await balance(22)
	assert(rider.velocity.x < -350)
	for tick in 80:
		if not rider.IsGrinding: break
		await balance(1)
	assert(not rider.IsGrinding and rider.velocity.x < -470)
	print("Mineral speed: ",launch," on takeoff, ",rider.velocity.x," off the reverse end")

func check_prism():
	await catch_line(5)
	assert(not rider.PrismReady)
	await balance(18)
	assert(rider.PrismReady)
	await capture("rail-lumen")
	var life = rider.Life
	rider.TakeDamage(3)
	assert(rider.PrismReady and rider.Life<life)
	await balance(62)
	hold("ride_jump",true)
	await balance(14)
	hold("ride_jump",false)
	await frames(5)
	assert(not rider.IsGrinding and rider.PrismReady)
	life = rider.Life
	rider.ReceiveHit(1,null,true,false,false)
	assert(not rider.PrismReady and rider.Life==life)
	rider.ReceiveHit(1,null,true,false,false)
	assert(rider.Life<life)
	await catch_line(5,true)
	await balance(30)
	assert(not rider.PrismReady)
	await catch_line(8)
	await balance(22)
	hold("ride_jump",true)
	await balance(27)
	hold("ride_jump",false)
	var released = Engine.get_physics_frames()
	await frames(30)
	await capture("rail-prism-exit")
	# The release tick exits the grind. Exactly 60 more ticks spend the prism.
	await frames(60-(Engine.get_physics_frames()-released))
	assert(rider.PrismReady)
	await physics_frame
	assert(not rider.PrismReady)
	print("Mineral prism: contact, projectile, remount and expiry")

func parkour():
	rider.ReviveAt(tiles[9].position+Vector2(20,154))
	await place(9)
	var rails = tiles[9].get_children().filter(func(r): return "IsSticky" in r)
	assert(rails.size()==2 and rails.all(func(r): return r.IsSticky))
	var before = current_scene.ScrapCollected
	hold("ui_right",true)
	hold("ride_jump",true)
	for tick in 75:
		if rider.position.x-tiles[9].position.x>=165: break
		await physics_frame
	hold("ui_right",false)
	hold("ride_jump",false)
	hold("grind",true)
	for i in 2:
		for tick in 90:
			await physics_frame
			if rider.StickyGrind: break
		print("Parkour catch ",i," ",rider.position-tiles[9].position," ",current_scene.EventStatus())
		assert(rider.StickyGrind and current_scene.EventStatus().contains(str(i+1)+"/3"))
		if i==0: await capture("rail-parkour")
		for tick in 65:
			var x = rider.position.x-tiles[9].position.x
			if x>=540+360*i: break
			# The last ring hangs 16 px lower. Shorten the last jump.
			hold("ride_jump",x>=(446 if i==0 else 820))
			await physics_frame
		assert(rider.StickyGrind and rider.JumpCharge>.5)
		hold("ride_jump",false)
	await frames(55)
	hold("grind",false)
	assert(current_scene.EventStatus()=="" and current_scene.ScrapCollected==before+2,
		str([rider.position-tiles[9].position,current_scene.EventStatus(),before,current_scene.ScrapCollected]))

	# The optional catches must leave the original three deck jumps open.
	await place(10)
	for x in [165,525,885]:
		hold("ui_right",true)
		hold("ride_jump",true)
		for tick in 75:
			if rider.position.x-tiles[10].position.x>=x: break
			await physics_frame
		hold("ui_right",false)
		hold("ride_jump",false)
		await frames(17)
		for tick in 65:
			assert(not rider.IsGrinding)
			if rider.is_on_floor(): break
			await physics_frame
		assert(rider.is_on_floor() and not rider.IsRecovering)
	assert(current_scene.EventStatus()=="" and current_scene.ScrapCollected==before+4)
	print("Parkour: rings cleared on both rails and from the deck")

func check_shatter():
	# Give the starter rider a grab with Shatter on start. The first cast
	# can only detonate if the rail supplied a real Chill.
	var kit = load("res://tools/TrickFixtures.cs").new()
	root.add_child(kit)
	kit.EquipGrab(rider,"shatter","","",false)
	kit.queue_free()
	await catch_line(3)
	var target = dummy(rider,Vector2(194,0),500)
	hold("ride_jump",true)
	for tick in 50:
		if target.SlowRemaining>0 and target.position.x-rider.position.x<66: break
		await balance(1)
	assert(target.SlowRemaining>0 and target.CurrentHealth==500)
	hold("ride_jump",false)
	await frames(2)
	hold("trick_grab",true)
	await frames(3)
	hold("trick_grab",false)
	assert(rider.IsGrabbing and target.CurrentHealth<500 and target.SlowRemaining==0)
	print("Mineral combo: Shatter consumed Azure Chill on the first grab")
	target.queue_free()

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	assert(fixtures.PrepareMineralRails(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	rider = current_scene.get_node("Player")
	tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	assert(fixtures.CheckDeck(current_scene))
	check_caps()
	await check_attacks()
	await check_repair()
	await check_speed()
	await check_prism()
	await catch_line(6)
	hold("ui_right",true)
	await frames(63)
	assert(rider.StickyGrind and is_zero_approx(rider.GrindBalance))
	hold("ui_right",false)
	await capture("rail-umbra")
	await parkour()
	fixtures.HighlightTransfers()
	await catch_line(6,true)
	await frames(19)
	await capture("rail-contrast")
	await check_shatter()
	fixtures.queue_free()
	await finish("MINERALRAIL SMOKE PASSED")
