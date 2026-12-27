extends Node

# External script for the release binary. Assertions are disabled there.
const SAVE := "user://mission-smoke.json"
const MENU := "Panel/Margin/Scroll/VBox/"

func _ready():
	print("Package check: release = ", not OS.is_debug_build(), " args = ", OS.get_cmdline_user_args())
	if OS.is_debug_build() or not "--mission-smoke" in OS.get_cmdline_user_args():
		get_tree().quit(1)
		return
	run.call_deferred()

func run():
	var tree = get_tree()
	var state = tree.root.get_node("GameState")
	await tree.process_frame
	print("Menu: ", tree.current_scene.name)
	if tree.current_scene.name != "GameMenu": return
	if FileAccess.file_exists(SAVE): DirAccess.remove_absolute(SAVE)
	if not state.OpenSlot(1,true,0): return
	tree.change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await tree.scene_changed
	for i in 8: await tree.physics_frame
	var event = InputMap.action_get_events("interact")[0].duplicate()
	event.pressed = true
	Input.parse_input_event(event)
	for i in 4: await tree.physics_frame
	event = event.duplicate()
	event.pressed = false
	Input.parse_input_event(event)
	var menu = tree.current_scene.get_node(MENU)
	print("Bridge: ", menu.is_visible_in_tree())
	if not menu.is_visible_in_tree() or menu.has_node("Actions/Goal"): return
	menu.get_node("ProbeButtons/BasicButton").pressed.emit()
	if menu.get_node("Areas/Area3").text != "Unknown": return
	menu.get_node("Areas/Area3").pressed.emit()
	menu.get_node("Actions/LaunchButton").pressed.emit()
	await tree.scene_changed
	for i in 16: await tree.physics_frame
	print("Landing: ", tree.current_scene.name)
	if tree.current_scene.name != "World" or not tree.current_scene.get_node("Hud/Notice").text.contains("Discovered"): return
	var gate = tree.current_scene.get_node("LevelRoot/TileLevelIndustrial/ExtractionZone")
	tree.current_scene.get_node("Player").position = gate.position + Vector2(5,-80)
	for i in 5: await tree.physics_frame
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	if saved.Objective != 1 or saved.Discoveries[0].Areas[2].Clears != 1: return
	if not state.OpenSlot(1,false,0): return
	var notices = FileAccess.open(OS.get_executable_path().get_base_dir().path_join("Godot-notices.txt"),FileAccess.WRITE)
	notices.store_line(Engine.get_license_text())
	for component in Engine.get_copyright_info():
		notices.store_line(component.name)
		for part in component.parts:
			notices.store_line("\n".join(part.copyright))
			notices.store_line(part.license)
	var licenses = Engine.get_license_info()
	for key in licenses:
		notices.store_line("\n" + key + "\n" + licenses[key])
	notices.close()
	tree.unload_current_scene()
	await tree.process_frame
	print("PACKAGE SMOKE PASSED")
	tree.quit()
