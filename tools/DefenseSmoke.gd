extends "res://tools/MissionSmoke.gd"

var player
var view
var kit
var options
var camera
var origin
var record := false

func reset(id,held="",armored=false):
	Input.action_release("trick_grab")
	player.ResetTransientState()
	kit.EquipGuard(player,id,held,armored)
	player.ReviveAt(origin)
	await frames(51)
	assert(player.InvulnerabilityTimeRemaining==0 and player.Life==100)

func round_hit(id,amount,loss,push,side,take,steady=false,dim=false):
	await reset(id)
	options.SetFeedback(steady,dim)
	var shooter = preload("res://scenes/enemies/Drone.tscn").instantiate()
	shooter.process_mode = Node.PROCESS_MODE_DISABLED
	shooter.MaxHealth = 100
	shooter.position = origin+Vector2(88*side,-28)
	current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors").add_child(shooter)
	camera.position = Vector3(origin.x+side*36,-origin.y+18,0)+camera.basis.z*520
	Input.action_press("trick_grab")
	await frames(33) # Let the activation fade before testing the incoming round.
	assert(player.IsGrabbing)
	var feedback = current_scene.get_node("Hud/CombatFeedback")
	var lamps = view.get_node("CombatLighting").get_children()
	var pulse = false
	var recoil = 0.
	var round_model
	var closest = INF
	for tick in 60:
		if tick==3:
			var index = view.get_child_count()
			kit.ShootAt(player,shooter,amount)
			round_model = view.get_child(index)
		if record and take>=0 and tick%2==0: await motion_frame("defense",take,tick)
		await physics_frame
		if is_instance_valid(round_model) and round_model.visible:
			var delta = round_model.position-view.get_node("Rider").position
			closest = minf(closest,Vector2(delta.x,delta.y).length())
		if dim: assert(lamps.all(func(l): return not l.visible))
		for lamp in lamps:
			if lamp.visible and is_equal_approx(lamp.omni_range,61):
				pulse = true
				assert((lamp.position.x-player.position.x)*side>18)
		recoil = maxf(recoil,kit.Recoil(feedback,player))
		if tick==28 and id=="hardlight_shield" and DisplayServer.get_name()!="headless":
			# The six vertices of the lit honeycomb must point toward the shooter.
			var strokes = view.get_node("ImpactGeometry").mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
			var cells = 0
			for uv in strokes:
				if uv.x!=5: continue
				assert(cos(uv.y-1.-PI)*side>.8)
				cells+=1
			assert(cells==6)
		if tick==28 and steady:
			assert(view.get_node("ImpactGeometry").mesh.get_surface_count()==1)
			assert(view.get_node("SmokeGeometry").mesh.get_surface_count()==0)
	print("Guard ",[id,player.Life,player.Barrier,player.velocity.x,recoil,pulse,closest])
	assert(is_equal_approx(player.Life,100.-loss),id)
	assert(is_equal_approx(player.velocity.x,-side*push),id)
	assert(player.IsGrabbing==(push==0),id)
	assert((recoil>0)==(push>0 and not steady),id)
	assert(pulse==(not dim and id!=""),id)
	assert(closest<31 and (closest>22)==(id not in ["","safety_net"]),id)
	if id=="hardlight_shield":
		assert(player.Barrier==10 and kit.CheckGrip(view,player))
		for mesh in view.get_node("Rider").find_children("*","MeshInstance3D",true,false):
			var wear = mesh.get_instance_shader_parameter("impact_state")
			assert(wear==null or wear.x==0)
	if id=="mirror_coil": assert(shooter.CurrentHealth<100)
	if steady: assert(view.get_node("ImpactGeometry").mesh.get_surface_count()==0)
	shooter.queue_free()
	options.SetFeedback(false,false)

func near_miss():
	await reset("hardlight_shield")
	Input.action_press("trick_grab")
	await frames(33)
	# This crosses the visible rim but passes just above the rider's hitbox.
	var index = view.get_child_count()
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	var round = options.SampleShot(actors,player.position+Vector2(-56,-36),0,player)
	var model = view.get_child(index)
	await physics_frame
	var last = model.position.x
	for tick in 27:
		await physics_frame
		assert(is_equal_approx(model.position.x-last,4.))
		last = model.position.x
	assert(player.Life==100 and player.Barrier==20 and player.IsGrabbing)
	round.queue_free()

func layered_guard():
	await reset("hardlight_shield","mirror_coil")
	ride_button(JOY_BUTTON_DPAD_UP,true)
	await frames(2)
	ride_button(JOY_BUTTON_DPAD_UP,false)
	var mark = dummy(player,Vector2(105,0),100)
	Input.action_press("trick_grab")
	await frames(33)
	assert(player.IsGrabbing and player.Barrier==20 and player.ChannelPower>1)
	# A held coil absorbs part of the shot first. The barrier covers the rest.
	player.ReceiveHit(2,mark,true,false,false)
	var left = player.Barrier
	assert(left>2 and left<4 and player.Life==100 and player.IsGrabbing)
	assert(Input.get_joy_vibration_strength(0).is_equal_approx(Vector2(.41,.055)))
	await frames(3)
	assert(player.velocity.x==0 and is_equal_approx(player.Barrier,left))
	# The coil is cooling down. Only the last few barrier points apply.
	player.ReceiveHit(1,mark,true,false,false)
	assert(player.Barrier==0 and not player.IsGrabbing)
	var snap = Input.get_joy_vibration_strength(0)
	assert(is_equal_approx(snap.x,.73) and snap.y>.5,str(snap))
	# A speed pad would replace the pending knockback impulse. A grind
	# bonus off the rail requests the same vibration without moving Ren.
	player.ApplyGrindBoost(1.0,.01,0.,1.0)
	assert(Input.get_joy_vibration_strength(0)==snap)
	assert(is_equal_approx(player.Life,90+left))
	await frames(2)
	assert(is_equal_approx(player.velocity.x,-70*(1-left/10)))
	if DisplayServer.get_name()!="headless":
		var sounds = root.get_node("GameState/Sounds")
		assert(sounds.get_node("ShieldBreak").playing and sounds.get_node("Damage").playing)
	await frames(4)
	await capture("shield-break")
	mark.queue_free()

func rail_readouts():
	# Keep a live rail catch and hits on both sides of the balance meter.
	# Compare two renders of the same paused frame with numbers toggled.
	camera.current = false
	var hud = current_scene.get_node("Hud")
	hud.show()
	var layer = hud.get_node("CombatFeedback")
	kit.TuneBoard(player)
	seed(731)
	var actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	for i in 8:
		var mob
		if i%2==0:
			mob = dummy(player,Vector2((i-2.5)*53,origin.y+22-player.position.y),300)
		else:
			mob = preload("res://scenes/enemies/Drone.tscn").instantiate()
			mob.process_mode = Node.PROCESS_MODE_DISABLED
			mob.MaxHealth = 300
			mob.position = player.position+Vector2((i-3.8)*50,-42 if i in [1,5] else 6)
			actors.add_child(mob)
		options.Strike(player,mob,i%6,1,3+i,i%3==0)
	await frames(4)
	assert(player.IsGrinding)
	assert(not ("\n"+hud.get_node("ActiveEffects").text).contains("\nShield   "))
	paused = true
	await capture("rail-readouts")
	var full = root.get_texture().get_image()
	options.SetNumbers(false)
	layer.queue_redraw()
	await RenderingServer.frame_post_draw
	var quiet = root.get_texture().get_image()
	var spot = view.get_node("Rider").global_position
	var center = root.get_camera_3d().unproject_position(spot)
	var scale = full.get_width()/960.
	var changed = 0
	var critical = 0
	for y in range(74,440):
		for x in range(6,954):
			var px = Vector2i(Vector2(x,y)*scale)
			var diff = full.get_pixelv(px)-quiet.get_pixelv(px)
			if maxf(absf(diff.r),maxf(absf(diff.g),absf(diff.b)))<.16: continue
			changed+=1
			var ink = full.get_pixelv(px)
			if ink.r>.9 and ink.g>.65 and ink.b<.5: critical+=1
			var at = Vector2(x,y)-center
			assert(absf(at.x)>81 or absf(at.y+82)>37,str(at))
			assert(absf(at.x)>34 or absf(at.y)>35,str(at))
	assert(changed>150 and critical>20,str([changed,critical]))
	options.SetNumbers(true)
	paused = false

func contact_guard():
	# Phase Skin stops contact. A shot immediately afterward can still land.
	await reset("","phase_skin")
	var mark = dummy(player,Vector2(90,0),100)
	Input.action_press("trick_grab")
	await frames(33)
	player.ReceiveHit(1,mark,false,false,false)
	await frames(3)
	assert(player.Life==100 and player.IsGrabbing and player.velocity.x==0)
	assert(kit.CheckGrip(view,player))
	player.ReceiveHit(1,mark,true,false,false)
	await frames(2)
	assert(player.Life==90 and not player.IsGrabbing and player.velocity.x==-70)
	# Held plating only cushions contact. Passive contact resistance reduces
	# damage, while the separate knockback roll changes the shove.
	for bullet in [false,true]:
		await reset("","kiln_plating",true)
		Input.action_press("trick_grab")
		await frames(33)
		assert(player.IsGrabbing and player.ChannelPower>1)
		var through = 1. if bullet else 1.-.35*player.ChannelPower
		player.ReceiveHit(1,mark,bullet,false,false)
		await frames(2)
		assert(is_equal_approx(player.Life,100.-(10 if bullet else 9)*through))
		assert(is_equal_approx(player.velocity.x,-70*.8*through))
	mark.queue_free()

func rail_guard():
	await reset("")
	player.position.y -= 68
	var rail = preload("res://scenes/world/GrindRail.tscn").instantiate()
	rail.Width = 540
	rail.position = player.get_node("BoardContact").global_position+Vector2(160,2)
	current_scene.add_child(rail)
	player.velocity = Vector2(172,47)
	Input.action_press("grind")
	await frames(35)
	assert(player.IsGrinding and player.Barrier==20)
	var start = player.GrindBalance
	var mark = dummy(player,Vector2(135,0),100)
	player.ReceiveHit(1,mark,true,false,false)
	assert(player.Life==100 and player.Barrier==10 and player.GrindBalance==start)
	var lights = view.get_node("CombatLighting").get_children()
	var at = player.position
	for tick in 9:
		await physics_frame
		assert(lights.any(func(lamp):
			if not lamp.visible or not is_equal_approx(lamp.omni_range,61): return false
			return absf(lamp.position.x-player.position.x-25)<2))
	assert(player.position.x-at.x>20)
	start = player.GrindBalance
	player.ReceiveHit(2,mark,true,false,false)
	assert(player.Life==90 and player.Barrier==0 and player.IsGrinding)
	assert(is_equal_approx(start-player.GrindBalance,.125))
	player.ReceiveHit(2,mark,true,false,false)
	assert(player.Life==90 and is_equal_approx(start-player.GrindBalance,.125))
	if DisplayServer.get_name()!="headless": await rail_readouts()
	Input.action_release("grind")

func run():
	var route = load("res://tools/RouteFixtures.cs").new()
	kit = load("res://tools/TrickFixtures.cs").new()
	options = load("res://tools/MobFixtures.cs").new()
	for node in [route,kit,options]: root.add_child(node)
	assert(route.PrepareGallery(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	for mob in get_nodes_in_group("mobs"): mob.process_mode = Node.PROCESS_MODE_DISABLED
	for layer in current_scene.find_children("*","CanvasLayer",true,false): layer.visible = false
	player = current_scene.get_node("Player")
	player.position.x = 260
	await frames(60)
	assert(player.is_on_floor())
	origin = player.position+Vector2.UP*22
	player.GravityScale = .001
	view = root.get_camera_3d().get_parent()
	camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 106
	camera.rotation_degrees.x = -13
	current_scene.add_child(camera)
	camera.current = true
	record = DisplayServer.get_name()!="headless" and "--motion" in OS.get_cmdline_user_args()
	await round_hit("hardlight_shield",1,0,0,1,0)
	await round_hit("hardlight_shield",1,0,0,-1,-1,true,true)
	await round_hit("mirror_coil",1,0,0,-1,1)
	await round_hit("adaptive_shell",2,8,28,1,2)
	await round_hit("kiln_plating",1,4,28,-1,3)
	await round_hit("adaptive_shell",2,8,28,-1,-1,true)
	await round_hit("kiln_plating",1,4,28,1,-1,false,true)
	await round_hit("ice_aegis",1,0,0,1,-1)
	await round_hit("capacitor_guard",1,0,0,-1,-1)
	await round_hit("safety_net",1,10,0,1,-1)
	await round_hit("",1,10,70,1,-1)
	await near_miss()
	await layered_guard()
	await contact_guard()
	await rail_guard()
	for node in [route,kit,options]: node.queue_free()
	await finish("DEFENSE SMOKE PASSED")
