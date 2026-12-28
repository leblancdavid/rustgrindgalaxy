extends "res://tools/RouteSmoke.gd"

func marked(body):
	return body.find_children("*","MeshInstance3D",true,false).filter(func(part):
		var state = part.get_instance_shader_parameter("impact_state")
		return state != null and state.x>0)

func compare(label,region,minimum):
	var a = Image.load_from_file("user://smoke-"+label+"-off.png")
	var b = Image.load_from_file("user://smoke-"+label+"-on.png")
	check_pixels(label,a,b,region,minimum)

func check_pixels(label,a,b,region,minimum):
	var changed = 0
	for y in range(region.position.y,region.end.y,2):
		for x in range(region.position.x,region.end.x,2):
			var delta = a.get_pixel(x,y)-b.get_pixel(x,y)
			if maxf(absf(delta.r),maxf(absf(delta.g),absf(delta.b)))>.04: changed+=1
	print(label,": ",changed," changed samples")
	assert(changed>minimum,label)

func check_sparks(mesh):
	# Both impact debris and rail spray use the tapered Spark brush.
	assert(mesh.get_surface_count()==1)
	var sparks = 0
	for uv in mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]:
		if is_equal_approx(uv.x,9): sparks+=1
	assert(sparks>=6 and sparks%6==0)

# Keep the sun, ambient occlusion, contact decals and all geometry visible.
# Each actor and the crate must change the light reaching the deck.
func check_shadows(subjects,deck):
	paused = true
	await capture("cast-shadow-on")
	var lit = root.get_texture().get_image()
	var all_parts = []
	for subject in subjects:
		var parts = subject.find_children("*","GeometryInstance3D",true,false).filter(func(mesh):
			return mesh.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_ON)
		assert(not parts.is_empty())
		for mesh in parts: mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		await RenderingServer.frame_post_draw
		check_pixels(str(subject.name)+" shadow",lit,root.get_texture().get_image(),deck,25)
		for mesh in parts: mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
		all_parts.append_array(parts)
	for mesh in all_parts: mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	await capture("cast-shadow-off")
	compare("cast-shadow",deck,100)
	for mesh in all_parts: mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	paused = false

func check_steps(raider,model):
	# The disabled actor still has a knockback velocity from the earlier hit.
	var legs = [model.get_node("LeftLeg"),model.get_node("RightLeg")]
	var rest = legs[0].transform
	raider.velocity.x = 54
	await frames(12)
	assert(legs[0].transform.is_equal_approx(rest))
	var lifted = [false,false]
	for step in 42:
		raider.position.x += .9
		await physics_frame
		var planted = false
		for side in 2:
			var pose = legs[side].transform*legs[side].get_node("Boot").transform
			var heel = (pose*Vector3(-3.5,-3,0)).y
			var toe = (pose*Vector3(5.5,-3,0)).y
			var y = minf(heel,toe)
			assert(y>-.001)
			if y<.001 and absf(toe-heel)<.001: planted = true
			if y>1.6: lifted[side] = true
		assert(planted)
	assert(lifted[0] and lifted[1])

# Toggle one contributor at a time, with identical camera, particles and poses.
func compare_light(rig,label,region):
	paused = true
	rig.hide()
	await capture(label+"-off")
	rig.show()
	await capture(label+"-on")
	compare(label,region,55)
	paused = false

# Optional close-ups. Use the live controller for the touchdown, cast and
# rail catch. Move the disabled patrol at a fixed speed for the stride shot.
func record_lighting(camera,player,kit,options,origin):
	var mark = dummy(player,Vector2.ZERO,1000)
	for take in 4:
		player.ResetTransientState()
		player.position = origin
		player.velocity = Vector2.ZERO
		mark.position = origin+Vector2(46 if take==0 else 83,0)
		await frames(42)
		camera.size = 122
		camera.position = Vector3(origin.x+41,-origin.y+19,0)+camera.basis.z*520
		match take:
			0:
				camera.position.y += 14
				player.position.y -= 40
				player.velocity.y = 158
			1:
				player.GodMode = false
				var life = player.Life
				player.ReceiveHit(1,mark,false,false,true)
				assert(options.HitFrom(player,mark,0,1))
				assert(player.Life<life)
				await frames(16)
			2:
				player.GodMode = true
				assert(kit.EquipEffect(player,0)=="flamethrower")
				await frames(260) # Let the previous marks finish fading.
				mark.position = origin+Vector2(221,0)
				camera.size = 178
				camera.position = Vector3(origin.x+110,-origin.y+54,0)+camera.basis.z*520
				# Give the Kickflip time to complete before lighting the deck on landing.
				Input.action_press("ride_jump")
				await frames(19)
				Input.action_release("ride_jump")
			3:
				kit.EquipForm(player,"Grind",0,false)
				var rail = load("res://scenes/world/GrindRail.tscn").instantiate()
				rail.Width = 510
				rail.position = origin+Vector2(138,-95)
				rail.rotation = -.08
				current_scene.add_child(rail)
				player.position = rail.position+Vector2(-149,-9)
				player.velocity = Vector2(258,119)
				Input.action_press("grind")
		var hull = mark.CurrentHealth
		for tick in 60:
			if take==0: mark.position.x += .9
			if take==2:
				if tick==3: Input.action_press("trick_flip")
				if tick==6: Input.action_release("trick_flip")
			if take==3 and player.IsGrinding:
				# Lean into the slope, then correct against the live balance drift.
				var lean = .36 if tick<25 else -.25 if tick<45 else 0.
				hold("ui_left",player.GrindBalance>lean+.05)
				hold("ui_right",player.GrindBalance<lean-.05)
			if tick%2==0:
				if take==3:
					await RenderingServer.frame_pre_draw
					camera.position = Vector3(player.position.x-17,-player.position.y+14,0)+camera.basis.z*520
					camera.force_update_transform()
				await motion_frame("lighting",take,tick)
			await physics_frame
		if take==0: assert(player.is_on_floor())
		if take==2: assert(mark.CurrentHealth<hull and player.LastLandingPerfect)
		if take==3: assert(player.IsGrinding)
	for action in ["grind","ui_left","ui_right"]: Input.action_release(action)

func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	var kit = load("res://tools/TrickFixtures.cs").new()
	var options = load("res://tools/MobFixtures.cs").new()
	for node in [route,kit,options]: root.add_child(node)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	options.SetVisualOptions(false)
	var player = current_scene.get_node("Player")
	var ride_camera = root.get_camera_3d()
	var view = ride_camera.get_parent()
	var body = view.get_node("Rider")
	var rig = view.get_node("CombatLighting")
	var sun = view.get_node("MissionLighting/PlanetSun")
	var sky = view.get_node("MissionLighting/PlanetSky").environment
	var rendered = DisplayServer.get_name()!="headless"
	assert(sun.shadow_enabled and sun.directional_shadow_mode == DirectionalLight3D.SHADOW_ORTHOGONAL)
	assert(sky.glow_enabled and sky.get_glow_level(0)>sky.get_glow_level(3) and sky.get_glow_level(5)==0)
	for name in ["AttackGeometry","ImpactGeometry","SmokeGeometry","EnergyBoard"]:
		assert(view.get_node(name).cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
	for layer in current_scene.find_children("*","CanvasLayer",true,false): layer.visible = false
	for enemy in get_nodes_in_group("mobs"): enemy.process_mode = Node.PROCESS_MODE_DISABLED
	player.position.x = 262
	await frames(75)
	assert(player.is_on_floor())
	var origin = player.position
	var index = view.get_child_count()
	var victim = dummy(player,Vector2(83,0),1000)
	var target = view.get_child(index)
	var contact = target.get_node("EnemyContact")
	# A second untouched raider uses the same cached paint and hardware.
	index = view.get_child_count()
	var twin = dummy(player,Vector2(540,0),1000)
	var untouched = view.get_child(index)
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = 122
	lens.rotation_degrees.x = -13
	current_scene.add_child(lens)
	lens.position = Vector3(player.position.x+41,-player.position.y+19,0)+lens.basis.z*520
	lens.current = true
	await frames(6)
	var screen = root.size
	var deck = Rect2i(screen.x*.12,screen.y*.605,screen.x*.76,screen.y*.11)
	if rendered:
		var crate = load("res://scripts/world/LootProp.cs").new()
		crate.Initialize(0,30,24,1,1,5)
		crate.position = player.position+Vector2(41,-12)
		crate.process_mode = Node.PROCESS_MODE_DISABLED
		index = view.get_child_count()
		victim.get_parent().add_child(crate)
		var container = view.get_child(index).get_node("Intact")
		await frames(2)
		await check_shadows([body,target,container],deck)
		crate.queue_free()
		await frames(2)
	var hp = player.Life
	player.ReceiveHit(1,victim,false,false,true)
	assert(options.HitFrom(player,victim,0,1))
	await frames(3)
	assert(player.Life<hp)
	assert(contact.top_level and contact.global_basis.is_equal_approx(Basis.IDENTITY))
	assert(absf(contact.global_position.x-victim.global_position.x)<.01)
	assert(absf(target.position.x-victim.global_position.x)>1.5)
	var suit = marked(body)
	var plates = marked(target)
	assert(not suit.is_empty() and not plates.is_empty())
	assert(marked(untouched).is_empty())
	assert(untouched.find_children("*","MeshInstance3D",true,false).any(func(mesh):
		return mesh.material_override==plates[0].material_override))
	twin.queue_free()
	for part in suit+plates:
		var state = part.get_instance_shader_parameter("impact_state")
		assert(is_equal_approx(state.x,.62) and is_equal_approx(state.y,.6) and state.z==1)
		assert(part.material_override.get_shader_parameter("impact_map").get_width()==256)
		assert(part.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_ON)
	var print_axis = suit[0].get_instance_shader_parameter("impact_u")
	if rendered:
		check_sparks(view.get_node("ImpactGeometry").mesh)
		await compare_light(rig,"strike-light",deck)
	options.SetFeedback(false,true)
	await frames(2)
	assert(suit[0].get_instance_shader_parameter("impact_state").y==0)
	assert(rig.get_children().all(func(light):return not light.visible))
	options.SetFeedback(false,false)
	# A spark that bounces off the deck can still light it after the initial flash.
	var ricochet = false
	for tick in 36:
		await physics_frame
		for lamp in rig.get_children():
			if lamp.visible and lamp.omni_range==37 and lamp.light_energy>0:
				ricochet = true
	assert(ricochet)
	assert(suit[0].get_instance_shader_parameter("impact_u")==print_axis)
	await capture("wear-hot")
	await frames(43)
	var warm = suit[0].get_instance_shader_parameter("impact_state")
	assert(warm.y>0 and warm.y<.2)
	await frames(31)
	var cooled = suit[0].get_instance_shader_parameter("impact_state")
	assert(cooled.y==0 and cooled.x>.58)
	await capture("wear-cold")
	if rendered:
		# Compare the cooled texture with the pristine material, keeping
		# recoil, sun, smoke and the raider's health variant unchanged.
		paused = true
		for part in suit+plates: part.set_instance_shader_parameter("impact_state",Vector3.ZERO)
		await capture("scorch-off")
		for part in suit+plates:
			part.set_instance_shader_parameter("impact_state",cooled)
		await capture("scorch-on")
		compare("scorch",Rect2i(screen.x*.05,screen.y*.32,screen.x*.28,screen.y*.3),90)
		compare("scorch",Rect2i(screen.x*.59,screen.y*.33,screen.x*.23,screen.y*.3),90)
		paused = false
	await frames(146)
	for part in suit+plates:
		var state = part.get_instance_shader_parameter("impact_state")
		assert(state.x>.08 and state.x<.22 and state.y==0)
	await capture("wear-fade")
	await frames(94)
	assert(marked(body).is_empty() and marked(target).is_empty())
	await capture("wear-clear")
	await check_steps(victim,target)
	# A tight cluster of loot spends one spare fixture light; collecting
	# the last piece must release it immediately.
	var drops = []
	var lamps = view.get_node("MissionLighting").find_children("*","OmniLight3D",false,false)
	# Keep the cluster outside the full kit's automatic tractor reach.
	var x = player.position.x+player.AttractionRadius+12
	var nearby = func(light): return light.visible and light.omni_range==36 and absf(light.position.x-x)<8
	for i in 3:
		var drop = load("res://scenes/world/MineralPickup.tscn").instantiate()
		drop.position = Vector2(x+i*3,player.position.y-47)
		current_scene.add_child(drop)
		drops.append(drop)
	await frames(3)
	assert(lamps.filter(nearby).size()==1)
	for drop in drops: drop.queue_free()
	await frames(2)
	assert(not lamps.any(nearby))
	# Leave enough space for the middle of a sustained cast to light
	# the deck beyond the reach of both the muzzle and the impact.
	player.GodMode = true
	player.ResetTransientState()
	assert(kit.EquipEffect(player,0)=="flamethrower")
	victim.position = player.position+Vector2(250,0)
	lens.size = 190
	lens.position = Vector3(player.position.x+125,-player.position.y+20,0)+lens.basis.z*520
	player.position.y -= 32
	player.velocity = Vector2.ZERO
	await frames(3)
	assert(not player.is_on_floor())
	var hull = victim.CurrentHealth
	Input.action_press("trick_flip")
	await frames(8)
	Input.action_release("trick_flip")
	assert(player.IsFlipping and victim.CurrentHealth<hull)
	var center = player.position.x+125
	assert(rig.get_children().any(func(lamp):return lamp.visible and absf(lamp.position.x-center)<57))
	if rendered:
		var middle = Rect2i(screen.x*.46,screen.y*.585,screen.x*.08,screen.y*.053)
		await compare_light(rig,"flame-light",middle)
	await frames(60)
	lens.size = 122
	# An empty grind kit isolates the sparks from on-entry abilities.
	player.ResetTransientState()
	kit.EquipForm(player,"Grind",0,false)
	var rail = load("res://scenes/world/GrindRail.tscn").instantiate()
	rail.Width = 380
	rail.position = player.position+Vector2(70,-55)
	index = view.get_child_count()
	current_scene.add_child(rail)
	var edge = view.get_child(index).find_child("GrindEdge",true,false)
	assert(edge.layers & view.get_node("RiderContact").cull_mask)
	player.position = rail.position-Vector2(86,14)
	player.velocity = Vector2(210,130)
	Input.action_press("grind")
	await frames(19)
	assert(player.IsGrinding)
	lens.position = body.position+Vector3(-16,-4,0)+lens.basis.z*520
	await frames(2)
	var lit = rig.get_children().filter(func(light):return light.visible)
	assert(lit.size()==1 and lit[0].light_energy>4)
	assert(kit.GrindLightAligned(view,lit[0]))
	if rendered:
		check_sparks(view.get_node("AttackGeometry").mesh)
		var region = Rect2i(screen.x*.19,screen.y*.36,screen.x*.6,screen.y*.46)
		await compare_light(rig,"rail-light",region)
		paused = true
		sky.glow_enabled = false
		await capture("rail-glow-off")
		sky.glow_enabled = true
		await capture("rail-glow-on")
		compare("rail-glow",region,125)
		paused = false
	# Switch back to the moving perspective camera and verify contact again.
	ride_camera.current = true
	await frames(3)
	assert(player.IsGrinding and lit[0].visible and kit.GrindLightAligned(view,lit[0]))
	lens.current = true
	options.SetFeedback(false,true)
	await frames(3)
	assert(player.IsGrinding and rig.get_children().all(func(light):return not light.visible))
	Input.action_release("grind")
	options.SetVisualOptions(false)
	if rendered and "--motion" in OS.get_cmdline_user_args():
		rail.queue_free()
		victim.queue_free()
		await record_lighting(lens,player,kit,options,origin)
	for node in [route,kit,options]: node.queue_free()
	await finish("LIGHTING SMOKE PASSED")
