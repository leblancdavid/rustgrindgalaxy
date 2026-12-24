extends "res://tools/MissionSmoke.gd"

# Photograph the mission shells at equal scale, without the HUD or telegraphs.
func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	root.add_child(route)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	var player = current_scene.get_node("Player")
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var fixtures = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(fixtures)
	var camera = root.get_camera_3d()
	var view = camera.get_parent()
	paused = true
	for layer in current_scene.find_children("*","CanvasLayer",true,false):
		layer.visible = false
	var gallery = Node3D.new()
	current_scene.add_child(gallery)
	gallery.position = Vector3(0,5000,0)
	camera.size = 196
	camera.global_position = gallery.position + camera.global_basis.z*500
	var seen = []
	var samples = []
	for i in fixtures.Prepare():
		var body = fixtures.BodyName(i)
		if seen.has(body): continue
		var start = view.get_child_count()
		var mob = fixtures.Spawn(i,player,actors)
		var model = view.get_child(start)
		var shell = model.get_node("Shell")
		var slot = Node3D.new()
		gallery.add_child(slot)
		shell.reparent(slot,false)
		var j = seen.size()
		slot.position = Vector3((j%5-2)*61, (1.5-floor(j/5.0))*49,0)
		slot.rotation.y = -.25
		samples.append([shell,mob])
		seen.append(body)
	print(seen)
	assert(seen.size()==19)
	await capture("mob-gallery")
	for step in range(1,19):
		for pair in samples:
			fixtures.PoseShell(pair[0],pair[1],step/60.0,1.0/60.0)
			pair[0].scale = Vector3.ONE
		if step in [6,12,18]:
			await capture("mob-motion-"+str(step))
	paused = false
	await finish("MOB GALLERY PASSED")
