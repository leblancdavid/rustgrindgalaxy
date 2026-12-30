extends "res://tools/MissionSmoke.gd"

const TAKES = [4,6,16,17] # Desert, Underwater, Cinder vents, Solar storm

var gate_x: float
var travel: float

# Advance the real countdown, leaving the player a few meters ahead.
func advance_to(x):
	var delta = current_scene.Remaining - travel*(1.-x/gate_x)
	assert(delta>0)
	current_scene._process(delta)
	await frames(2)

# Ride just below the speed of the pursuit so the crest gains on the board.
func chase(tile,rider,paint,record):
	var speed = gate_x/travel-48.
	rider.ResetTransientState()
	rider.position = tile.position+Vector2(275,tile.LeftGroundY-2)
	rider.velocity = Vector2(speed,0)
	Input.action_press("ui_right",speed/rider.GroundSpeed)
	await frames(10)
	await advance_to(rider.position.x-149)
	var start = paint.get_shader_parameter("clock")
	var crop = Rect2i(0,root.size.y/6,root.size.x*2/3,root.size.y*2/3)
	if record: current_scene.get_node("Hud").hide()
	for tick in 108:
		if record and tick%2==0: await motion_frame("pursuit",TAKES.find(tile.Zone),tick,crop)
		await physics_frame
	Input.action_release("ui_right")
	if record: current_scene.get_node("Hud").show()
	var lead = paint.get_shader_parameter("front").w
	assert(lead>20 and lead<75 and rider.is_on_floor() and not current_scene.TimedOut,str([tile.Zone,lead]))
	assert(absf(paint.get_shader_parameter("clock")-start-1.8)<.001)

func run():
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	var fixtures = load("res://tools/RouteFixtures.cs").new()
	assert(fixtures.PrepareEscape(root.get_node("GameState")))
	fixtures.free()
	change_scene_to_file("res://scenes/world/World.tscn")
	await scene_changed
	var world = current_scene
	var rider = world.get_node("Player")
	rider.GodMode = true
	travel = roundf(world.Remaining)-12.
	gate_x = world.ExtractionZone.position.x
	var tiles = world.ActiveLevel.TileGenerator.get_children().filter(func(t): return t.has_method("GetGroundYAt"))
	var sheet = root.get_camera_3d().get_parent().get_node("EscapeFront")
	var paint = sheet.material_override
	var options = load("res://tools/MobFixtures.cs").new()
	world.add_child(options)
	var record = "--motion" in OS.get_cmdline_user_args() and DisplayServer.get_name()!="headless"
	call_group("mobs","queue_free")
	for zone in TAKES:
		for x in range(200,900,80): tiles[zone].RemovePropsNear(Vector2(x,tiles[zone].LeftGroundY))
	await frames(8)
	assert(sheet.visible and sheet.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_OFF)
	assert(paint.get_shader_parameter("front").x<0 and world.Objective().begins_with("Furnace blast"))
	await capture("escape-distant")
	var names = []
	var captions = []
	var styles = []
	for tile in tiles:
		if tile.Downhill: break
		var zone = tile.Zone
		assert(zone==names.size())
		if zone in TAKES: await chase(tile,rider,paint,record)
		if zone==5:
			# The board is in Snow peaks while the storm is still on sand.
			rider.position = tile.position+Vector2(165,tile.LeftGroundY-2)
			await frames(8)
			await advance_to(tile.position.x-32)
			assert(world.Objective().begins_with("Sandstorm"))
			await advance_to(tile.position.x+51)
			var blend = paint.get_shader_parameter("transition")
			assert(blend>0 and blend<1 and world.Objective().begins_with("Avalanche"))
			await capture("escape-transition")
		rider.ResetTransientState()
		rider.velocity = Vector2.ZERO
		rider.position = tile.position+Vector2(850,tile.LeftGroundY-2)
		await frames(8)
		assert(rider.is_on_floor())
		await advance_to(rider.position.x-102)
		var front = paint.get_shader_parameter("front")
		assert(absf(front.x-gate_x*(1.-world.Remaining/travel))<.1)
		assert(absf(front.x-sheet.position.x)<.01 and absf(front.y+rider.position.y)<.1)
		assert(front.w>80 and front.w<=102 and not world.TimedOut)
		assert(paint.get_shader_parameter("transition")==1.)
		var hazard = world.Objective().get_slice("  ·  ",0)
		assert(hazard not in names and world.get_node("Hud/Objective").text.contains(hazard))
		names.append(hazard)
		captions.append([world.RouteText().get_slice("   ",0),hazard])
		var motion = paint.get_shader_parameter("motion")[1]
		var style = Vector2i(motion.x,motion.y)
		assert(style not in styles)
		styles.append(style)
		await capture("escape-%02d"%zone)
		if zone==4:
			assert(hazard=="Sandstorm")
			await tap(KEY_I)
			var paused_at = paint.get_shader_parameter("front")
			var frozen = paint.get_shader_parameter("clock")
			await frames(6)
			assert(paused_at==paint.get_shader_parameter("front") and frozen==paint.get_shader_parameter("clock"))
			await tap(KEY_I)
		if zone==16:
			assert(hazard=="Lava surge")
			options.SetFeedback(true,false)
			await frames(3)
			assert(paint.get_shader_parameter("still") and paint.get_shader_parameter("clock")==0.)
			assert(paint.get_shader_parameter("front").x>front.x)
			options.SetFeedback(false,true)
			options.SetContrast(true)
			await frames(3)
			assert(paint.get_shader_parameter("dim") and paint.get_shader_parameter("contrast"))
			assert(not paint.get_shader_parameter("still") and paint.get_shader_parameter("clock")!=0.)
			await capture("escape-dim")
			options.SetContrast(false)
			options.SetVisualOptions(false)
	assert(names.size()==22)
	if DisplayServer.get_name()!="headless":
		FileAccess.open("user://escape.json",FileAccess.WRITE).store_string(JSON.stringify(captions))
	# Check the exact catch at a different elevation, well before the deadline.
	var slope = tiles[names.size()]
	rider.position = slope.position+Vector2(825,slope.GetGroundYAt(825)-83)
	rider.velocity = Vector2.ZERO
	await advance_to(rider.position.x-70)
	assert(not world.TimedOut and not rider.is_on_floor())
	await capture("escape-descent")
	for tick in 32:
		if world.TimedOut: break
		await physics_frame
	assert(world.TimedOut and world.Remaining>0 and not world.CanExtract())
	var caught = paint.get_shader_parameter("front")
	assert(caught.x>=rider.position.x and caught.x-rider.position.x<6 and absf(caught.y+rider.position.y)<.1)
	assert(world.Objective()==names[3]+" caught you")
	await capture("escape-caught")
	await finish("ESCAPE SMOKE PASSED")
