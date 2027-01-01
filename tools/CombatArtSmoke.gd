extends "res://tools/MissionSmoke.gd"

# The geometry behind the models should still be visible in front of the
# distant sky and hills. Isolate it without advancing the simulation.
func check_smoke(layer):
	if DisplayServer.get_name()=="headless": return
	paused = true
	await RenderingServer.frame_post_draw
	var with_smoke = root.get_texture().get_image()
	layer.hide()
	await RenderingServer.frame_post_draw
	var clear = root.get_texture().get_image()
	layer.show()
	paused = false
	var changed = 0
	for y in range(0,clear.get_height(),4):
		for x in range(0,clear.get_width(),4):
			var delta = with_smoke.get_pixel(x,y)-clear.get_pixel(x,y)
			if maxf(absf(delta.r),maxf(absf(delta.g),absf(delta.b)))>.045: changed+=1
	print("Smoke comparison: ",changed," visible samples")
	assert(changed>120)

# A single Start socket isolates the release from the next pulse or completion.
# Kiln Plating has no target here: all filings and smoke must come from the suit.
func check_casts(camera,player,fixtures,view,record):
	var kit = load("res://tools/TrickFixtures.cs").new()
	current_scene.add_child(kit)
	var debris = view.get_node("ImpactGeometry").mesh
	var smoke = view.get_node("SmokeGeometry").mesh
	var rendered = DisplayServer.get_name()!="headless"
	var ids = ["ice_lance","kiln_plating","rocket_kick","overcharger","cinder_mortar"]
	player.GravityScale = .001
	for take in range(ids.size()+2):
		var active: String = ids[take] if take<ids.size() else "kiln_plating"
		var steady = take==ids.size()
		var dim = take==ids.size()+1
		fixtures.SetFeedback(steady,dim)
		player.ResetTransientState()
		kit.EquipGuard(player,active,"",false)
		player.position = Vector2(450,-295)
		player.velocity = Vector2.ZERO
		await frames(29)
		assert(debris.get_surface_count()==0 and smoke.get_surface_count()==0,active)
		var aimed = active in ["ice_lance","cinder_mortar"]
		var target = dummy(player,Vector2(139,0),500) if aimed else null
		camera.size = 185 if active=="cinder_mortar" else 141 if aimed or active=="rocket_kick" else 111
		var offset = Vector3(72 if aimed else 0,5 if active=="cinder_mortar" else 23,0)
		camera.position = Vector3(player.position.x,-player.position.y,0)+offset+camera.basis.z*500
		for tick in 60:
			if tick==4: Input.action_press("trick_grab")
			if tick==9: Input.action_release("trick_grab")
			if record and take<ids.size() and tick%2==0: await motion_frame("cast",take,tick)
			await physics_frame
			# Only Ice Lance has hit anything yet. Check the other four
			# emitters before mortar touchdown, including the smokeless arcs.
			if tick==16 and active!="ice_lance":
				assert(debris.get_surface_count()==int(not steady),active)
				assert(smoke.get_surface_count()==int(not steady and active!="overcharger"),active)
				if rendered and not steady:
					if smoke.get_surface_count():
						assert(smoke.surface_get_material(0).get_shader_parameter("dim")==dim)
					assert(debris.surface_get_material(0).get_shader_parameter("dim")==dim)
					var brushes = debris.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
					assert(Array(brushes).any(func(uv): return is_equal_approx(uv.x,9)),active)
			if tick==11 and aimed:
				assert((target.CurrentHealth<500)==(active=="ice_lance"))
		if aimed:
			assert(target.CurrentHealth<500)
			target.queue_free()
	fixtures.SetVisualOptions(false)
	kit.queue_free()

# Optional live reference: a second of each cast or destruction at 60 Hz.
func record_impacts(camera,player,fixtures,actors,carrier):
	var kit = load("res://tools/TrickFixtures.cs").new()
	current_scene.add_child(kit)
	player.GravityScale = .001
	for take in 4:
		player.ResetTransientState()
		player.position = Vector2(450,-295)
		player.velocity = Vector2.ZERO
		if take<3:
			var active = kit.EquipEffect(player,[0,12,24][take])
			assert(active==["flamethrower","acid_spit","ice_lance"][take])
		await frames(64)
		var target
		if take<3:
			target = dummy(player,Vector2(133,0),1000)
		else:
			target = fixtures.Spawn(carrier,player,actors)
			target.process_mode = Node.PROCESS_MODE_DISABLED
			target.position = player.position+Vector2(94,-21)
			target.TakeDamage(4,player)
			await frames(20)
		camera.size = 132 if take<3 else 123
		camera.position = Vector3(player.position.x+(67 if take<3 else 55),-player.position.y+28,0)+camera.basis.z*500
		for tick in 60:
			if tick==4:
				if take==3: target.TakeDamage(99,player)
				else: Input.action_press("trick_flip")
			if tick==7: Input.action_release("trick_flip")
			if tick%2==0: await motion_frame("impact",take,tick)
			await physics_frame
		if take<3:
			assert(target.CurrentHealth<1000)
			target.queue_free()

# A second camera isolates live mission effects above the track.
func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	root.add_child(route)
	assert(route.PrepareGallery(root.get_node("GameState")))
	var fixtures = load("res://tools/MobFixtures.cs").new()
	fixtures.SetMissionPaint(root.get_node("GameState"),2)
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	var player = current_scene.get_node("Player")
	player.GodMode = true
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	current_scene.add_child(fixtures)
	for enemy in actors.get_children():
		if enemy.has_method("TakeDamage"): assert(fixtures.HasPaint(enemy,2))
	fixtures.SetVisualOptions(false)
	var view = root.get_camera_3d().get_parent()
	var smoke_layer = view.get_node("SmokeGeometry")
	var smoke = smoke_layer.mesh
	assert(smoke_layer.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
	var camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	# Leave space between the carriers' extended nacelles at combat scale.
	camera.size = 190
	camera.rotation_degrees.x = -13
	camera.position = Vector3(0,5000,0) + camera.basis.z*500
	current_scene.add_child(camera)
	camera.current = true
	for layer in current_scene.find_children("*","CanvasLayer",true,false):
		layer.visible = false
	var carrier = fixtures.Prepare()-1
	assert(fixtures.BodyName(carrier)=="Carrier")
	assert(fixtures.CheckTrailRates())
	# A unit can keep its own colors even on a uniformly painted mission.
	var override_index = view.get_child_count()
	var visitor = fixtures.SpawnPainted(carrier,player,actors,5)
	assert(fixtures.HasPaint(visitor,5))
	var visitor_paint = view.get_child(override_index).get_node("Shell").get_child(0).material_override
	visitor.queue_free()
	var units = []
	var plates = []
	for i in 3:
		var index = view.get_child_count()
		var unit = fixtures.Spawn(carrier,player,actors)
		assert(fixtures.HasPaint(unit,2))
		plates.append(view.get_child(index).get_node("Shell").get_child(0))
		unit.global_position = Vector2((i-1)*108,-5025)
		unit.process_mode = Node.PROCESS_MODE_DISABLED
		if i: unit.TakeDamage(i*2,player)
		units.append(unit)
	var shots = []
	var projectiles = []
	for i in 5:
		var index = view.get_child_count()
		projectiles.append(fixtures.SampleShot(actors,Vector2((i-2)*62.5-10,-4950),i,player))
		shots.append(view.get_child(index))
	await frames(4)
	assert(visitor_paint.get_shader_parameter("pigment") != plates[0].material_override.get_shader_parameter("pigment"))
	assert(plates[0].material_override != plates[1].material_override)
	assert(plates[1].material_override.get_shader_parameter("damage") < plates[2].material_override.get_shader_parameter("damage"))
	for i in 5:
		assert(shots[i].get_child(0).get_child_count() == [0,2,4,4,2][i])
	await capture("armor")
	await frames(9)
	for i in 5: assert(fixtures.CheckTrail(shots[i],i,false,false),str(i))
	assert(smoke.get_surface_count()==1)
	if DisplayServer.get_name() != "headless":
		var trails = view.get_node("ImpactGeometry").mesh
		var paint = trails.surface_get_material(0)
		assert(shots.all(func(shot): return shot.get_child(1).material_override.render_priority>paint.render_priority))
		assert(trails.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2].has(Vector2(11,0)))
		# Show the flight paths once the ten samples have filled in.
		paused = true
		var origin = camera.position
		camera.position += Vector3(32,-13,0)
		await capture("projectile-trails")
		camera.position = origin
		paused = false
	fixtures.SetFeedback(false,true)
	await frames(2)
	for i in 5: assert(fixtures.CheckTrail(shots[i],i,false,true),str(i))
	fixtures.SetFeedback(true,false)
	await frames(2)
	for i in 5: assert(fixtures.CheckTrail(shots[i],i,true,false),str(i))
	assert(smoke.get_surface_count()==0)
	fixtures.SetVisualOptions(false)
	for shot in shots: shot.hide()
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
		assert(burst.get_child(1).mesh == plates[i].mesh)
		assert(burst.get_child(1).material_override.get_shader_parameter("pigment") == plates[i].material_override.get_shader_parameter("pigment"))
		if DisplayServer.get_name() != "headless":
			# The carrier's top grille is selected per mesh instance, even on debris.
			var panel = plates[i].get_instance_shader_parameter("panel_print")
			assert(panel is Vector3 and panel.z > 0)
			assert(burst.get_child(1).get_instance_shader_parameter("panel_print") == panel)
		units[i] = burst
	fixtures.SetVisualOptions(false)
	var rig = view.get_node("CombatLighting")
	var lights = rig.get_children()
	assert(lights.size() == 6)
	await frames(5)
	assert(lights.filter(func(l): return l.visible and l.position.y > 4900).size() == 1)
	assert(smoke.get_surface_count()==1)
	var blast_top
	if DisplayServer.get_name()!="headless":
		var bounds = smoke.get_aabb()
		blast_top = bounds.end.y
		assert(bounds.is_finite() and bounds.end.x < 0 and bounds.end.z<0,str(bounds))
		var texture = smoke.surface_get_material(0).get_shader_parameter("flow_map")
		assert(texture.get_width()==256 and texture==units[0].get_child(0).material_override.get_shader_parameter("flow_map"))
		# Seven puffs at the blast, plus the first three panel trails.
		assert(smoke.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()==10*6)
	await capture("breakup")
	await frames(9)
	await capture("debris")
	await frames(25)
	assert(not units[0].visible and not units[2].visible)
	assert(smoke.get_surface_count()==1)
	if DisplayServer.get_name()!="headless":
		assert(smoke.get_aabb().end.y>blast_top+20)
	await capture("after-smoke")
	await frames(32)
	assert(not is_instance_valid(units[0]) and not is_instance_valid(units[2]))
	assert(smoke.get_surface_count()==0)
	var return_x = projectiles[2].position.x
	await frames(2)
	assert(projectiles[2].position.x<return_x and shots[2].basis.x.x<0)
	for shot in projectiles:
		if is_instance_valid(shot): shot.queue_free()
	await frames(2)
	assert(shots.all(func(shot): return not is_instance_valid(shot)))
	# Hold the same frame with and without reflected light on the actual track.
	camera.current = false
	var blast = preload("res://scenes/effects/ExplosionEffect.tscn")
	for x in [50,55,2400]:
		var effect = blast.instantiate()
		if x == 2400: effect.DamageRadius = 24
		actors.add_child(effect)
		effect.global_position = player.global_position + Vector2(x,-23)
		assert(not effect.visible and not effect.is_playing())
		assert(not effect.sprite_frames or effect.sprite_frames.get_frame_count("default") == 0)
		if x == 2400:
			var areas = effect.find_children("*","Area2D",false,false)
			assert(areas.size() == 1 and areas[0].get_child(0).shape.radius == 24)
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
	assert(energy <= 32.001)
	assert(lights.any(func(l): return abs(l.position.x-player.global_position.x-50) < 6))
	fixtures.SetVisualOptions(true)
	await frames(3)
	assert(lights.all(func(l): return not l.visible))
	await frames(36)
	fixtures.SetVisualOptions(false)
	await frames(2)
	assert(lights.all(func(l): return not l.visible))
	# Hold the simulation bodies in place and measure the visual recoil separately
	# from knockback. The attack directions alternate across the six minerals.
	for enemy in get_nodes_in_group("mobs"): enemy.process_mode = Node.PROCESS_MODE_DISABLED
	for shot in get_nodes_in_group("hostile_bullets"): shot.queue_free()
	var impacts = view.get_node("ImpactGeometry").mesh
	camera.size = 324
	camera.position = Vector3(170,185,0)+camera.basis.z*500
	camera.current = true
	var victims = []
	var shells = []
	for i in 6:
		var index = view.get_child_count()
		var victim = dummy(player,Vector2.ZERO,1000)
		victim.position = Vector2(170+(i-2.5)*94,-169)
		victims.append(victim)
		shells.append(view.get_child(index))
	await frames(40)
	assert(impacts.get_surface_count()==0)
	for mode in range(3):
		fixtures.SetFeedback(mode==1,mode==2)
		for i in 6: assert(fixtures.HitFrom(player,victims[i],i,1 if i%2==0 else -1))
		await frames(3)
		assert(impacts.get_surface_count()==1)
		assert(smoke.get_surface_count()==(0 if mode==1 else 1))
		if DisplayServer.get_name()!="headless":
			var strokes = Array(impacts.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2])
			for brush in [12,13,14]: # Umbra vortex, Lumen rays and Solar arcs.
				assert(strokes.any(func(uv): return is_equal_approx(uv.x,brush))==(mode!=1))
		if mode!=1 and DisplayServer.get_name()!="headless":
			var material = smoke.surface_get_material(0)
			assert(material.get_shader_parameter("dim")== (mode==2))
			assert(material.get_shader_parameter("flow_map")==impacts.surface_get_material(0).get_shader_parameter("flow_map"))
		for i in 6:
			var shift = (shells[i].position.x-victims[i].position.x)*(1 if i%2==0 else -1)
			assert(is_zero_approx(shift) if mode==1 else shift>1.5,str(shift))
			var plate = shells[i].get_child(0)
			var wear = plate.get_instance_shader_parameter("impact_state")
			assert(is_equal_approx(wear.x,.62 if i==0 else .82) and wear.z==i+1 and (wear.y==0)==(mode==2))
			assert(plate.material_override == shells[0].get_child(0).material_override)
		assert(lights.any(func(l): return l.visible)==(mode!=2))
		if mode==0: await capture("elements-strike")
		await frames(6)
		if mode==0:
			var shift = shells[0].position.x-victims[0].position.x
			assert(shift>0 and shift<3)
			await capture("elements-return")
			await check_smoke(smoke_layer)
		await frames(8)
		if mode==0: await capture("elements-fall")
		await frames(23)
		assert(impacts.get_surface_count()==0 and lights.all(func(l): return not l.visible))
		for i in 6: assert(is_equal_approx(shells[i].position.x,victims[i].position.x))
		if mode==0: await capture("elements-wear")
	fixtures.SetVisualOptions(false)
	# Stack a second element inside the reaction interval. Capture steam,
	# electrical arcs, inward sweeps and paired mineral trails in one view.
	for i in 6: assert(fixtures.HitFrom(player,victims[i],i,1))
	await frames(10)
	for i in 6: assert(fixtures.HitFrom(player,victims[i],[2,3,1,4,5,0][i],-1))
	await frames(7)
	assert(impacts.get_surface_count()==1 and smoke.get_surface_count()==1)
	await capture("arcade-reactions")
	await frames(64)
	assert(impacts.get_surface_count()==0)
	# A simultaneous chain kill should hit the shared limit and drain fully.
	for i in 18:
		var effect = blast.instantiate()
		effect.position = Vector2(30+i*16,-146)
		actors.add_child(effect)
	await frames(5)
	assert(smoke.get_surface_count()==1)
	if DisplayServer.get_name()!="headless":
		assert(smoke.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()==96*6)
	await frames(66)
	assert(smoke.get_surface_count()==0 and impacts.get_surface_count()==0)
	# Keep the previous recoil targets out of range of the follow-up casts.
	for victim in victims: victim.queue_free()
	var record = DisplayServer.get_name()!="headless" and "--motion" in OS.get_cmdline_user_args()
	await check_casts(camera,player,fixtures,view,record)
	if record:
		await record_impacts(camera,player,fixtures,actors,carrier)
	await finish("COMBATART SMOKE PASSED")
