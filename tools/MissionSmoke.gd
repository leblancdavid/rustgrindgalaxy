extends SceneTree

const SAVE := "user://mission-smoke.json"
const MENU := "Panel/Margin/Scroll/VBox/"

func _initialize():
	if not "--mission-smoke" in OS.get_cmdline_user_args():
		quit(1)
		return
	if FileAccess.file_exists(SAVE):
		DirAccess.remove_absolute(SAVE)
	run.call_deferred()

func frames(count := 5):
	for i in count:
		await physics_frame

func capture(label):
	if DisplayServer.get_name() != "headless":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("user://smoke-" + label + ".png")
		print(ProjectSettings.globalize_path("user://smoke-" + label + ".png"))
		await physics_frame

func accept():
	Input.action_press("ui_accept")
	await frames(3)
	Input.action_release("ui_accept")
	await frames()

func run():
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	await frames()
	await capture("terminal")
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames(40)
	var player = current_scene.get_node("Player")
	var level = current_scene.get_node("LevelRoot/TileLevelIndustrial")
	var gate = level.get_node("ExtractionZone")
	assert(root.get_camera_3d() != null)
	assert(not gate.monitoring)
	await capture("mission")
	Input.action_press("ui_cancel")
	await frames()
	Input.action_release("ui_cancel")
	assert(not player.can_process())
	await frames()
	Input.action_press("ui_cancel")
	await frames()
	Input.action_release("ui_cancel")
	assert(player.can_process())
	Input.action_press("ui_right")
	await frames(90)
	Input.action_release("ui_right")
	assert(player.position.x > 200)
	player.position = Vector2(470, 80)
	player.velocity = Vector2(180, 100)
	Input.action_press("grind")
	await frames(10)
	assert(player.get_node("BalanceIndicator").visible)
	await capture("rail")
	var guard = level.get_node("SpawnedActors/Raider")
	guard.position = player.position
	await frames(4)
	assert(not is_instance_valid(guard))
	Input.action_release("grind")
	Input.action_press("ui_accept")
	await frames(12)
	Input.action_release("ui_accept")
	await frames()
	assert(player.velocity.y < 0 and not player.get_node("BalanceIndicator").visible)
	player.position = Vector2(100, 1000)
	await frames()
	assert(player.position.x < 120 and player.position.y < 200)
	for item in level.get_node("SpawnedActors").get_children():
		if item.scene_file_path.ends_with("MineralPickup.tscn"):
			player.position = item.position + Vector2(0, 12)
			player.velocity = Vector2.ZERO
			await frames()
			if gate.monitoring and current_scene.GetTotalCollectedMinerals() >= 4:
				break
	assert(gate.monitoring)
	for tile in level.get_node("TileGenerator").get_children():
		if tile.scene_file_path.contains("Ramp"):
			player.position = tile.position + Vector2(570, tile.GetGroundYAt(570) - 18)
			player.velocity = Vector2.ZERO
			await frames()
			await capture("ramp")
			break
	current_scene.CollectScrap(4)
	player.position = gate.position + Vector2(0, 12)
	await frames()
	assert(current_scene.IsMissionComplete())
	await accept()
	assert(current_scene.name == "MissionResults")
	await capture("results")
	var event := InputEventKey.new()
	event.keycode = KEY_SPACE
	event.pressed = true
	Input.parse_input_event(event)
	await scene_changed
	event.pressed = false
	Input.parse_input_event(event)
	await frames()
	assert(current_scene.name == "MissionTerminal")
	var upgrade = current_scene.get_node(MENU + "Actions/Upgrade")
	assert(not upgrade.disabled)
	var recovered = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(recovered.Scrap >= 4)
	upgrade.pressed.emit()
	var ollie = current_scene.get_node(MENU + "Actions/Ollie")
	assert(not ollie.disabled)
	ollie.pressed.emit()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	await frames()
	player = current_scene.get_node("Player")
	assert(player.MaxHealth == 6)
	var before = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(before.OllieLevel == 1)
	await frames(40)
	Input.action_press("ui_accept")
	await frames(32)
	Input.action_release("ui_accept")
	await frames(1)
	if player.velocity.y >= 0:
		await frames(1)
	print("Upgraded takeoff: ", player.velocity.y)
	assert(player.velocity.y < player.JumpVelocity)
	current_scene.CollectScrap(17)
	player.TakeDamage(100)
	await frames(75)
	await accept()
	assert(current_scene.name == "MissionResults")
	var data = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(data.CompletedMissionCount == 1 and data.FailedMissionCount == 1 and data.HullLevel == 1)
	assert(data.Scrap == before.Scrap and data.RecoveredMinerals == before.RecoveredMinerals)
	print("MISSION SMOKE PASSED")
	quit()
