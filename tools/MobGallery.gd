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
	# Allow the rotor and wings to sweep without entering the next row.
	camera.size = 228
	camera.global_position = gallery.position + camera.global_basis.z*500
	var seen = []
	var samples = []
	var ids = {}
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
		slot.position = Vector3((j%5-2)*70, (1.5-floor(j/5.0))*57,0)
		slot.rotation.y = -.25
		samples.append([shell,mob])
		seen.append(body)
		ids[body] = i
	print(seen)
	assert(seen.size()==19)
	await capture("mob-gallery")
	var hinges = {
		"Tread":{"RearWheel":Vector3(-10,-7,0),"DriveWheel":Vector3(-2,-7,0),"FrontWheel":Vector3(6,-7,0)},
		"Crab":{"LeftClaw":Vector3(-15,3,0),"RightClaw":Vector3(15,3,0)},
		"Carrier":{"Left/PortFan":Vector3(-15,4,0),"Right/StarboardFan":Vector3(15,4,0)},
		"Bell":{"Tail/TailTip":Vector3(0,-8,0)},
		"Serpent":{"Tail/TailTip":Vector3(-6,6*sin(3.3),0)}
	}
	var motion = {}
	for step in range(1,19):
		for pair in samples:
			fixtures.PoseShell(pair[0],pair[1],step/60.0,1.0/60.0,false)
			pair[0].scale = Vector3.ONE
		for body in hinges:
			var shell = samples[seen.find(body)][0]
			for path in hinges[body]:
				var joint = shell.get_node(path)
				var hub = hinges[body][path]
				assert((joint.transform*hub).is_equal_approx(hub),body)
				if step == 1: motion[joint] = joint.rotation.z
				if step == 18: assert(not is_equal_approx(motion[joint],joint.rotation.z))
		if step in [6,12,18]:
			await capture("mob-motion-"+str(step))
	# Cancel one tick of travel while the fixture still supplies drive speed.
	# With no displacement the wheel must hold its angle.
	var tread = samples[seen.find("Tread")]
	var wheel = tread[0].get_node("DriveWheel")
	var angle = wheel.rotation.z
	tread[1].global_position -= tread[1].velocity/60.0
	fixtures.PoseShell(tread[0],tread[1],19.0/60.0,1.0/60.0,false)
	assert(is_equal_approx(wheel.rotation.z,angle))
	for body in hinges:
		var pair = samples[seen.find(body)]
		fixtures.PoseShell(pair[0],pair[1],1.0,1.0/60.0,true)
		for path in hinges[body]:
			var joint = pair[0].get_node(path)
			var pose = joint.transform
			fixtures.PoseShell(pair[0],pair[1],2.0,1.0/60.0,true)
			assert(joint.transform.is_equal_approx(pose))
	gallery.hide()
	# Test swatches only: the same six mineral colors across unrelated rigs.
	var grid = Node3D.new()
	current_scene.add_child(grid)
	grid.position = gallery.position
	camera.size = 264
	var bodies = ["Tread","Wing","Crab","Beetle","Fungus","Bell","Carrier"]
	var sets = {}
	for row in 6:
		for col in bodies.size():
			var start = view.get_child_count()
			var mob = fixtures.SpawnPainted(ids[bodies[col]],player,actors,row)
			assert(fixtures.HasPaint(mob,row))
			var shell = view.get_child(start).get_node("Shell")
			shell.reparent(grid,false)
			shell.position = Vector3((col-3)*61,(2.5-row)*44,0)
			shell.rotation.y = -.25
			if col == 0:
				var armor = shell.get_node("Sensor").get_children().back().mesh
				assert(not sets.has(armor))
				sets[armor] = row
	await capture("mob-paint")
	var extra = view.get_child_count()
	fixtures.SpawnPainted(ids["Tread"],player,actors,0)
	assert(sets[view.get_child(extra).get_node("Shell/Sensor").get_children().back().mesh] == 0)
	paused = false
	await finish("MOB GALLERY PASSED")
