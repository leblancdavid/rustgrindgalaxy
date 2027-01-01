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
		finishes[roundi(columns.multimesh.get_instance_color(i).a*255) & 63] = true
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
				missing.erase(roundi(node.multimesh.get_instance_color(i).a*255) & 63)
				if missing.is_empty(): break
			if missing.is_empty(): break
		assert(missing.is_empty(), "Missing finishes on %s: %s" % [name,missing])
	check_parallax(root.get_camera_3d(),tiles)

func check_parallax(camera,tiles):
	var view = camera.get_parent()
	# The mixed gallery always includes terrain with overhead spans.
	assert(view.get_node("HighCrossings").find_child("Span",true,false) != null)
	check_cables(view.get_node("HighCrossings"))
	check_layer_depth(view)
	# The steepest yaw and largest ring rarely coincide in one random sky.
	# Rotate the farthest corner of the 303 x 152 foothill through every yaw.
	var skyline = view.get_node("FarSkyline")
	var peak_bounds = skyline.get_node("DistantPeaks").multimesh.mesh.get_aabb()
	var extent = peak_bounds.position.abs().max(peak_bounds.end.abs())
	var far_peak = skyline.position.z - skyline.scale.z*(380 + Vector2(303*extent.x,152*extent.z).length())
	var orbit = view.get_node("Orbit")
	var ring_radius = 93*orbit.scale.z*orbit.find_child("Rings",true,false).mesh.size.x*.5
	assert(orbit.position.z + ring_radius < far_peak, "Ring can overlap a rotated foothill")
	assert(orbit.position.z - ring_radius > view.get_node("Horizon").position.z, "Ring can clip the horizon")
	check_panorama(camera)
	# Allow for the width of a spinning board and the camera pitch.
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
		# On a grade compare each corner to the local deck at its own X.
		for i in batch.instance_count:
			var pose = part.global_transform*batch.get_instance_transform(i)
			for k in 8:
				var point = pose*bounds.get_endpoint(k)
				var index = floori(point.x/1280)
				if index < 0 or index >= tiles.size(): continue
				var tile = tiles[index]
				var ground = tile.GetGroundYAt(point.x-tile.position.x)
				if ground == -1: continue
				var deck = Vector3(point.x,-tile.position.y-ground,0)
				var height = camera.basis.y.dot(point-deck)
				assert(height < -32,str(["Foreground intrudes into lane",part.get_path(),point,deck,height]))
				highest = maxf(highest,height)
	assert(is_finite(highest))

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
	var layers = ["ForegroundFringe","NearRidge","MiddleDistance","HighCrossings",
		"FarSkyline","CloudBank","Orbit","Horizon"]
	var index = roundi(tile.position.x/1280)
	# The controller origin is at the feet. Keep the helmet clear of the
	# overhead rail while the disabled controller is on the lower deck.
	var origin = tile.position+Vector2(480,tile.LeftGroundY)
	var bank = view.get_node("CloudBank").material_override
	assert(camera.projection == Camera3D.PROJECTION_PERSPECTIVE)
	assert(absf(2400*tan(deg_to_rad(camera.fov)*.5)-camera.size)<.01)
	rider.process_mode = Node.PROCESS_MODE_DISABLED
	rider.velocity = Vector2.ZERO
	for reduced in [false,true]:
		options.SetVisualOptions(reduced)
		var baseline = {}
		var start
		var wind
		var traffic = view.get_node("LocalTraffic").get_child(1)
		var group_x
		var moves = [Vector2.ZERO,Vector2(155,0),Vector2(155,-100),Vector2.ZERO,Vector2(0,40),Vector2.ZERO]
		for step in moves.size():
			rider.position = origin+moves[step]
			await frames(43)
			if step == 0:
				start = camera.position
				wind = bank.get_shader_parameter("wind")
				group_x = traffic.position.x
			check_backdrop_height(camera)
			assert(view.get_node("ForegroundFringe").visible != reduced)
			var dx = camera.position.x-start.x
			var dy = camera.position.y-start.y
			assert(abs(dx-moves[step].x) < 1)
			if moves[step].y != 0: assert(-signf(moves[step].y)*dy > 30)
			if reduced:
				assert(wind == bank.get_shader_parameter("wind"))
				assert(abs(wrapf(traffic.position.x-group_x,-685,685)) < .01)
			var nearer = Vector2.INF
			for label in layers:
				var layer = view.get_node(label)
				var section = layer.get_node_or_null("Section%d"%index)
				var site = section if section else layer
				# Compare the same physical point on each plane. A camera
				# movement must never translate the scenery itself.
				if step == 0:
					var anchor = site.global_position
					anchor.x = start.x
					baseline[label] = [site.global_transform,anchor,projected(camera,anchor)]
				assert(site.global_transform == baseline[label][0],label)
				var change = baseline[label][2]-projected(camera,baseline[label][1])
				if step == 1:
					assert(change.x>0 and change.x<nearer.x and absf(change.y)<.1,str([label,change]))
					assert(change.x>dx if label=="ForegroundFringe" else change.x<dx)
				elif moves[step].y != 0:
					assert(signf(dy)*change.y>0 and absf(change.y)<nearer.y,str([label,change,nearer]))
					if label == "NearRidge": assert(absf(change.y) > .5*absf(dy))
				elif step > 0: assert(change.length()<.5,str([label,change]))
				nearer = change.abs()
			if not reduced and step < 4: await capture("parallax-%d" % step)
		# Simulate a one-tick boost from rest at 60 Hz. Look-ahead should
		# build gradually and leave enough room to see the next obstacle.
		var peak = 0.0
		rider.velocity = Vector2(450,0)
		for tick in 36:
			var old_x = camera.position.x
			rider.position.x += rider.velocity.x/60
			await physics_frame
			var speed = (camera.position.x-old_x)*60
			if tick == 0: assert(speed > 0 and speed < 225)
			peak = maxf(peak,speed)
		var lead = camera.position.x-rider.position.x
		assert(peak < 600 and peak > 430, str(peak))
		assert(lead < 25 if reduced else lead > 90, str(lead))
		rider.velocity = Vector2.ZERO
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
	var ridge = camera.get_parent().get_node("NearRidge").get_child(roundi(tile.position.x/1280))
	var scale = ridge.global_basis.x.length()
	if grove:
		var x = tile.position.x + [1067,1067,640,1068,1067,214][zone-2]
		lens.size = 208*scale
		lens.near = 560
		lens.position = ridge.global_position+Vector3(x,-29*scale,0)+lens.basis.z*568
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
		lens.size = 211*scale
		lens.near = 560
		lens.position = ridge.global_position+Vector3(tile.position.x+point.x,point.y*scale,0)+lens.basis.z*568
		await capture("works-%02d" % zone)
	if zone == 6:
		# Look below the deck at the kelp on the last shelf.
		var foliage = ridge.find_child("KelpBlades",true,false).material_override
		var breeze = foliage.get_shader_parameter("breeze")
		assert(breeze.y > 0)
		lens.size = 82*scale
		lens.position = ridge.global_position+Vector3(tile.position.x+1180,-77*scale,0)+lens.basis.z*568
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
	check_traffic_lanes(traffic)
	# The near lane carries these six original traffic samples. The
	# regional wildlife in the other lanes is covered by WildlifeSmoke.
	var group = groups[0]
	var count = group.get_child_count()
	var actor = group.get_child(count >> 1)
	if count > 1:
		assert(count == (9 if zone == 6 else 5))
		var joint = actor.get_child(0)
		assert(joint.mesh is ArrayMesh and joint.mesh == group.get_child(0).get_child(0).mesh)
		assert(joint.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
		# The near birds, bats and fish share the regional wildlife materials.
		var coats = groups[1].get_child(0).get_child(0).material_override.get_shader_parameter("coats")
		# AnimalSurface order: wing halves then body, or tail then fish.
		var expected = {2:[2,2,2],6:[6,3],7:[7,7,0]}[zone]
		assert(coats is Texture2DArray and actor.get_child_count()==expected.size())
		for i in expected.size():
			var material = actor.get_child(i).material_override
			assert(material.get_shader_parameter("coats")==coats)
			assert(material.get_shader_parameter("coat_layer")==expected[i])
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
	lens.size = traffic.scale.x*(49 if count == 1 else (82 if count == 9 else 66))
	lens.rotation = camera.rotation
	lens.near = 500-14*traffic.scale.x
	lens.far = camera.far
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
	if count == 1:
		# A correctly mounted exhaust can still disappear behind the distant
		# cloud bank. Compare the plume with the same patch of sky unlit.
		var lights = actor.get_node("VistaLights")
		var batch = lights.multimesh
		var jet = range(batch.instance_count).filter(func(i): return batch.get_instance_color(i).a > .75)
		assert(jet.size()==1)
		var point = lights.to_global(batch.get_instance_transform(jet[0]).origin)
		var pixel = Vector2i(root.get_final_transform()*lens.unproject_position(point))
		var lit = root.get_texture().get_image().get_pixelv(pixel)
		lights.hide()
		await RenderingServer.frame_post_draw
		var sky = root.get_texture().get_image().get_pixelv(pixel)
		assert(lit.b > sky.b+.1, "Exhaust obscured on "+str(actor.name))
		lights.show()
	for other in groups: other.visible = true
	for layer in layers: layer.visible = true
	camera.current = true
	lens.queue_free()
	paused = false

func check_machine(kind, options):
	var ridge = current_scene.find_child("NearRidge",true,false)
	var camera = root.get_camera_3d()
	var target = camera.global_position.x
	var machines = ridge.find_children("*","Node3D",true,false).filter(func(n): return n.get_meta("mechanism","") == kind)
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
	lens.size = machine.global_basis.x.length()*124
	lens.near = 460*ridge.scale.x
	var offset = Vector3(-26,-29,0) if kind == "Hoist" else Vector3(0,-14,0)
	machine.get_parent().add_child(lens)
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
	var foliage = ridge.find_children("*","MultiMeshInstance3D",true,false).filter(func(n): return n.multimesh.use_custom_data)[0]
	var lines = camera.get_parent().get_node("HighCrossings").find_children("Span","MultiMeshInstance3D",true,false)
	for span in lines:
		if span.multimesh.use_custom_data: assert(span.material_override==foliage.material_override)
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
	assert(current_scene.find_child("AshPlume",true,false).material_override.get_shader_parameter("clock") == 0.0)
	for name in ["Weather", "ForegroundWeather"]:
		var layer = current_scene.find_child(name,true,false)
		if layer.visible:
			assert(layer.material_override.get_shader_parameter("clock") == 0.0)
	options.SetVisualOptions(false)
	camera.current = true
	lens.queue_free()

func check_cables(layer):
	# Every window, strap and shoe shares a hinge and swing with its carrier.
	var mechanical = 0
	for section in layer.get_children():
		for span in section.get_children():
			var batch = span.multimesh
			if not batch.use_custom_data: continue
			mechanical += 1
			var loads = {}
			var joints = []
			for i in batch.instance_count:
				var part = batch.get_instance_transform(i)
				var offset = batch.get_instance_custom_data(i)
				if offset.g < 0:
					var pin = Vector2(part.origin.x,part.origin.y)-Vector2(offset.r,offset.g)/layer.scale.x
					var sway = Vector2(offset.b,offset.a)
					assert(sway.y > 0)
					if not loads.has(sway): loads[sway] = []
					loads[sway].append(pin)
				elif part.basis.get_scale().is_equal_approx(Vector3(4,4,8)):
					joints.append(Vector2(part.origin.x,part.origin.y))
			assert(joints.size()==5 and loads.size()==5)
			for pins in loads.values():
				assert(pins.size()>=5)
				var hinge = joints.filter(func(joint):return pins[0].distance_to(joint)<.01)
				assert(hinge.size()==1)
				assert(pins.all(func(pin):return pin.distance_to(hinge[0])<.01))
				joints.erase(hinge[0])
			assert(span.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
	assert(mechanical>0)

func record_cables(tiles,rider):
	# Keep the live sky and the pitch of the ride camera. Clip the nearer
	# ledges and frame the same two tower heads on either version of a span.
	var camera = root.get_camera_3d()
	var layer = camera.get_parent().get_node("HighCrossings")
	var zoom = layer.scale.x
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.rotation = camera.rotation
	lens.near = 750
	current_scene.add_child(lens)
	current_scene.get_node("Hud").hide()
	for take in 3:
		var zone = [0,5,9][take]
		var span
		var index
		for offset in [1,2,3,0]:
			index = zone*4+offset
			span = layer.get_child(index).get_node_or_null("Span")
			if span: break
		assert(span!=null)
		var poles = []
		for i in span.multimesh.instance_count:
			var part = span.multimesh.get_instance_transform(i)
			if is_equal_approx(part.basis.x.length(),32) and is_equal_approx(part.basis.y.length(),7):
				poles.append(part.origin)
		assert(poles.size()==2)
		var center = poles[0].lerp(poles[1],.5)
		var tile = tiles[index]
		rider.position = tile.position+Vector2(620,tile.GetGroundYAt(620))
		await frames(12)
		lens.size = (poles[0].distance_to(poles[1])+58)*zoom*9./16.
		lens.position = span.to_global(center+Vector3.DOWN*37)+lens.basis.z*902
		lens.current = true
		await capture("cable-%02d"%zone)
		for tick in 108:
			if tick%2 == 0: await motion_frame("cable",take,tick)
			await physics_frame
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
		assert(library is Texture2DArray and library.get_layers() == 40)
		assert(library.get_width() == 256 and library.get_height() == 256 and library.has_mipmaps())
		assert(library.get_format() == Image.FORMAT_RGBA8)
	var sun_angle = sun.rotation
	var worlds = current_scene.find_children("Limb","MeshInstance3D",true,false).map(
		func(n): return n.get_parent())
	var clouds = current_scene.find_child("CloudBank",true,false).material_override
	assert(worlds.any(func(n): return n.has_node("Rings")))
	assert(worlds.any(func(n): return not n.has_node("Rings")))
	for planet in worlds:
		assert(planet.material_override.get_shader_parameter("sun_dir").is_equal_approx(sun.basis.z))
		for layer in planet.get_children():
			assert(layer.material_override.render_priority < clouds.render_priority)
		if not planet.has_node("Rings"):
			assert(planet.material_override.get_shader_parameter("craters").size() == 16)
	var energies = []
	var sites = {}
	var kinds = ["Streetlamp","Beacon","DeckStrip","Crystal","Bloom","Lantern"]
	for glass in rig.get_parent().get_children():
		if not glass.has_meta("fixture"): continue
		var kind = glass.get_meta("fixture")
		assert(glass.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
		assert(glass.material_override.shader.resource_path.ends_with("LuminousGlass.gdshader"))
		if DisplayServer.get_name()!="headless":
			assert(glass.get_instance_shader_parameter("fixture")==kinds.find(kind))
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
	var skyline = current_scene.find_children("RegionalLandmark","MultiMeshInstance3D",true,false)
	assert(skyline.size() == tiles.size())
	for i in skyline.size():
		assert(skyline[i].get_meta("biome") == tiles[i].Zone)
		assert(skyline[i].multimesh.instance_count >= 20)
		if tiles[i].Zone in [1,8] and DisplayServer.get_name() != "headless":
			var layer = 30 if tiles[i].Zone == 1 else 31 # Solar cells or carved frieze.
			var landmark = skyline[i].multimesh
			assert(range(landmark.instance_count).any(func(j):
				return (roundi(landmark.get_instance_color(j).a*255) & 63) == layer))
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
			assert(sun.shadow_enabled and sun.rotation != sun_angle)
			sun_angle = sun.rotation
			for planet in worlds:
				for surface in [planet]+planet.get_children():
					assert(surface.material_override.get_shader_parameter("sun_dir").is_equal_approx(sun.basis.z))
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
				var lamps = craft.get_node("VistaLights")
				assert(lamps.multimesh.instance_count >= 4 and lamps.material_override == vista.material_override)
				assert(lamps.material_override.render_priority > clouds.render_priority)
				assert(lamps.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
				if DisplayServer.get_name() != "headless":
					var finishes = range(frame.instance_count).map(func(j): return roundi(frame.get_instance_color(j).a*255)&63)
					assert(28 in finishes and 29 in finishes) # Bulkhead and radiator.
					assert(37 in finishes) # Engine heat shields.
					var lenses = lamps.multimesh
					var optics = range(lenses.instance_count).map(func(j): return roundi(lenses.get_instance_color(j).a*2))
					assert(optics.count(1)=={0:4,1:22,9:4}[zone]) # Glass on both faces, including the hatch.
					assert(optics.count(2)==1 and 0 in optics)
				var shells = craft.get_node("Fuselage/Fairings")
				assert(shells.multimesh.instance_count >= 3 and shells.multimesh.mesh is ArrayMesh)
				if DisplayServer.get_name() != "headless":
					assert(roundi(shells.multimesh.get_instance_color(0).a*255)==36)
				assert(shells.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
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
		var air = 0
		var camera = root.get_camera_3d()
		var heights = check_backdrop_height(camera)
		for tick in 360:
			# A focus change during the gallery can release held input.
			if not Input.is_action_pressed("ui_right"): Input.action_press("ui_right")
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
	if DisplayServer.get_name() != "headless" and "--cables" in OS.get_cmdline_user_args():
		await record_cables(tiles,rider)
	if DisplayServer.get_name() != "headless" and "--props" in OS.get_cmdline_user_args():
		await capture_props(fixtures.RegionalSamples())
	fixtures.queue_free()
	await finish("ENVIRONMENT SMOKE PASSED")

func capture_props(stage):
	# Keep the riding camera's angle and the hillside light, out of range
	# of the deck lamps. The two rows on each sheet share a baseline.
	paused = true
	for layer in current_scene.find_children("*","CanvasLayer",true,false): layer.hide()
	current_scene.add_child(stage)
	stage.position.y = 5000
	var camera = root.get_camera_3d()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.global_position = stage.position+Vector3.UP*47+camera.basis.z*500
	assert(stage.get_child_count() == 22)
	# The relay and mountain observatory share a panel mesh. A vertex at a
	# seam sits below the shell but must still face outward on both sides.
	var dome = stage.get_child(12).find_child("Radomes",true,false).multimesh.mesh
	var observatory = current_scene.find_child("MiddleDistance",true,false).find_child("Radomes",true,false)
	assert(dome is ArrayMesh and dome == observatory.multimesh.mesh)
	var panels = dome.surface_get_arrays(0)
	for i in panels[Mesh.ARRAY_VERTEX].size():
		var vertex = panels[Mesh.ARRAY_VERTEX][i]
		assert(vertex.length() > .48 and vertex.length() <= .501)
		assert(vertex.dot(panels[Mesh.ARRAY_NORMAL][i]) > .45)
	for first in [0,10]:
		var columns = 5 if first == 0 else 6
		camera.size = 136.0*columns*9/16
		for i in stage.get_child_count():
			var sample = stage.get_child(i)
			sample.visible = i >= first and i < first+2*columns
			if not sample.visible: continue
			var x = (i-first)%columns-(columns-1)*.5
			var y = .5 if i < first+columns else -.5
			sample.position = camera.basis*Vector3(x,y,0)*136
			sample.rotation.y = -.18
		await capture("regional-%d" % first)
	paused = false
