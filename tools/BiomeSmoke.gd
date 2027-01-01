extends "res://tools/RouteSmoke.gd"

func place(rider,tile,x):
	rider.ResetTransientState()
	rider.position = tile.position+Vector2(x,tile.LeftGroundY-4)
	rider.velocity = Vector2.ZERO
	await frames(9)
	assert(rider.is_on_floor())

func jump(rider):
	hold("ride_jump",true)
	await frames(33)
	hold("ride_jump",false)
	await frames(2)
	assert(rider.velocity.y < -400)

func check_gravity(rider,tile):
	var peaks = []
	var airtime = []
	for x in [70,213]:
		await place(rider,tile,x)
		await jump(rider)
		var peak = 0.
		for tick in 205:
			await physics_frame
			assert(not rider.BoostersActive and rider.GravityScale==1)
			peak = maxf(peak,tile.LeftGroundY+tile.position.y-rider.position.y)
			if rider.is_on_floor():
				airtime.append(tick)
				break
		assert(rider.is_on_floor())
		peaks.append(peak)
	assert(peaks[1]>peaks[0]*1.6,str(peaks))
	assert(airtime[1]>airtime[0]*1.5,str(airtime))
	await place(rider,tile,213)
	await jump(rider)
	hold("trick_flip",true)
	await frames(6)
	hold("trick_flip",false)
	assert(rider.IsFlipping)
	await check_drop(rider,tile,false)
	# Leave the floor before measuring gravity on either side of the boundary.
	rider.ResetTransientState()
	rider.position = tile.position+Vector2(1142,tile.RightGroundY-150)
	rider.velocity = Vector2(240,0)
	await frames(3)
	var drift = rider.velocity.y
	assert(rider.position.x>=tile.position.x+1152 and drift>11 and drift<14,str([drift,rider.position-tile.position]))
	await physics_frame
	assert(rider.velocity.y-drift>15 and rider.velocity.y-drift<18)
	print("Normal / low gravity jump heights: ",peaks," airborne ticks after release: ",airtime)

func check_drop(rider,tile,reduced):
	# Holding forward over the ledge should leave the board level for the
	# whole descent. On the second pass, complete a flip with Reduced Motion.
	await place(rider,tile,175)
	var before = current_scene.GetTotalCollectedMinerals()
	hold("ui_right",true)
	var falling = 0
	var max_fall = 0.
	var depth = [480,556,360][tile.Variant]
	assert(tile.RightGroundY-tile.LeftGroundY==depth)
	for tick in 300:
		await physics_frame
		assert(not rider.IsRecovering and not rider.BoostersActive)
		if not rider.is_on_floor():
			falling += 1
			max_fall = maxf(max_fall,rider.velocity.y)
			if reduced:
				hold("trick_flip",falling>=35 and falling<41)
				if falling==41: assert(rider.IsFlipping)
			elif falling==66 and tile.Variant==0: await capture("gravity-pocket")
		elif falling>0: break
	# Add half the time spent accelerating up to terminal speed.
	var expected = depth/rider.PocketFallSpeed + .5*rider.PocketFallSpeed/(rider.PocketGravity*980)
	assert(absf(falling-expected*60)<4 and is_equal_approx(max_fall,rider.PocketFallSpeed),str([falling,max_fall]))
	assert(absf(rider.position.y-tile.position.y-tile.RightGroundY)<1)
	assert(current_scene.GetTotalCollectedMinerals()==before+(0 if reduced else 1),"Collect the crystal only once")
	await frames(85)
	hold("ui_right",false)
	assert(rider.position.x>tile.position.x+1280 and rider.is_on_floor() and not rider.IsRecovering)
	print("Gravity drop: ",falling," ticks; terminal speed ",max_fall)

func check_vents(rider,tile,count,height,label):
	await place(rider,tile,115)
	hold("ui_right",true)
	var launches = 0
	var peak = 0.
	var ascending = false
	var since_launch = -1
	var reef = label=="reef-jets"
	var field = current_scene.find_child("ReefJets" if reef else "Geyser",true,false)
	var spray = field.get_node("Bubbles" if reef else "Cinders").material_override
	var mouth = field.get_node("VentMouth").material_override
	for tick in 380:
		await physics_frame
		var local = rider.position-tile.position
		if rider.velocity.y < -300 and not ascending:
			launches+=1
			ascending = true
			if launches==1: since_launch = 0
		if since_launch>=0:
			since_launch+=1
			if since_launch==11:
				assert(spray.get_shader_parameter("burst")>0)
				assert(mouth.get_shader_parameter("burst")==spray.get_shader_parameter("burst"))
				if tile.Variant==0: await capture(label)
		if rider.is_on_floor(): ascending = false
		peak = maxf(peak,tile.LeftGroundY-local.y)
		if local.x>1150 and rider.is_on_floor(): break
	hold("ui_right",false)
	assert(launches==count and absf(peak-height)<10,str([launches,peak]))
	assert(spray.get_shader_parameter("burst")==0)
	assert(rider.is_on_floor() and rider.position.x-tile.position.x>1150)
	print(label," launches: ",launches," apex: ",peak)

func check_storm(rider,tile):
	await place(rider,tile,170)
	hold("ui_right",true)
	await frames(70)
	var low = rider.velocity.x
	assert(low>0 and low<rider.GroundSpeed*.8)
	var storm = current_scene.find_child("Weather",true,false).material_override
	assert(storm.get_shader_parameter("storm").z>.95)
	if tile.Variant==0: await capture("sand-headwind")
	await jump(rider)
	hold("ui_right",false)
	await frames(32)
	assert(rider.velocity.x>rider.GroundSpeed)
	if tile.Variant==0: await capture("sand-tailwind")
	print("Headwind / tailwind speed: ",low," / ",rider.velocity.x)
	await place(rider,tile,1165)
	hold("ui_right",true)
	await frames(23)
	hold("ui_right",false)
	assert(is_equal_approx(rider.velocity.x,rider.GroundSpeed))

func record_fields(rider,fields):
	current_scene.get_node("Hud").hide()
	# Show the full fall, both jets and each landing at riding speed.
	var starts = [195,110,323,92]
	var lengths = [210,216,120,120]
	for i in fields.size():
		await place(rider,fields[i],starts[i])
		hold("ui_right",true)
		await frames(36)
		for tick in lengths[i]:
			if i==3:
				hold("ride_jump",tick<34)
				hold("ui_right",tick<34)
			if tick%2==0: await motion_frame("field",i,tick)
			await physics_frame
		hold("ui_right",false)
		assert(rider.is_on_floor() and not rider.IsRecovering,str([i,rider.position-fields[i].position]))

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	assert(fixtures.PrepareFields(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(10)
	var rider = current_scene.get_node("Player")
	rider.GodMode = true
	var fields = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return "Kind" in t)
	assert(fields.size()==4 and fixtures.CheckDeck(current_scene))
	var reef = current_scene.find_child("ReefJets",true,false)
	var jet = reef.get_node("Current").material_override
	var bubbles = reef.get_node("Bubbles").material_override
	var tail = reef.get_node("ReefFish").get_child(0)
	var sock = current_scene.find_child("Sandstorm",true,false).get_node("Windsock")
	assert(tail.mesh is ArrayMesh and tail.position == Vector3(-4,0,0))
	assert(sock.multimesh.instance_count == 5 and sock.multimesh.mesh is ArrayMesh)
	var debris = current_scene.find_child("DriftingDebris",true,false)
	assert(debris and not current_scene.find_child("FieldMarkers",true,false))
	assert(not current_scene.find_child("LowGravity",true,false).has_node("Cascade"))
	var motion = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(motion)
	for reduced in [true,false]:
		motion.SetVisualOptions(reduced)
		await frames(3)
		var start = debris.transform
		var fin = tail.transform
		var cloth = sock.transform
		await frames(8)
		assert(debris.transform.is_equal_approx(start)==reduced)
		assert(tail.transform.is_equal_approx(fin)==reduced)
		assert(sock.transform.is_equal_approx(cloth)==reduced)
		assert((jet.get_shader_parameter("clock")==0)==reduced)
		assert(bubbles.get_shader_parameter("clock")==jet.get_shader_parameter("clock"))
		assert(reef.get_node("VentMouth").material_override.get_shader_parameter("clock")==jet.get_shader_parameter("clock"))
	await check_gravity(rider,fields[0])
	var layout = fields[0].Variant
	await check_vents(rider,fields[1],[2,3,2][layout],rider.ReefLaunchHeight,"reef-jets")
	await check_vents(rider,fields[2],1+layout,rider.GeyserLaunchHeight,"lava-geyser")
	await check_storm(rider,fields[3])
	motion.SetVisualOptions(true)
	await check_drop(rider,fields[0],true)
	motion.SetFeedback(false,true)
	rider.ResetTransientState()
	rider.position = fields[2].position+Vector2([536,266,215][layout],160)
	rider.velocity = Vector2.ZERO
	await frames(5)
	var spray = current_scene.find_child("Geyser",true,false).get_node("Cinders").material_override
	assert(rider.velocity.y < -500 and spray.get_shader_parameter("burst")==0)
	await frames(116)
	assert(rider.is_on_floor(),"A stationary rider should land without relaunching")
	motion.SetVisualOptions(false)
	if "--motion" in OS.get_cmdline_user_args() and DisplayServer.get_name()!="headless":
		await record_fields(rider,fields)
	fixtures.queue_free()
	await finish("BIOME SMOKE PASSED")
