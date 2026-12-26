extends "res://tools/MissionSmoke.gd"

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	var state = root.get_node("GameState")
	var fixture = load("res://tools/CampaignFixtures.cs").new()
	assert(fixture.CheckSaveFailures(state))
	fixture.free()
	assert(JSON.parse_string(FileAccess.get_file_as_string(SAVE)).CompletedMissionCount == 0)
	change_scene_to_file("res://scenes/ui/MissionResults.tscn")
	await scene_changed
	await frames()
	var retry = current_scene.find_child("Return", true, false)
	assert(retry.has_focus() and retry.text.begins_with("Retry save"))
	assert(root.get_visible_rect().encloses(retry.get_global_rect()))
	assert(current_scene.find_child("TotalsLabel",true,false).text.contains(state.SaveError))
	await frames(16)
	await capture("save-retry")
	retry.pressed.emit()
	await scene_changed
	await frames()
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(saved.CompletedMissionCount == 1 and saved.Scrap == 19 and saved.Inventory[0].Name == "Nose grab")
	assert(state.SaveError == "" and current_scene.name == "MissionTerminal")
	await finish("SAVE SMOKE PASSED")
