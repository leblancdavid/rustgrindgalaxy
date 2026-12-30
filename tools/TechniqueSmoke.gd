extends "res://tools/MissionSmoke.gd"

func picture(camera,body,label):
	if DisplayServer.get_name()=="headless": return
	camera.position = body.position+Vector3.DOWN*5+camera.basis.z*500
	await RenderingServer.frame_post_draw
	var frame = root.get_texture().get_image()
	var n = roundi(frame.get_height()*.78)
	var region = Rect2i((frame.get_size()-Vector2i(n,n))/2,Vector2i(n,n))
	var image = frame.get_region(region)
	image.resize(370,370,Image.INTERPOLATE_LANCZOS)
	image.save_png("user://smoke-"+label+".png")

# Record alternate frames of the live 60 Hz simulation so attack timing,
# balance and the grip solver run at normal speed.
func follow_rider(camera,body,lead,prefix,take,tick):
	await RenderingServer.frame_pre_draw
	camera.position = body.position+Vector3(lead,-5,0)+camera.basis.z*500
	# Deferred transform updates for this frame have already run.
	camera.force_update_transform()
	await motion_frame(prefix,take,tick)

func record_motion(camera,body,rider,kit,rail,mark):
	for take in 4:
		rider.ResetTransientState()
		rider.rotation = 0
		rider.position = Vector2(450,-455)
		rider.velocity = Vector2.ZERO
		match take:
			0: kit.EquipForm(rider,"Flip",3,false)
			1: kit.EquipForm(rider,"Grab",10,true)
			2: kit.EquipForm(rider,"Grind",22,false)
			3: assert(kit.EquipEffect(rider,24)=="ice_lance")
		await frames(40)
		var aimed = take in [1,3]
		camera.size = 120 if aimed else 92
		rider.velocity = Vector2(28 if aimed else 104,0)
		mark.position = rider.position+Vector2(119 if aimed else 300,-8)
		if take==2:
			rider.position = rail.position+Vector2(-90,-19)
			rider.velocity = Vector2(150,100)
		var action = ["trick_flip","trick_grab","grind","trick_flip"][take]
		for tick in 60:
			if tick==4: Input.action_press(action)
			if tick==[7,39,59,7][take]: Input.action_release(action)
			if take==1:
				if tick==18: Input.action_press("ui_right")
				if tick==30: Input.action_release("ui_right")
			if take==2:
				if tick==15: Input.action_press("ui_right")
				if tick==27:
					Input.action_release("ui_right")
					Input.action_press("ui_left")
				if tick==51: Input.action_release("ui_left")
			if tick%2==0:
				await follow_rider(camera,body,54 if aimed else 0,"motion",take,tick)
			await physics_frame
			if tick==20:
				assert(rider.IsGrinding if take==2 else rider.IsGrabbing if take==1 else rider.IsFlipping)

	# Compare the wake at cruising speed with the jets during a full turn.
	# Countersteering in the second take reverses travel before the catch.
	camera.size = 86
	mark.position = Vector2(900,-455)
	for take in 2:
		rider.ResetTransientState()
		rider.position = Vector2(280,-455)
		rider.velocity = Vector2(235 if take==0 else 140,0)
		kit.DressRider(rider,0 if take==0 else 2,2)
		await frames(18)
		var action = "ui_right" if take==0 else "ui_left"
		for tick in 90:
			if tick==12: Input.action_press(action)
			if rider.AirFlips>0 and Input.is_action_pressed(action): Input.action_release(action)
			if tick%2==0: await follow_rider(camera,body,0,"air-flip",take,tick)
			await physics_frame
		assert(rider.AirFlips==1 and rider.CurrentComboSummary.contains("Front flip" if take==0 else "Backflip"))

# Use live equipment, input, rig and rail contact. A second camera is used only
# for the optional windowed gallery; headless runs check the same joint poses.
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
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	rider.GravityScale = .001
	var view = root.get_camera_3d().get_parent()
	var body = view.get_node("Rider")
	var board = view.get_node("EnergyBoard")
	# The fixture holds the carrier level. Measure the suspension relative
	# to the moving pivot, excluding the depth sweep of end-over-end spins.
	var anchor = rider.get_node("VisualContainer/BoardSprite")
	var travel = func():
		return Vector2(board.position.x,6-board.position.y)-anchor.global_position
	var camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 116
	camera.rotation_degrees.x = -13
	current_scene.add_child(camera)
	camera.current = true
	for layer in current_scene.find_children("*","CanvasLayer",true,false): layer.visible = false
	for mob in get_nodes_in_group("mobs"): mob.process_mode = Node.PROCESS_MODE_DISABLED
	var rails = []
	var caps = []
	for slope in [.0,.15,-.16]:
		var rail = load("res://scenes/world/GrindRail.tscn").instantiate()
		rail.Width = 400
		rail.position = Vector2(450,-110-110*rails.size())
		rail.rotation = slope
		var index = view.get_child_count()
		current_scene.add_child(rail)
		rails.append(rail)
		caps.append(view.get_child(index).find_child("GrindEdge",true,false))
	var mark = dummy(rider,Vector2.ZERO,100000)
	var rendered = DisplayServer.get_name()!="headless"
	for family in ["Flip","Grab","Grind"]:
		var count = kit.Forms(family)
		assert(count>=24)
		var seen = {}
		for i in count:
			rider.ResetTransientState()
			rider.rotation = 0
			rider.position = Vector2(450,-455)
			var casting = family=="Grab" and i in [1,10,19]
			var duration = kit.EquipForm(rider,family,i,casting)
			rider.velocity = Vector2(-70 if i%5==3 else 70,0)
			mark.position = rider.position+Vector2(122,-25)
			camera.position = Vector3(450,465,5)+camera.basis.z*500
			await frames(6)
			var start = kit.ArmAngles(view,rider)
			var press = Engine.get_physics_frames()
			if family=="Grind":
				var rail = rails[i%3]
				rider.position = rail.position-Vector2(0,12)
				if i==0:
					rider.position.x -= 100
					# Isolate deliberate corrections from the random rail drift.
					rider.BalanceNoiseMagnitude = 0
					rider.BalanceDriftRate = 0
					rider.BalanceMaxDriftRate = 0
				rider.velocity = Vector2(150 if i%4!=2 else -150,100)
				await frames(1)
				Input.action_press("grind")
				await frames(5)
				assert(rider.IsGrinding, str(i))
				assert(kit.CheckGrind(view,caps[i%3]),str("entry ",i))
				if i==0: await picture(camera,body,"balance-entry")
				await frames(10)
				assert(kit.CheckGrind(view,caps[i%3]),str("hold ",i))
			elif family=="Grab":
				Input.action_press("trick_grab")
				await frames(2)
				if not casting: Input.action_release("trick_grab")
				await frames(3)
				if i==10: await picture(camera,body,"crail-reach")
				await frames(8)
				assert(rider.IsGrabbing and kit.CheckGrip(view,rider),str("grip ",i))
				if casting:
					assert(view.get_node("AttackGeometry").mesh.get_surface_count()>0)
					assert(view.get_node("CombatLighting").get_children().any(func(l):return l.visible))
					if rendered: assert(kit.CheckOrigin(view,mark),str("emitter ",i))
			else:
				var free = travel.call()
				Input.action_press("trick_flip")
				await frames(2)
				Input.action_release("trick_flip")
				var during = travel.call()
				await frames(2)
				var settling = travel.call()
				assert(free.length()>1 and during.distance_to(free)<.75,str("flip entry ",i))
				assert(settling.length()>0 and settling.length()<during.length(),str("flip blend ",i))
				await frames(1)
				if i==3: await picture(camera,body,"cork-start")
				await frames(roundi(60*duration*.34)-4)
				assert(rider.IsFlipping and board.basis.is_finite() and not board.basis.is_equal_approx(Basis.IDENTITY))
				assert(travel.call().length()<.001)
				assert(kit.ArmAngles(view,rider).distance_to(start)>.2,str("open ",i))
			var title: String = rider.LastStartedTrickName
			assert(not seen.has(title),title)
			seen[title] = true
			await picture(camera,body,"pose-%s-%02d"%[family,i])
			if family=="Grind":
				if i==0:
					var settled = board.basis
					var middle = kit.ArmAngles(view,rider)
					for direction in ["ui_right","ui_left","ui_right"]:
						Input.action_press(direction)
						await frames(24 if direction=="ui_left" else 12)
						Input.action_release(direction)
						assert(rider.IsGrinding and kit.CheckGrind(view,caps[0]) and board.basis.is_equal_approx(settled))
						if abs(rider.GrindBalance)>.3:
							assert(kit.ArmAngles(view,rider).distance_to(middle)>.18)
							await picture(camera,body,"balance-"+direction)
				Input.action_release("grind")
				Input.action_press("ride_jump")
				await frames(ceili(duration*60))
				Input.action_release("ride_jump")
				await frames(8)
				assert(not rider.IsGrinding)
			elif family=="Grab":
				if casting:
					Input.action_press("ui_right")
					await frames(13)
					assert(kit.CheckGrip(view,rider))
					if rendered: assert(kit.CheckOrigin(view,mark),str("rotated emitter ",i))
					if i==10:
						assert(kit.CheckJet(view,1))
						await picture(camera,body,"crail-turn")
					Input.action_release("ui_right")
					await capture("grab-cast-"+str(i))
					Input.action_release("trick_grab")
					await frames(6)
					if i==10: await picture(camera,body,"crail-release")
					await frames(14)
				else:
					# Even with no During chip and the button up, the full
					# authored time must pass before the combo gets credit.
					await frames(ceili(60*duration)-(Engine.get_physics_frames()-press))
					assert(rider.IsGrabbing and rider.CurrentComboSummary.is_empty(),title)
					await frames(4) # start tick and rounding of three phases
				assert(not rider.IsGrabbing and rider.CurrentComboSummary == title,title)
				for node in body.find_children("Extension","Node3D",true,false): assert(not node.visible)
			else:
				var open = kit.ArmAngles(view,rider)
				await frames(roundi(60*duration*.33))
				assert(kit.ArmAngles(view,rider).distance_to(open)>.1,str("catch ",i))
				if i==3: await picture(camera,body,"cork-tuck")
				await frames(roundi(60*duration*.24))
				if i==3: await picture(camera,body,"cork-catch")
				await frames(ceili(60*duration*.09)+2)
				assert(not rider.IsFlipping)
		print("Checked ",count," ",family," techniques")
	# Reverse with one or both hands closed. The deck and grip locations stay
	# in the carrier's frame while the shoulders and the free emitter turn.
	for form in [10,19]:
		rider.ResetTransientState()
		rider.rotation = 0
		rider.position = Vector2(450,-455)
		rider.velocity = Vector2(70,0)
		mark.position = rider.position+Vector2(122,-25)
		kit.EquipForm(rider,"Grab",form,true)
		await frames(16)
		Input.action_press("trick_grab")
		await frames(13)
		assert(kit.CheckGrip(view,rider))
		var held = board.basis
		rider.velocity.x = -70
		for tick in 14:
			await physics_frame
			assert(rider.IsGrabbing and board.basis.is_equal_approx(held))
			assert(kit.CheckGripFrom(view,rider,1),str("held turn ",form," frame ",tick))
			if rendered and tick==5:
				assert(kit.CheckOrigin(view,mark))
				await picture(camera,body,"held-turn-"+str(form))
		assert(body.basis.x.x<-.95)
		Input.action_release("trick_grab")
		await frames(15)
	# Approach below wake speed. Steer against travel so the shoulders and
	# both pack ports reverse in depth during the same turn.
	var geometry = view.get_node("AttackGeometry").mesh
	for action in ["ui_left","ui_right"]:
		var turn = 1 if action=="ui_right" else -1
		rider.ResetTransientState()
		rider.position = Vector2(450,-455)
		rider.rotation = 0
		rider.velocity = Vector2(-95*turn,0)
		await frames(35)
		assert(geometry.get_surface_count()==0 and rider.velocity.x*turn<0)
		Input.action_press(action)
		await frames(14)
		assert(geometry.get_surface_count()==1 and abs(board.basis.x.y)>.1)
		assert(kit.CheckJet(view,turn),action)
		await picture(camera,body,"jet-"+action)
		# Check the nozzles and tips in pack space all the way round, including
		# the rotation wrap when the rider is upside down.
		var inverted = false
		for tick in 50:
			await physics_frame
			assert(kit.CheckJet(view,turn),str([action,tick]))
			if not inverted and body.basis.y.y<-.95:
				inverted = true
				await picture(camera,body,"jet-inverted-"+action)
		assert(inverted and rider.velocity.x*turn>0)
		assert(rider.AirFlips==1 and rider.CurrentComboSummary.contains("Backflip"))
		await picture(camera,body,"jet-catch-"+action)
		options.SetFeedback(true,false)
		await frames(2)
		assert(geometry.get_surface_count()==0)
		Input.action_release(action)
		options.SetVisualOptions(false)
	if rendered and "--motion" in OS.get_cmdline_user_args():
		await record_motion(camera,body,rider,kit,rails[0],mark)
	await check_finishes(camera,view,body,board,rider,kit)
	for node in [route,kit,options]: node.queue_free()
	await finish("TECHNIQUE SMOKE PASSED")

func check_finishes(camera,view,body,board,rider,kit):
	var surfaces = ["Girder","Vine","IceShelf","Timber","Stone","Geode","Neon"]
	var shapes = {}
	camera.size = 108
	for i in surfaces.size():
		rider.ResetTransientState()
		rider.rotation = 0
		rider.position = Vector2(450,-455)
		rider.velocity = Vector2.ZERO
		kit.EquipForm(rider,"Grab",19,false)
		kit.DressRider(rider,i%6,5 if i%2==1 else 2)
		await frames(18)
		shapes[board.mesh] = true
		Input.action_press("ui_right")
		await frames(13)
		assert(kit.CheckJet(view,1))
		await picture(camera,body,"drive-"+str(i))
		Input.action_release("ui_right")
		Input.action_press("trick_grab")
		await frames(14)
		assert(kit.CheckGrip(view,rider),str("custom grip ",i))
		Input.action_release("trick_grab")
		await frames(14)
		rider.ResetTransientState()
		kit.EquipForm(rider,"Grind",0,false)
		kit.DressRider(rider,i%6,5 if i%2==1 else 2)
		var index = view.get_child_count()
		var rail = kit.ContactRail(current_scene,surfaces[i])
		var span = view.get_child(index)
		var cap = span.find_child("GrindEdge",true,false)
		rider.position = rail.global_position-Vector2(66,10)
		rider.velocity = Vector2(220,85)
		Input.action_press("grind")
		await frames(19)
		assert(rider.IsGrinding and kit.CheckGrind(view,cap),surfaces[i])
		assert(view.get_node("AttackGeometry").mesh.get_surface_count()==1)
		await picture(camera,body,"contact-"+surfaces[i])
		Input.action_release("grind")
		rider.ResetTransientState()
		# Static spans normally live for the whole route.
		span.queue_free()
		rail.get_parent().queue_free()
	assert(shapes.size()==6)
