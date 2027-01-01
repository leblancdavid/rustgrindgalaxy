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

func open_bridge():
	var tree = get_tree()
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
	if not menu.is_visible_in_tree() or menu.has_node("Actions/Goal"): return null
	return menu

func equip_grab(menu):
	var tree = get_tree()
	menu.get_node("Navigation/Gear").pressed.emit()
	await tree.physics_frame
	var kit = tree.current_scene.get_node("Loadout")
	var grid = kit.find_child("SpareItems",true,false)
	if grid.get_child_count() == 0: return false
	# A second drop can appear first under Newest.
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	var matches = grid.get_children().filter(func(b): return b.get_meta("id","") == saved.Inventory[0].Id)
	if matches.size() != 1 or matches[0].accessibility_name != "Nose grab" or not matches[0].has_meta("recent"): return false
	matches[0].grab_focus()
	var details = kit.find_child("ItemDetails",true,false)
	if not details.is_visible_in_tree() or not details.get_parsed_text().contains("Ranged · 17.25 m"): return false
	if not details.get_parsed_text().contains("Reach 0.09s · Grip 0.21s · Release 0.11s"): return false
	kit.find_child("Equip",true,false).pressed.emit()
	await tree.physics_frame
	kit.find_child("Slot3",true,false).pressed.emit()
	await tree.physics_frame
	saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	if saved.TrickKeys.get("2") != saved.Inventory[0].Id: return false
	print("Ranged Nose grab equipped")
	kit.find_child("Back",true,false).pressed.emit()
	await tree.physics_frame
	return menu.is_visible_in_tree()

func paid_landing(state, scrap):
	var tree = get_tree()
	var menu = await open_bridge()
	if not menu or menu.get_node("Browse/Areas/Area3").text != "Extraction": return false
	if not await equip_grab(menu): return false
	menu.get_node("Navigation/Discovery").pressed.emit()
	var basic = menu.get_node("ProbeButtons/BasicButton")
	if basic.disabled or not basic.tooltip_text.begins_with("5 scrap"): return false
	basic.pressed.emit()
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	if saved.ProbeLaunchCount != 2 or saved.Scrap != scrap-5: return false
	var site = menu.get_node("Browse/Sites/CatalogList").get_selected_items()[0]
	for i in 4:
		if menu.get_node("Browse/Areas").get_child(i).text != "Unknown": return false
	menu.get_node("Browse/Areas/Area4").pressed.emit()
	menu.get_node("Actions/LaunchButton").pressed.emit()
	await tree.scene_changed
	for i in 16: await tree.physics_frame
	var arrival = tree.current_scene.get_node("Hud/Notice").text
	print("Paid landing: ", arrival)
	if not arrival.begins_with("Discovered"): return false
	if not state.SaveCampaign(true) or not state.OpenSlot(1,false,0): return false
	menu = await open_bridge()
	if not menu: return false
	var catalog = menu.get_node("Browse/Sites/CatalogList")
	catalog.select(site)
	catalog.item_selected.emit(site)
	var known = menu.get_node("Browse/Areas/Area4")
	var goal = known.text
	if not known.button_pressed or goal == "Unknown" or not arrival.contains(goal): return false
	for i in 3:
		if menu.get_node("Browse/Areas").get_child(i).text != "Unknown": return false
	var retry = menu.get_node("Actions/LaunchButton")
	if retry.disabled or not retry.text.begins_with("Retry"): return false
	retry.pressed.emit()
	await tree.scene_changed
	for i in 16: await tree.physics_frame
	var notice = tree.current_scene.get_node("Hud/Notice").text
	print("Free retry: ", notice)
	if not notice.begins_with("Landing") or not notice.contains(goal): return false
	saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	var area = saved.Discoveries[1].Areas[3]
	return saved.TrickKeys.get("2") == saved.Inventory[0].Id and saved.ProbeLaunchCount == 2 \
		and saved.Scrap == scrap-5 and saved.Objective == 1 and saved.FailedMissionCount == 1 \
		and area.Visits == 2 and area.Clears == 0

func run():
	var tree = get_tree()
	var state = tree.root.get_node("GameState")
	await tree.process_frame
	print("Menu: ", tree.current_scene.name)
	if tree.current_scene.name != "GameMenu": return
	if FileAccess.file_exists(SAVE): DirAccess.remove_absolute(SAVE)
	if not state.OpenSlot(1,true,0): return
	var menu = await open_bridge()
	if not menu or not menu.get_node("ProbeButtons/BasicButton").tooltip_text.begins_with("Free"): return
	menu.get_node("ProbeButtons/BasicButton").pressed.emit()
	if menu.get_node("Browse/Areas/Area3").text != "Unknown": return
	menu.get_node("Browse/Areas/Area3").pressed.emit()
	menu.get_node("Actions/LaunchButton").pressed.emit()
	await tree.scene_changed
	for i in 16: await tree.physics_frame
	print("Landing: ", tree.current_scene.name)
	if tree.current_scene.name != "World" or not tree.current_scene.get_node("Hud/Notice").text.contains("Discovered"): return
	var gate = tree.current_scene.get_node("LevelRoot/TileLevelIndustrial/ExtractionZone")
	tree.current_scene.get_node("Player").position = gate.position + Vector2(5,-80)
	for i in 5: await tree.physics_frame
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	if saved.ProbeLaunchCount != 1 or saved.Objective != 1 or saved.Discoveries[0].Areas[2].Clears != 1: return
	if not state.OpenSlot(1,false,0): return
	if not await paid_landing(state,saved.Scrap): return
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
