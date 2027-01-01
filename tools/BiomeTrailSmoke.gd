extends "res://tools/MissionSmoke.gd"

const REEF = 6
const TAKES = [REEF,16,2,4] # Underwater, Cinder vents, Jungle, Desert

func place(rider,tile,x):
	rider.ResetTransientState()
	rider.position = tile.position+Vector2(x,tile.LeftGroundY-2)
	rider.velocity = Vector2.ZERO
	await frames(8)
	assert(rider.is_on_floor())

func bubble_opacity(mesh):
	# The idle rider has no other effects in this mesh.
	var peak = 0.
	for color in mesh.surface_get_arrays(0)[Mesh.ARRAY_COLOR]:
		peak = maxf(peak,color.a)
	return peak

func check_bubbles(rider,tile,options,mesh,smoke):
	await place(rider,tile,320)
	await frames(75)
	assert(mesh.get_surface_count()==1 and smoke.get_surface_count()==0)
	if DisplayServer.get_name()!="headless":
		var brushes = mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
		assert(brushes.size()>=60)
		for uv in brushes: assert(uv.x==6) # Bubble
		assert(mesh.get_aabb().size.y>44)
		var peak = bubble_opacity(mesh)
		assert(peak>.65 and peak<.91)
	await capture("reef-idle")
	options.SetFeedback(true,false)
	await frames(3)
	assert(mesh.get_surface_count()==0)
	options.SetFeedback(false,true)
	await frames(20)
	assert(mesh.get_surface_count()==1)
	if DisplayServer.get_name()!="headless": assert(bubble_opacity(mesh)<.47)
	options.SetVisualOptions(false)
	rider.UseDustFx = false
	await frames(4)
	assert(mesh.get_surface_count()==0)
	rider.UseDustFx = true
	rider.position.y -= 165
	await frames(3)
	Input.action_press("trick_flip")
	await frames(11)
	Input.action_release("trick_flip")
	assert(rider.IsFlipping and mesh.get_surface_count()==1)
	if DisplayServer.get_name()!="headless":
		assert(mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2].has(Vector2(6,0)))
	await capture("reef-flip")

func check_landing(mesh,zone):
	if DisplayServer.get_name()=="headless": return
	# The drop cleared the riding trail. Only check the main material:
	# the smaller pieces in the landing spray can change on each pass.
	var brushes = mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
	var brush = 0 # Plain leaves, filings and rock
	match zone:
		REEF: brush = 6 # Bubbles
		4,5,18: brush = 8 # Sand and powder halos
		7,19,20: brush = 3 # Crystals
		9,15,16,17: brush = 9 # Hot filaments
	assert(brushes.has(Vector2(brush,0)),str(zone))
	if zone!=REEF: assert(mesh.get_aabb().size.x>60,str(zone))

func record_trails(rider,tiles):
	var crop = Rect2i(root.size.x/12,root.size.y/4,root.size.x/2,root.size.y/2)
	for take in TAKES.size():
		await place(rider,tiles[TAKES[take]],930)
		if take==0:
			await frames(50)
		else:
			# A free fall leaves the landing clear of the test kit's Ollie attack.
			rider.position.y -= 99
			rider.velocity = Vector2(110,210)
			await frames(9)
		for tick in 90:
			if tick==(30 if take==0 else 9): Input.action_press("ui_right")
			if tick%2==0: await motion_frame("biome",take,tick,crop)
			await physics_frame
		Input.action_release("ui_right")
		assert(rider.is_on_floor() and not rider.IsRecovering)

func run():
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareWildlife(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	var rider = current_scene.get_node("Player")
	rider.GravityScale = 1
	rider.GodMode = true
	rider.UseWispFx = false
	current_scene.get_node("Hud").hide()
	call_group("mobs","queue_free")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	# PrepareWildlife makes one flat tile per biome followed by a descent.
	var regions = tiles.slice(0,tiles.find_custom(func(t): return t.Downhill))
	assert(regions.size()>=22)
	for tile in regions:
		for x in range(200,1200,80): tile.RemovePropsNear(Vector2(x,tile.LeftGroundY))
	await frames(10)
	var view = root.get_camera_3d().get_parent()
	var mesh = view.get_node("AttackGeometry").mesh
	var smoke = view.get_node("SmokeGeometry").mesh
	await check_bubbles(rider,tiles[REEF],options,mesh,smoke)
	# At the start of a border the reef still supplies the bubbles. Remove
	# the blend without moving, then let the detached ones finish rising.
	var border = tiles[REEF+1]
	border.Transition = true
	await place(rider,border,1)
	await frames(35)
	assert(mesh.get_surface_count()==1)
	border.Transition = false
	await frames(75)
	assert(mesh.get_surface_count()==0)
	for i in regions.size():
		var tile = regions[i]
		assert(tile.Zone==i)
		# Reach the open stretch past the rail for the comparison shots.
		await place(rider,tile,830)
		Input.action_press("ui_right")
		await frames(50)
		Input.action_release("ui_right")
		assert(rider.is_on_floor() and mesh.get_surface_count()==1,str(i))
		if i in [4,5,16,18,20]: assert(smoke.get_surface_count()==1)
		await capture("biome-ride-"+str(i))
		if i==2 and DisplayServer.get_name()!="headless":
			var ridge = view.get_node("NearRidge")
			var plants = ridge.find_children("*","MultiMeshInstance3D",true,false).filter(
				func(n): return n.multimesh.use_custom_data)[0].material_override
			var wake = plants.get_shader_parameter("board_wake")
			var spring = plants.get_shader_parameter("rebound")
			assert(wake.z>.5 and spring.z<0 and spring.x<wake.x-16,str([wake,spring]))
			rider.velocity = Vector2.ZERO
			await frames(2)
			assert(plants.get_shader_parameter("board_wake").z==0 and plants.get_shader_parameter("rebound").z<0)
			await frames(28)
			assert(plants.get_shader_parameter("rebound").z==0)
		if i==5 and DisplayServer.get_name()!="headless":
			var grooves = mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
			assert(grooves.has(Vector2(16,-1)) and grooves.has(Vector2(16,1)))
			rider.velocity = Vector2.ZERO
			await frames(84)
			assert(mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2].has(Vector2(16,1)))
			paused = true
			await capture("snow-tracks")
			var tracks = root.get_texture().get_image()
			view.get_node("AttackGeometry").hide()
			await capture("snow-clear")
			var bare = root.get_texture().get_image()
			var changed = 0
			for y in range(tracks.get_height()/3,tracks.get_height()*2/3):
				for x in range(tracks.get_width()/2):
					var diff = tracks.get_pixel(x,y)-bare.get_pixel(x,y)
					if absf(diff.g)>.085: changed+=1
			print("Snow grooves at rest: ",changed," changed pixels")
			assert(changed>tracks.get_width()/3)
			view.get_node("AttackGeometry").show()
			paused = false
			options.SetFeedback(true,false)
			await frames(4)
			assert(mesh.get_surface_count()==0)
			options.SetVisualOptions(false)
		rider.position.y -= 99
		rider.velocity = Vector2(0,210)
		await frames(4)
		assert(not rider.is_on_floor())
		for tick in 40:
			await physics_frame
			if rider.is_on_floor(): break
		await frames(11)
		assert(rider.is_on_floor() and mesh.get_surface_count()==1,str(i))
		check_landing(mesh,i)
		await capture("biome-land-"+str(i))
	print("Checked riding and landing in ",regions.size()," biomes")
	await frames(90)
	assert(mesh.get_surface_count()==0 and smoke.get_surface_count()==0)
	rider.UseWispFx = true
	if "--motion" in OS.get_cmdline_user_args() and DisplayServer.get_name()!="headless":
		await record_trails(rider,tiles)
	fixtures.queue_free()
	await finish("BIOMETRAIL SMOKE PASSED")
