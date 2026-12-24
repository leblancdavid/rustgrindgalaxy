extends "res://tools/MissionSmoke.gd"

# A second camera isolates live mission effects above the track.
func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	root.add_child(route)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	var player = current_scene.get_node("Player")
	player.GodMode = true
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var fixtures = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(fixtures)
	fixtures.SetVisualOptions(false)
	var view = root.get_camera_3d().get_parent()
	var camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 152
	camera.rotation_degrees.x = -13
	camera.position = Vector3(0,5000,0) + camera.basis.z*500
	current_scene.add_child(camera)
	camera.current = true
	for layer in current_scene.find_children("*","CanvasLayer",true,false):
		layer.visible = false
	var carrier = fixtures.Prepare()-1
	assert(fixtures.BodyName(carrier)=="Carrier")
	var units = []
	var plates = []
	for i in 3:
		var index = view.get_child_count()
		var unit = fixtures.Spawn(carrier,player,actors)
		plates.append(view.get_child(index).get_node("Shell").get_child(0))
		unit.global_position = Vector2((i-1)*86,-5020)
		unit.process_mode = Node.PROCESS_MODE_DISABLED
		if i: unit.TakeDamage(i*2,player)
		units.append(unit)
	var shots = []
	for i in 5:
		var index = view.get_child_count()
		fixtures.SampleShot(actors,Vector2((i-2)*50-10,-4960),i,player)
		shots.append(view.get_child(index))
	await frames(4)
	assert(plates[0].material_override != plates[1].material_override)
	assert(plates[1].material_override.get_shader_parameter("damage") < plates[2].material_override.get_shader_parameter("damage"))
	for i in 5:
		assert(shots[i].get_child(0).get_child_count() == [0,2,4,4,2][i])
	await capture("armor")
	for i in [0,2]:
		fixtures.SetVisualOptions(i==2)
		var start = view.get_child_count()
		units[i].TakeDamage(99,player)
		var burst = view.get_child(start)
		# Death can spawn loot first. Locate the new 3D explosion by script.
		for j in range(start,view.get_child_count()):
			var node = view.get_child(j)
			if node.get_script() and node.get_script().resource_path.ends_with("BreakupModel.cs"):
				burst = node
		assert(burst.get_child_count()==(7 if i==0 else 3))
		units[i] = burst
	fixtures.SetVisualOptions(false)
	var rig = view.get_node("CombatLighting")
	var lights = rig.get_children()
	assert(lights.size() == 4)
	await frames(5)
	assert(lights.filter(func(l): return l.visible and l.position.y > 4900).size() == 1)
	await capture("breakup")
	await frames(9)
	await capture("debris")
	await frames(25)
	assert(not units[0].visible and not units[2].visible)
	await frames(32)
	assert(not is_instance_valid(units[0]) and not is_instance_valid(units[2]))
	# Hold the same frame with and without reflected light on the actual track.
	camera.current = false
	var blast = preload("res://scenes/effects/ExplosionEffect.tscn")
	for x in [50,55,2400]:
		var effect = blast.instantiate()
		actors.add_child(effect)
		effect.global_position = player.global_position + Vector2(x,-23)
	await frames(5)
	assert(lights.filter(func(l): return l.visible).size() == 1)
	assert(abs(lights[0].position.x-player.global_position.x-50) < 6)
	if DisplayServer.get_name() != "headless":
		paused = true
		rig.hide()
		await capture("combat-ambient")
		rig.show()
		await capture("combat-lit")
		paused = false
	for x in [-120,-50,125,190,255]:
		var effect = blast.instantiate()
		actors.add_child(effect)
		effect.global_position = player.global_position + Vector2(x,-23)
	await frames(3)
	var energy = 0.0
	for light in lights:
		assert(light.visible and not light.shadow_enabled)
		energy += light.light_energy
	assert(energy <= 18.001)
	assert(lights.any(func(l): return abs(l.position.x-player.global_position.x-50) < 6))
	fixtures.SetVisualOptions(true)
	await frames(3)
	assert(lights.all(func(l): return not l.visible))
	await frames(36)
	fixtures.SetVisualOptions(false)
	await frames(2)
	assert(lights.all(func(l): return not l.visible))
	await finish("COMBATART SMOKE PASSED")
