extends "res://tools/MissionSmoke.gd"

const VIEWS := ["miner","wreck","vow","tide","station"]

func run():
	assert(DisplayServer.get_name() != "headless")
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	fixtures.FleetSamples()
	assert(fixtures.get_child_count() == VIEWS.size())
	await frames(5)
	for i in VIEWS.size():
		var view = fixtures.get_child(i)
		await save_view(view,VIEWS[i])
	var lens = fixtures.get_child(0)
	var model = lens.get_child(0)
	var wreck = fixtures.get_child(1).get_child(0)
	assert(model.get_node("Auger").mesh == wreck.get_node("Auger").mesh)
	check_blade(model.get_node("Auger").mesh)
	assert(wreck.get_node("Auger").rotation.z < -.2)
	assert(wreck.get_node("Drillship").mesh != model.get_node("Drillship").mesh)
	assert(wreck.get_node("Drillship").material_override.get_shader_parameter("damage") > .5)
	assert(fixtures.get_child(2).get_child(0).get_node("WarshipHull").get_aabb() !=
		fixtures.get_child(3).get_child(0).get_node("WarshipHull").get_aabb())
	for yaw in [-52, 38, 146]:
		model.rotation_degrees = Vector3(12,yaw,0)
		await save_view(lens,"angle%d"%yaw)
	if "--motion" in OS.get_cmdline_user_args():
		for i in 144:
			var angle = i*TAU/144
			model.basis = Basis(Vector3.RIGHT,.19)*Basis(Vector3.UP,angle)
			model.position = model.basis*Vector3(-2.5,-1.4,0)
			model.get_node("Auger").rotation.x = 2*angle
			await save_view(lens,"spin-%03d"%i)
	fixtures.queue_free()
	await finish("FLEET STUDY PASSED")

func check_blade(mesh):
	# The three full turns start and end in the same plane, with the two
	# cut faces looking out in opposite directions. Open ends flash on a turn.
	var data = mesh.surface_get_arrays(0)
	var root_face = false
	var tip_face = false
	for i in data[Mesh.ARRAY_VERTEX].size():
		var p = data[Mesh.ARRAY_VERTEX][i]
		if not is_zero_approx(p.z) or p.y<=0: continue
		var normal = data[Mesh.ARRAY_NORMAL][i]
		if p.x<2 and normal.z<-.999: root_face = true
		if p.x>8 and normal.z>.999: tip_face = true
	assert(root_face and tip_face, "Uncapped auger blade")

func save_view(view, label):
	view.render_target_update_mode = SubViewport.UPDATE_ONCE
	await RenderingServer.frame_post_draw
	var image = view.get_texture().get_image()
	var bounds = image.get_used_rect()
	assert(bounds.has_area() and Rect2i(Vector2i.ZERO,image.get_size()).encloses(bounds.grow(3)),
		"Clipped spacecraft in %s: %s"%[label,bounds])
	if label in ["wreck","vow","tide"]:
		# OrbitPreview reserves the center 31% of the width between landing labels.
		var center = image.get_height()*.5
		var extent = maxf(center-bounds.position.y,bounds.end.y-center)
		assert(2*extent <= image.get_width()*.31,"Hull too tall for the chart: "+label)
	if not label.begins_with("spin"): print(label,": ",bounds)
	assert(image.save_png("user://smoke-fleet-%s.png"%label)==OK)
