extends "res://tools/MissionSmoke.gd"

var shoulders = {}
var finishes = {}
var coat_sheet: Texture2DArray

func check_materials(subject):
	for part in subject.find_children("*","MeshInstance3D",true,false):
		var mat = part.material_override
		var coats = mat.get_shader_parameter("coats")
		var layer = mat.get_shader_parameter("coat_layer")
		if not coat_sheet:
			assert(coats is Texture2DArray and coats.get_layers()==8 and coats.has_mipmaps())
			assert(coats.get_width()==256 and coats.get_height()==256 and coats.get_format()==Image.FORMAT_RGBA8)
			coat_sheet = coats
		assert(coats==coat_sheet)
		assert(layer>=-1 and layer<coats.get_layers())
		if finishes.has(layer): assert(mat==finishes[layer])
		finishes[layer] = mat
		if layer==1: # Fur following the curved tail.
			var data = part.mesh.surface_get_arrays(0)
			assert(data[Mesh.ARRAY_TEX_UV].size()==data[Mesh.ARRAY_VERTEX].size())
			assert(data[Mesh.ARRAY_TANGENT].size()==4*data[Mesh.ARRAY_VERTEX].size())

func check_cottontail(head):
	# The eye has its own material. The nose and ear lining share the
	# surrounding fur's draw, with the grain suppressed on those vertices.
	assert(head.get_child(0).material_override.get_shader_parameter("coat_layer")==-1)
	for part in [head,head.get_child(1)]:
		assert(part.material_override.get_shader_parameter("coat_layer")==0)
		var fur = false
		var bare = false
		for uv in part.mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]:
			fur = fur or uv.y<.3
			bare = bare or uv.y>.9
		assert(fur and bare)

func read_shoulders(view,tiles):
	# Compare the contact point to the triangles on the visible rear edge.
	# Each animal stays on one tile throughout the test.
	for part in view.get_children():
		if not (part is MeshInstance3D and part.mesh is ArrayMesh and part.get_layer_mask_value(19)): continue
		var i = roundi(part.position.x/1280)
		if i<0 or i>=tiles.size() or not tiles[i].NaturalGround: continue
		var samples = {}
		for p in part.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
			if p.z==-22: samples[roundi(p.x)] = part.position.y+p.y
		if samples.size()==161: shoulders[tiles[i]] = samples
	assert(shoulders.size()==3)

func check_foot(tile,animal):
	assert(animal.visible and animal.scale.x>.69 and animal.scale.x<.80)
	var x = animal.position.x-tile.position.x
	var ground = tile.GetGroundYAt(x)
	assert(ground!=-1 and x>24 and x<1256, str([animal.name,x]))
	var height = animal.position.y+tile.position.y+ground
	if tile.NaturalGround:
		assert(absf(height-4)<4.5 and animal.position.z==-22)
		if shoulders.has(tile):
			var left = floori(x/8)*8
			var bank = shoulders[tile]
			assert(absf(animal.position.y-lerpf(bank[left],bank[left+8],(x-left)/8))<.01)
	else:
		assert(absf(height-3)<.01 and animal.position.z==-20)
	for part in animal.find_children("*","MeshInstance3D",true,false):
		assert(part.global_transform.is_finite())

func poses(subject):
	return [subject.transform]+subject.find_children("*","MeshInstance3D",true,false).map(func(p): return p.transform)

func check_escape(tile,animal,rider,side,options):
	var camera = root.get_camera_3d()
	var start = animal.position
	var x = start.x-tile.position.x
	var y = tile.GetGroundYAt(x-106*side if tile.NaturalGround else x)
	rider.position = tile.position+Vector2(x-106*side,y)
	await frames(14)
	check_foot(tile,animal)
	var launch = animal.position
	assert((launch.x-start.x)*side>1,str([animal.name,side,start,launch]))
	# Close in, then pass the animal. It should finish the same arc even
	# once the board is on the other side.
	rider.position.x = launch.x-44*side
	if tile.NaturalGround: rider.position.y = tile.position.y+tile.GetGroundYAt(rider.position.x-tile.position.x)
	var peak = 0.0
	var depth = launch.z
	var froze = false
	for tick in 50:
		await physics_frame
		rider.position.x += 4*side
		var p = animal.position
		assert(p.is_finite() and p.z<=depth and (p.x-launch.x)*side>=0)
		depth = p.z
		var floor_y = tile.GetGroundYAt(p.x-tile.position.x)
		assert(floor_y!=-1)
		var lip = Vector3(p.x,-tile.position.y-floor_y+3,start.z)
		var height = projected(camera,p).y-projected(camera,lip).y
		peak = maxf(peak,height)
		if not animal.visible:
			assert(height < -12 and p.z < -135)
			break
		if p.z < -68 and not froze:
			assert(animal.scale.x<.7 and animal.get_child(1).position.y>1)
			options.SetVisualOptions(true)
			await frames(2)
			var still = poses(animal)
			await frames(5)
			assert(still==poses(animal))
			options.SetVisualOptions(false)
			froze = true
	assert(froze and peak>14 and not animal.visible,str([animal.name,peak,animal.position]))
	await frames(12)
	assert(not animal.visible)

func check_scatter(tiles,rider,lane,options):
	# Approach a regional group from below, keeping the camera and its
	# follow lag active. A pass at ground level should leave it alone.
	options.SetVisualOptions(true)
	for i in range(1,5):
		var tile = tiles[i]
		rider.position = tile.position+Vector2(640,tile.GetGroundYAt(640))
		await frames(3)
		# The camera rests 55 units ahead of the rider. Account for the
		# extra horizontal distance to the flock along the same sightline.
		var camera = root.get_camera_3d()
		var flight = lane.global_position
		var dx = flight.x-rider.position.x-55*flight.z/camera.global_position.z
		if absf(dx)<=640:
			rider.position.x += dx
			await frames(20)
			break
	var lens = root.get_camera_3d()
	var gap = projected(lens,lane.global_position)-projected(lens,lens.get_parent().get_node("Rider").global_position)
	assert(absf(gap.x)<14,str([gap,lane.global_position,rider.position]))
	# Let the controller land and establish the camera's takeoff height.
	rider.ResetTransientState()
	rider.GravityScale = 1
	rider.process_mode = Node.PROCESS_MODE_INHERIT
	await frames(12)
	assert(rider.is_on_floor())
	var rest = lane.position.y
	options.SetVisualOptions(false)
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ride_jump")
	assert(absf(lane.position.y-rest)<6)
	rest = lane.position.y
	await frames(25)
	assert(not rider.is_on_floor() and lane.position.y>rest+20,str([lane.get_child(0).name,
		rest,lane.position,rider.position,lane.global_position.x-rider.position.x]))
	assert(lane.get_child(0).position.y-lane.get_child(1).position.y>26)
	await frames(150)
	assert(rider.is_on_floor() and absf(lane.position.y-rest)<17)

func photograph(index,flier,animal):
	# Keep a live pose and the ride pitch, but use the same fill and key
	# for every portrait so wing markings survive the brightest skies.
	paused = true
	var camera = root.get_camera_3d()
	var lighting = camera.get_parent().get_node("MissionLighting")
	lighting.hide()
	var stage = Node3D.new()
	current_scene.add_child(stage)
	stage.position.y = 5000
	var key = DirectionalLight3D.new()
	key.rotation_degrees = Vector3(-42,-38,0)
	key.light_color = Color("fff0d8")
	key.light_energy = .86
	stage.add_child(key)
	var rim = DirectionalLight3D.new()
	rim.rotation_degrees = Vector3(-23,133,0)
	rim.light_color = Color("94ccff")
	rim.light_energy = .68
	stage.add_child(rim)
	var lens = Camera3D.new()
	lens.environment = Environment.new()
	lens.environment.background_mode = Environment.BG_COLOR
	lens.environment.background_color = Color("1d3046")
	lens.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	lens.environment.ambient_light_color = Color("c8d6f4")
	lens.environment.ambient_light_energy = .49
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = 39
	lens.basis = camera.basis
	lens.position = lens.basis.z*500
	stage.add_child(lens)
	lens.current = true
	for subject in [flier,animal]:
		var sample = subject.duplicate()
		stage.add_child(sample)
		sample.basis = sample.basis.orthonormalized()
		# Center the actual pose, including tails, ears and folded wings.
		var bounds
		for part in sample.find_children("*","MeshInstance3D",true,false):
			var box = lens.global_transform.affine_inverse()*part.global_transform*part.get_aabb()
			bounds = box if bounds==null else bounds.merge(box)
		var p = bounds.get_center()
		sample.position += lens.basis*Vector3((-17 if subject==flier else 17)-p.x,-p.y,0)
	await capture("wildlife-%02d" % index)
	camera.current = true
	stage.queue_free()
	lighting.show()
	paused = false

func detail_lens(camera,height,clip):
	# Retain the full depth of the ride's sky and clouds in close-ups.
	var lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = height
	lens.basis = camera.basis
	lens.near = clip
	lens.far = camera.far
	current_scene.add_child(lens)
	lens.current = true
	return lens

func film(take,subject,air):
	# Track a single animal on its real stretch, clipping closer scenery.
	var camera = root.get_camera_3d()
	var scale = subject.get_parent().global_basis.x.length()
	var lens = detail_lens(camera,44*scale if air else 32,500-16*scale if air else 440)
	var start = subject.global_position
	for tick in 90:
		var center = start.lerp(subject.global_position,.7 if air else .82)
		lens.position = center + lens.basis.z*500 + Vector3.UP*(0 if air else 7)
		if tick%2==0: await motion_frame("wildlife",take,tick)
		await physics_frame
	camera.current = true
	lens.queue_free()

func check_wander(take,tile,animal,rider,record,walks):
	# Let the animal cross its own marks, stop to look around and set off
	# again. Keep some camera travel in the shot so each stop is visible.
	var start = animal.position
	var x = start.x-tile.position.x
	rider.position = tile.position+Vector2(x+(275 if x<640 else -275),tile.GetGroundYAt(x))
	var camera = root.get_camera_3d()
	var lens = detail_lens(camera,42,440) if record else null
	var head = animal.get_child(0).get_child(0)
	var ears = head.get_child_count()==3
	var blinked = false
	var twitched = false
	var gestured = false
	var rest_pose
	var ear_pose
	var last = start.x
	var direction = 0
	var stopped = 0
	var resumed = false
	for tick in 360:
		await physics_frame
		check_foot(tile,animal)
		if record and tick%3==0:
			lens.position = start.lerp(animal.position,.66)+lens.basis.z*500+Vector3.UP*7
			await motion_frame("wander",take,tick/3*2)
		var dx = animal.position.x-last
		last = animal.position.x
		if ears and head.get_child(0).scale.y<.25: blinked = true
		if dx==0:
			if stopped==0:
				rest_pose = head.basis
				if ears: ear_pose = head.get_child(1).basis
			stopped += 1
			if stopped>10:
				if head.basis.z.distance_to(rest_pose.z)>.1 or head.basis.y.distance_to(rest_pose.y)>.1:
					gestured = true
				if ears and head.get_child(1).basis.y.distance_to(ear_pose.y)>.1: twitched = true
			assert(stopped<96,str([animal.name,"stalled",stopped]))
		else:
			if stopped>14 and direction!=0:
				resumed = true
				walks.pauses.append(stopped)
				if direction==signf(dx): walks.continued += 1
				else: walks.turns += 1
			direction = signf(dx)
			stopped = 0
	if record:
		camera.current = true
		lens.free()
	assert(resumed and gestured and (not ears or blinked and twitched),
		str([animal.name,resumed,gestured,blinked,twitched]))

func check_waiting_rider(tile,animal,rider):
	# A stationary observer inside the alarm distance used to pin the
	# animal to the end of its run forever. Watch it move back after bolting.
	var start = animal.position.x
	rider.position = Vector2(start-102,tile.position.y+tile.GetGroundYAt(start-tile.position.x))
	var farthest = start
	var returned = false
	for tick in 300:
		await physics_frame
		check_foot(tile,animal)
		farthest = maxf(farthest,animal.position.x)
		assert(animal.position.x-rider.position.x>=68)
		if animal.position.x<farthest-4: returned = true
	assert(farthest-start>4 and returned,str([animal.name,start,farthest,animal.position]))

func ride_past(take,tile,animal,rider,side,record):
	# Hold the lens on the bank while the actual rider overtakes the animal.
	var camera = root.get_camera_3d()
	var start = animal.position
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = Vector2(start.x-207*side,tile.position.y+162)
	await frames(10)
	assert(rider.is_on_floor() and animal.visible)
	var lens = detail_lens(camera,167,0.05) if record else null
	if record:
		lens.position = start+lens.basis.z*500+Vector3.UP*22
	var action = "ui_right" if side>0 else "ui_left"
	rider.velocity.x = 190*side
	Input.action_press(action)
	var clearance = INF
	for tick in 90:
		await physics_frame
		if animal.visible and animal.position.z < -20:
			clearance = minf(clearance,(animal.position.x-rider.position.x)*side)
		if record and tick%2==0: await motion_frame("escape",take,tick)
	Input.action_release(action)
	if record:
		camera.current = true
		lens.free()
	assert((rider.position.x-start.x)*side>100 and not animal.visible,str([animal.name,start,rider.position,animal.position]))
	assert(is_finite(clearance) and clearance>14,str([animal.name,clearance]))

func run():
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareWildlife(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	var rider = current_scene.get_node("Player")
	rider.process_mode = Node.PROCESS_MODE_DISABLED
	call_group("mobs","queue_free")
	await frames(4)
	for layer in current_scene.find_children("*","CanvasLayer",true,false): layer.hide()
	var camera = root.get_camera_3d()
	var traffic = camera.get_parent().get_node("LocalTraffic")
	var wildlife = camera.get_parent().get_node("AmbientProps/GroundWildlife")
	var tiles = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_children().filter(
		func(t): return t.has_method("GetGroundYAt"))
	var rendered = DisplayServer.get_name()!="headless"
	if rendered: read_shoulders(camera.get_parent(),tiles)
	var animals = {}
	for animal in wildlife.get_children():
		var index = floori(animal.position.x/1280)
		assert(not animals.has(index) and index<tiles.size()-1)
		animals[index] = animal
		assert(poses(animal).size() in [7,9])
		check_foot(tiles[index],animal)
	for family in [wildlife,traffic]:
		for kind in ["CollisionObject3D","CollisionObject2D"]:
			assert(family.find_children("*",kind,true,false).is_empty())
	var names = []
	var record = rendered and "--motion" in OS.get_cmdline_user_args()
	var clips = [2,6,19,3,20,21]
	for i in 22:
		assert(animals.has(i),"Missing ground animal for biome %d"%i)
		var animal = animals[i]
		var tile = tiles[i]
		var local_x = animal.position.x-tile.position.x
		var x = local_x+192 if local_x<242 else local_x-192
		rider.position = tile.position+Vector2(x,tile.GetGroundYAt(x))
		await frames(9)
		assert(current_scene.SegmentIndex==i)
		var lane = traffic.get_child(1)
		var flier = lane.get_child(0)
		var other = traffic.get_child(2).get_child(0)
		assert(flier.get_child_count()==3 and lane.get_child_count()>=2)
		check_materials(flier)
		check_materials(animal)
		for k in 3:
			var part = flier.get_child(k)
			assert(part.mesh is ArrayMesh and part.mesh==other.get_child(k).mesh)
			assert(part.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
		var pair = [str(flier.name).trim_suffix("0"),str(animal.name).rsplit(" ",true,1)[0]]
		assert(not names.any(func(n): return n[0]==pair[0] or n[1]==pair[1]))
		names.append(pair)
		options.SetVisualOptions(true)
		await frames(3)
		var still = poses(animal)+poses(flier)
		var wing = flier.get_child(0).transform
		var foot = animal.get_child(1).transform
		var head = animal.get_child(0).get_child(0)
		if i==3: check_cottontail(head)
		var lane_x = Vector2(lane.position.x,traffic.get_child(2).position.x)
		await frames(7)
		assert(still==poses(animal)+poses(flier))
		assert(absf(wrapf(lane.position.x-lane_x.x,-685,685))<.01)
		options.SetVisualOptions(false)
		var moved = false
		var stroke = false
		var stepped = false
		for tick in 118:
			await physics_frame
			check_foot(tile,animal)
			check_traffic_lanes(traffic)
			moved = moved or animal.position!=still[0].origin
			stroke = stroke or flier.get_child(0).transform!=wing
			stepped = stepped or animal.get_child(1).transform!=foot
			if moved and stroke and tick>=42 and flier.get_child(0).basis.x.x>.78 and \
					absf(animal.basis.x.normalized().x)>.88 and (not head.get_child_count() or head.get_child(0).scale.y>.95): break
		assert(moved and stroke and stepped and head.transform!=still[2],
			str([pair,moved,stroke,still[0].origin,animal.position]))
		assert(wrapf(lane.position.x-lane_x.x,-685,685)<0)
		assert(wrapf(traffic.get_child(2).position.x-lane_x.y,-685,685)>0)
		if rendered:
			check_layer_depth(camera.get_parent())
			await photograph(i,flier,animal)
			await capture("wildlife-ride-%02d"%i)
		if record and i in clips:
			var air = clips.find(i)<3
			await film(clips.find(i),flier if air else animal,air)
	assert(finishes.size()==9) # Eight textures and smooth eyes.
	if rendered:
		var file = FileAccess.open("user://wildlife.json",FileAccess.WRITE)
		file.store_string(JSON.stringify(names))
		file.close()
	var walks = {"turns":0,"continued":0,"pauses":[]}
	var walkers = [0,3,6,21]
	for i in walkers:
		await check_wander(walkers.find(i),tiles[i],animals[i],rider,record,walks)
	print("Walks: ",walks)
	assert(walks.turns>0 and walks.continued>0 and walks.pauses.max()-walks.pauses.min()>10)
	await check_waiting_rider(tiles[3],animals[3],rider)
	# Follow the feet through a turn on a roller and beside a real gap.
	for i in [22,23,24,25]:
		assert(animals.has(i))
		var animal = animals[i]
		var tile = tiles[i]
		assert(animal.get_child(0).mesh==animals[3].get_child(0).mesh)
		var x = animal.position.x-tile.position.x
		var side = 1 if i%2==0 else -1
		var y = tile.GetGroundYAt(x-96*side if tile.NaturalGround else x)
		rider.position = tile.position+Vector2(x-96*side,y)
		var start = animal.position.x
		await frames(16)
		assert((animal.position.x-start)*side>3)
		rider.position.x = tile.position.x+x+(280 if x<640 else -280)
		var direction = animal.basis.x.x
		var turned = false
		var hopped = false
		for tick in 350:
			await physics_frame
			check_foot(tile,animal)
			if minf(animal.get_child(1).position.y,animal.get_child(2).position.y)>4: hopped = true
			if animal.basis.x.x*direction<-.3: turned = true
		assert(turned and hopped,str([animal.name,direction,animal.basis.x,start,animal.position.x]))
	for i in animals.size():
		await check_escape(tiles[i],animals[i],rider,1 if i%2==0 else -1,options)
	# Return to the start after the camera has left the last bank.
	rider.position = tiles[0].position+Vector2(48,164)
	await frames(4)
	for i in animals.size(): check_foot(tiles[i],animals[i])
	await check_scatter(tiles,rider,traffic.get_child(1),options)
	await ride_past(1,tiles[21],animals[21],rider,1,record)
	await ride_past(0,tiles[3],animals[3],rider,-1,record)
	print("Wildlife pairs: ",names.size(),", ground runs: ",animals.size())
	fixtures.queue_free()
	await finish("WILDLIFE SMOKE PASSED")
