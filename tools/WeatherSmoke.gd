extends "res://tools/MissionSmoke.gd"

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	current_scene.get_node("Hud/ModuleBar").mouse_filter = Control.MOUSE_FILTER_IGNORE
	await frames(8)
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
			assert(near_layer.material_override.get_shader_parameter("travel") != material.get_shader_parameter("travel"))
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
	var lights = current_scene.find_child("CombatLighting",true,false).get_children()
	var blast = preload("res://scenes/effects/ExplosionEffect.tscn").instantiate()
	blast.position = rider.position+Vector2(58,-16)
	current_scene.add_child(blast)
	await frames(5)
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
		for step in 104:
			await frames(60)
			var rain = material.get_shader_parameter("storm").x
			assert(abs(rain-last) < .32)
			if step in [27,53,79]: assert(rain == 0)
			last = rain
		assert(last > .99)
		print("Full 104-second weather cycle passed")
	fixtures.queue_free()
	await finish("WEATHER SMOKE PASSED")
