extends "res://tools/MenuSmoke.gd"

const WIDTH := 1280
var rider
var guide

func saved():
	return JSON.parse_string(FileAccess.get_file_as_string(SAVE))

func ride_to(segment, offset):
	var target = WIDTH*segment + offset
	for i in 1100:
		if rider.position.x >= target:
			Input.action_release("ui_right")
			return
		if rider.is_on_floor(): Input.action_press("ui_right")
		else: Input.action_release("ui_right")
		await physics_frame
	assert(false,"Stalled on the way to %d at %s" % [target,rider.position])

func jump():
	assert(rider.is_on_floor())
	Input.action_press("ui_right")
	Input.action_press("ride_jump")
	await frames(32)
	Input.action_release("ui_right")
	Input.action_release("ride_jump")
	await frames(2)
	assert(not rider.is_on_floor() and rider.velocity.y < -400)

func catch_rail(wall := false):
	Input.action_press("grind")
	for i in 90:
		await physics_frame
		if rider.IsGrinding: break
	Input.action_release("grind")
	assert(rider.IsGrinding,str(rider.position))
	for i in 32:
		if rider.GrindBalance < -.04: Input.action_press("ui_right")
		else: Input.action_release("ui_right")
		if rider.GrindBalance > .04: Input.action_press("ui_left")
		else: Input.action_release("ui_left")
		await physics_frame
	for action in ["ui_left","ui_right"]: Input.action_release(action)
	assert(rider.IsGrinding and guide.text.contains("next ledge" if wall else "needle"))

func new_slot():
	if FileAccess.file_exists(SAVE):
		assert(DirAccess.remove_absolute(SAVE)==OK)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	await press("New game")
	assert(root.gui_get_focus_owner().text.begins_with("Slot 1"))
	await tap(KEY_ENTER)
	assert(current_scene.has_node("Prologue/Signal"),root.get_node("GameState").SaveError)
	return saved().ProloguePending

func check_skip():
	assert(await new_slot())
	await tap(KEY_E)
	await frames(12)
	assert(current_scene.has_node("Hud/MineRadio"))
	await pad(JOY_BUTTON_START)
	await press("Skip tutorial")
	assert(root.gui_get_focus_owner().text=="Cancel")
	await press("Skip tutorial")
	assert(not paused and current_scene.name=="MissionTerminal")
	assert(not saved().ProloguePending and saved().FailedMissionCount==0 and saved().ProbeLaunchCount==0)
	# A pre-tutorial slot has no pending flag, even at zero extractions.
	var old = FileAccess.get_file_as_string(SAVE).replace('"ProloguePending": false,',"")
	assert(not old.contains("ProloguePending"))
	var file = FileAccess.open(SAVE,FileAccess.WRITE)
	file.store_string(old)
	file.close()
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	await press("Load game")
	await press("Slot 1")
	assert(current_scene.name=="MissionTerminal")
	return true

func check_lower_path():
	assert(await new_slot())
	await pad(JOY_BUTTON_DPAD_DOWN)
	await frames(12)
	rider = current_scene.get_node("Player")
	var options = load("res://tools/MobFixtures.cs").new()
	root.add_child(options)
	options.SetVisualOptions(true)
	# A new player can reach the gate just by holding right on the D-pad.
	ride_button(JOY_BUTTON_DPAD_RIGHT,true)
	for i in 3400:
		await physics_frame
		if rider.position.x >= WIDTH*7+925: break
	# Temporarily occupy the disposable save's staging path to force a write failure.
	var staging = SAVE+".tmp"
	assert(DirAccess.make_dir_absolute(staging)==OK)
	await frames(80)
	ride_button(JOY_BUTTON_DPAD_RIGHT,false)
	await frames()
	assert(DirAccess.remove_absolute(staging)==OK)
	assert(saved().ProloguePending and current_scene.IsMissionComplete(),str(rider.position,rider.velocity))
	assert(current_scene.get_node("Hud/Notice").text.contains("retry"))
	assert(not rider.can_process() and not current_scene.find_child("TugBeam",true,false))
	await tap(KEY_ENTER)
	assert(current_scene.name=="MissionTerminal" and not saved().ProloguePending)
	assert(saved().CompletedMissionCount==0 and root.get_node("GameState").SaveError=="")
	options.SetVisualOptions(false)
	options.queue_free()
	return true

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	assert(await check_skip())
	assert(await check_lower_path())
	assert(await new_slot())
	var shot = current_scene.get_node("Prologue/Signal")
	var caption = shot.find_children("*","Label",false,false).front()
	for word in ["legs","Iron Vow","skateboard","sister"]:
		assert(caption.text.contains(word) and not caption.text.contains("quota"))
		await tap(KEY_ENTER)
	await frames(25)
	assert(current_scene.name=="World" and current_scene.has_node("Hud/MineRadio"))
	await tap(KEY_ESCAPE)
	assert(paused)
	await press("Skip tutorial")
	assert(root.gui_get_focus_owner().text=="Cancel")
	await press("Cancel")
	await press("Return to title")
	await press("Return to title")
	assert(not paused and saved().ProloguePending)
	await press("Continue")
	await frames(28)
	assert(current_scene.name=="World")
	rider = current_scene.get_node("Player")
	guide = current_scene.get_node("Hud/RideGuide")
	var radio = current_scene.get_node("Hud/MineRadio")
	var view = root.get_camera_3d().get_parent()
	var sentry = current_scene.find_child("DamagedSentry",true,false)
	assert(rider.is_on_floor() and guide.visible and guide.text.contains("crystals"))
	assert(radio.text.contains("Iva") and is_instance_valid(sentry))
	assert(not view.has_node("CourierShuttle") and not current_scene.has_node("Hud/PracticeTricks"))
	assert(not view.has_node("OrbitalBeam"))
	for prop in ["ShaftNine","ChargingBays","PipeRecorder","EmptyBerth"]: assert(view.has_node(prop))
	assert(not radio.get_global_rect().intersects(current_scene.get_node("Hud/Objective").get_global_rect()))
	await tap(KEY_I)
	assert(rider.can_process() and not current_scene.has_node("Hud/Loadout"))
	await capture("mine-start")
	await ride_to(1,485)
	assert(guide.text.contains("Kickflip") and radio.text.contains("sentry"))
	await jump()
	await tap(KEY_1)
	assert(rider.IsFlipping)
	await frames(6)
	await capture("mine-flip")
	await frames(70)
	assert(not is_instance_valid(sentry) and rider.LastLandingPerfect)
	await ride_to(2,10)
	assert(guide.text.contains("Rail grind") and radio.text.contains("Tap tap"))
	await jump()
	await catch_rail()
	await capture("mine-grind")
	await ride_to(3,130)
	assert(guide.text.contains("Manual") and radio.text.contains("charging bays"))
	await capture("mine-bays")
	await tap(KEY_CTRL)
	assert(rider.IsManual)
	await tap(KEY_CTRL)
	await ride_to(3,565)
	assert(view.get_node("Destination3/Caption").text=="LOADING YARD")
	await capture("mine-yard")
	await ride_to(4,20)
	assert(guide.text.contains("violet"))
	await jump()
	await pad(JOY_BUTTON_RIGHT_SHOULDER)
	await frames(17)
	assert(rider.IsWallRiding and guide.text.contains("[A]"))
	await capture("mine-wall")
	await pad(JOY_BUTTON_A)
	assert(not rider.IsWallRiding and rider.velocity.y < -350)
	await pad(JOY_BUTTON_A)
	assert(rider.IsFlipping)
	await tap(KEY_CTRL)
	await catch_rail()
	assert(current_scene.find_child("SkyRail",true,false))
	await ride_to(5,18)
	assert(guide.text.contains("Wall grind") and radio.text.contains("recorder"))
	await capture("mine-recorder")
	await jump()
	await catch_rail(true)
	await capture("mine-ledge")
	await ride_to(6,20)
	await capture("mine-berth")
	await ride_to(6,505)
	assert(guide.text.contains("tap") and guide.text.contains("Nose grab"))
	Input.action_press("ui_right")
	for i in 32:
		await physics_frame
		if rider.velocity.y < -400: break
	Input.action_release("ui_right")
	assert(rider.velocity.y < -400)
	Input.action_press("trick_grab")
	await frames(2)
	Input.action_release("trick_grab")
	await frames(14)
	assert(rider.IsGrabbing and guide.text.contains("full grab"))
	await capture("mine-grab")
	await frames(15)
	assert(not rider.IsGrabbing and rider.CurrentComboSummary.contains("Nose grab"))
	await ride_to(7,925)
	assert(guide.text.contains("gate") and radio.text.contains("orbit"))
	assert(current_scene.GetTotalCollectedMinerals()==0 and saved().ProloguePending)
	await capture("mine-gate")
	Input.action_press("ui_right")
	for i in 120:
		await physics_frame
		if view.has_node("TugBeam"): break
	Input.action_release("ui_right")
	assert(view.has_node("TugBeam"))
	await frames(13)
	assert(not view.get_node("Rider").visible and not guide.visible)
	# Hold the short beam shot until the window draws it. Otherwise a
	# delayed render can miss both the beam and the scene_changed signal.
	paused = true
	await capture("mine-transfer")
	paused = false
	await scene_changed
	assert(current_scene.name=="MissionTerminal")
	await frames(18)
	await capture("mine-ship")
	var d = saved()
	assert(not d.ProloguePending and d.ProbeLaunchCount==0 and d.Discoveries.is_empty())
	assert(d.Objective==0 and d.CompletedMissionCount==0 and d.FailedMissionCount==0 and d.RideSeconds==0)
	assert(d.Scrap==0 and d.Inventory.is_empty() and d.TrickKeys.is_empty() and d.Style.Best.is_empty())
	await open_bridge()
	current_scene.get_node(MENU+"ProbeButtons/BasicButton").pressed.emit()
	assert(saved().ProbeLaunchCount==1 and saved().Scrap==0)
	current_scene.get_node(MENU+"Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(30)
	assert(not current_scene.has_node("Hud/MineRadio") and current_scene.has_node("Hud/RideGuide"))
	assert(not current_scene.get_node("Player").GodMode)
	await finish("PROLOGUE SMOKE PASSED")
