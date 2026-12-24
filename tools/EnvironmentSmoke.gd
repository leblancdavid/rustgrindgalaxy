extends "res://tools/MissionSmoke.gd"

func check_machine(kind, options):
	var ridge = current_scene.find_child("NearRidge",true,false)
	var camera = root.get_camera_3d()
	var target = camera.global_position.x
	var machines = ridge.get_children().filter(func(n): return n.get_meta("mechanism","") == kind)
	assert(not machines.is_empty())
	machines.sort_custom(func(a,b): return abs(a.global_position.x-target) < abs(b.global_position.x-target))
	var machine = machines[0]
	assert(abs(machine.global_position.x-target) < 600)
	var pivot = machine.position
	var scale = machine.scale
	var angle = machine.rotation.z
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = scale.x*124
	lens.near = 484
	var offset = Vector3(-26,-29,0) if kind == "Hoist" else Vector3(0,-14,0)
	ridge.add_child(lens)
	lens.position = pivot + offset*scale.x + Vector3.BACK*500
	lens.current = true
	var layers = current_scene.find_children("*","CanvasLayer",true,false).filter(func(n): return n.visible)
	for layer in layers: layer.visible = false
	assert(machine.has_node("VistaLights"))
	await capture(kind+"-rest")
	await frames(56)
	await capture(kind+"-move")
	for layer in layers: layer.visible = true
	assert(not is_equal_approx(machine.rotation.z,angle))
	assert(machine.position == pivot and machine.scale.is_equal_approx(scale))
	var foliage = ridge.get_children().filter(func(n): return n is MultiMeshInstance3D and n.multimesh.use_custom_data)[0]
	assert(foliage.material_override.get_shader_parameter("breeze").y > 0)
	options.SetVisualOptions(true)
	await frames(3)
	angle = machine.rotation.z
	await frames(6)
	assert(is_equal_approx(machine.rotation.z,angle))
	assert(foliage.material_override.get_shader_parameter("breeze") == Vector2.ZERO)
	options.SetVisualOptions(false)
	camera.current = true
	lens.queue_free()

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	var board = current_scene.find_child("EnergyBoard",true,false) as MeshInstance3D
	assert(board != null and board.mesh is ArrayMesh)
	var bounds = board.mesh.get_aabb().size
	assert(bounds.x > bounds.z and bounds.z > bounds.y and bounds.y > 0)
	assert(board.get_node("BoardLight").light_energy > 0)
	var clock = board.material_override.get_shader_parameter("clock")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	assert(tiles.size() == 40)
	assert(current_scene.find_child("StairAscent",true,false) != null)
	assert(current_scene.find_child("StairDescent",true,false) != null)
	var rig = current_scene.find_child("MissionLighting",true,false)
	var lights = rig.find_children("*","OmniLight3D",false,false)
	assert(lights.size() == 8)
	var sun = rig.get_node("PlanetSun")
	var rim = rig.get_node("HorizonLight")
	var veil = current_scene.find_child("Weather",true,false).material_override
	var sun_angle = sun.rotation
	var worlds = current_scene.find_children("Limb","MeshInstance3D",true,false).map(
		func(n): return n.get_parent())
	assert(worlds.any(func(n): return n.has_node("Rings")))
	assert(worlds.any(func(n): return not n.has_node("Rings")))
	for planet in worlds:
		assert(planet.material_override.get_shader_parameter("sun_dir").is_equal_approx(sun.basis.z))
		if not planet.has_node("Rings"):
			assert(planet.material_override.get_shader_parameter("craters").size() == 16)
	var energies = []
	var sites = {}
	for glass in rig.get_parent().get_children():
		if not glass.has_meta("fixture"): continue
		var kind = glass.get_meta("fixture")
		assert(glass.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
		if not sites.has(kind): sites[kind] = glass
	assert(sites.size() == 6)
	assert(current_scene.find_child("CrystalTips",true,false).multimesh.instance_count >= 3)
	assert(current_scene.find_child("BloomPetals",true,false).multimesh.instance_count >= 21)
	var traffic = current_scene.find_child("LocalTraffic",true,false)
	var vista = current_scene.find_child("MiddleDistance",true,false).find_child("VistaLights",true,false)
	var shuttles = {0:"CargoTug",1:"StationFerry",9:"CitySkimmer"}
	var moving = {0:"Hoist",1:"DockRing",3:"Turbine"}
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	for layer in ["MiddleDistance","HighCrossings","NearRidge","ForegroundFringe","LocalTraffic","CatwalkColumns","FoundationRelief","PlatformLip","BayFrames"]:
		assert(current_scene.find_child(layer,true,false) != null)
	var props = current_scene.find_child("DeckEdgeProps",true,false).multimesh
	assert(props.instance_count > 0)
	# The headless renderer doesn't retain per-instance transforms.
	if DisplayServer.get_name() != "headless":
		var front := false
		var rear := false
		for i in props.instance_count:
			var z = props.get_instance_transform(i).origin.z
			front = front or z > 12
			rear = rear or z < -12
		assert(front and rear)
	for zone in 10:
		for offset in range(4):
			var tile = tiles[zone*4+offset]
			rider.ResetTransientState()
			rider.position = tile.position + Vector2(570, tile.GetGroundYAt(570)-20)
			rider.velocity = Vector2.ZERO
			await frames(12)
			assert(board.material_override.get_shader_parameter("clock") > clock)
			clock = board.material_override.get_shader_parameter("clock")
			assert(current_scene.SegmentIndex == zone*4+offset)
			assert(sun.shadow_enabled and sun.rotation == sun_angle)
			assert(rim.light_energy > 0 and not rim.shadow_enabled)
			var depth = veil.get_shader_parameter("depth_light")
			assert(depth == Vector2(float(zone == 6),float(zone == 7)))
			assert(lights.any(func(l): return l.visible and l.light_energy > 0 and not l.shadow_enabled))
			if offset == 0: energies.append(sun.light_energy)
			if offset == 0 and zone in shuttles:
				var craft = traffic.get_child(0).get_child(0)
				assert(craft.name == shuttles[zone])
				assert(craft.get_node("Fuselage").multimesh.instance_count >= 4)
				assert(craft.get_node("VistaLights").material_override == vista.material_override)
				assert(vista.material_override.get_shader_parameter("power") > 0)
				if DisplayServer.get_name() != "headless":
					paused = true
					var power = vista.material_override.get_shader_parameter("power")
					vista.material_override.set_shader_parameter("power",0.0)
					await capture("skyline-off-%02d" % zone)
					vista.material_override.set_shader_parameter("power",power)
					await capture("skyline-on-%02d" % zone)
			if offset == 0 and zone in [0,7] and DisplayServer.get_name() != "headless":
				paused = true
				for light in lights: light.light_cull_mask = 0
				await capture("ambient-%02d" % zone)
				for light in lights: light.light_cull_mask = 0xfffff
			await capture("environment-%02d-%d" % [zone,offset])
			paused = false
			if zone == 0 and offset == 0 and DisplayServer.get_name() != "headless":
				for frame in [18,36]:
					await frames(18)
					await capture("vapor-%02d" % frame)
			if offset == 0 and zone in moving:
				await check_machine(moving[zone],options)
			if zone == 6 and offset == 0 and DisplayServer.get_name() != "headless":
				var ridge = current_scene.find_child("NearRidge",true,false)
				var leaves = ridge.get_children().filter(func(n): return n is MultiMeshInstance3D and n.multimesh.use_custom_data)
				var foliage = leaves[0].material_override
				var breeze = foliage.get_shader_parameter("breeze")
				paused = true
				foliage.set_shader_parameter("breeze",Vector2.ZERO)
				await capture("kelp-still")
				foliage.set_shader_parameter("breeze",breeze)
				await capture("kelp-current")
				paused = false
	assert(energies[4] > energies[7]) # Desert versus caves on the same planet.
	if DisplayServer.get_name() != "headless":
		var framing = {
			"Streetlamp":[148,Vector3(-12,-35,0)], "Beacon":[64,Vector3.DOWN*4],
			"DeckStrip":[60,Vector3.ZERO], "Crystal":[84,Vector3(9,6,0)],
			"Bloom":[110,Vector3(12,5,0)], "Lantern":[96,Vector3.DOWN*9]
		}
		for kind in sites:
			var lamp = sites[kind]
			rider.ResetTransientState()
			rider.position = Vector2(lamp.position.x-112,-lamp.position.y-25)
			rider.velocity = Vector2.ZERO
			await frames(12)
			await inspect_actor(lamp,"fixture-"+kind,framing[kind][0],framing[kind][1])
	for direction in ["StairDescent","StairAscent"]:
		var index = current_scene.find_child(direction,true,false).get_meta("tile_index")
		var tile = tiles[index]
		rider.ResetTransientState()
		rider.position = tile.position + Vector2(350,tile.GetGroundYAt(350)-20)
		rider.velocity = Vector2.ZERO
		await frames(18)
		Input.action_press("ui_right")
		var air = 0
		for tick in 360:
			await physics_frame
			if not rider.is_on_floor(): air += 1
			if rider.position.x > tile.position.x+900: break
		Input.action_release("ui_right")
		print("Slope ",index," end X ",rider.position.x-tile.position.x," airborne frames ",air)
		assert(rider.position.x > tile.position.x+900 and air == 0)
	fixtures.queue_free()
	await finish("ENVIRONMENT SMOKE PASSED")
