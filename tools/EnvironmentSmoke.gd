extends "res://tools/MissionSmoke.gd"

func check_landscape(tiles):
	# The six natural biomes each have four adjoining samples, including
	# connectors between regions with different fracture sizes.
	for i in range(8,32):
		var tile = tiles[i]
		var bed = rock_bed(tile)
		var box = bed.get_aabb()
		assert(box.position.x < 0 and box.end.x > 1280 and box.size.y > 1400)
		if DisplayServer.get_name() == "headless": continue
		var vertices = bed.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
		for x in [0,1280]:
			var height = tile.GetGroundYAt(x)
			assert(vertices.has(Vector3(x,-height-1,19)))
			if x == 0 and i > 8:
				var previous = tiles[i-1]
				assert(is_equal_approx(tile.position.y+height,previous.position.y+previous.GetGroundYAt(1280)))
	var columns = current_scene.find_child("CatwalkColumns",true,false)
	var boulders = current_scene.find_children("Boulders","MultiMeshInstance3D",true,false)
	assert(columns.multimesh.instance_count > 100 and not boulders.is_empty())
	var join = current_scene.find_child("RockJoin",true,false)
	assert(join != null and join.multimesh.mesh == boulders[0].multimesh.mesh)
	assert(boulders[0].multimesh.mesh is ArrayMesh)
	for group in boulders:
		assert(group.multimesh.mesh == boulders[0].multimesh.mesh)
		assert(group.cast_shadow == group.get_parent().cast_shadow)
	for name in ["CatwalkColumns","DeckHardware","DeckDressing","CrystalTips","BloomPetals"]:
		assert(current_scene.find_child(name,true,false).cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_ON)
	for name in ["Grove","Fringe","DistantScenery"]:
		assert(current_scene.find_child(name,true,false).cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
	for name in ["CactusStems","EvergreenSprigs","SpongeTubes","Branches","MushroomCaps","Vessels","KelpBlades"]:
		var batches = current_scene.find_children(name,"MultiMeshInstance3D",true,false)
		assert(batches.size() > 1 and batches[0].multimesh.mesh is ArrayMesh, "Missing shared mesh: " + name)
		for group in batches:
			assert(group.multimesh.mesh == batches[0].multimesh.mesh)
			if name in ["EvergreenSprigs","KelpBlades"]: assert(group.multimesh.use_custom_data)
	if DisplayServer.get_name() == "headless": return
	var casting = columns.multimesh.mesh
	assert(casting is ArrayMesh and casting.get_aabb().size.is_equal_approx(Vector3.ONE))
	assert(casting == current_scene.find_child("DeckHardware",true,false).multimesh.mesh)
	var vessel = current_scene.find_child("Vessels",true,false).multimesh.mesh
	for shape in [casting,vessel]:
		var arrays = shape.surface_get_arrays(0)
		var tags = arrays[Mesh.ARRAY_TEX_UV2]
		assert(tags != null and tags.size() == arrays[Mesh.ARRAY_VERTEX].size())
		var expected = Vector2(2,0) if shape == casting else Vector2(2,1)
		for tag in tags: assert(tag.is_equal_approx(expected))
	var finishes = {}
	for i in columns.multimesh.instance_count:
		finishes[roundi(columns.multimesh.get_instance_color(i).a*255)] = true
	for layer in [0,2,3,6,28]: # Alloy, painted panels, grates, copper lines and bulkheads.
		assert(finishes.has(layer))
	var sizes = {}
	var angles = {}
	for group in boulders:
		for i in group.multimesh.instance_count:
			var pose = group.multimesh.get_instance_transform(i)
			assert(pose.is_finite())
			sizes[roundi(pose.basis.x.length())] = true
			angles[roundi(pose.basis.x.normalized().z*10)] = true
	assert(sizes.size() >= 12 and angles.size() >= 10)
	var surfaces = {"Crowns":[20],"Boulders":[21],"BloomPetals":[25],"MushroomCaps":[26],
		"SpongeTubes":[27,35],"Leaves":[33],"CrystalTips":[34]}
	for name in surfaces:
		var missing = surfaces[name].duplicate()
		for node in current_scene.find_children(name,"MultiMeshInstance3D",true,false):
			for i in node.multimesh.instance_count:
				missing.erase(roundi(node.multimesh.get_instance_color(i).a*255))
				if missing.is_empty(): break
			if missing.is_empty(): break
		assert(missing.is_empty(), "Missing finishes on %s: %s" % [name,missing])
	check_parallax(root.get_camera_3d())

func check_parallax(camera):
	var view = camera.get_parent()
	check_layer_depth(view)
	# The steepest yaw and largest ring rarely coincide in one random sky.
	# Rotate the farthest corner of the 303 x 152 foothill through every yaw.
	var skyline = view.get_node("FarSkyline")
	var peak_bounds = skyline.get_node("DistantPeaks").multimesh.mesh.get_aabb()
	var extent = peak_bounds.position.abs().max(peak_bounds.end.abs())
	var far_peak = skyline.position.z - 380 - Vector2(303*extent.x,152*extent.z).length()
	var orbit = view.get_node("Orbit")
	var ring_radius = 93*orbit.find_child("Rings",true,false).mesh.size.x*.5
	assert(orbit.position.z + ring_radius < far_peak, "Ring can overlap a rotated foothill")
	assert(orbit.position.z - ring_radius > view.get_node("Horizon").position.z, "Ring can clip the horizon")
	# The widest arena view is 448 px tall. Both corners must still see sky.
	var half_view = Vector3(224.0*root.size.x/root.size.y,224,0)
	for name in ["CloudBank","Horizon"]:
		var layer = view.get_node(name)
		var sky_bounds = camera.global_transform.affine_inverse()*layer.global_transform*layer.get_aabb()
		assert(-sky_bounds.position.z < camera.far)
		assert(sky_bounds.position.x < -half_view.x and sky_bounds.end.x > half_view.x)
		assert(sky_bounds.position.y < -half_view.y and sky_bounds.end.y > half_view.y)
	# On a fast fall the foreground can be 20 px above rider center. Allow
	# for the width of a spinning board and the pitch of the riding camera.
	var fringe = view.get_node("ForegroundFringe")
	var front = 0.0
	for part in view.find_children("*","MultiMeshInstance3D",true,false):
		# The fixed decoration is attached directly to the view, with
		# child batches for rocks, leaves and other specialized shapes.
		var parent = part.get_parent()
		if parent == view or (parent is MultiMeshInstance3D and parent.get_parent() == view):
			front = maxf(front,(part.global_transform*part.get_aabb()).end.z)
	var weather = view.get_node("ForegroundWeather").position.z
	var highest = -INF
	for part in fringe.find_children("*","MultiMeshInstance3D",true,false):
		var world = part.global_transform*part.get_aabb()
		assert(world.position.z > front and world.end.z < weather, "Fringe crosses a fixed prop or weather layer: %s" % part.name)
		var batch = part.multimesh
		var bounds = batch.mesh.get_aabb()
		var layer = fringe.global_transform.affine_inverse()*part.global_transform
		for i in batch.instance_count:
			var pose = layer*batch.get_instance_transform(i)
			for k in 8:
				highest = maxf(highest,camera.basis.y.dot(pose*bounds.get_endpoint(k)))
	assert(is_finite(highest) and highest < -60, "Foreground intrudes into the riding lane: %s" % highest)

func check_camera_travel(tile, rider, options):
	# Stop the controller on a flat stretch. Keep the real camera, its
	# smoothing and the scenery running through a pan, rise and reversal.
	# Remove combatants from this last comparison so attacks can't obscure
	# the fixed landmarks used to line up the first and last frames.
	call_group("mobs","queue_free")
	call_group("hostile_bullets","queue_free")
	await process_frame
	var camera = root.get_camera_3d()
	var view = camera.get_parent()
	var speeds = {"ForegroundFringe":1.16,"NearRidge":.79,"MiddleDistance":.56,
		"HighCrossings":.38,"FarSkyline":.22,"Orbit":.047}
	# The controller origin is at the feet. Keep the helmet clear of the
	# overhead rail while the disabled controller is on the lower deck.
	var origin = tile.position+Vector2(480,tile.LeftGroundY)
	var bank = view.get_node("CloudBank").material_override
	var horizon = view.get_node("Horizon").material_override
	rider.process_mode = Node.PROCESS_MODE_DISABLED
	rider.velocity = Vector2.ZERO
	for reduced in [false,true]:
		options.SetVisualOptions(reduced)
		var baseline = {}
		var start
		var wind
		var traffic = view.get_node("LocalTraffic").get_child(1)
		var group_x
		for step in 4:
			rider.position = origin+[Vector2.ZERO,Vector2(155,0),Vector2(155,-100),Vector2.ZERO][step]
			await frames(43)
			var inv = camera.global_transform.affine_inverse()
			if step == 0:
				start = camera.position
				wind = bank.get_shader_parameter("wind")
				group_x = traffic.position.x
			var pan = bank.get_shader_parameter("pan")
			assert(pan == horizon.get_shader_parameter("pan"))
			assert(abs(pan.x*400-camera.position.x) < .01)
			check_backdrop_height(camera)
			assert(view.get_node("ForegroundFringe").visible != reduced)
			var dx = camera.position.x-start.x
			assert(abs(dx-(155 if step in [1,2] else 0)) < 1)
			if step == 2: assert(camera.position.y-start.y > 30)
			if reduced:
				assert(is_zero_approx(pan.y))
				assert(wind == bank.get_shader_parameter("wind"))
				assert(abs(wrapf(traffic.position.x-group_x+.67*dx,-685,685)) < .01)
			for label in speeds:
				var p = inv*view.get_node(label).global_position
				if step == 0: baseline[label] = p
				var change = baseline[label]-p
				assert(abs(change.x-dx*speeds[label]) < .01, label)
				var distant = label in ["FarSkyline","Orbit"]
				if distant:
					assert(absf(p.y-pan.y*400*speeds[label]) < .01, label)
				if distant and step == 2 and not reduced:
					assert(change.y > 0 and change.y < 1.1, label)
				else:
					assert(absf(change.y) < .01, label)
			if not reduced: await capture("parallax-%d" % step)
	options.SetVisualOptions(false)

func check_cave_roof(landmark, camera):
	# The primary crystals start at the center of their broad end. Test
	# against individual stones: a batch's bounds can span empty sky.
	var shards = landmark.multimesh
	var roof = landmark.get_node("Boulders").multimesh
	var roots = 0
	for i in shards.instance_count:
		var pose = shards.get_instance_transform(i)
		if pose.basis.x.length() < 22: continue # Narrow offshoots grow from a crystal.
		var foot = pose * (Vector3.DOWN*.5)
		var anchored = false
		for j in roof.instance_count:
			var stone = roof.get_instance_transform(j)
			if not roof.mesh.get_aabb().has_point(stone.affine_inverse()*foot): continue
			# Even at arena zoom the stone must run out of the top of the frame.
			if camera.basis.y.dot(stone * (Vector3.UP*.32)) > 224:
				anchored = true
				break
		assert(anchored, "Detached ceiling crystal at %s" % foot)
		roots += 1
	assert(roots > 0)

func capture_detail(tile, zone):
	# Both lenses keep the riding camera's pitch. Clip the passing ledges
	# for a pier, or look past the entire deck and weather for a grove.
	var camera = root.get_camera_3d()
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.rotation = camera.rotation
	var grove = zone >= 2 and zone <= 7
	if grove:
		var ridge = camera.get_parent().get_node("NearRidge")
		var x = tile.position.x + [1067,1067,640,1068,1067,214][zone-2]
		lens.size = 208
		lens.near = 560
		lens.position = ridge.position+Vector3(x*.79,-29,0)+lens.basis.z*568
	else:
		var x = 960.0 if zone == 9 else 1280.0*2.5/6
		var center = tile.position+Vector2(x,tile.GetGroundYAt(x)+103)
		lens.size = 194
		lens.near = 441
		lens.position = Vector3(center.x,-center.y,0)+lens.basis.z*500
	current_scene.add_child(lens)
	lens.current = true
	current_scene.get_node("Hud").hide()
	paused = true
	await capture(("grove-%02d" if grove else "pier-%02d") % zone)
	if not grove:
		# Look over the same pier at the working district behind it.
		var views = {0:Vector2(254,-12),1:Vector2(634,-22),8:Vector2(1468,18),9:Vector2(1067,-29)}
		var point = views[zone]
		var ridge = camera.get_parent().get_node("NearRidge")
		lens.size = 211
		lens.near = 560
		lens.position = ridge.position+Vector3((tile.position.x+point.x)*.79,point.y,0)+lens.basis.z*568
		await capture("works-%02d" % zone)
	if zone == 6:
		# The taller kelp on the next shelf is hidden by the deck at ride height.
		var ridge = camera.get_parent().get_node("NearRidge")
		var leaves = ridge.get_children().filter(func(n): return n is MultiMeshInstance3D and n.multimesh.use_custom_data)
		var foliage = leaves[0].material_override
		var breeze = foliage.get_shader_parameter("breeze")
		assert(breeze.y > 0)
		lens.size = 96
		lens.position = ridge.position+Vector3(tile.position.x*.79+268,-37,0)+lens.basis.z*568
		foliage.set_shader_parameter("breeze",Vector2.ZERO)
		await capture("kelp-still")
		# Sample a fixed moment of the wave, away from its zero crossing.
		foliage.set_shader_parameter("breeze",Vector2(3.6,breeze.y))
		await capture("kelp-current")
		foliage.set_shader_parameter("breeze",breeze)
	paused = false
	current_scene.get_node("Hud").show()
	camera.current = true
	lens.queue_free()

func check_traffic(traffic, zone, options):
	var camera = root.get_camera_3d()
	var groups = traffic.get_children()
	if DisplayServer.get_name() != "headless":
		# The three groups can cross at the same X. Check every part of a
		# convoy, including its engines and the last fish's moving tail.
		var back = INF
		for lane in groups:
			var far_z = INF
			var near_z = -INF
			for part in lane.find_children("*","GeometryInstance3D",true,false):
				var bounds = part.global_transform*part.get_aabb()
				far_z = minf(far_z,bounds.position.z)
				near_z = maxf(near_z,bounds.end.z)
			assert(far_z < near_z and near_z < back, "Intersecting traffic lanes in zone %d" % zone)
			back = far_z
	groups.sort_custom(func(a,b): return abs(a.position.x) < abs(b.position.x))
	var group = groups[0]
	var count = group.get_child_count()
	var actor = group.get_child(count >> 1)
	if count > 1:
		assert(count == (9 if zone == 6 else 5))
		var joint = actor.get_child(0)
		assert(joint.mesh is ArrayMesh and joint.mesh == group.get_child(0).get_child(0).mesh)
		assert(joint.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
		assert(not is_equal_approx(actor.basis.x.length(),group.get_child(0).basis.x.length()))
		options.SetVisualOptions(true)
		await frames(3)
		var pose = joint.transform
		var body = actor.transform
		await frames(4)
		assert(joint.transform == pose and actor.transform == body)
		options.SetVisualOptions(false)
		await frames(4)
		# A bird can hold its wings level during the glide between flaps.
		if zone == 2 and joint.transform == pose: await frames(78)
		assert(joint.transform != pose and actor.transform != body)
	if DisplayServer.get_name() == "headless": return
	# Frame the actual group behind the track, retaining the more distant scenery.
	paused = true
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = 49 if count == 1 else (82 if count == 9 else 66)
	lens.rotation = camera.rotation
	lens.near = 486
	current_scene.add_child(lens)
	var center = actor.global_position
	if count > 1: center.y = group.global_position.y
	lens.position = center + lens.basis.z*500
	lens.current = true
	var layers = current_scene.find_children("*","CanvasLayer",true,false).filter(func(n): return n.visible)
	for layer in layers: layer.visible = false
	# A second flock can cross the frame while we photograph the first.
	for other in groups: other.visible = other == group
	await capture("traffic-%02d" % zone)
	for other in groups: other.visible = true
	for layer in layers: layer.visible = true
	camera.current = true
	lens.queue_free()
	paused = false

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
	lens.rotation = camera.rotation
	lens.size = scale.x*124
	lens.near = 460
	var offset = Vector3(-26,-29,0) if kind == "Hoist" else Vector3(0,-14,0)
	ridge.add_child(lens)
	lens.position = pivot + offset*scale.x + lens.basis.z*500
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
	var wake = foliage.material_override.get_shader_parameter("board_wake")
	assert(abs(wake.x-current_scene.get_node("Player").global_position.x) < 10 and wake.w > 0)
	options.SetVisualOptions(true)
	await frames(3)
	angle = machine.rotation.z
	await frames(6)
	assert(is_equal_approx(machine.rotation.z,angle))
	assert(foliage.material_override.get_shader_parameter("breeze") == Vector2.ZERO)
	assert(current_scene.find_child("EnergyBoard",true,false).material_override.get_shader_parameter("clock") == 0.0)
	assert(current_scene.find_child("LampBeam",true,false).material_override.get_shader_parameter("clock") == 0.0)
	for name in ["Weather", "ForegroundWeather"]:
		var layer = current_scene.find_child(name,true,false)
		if layer.visible:
			assert(layer.material_override.get_shader_parameter("clock") == 0.0)
	options.SetVisualOptions(false)
	camera.current = true
	lens.queue_free()

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.CheckScenery())
	assert(fixtures.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	current_scene.get_node("Hud/ModuleBar").mouse_filter = Control.MOUSE_FILTER_IGNORE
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
	check_landscape(tiles)
	assert(current_scene.find_child("StairAscent",true,false) != null)
	assert(current_scene.find_child("StairDescent",true,false) != null)
	var rig = current_scene.find_child("MissionLighting",true,false)
	var lights = rig.find_children("*","OmniLight3D",false,false)
	assert(lights.size() == 8)
	var sun = rig.get_node("PlanetSun")
	var rim = rig.get_node("HorizonLight")
	var veil = current_scene.find_child("Weather",true,false).material_override
	var horizon = current_scene.find_child("Horizon",true,false)
	assert(horizon.position.z < -680)
	assert(horizon.material_override.get_shader_parameter("nebula_map").get_width() == 1536)
	var deck_material = current_scene.find_child("PlatformLip",true,false).material_override
	assert(deck_material.get_shader_parameter("finish_layer") == 3.0)
	for uniform in ["pigments","relief_map"]:
		var library = deck_material.get_shader_parameter(uniform)
		assert(library is Texture2DArray and library.get_layers() == 36)
		assert(library.get_width() == 256 and library.get_height() == 256 and library.has_mipmaps())
		assert(library.get_format() == Image.FORMAT_RGBA8)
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
	var leaf = current_scene.find_child("BloomPetals",true,false).multimesh.mesh
	var crystal = current_scene.find_child("CrystalTips",true,false).multimesh.mesh
	assert(leaf is ArrayMesh and crystal is ArrayMesh and leaf != crystal)
	assert(current_scene.find_children("Leaves","MultiMeshInstance3D",true,false).any(
		func(n): return n.multimesh.mesh == leaf and n.multimesh.use_custom_data))
	assert(current_scene.find_child("Shards",true,false).multimesh.mesh == crystal)
	var traffic = current_scene.find_child("LocalTraffic",true,false)
	var skyline = current_scene.find_child("MiddleDistance",true,false).get_children().filter(func(n): return n.has_meta("biome"))
	assert(skyline.size() == tiles.size())
	for i in skyline.size():
		assert(skyline[i].get_meta("biome") == tiles[i].Zone)
		assert(skyline[i].multimesh.instance_count >= 20)
		if tiles[i].Zone in [1,8] and DisplayServer.get_name() != "headless":
			var layer = 30 if tiles[i].Zone == 1 else 31 # Solar cells or carved frieze.
			var landmark = skyline[i].multimesh
			assert(range(landmark.instance_count).any(func(j):
				return roundi(landmark.get_instance_color(j).a*255) == layer))
		if tiles[i].Zone == 7 and DisplayServer.get_name() != "headless":
			assert(skyline[i].multimesh.mesh == crystal)
			check_cave_roof(skyline[i],root.get_camera_3d())
	if DisplayServer.get_name() != "headless":
		# Both the arch and the cacti move with MiddleDistance. A passing
		# rock between the thorns and a stem can leave the thorns in midair.
		var front = -INF
		for arch in skyline.filter(func(n): return n.get_meta("biome") == 4):
			var stones = arch.get_node("Boulders")
			front = maxf(front,(stones.global_transform*stones.get_aabb()).end.z)
		var cacti = current_scene.find_child("MiddleDistance",true,false).find_children("CactusStems","MultiMeshInstance3D",true,false)
		assert(is_finite(front) and not cacti.is_empty())
		for plant in cacti:
			assert((plant.global_transform*plant.get_aabb()).position.z > front)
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
			assert(is_equal_approx(horizon.material_override.get_shader_parameter("open_sky"),float(zone not in [6,7])))
			assert(lights.any(func(l): return l.visible and l.light_energy > 0 and not l.shadow_enabled))
			if offset == 0: energies.append(sun.light_energy)
			if offset == 0 and zone in shuttles:
				var craft = traffic.get_child(0).get_child(0)
				assert(craft.name == shuttles[zone])
				assert(craft.get_child_count() == 2)
				var frame = craft.get_node("Fuselage").multimesh
				assert(frame.instance_count >= 20)
				if DisplayServer.get_name() != "headless":
					assert(range(frame.instance_count).any(func(j):
						return roundi(frame.get_instance_color(j).a*255) == 29)) # Engine radiator.
				var shells = craft.get_node("Fuselage/Fairings")
				assert(shells.multimesh.instance_count >= 3 and shells.multimesh.mesh is ArrayMesh)
				assert(shells.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
				assert(craft.get_node("VistaLights").multimesh.instance_count >= 4)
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
			# Keep the rider in the same tile as the grove so the slower
			# skyline layers still show the corresponding biome.
			var detail_tile = 1 if zone in [5,7] else 0
			if offset == detail_tile and DisplayServer.get_name() != "headless":
				await capture_detail(tile,zone)
			if zone == 0 and offset == 0 and DisplayServer.get_name() != "headless":
				for frame in [18,36]:
					await frames(18)
					await capture("vapor-%02d" % frame)
			if offset == 0 and zone in moving:
				await check_machine(moving[zone],options)
			if offset == 0 and zone in [0,1,2,6,7,9]:
				await check_traffic(traffic,zone,options)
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
		var camera = root.get_camera_3d()
		var heights = check_backdrop_height(camera)
		for tick in 360:
			await physics_frame
			heights = check_backdrop_height(camera,heights)
			if not rider.is_on_floor(): air += 1
			if rider.position.x > tile.position.x+900: break
		Input.action_release("ui_right")
		print("Slope ",index," end X ",rider.position.x-tile.position.x," airborne frames ",air)
		assert(rider.position.x > tile.position.x+900 and air == 0)
	# Check a cliff foot and a change of rock type at segment boundaries
	# outside the ordinary mid-tile captures.
	current_scene.get_node("Hud").hide()
	for index in [8,28]:
		var tile = tiles[index]
		rider.ResetTransientState()
		rider.position = tile.position+Vector2(-55,tile.GetGroundYAt(0)-4)
		rider.velocity = Vector2.ZERO
		await frames(12)
		assert(rider.is_on_floor())
		await capture("rock-entry" if index == 8 else "rock-join")
	await check_camera_travel(tiles[12],rider,options)
	fixtures.queue_free()
	await finish("ENVIRONMENT SMOKE PASSED")
