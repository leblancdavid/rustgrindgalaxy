extends "res://tools/MissionSmoke.gd"

const GEM = preload("res://scenes/world/MineralPickup.tscn")
const PROP = preload("res://scripts/world/LootProp.cs")
const TRANSPORT = preload("res://scripts/world/Transport.gdshader")

func check_tractor(player):
	var world = current_scene
	var origin = player.position
	var before = world.GetTotalCollectedMinerals()
	assert(player.SalvagePower == 0 and player.MineralPickupRadius == 96)
	# The campaign starter has no magnet. The full kit has Varial's +15% reach.
	var radius = player.AttractionRadius
	assert(is_equal_approx(radius,96.0 if "--campaign" in OS.get_cmdline_user_args() else 96.0 * 1.15))
	var gem = GEM.instantiate()
	gem.position = origin + Vector2(radius+5,-19)
	world.add_child(gem)
	await frames(4)
	assert(is_equal_approx(gem.position.x,origin.x+radius+5))
	gem.position = origin + Vector2(radius-4,-19)
	await frames(3)
	assert(gem.position.x < origin.x+radius-4 and world.GetTotalCollectedMinerals() == before)
	player.position.x -= 90
	await frames(34)
	assert(not is_instance_valid(gem) and world.GetTotalCollectedMinerals() == before + 1)
	player.position = origin
	await frames(30)

func check_grade(view):
	var generator = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator")
	var ramp = generator.get_children().filter(func(t): return t.has_method("GetGroundYAt"))[1]
	var slope = (ramp.GetGroundYAt(650)-ramp.GetGroundYAt(630))/20
	assert(slope>0)
	var crate = PROP.new()
	var sink = 5+15*slope
	crate.Initialize(0,30,24,1,1,sink)
	crate.position = Vector2(640,ramp.GetGroundYAt(640)-12+sink)
	crate.rotation = atan(slope)
	var index = view.get_child_count()
	ramp.add_child(crate)
	var shell = view.get_child(index).get_node("Intact")
	for side in [-1,1]:
		var foot = shell.to_global(Vector3(15*side,-12,0))
		var deck = ramp.global_position.y+ramp.GetGroundYAt(foot.x-ramp.global_position.x)
		assert(absf(-foot.y-deck)<1)
	crate.queue_free()

func check_options(player,view,options):
	var world = current_scene
	var before = world.GetTotalCollectedMinerals()
	var impacts = view.get_node("ImpactGeometry").mesh
	# A removed, unclaimed cache should never travel to the pack.
	var other = GEM.instantiate()
	other.position = player.position+Vector2(112,0)
	var index = view.get_child_count()
	world.add_child(other)
	var discarded = view.get_child(index)
	other.queue_free()
	await frames(3)
	assert(not is_instance_valid(discarded) and world.GetTotalCollectedMinerals()==before)

	options.SetFeedback(false,true)
	var cache = GEM.instantiate()
	cache.position = player.position+Vector2(32,-3)
	cache.Amount = 2
	index = view.get_child_count()
	world.add_child(cache)
	cache.remove_from_group("salvage")
	var model = view.get_child(index)
	await frames(4)
	assert(model.get_node("Halo").material_override.get_shader_parameter("dim"))
	assert(model.get_node("Mineral").material_override.get_shader_parameter("dim"))
	assert(impacts.get_surface_count()==0 and is_equal_approx(cache.position.x,player.position.x+32))
	# Touch it without a magnet. Pause while the model is dissolving.
	cache.position = player.position
	await frames(11)
	assert(not is_instance_valid(cache) and world.GetTotalCollectedMinerals()==before+2)
	var face = model.get_child(1).material_override
	assert(face is ShaderMaterial and face.shader==TRANSPORT and face.get_shader_parameter("dim"))
	await tap(KEY_I)
	assert(not player.can_process())
	var scan = face.get_shader_parameter("sweep")
	await frames(20)
	assert(is_instance_valid(model) and face.get_shader_parameter("sweep")==scan)
	await tap(KEY_I)
	await frames(20)
	assert(not is_instance_valid(model) and world.GetTotalCollectedMinerals()==before+2)

	options.SetFeedback(true,false)
	var gem = GEM.instantiate()
	gem.position = player.position+Vector2(72,-18)
	index = view.get_child_count()
	world.add_child(gem)
	model = view.get_child(index)
	await frames(4)
	assert(gem.position.x<player.position.x+72 and model.rotation==Vector3.ZERO)
	assert(not model.get_node("Mineral").material_override.get_shader_parameter("dim"))
	assert(impacts.get_surface_count()==0)
	await frames(10)
	assert(not is_instance_valid(gem) and not is_instance_valid(model))
	assert(world.GetTotalCollectedMinerals()==before+3 and impacts.get_surface_count()==0)
	options.SetVisualOptions(false)

func check_flip(player,view):
	# Collect during takeoff. The end of the scan should stay over the
	# backpack socket even as both the suit and riding camera move.
	var camera = root.get_camera_3d()
	var pack = view.get_node("Rider/Torso/Pack")
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(3)
	player.velocity.x = 120
	Input.action_press("trick_flip")
	var gem = GEM.instantiate()
	gem.position = player.position+Vector2(4,-16)
	var index = view.get_child_count()
	current_scene.add_child(gem)
	var model = view.get_child(index)
	await frames(3)
	Input.action_release("trick_flip")
	assert(player.IsFlipping and not is_instance_valid(gem))
	var aligned = false
	for tick in 26:
		await physics_frame
		if not is_instance_valid(model): break
		var face = model.get_child(1).material_override
		if face is ShaderMaterial and face.shader==TRANSPORT and face.get_shader_parameter("sweep").w>.45:
			var socket = pack.to_global(Vector3(-17.1,1.6,7.3))
			assert(camera.unproject_position(model.position).distance_to(camera.unproject_position(socket))<.05)
			aligned = true
	assert(aligned and not is_instance_valid(model))

func check_cut(mesh, mineral):
	var bounds = mesh.get_aabb()
	assert(mesh.get_surface_count()==1 and bounds.size.z>6)
	assert(bounds.position.y>=-7.1 and bounds.end.y<=7.1 and bounds.size.y>11,str([mineral,bounds]))
	var arrays = mesh.surface_get_arrays(0)
	assert(arrays[Mesh.ARRAY_COLOR].size()==arrays[Mesh.ARRAY_VERTEX].size())
	# Verdant uses separate growth bands on each cube face.
	if mineral==1: assert(arrays[Mesh.ARRAY_TEX_UV].size()==arrays[Mesh.ARRAY_VERTEX].size())
	for normal in arrays[Mesh.ARRAY_NORMAL]:
		assert(normal.is_finite() and absf(normal.length_squared()-1.)<.001)
	var faces = mesh.get_faces()
	for j in range(0,faces.size(),3):
		var cross = (faces[j+1]-faces[j]).cross(faces[j+2]-faces[j])
		assert(cross.is_finite() and cross.length_squared()>.000001)

func mineral_samples(player, origin, view, lens):
	# Photograph all six on the starting deck, then inspect both sources
	# at the same scale. Keep launched loot out of the attraction radius.
	player.position = origin
	player.velocity = Vector2.ZERO
	await frames(65)
	var samples = []
	var cuts = []
	var rendered = DisplayServer.get_name()!="headless"
	for loose in [false,true]:
		for i in 6:
			var item = load("res://scripts/world/LootPickup.cs").new() if loose else GEM.instantiate()
			item.Mineral = i
			item.position = origin + Vector2(121+47*i,-5000 if loose else -23)
			item.process_mode = Node.PROCESS_MODE_DISABLED
			var index = view.get_child_count()
			current_scene.add_child(item)
			var model = view.get_child(index)
			samples.append(model)
			assert(model.get_child_count()==2 and model.get_child(0).name=="Halo")
			var gem = model.get_node("Mineral")
			if rendered:
				assert(gem.get_instance_shader_parameter("cut")==i)
				assert(gem.material_override.get_shader_parameter("relief_map").has_mipmaps())
			if loose:
				assert(gem.mesh==cuts[i])
			else:
				assert(gem.mesh not in cuts)
				cuts.append(gem.mesh)
				if rendered: check_cut(gem.mesh,i)
			assert(gem.material_override==samples[0].get_node("Mineral").material_override)
	await frames(6)
	for model in samples: assert(absf(model.rotation.y)<=.57)
	if not rendered: return
	await capture("mineral-ride")
	paused = true
	# Hide the last 2D flecks left by the flip on the paused ride.
	var mask = root.canvas_cull_mask
	root.canvas_cull_mask = 0
	lens.size = 108
	lens.position = Vector3(0,5000,0)+lens.basis.z*500
	lens.current = true
	for i in samples.size():
		samples[i].position = Vector3((i%6-2.5)*32,5000+(17 if i<6 else -17),0)
		samples[i].rotation = Vector3.ZERO if i<6 else Vector3(0,.5,.08)
	await capture("mineral-cuts")
	if "--motion" in OS.get_cmdline_user_args():
		# Turn the actual cut meshes together through the range used while riding.
		lens.size = 58
		for i in 6:
			samples[i+6].hide()
			samples[i].position = Vector3((i%3-1)*33,5000+(15 if i<3 else -15),0)
		for frame in 85:
			var angle = .56*sin(TAU*frame/85.)
			for i in 6: samples[i].rotation.y = angle
			await motion_frame("cuts",0,frame*2)
			await physics_frame
	root.canvas_cull_mask = mask
	paused = false

func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	var options = load("res://tools/MobFixtures.cs").new()
	root.add_child(route)
	root.add_child(options)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	var world = current_scene
	var player = world.get_node("Player")
	# Keep live steering out of these measured coasts in a windowed run.
	for action in ["ui_left","ui_right","ride_left","ride_right"]:
		InputMap.action_erase_events(action)
		Input.action_release(action)
	var view = root.get_camera_3d().get_parent()
	var impacts = view.get_node("ImpactGeometry").mesh
	var rendered = DisplayServer.get_name()!="headless"
	var record = "--motion" in OS.get_cmdline_user_args() and rendered
	for node in get_nodes_in_group("salvage")+get_nodes_in_group("breakables"): node.queue_free()
	for enemy in get_nodes_in_group("mobs"): enemy.process_mode = Node.PROCESS_MODE_DISABLED
	for layer in world.find_children("*","CanvasLayer",true,false): layer.visible = false
	options.SetVisualOptions(false)
	player.position.x = 450
	await frames(60)
	assert(player.is_on_floor())
	await check_tractor(player)
	var origin = player.position
	var props = []
	for i in 3:
		var prop = PROP.new()
		prop.Initialize(i,30,24,2,2,5)
		prop.SetMinerals(1,2)
		prop.position = origin + Vector2(135+102*i,-7)
		world.add_child(prop)
		props.append(prop)
	var gem = GEM.instantiate()
	gem.Mineral = 2
	gem.position = origin+Vector2(390,-14)
	var index = view.get_child_count()
	world.add_child(gem)
	var model = view.get_child(index)
	await frames(4)
	assert(model.scale.x>1.3 and model.get_node("Halo").scale.x<36)
	await capture("salvage-ride")
	var camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.rotation_degrees.x = -13
	camera.size = 116
	world.add_child(camera)
	camera.position = Vector3(origin.x+24,-origin.y+23,0)+camera.basis.z*520
	camera.current = record
	var before = world.GetTotalCollectedMinerals()
	var collected = false
	var dissolved = false
	gem.position = origin + Vector2(76,-27)
	for tick in 60:
		if tick==4:
			assert(gem.position.x<origin.x+76 and impacts.get_surface_count()==1)
			assert(world.GetTotalCollectedMinerals()==before)
			if rendered:
				var beam = impacts.surface_get_arrays(0)
				var found = 0
				for i in beam[Mesh.ARRAY_TEX_UV2].size():
					if beam[Mesh.ARRAY_TEX_UV2][i].x!=15: continue
					assert(beam[Mesh.ARRAY_VERTEX][i].z<0) # Behind the helmet.
					found+=1
				assert(found==6)
		if not collected and not is_instance_valid(gem):
			collected = true
			assert(is_instance_valid(model) and world.GetTotalCollectedMinerals()==before+1)
		if collected and is_instance_valid(model):
			var face = model.get_child(1).material_override
			if face is ShaderMaterial and face.shader==TRANSPORT:
				var scan = face.get_shader_parameter("sweep")
				assert(scan.w>0 and scan.w<1 and Vector3(scan.x,scan.y,scan.z).is_equal_approx(model.position))
				dissolved = true
		if not record and rendered and tick in [4,24]:
			await capture("salvage-pull" if tick==4 else "salvage-transfer")
			continue
		if record and tick%2==0: await motion_frame("salvage",0,tick)
		await physics_frame
	assert(dissolved and not is_instance_valid(model) and impacts.get_surface_count()==0)
	assert(world.GetTotalCollectedMinerals()==before+1)
	camera.size = 136
	for i in 3:
		player.position = origin+Vector2(135+102*i-48,0)
		var amount = world.GetTotalCollectedMinerals()+world.ScrapCollected
		var prop = props[i]
		player.velocity = Vector2(205,0)
		for tick in 60:
			if record and tick%2==0:
				await RenderingServer.frame_pre_draw
				camera.position = Vector3(player.position.x+12,-player.position.y+41,0)+camera.basis.z*520
				camera.force_update_transform()
				await motion_frame("salvage",i+1,tick)
			await physics_frame
			if tick==12:
				assert(prop.IsShattered and impacts.get_surface_count()==1)
				player.velocity = Vector2.ZERO
		await frames(40)
		assert(not is_instance_valid(prop))
		assert(world.GetTotalCollectedMinerals()+world.ScrapCollected==amount+2)
	await check_options(player,view,options)
	check_grade(view)
	camera.current = false
	await check_flip(player,view)
	await mineral_samples(player,origin,view,camera)
	await finish("Salvage smoke passed")
