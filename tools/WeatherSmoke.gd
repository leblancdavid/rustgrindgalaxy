extends "res://tools/MissionSmoke.gd"

func check_daylight(fixtures):
	# Keep the Hills tile and weather front fixed across four different
	# landscapes. Revisit dawn to check the light is independent of run RNG.
	var state = root.get_node("GameState")
	var samples = []
	for hour in [0,1,2,3,0]:
		state.FailActiveMission()
		assert(fixtures.PrepareLandscape(state,57+(hour<<9)))
		change_scene_to_file("res://scenes/world/World.tscn")
		await scene_changed
		current_scene.get_node("Hud").hide()
		var rider = current_scene.get_node("Player")
		rider.GodMode = true
		var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
		var hills = tiles.filter(func(t): return t.has_method("GetGroundYAt"))[12]
		rider.position = hills.position+Vector2(390,hills.GetGroundYAt(390)-20)
		await frames(30)
		var rig = current_scene.find_child("MissionLighting",true,false)
		var sun = rig.get_node("PlanetSun")
		var sky = current_scene.find_child("Horizon",true,false).material_override
		var clouds = current_scene.find_child("CloudBank",true,false).material_override
		assert(sky.get_shader_parameter("weather").z>.9)
		var tint = sky.get_shader_parameter("zenith")
		assert(clouds.get_shader_parameter("zenith")==tint)
		var sample = [sun.light_energy,sun.light_color,sun.basis.z,tint]
		if samples.size()==4:
			assert(sample==samples[0])
			break
		for earlier in samples: assert(earlier[3]!=tint)
		samples.append(sample)
		await capture("daylight-"+str(hour))
	assert(samples[1][0]>samples[0][0] and samples[1][0]>samples[2][0])
	assert(samples[3][0]<samples[0][0] and samples[3][0]<samples[2][0])

func check_traffic(fixtures):
	var state = root.get_node("GameState")
	state.FailActiveMission()
	assert(fixtures.PrepareLandscape(state,2))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	var player = current_scene.get_node("Player")
	player.GodMode = true
	current_scene.get_node("Hud").hide()
	await frames(106)
	var ships = current_scene.find_child("ReliefConvoy",true,false)
	assert(ships.visible and ships.get_child_count()==3)
	if DisplayServer.get_name() != "headless": check_layer_depth(ships.get_parent())
	var origin = ships.position
	await frames(14)
	assert(ships.position.x>origin.x+30)
	await capture("arcade-convoy")
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	options.SetVisualOptions(true)
	await frames()
	assert(not ships.visible)
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	var traffic = current_scene.find_child("LocalTraffic",true,false)
	# Stand below a flock, then jump toward it. Only the jump should
	# send the flock above the ordinary 8 px bob.
	var flock
	for i in 16:
		player.position = tiles[12].position+Vector2(60+i*64,142)
		player.velocity = Vector2.ZERO
		await frames(6)
		var lane = traffic.get_child(0)
		if absf(lane.global_position.x-player.position.x)<52:
			flock = lane
			break
	assert(flock and flock.get_child_count()==5)
	var resting = flock.position
	options.SetVisualOptions(false)
	await frames(20)
	assert(player.is_on_floor() and absf(flock.global_position.x-player.position.x)<90)
	assert(absf(flock.position.y-resting.y)<6)
	resting = flock.position
	player.velocity = Vector2(0,-430)
	# Check both the climb in world space and the spread within the flock.
	await frames(18)
	assert(flock.position.y>resting.y+20,str([resting,flock.position]))
	assert(flock.get_child(1).position.y-flock.get_child(3).position.y > 30)
	await capture("arcade-flock")
	await frames(310)
	assert(not ships.visible)

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	current_scene.get_node("Hud/ModuleBar").mouse_filter = Control.MOUSE_FILTER_IGNORE
	# The first weather comparison should start after the landing beam fades.
	await frames(115)
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	var props = current_scene.find_child("AmbientProps",true,false)
	var distant = current_scene.find_child("Weather",true,false)
	var material = distant.material_override
	var deck = current_scene.find_child("PlatformLip",true,false).material_override
	var near_layer = current_scene.find_child("ForegroundWeather",true,false)
	assert(near_layer.material_override.get_shader_parameter("foreground"))
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	var conditions = ["overcast","mist","rain","sun","sand","snow"]
	var debris = props.get_node("WindDebris0").get_child(0)
	var scrap_mesh
	for zone in 6:
		var tile = tiles[zone*4]
		rider.ResetTransientState()
		rider.position = tile.position + Vector2(390,tile.GetGroundYAt(390)-20)
		rider.velocity = Vector2.ZERO
		await frames(15)
		var sky = material.get_shader_parameter("sky")
		var storm = material.get_shader_parameter("storm")
		assert(is_equal_approx(deck.get_shader_parameter("rain"),storm.x))
		var deposits = deck.get_shader_parameter("deposits")
		if zone==2: assert(deposits.x>.03)
		if zone==3: assert(storm.x==0 and deposits.x>0)
		if zone==4: assert(deposits.z>.03)
		if zone==5: assert(deposits.y>.03 and deposits.z>0)
		var traffic = current_scene.find_child("LocalTraffic",true,false)
		var flyover = deck.get_shader_parameter("flyover")
		for lane in 3:
			assert(is_equal_approx(flyover[lane],traffic.get_child(lane).global_position.x))
		if zone == 2:
			var count = deck.get_shader_parameter("source_count")
			assert(count > 0 and count <= 14)
			var reflection = deck.get_shader_parameter("board")
			var board = current_scene.find_child("EnergyBoard",true,false)
			assert(Vector2(reflection.x,reflection.y).is_equal_approx(Vector2(board.position.x,board.position.y)))
			assert(reflection.z > 0 and reflection.w > 0)
		assert([sky.x,sky.y,storm.x,sky.z,storm.z,storm.y][zone] > .8)
		if zone == 0: scrap_mesh = debris.mesh
		if zone in [2,4,5]:
			assert(debris.mesh != scrap_mesh)
			assert(debris.material_override.get_shader_parameter("finish_layer") == (10.0 if zone == 5 else 13.0))
		assert(near_layer.visible == (zone in [1,2,4,5]))
		if near_layer.visible:
			assert(near_layer.position.z > 0 and distant.position.z < 0)
			assert(near_layer.material_override.get_shader_parameter("storm") == storm)
			assert(is_equal_approx(near_layer.material_override.get_shader_parameter("wind"),1.5*material.get_shader_parameter("wind")))
		var actor
		match zone:
			0: actor = props.get_node("Steam0")
			2: actor = props.find_children("Firefly*","Node3D",false,false).filter(func(n): return n.visible)[0]
			3: actor = current_scene.find_child("LocalTraffic",true,false).get_child(0).get_child(0).get_child(0)
			4: actor = props.get_node("Tumbleweed1")
			5: actor = props.get_node("WindDebris0")
		if actor:
			assert(actor.visible)
			var pose = actor.global_transform
			# Visual actors move in _Process. Several physics ticks can share a render.
			await process_frame
			await process_frame
			assert(actor.global_transform != pose)
		if near_layer.visible and DisplayServer.get_name() != "headless":
			paused = true
			near_layer.visible = false
			await capture("distant-"+conditions[zone])
			near_layer.visible = true
			if zone == 2:
				deck.set_shader_parameter("rain",0.0)
				await capture("dry-metal")
				deck.set_shader_parameter("rain",storm.x)
		await capture("weather-"+conditions[zone])
		paused = false
	# Drop onto a wet stretch away from the pack at the center of the tile.
	var wet = tiles[8]
	rider.ResetTransientState()
	rider.position = wet.position + Vector2(265,wet.GetGroundYAt(265)-95)
	rider.velocity = Vector2.ZERO
	await frames(8)
	var high = deck.get_shader_parameter("board")
	assert(not rider.is_on_floor() and deck.get_shader_parameter("rain") > .99)
	await capture("wet-air")
	await frames(32)
	var low = deck.get_shader_parameter("board")
	assert(rider.is_on_floor() and high.y-low.y > 60)
	if DisplayServer.get_name() != "headless":
		paused = true
		deck.set_shader_parameter("board",Vector4.ZERO)
		await capture("wet-no-board")
		deck.set_shader_parameter("board",low)
		await capture("wet-board")
		paused = false
	# Verify the same lights that illuminate the rider reach the wet material.
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	options.SetVisualOptions(false)
	# Let the landing follow-through finish before measuring the blast.
	await frames(20)
	var lights = current_scene.find_child("CombatLighting",true,false).get_children()
	var blast = preload("res://scenes/effects/ExplosionEffect.tscn").instantiate()
	var torso = current_scene.find_child("Rider",true,false).get_node("Torso")
	var rest = torso.position.x
	var anchor = rider.position
	blast.position = rider.position+Vector2(58,-16)
	current_scene.add_child(blast)
	await frames(5)
	assert(torso.position.x < rest-1 and rider.position.distance_to(anchor)<.1,str([rest,torso.position.x,anchor,rider.position]))
	if DisplayServer.get_name()!="headless":
		var vapor = current_scene.find_child("SmokeGeometry",true,false).mesh.surface_get_arrays(0)
		var steam = 0
		for c in vapor[Mesh.ARRAY_COLOR]:
			if c.g>.9 and c.b>.9: steam+=1
		assert(steam==18,str(steam))
	var active = lights.filter(func(light): return light.visible)
	var used = deck.get_shader_parameter("source_count")
	assert(active.size()>0 and used>active.size() and used<=14)
	var lamps = deck.get_shader_parameter("sources")
	var colors = deck.get_shader_parameter("radiance")
	for i in active.size():
		var light = active[i]
		var j = used-active.size()+i
		var pos = lamps[j]
		assert(Vector3(pos.x,pos.y,pos.z).is_equal_approx(light.position))
		assert(is_equal_approx(colors[j].w,light.light_energy) and is_equal_approx(pos.w,light.omni_range))
		var tint = light.light_color.srgb_to_linear()
		assert(Vector3(colors[j].x,colors[j].y,colors[j].z).is_equal_approx(Vector3(tint.r,tint.g,tint.b)))
	if DisplayServer.get_name() != "headless":
		paused = true
		deck.set_shader_parameter("source_count",used-active.size())
		await capture("wet-no-blast-reflection")
		deck.set_shader_parameter("source_count",used)
		await capture("wet-blast")
		paused = false
		await frames(18)
		assert(absf(torso.position.x-rest)<.3,str([rest,torso.position.x]))
		await capture("wet-steam")
	options.SetVisualOptions(true)
	await frames(2)
	assert(deck.get_shader_parameter("source_count")==used-active.size())
	options.SetVisualOptions(false)
	# The seeded gallery has a 26-second interval. Sample four fronts on one tile.
	if DisplayServer.get_name() == "headless":
		var tile = tiles[8]
		rider.ResetTransientState()
		rider.position = tile.position + Vector2(170,140)
		rider.velocity = Vector2.ZERO
		await frames(8)
		var last = material.get_shader_parameter("storm").x
		assert(last > .99)
		var sun = current_scene.find_child("PlanetSun",true,false)
		var sky = current_scene.find_child("Horizon",true,false).material_override
		var clouds = current_scene.find_child("CloudBank",true,false).material_override
		var start = sun.basis.z
		var night = sky.get_shader_parameter("night")
		var brightest = night
		var darkest = night
		for step in 104:
			await frames(60)
			var darkness = sky.get_shader_parameter("night")
			assert(absf(darkness-night)<.07 and darkness==clouds.get_shader_parameter("night"))
			assert(is_equal_approx(clouds.get_shader_parameter("sun_slope"),sun.basis.z.x/sun.basis.z.y))
			night = darkness
			brightest = minf(brightest,night)
			darkest = maxf(darkest,night)
			if step==47: assert(start.distance_to(sun.basis.z)>.1)
			if step==95: assert(start.distance_to(sun.basis.z)<.001 and brightest<.01 and darkest>.99)
			var rain = material.get_shader_parameter("storm").x
			assert(abs(rain-last) < .32)
			if step in [27,53,79]: assert(rain == 0)
			last = rain
		assert(last > .99)
		rider.process_mode = Node.PROCESS_MODE_DISABLED
		var held = sun.basis
		await frames(20)
		assert(held.is_equal_approx(sun.basis))
		print("96-second daylight and 104-second weather cycles passed")
	await check_daylight(fixtures)
	await check_traffic(fixtures)
	fixtures.queue_free()
	await finish("WEATHER SMOKE PASSED")
