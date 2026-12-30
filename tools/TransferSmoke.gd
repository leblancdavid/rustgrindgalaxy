extends "res://tools/RouteSmoke.gd"

func start(rider,tile,x):
	for action in ["ride_jump","ui_left","ui_right","grind"]: hold(action,false)
	rider.ResetTransientState()
	rider.position = tile.position+Vector2(x,160)
	rider.velocity = Vector2.ZERO
	await frames(12)
	assert(rider.is_on_floor())

func avoid(rider,tile,label,dodge):
	var sites = [[640],[390,910],[270,640,1010]][tile.Variant]
	var sample = tile.Variant==0 and dodge
	var start_x = maxi(12,sites[0]-455)
	if not dodge: rider.ReviveAt(tile.position+Vector2(start_x,160))
	await start(rider,tile,start_x)
	var before = rider.CurrentHealth
	var captured = false
	var take = ["avalanche","landslide","roots"].find(label)+1
	var jumps = 0
	var hits = 0
	for tick in 500:
		var x = rider.position.x-tile.position.x
		hold("ui_right",rider.is_on_floor())
		# On the triple, a perfect landing can carry the board past the next
		# warning. Start charging as soon as the board touches down.
		var charge = dodge and rider.is_on_floor() and sites.any(func(s): return x>=s-248 and x<s-110)
		if not charge and Input.is_action_pressed("ride_jump"):
			assert(rider.JumpCharge>.3)
			jumps+=1
		hold("ride_jump",charge)
		if sample and recording() and tick>=40 and tick<180 and tick%2==0:
			await motion_frame("transfer",take,tick-40)
		var health = rider.CurrentHealth
		await physics_frame
		if health>rider.CurrentHealth: hits+=1
		if sample and x>605 and not captured:
			captured = true
			await capture(label)
		if x>sites[-1]+213: break
	hold("ui_right",false)
	print(label," jumps=",jumps," damage=",before-rider.CurrentHealth)
	assert(rider.is_on_floor() and not rider.IsRecovering and rider.position.x>tile.position.x+sites[-1]+210)
	assert(jumps==(sites.size() if dodge else 0))
	assert(hits==(0 if dodge else sites.size()))

func wait_out(rider,tile):
	rider.ReviveAt(tile.position+Vector2(185,160))
	await start(rider,tile,185)
	var before = rider.CurrentHealth
	hold("ui_right",true)
	for tick in 90:
		await physics_frame
		if rider.position.x>tile.position.x+394: break
	hold("ui_right",false)
	hold("ui_left",true)
	for tick in 25:
		await physics_frame
		if rider.velocity.x<10: break
	hold("ui_left",false)
	await frames(172)
	assert(rider.position.x-tile.position.x>384 and absf(rider.velocity.x)<1)
	hold("ui_right",true)
	await frames(156)
	hold("ui_right",false)
	assert(rider.position.x>tile.position.x+896 and rider.CurrentHealth==before)
	# Leave the whole approach area, then ride back through it from the right.
	hold("ui_left",true)
	await frames(195)
	hold("ui_left",false)
	assert(rider.position.x<tile.position.x+480 and rider.CurrentHealth<before)

func recording():
	return "--motion" in OS.get_cmdline_user_args() and DisplayServer.get_name()!="headless"

func catch_sticky(rider,tile,rail):
	await start(rider,tile,165)
	rider.position = rail.StartPoint+Vector2(30,-12)
	rider.velocity = Vector2(200,15)
	hold("grind",true)
	await frames(3)
	hold("grind",false)
	assert(rider.StickyGrind)

func long_grind(rider,tile):
	var spans = tile.get_children().filter(func(r): return "IsSticky" in r)
	assert(spans.size()==4 and spans.all(func(r): return r.IsSticky and not r.IsWorn and r.CourseLine==0))
	await catch_sticky(rider,tile,spans[0])
	hold("ui_right",true)
	var length = 0
	for tick in 340:
		if not rider.IsGrinding: break
		assert(rider.StickyGrind and is_zero_approx(rider.GrindBalance) and rider.velocity.x>180)
		length+=1
		await physics_frame
	hold("ui_right",false)
	print("Optional sticky grind: ",length," ticks")
	assert(length>150 and rider.position.x>=spans[-1].EndPoint.x and not rider.IsGrinding)
	await catch_sticky(rider,tile,spans[0])
	hold("ride_jump",true)
	await frames(30)
	assert(rider.StickyGrind and rider.JumpCharge>.9)
	hold("ride_jump",false)
	await frames(2)
	assert(not rider.IsGrinding and not rider.StickyGrind and rider.velocity.y < -400)

func miss_transfer(rider,tile):
	# Holding grind without jumping must leave the gap open, then a fall
	# must return us to the entrance with enough room to mount again.
	hold("grind",true)
	hold("ui_right",true)
	var mounted = false
	var dropped = false
	for tick in 240:
		await physics_frame
		var local = rider.position-tile.position
		assert(rider.CourseLine<=1 and not rider.IsDead)
		if rider.CourseLine==1: mounted = true
		if local.y>340:
			dropped = true
			hold("ui_right",false)
			hold("grind",false)
		if dropped and local.y<164:
			assert(mounted and absf(local.x-40)<1 and not rider.IsGrinding)
			await frames(20)
			assert(rider.is_on_floor())
			print("Missed transfer: respawned at ",local)
			return
	assert(false,"No return to the entrance beacon")

func cross(rider,tile,fixtures,first,record,retry):
	if not rider.GodMode: rider.ReviveAt(tile.position+Vector2(21,160))
	await start(rider,tile,21)
	var before = rider.CurrentHealth
	if first: assert(fixtures.CheckPatrol(current_scene,tile))
	if retry: await miss_transfer(rider,tile)
	var late = "--late" in OS.get_cmdline_user_args()
	var patrol = get_nodes_in_group("mobs").filter(func(m):
		return "RailPatrol" in m and m.RailPatrol and m.position.x>=tile.position.x and m.position.x<tile.position.x+1280)
	var warnings = {}
	var lines = []
	var route = []
	var x = 0.
	var jumps = 0
	hold("grind",true)
	hold("ui_right",true)
	for tick in 340:
		for mob in patrol:
			if is_instance_valid(mob) and mob.Charge>0: warnings[mob.Grinding] = true
		if rider.CourseLine:
			if rider.CourseLine==3 and not late: hold("grind",false)
			assert(rider.StickyGrind and is_zero_approx(rider.GrindBalance))
			if not lines.has(rider.CourseLine):
				assert(rider.HasGrindBoost)
				lines.append(rider.CourseLine)
				route.append(["caught",rider.CourseLine,roundi(x)])
			if first and rider.CourseLine==1 and rider.RailRemaining>210:
				assert(fixtures.CheckPatrol(current_scene,tile))
		var charge = rider.CourseLine in [1,2] and rider.RailRemaining<(140 if late else 195) and rider.RailRemaining>(12 if late else 58)
		if not charge and Input.is_action_pressed("ride_jump"):
			jumps+=1
			route.append(["jump",roundi(x),snappedf(rider.JumpCharge,.01)])
		hold("ride_jump",charge)
		if record and tick in [74,105,140,180] and not recording():
			await capture("transfer-"+str(tick))
		if record and recording() and tick<264 and tick%2==0:
			await motion_frame("transfer",0,tick)
		await physics_frame
		x = rider.position.x-tile.position.x
		if record and recording() and tick<263: continue
		if x>1210 and rider.is_on_floor() or x>1500 or rider.position.y-tile.position.y>265: break
	for action in ["ride_jump","ui_right","grind"]: hold(action,false)
	var passed = lines==[1,2,3] and jumps==2 and x>1210 and rider.is_on_floor() and not rider.IsRecovering
	if record: assert(warnings.has(true) and warnings.has(false),"Both guards should telegraph an attack")
	if not passed or record or not rider.GodMode:
		print("Crossing ",tile.Zone," g=",rider.GravityScale," ",route," end=",rider.position-tile.position," damage=",before-rider.CurrentHealth)
	return passed

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	var sweep = -1
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--course="): sweep=int(arg.get_slice("=",1))
	assert(fixtures.PrepareTransfers(root.get_node("GameState"),sweep))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	var rider = current_scene.get_node("Player")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	var courses = tiles.filter(func(t): return t.IsRailCourse)
	assert(fixtures.CheckDeck(current_scene))
	if sweep<0:
		var labels = ["avalanche","landslide","roots"]
		for dodge in [true,false]:
			for i in labels.size(): await avoid(rider,tiles[1+i],labels[i],dodge)
		if tiles[1].Variant==0:
			for i in labels.size(): await wait_out(rider,tiles[1+i])
		assert(courses.size()==3)
	rider.GodMode = "--campaign" not in OS.get_cmdline_user_args()
	var count = 0
	var failures = 0
	for gravity in ([1.,1.05,.595] if sweep<0 else [1.05,.595]):
		rider.GravityScale = gravity
		for tile in courses:
			if not await cross(rider,tile,fixtures,count<courses.size(),count==0 and sweep<0,count==2 and sweep<0): failures+=1
			count+=1
	print("Rail courses cleared: ",count-failures,"/",count)
	assert(failures==0)
	if sweep<0: await long_grind(rider,tiles[-2])
	fixtures.queue_free()
	await finish("TRANSFER SMOKE PASSED")
