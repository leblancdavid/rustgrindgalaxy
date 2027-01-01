extends "res://tools/RouteSmoke.gd"

func check_edges():
	var view = root.get_camera_3d().get_parent()
	var edges = {}
	for edge in view.find_children("GrindEdge","MeshInstance3D",true,false):
		var p = edge.get_parent().position
		edges[Vector2(p.x,-p.y)] = edge
	var joints = 0
	for rail in get_nodes_in_group("grind_rails"):
		var edge = edges[rail.global_position]
		check_profile_clearance(edge.get_parent())
		assert(is_equal_approx(edge.scale.x,rail.Width))
		assert(is_zero_approx(edge.position.y+edge.scale.y*.5))
		var section = edge.get_instance_shader_parameter("section")
		assert((section.z == 1) == (rail.PrevRail == null))
		assert((section.w == 1) == (rail.NextRail == null))
		assert(edge.get_instance_shader_parameter("worn") == rail.IsWorn)
		if rail.NextRail == null: continue
		var next = edges[rail.NextRail.global_position]
		var other = next.get_instance_shader_parameter("section")
		assert(abs(section.x+rail.Width-other.x)<.01 and section.y==other.y)
		# The lower corners move inward on the steep side of a bend. Both
		# must still meet after applying the cut from RailCap.gdshader.
		var a = edge.get_instance_shader_parameter("miter").y
		var b = next.get_instance_shader_parameter("miter").x
		var right = edge.get_parent().transform * Vector3(rail.Width*.5-a*edge.scale.y,-edge.scale.y,0)
		var left = next.get_parent().transform * Vector3(-next.scale.x*.5-b*next.scale.y,-next.scale.y,0)
		assert(right.distance_to(left) < .025, "Open rail joint: %s -> %s" % [right,left])
		if abs(a)>.01: joints += 1
	assert(joints > 10)

func check_profile_clearance(profile):
	# Test in the beam's local frame: the rider grinds at y = 0. Only
	# inspect vertices if a tilted part's bounding box reaches that plane.
	var inverse = profile.global_transform.affine_inverse()
	for node in profile.find_children("*","GeometryInstance3D",true,false):
		if node.name == "GrindEdge": continue
		var local = inverse*node.global_transform
		var batch = node.multimesh if node is MultiMeshInstance3D else null
		var mesh = batch.mesh if batch else node.mesh
		var bounds = mesh.get_aabb()
		for i in (batch.instance_count if batch else 1):
			var pose = local*batch.get_instance_transform(i) if batch else local
			if (pose*bounds).end.y < 0: continue
			# On a tilted fitting, shortening the bevel can put an end closer
			# to the board. Apply the same scale limit as Enamel.vertex().
			var arrays = mesh.surface_get_arrays(0)
			var tags = arrays[Mesh.ARRAY_TEX_UV2]
			var limit = Vector3.ONE
			if tags != null and tags[0].x > 1.5:
				var size = pose.basis.get_scale().abs()
				if tags[0].y > .5:
					limit.y = minf(1.,1.45*minf(size.x,size.z)/size.y)
				else:
					limit = (Vector3.ONE*(1.45*minf(size.x,size.y))/size).min(Vector3.ONE)
			var offset = (Vector3.ONE-limit)*.5
			for point in arrays[Mesh.ARRAY_VERTEX]:
				var v = point*limit+point.sign()*offset
				assert((pose*v).y < .01, "%s: %s above the grind line by %.2f at %s" % [profile.name,node.name,(pose*v).y,profile.position])

func rail_gallery(fixtures):
	paused = true
	var camera = root.get_camera_3d()
	var gallery = Node3D.new()
	current_scene.add_child(gallery)
	gallery.position = Vector3(0,5000,0)
	for layer in current_scene.find_children("*","CanvasLayer",true,false):
		layer.visible = false
	assert(fixtures.RailGallery(gallery) == 16)
	assert(gallery.find_children("GrindEdge","MeshInstance3D",true,false).size() == 16)
	var strands = gallery.get_node("Rope/TwistedStrands").multimesh
	assert(strands.mesh is ArrayMesh and strands.mesh == gallery.get_node("Vine/TwistedStrands").multimesh.mesh)
	var links = gallery.get_node("Chain/ForgedLinks").multimesh
	assert(links.mesh is ArrayMesh and links.mesh != strands.mesh and links.instance_count > 1)
	if DisplayServer.get_name() == "headless":
		paused = false
		return # The dummy renderer discards mesh vertices and instance data.
	var strip = gallery.get_node("Timber/GrindEdge").mesh
	var section = strip.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	# Each end has the full contact width, with matching shoulders and a
	# narrower underside. A bend must cut exactly the same profile twice.
	for side in [-.5,.5]:
		for z in [-.5,.5]:
			assert(section.has(Vector3(side,.5,z)))
	for point in section:
		assert(point.is_finite() and abs(point.y) <= .5 and abs(point.z) <= .5)
		assert(section.has(Vector3(-point.x,point.y,point.z)))
		if point.y == -.5: assert(abs(point.z) < .5)
	for profile in gallery.get_children():
		assert(profile.get_node("GrindEdge").mesh == strip)
		check_profile_clearance(profile)
	# The end rings of the three helices have to match the next repeat.
	var vertices = strands.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var seam = 0
	for v in vertices:
		if not is_equal_approx(v.x,-.5): continue
		assert(vertices.has(v+Vector3.RIGHT))
		seam += 1
	assert(seam >= 18)
	assert(roundi(strands.get_instance_color(0).a*255) == 23)
	# Local timber and rope supports carry the common brushed metal strip.
	assert(gallery.get_node("Timber/GrindEdge").get_instance_shader_parameter("section").y == 4)
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 236
	for page in 2:
		camera.global_position = gallery.position + camera.global_basis.z*500 + Vector3.DOWN*page*232
		await capture("surfaces-"+str(page))
	paused = false

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareCrossings(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	current_scene.get_node("Hud/ModuleBar").mouse_filter = Control.MOUSE_FILTER_IGNORE
	await frames(10)
	var player = current_scene.get_node("Player")
	var spawn_x = player.position.x
	assert(fixtures.CheckDeck(current_scene))
	if DisplayServer.get_name() != "headless": check_edges()
	var gaps = fixtures.Gaps(current_scene)
	var openings = 0
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children()
	var tested = {}
	for tile in tiles:
		if not tile.has_method("GetGroundYAt") or tile.CrossingHint == "" or tested.has(tile.CrossingHint): continue
		tested[tile.CrossingHint] = true
		# First crossing is a steel catwalk. The other four include two
		# unequal landings, a double gap and the long suspended span.
		if tested.size() > 1:
			for gap in gaps:
				if gap.x < tile.position.x or gap.x >= tile.position.x+1280: continue
				check_rock_gap(tile,gap)
				openings += 1
		var cable = tile.CrossingHint.begins_with("Long gap")
		if cable:
			var spans = tile.get_children().filter(func(r): return r.is_in_group("grind_rails") and r.Suspended)
			assert(spans.size() > 2)
			for span in spans:
				assert(is_equal_approx(span.get_node("Area2D/CollisionShape2D").shape.size.x, span.Width))
		player.ResetTransientState()
		player.position = tile.position+Vector2(60,154)
		player.velocity = Vector2.ZERO
		player.GravityScale = 1.05
		await frames(16)
		if tested.size() == 1:
			Input.action_press("ui_right")
			var fell = false
			for frame in 300:
				await physics_frame
				if player.position.y > tile.position.y+300: fell = true
				if fell and player.position.x < tile.position.x+100: break
			Input.action_release("ui_right")
			# The first crossing precedes beacon six. A miss returns to spawn.
			assert(fell and abs(player.position.x-spawn_x) < 16)
			player.ResetTransientState()
			player.position = tile.position+Vector2(60,154)
			player.velocity = Vector2.ZERO
			await frames(24)
			# Also check the alternate crossing from ground level without jumping.
			var caught = false
			for frame in 340:
				ride(player,[],true)
				await physics_frame
				caught = caught or player.IsGrinding
				if player.position.x > tile.position.x+1050: break
			assert(caught and player.position.x > tile.position.x+1050)
			for action in ["ui_left","ui_right","grind"]: hold(action,false)
			player.ResetTransientState()
			player.position = tile.position+Vector2(60,154)
			player.velocity = Vector2.ZERO
			await frames(24)
		var ground = false
		var rail = false
		var shot = false
		for i in 440:
			ride(player,gaps)
			await physics_frame
			rail = rail or player.IsGrinding
			var x = player.position.x-tile.position.x
			if cable and x > 590 and x < 690:
				assert(player.IsGrinding and player.position.y-tile.position.y > 145)
			if x > 245 and not shot:
				shot = true
				await capture("crossing-"+str(tested.size()))
			if x > 1150 and player.is_on_floor():
				ground = true
				break
		for action in ["ui_left","ui_right","grind","ride_jump"]: hold(action,false)
		print(tile.CrossingHint," reached ",player.position.x-tile.position.x," grind ",rail)
		assert(ground and (not tile.CrossingHint.begins_with("Long gap") or rail))
		if tile.CrossingHint.begins_with("Double gap"):
			# A fast approach in low gravity used to send the pilot past the
			# island. Require two clean landings before the next checkpoint.
			player.ResetTransientState()
			player.position = tile.position+Vector2(14,160)
			player.GravityScale = .7
			player.velocity = Vector2(0,60)
			await frames(6)
			assert(player.is_on_floor())
			player.velocity.x = 450
			var landings = 0
			for tick in 230:
				var grounded = player.is_on_floor()
				ride(player,gaps)
				await physics_frame
				assert(not player.IsRecovering and player.position.y<tile.position.y+180)
				if not grounded and player.is_on_floor(): landings += 1
				if player.position.x>tile.position.x+1140 and player.is_on_floor(): break
			assert(landings==2 and player.position.x>tile.position.x+1140)
			for action in ["ui_left","ui_right","grind","ride_jump"]: hold(action,false)
	assert(tested.size() == 5 and openings == 5)
	await check_seam(player, fixtures)
	var worn = get_nodes_in_group("grind_rails").filter(func(r): return r.Suspended and r.IsWorn and r.global_position.x < 2560)
	assert(worn.size() == 10)
	var view = root.get_camera_3d().get_parent()
	var boost = worn[0].get_parent().get_children().filter(func(n): return "Rail" in n and n.Rail in worn).front()
	var mount = boost.global_transform
	var pad = view.get_children().filter(func(n): return n.has_node("PadHardware") and is_equal_approx(n.position.x,mount.origin.x)).front()
	assert(boost.monitoring and pad.visible and is_equal_approx(boost.rotation,boost.Rail.rotation))
	var line = []
	for edge in view.find_children("GrindEdge","MeshInstance3D",true,false):
		var model = edge.get_parent()
		for rail in worn:
			if is_equal_approx(rail.global_position.x,model.position.x):
				line.append([model,rail])
	assert(line.size()==worn.size())
	var peak = 0.0
	player.ResetTransientState()
	player.position = worn[0].global_position + Vector2(0,-13)
	player.velocity = Vector2(220,40)
	for tick in 90:
		ride(player,[],true)
		await physics_frame
		if tick == 40: await capture("worn-rail")
		if worn[0].IsCollapsed: break
		assert(tick < 75)
		if tick > 5:
			assert(player.IsGrinding)
			var shift = line[0][0].position.y+line[0][1].global_position.y
			for pair in line:
				assert(absf(pair[0].position.y+pair[1].global_position.y-shift)<.001)
			assert(absf(pad.position.y+mount.origin.y-shift)<.001)
			peak = maxf(peak,absf(shift))
	assert(peak>.25 and peak<=.56,str(peak))
	assert(not player.IsGrinding and player.velocity.x > 0)
	assert(worn.all(func(r): return r.IsCollapsed and not r.is_in_group("grind_rails")))
	assert(not boost.monitoring)
	for action in ["ui_left","ui_right","grind"]: hold(action,false)
	var fragments = get_nodes_in_group("rail_fragments")
	assert(fragments.size() >= worn.size())
	var support = fragments.filter(func(p): return p.get_parent() == boost.Rail)
	support.sort_custom(func(a,b): return a.global_position.distance_to(mount.origin) < b.global_position.distance_to(mount.origin))
	# Sample after the pad's physics callback, once both transforms describe the same tick.
	await process_frame
	var piece_offset = support[0].global_transform.affine_inverse()*boost.global_transform
	var chips = view.find_children("BrokenSpan","Node3D",true,false)
	assert(chips.size() == fragments.size() and chips.all(func(n): return not n.has_node("GrindEdge")))
	for piece in fragments:
		assert(piece is RigidBody2D and is_equal_approx(piece.gravity_scale,player.GravityScale))
		piece.max_contacts_reported = 6
		piece.contact_monitor = true
	await frames(10)
	assert(fragments.any(func(p): return p.linear_velocity.y > 40))
	await frames(95)
	assert(boost.global_position.y > mount.origin.y+60 and pad.visible)
	assert(Vector2(pad.position.x,-pad.position.y).distance_to(boost.global_position)<2)
	await process_frame
	assert(boost.global_transform.is_equal_approx(support[0].global_transform*piece_offset))
	await capture("fallen-grind-boost")
	assert(fragments.any(func(p): return p.get_colliding_bodies().any(func(b): return b is StaticBody2D)))
	# Watch from the lip of the ravine; the lower deck is a screen below the chain.
	player.ResetTransientState()
	player.position = worn[0].global_position+Vector2(0,38)
	player.velocity = Vector2.ZERO
	# The whole line stays out of reach during the delay and the 1.5 s rebuild.
	await frames(120)
	assert(line.all(func(pair): return not pair[0].visible))
	await frames(42)
	var edge = line.front()[0].get_node("GrindEdge")
	var repair = edge.get_instance_shader_parameter("repair")
	assert(repair.x > .2 and repair.x < .4 and repair.y > 990)
	assert(edge.transparency > 0 and edge.transparency < 1)
	assert(chips.all(func(c): return c.get_child(0).transparency > 0 and c.get_child(0).transparency < 1))
	assert(not boost.monitoring and is_equal_approx(pad.get_node("PadHardware").transparency,chips[0].get_child(0).transparency))
	for pair in line:
		assert(pair[0].visible and pair[0].get_node("GrindEdge").get_instance_shader_parameter("repair") == repair)
		assert(pair[1].IsCollapsed and not pair[1].get_node("Area2D").monitoring)
	await capture("rail-reforming")
	await tap(KEY_I)
	var paused_repair = edge.get_instance_shader_parameter("repair")
	await frames(20)
	assert(edge.get_instance_shader_parameter("repair") == paused_repair)
	await tap(KEY_I)
	await frames(16)
	assert(edge.get_instance_shader_parameter("repair").x > repair.x)
	assert(worn.all(func(r): return r.IsCollapsed and not r.is_in_group("grind_rails")))
	await capture("rail-repair-sweep")
	var options = load("res://tools/MobFixtures.cs").new()
	root.add_child(options)
	for motion in [true,false]:
		options.SetFeedback(motion,not motion)
		await frames(2)
		assert(edge.get_instance_shader_parameter("repair") == Vector2.ZERO and edge.is_visible_in_tree())
	options.SetVisualOptions(false)
	options.queue_free()
	await frames(48)
	assert(get_nodes_in_group("rail_fragments").is_empty())
	assert(boost.monitoring and boost.global_transform.is_equal_approx(mount))
	assert(pad.visible and is_equal_approx(pad.position.y,-mount.origin.y) and is_equal_approx(pad.rotation.z,-boost.rotation))
	assert(worn.all(func(r): return r.Strain == 0 and r.is_in_group("grind_rails") and r.get_node("Area2D").monitoring))
	assert(edge.get_instance_shader_parameter("repair") == Vector2.ZERO)
	for pair in line:
		for part in pair[0].find_children("*","GeometryInstance3D",true,false):
			assert(part.is_visible_in_tree() and part.transparency == 0)
	player.ResetTransientState()
	player.position = worn[0].global_position + Vector2(0,-13)
	player.velocity = Vector2(220,40)
	hold("grind",true)
	await frames(7)
	assert(player.IsGrinding)
	hold("ride_jump",true)
	await frames(16)
	assert(player.JumpCharge>0)
	hold("ride_jump",false)
	hold("grind",false)
	await frames(3)
	assert(not player.IsGrinding and worn[0].Strain>.15,str([player.IsGrinding,worn[0].Strain]))
	var strain = worn[0].Strain
	for tick in 10:
		await physics_frame
		assert(worn[0].Strain==strain)
		for pair in line:
			assert(absf(pair[0].position.y+pair[1].global_position.y)<.001)
	print("Worn line: synchronized shake, collapse, repair and stillness after dismount passed")
	var decks = tiles.filter(func(t): return t.has_method("GetGroundYAt"))
	player.GodMode = true
	var gallery = decks.slice(-11,-1)
	assert(gallery.size() == 10)
	for index in gallery.size():
		var deck = gallery[index]
		var rails = deck.get_children().filter(func(r): return r.is_in_group("grind_rails"))
		assert(rails.size() >= 3)
		if index == 3: assert(rails.all(func(r): return r.IsWorn))
		if index == 6:
			rails = rails.slice(-3) # Upper route above the bowl
			assert(rails.all(func(r): return r.IsWorn))
		var first = rails[0]
		var target = rails[10] if first.Suspended else rails[1]
		var target_x = target.global_position.x-target.Width/2
		player.ResetTransientState()
		player.position = first.global_position + Vector2(-first.Width/2+12,-13)
		player.velocity = Vector2(220,40)
		hold("grind",true)
		await frames(7)
		assert(player.IsGrinding)
		await capture("grind-line-"+str(index))
		hold("ride_jump",true)
		# Descending shelves need a shorter hop; long vines need a later takeoff.
		var charge = [28,31,30,31,22,43,31,28,43,30][index]
		for step in charge:
			hold("ui_right",player.GrindBalance < -.04)
			hold("ui_left",player.GrindBalance > .04)
			await physics_frame
		hold("ride_jump",false)
		hold("ui_right",false)
		hold("ui_left",false)
		await frames(2)
		assert(not player.IsGrinding)
		for step in 90:
			await physics_frame
			if player.IsGrinding: break
		print("Line ",index," transfer x ",player.position.x-deck.position.x," grind ",player.IsGrinding)
		assert(player.IsGrinding and player.position.x >= target_x)
		if index in [5,8]: assert(player.position.y < deck.position.y+50)
		for action in ["ui_left","ui_right","grind"]: hold(action,false)
		player.ResetTransientState()
		player.position = deck.position + Vector2(42,148)
		player.velocity = Vector2.ZERO
		hold("ui_right",true)
		for step in 440:
			await physics_frame
			if player.position.x >= deck.position.x+1290: break
		if player.position.x < deck.position.x+1290 or player.position.y >= deck.position.y+400:
			await capture("lower-deck-failure")
			assert(false,"Line %d: local %s, velocity %s, right %s, recovering %s, paused %s" % [
				index,player.position-deck.position,player.velocity,Input.is_action_pressed("ui_right"),player.IsRecovering,paused])
		hold("ui_right",false)
	print("Grind gallery: caught rails and rode lower decks in 10 biomes")
	await rail_gallery(fixtures)
	fixtures.queue_free()
	await finish("CROSSING SMOKE PASSED")
