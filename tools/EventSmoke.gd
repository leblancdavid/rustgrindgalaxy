extends "res://tools/MissionSmoke.gd"

var rider
var actors
var view
var tiles
var options

func setup():
	await scene_changed
	await frames(8)
	rider = current_scene.get_node("Player")
	view = root.get_camera_3d().get_parent()
	actors = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors")
	tiles = actors.get_parent().get_node("TileGenerator").get_children().filter(func(t): return t.has_method("GetGroundYAt"))
	for tile in tiles:
		var post = view.get_node_or_null("EventFinish%d"%roundi(tile.position.x/1280))
		if tile.Event < 2: # Ordinary stretches and Lockdown have no timing line.
			assert(post == null)
		else:
			assert(post and post.has_node("TimingLine"))
			assert(post.position.x == tile.position.x+1160 and post.position.y == -tile.position.y-tile.GetGroundYAt(1160))
	options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)

func enter(tile, x := 20.0):
	rider.ResetTransientState()
	rider.velocity = Vector2.ZERO
	rider.position = tile.position + Vector2(x,154)
	await frames(10)

func enemies(tile):
	return get_nodes_in_group("mobs").filter(func(m): return absf(m.position.x-tile.position.x-640) < 640)

func flip(photo := "", speed := 0.0):
	Input.action_press("ride_jump")
	await frames(32)
	if speed != 0: rider.velocity.x = speed
	Input.action_release("ride_jump")
	await frames(3)
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	await frames(9)
	if photo != "": await capture(photo)
	await frames(53)

func check_release(tile):
	assert(current_scene.EventStatus() == "" and not view.get_node("LockdownDome").visible)
	assert(not actors.has_node("DomeBarrier") and enemies(tile).is_empty())
	assert(not current_scene.get_node("Hud/RouteEvent").visible)

func opening():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await setup()
	assert(tiles.size() == 12 and tiles[9].Event == 1)
	var tile = tiles[9]
	rider.GodMode = true
	await enter(tile,300)
	assert(current_scene.get_node("Hud/Notice").visible and current_scene.EventStatus() == "")
	await enter(tile,536)
	await frames(20)
	var dome = view.get_node("LockdownDome")
	assert(dome.visible and dome.mesh.is_hemisphere and enemies(tile).size() == 2)
	assert(dome.scale.x == 320 and dome.scale.y == 280)
	var barrier = actors.get_node("DomeBarrier")
	var center = barrier.position
	var arc = barrier.get_child(0).shape.segments
	assert(arc[0].distance_to(Vector2.LEFT*dome.scale.x) < .001 and arc[-1].distance_to(Vector2.RIGHT*dome.scale.x) < .001)
	assert(arc[arc.size()/2].distance_to(Vector2.UP*dome.scale.y) < .001)
	var roof = root.get_camera_3d().unproject_position(dome.to_global(Vector3.UP))
	assert(roof.y > current_scene.get_node("Hud/RouteEvent").get_global_rect().end.y)
	assert(not current_scene.get_node("Hud/Notice").visible)
	assert(current_scene.EventStatus().contains("Defeat the wave   0/2"))
	await capture("lockdown")
	await tap(KEY_I)
	var clock = dome.get_instance_shader_parameter("clock")
	var frozen = enemies(tile)[0].position
	await frames(40)
	assert(dome.get_instance_shader_parameter("clock") == clock and enemies(tile)[0].position == frozen)
	await tap(KEY_I)
	options.SetVisualOptions(true)
	await frames()
	assert(dome.get_instance_shader_parameter("clock") == 0.0 and dome.get_instance_shader_parameter("dim"))
	options.SetVisualOptions(false)
	# Check both walls and the roof, then wait beyond the old survival limit.
	Input.action_press("ui_right")
	await frames(140)
	Input.action_release("ui_right")
	assert(rider.position.x > center.x+dome.scale.x-60 and rider.position.x < center.x+dome.scale.x)
	Input.action_press("ui_left")
	await frames(190)
	Input.action_release("ui_left")
	assert(rider.position.x > center.x-dome.scale.x and rider.position.x < center.x-dome.scale.x+60)
	rider.position = center
	rider.velocity = Vector2(0,-900)
	await frames(22)
	assert(rider.position.y > center.y-dome.scale.y+26 and rider.position.y < center.y-dome.scale.y+70)
	await frames(140)
	assert(dome.visible and current_scene.ScrapCollected == 0)
	# The starter Kickflip can clear the mandatory wave.
	for i in 6:
		await flip()
		if current_scene.EventStatus() == "": break
	check_release(tile)
	assert(current_scene.ScrapCollected >= 4)
	Input.action_press("ui_right")
	await frames(100)
	Input.action_release("ui_right")
	assert(rider.position.x > center.x+dome.scale.x)
	await enter(tile,560)
	check_release(tile)
	print("Opening wave cleared with starter gear")
	current_scene.TryCompleteMission()
	await frames()

func lockdown(tile, lose):
	await enter(tile,530)
	var wave = enemies(tile)
	assert(wave.size() == 3 and current_scene.EventStatus().begins_with("LOCKDOWN"))
	var remaining = current_scene.Remaining
	var before = current_scene.ScrapCollected
	current_scene._process(15.0)
	await frames(24)
	assert(current_scene.Remaining == remaining)
	if not lose: await capture("dome-wave")
	var shot = options.SampleShot(actors,tile.position+Vector2(630,60),0,rider)
	shot.Shooter = wave[2]
	var unrelated = options.SampleShot(actors,tile.position+Vector2(630,20),0,rider)
	if lose:
		rider.TakeDamage(9999)
		assert(rider.IsDead and current_scene.EventStatus() == "")
	else:
		wave[0].TakeDamage(9999,rider)
		await frames(2)
		assert(current_scene.EventStatus().contains("1/3") and view.get_node("LockdownDome").visible)
		for i in [1,2]: wave[i].TakeDamage(9999,rider)
	await frames()
	check_release(tile)
	assert(not is_instance_valid(shot) and is_instance_valid(unrelated))
	unrelated.queue_free()
	if lose:
		assert(rider.IsDead and current_scene.ScrapCollected == before)
		await frames(68)
		assert(not rider.IsDead)
		rider.GodMode = true
	else:
		assert(current_scene.ScrapCollected >= before+5)
	assert(current_scene.Remaining < remaining)
	await enter(tile,540)
	check_release(tile)

func parkour(tile):
	# Charge on the flat between dips and coast through each jump.
	for x in [165,525,885]:
		Input.action_press("ui_right")
		Input.action_press("ride_jump")
		while rider.position.x < tile.position.x+x: await physics_frame
		Input.action_release("ui_right")
		Input.action_release("ride_jump")
		await frames(17)
		if x == 165: await capture("parkour")
		for tick in 65:
			if rider.is_on_floor(): break
			await physics_frame
		print("After jump: ",rider.position-tile.position," ",current_scene.EventStatus())
		assert(rider.is_on_floor() and not rider.IsRecovering)
	assert(not view.get_node("ParkourRings").visible)

func grind():
	Input.action_press("ui_right")
	Input.action_press("ride_jump")
	await frames(34)
	Input.action_release("ui_right")
	Input.action_release("ride_jump")
	Input.action_press("grind")
	for tick in 240:
		await physics_frame
		if rider.IsGrinding:
			if rider.GrindBalance > .04: Input.action_press("ui_left")
			else: Input.action_release("ui_left")
			if rider.GrindBalance < -.04: Input.action_press("ui_right")
			else: Input.action_release("ui_right")
		if tick == 120: await capture("grind-line")
		if current_scene.EventStatus() == "": break
	for action in ["grind","ui_left","ui_right"]: Input.action_release(action)
	assert(rider.IsGrinding)

func bonus(tile):
	await enter(tile)
	var before = current_scene.ScrapCollected
	var status = current_scene.EventStatus()
	print("Testing ",status)
	assert(status != "" and not view.get_node("LockdownDome").visible)
	match tile.Event:
		2,3:
			Input.action_press("ui_right")
			for i in 390:
				await physics_frame
				if current_scene.EventStatus() == "": break
			Input.action_release("ui_right")
		4:
			var drones = enemies(tile)
			assert(drones.size() == 3)
			for i in 2: drones[i].TakeDamage(9999,rider)
			await frames()
			assert(enemies(tile).is_empty())
		5: await parkour(tile)
		6:
			assert(status.contains("0/24 m"))
			await grind()
		7:
			var heavy = enemies(tile)[0]
			var other = dummy(rider,Vector2(-200,0),500)
			options.Strike(rider,other,0,1,10,false)
			heavy.TakeDamage(3,rider)
			assert(current_scene.EventStatus().contains("0/30"))
			options.Strike(rider,heavy,0,1,1,false)
			other.queue_free()
			rider.position = tile.position+Vector2(510,190)
			await frames(15)
			assert(current_scene.EventStatus().contains("10/30"))
			await capture("damage-rush")
			options.Strike(rider,heavy,0,1,2,true)
			await frames()
			assert(enemies(tile).is_empty())
		8:
			assert(status.contains("Land tricks after 4 m"))
			rider.position = tile.position+Vector2(540,210)
			await frames(12)
			await flip()
			assert(current_scene.EventStatus().contains("0/3"))
			for i in 3: await flip("freestyle" if i == 1 else "",155.0 if i%2==0 else -155.0)
	await frames(3)
	assert(current_scene.EventStatus() == "" and current_scene.ScrapCollected >= before+2,current_scene.EventStatus())
	if tile.Event == 2:
		var hud = current_scene.get_node("Hud")
		assert(hud.get_node("Cargo").get_child(0).text.contains("Relay +2"))
		assert(not hud.get_node("Notice").visible)
		var guide = hud.get_node("RideGuide")
		assert(guide.visible and guide.text.contains("Choose one cache"))
		await capture("relay-fork")
		await frames(120)
		assert(not hud.get_node("Cargo").get_child(0).text.contains("Relay"))
	await enter(tile)
	assert(current_scene.EventStatus() == "")

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	await opening()
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	root.add_child(fixtures)
	assert(fixtures.PrepareEvents(root.get_node("GameState")))
	change_scene_to_file("res://scenes/world/World.tscn")
	await setup()
	assert(fixtures.CheckDeck(current_scene))
	await lockdown(tiles[1],true)
	await lockdown(tiles[2],false)
	for tile in tiles.slice(3,-3):
		if tile.Event: await bonus(tile)
	await enter(tiles[-3])
	var before = current_scene.ScrapCollected
	rider.position = tiles[-3].position+Vector2(1180,160)
	await frames()
	assert(current_scene.EventStatus() == "" and not view.get_node("ParkourRings").visible)
	await enter(tiles[-2])
	await tap(KEY_I)
	var frozen = current_scene.EventStatus()
	await frames(30)
	assert(frozen.contains("DAMAGE RUSH") and frozen == current_scene.EventStatus())
	await tap(KEY_I)
	current_scene._process(11.0)
	await frames()
	assert(current_scene.EventStatus() == "" and enemies(tiles[-2]).is_empty())
	assert(current_scene.ScrapCollected == before)
	fixtures.queue_free()
	await finish("EVENT SMOKE PASSED")
