extends "res://tools/MissionSmoke.gd"

func check_warning(model,mob,dim=false,contrast=false):
	var ring = model.get_node_or_null("WarningRing")
	if not ring:
		assert(model.find_child("BurstLens",true,false)) # Volley and strafe charge at the sensor.
		return
	var lens = root.get_camera_3d()
	var center = mob.WarningCenter
	var edge = Vector3(center.x+mob.WarningRadius,-center.y,0)
	assert(ring.visible and is_equal_approx(ring.get_instance_shader_parameter("charge"),mob.Charge))
	assert(ring.get_instance_shader_parameter("dim")==dim)
	assert(ring.get_instance_shader_parameter("contrast")==contrast)
	assert(lens.unproject_position(ring.to_global(Vector3(.5,0,0))).distance_to(lens.unproject_position(edge))<.1)
	if mob.AttackPath==Vector2.ZERO: return
	var beam = ring.get_node("AttackPath")
	assert(beam.visible and is_equal_approx(beam.get_instance_shader_parameter("charge"),mob.Charge))
	assert(beam.get_instance_shader_parameter("path") and beam.get_instance_shader_parameter("dim")==dim)
	assert(beam.get_instance_shader_parameter("contrast")==contrast)
	for end in 2:
		var p = mob.global_position+end*mob.AttackPath
		var cue = lens.unproject_position(beam.to_global(Vector3(end-.5,0,0)))
		assert(cue.distance_to(lens.unproject_position(Vector3(p.x,-p.y,0)))<.1)

func run():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var player = current_scene.get_node("Player")
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var scene = "res://scenes/enemies/BiomeMob.tscn"
	assert(actors.get_children().any(func(n): return n.scene_file_path == scene))
	player.GodMode = true
	var fixtures = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(fixtures)
	var count = fixtures.Prepare()
	assert(count == 146)
	assert(fixtures.CheckSignalColors())
	var view = root.get_camera_3d().get_parent()
	var helmet = view.get_node("Rider").find_child("Visor",true,false).get_parent()
	var shells = {"Beetle":24,"Crab":24,"Moth":25,"Bloom":25,"Fungus":26,"Ray":27,"Bell":27}
	fixtures.SetVisualOptions(false)
	fixtures.SetContrast(false)
	for i in count:
		var start = view.get_child_count()
		var mob = fixtures.SpawnPainted(i, player, actors, i%6)
		assert(fixtures.HasPaint(mob,i%6))
		var shell = view.get_child(start).get_node("Shell")
		var contact = view.get_child(start).get_node("EnemyContact")
		assert(is_equal_approx(contact.size.x,52*fixtures.BodyScale(i)))
		var sensor = shell.get_node("Sensor")
		var eye = sensor.get_node("Optic")
		assert(eye.material_override.shader.resource_path.ends_with("Optic.gdshader"))
		assert(shell.find_children("Optic","MeshInstance3D",true,false).size() == 1)
		if fixtures.BodyName(i) == "Sentry": assert(eye.scale.y > eye.scale.x)
		if fixtures.BodyName(i) in shells:
			var layer = shells[fixtures.BodyName(i)]
			assert(shell.find_children("*","MeshInstance3D",true,false).any(func(n):
				var mat = n.material_override
				if not mat is ShaderMaterial or not mat.shader.resource_path.ends_with("Enamel.gdshader"): return false
				return mat.get_shader_parameter("finish_layer") == layer))
		await frames(10)
		assert(fixtures.Warning(), mob.name)
		if DisplayServer.get_name()!="headless": check_warning(shell.get_parent(),mob)
		if i == 1: # First airborne target after a ground enemy.
			assert(helmet.rotation.z > 0.1)
		assert(sensor.transform.is_finite() and not sensor.transform.is_equal_approx(Transform3D.IDENTITY), mob.name)
		assert(fixtures.CheckSniperPort(shell), mob.name)
		assert(shell.scale.is_equal_approx(Vector3.ONE * fixtures.BodyScale(i)), mob.name)
		if fixtures.BodyName(i) == "SiegeWalker":
			assert(shell.get_node("Left").position.x < 0 and shell.get_node("Right").position.x > 0)
		var ready = shell.transform
		var sensor_ready = sensor.transform
		await frames(9)
		assert(shell.transform.is_finite() and not shell.transform.is_equal_approx(ready),mob.name)
		assert(not sensor.transform.is_equal_approx(sensor_ready),mob.name)
		# Measure the attack at release or touchdown. A recovering flyer can
		# already be back at its starting point by the end of the time limit.
		for tick in 75:
			if not fixtures.Attacking(): break
			await physics_frame
		assert(fixtures.Resolved(), fixtures.AttackReport())
		mob.queue_free()
		await frames(2)
	var index = view.get_child_count()
	var interrupt = fixtures.Spawn(0, player, actors)
	var chassis = view.get_child(index).get_node("Shell")
	var optic = chassis.get_node("Sensor/Optic")
	await frames(10)
	assert(fixtures.Warning())
	assert(interrupt.Charge>0 and optic.get_instance_shader_parameter("windup")==interrupt.Charge)
	paused = true
	await capture("ram-warning")
	paused = false
	fixtures.SetFeedback(false,true)
	fixtures.SetContrast(true)
	await physics_frame
	if DisplayServer.get_name()!="headless": check_warning(chassis.get_parent(),interrupt,true,true)
	paused = true
	await capture("ram-contrast")
	paused = false
	fixtures.SetVisualOptions(false)
	fixtures.SetContrast(false)
	var loaded = absf(chassis.position.x)
	interrupt.TakeDamage(1, player)
	assert(not fixtures.Warning())
	# The warning clears on the first frame while the chassis eases back.
	await physics_frame
	assert(optic.get_instance_shader_parameter("windup")==0.)
	assert(not chassis.get_parent().get_node("WarningRing").visible)
	assert(absf(chassis.position.x)>0 and absf(chassis.position.x)<loaded)
	await frames(17)
	assert(not fixtures.Resolved())
	interrupt.queue_free()
	var blade = fixtures.ThrowAtFloor(player, actors)
	var origin = blade.position
	await frames(6)
	assert(blade.position.y > origin.y)
	await frames(18)
	assert(is_instance_valid(blade) and blade.position.y < origin.y)
	assert(fixtures.CheckFormation(actors))
	await frames(4)
	await capture("packs")
	await finish("MOB SMOKE PASSED")
