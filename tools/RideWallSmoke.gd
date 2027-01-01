extends "res://tools/MissionSmoke.gd"

var intrusions = []

func check_surface(model,tile):
	var floor_y = -tile.position.y-tile.LeftGroundY
	var face = Vector4(tile.position.x+156,floor_y+8,316,208)
	var pieces = [model]+model.get_children()
	for part in pieces:
		assert(part is MultiMeshInstance3D and part.multimesh.instance_count>0)
		assert(part.get_instance_shader_parameter("ride_face")==face)
	# The headless renderer doesn't keep the individual instance bounds.
	if DisplayServer.get_name()!="headless":
		var bounds = model.get_aabb()
		for part in pieces:
			bounds = bounds.merge(part.get_aabb())
			if part.get_aabb().end.z >= -8:
				intrusions.append([tile.Zone,model.name,part.name,part.get_aabb().end.z])
		assert(bounds.position.x <= face.x and bounds.end.x >= face.x+face.z)
		assert(bounds.position.y <= floor_y and bounds.end.y >= face.y+face.w)
	return true

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	assert(fixtures.PrepareRideWalls(root.get_node("GameState")))
	fixtures.free()
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	await frames(8)
	var rider = current_scene.get_node("Player")
	var guide = current_scene.get_node("Hud/RideGuide")
	current_scene.get_node("Hud").hide()
	var view = root.get_camera_3d().get_parent()
	var tiles = current_scene.find_child("TileGenerator",true,false).get_children()
	var profiles = {}
	var markings: ShaderMaterial
	for tile in tiles:
		if not tile.has_method("GetGroundYAt"): continue
		var model = view.get_node_or_null("RideWall%d"%roundi(tile.position.x/1280))
		if not tile.Transition:
			assert(model==null)
			continue
		assert(model and check_surface(model,tile))
		if profiles.is_empty():
			for x in [-400,0,156,470,480,-30]:
				rider.position = tile.position+Vector2(x,tile.LeftGroundY-88)
				rider.velocity = Vector2.ZERO
				await frames(3)
				assert((guide.visible and guide.text.contains("Wall ride")) == (x<=472),str(x,guide.text))
		var sign = view.get_node("Destination%d"%roundi(tile.position.x/1280))
		assert(sign.position.x == tile.position.x+640 and not sign.get_node("Caption").text.is_empty())
		markings = model.material_override
		var zone = tile.Zone
		if not profiles.has(zone): profiles[zone] = []
		var profile = model.get_meta("profile")
		assert(profile not in profiles[zone])
		profiles[zone].append(profile)
		rider.ResetTransientState()
		# Approach from either side, including descents into the top 48 px.
		var reverse = profiles[zone].size()==2
		var facing = -1 if reverse else 1
		rider.position = tile.position+Vector2(375 if reverse else 245,tile.LeftGroundY-(202 if reverse else 87))
		rider.velocity = Vector2(facing*200,30 if reverse else -184)
		await frames(2)
		var before = rider.velocity
		Input.action_press("ride_style")
		await frames(2)
		Input.action_release("ride_style")
		await frames(9)
		assert(rider.IsWallRiding and not rider.IsGrinding)
		assert(not guide.visible or not guide.text.contains("Wall ride"))
		assert(rider.velocity.x*facing>=200 and rider.velocity.x*facing<210)
		assert(rider.velocity.y>before.y and rider.velocity.y-before.y<80 and rider.Momentum>0)
		var board = view.get_node("EnergyBoard")
		assert(board.basis.y.z>.8 and board.position.z<0,str(board.transform))
		if DisplayServer.get_name()!="headless":
			assert(markings.get_shader_parameter("wall_contact").z>0)
		await capture("wall-%02d-%d"%[zone,profiles[zone].size()])
		var speed = rider.velocity.x
		Input.action_press("ride_jump")
		await frames(2)
		Input.action_release("ride_jump")
		assert(not rider.IsWallRiding and rider.velocity.y < -400 and absf(rider.velocity.x-speed)<1)
		await frames(4)
		assert(not rider.IsWallRiding and not tile.has_node("SkyRail"))
	assert(profiles.size()==22 and profiles.values().all(func(pair): return pair.size()==2))
	assert(intrusions.is_empty(),str(intrusions))
	if DisplayServer.get_name()!="headless":
		assert(markings.get_shader_parameter("wall_contact").z==0)
		var clock = markings.get_shader_parameter("breeze").x
		await frames(6)
		assert(markings.get_shader_parameter("breeze").x>clock)
		var options = load("res://tools/MobFixtures.cs").new()
		root.add_child(options)
		options.SetFeedback(true,false)
		await frames(6)
		assert(markings.get_shader_parameter("breeze")==Vector2.ZERO)
		options.SetFeedback(false,false)
		options.free()
	await finish("RIDEWALL SMOKE PASSED")
