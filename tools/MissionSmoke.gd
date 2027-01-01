extends SceneTree

const SAVE := "user://mission-smoke.json"
const RAIDER := preload("res://scenes/enemies/Raider.tscn")
const MENU := "Panel/Margin/Scroll/VBox/"

func _initialize():
	if not "--mission-smoke" in OS.get_cmdline_user_args():
		quit(1)
		return
	if FileAccess.file_exists(SAVE):
		DirAccess.remove_absolute(SAVE)
	start_smoke.call_deferred()

func start_smoke():
	# Saved display preferences can override Godot's command-line resolution.
	var args = OS.get_cmdline_user_args()
	if ("--1080p" in args or "--540p" in args) and DisplayServer.get_name() != "headless":
		root.mode = Window.MODE_WINDOWED
		await frames()
		root.size = Vector2i(1920,1080) if "--1080p" in args else Vector2i(960,540)
		await frames()
	await run()

func frames(count := 5):
	for i in count:
		await physics_frame

func radio_playing():
	var audio = root.get_node("GameState/Sounds")
	var player = audio.get_node_or_null("GrindRadio")
	if not player or not player.playing: return false
	assert(not player.stream_paused and player.bus == "Music")
	assert(player.stream is AudioStreamOggVorbis and not player.stream.loop)
	assert(is_equal_approx(player.pitch_scale, 1.0))
	for stem in ["Orbit", "Pulse", "Rail"]:
		assert(not audio.has_node(stem) or not audio.get_node(stem).playing)
	return true

func finish(marker):
	unload_current_scene()
	# Fixed-step windowed runs can finish while the last hit or crash is still playing.
	# Release autoload voices while the mixer and scene tree can still process them.
	for voice in root.get_node("GameState/Sounds").get_children():
		if voice is AudioStreamPlayer:
			voice.stop()
	if DisplayServer.get_name() != "headless":
		# A fixed-step run can draw all seven cleanup frames inside one
		# audio block. Let the mixer stop and release its playback handles.
		var block = AudioServer.get_time_since_last_mix() + AudioServer.get_time_to_next_mix()
		var until = Time.get_ticks_usec() + roundi(clampf(2 * block, 0, .25) * 1000000)
		while Time.get_ticks_usec() < until:
			await process_frame
	await frames(4)
	var cleanup = load("res://tools/TrickFixtures.cs").new()
	cleanup.DrainWrappers()
	cleanup.free()
	await frames(3)
	print(marker)
	quit()

func capture(label):
	if DisplayServer.get_name() != "headless":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("user://smoke-" + label + ".png")
		print(ProjectSettings.globalize_path("user://smoke-" + label + ".png"))
		await physics_frame

# Sample every other frame in a windowed 60 Hz run for CharacterGallery.playback.
func motion_frame(prefix, take, tick, crop := Rect2i()):
	await RenderingServer.frame_post_draw
	var image = root.get_texture().get_image()
	if crop.has_area(): image = image.get_region(crop)
	image.resize(640,360,Image.INTERPOLATE_LANCZOS)
	assert(image.save_png("user://smoke-%s-%d-%02d.png"%[prefix,take,tick/2])==OK)

# Keep assertions and ordinary stills at their original ticks. When a still
# occupies an even tick, sample the frame after it for the rest of the shot.
func reveal(take, start, stop, crop := Rect2i()):
	if DisplayServer.get_name()=="headless" or "--reveals" not in OS.get_cmdline_user_args():
		if start==0: await frames(stop)
		return
	for tick in range(start,stop):
		if (tick-start)%2==0: await motion_frame("reveal",take,tick-1 if start>0 else tick,crop)
		await physics_frame

func check_beam(beacon,beam,camera):
	var source = beacon.to_global(Vector2.UP*24)
	var lens = Vector3(source.x,-source.y,0)
	var bounds = beam.get_aabb()
	var base = beam.to_global(Vector3.UP*bounds.position.y)
	var top = beam.to_global(Vector3.UP*bounds.end.y)
	assert(beam.is_visible_in_tree() and base.distance_to(lens)<.005,str([beacon.name,base,lens,beam.is_visible_in_tree()]))
	assert(absf(camera.unproject_position(top).x-camera.unproject_position(base).x)<.05)
	assert(camera.unproject_position(top).y < 0)
	assert(beam.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)

# Verify that both the beacon and the orbital arrival light the top of the
# frame. Checking the projected mesh alone misses a shader fading too soon.
func check_sky(camera,beam):
	if DisplayServer.get_name()=="headless": return
	# The HUD darkens the sky behind the cargo and distance counters.
	var hud = current_scene.get_node("Hud")
	var was_visible = hud.visible
	hud.hide()
	paused = true
	await RenderingServer.frame_post_draw
	var lit = root.get_texture().get_image()
	var screen = camera.unproject_position(beam.global_position)
	var x = roundi(screen.x*lit.get_width()/root.get_visible_rect().size.x)
	beam.hide()
	await RenderingServer.frame_post_draw
	var unlit = root.get_texture().get_image()
	beam.show()
	hud.visible = was_visible
	paused = false
	var changed = 0
	for y in 8:
		for column in range(x-3,x+4):
			var delta = lit.get_pixel(column,y)-unlit.get_pixel(column,y)
			if maxf(delta.g,delta.b)>.08: changed += 1
	assert(changed>=8,str("Missing beam at x=",x," in ",lit.get_size(),": ",changed," samples"))

func check_traffic_lanes(traffic):
	if DisplayServer.get_name()=="headless": return
	# Groups can pass at the same X. Include the moving wings, tail fins
	# and the engines of any craft when checking their depth.
	var back = INF
	for lane in traffic.get_children():
		var front = -INF
		var far = INF
		for part in lane.find_children("*","GeometryInstance3D",true,false):
			var bounds = part.global_transform*part.get_aabb()
			front = maxf(front,bounds.end.z)
			far = minf(far,bounds.position.z)
		assert(far<front and front<back,"Overlapping traffic: "+str([lane.get_child(0).name,front,back]))
		back = far

func check_layer_depth(view, boarding := false):
	# Check the widest rotated crown or capstone against the flight lanes.
	var back = -190.0
	for name in ["NearRidge","LocalTraffic","MiddleDistance","ReliefConvoy","HighCrossings","FarSkyline","Orbit"]:
		var layer = view.get_node(name)
		if name == "ReliefConvoy" and not layer.visible: continue
		if boarding and name == "FarSkyline":
			# Only orbit should be visible beyond the hangar windows.
			assert(layer.get_child_count() == 0)
			continue
		# A mineral world can have no spans. Keep the previous depth limit
		# so the skyline still has to clear the middle distance.
		var parts = layer.find_children("*","GeometryInstance3D",true,false)
		if name == "HighCrossings" and parts.is_empty(): continue
		var near_z = -INF
		var far_z = INF
		var nearest
		for part in parts:
			var bounds = part.global_transform*part.get_aabb()
			far_z = minf(far_z,bounds.position.z)
			if bounds.end.z > near_z:
				near_z = bounds.end.z
				nearest = part
		assert(nearest != null, "Empty scenery layer: %s" % name)
		assert(far_z < near_z and near_z < back, "Overlapping scenery: %s %s vs %s" % [view.get_path_to(nearest),near_z,back])
		back = far_z
	assert(view.get_node("Horizon").position.z < back)

# Screen coordinates in ride units, with Y up. Remove lens zoom so a
# widening view on a fall doesn't register as movement of the skyline.
func projected(camera, point: Vector3) -> Vector2:
	var screen = camera.get_viewport().get_visible_rect()
	return (camera.unproject_position(point)-screen.get_center())*Vector2(1,-1)*camera.size/screen.size.y

# A turned photo lens and a wide waterfall view must both see the full sky.
func check_panorama(camera):
	var screen = camera.get_viewport().get_visible_rect().size
	for name in ["Weather","ForegroundWeather","CloudBank","Horizon"]:
		var layer = camera.get_parent().get_node(name)
		var lens = layer.global_transform.affine_inverse()*camera.global_transform
		var half_size = layer.mesh.size*.5
		for corner in [Vector2.ZERO,Vector2(screen.x,0),Vector2(0,screen.y),screen]:
			var direction = camera.project_local_ray_normal(corner)
			var ray = lens.basis*direction
			var t = -lens.origin.z/ray.z
			var depth = -t*direction.z
			assert(depth>camera.near and depth<camera.far,str([name,"clipped",corner,depth]))
			var hit = (lens.origin+ray*t).abs()
			assert(hit.x<half_size.x and hit.y<half_size.y,str([name,corner,hit,half_size]))

func check_backdrop_height(camera, previous := Vector2.INF) -> Vector2:
	assert(camera.projection == Camera3D.PROJECTION_PERSPECTIVE)
	var skyline = camera.get_parent().get_node("FarSkyline")
	var sample = Vector2(camera.position.y,projected(camera,skyline.global_position).y)
	if previous.is_finite():
		var motion = sample-previous
		assert(absf(motion.y) <= .30*absf(motion.x)+.002, "Excessive skyline motion: " + str(motion))
		assert(signf(motion.x)*motion.y <= .001, "Skyline reversed: " + str(motion))
	return sample

func rock_bed(tile):
	var origin = Vector3(tile.position.x,-tile.position.y,0)
	var meshes = root.get_camera_3d().get_parent().get_children().filter(
		func(n): return n is MeshInstance3D and n.position == origin and n.mesh is ArrayMesh and n.mesh.resource_name == "RockBed")
	assert(meshes.size() == 1, "Missing deep terrain at " + str(tile.position))
	assert(not meshes[0].material_override.get_shader_parameter("metal"), "Metal texture on cliff at " + str(tile.position))
	if DisplayServer.get_name() != "headless":
		check_rock_coverage(tile,meshes[0].mesh.surface_get_arrays(0))
	return meshes[0].mesh

func check_rock_coverage(tile, data):
	# Project the front faces at the riding camera's pitch. Merge the spans
	# cut by vertical lines to catch holes that a deep bounding box can hide.
	var up = root.get_camera_3d().basis.y
	var points = PackedVector2Array()
	for v in data[Mesh.ARRAY_VERTEX]:
		points.append(Vector2(v.x,-up.dot(v)/up.y))
	var indices = data[Mesh.ARRAY_INDEX]
	var columns = {}
	var split = tile.has_node("UpperPlatform")
	for x in range(8,1280,16):
		var ground = tile.GetGroundYAt(0 if split else x)
		if ground == -1: continue
		# Stay inside the eroded outline at a real opening or vertical step.
		var l = tile.GetGroundYAt(maxi(0,x-48))
		var r = tile.GetGroundYAt(mini(1280,x+48))
		if l == -1 or r == -1 or abs(l-ground) > 70 or abs(r-ground) > 70: continue
		columns[x] = []
	assert(not columns.is_empty())
	for i in range(0,indices.size(),3):
		var triangle = [points[indices[i]],points[indices[i+1]],points[indices[i+2]]]
		if (triangle[1]-triangle[0]).cross(triangle[2]-triangle[0]) <= 0: continue
		triangle.sort()
		var a = triangle[0]
		var b = triangle[1]
		var c = triangle[2]
		var start = 8+16*ceili((a.x-8)/16.0)
		for x in range(start,ceili(c.x),16):
			if not columns.has(x): continue
			var u = lerpf(a.y,c.y,inverse_lerp(a.x,c.x,x))
			var v = lerpf(a.y,b.y,inverse_lerp(a.x,b.x,x)) if x < b.x else lerpf(b.y,c.y,inverse_lerp(b.x,c.x,x))
			columns[x].append(Vector2(minf(u,v),maxf(u,v)))
	for x in columns:
		columns[x].sort()
		var ground = tile.GetGroundYAt(0 if split else x)
		var bottom = ground+12
		for span in columns[x]:
			if span.x > bottom+.05: break
			bottom = maxf(bottom,span.y)
		assert(bottom >= ground+1400, "Open cliff at %s x=%d depth=%.2f" % [tile.position,x,bottom-ground])

func check_rock_gap(tile, gap):
	var bed = rock_bed(tile)
	assert(bed.get_aabb().size.y >= 1400)
	if DisplayServer.get_name() == "headless": return
	var data = bed.surface_get_arrays(0)
	var vertices = data[Mesh.ARRAY_VERTEX]
	var indices = data[Mesh.ARRAY_INDEX]
	var left = gap.x - tile.position.x
	var right = gap.y - tile.position.x
	var left_edge = {}
	var right_edge = {}
	var left_depth = 0.0
	var right_depth = 0.0
	for v in vertices:
		assert(v.is_finite() and (v.x <= left+.01 or v.x >= right-.01))
		# Only the back edge of the bevel defines the exposed outline.
		# The facets in front can vary even if the cliff ends in a straight cut.
		if v.z != -22: continue
		if v.x > left-48 and v.x <= left:
			left_edge[roundi(v.x)] = true
			left_depth = maxf(left_depth,-v.y)
		if v.x >= right and v.x < right+48:
			right_edge[roundi(v.x)] = true
			right_depth = maxf(right_depth,-v.y)
	assert(left_edge.size() > 4 and right_edge.size() > 4)
	assert(left_depth >= tile.GetGroundYAt(left)+1400)
	assert(right_depth >= tile.GetGroundYAt(right)+1400)
	assert(indices.size() > 0)
	for i in range(0,indices.size(),3):
		var side = vertices[indices[i]].x <= left+.01
		assert((vertices[indices[i+1]].x <= left+.01) == side and (vertices[indices[i+2]].x <= left+.01) == side)

func tap(key, shift := false):
	var event = InputEventKey.new()
	event.keycode = key
	event.shift_pressed = shift
	event.pressed = true
	Input.parse_input_event(event)
	await frames(2)
	event = event.duplicate()
	event.pressed = false
	Input.parse_input_event(event)
	await frames(2)

func ride_button(button, pressed):
	var event = InputEventJoypadButton.new()
	event.button_index = button
	event.pressed = pressed
	Input.parse_input_event(event)

func move_axis(axis, direction := 1.0):
	for value in [0.8,1.0,0.0]:
		var event = InputEventJoypadMotion.new()
		event.axis = axis
		event.axis_value = value * direction
		Input.parse_input_event(event)
		await frames(2)

func click(control, button := MOUSE_BUTTON_LEFT):
	var point = control.get_global_rect().get_center()
	var motion = InputEventMouseMotion.new()
	motion.position = point
	root.push_input(motion,true)
	for down in [true,false]:
		var event = InputEventMouseButton.new()
		event.button_index = button
		event.position = point
		event.pressed = down
		root.push_input(event,true)

func accept():
	Input.action_press("ui_accept")
	await frames(3)
	Input.action_release("ui_accept")
	await frames()

func dummy(player, offset, hp := 2):
	var mob = RAIDER.instantiate()
	mob.MaxHealth = hp
	mob.process_mode = Node.PROCESS_MODE_DISABLED
	mob.position = player.position + offset
	current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors").add_child(mob)
	return mob

func station_stop(bay: String) -> Vector2:
	var room = current_scene.get_node("Deck/ShipInterior/"+bay+"Bay")
	return Vector2(room.position.x,278)

func open_bridge():
	await frames()
	assert(current_scene.get_node("Deck").visible)
	await tap(KEY_E)
	assert(current_scene.get_node("Panel").visible)

func open_arcade():
	if current_scene.has_node("Loadout"): await tap(KEY_I)
	await open_bridge()
	current_scene.get_node(MENU + "Navigation/Arcade").grab_focus()
	await tap(KEY_ENTER)
	assert(current_scene.get_node("ArcadePage").find_child("Daily",true,false).has_focus())

func inspect_actor(actor, label, size := 62.0, offset := Vector3.ZERO):
	if DisplayServer.get_name() == "headless": return
	var main = root.get_camera_3d()
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = size
	lens.rotation = main.rotation
	var isolated = []
	# Look behind the rail and rider plane for the fixture detail sheet.
	if actor.has_meta("fixture"):
		lens.rotation = Vector3.ZERO
		# Include the full crystal outcrop and the lamp guards in front of the glass.
		lens.near = 492 if actor.get_meta("fixture")=="DeckStrip" else 486
	else:
		# Keep player effects out of the fuse close-ups without changing their timing.
		lens.cull_mask = 1 << 19
		var subjects = actor.find_children("*","MeshInstance3D",true,false)
		subjects.append_array(current_scene.find_children("*","Light3D",true,false))
		for part in subjects:
			if not part.get_layer_mask_value(20):
				part.set_layer_mask_value(20,true)
				isolated.append(part)
	lens.position = actor.global_position + offset + lens.basis.z*500
	current_scene.add_child(lens)
	lens.current = true
	paused = true
	var layers = current_scene.find_children("*","CanvasLayer",true,false).filter(func(n): return n.visible)
	for layer in layers: layer.visible = false
	await capture(label)
	for part in isolated: part.set_layer_mask_value(20,false)
	for layer in layers: layer.visible = true
	paused = false
	main.current = true
	lens.queue_free()

func run():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await tap(KEY_C)
	assert(current_scene.has_node("Loadout/CharacterSheet"))
	await capture("stats")
	await tap(KEY_C)
	await open_bridge()
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	var goal = current_scene.get_node(MENU + "Actions/Goal")
	goal.select(5)
	goal.item_selected.emit(5)
	await frames()
	await capture("terminal")
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var player = current_scene.get_node("Player")
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var gate = level.get_node("ExtractionZone")
	assert(root.get_camera_3d() != null)
	assert(not gate.monitoring)
	await capture("mission")
	var health = current_scene.get_node("Hud/ModuleBar/Health")
	assert(health.text == "5/5")
	await tap(KEY_I)
	assert(not player.can_process() and current_scene.has_node("Hud/Loadout"))
	await capture("inventory")
	await tap(KEY_C)
	var sheet = current_scene.get_node("Hud/Loadout/CharacterSheet")
	var tabs = sheet.find_children("*", "Button", true, false)
	for tab in tabs:
		if tab.text == "Offense":
			tab.pressed.emit()
	await capture("offense")
	await tap(KEY_I)
	await tap(KEY_ESCAPE)
	assert(player.can_process() and not current_scene.has_node("Hud/Loadout"))
	await tap(KEY_ENTER)
	assert(player.JumpCharge == 0 and player.is_on_floor())
	player.TakeDamage(2)
	await frames()
	assert(health.text == "3/5")
	var view = root.get_camera_3d().get_parent()
	assert(view.get_node("Rider").visible and view.get_node("AttackGeometry").mesh.get_surface_count() > 0)
	await capture("hit-protection")
	assert(level.has_node("SpawnedActors/CombatDrone") and level.has_node("SpawnedActors/BombBot"))
	Input.action_press("ride_jump")
	await frames(4)
	# Isolate the shield in the shared effect mesh for the first jump frames.
	var wisps = player.UseWispFx
	player.UseWispFx = false
	Input.action_release("ride_jump")
	await frames(3)
	if DisplayServer.get_name() != "headless":
		var shield = view.get_node("AttackGeometry").mesh.get_aabb()
		var pose = view.get_node("Rider").position
		assert(player.velocity.y < 0 and abs(shield.get_center().y - pose.y) < .5, str(shield, pose))
	player.UseWispFx = wisps
	await frames(45)
	assert(player.UltimateCharge == 0)
	var target = dummy(player, Vector2(46, 0))
	Input.action_press("ride_jump")
	await frames(4)
	Input.action_release("ride_jump")
	await frames(44)
	assert(not is_instance_valid(target))
	assert(player.UltimateCharge > 0)
	await frames(36)
	assert(current_scene.ScrapCollected >= 1)
	var route_gravity = player.GravityScale
	for i in 6:
		# Jump again immediately: the previous grab must not weaken Frost Nova.
		assert(player.NextRepeatPower == 1)
		# Check the full flip/grab sequence at the top of the industrial gravity range.
		player.GravityScale = 1.05 if i == 0 else route_gravity
		Input.action_press("ride_jump")
		await frames(31)
		Input.action_release("ride_jump")
		await frames(1 if i == 0 else 3)
		if i == 0:
			var tough = dummy(player, Vector2(27, -15), 5)
			Input.action_press("trick_flip")
			await frames(3)
			Input.action_release("trick_flip")
			assert(player.IsFlipping and player.TrickArmor == 1)
			await frames(4)
			# Contact removes one HP. Two close flame ticks add another
			# whole HP in the full-kit fixture.
			assert(tough.CurrentHealth == 4)
			await frames(4)
			assert(tough.CurrentHealth == 3)
			tough.queue_free()
			Input.action_press("trick_grab")
			await frames(2)
			Input.action_release("trick_grab")
		else:
			ride_button(JOY_BUTTON_B,true)
			await frames(10)
			assert(player.can_process() and player.IsGrabbing and player.TrickArmor == 1)
			player.TakeDamage(1)
			assert(player.CurrentHealth == 3)
			var victim = dummy(player, Vector2(45, -25))
			ride_button(JOY_BUTTON_B,false)
			await frames(19)
			assert(not is_instance_valid(victim))
		for tick in 110:
			if player.is_on_floor():
				break
			await frames(1)
		assert(player.is_on_floor())
		await frames(3)
		if i == 0:
			assert(player.LastLandingPerfect and is_equal_approx(player.UltimateCharge, 0.60),
				str([player.LastLandingGrade, player.LastLandedComboSummary, player.UltimateCharge, player.GravityScale]))
		if i == 1:
			await capture("charging")
		if player.UltimateCharge == 1.0:
			break
	assert(player.UltimateCharge == 1.0)
	await capture("ready")
	await tap(KEY_4)
	assert(player.OverclockActive and player.UltimateCharge == 0.0)
	player.TakeDamage(2)
	await frames()
	assert(health.text == "3/5")
	await capture("active")
	var drone = level.get_node("SpawnedActors/CombatDrone")
	drone.position = player.position + Vector2(180, -70)
	var bomb = level.get_node("SpawnedActors/BombBot")
	bomb.SelfDestructTimer = 0.4
	# Let the bot roll through its whole fuse outside Overclock's 82.8 px orbit.
	bomb.position = player.position + Vector2(130, 0)
	await frames(6)
	var roller = view.get_node("Roller")
	var gunner = view.get_node("Gunner")
	var tread = roller.get_node("Tread")
	var fuse = roller.get_node("Fuse").get_children()
	var spin = tread.rotation.z
	var lit = fuse.filter(func(n): return n.visible).size()
	await inspect_actor(gunner,"gunner-idle")
	await inspect_actor(roller,"fuse-start")
	await frames(8)
	await inspect_actor(roller,"fuse-middle")
	await frames(6)
	assert(drone.BurstWarning and bomb.FuseRemaining > 0 and bomb.CurrentHealth == bomb.MaxHealth)
	var circle = roller.get_node("WarningRing")
	assert(circle.visible and is_equal_approx(circle.get_instance_shader_parameter("charge"),1.-bomb.FuseRemaining/bomb.SelfDestructTimer))
	assert(tread.rotation.z != spin)
	assert(fuse.filter(func(n): return n.visible).size() < lit)
	assert(gunner.get_node("Port").position.y < -7)
	assert(gunner.get_node("Port/BurstLens").get_instance_shader_parameter("charge")>0)
	assert(fuse[0].visible and not fuse[2].visible)
	await inspect_actor(gunner,"gunner")
	await inspect_actor(roller,"fuse-end")
	await capture("warnings")
	await frames(16)
	await inspect_actor(gunner,"gunner-ready")
	await frames(16)
	assert(not is_instance_valid(bomb))
	assert(level.get_node("SpawnedActors").get_children().any(func(n): return n.scene_file_path.ends_with("BulletProjectile.tscn")))
	drone.queue_free()
	await frames(190)
	assert(not player.OverclockActive)
	await tap(KEY_ESCAPE)
	assert(not player.can_process())
	await frames()
	ride_button(JOY_BUTTON_B,true)
	await frames()
	ride_button(JOY_BUTTON_B,false)
	assert(player.can_process())
	assert(not current_scene.get_node("Hud/Notice").visible)
	Input.action_press("ride_jump")
	await frames(31)
	Input.action_release("ride_jump")
	await frames(2)
	# B closes the inventory in midair without starting a grab on resume.
	await tap(KEY_I)
	assert(not player.can_process())
	ride_button(JOY_BUTTON_B,true)
	await frames(2)
	ride_button(JOY_BUTTON_B,false)
	assert(player.can_process() and player.ActiveTrickKey == 0 and player.RepeatSlot == -1)
	var ranged = dummy(player, Vector2(130, -25), 30)
	ride_button(JOY_BUTTON_X,true)
	await frames(15)
	assert(player.ActiveTrickKey == 3 and player.IsFlipping and ranged.CurrentHealth < 30)
	ride_button(JOY_BUTTON_X,false)
	ranged.queue_free()
	await frames(90)
	assert(player.is_on_floor() and player.RepeatSlot == -1)
	ride_button(JOY_BUTTON_DPAD_RIGHT,true)
	await frames(90)
	ride_button(JOY_BUTTON_DPAD_RIGHT,false)
	assert(player.position.x > 200)
	player.position = Vector2(470, 80)
	player.velocity = Vector2(180, 100)
	ride_button(JOY_BUTTON_Y,true)
	await frames(10)
	assert(player.get_node("BalanceIndicator").visible and player.IsGrinding)
	var bar = current_scene.get_node("Hud/ModuleBar")
	assert(bar.get_tooltip(Vector2(240,40)).begins_with("A   /"))
	assert(bar.get_tooltip(Vector2(320,40)).begins_with("A   /"))
	assert(bar.get_tooltip(Vector2(400,40)).begins_with("B   /"))
	assert(bar.get_tooltip(Vector2(480,40)).begins_with("X   /"))
	assert(bar.get_tooltip(Vector2(550,40)).begins_with("Y   /"))
	assert(bar.get_tooltip(Vector2(630,40)).begins_with("LB   /"))
	await capture("rail")
	var guard = level.get_node("SpawnedActors/Raider")
	guard.position = player.position
	await frames(4)
	assert(not is_instance_valid(guard))
	ride_button(JOY_BUTTON_Y,false)
	ride_button(JOY_BUTTON_A,true)
	await frames(12)
	ride_button(JOY_BUTTON_A,false)
	await frames()
	assert(player.velocity.y < 0 and player.ActiveTrickKey == 0 and not player.get_node("BalanceIndicator").visible)
	player.position = Vector2(100, 1000)
	await frames()
	assert(player.position.x < 120 and player.position.y < 200)
	for item in level.get_node("SpawnedActors").get_children():
		# Collecting one mineral can free others in this snapshot during frames().
		if is_instance_valid(item) and item.scene_file_path.ends_with("MineralPickup.tscn"):
			player.position = item.position + Vector2(0, 12)
			player.velocity = Vector2.ZERO
			await frames()
			if gate.monitoring and current_scene.GetTotalCollectedMinerals() >= 4:
				break
	assert(gate.monitoring)
	for tile in level.get_node("TileGenerator").get_children():
		if tile.scene_file_path.contains("Ramp"):
			player.position = tile.position + Vector2(570, tile.GetGroundYAt(570) - 18)
			player.velocity = Vector2.ZERO
			await frames()
			await capture("ramp")
			break
	current_scene.CollectScrap(50)
	player.position = gate.position + Vector2(0, 12)
	await frames()
	assert(current_scene.IsMissionComplete())
	await accept()
	assert(current_scene.name == "MissionResults")
	await capture("results")
	var event := InputEventKey.new()
	event.keycode = KEY_SPACE
	event.pressed = true
	Input.parse_input_event(event)
	await scene_changed
	event.pressed = false
	Input.parse_input_event(event)
	await frames()
	assert(current_scene.name == "MissionTerminal")
	await open_bridge()
	var upgrade = current_scene.get_node(MENU + "Systems/Upgrade")
	assert(not upgrade.disabled)
	var recovered = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(recovered.Inventory.size() > 0)
	current_scene.get_node(MENU + "Navigation/Gear").pressed.emit()
	await frames()
	var screen = current_scene.get_node("Loadout")
	var actions = screen.find_child("Equip", true, false).get_parent()
	var loot = screen.find_children("*", "Button", true, false).filter(func(b): return b.get_meta("id", "") == recovered.Inventory[-1].Id)
	assert(loot.size() == 1)
	loot[0].grab_focus()
	await capture("loadout")
	await tap(KEY_ENTER)
	var destination = root.gui_get_focus_owner().name
	var original_id = root.gui_get_focus_owner().get_meta("id")
	assert(destination.begins_with("Slot") and original_id.begins_with("starter-"))
	await tap(KEY_ENTER)
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert((saved.Equipped.values() + saved.TrickKeys.values()).has(recovered.Inventory[-1].Id))
	root.get_node("GameState").LoadData()
	# After placement, focus returns to the fitted item and the next action is Pick up.
	var fitted = root.gui_get_focus_owner()
	assert(fitted.name == destination and fitted.get_meta("id") == recovered.Inventory[-1].Id)
	assert(actions.get_node("Equip").text.begins_with("Pick up"))
	# Restore the displaced starter before checking the fixed six-HP hull.
	# Random socket passives can change maximum life, dodge and jump height.
	var spares = screen.find_child("SpareItems", true, false).get_children()
	var original = spares.filter(func(b): return b.get_meta("id", "") == original_id)
	assert(original.size() == 1)
	original[0].grab_focus()
	await tap(KEY_ENTER)
	assert(root.gui_get_focus_owner().name == destination)
	await tap(KEY_ENTER)
	assert(root.gui_get_focus_owner().get_meta("id") == original_id)
	assert(actions.get_node("Equip").text.begins_with("Pick up"))
	actions.get_node("Back").pressed.emit()
	await frames()
	assert(recovered.Scrap >= 50)
	current_scene.get_node(MENU + "Navigation/Upgrades").pressed.emit()
	assert(upgrade.is_visible_in_tree())
	assert(not current_scene.get_node(MENU + "Actions/LaunchButton").is_visible_in_tree())
	upgrade.pressed.emit()
	var ollie = current_scene.get_node(MENU + "Systems/Ollie")
	assert(not ollie.disabled)
	ollie.pressed.emit()
	current_scene.get_node(MENU + "Navigation/Missions").pressed.emit()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames()
	player = current_scene.get_node("Player")
	assert(player.MaxHealth == 6)
	var before = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(before.OllieLevel == 1)
	await frames(40)
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	await frames(1)
	if player.velocity.y >= 0:
		await frames(1)
	print("Upgraded takeoff: ", player.velocity.y)
	assert(player.velocity.y < player.JumpVelocity)
	current_scene.CollectScrap(17)
	await frames(30)
	var carried = current_scene.ScrapCollected
	player.TakeDamage(100)
	assert(player.IsDead)
	await frames(75)
	assert(current_scene.get_node("Player") == player and player.CurrentHealth == 6)
	assert(current_scene.ScrapCollected == ceili(carried / 2.0))
	var data = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(data.CompletedMissionCount == 1 and data.FailedMissionCount == before.FailedMissionCount and data.HullLevel == 1)
	assert(data.Scrap == before.Scrap and data.RecoveredMinerals == before.RecoveredMinerals)
	await finish("MISSION SMOKE PASSED")
