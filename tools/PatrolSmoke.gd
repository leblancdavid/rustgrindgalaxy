extends "res://tools/RouteSmoke.gd"

# Same approach speed and starting distance for each rank. Stop at the
# first shot to measure the next attack without leaving the firing lane.
func timing(rank,fixture,volley := false):
	var rider = current_scene.get_node("Player")
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	rider.GodMode = true
	rider.ResetTransientState()
	rider.position = Vector2(140,162)
	rider.velocity = Vector2.ZERO
	await frames(8)
	var species = "Arc Welder" if volley else "Sun Idol"
	var origin = Vector2(560,64 if volley else 152)
	var mob = fixture.SpawnPatrol(fixture.SpeciesIndex(species),actors,origin,-1,100,rank)
	if rank==0: mob.DetectionRange = .5
	var start = Engine.get_physics_frames()
	var warned = -1
	var first = -1
	var path
	hold("ui_right",true)
	for tick in 265:
		await physics_frame
		var elapsed = Engine.get_physics_frames()-start
		if fixture.Warning() and first<0:
			if warned<0:
				warned = elapsed
				path = mob.AttackPath
			if not volley: assert(mob.AttackPath==path and path.x<0)
		if fixture.Shots==1 and first<0:
			first = elapsed
			hold("ui_right",false)
			rider.velocity = Vector2.ZERO
		if fixture.Shots==(4 if volley else 2):
			assert(warned>0 and first-warned>=17)
			var result = Vector3i(warned,first,elapsed-first)
			print("%s rank %d: warning, first shot, repeat (60 Hz ticks) " % [species,rank],result)
			mob.queue_free()
			return result
	assert(false,fixture.AttackReport())

func check_heavy(fixture):
	var rider = current_scene.get_node("Player")
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var mob = fixture.SpawnPatrol(fixture.SpeciesIndex("Siege Walker"),actors,rider.position+Vector2(215,-19),-1,100,3)
	await frames(12)
	assert(mob.MaxHealth==99 and fixture.Warning())
	fixture.Strike(rider,mob,0,1,2,true)
	assert(mob.CurrentHealth<mob.MaxHealth and fixture.Warning())
	mob.TakeDamage(1,rider)
	assert(fixture.Staggering(mob) and not fixture.Warning())
	var restart = -1
	for tick in 90:
		await physics_frame
		if restart<0 and fixture.Warning():
			restart = tick
			assert(mob.Charge<.05)
		if fixture.Shots:
			# The stagger buys time, then a whole new warning precedes release.
			assert(restart>=23 and restart<=32 and tick-restart>=36)
			mob.queue_free()
			return
	assert(false,fixture.AttackReport())

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	var state = root.get_node("GameState")
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	assert(fixtures.SurveyFrontier(state))
	var sites = JSON.parse_string(FileAccess.get_file_as_string(SAVE)).Discoveries
	var specials = 0
	var borders = 0
	var worn = 0
	var stretches = {}
	var clear_stretches = 0
	for index in [0,1,2,3,4,5,7]:
		assert(state.PrepareMission(sites[index].Id,0))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		for rail in get_nodes_in_group("grind_rails"):
			if rail.CourseLine: continue
			var tile = rail.get_parent()
			assert(not (rail.MineralId>=0 and rail.IsWorn))
			assert(rail.IsSticky==(rail.MineralId==5))
			if tile.Event==5 and tile.Zone in [7,19]:
				assert(rail.IsSticky)
				continue
			if tile.position.x == 0 or tile.Event or tile.CrossingHint or rail.name == "Overlook":
				assert(rail.MineralId<0)
			if rail.PrevRail: continue
			if rail.IsWorn: worn += 1
			if rail.MineralId>=0:
				specials += 1
				if tile.Transition: borders += 1
		var mobs = get_nodes_in_group("mobs")
		var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(func(t): return t.has_method("GetGroundYAt"))
		var occupied = []
		for unit in get_nodes_in_group("route_scouts"):
			var tile = tiles[floori(unit.position.x/1280)]
			assert(tile not in occupied and not tile.IsRailCourse)
			occupied.append(tile)
			assert(unit in mobs and not unit.is_in_group("mission_targets") and not unit.RailPatrol)
			assert(unit.position.y < tile.position.y+tile.GetGroundYAt(unit.position.x-tile.position.x))
			var kind = "passage" if "Kind" in tile else "event" if tile.Event else "border" if tile.Transition else "downhill" if tile.Downhill else "line"
			stretches[kind] = stretches.get(kind,0)+1
			if "Kind" in tile and tile.Kind in [3,6,11]:
				stretches.gravity = true
		for tile in tiles:
			if (tile.Downhill or tile.Transition or "Kind" in tile) and tile not in occupied:
				clear_stretches += 1
		var patrol = mobs.filter(func(m): return m.name != "Guardian" and not m.is_in_group("mission_targets"))
		var scout = patrol.filter(func(m): return m.name == "CombatDrone").front()
		var light = patrol.filter(func(m): return m.MaxHealth <= 25)
		print("Site %d / %d patrols, %d in Ice Lance range, guard %d HP, scout %d HP" % [
			index+1,patrol.size(),light.size(),patrol[0].MaxHealth,scout.MaxHealth])
		if index==2:
			assert(scout.MaxHealth>25 and patrol[0].MaxHealth>50)
			assert(patrol.size()>=20 and light.size()*2<patrol.size())
			assert(current_scene.find_child("LowGravity",true,false))
			scout.TakeDamage(25,current_scene.get_node("Player"))
			assert(scout.CurrentHealth>0)
			var shooting = load("res://tools/MobFixtures.cs").new()
			current_scene.add_child(shooting)
			shooting.Prepare()
			var base = await timing(0,shooting)
			var ranked = await timing(3,shooting)
			assert(ranked.x<base.x and ranked.y<=base.y-12 and ranked.z<base.z*.8)
			var late = await timing(6,shooting)
			assert(late.x<ranked.x and late.y<ranked.y and late.z<ranked.z)
			var base_burst = await timing(0,shooting,true)
			var fast_burst = await timing(3,shooting,true)
			assert(fast_burst.y<base_burst.y and fast_burst.z<base_burst.z*.85)
			await check_heavy(shooting)
		state.FailActiveMission()
	print("Optional lines: ",specials," mineral (",borders," at biome boundaries), ",worn," worn")
	print("Special patrols: ",stretches,"; descents, borders and passages without a scout: ",clear_stretches)
	assert(clear_stretches>0)
	for kind in ["gravity","event","border","downhill","line"]: assert(stretches.has(kind),kind)
	assert(specials > borders and borders > 0 and worn > 0)
	fixtures.queue_free()
	await finish("PATROL SMOKE PASSED")
