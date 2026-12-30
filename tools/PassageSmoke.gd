extends "res://tools/MissionSmoke.gd"

func check_bridge_clearance(tile):
	if DisplayServer.get_name() == "headless": return
	var camera = root.get_camera_3d()
	var view = camera.get_parent()
	var helmet = view.get_node("Rider").find_child("Visor",true,false).get_parent()
	var crown = camera.unproject_position(helmet.to_global(Vector3(0,8,0))).y
	var bottom = -INF
	var ground = tile.GetGroundYAt(0)
	for part in view.get_children():
		if not part is MeshInstance3D: continue
		var x = part.position.x-tile.position.x
		if part.get_meta("fixture","") == "DeckStrip" and x > 320 and x < 960:
			assert(-part.position.y >= tile.position.y+ground)
		if x != 0 or part.mesh.resource_name != "PlatformLip": continue
		for v in part.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
			if -v.y < ground-10 and v.z >= 0:
				bottom = maxf(bottom,camera.unproject_position(part.to_global(v)).y)
	assert(is_finite(bottom) and bottom < crown, "Bridge overlaps the helmet at ride height")

func check_lift_controls(rider, tile, lift):
	var car = tile.get_node("Lift")
	var start = tile.position + Vector2(540,160)
	var signal_strip = lift.get_node("LiftSignal")
	var idle = signal_strip.material_override
	assert(car.sync_to_physics and car.position == Vector2(540,171))
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = start
	await frames(12)
	# A short hop should land back on the rising car.
	Input.action_press("ride_jump")
	await frames(4)
	Input.action_release("ride_jump")
	await frames(2)
	assert(not rider.is_on_floor())
	for tick in 36:
		await physics_frame
		if rider.is_on_floor(): break
	assert(rider.is_on_floor() and tile.Travel > 0 and tile.Travel < 1)
	assert(absf(rider.position.y+lift.global_position.y) < .5)
	# Leave the car and stage a rider waiting directly underneath it.
	rider.position.x = tile.position.x+300
	await frames(3)
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = start
	await frames(8)
	assert(tile.Travel > 0 and rider.is_on_floor())
	for tick in 90:
		await physics_frame
		if tile.Travel == 0: break
		assert(rider.is_on_floor() and absf(rider.position.y-start.y-4) < .5)
	assert(tile.Travel == 0)
	await frames(6)
	assert(tile.Travel > 0 and rider.is_on_floor())
	# Turn both ways while charging. Brake back to a standstill for the jump.
	Input.action_press("ride_jump")
	Input.action_press("ui_left")
	await frames(10)
	var left = rider.position
	assert(left.x < start.x-8 and rider.velocity.x < 0 and rider.is_on_floor())
	Input.action_release("ui_left")
	Input.action_press("ui_right")
	await frames(20)
	assert(rider.position.x > left.x and rider.position.y < left.y-60 and rider.velocity.x > 0)
	assert(rider.is_on_floor() and rider.JumpCharge > .9 and tile.Travel < 1)
	Input.action_release("ui_right")
	Input.action_press("ui_left")
	await frames(10)
	Input.action_release("ui_left")
	assert(absf(rider.velocity.x) < 1 and rider.is_on_floor())
	await tap(KEY_I)
	var progress = tile.Travel
	var here = rider.position
	await frames(8)
	assert(tile.Travel == progress and rider.position == here)
	await tap(KEY_I)
	Input.action_release("ride_jump")
	await frames(3)
	assert(tile.Travel < 1 and not rider.is_on_floor() and rider.velocity.y < -300)
	assert(rider.position.y < car.global_position.y-22)
	# Use Varial here; the test Kickflip has a Rocket Kick on completion.
	Input.action_press("trick_alt_flip")
	await frames(4)
	Input.action_release("trick_alt_flip")
	assert(rider.IsFlipping)
	current_scene.get_node("Hud").hide()
	await capture("lift-ollie")
	current_scene.get_node("Hud").show()
	await frames(145)
	assert(tile.Travel == 1 and rider.is_on_floor(), str([tile.Travel,rider.position-tile.position,rider.velocity]))
	assert(absf(rider.position.y+lift.global_position.y) < .5)
	assert(absf(rider.position.x-start.x) < 85)
	assert(signal_strip.material_override != idle)
	assert(not lift.get_parent().get_node("LiftStop").visible)
	await capture("lift-docked")
	# Leave by the low side, then come back and ride again.
	Input.action_press("ui_left")
	for tick in 65:
		await physics_frame
		if tile.Travel < 1: break
	Input.action_release("ui_left")
	assert(tile.Travel < 1 and not rider.is_on_floor())
	Input.action_press("ui_right")
	for tick in 300:
		await physics_frame
		if rider.position.x >= start.x+135: break
	Input.action_release("ui_right")
	assert(rider.position.x >= start.x+135 and rider.is_on_floor())
	assert(absf(rider.position.y-tile.position.y+96) < 1)
	print("Lift: steering, charge, pause, ollie, flip, docking and reboarding passed")
	return true

func check_pan(camera, rise, label):
	# The rider is already controllable above the shaft. The camera takes
	# 18 physics steps to get there, easing in and out of the climb.
	var origin = camera.position
	var rider = camera.get_parent().get_node("Rider")
	var board = camera.get_parent().get_node("EnergyBoard")
	assert(camera.basis.y.dot(rider.position-origin) > rise*.7)
	var previous = 0.0
	for step in range(1,20):
		await physics_frame
		var distance = camera.position.y-origin.y
		assert(distance >= previous-.5 and distance-previous < rise*.12,str([label,step,distance,previous]))
		if step == 9:
			assert(absf(distance/rise-.5)<.15)
			assert(not rider.visible and not board.visible)
			if DisplayServer.get_name()!="headless":
				await RenderingServer.frame_post_draw
				root.get_texture().get_image().save_png("user://smoke-"+label+".png")
		previous = distance
	assert(rider.visible and board.visible)
	assert(absf(previous-rise)<8 and absf(camera.basis.y.dot(rider.position-camera.position))<50)
	return true

func check_portal_controls(rider, tile, field, options):
	rider.ResetTransientState()
	rider.position = tile.position + Vector2(490,160)
	rider.velocity = Vector2.ZERO
	await frames(8)
	Input.action_press("ride_jump")
	Input.action_press("ui_right")
	Input.action_press("ride_style")
	await frames(8)
	assert(rider.IsManual)
	await frames(7)
	assert(not rider.IsManual)
	Input.action_release("ride_style")
	Input.action_release("ui_right")
	assert(rider.position.x > tile.position.x+714 and rider.is_on_floor())
	assert(rider.JumpCharge > .45 and rider.velocity.x < 200)
	assert(field.get_shader_parameter("pulse") > .75)
	var camera = root.get_camera_3d()
	assert(camera.basis.y.dot(camera.get_parent().get_node("Rider").position-camera.position)>145)
	Input.action_release("ride_jump")
	await frames(3)
	assert(rider.velocity.y < -200)
	await frames(40)
	assert(tile.Travel == 0 and field.get_shader_parameter("pulse") == 0)
	# Cross the aperture in the air, keeping the same speed and clearance.
	options.SetFeedback(false,true)
	rider.ResetTransientState()
	rider.position = tile.position + Vector2(497,124)
	rider.velocity = Vector2(120,-60)
	await physics_frame
	var speed = rider.velocity.x
	await frames(4)
	var p = rider.position-tile.position
	assert(p.x > 714 and absf(p.y+136) < 4 and not rider.is_on_floor(), str(p))
	assert(absf(rider.velocity.x-speed) < .1)
	assert(field.get_shader_parameter("pulse") > 0 and field.get_shader_parameter("pulse") < .25)
	options.SetFeedback(true,false)
	await frames(3)
	assert(field.get_shader_parameter("clock") == 0)
	assert(camera.get_parent().get_node("Rider").visible)
	await capture("phase-reduced")
	# Reduced Motion keeps the first frame upstairs in view even if a
	# high jump misses the ring and the player lands at the wall.
	await frames(30)
	rider.ResetTransientState()
	rider.position = tile.position + Vector2(628,35)
	rider.velocity = Vector2.ZERO
	for tick in 60:
		await physics_frame
		if tile.Travel > 0: break
	assert(tile.Travel == 1 and rider.is_on_floor())
	var height = camera.basis.y.dot(camera.get_parent().get_node("Rider").position-camera.position)
	assert(absf(height) < 100, str(height))
	options.SetVisualOptions(false)
	print("Phase gate: charge, momentum and airborne transfer passed")
	return true

func check_inverter_reset(rider, tile):
	var start = tile.position + Vector2(540,160)
	rider.ResetTransientState()
	rider.position = start
	rider.velocity = Vector2.ZERO
	await frames(32)
	assert(absf(rider.rotation) > 3)
	rider.TakeDamage(999)
	assert(rider.IsDead)
	await frames(80)
	assert(not rider.IsDead and rider.rotation == 0 and tile.Travel == 0)
	# The field must start from the bottom on the next visit.
	rider.position = start
	rider.velocity = Vector2.ZERO
	await frames(12)
	assert(tile.Travel > 0 and tile.Travel < .2)
	await frames(60)
	assert(rider.rotation == 0 and rider.position.x > tile.position.x+800)
	print("Gravity inverter: respawn, restart and upright release passed")
	return true

func start_passage(rider,tile):
	rider.ResetTransientState()
	rider.position = tile.position+Vector2(55,160)
	rider.velocity = Vector2.ZERO
	await frames(8)
	assert(rider.is_on_floor())

func spray_count(brush):
	var mesh = root.get_camera_3d().get_parent().get_node("AttackGeometry").mesh
	if not mesh.get_surface_count(): return 0
	var count = 0
	for uv in mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]:
		if is_equal_approx(uv.x,brush): count+=1
	return count / 6

func check_channels(rider, tiles, options):
	var channels = current_scene.find_children("Channel","MeshInstance3D",true,false)
	var surfaces = [0,1,2,0,0,1,2,3]
	var snow = channels[-1].get_parent().get_node("Cascade").material_override
	assert(snow.get_shader_parameter("snow"))
	assert(channels.size() == surfaces.size())
	for reduced in [true,false]:
		options.SetVisualOptions(reduced)
		await frames(3)
		assert((snow.get_shader_parameter("clock")==0) == reduced)
		for i in channels.size():
			var material = channels[i].material_override
			assert(material.get_shader_parameter("surface") == surfaces[i])
			assert((material.get_shader_parameter("clock") == 0) == (reduced or surfaces[i] >= 2))
	var speed_lost = []
	for i in 3:
		var tile = tiles[9+i]
		var label = ["river","lava","ice"][i]
		var brush = [6,9,3][i] # Bubble, Spark, Crystal
		var mesh = channels[i]
		assert(mesh.global_position == Vector3(tile.position.x,-tile.position.y,0))
		for v in mesh.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
			if v.z < 0: assert(absf(v.y+tile.GetGroundYAt(v.x)) < .01)
		await start_passage(rider,tile)
		var hp = rider.CurrentHealth
		var peak = 0.
		var entry = 0.
		var slope = false
		var pool = false
		var coast = false
		Input.action_press("ui_right")
		for tick in 400:
			await physics_frame
			var p = rider.position-tile.position
			assert(rider.is_on_floor() and not rider.IsRecovering,str([label,p,rider.velocity]))
			assert(absf(tile.GetGroundYAt(p.x)-p.y)<14,str([label,p,tile.GetGroundYAt(p.x)]))
			peak = maxf(peak,rider.velocity.x)
			if not slope and p.x >= 512:
				slope = true
				if DisplayServer.get_name()!="headless": assert(spray_count(brush)>=6,str(label))
				await capture(label+"-chute")
			if not pool and p.x >= 808:
				pool = true
				entry = rider.velocity.x
				Input.action_release("ui_right")
			if not coast and p.x >= 948:
				coast = true
				if DisplayServer.get_name()!="headless": assert(spray_count(brush)>=6,str(label))
				await capture(label+"-pool")
			if p.x >= 1230: break
		var loss = entry-rider.velocity.x
		speed_lost.append(loss)
		print(label," peak ",peak," pool entry ",entry," coast loss ",loss)
		assert(slope and pool and coast and rider.position.x >= tile.position.x+1230 and rider.CurrentHealth == hp)
		assert(peak <= 2.16*rider.GroundSpeed and entry > 1.9*rider.GroundSpeed and loss > 0)
		await frames(11)
		assert(rider.is_on_floor() and rider.position.x > tile.position.x+1280)
	assert(speed_lost[2] < .25*speed_lost[0] and speed_lost[2] < .25*speed_lost[1])
	# Arrive with a stronger pad boost. The chute should leave the timer and
	# momentum alone, even after the rider releases the direction key.
	var river = tiles[9]
	await start_passage(rider,river)
	rider.ApplySpeedBoost(2.6,.8,Vector2(600,0),1.)
	Input.action_press("ui_right")
	await frames(21)
	assert(rider.position.x > river.position.x+215 and rider.is_on_floor())
	assert(rider.HasSpeedBoost and rider.velocity.x > 2.5*rider.GroundSpeed)
	Input.action_release("ui_right")
	await frames(32)
	assert(not rider.HasSpeedBoost and rider.velocity.x > 2.2*rider.GroundSpeed)
	if DisplayServer.get_name()!="headless":
		assert(spray_count(6)>0 and spray_count(10)>0)
		options.SetFeedback(true,false)
		await frames(3)
		assert(spray_count(6)==0 and spray_count(10)==0)
		options.SetFeedback(false,true)
		await frames(7)
		assert(spray_count(6)>0 and spray_count(10)>0)
		options.SetVisualOptions(false)
	# The same stretch must still brake, turn and support a normal ollie.
	await start_passage(rider,river)
	Input.action_press("ui_right")
	for tick in 90:
		await physics_frame
		if rider.position.x >= river.position.x+195: break
	assert(rider.position.x >= river.position.x+195)
	Input.action_release("ui_right")
	Input.action_press("ui_left")
	await frames(29)
	assert(rider.is_on_floor() and rider.velocity.x < -25)
	# Let the reversal reach the same rolling threshold as the forward wake.
	await frames(6)
	assert(rider.velocity.x < -rider.MoveSpeedThreshold)
	if DisplayServer.get_name()!="headless": assert(spray_count(10)>0,str(rider.velocity))
	Input.action_release("ui_left")
	Input.action_press("ride_jump")
	await frames(7)
	Input.action_release("ride_jump")
	await frames(3)
	var takeoff = rider.velocity.x
	await frames(4)
	assert(not rider.is_on_floor() and rider.velocity.y < 0 and absf(rider.velocity.x-takeoff)<.1)
	# The attached foam leaves the board immediately. Detached droplets can finish falling.
	if DisplayServer.get_name()!="headless": assert(spray_count(10)==0)
	print("Channels: alignment, downhill drive, ice coast, pad boost, braking and ollie passed")
	return true

func check_plunge(rider,tile,lift):
	await start_passage(rider,tile)
	var camera = root.get_camera_3d()
	var car = camera.get_parent().get_node("LiftFalls/LiftCar") if lift else null
	var lip = -224 if lift else 164
	var basin = 464 if lift else 788
	var airborne = false
	var landed = false
	var transferred = false
	var rising = false
	var at_ring = false
	var falling = false
	var impact = -1
	Input.action_press("ui_right")
	for tick in 540:
		await physics_frame
		var p = rider.position-tile.position
		var height = camera.basis.y.dot(camera.get_parent().get_node("Rider").position-camera.position)
		var entering_gate = not lift and not transferred and tile.Travel > 0
		assert((entering_gate or absf(height)<127) and not rider.IsRecovering,str([lift,p,height,rider.velocity]))
		if lift and not rising and tile.Travel > .64:
			rising = true
			assert(rider.is_on_floor() and absf(car.position.y+p.y)<.5,str([p,car.position,tile.Travel]))
			await capture("high-lift")
		if not airborne and not rider.is_on_floor():
			assert(absf(p.y-lip)<3,str(p))
			airborne = true
		if airborne and not falling and p.y >= basin-168:
			assert(rider.velocity.y > 700)
			falling = true
			check_panorama(camera)
			await capture("high-drop" if lift else "gate-drop")
		if airborne and not landed and rider.is_on_floor():
			assert(absf(p.y-basin)<1,str(p))
			landed = true
			impact = tick
		if landed and tick == impact+8:
			if DisplayServer.get_name()!="headless": assert(spray_count(6)>=20)
			await capture("high-pool" if lift else "gate-pool")
		if not lift and not at_ring and p.x > 706:
			at_ring = true
			await capture("plunge-inlet")
		if entering_gate:
			assert(landed and p.x>=1010 and absf(p.y-404)<1 and rider.velocity.x>190)
			if DisplayServer.get_name()!="headless": assert(spray_count(6)==0 and spray_count(10)==0)
			transferred = true
			assert(await check_pan(camera,384,"plunge-pan"))
			await capture("plunge-exit")
		if p.x >= 1295: break
	Input.action_release("ui_right")
	assert(landed and falling and (rising if lift else transferred))
	assert(rider.is_on_floor() and rider.position.x > tile.position.x+1280)
	print("Plunge: ",basin-lip," px, clean landing and exit")
	return true

func check_variant_drops(rider,tiles,options):
	var camera = root.get_camera_3d()
	for variant in 3:
		var ice = variant>0
		var reduced = variant==2
		var tile = tiles[15 if ice else 14]
		options.SetVisualOptions(reduced)
		rider.ResetTransientState()
		rider.position = tile.position+(Vector2(693,-228) if ice else Vector2(180,160))
		rider.velocity = Vector2.ZERO
		await frames(9)
		var hp = rider.CurrentHealth
		Input.action_press("ui_right")
		for tick in 60:
			await physics_frame
			if not rider.is_on_floor(): break
		assert(not rider.is_on_floor())
		Input.action_press("trick_alt_flip")
		await frames(5)
		Input.action_release("trick_alt_flip")
		assert(rider.IsFlipping)
		for tick in 100:
			await physics_frame
			if reduced: assert(absf(camera.size-400)<1)
			if rider.is_on_floor(): break
		Input.action_release("ui_right")
		assert(rider.is_on_floor() and not rider.IsRecovering and rider.CurrentHealth == hp)
		assert(absf(rider.position.y-tile.position.y-(464 if ice else 788))<1)
		await frames(8)
		if not reduced: await capture("ice-fall" if ice else "lava-fall")
	options.SetVisualOptions(false)
	print("Lava and ice: trick landings and steady camera passed")
	return true

func check_powder(rider,tile):
	await start_passage(rider,tile)
	var hp = rider.CurrentHealth
	var falling = false
	var landed = false
	Input.action_press("ui_right")
	for tick in 480:
		await physics_frame
		var p = rider.position-tile.position
		assert(not rider.IsRecovering and rider.CurrentHealth==hp)
		if not falling and p.y>391:
			falling = true
			assert(not rider.is_on_floor() and rider.velocity.y>500)
			await capture("powder-fall")
		if falling and not landed and rider.is_on_floor():
			assert(absf(p.y-724)<1)
			landed = true
			await frames(10)
			if DisplayServer.get_name()!="headless":
				var plume = root.get_camera_3d().get_parent().get_node("SmokeGeometry").mesh
				assert(plume.get_surface_count()==1 and spray_count(6)==0)
			await capture("powder-landing")
		if p.x>=1300: break
	Input.action_release("ui_right")
	assert(landed and rider.is_on_floor() and rider.position.x>=tile.position.x+1300)
	print("Powder Falls: 560 px, clean landing and exit")
	return true

func record_spray(rider,tiles):
	var takes = [13,10,11,16]
	# Frame the board and its full wake before reducing to the playback resolution.
	var crop = Rect2i(root.size.x/12,root.size.y/4,root.size.x/2,root.size.y/2)
	for i in takes.size():
		var tile = tiles[takes[i]]
		await start_passage(rider,tile)
		Input.action_press("ui_right")
		for tick in 200:
			await physics_frame
			var p = rider.position-tile.position
			if (p.y>336 if i in [0,3] else p.x>568): break
		for tick in 60:
			if tick%2==0: await motion_frame("spray",i,tick,crop)
			await physics_frame
		Input.action_release("ui_right")

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PreparePassages(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	assert(fixtures.CheckDeck(current_scene))
	var view = root.get_camera_3d().get_parent()
	var cascade = current_scene.find_child("Cascade",true,false)
	var gates = current_scene.find_children("PhaseField","MeshInstance3D",true,false)
	assert(gates.size() == 6)
	for i in range(0,gates.size(),2):
		assert(gates[i].material_override == gates[i+1].material_override)
	for gate in gates:
		assert(gate.get_parent().get_node("PhaseRim").multimesh.instance_count >= 16)
		assert(gate.get_parent().get_node("FieldCoils").multimesh.instance_count == 12)
	var lift = current_scene.find_child("LiftCar",true,false)
	var hatch = current_scene.find_child("HatchPanel",true,false)
	assert(lift.get_node("GuideRollers").cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_ON)
	assert(hatch.get_node("HatchHinge").multimesh.instance_count > 0)
	var hollow = current_scene.find_child("Hollow",true,false)
	assert(hollow.material_override.get_shader_parameter("finish_layer") == 7.0)
	assert(hollow.get_aabb().end.x > 960 and hollow.get_aabb().end.z + hollow.position.z < -15)
	assert(current_scene.find_child("ServiceBays",true,false).multimesh.instance_count > 0)
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	for reduced in [true,false]:
		options.SetVisualOptions(reduced)
		await frames(3)
		for field in [cascade,gates[0]]:
			assert((field.material_override.get_shader_parameter("clock") == 0.0) == reduced)
	var rider = current_scene.get_node("Player")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	check_rock_gap(tiles[6],fixtures.Gaps(current_scene)[0])
	var bridge = rock_bed(tiles[7])
	assert(current_scene.find_child("CliffFoot",true,false).multimesh.instance_count > 10)
	assert(rock_bed(tiles[1]).get_aabb().size.y > 1900)
	assert(rock_bed(tiles[5]).get_aabb().size.y > 1550)
	# The lower floor stays under the bridge, leaving its headroom unobstructed.
	assert(bridge.get_aabb().end.y <= -160)
	# Try the upper path before riding the same hatch into the cache.
	rider.position = tiles[5].position + Vector2(70,160)
	await frames(10)
	Input.action_press("ui_right")
	Input.action_press("ride_jump")
	for tick in 120:
		await physics_frame
		if rider.position.x-tiles[5].position.x>=292: break
	Input.action_release("ride_jump")
	# Holding right in the air can trigger a slide and remount before the exit.
	for tick in 240:
		await physics_frame
		if rider.position.x-tiles[5].position.x>740: break
	assert(rider.position.x-tiles[5].position.x>740 and rider.position.y-tiles[5].position.y<170, str(rider.position-tiles[5].position))
	assert(tiles[5].Travel == 0)
	Input.action_release("ui_right")
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = tiles[1].position + Vector2(80,160)
	await frames(10)
	Input.action_press("ui_right")
	var camera = root.get_camera_3d()
	var heights = check_backdrop_height(camera)
	for index in range(1,6):
		var tile = tiles[index]
		var seen = false
		var passed_mouth = false
		var entered_gate = false
		var at_wall = false
		for tick in 600:
			await physics_frame
			heights = check_backdrop_height(camera,heights)
			var p = rider.position-tile.position
			if index == 2 and tile.Travel > 0 and p.x < 640:
				assert(rider.is_on_floor())
				assert(absf(rider.position.y+lift.global_position.y) < .5, str([rider.position,lift.global_position]))
				if not at_wall and tile.Travel > .67:
					at_wall = true
					var stop = lift.get_parent().get_node("LiftStop")
					assert(stop.visible and absf(stop.position.x-p.x-8) < .5 and p.x+23 < 640)
					await capture("lift-wall")
			if index == 4 and not entered_gate and p.x >= 461:
				entered_gate = true
				current_scene.get_node("Hud").hide()
				await capture("phase-entry")
				current_scene.get_node("Hud").show()
			if not seen and [false,p.y>300,tile.Travel>.33,abs(rider.rotation)>3,tile.Travel>0,p.y>330][index]:
				seen = true
				if index == 4: assert(await check_pan(camera,260,"phase-pan"))
				if index == 5:
					# Held direction spins the rider head-first toward the chamber floor.
					var center = view.get_node("Rider").position
					var board = view.get_node("EnergyBoard").position
					assert(-center.y + 12 < tile.position.y + tile.GetGroundYAt(p.x))
					assert(center.distance_to(board) > 16 and center.distance_to(board) < 32)
				await capture("passage-"+str(index))
			if index == 5 and not passed_mouth and p.x >= 849:
				passed_mouth = true
				await capture("hollow-exit")
			if p.x>1230: break
		print("Passage ",index," exit ",rider.position-tile.position," activated ",seen)
		assert(seen and rider.position.x-tile.position.x>1230)
		if index == 5: assert(passed_mouth)
		assert(abs(rider.position.y-tile.position.y-tile.GetGroundYAt(1240))<12)
	Input.action_release("ui_right")
	if DisplayServer.get_name() != "headless":
		var sounds = root.get_node("GameState/Sounds")
		assert(sounds.get_node("Hydraulic").bus == "Ambience" and sounds.get_node("Seal").bus == "Ambience")
		assert(sounds.get_node("RayTrail").pitch_scale < 1)
	assert(await check_lift_controls(rider,tiles[2],lift))
	assert(await check_portal_controls(rider,tiles[4],gates[0].material_override,options))
	# Photograph the exposed cliff and the lower bridge deck without message
	# overlays. Repositioning skips the time the crossing prompt takes to fade.
	current_scene.get_node("Hud").hide()
	rider.ResetTransientState()
	rider.position = tiles[6].position+Vector2(640,190)
	rider.velocity = Vector2.ZERO
	await frames(8)
	await capture("rock-gap")
	for tick in 120:
		await physics_frame
		if rider.position.y-tiles[6].position.y >= 526: break
	assert(rider.position.y-tiles[6].position.y >= 526)
	await capture("rock-fall")
	# A batch can include rocks on both banks. Project each rock separately
	# so the empty space between the banks stays part of the fall channel.
	var center = projected(camera,view.get_node("Rider").global_position)
	for part in view.get_node("ForegroundFringe").find_children("*","MultiMeshInstance3D",true,false):
		var batch = part.multimesh
		var box = batch.mesh.get_aabb()
		for i in batch.instance_count:
			var pose = part.global_transform*batch.get_instance_transform(i)
			var bounds = Rect2(projected(camera,pose*box.position),Vector2.ZERO)
			for k in 8: bounds = bounds.expand(projected(camera,pose*box.get_endpoint(k)))
			assert(not bounds.grow(24).has_point(center),str([part.get_path(),i,bounds,center]))
	rider.ResetTransientState()
	# Ride under the upper slab, with a pier directly behind the rider.
	rider.position = tiles[7].position+Vector2(380,160)
	rider.velocity = Vector2.ZERO
	await frames(10)
	assert(rider.is_on_floor() and abs(rider.position.y-tiles[7].position.y-164) < 2)
	Input.action_press("ui_right")
	for tick in 90:
		await physics_frame
		assert(rider.is_on_floor() and abs(rider.position.y-tiles[7].position.y-164) < 2)
		if rider.position.x > tiles[7].position.x+426: break
	Input.action_release("ui_right")
	assert(rider.position.x > tiles[7].position.x+426)
	check_bridge_clearance(tiles[7])
	await capture("rock-bridge")
	rider.ResetTransientState()
	rider.position = tiles[8].position+Vector2(-55,146)
	rider.velocity = Vector2.ZERO
	await frames(15)
	assert(rider.is_on_floor() and tiles[8].Transition)
	await capture("rock-transition")
	Input.action_press("ui_right")
	for tick in 75:
		await physics_frame
		assert(rider.is_on_floor())
		if rider.position.x > tiles[8].position.x+50: break
	Input.action_release("ui_right")
	assert(rider.position.x > tiles[8].position.x+50)
	assert(await check_channels(rider,tiles,options))
	assert(await check_plunge(rider,tiles[12],true))
	assert(await check_plunge(rider,tiles[13],false))
	assert(await check_variant_drops(rider,tiles,options))
	assert(await check_powder(rider,tiles[16]))
	if "--motion" in OS.get_cmdline_user_args() and DisplayServer.get_name()!="headless":
		await record_spray(rider,tiles)
	assert(await check_inverter_reset(rider,tiles[3]))
	fixtures.queue_free()
	await finish("PASSAGE SMOKE PASSED")
