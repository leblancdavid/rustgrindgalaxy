extends "res://tools/MissionSmoke.gd"

# A mirrored wing must still carry its print out from the hinge, on
# the same mesh as its partner. Check both local axes before posing.
func check_wings(shell, design):
	var halves = []
	for joint in ["Left","Right"]:
		for part in shell.get_node(joint).get_children():
			var ink = part.get_instance_shader_parameter("panel_print")
			if ink is Vector3 and ink.x == design: halves.append(part)
	assert(halves.size()==2 and halves[0].mesh==halves[1].mesh)
	for axis in [0,1]:
		var up = halves[1].basis[axis]
		assert(halves[0].basis[axis].is_equal_approx(Vector3(up.x,-up.y,up.z)))

func check_markings(shells):
	check_wings(shells.Moth,29)
	check_wings(shells.Ray,30)
	# Petals, ribs, wing cases, gun jackets and fan covers.
	for spec in [["Bloom",31,7],["Bell",32,1],["Beetle",33,1],["Cannon",34,1],["Carrier",35,2]]:
		var count = 0
		for part in shells[spec[0]].find_children("*","MeshInstance3D",true,false):
			var ink = part.get_instance_shader_parameter("panel_print")
			if ink is Vector3 and float(spec[1]) in [ink.x,ink.y,ink.z]: count += 1
		assert(count==spec[2],"%s: expected %d markings, found %d" % [spec[0],spec[2],count])
	for body in ["Mask","Idol"]:
		var plate = shells[body].get_node("Fittings")
		assert(plate.mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2].has(Vector2(36,0)),body)

# Keep every 60 Hz pose so adjacent links on the tracks stay distinguishable.
func record_motion(shells, mobs, fixtures, camera):
	var bodies = ["Tread","Carrier","Crab","Moth","Ray","Bell"]
	for body in shells:
		var slot = shells[body].get_parent()
		var i = bodies.find(body)
		slot.visible = i>=0
		if slot.visible:
			slot.position = Vector3((i%3-1)*68,29 if i<3 else -29,0)
	camera.size = 116
	for tick in 120:
		for body in bodies:
			var shell = shells[body]
			fixtures.PoseShell(shell,mobs[body],(tick+19)/60.0,1.0/60.0,false)
			shell.scale = Vector3.ONE
			shell.get_parent().rotation.y = -.4+.3*cos(TAU*tick/120.0)
		await capture("patrol-%03d"%tick)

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
	# CharacterGallery crops this grid at a fixed pitch. The ride's
	# perspective FOV would clip the outer rows at the gallery distance.
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 228
	camera.global_position = gallery.position + camera.global_basis.z*500
	var shells = {}
	var mobs = {}
	var ids = {}
	for i in fixtures.Prepare():
		var body = fixtures.BodyName(i)
		if shells.has(body): continue
		var start = view.get_child_count()
		var mob = fixtures.Spawn(i,player,actors)
		var model = view.get_child(start)
		var shell = model.get_node("Shell")
		var slot = Node3D.new()
		gallery.add_child(slot)
		shell.reparent(slot,false)
		var j = shells.size()
		slot.position = Vector3((j%5-2)*70, (1.5-floor(j/5.0))*57,0)
		slot.rotation.y = -.25
		shells[body] = shell
		mobs[body] = mob
		ids[body] = i
	print(shells.keys())
	assert(shells.size()==19)
	var track
	if DisplayServer.get_name()!="headless":
		check_markings(shells)
		track = shells.Tread.get_node("Fittings")
		var tags = track.mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
		for link in 18: assert(tags.has(Vector2(0,-1-link)))
		assert(track.get_instance_shader_parameter("tread")==Vector4(-2,-7,3.2,0))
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
		for body in shells:
			fixtures.PoseShell(shells[body],mobs[body],step/60.0,1.0/60.0,false)
			shells[body].scale = Vector3.ONE
		for body in hinges:
			var shell = shells[body]
			for path in hinges[body]:
				var joint = shell.get_node(path)
				var hub = hinges[body][path]
				assert((joint.transform*hub).is_equal_approx(hub),body)
				if step == 1: motion[joint] = joint.rotation.z
				if step == 18: assert(not is_equal_approx(motion[joint],joint.rotation.z))
		if track:
			var roll = shells.Tread.get_node("DriveWheel").rotation.z
			var links = track.get_instance_shader_parameter("tread").w
			assert(abs(wrapf(links+roll*8/TAU,-.5,.5))<.0001)
		for body in ["Moth","Ray"]:
			var fold = shells[body].get_node("Left").basis.y.z
			assert(is_equal_approx(fold,-shells[body].get_node("Right").basis.y.z))
			if step == 1: motion[body] = fold
			if step == 18: assert(not is_equal_approx(fold,motion[body]))
		if step in [6,12,18]:
			await capture("mob-motion-"+str(step))
	if "--motion" in OS.get_cmdline_user_args() and track:
		await record_motion(shells,mobs,fixtures,camera)
		paused = false
		await finish("PATROL MOTION PASSED")
		return
	# Cancel one tick of travel while the fixture still supplies drive speed.
	# With no displacement the wheel must hold its angle.
	var wheel = shells.Tread.get_node("DriveWheel")
	var angle = wheel.rotation.z
	var phase = track.get_instance_shader_parameter("tread").w if track else 0
	mobs.Tread.global_position -= mobs.Tread.velocity/60.0
	fixtures.PoseShell(shells.Tread,mobs.Tread,19.0/60.0,1.0/60.0,false)
	assert(is_equal_approx(wheel.rotation.z,angle))
	if track: assert(track.get_instance_shader_parameter("tread").w==phase)
	for body in ["Moth","Ray"]:
		fixtures.PoseShell(shells[body],mobs[body],1.0,1.0/60.0,true)
		for side in ["Left","Right"]:
			assert(shells[body].get_node(side).basis.z.is_equal_approx(Vector3.BACK))
	for body in hinges:
		fixtures.PoseShell(shells[body],mobs[body],1.0,1.0/60.0,true)
		for path in hinges[body]:
			var joint = shells[body].get_node(path)
			var pose = joint.transform
			fixtures.PoseShell(shells[body],mobs[body],2.0,1.0/60.0,true)
			assert(joint.transform.is_equal_approx(pose))
	if track: assert(is_zero_approx(track.get_instance_shader_parameter("tread").w))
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
				var armor = shell.get_node("Sensor/Fittings").mesh
				assert(not sets.has(armor))
				sets[armor] = row
	await capture("mob-paint")
	var extra = view.get_child_count()
	fixtures.SpawnPainted(ids["Tread"],player,actors,0)
	assert(sets[view.get_child(extra).get_node("Shell/Sensor/Fittings").mesh] == 0)
	paused = false
	await finish("MOB GALLERY PASSED")
