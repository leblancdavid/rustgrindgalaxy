extends "res://tools/MissionSmoke.gd"

func run():
	var original = FileAccess.get_file_as_string(SAVE)
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames(12)
	await tap(KEY_I)
	var race = current_scene.get_node("Loadout").find_child("Race",true,false)
	race.pressed.emit()
	await scene_changed
	for turn in [1,2]:
		await frames(12)
		var panel = current_scene.get_node("Hud/RacePanel")
		assert(panel.visible and panel.text.contains("Rider "+str(turn)))
		await tap(KEY_ENTER)
		await frames(180)
		assert(not panel.visible)
		await frames(24)
		if turn == 2:
			assert(current_scene.find_child("Ghost",true,false).visible)
			await capture("ghost")
			await frames(120)
		Input.action_press("ui_right")
		for i in 1700:
			await physics_frame
			if panel.visible: break
		Input.action_release("ui_right")
		await frames()
		print(panel.text, " x=",current_scene.get_node("Player").position.x)
		assert(panel.visible and not panel.text.contains("DNF"))
		if turn == 2:
			assert(panel.text.contains("Rider 1 wins"))
			await capture("race-result")
		await tap(KEY_ENTER)
		await frames()
	assert(current_scene.name == "MissionTerminal")
	assert(FileAccess.get_file_as_string(SAVE) == original)
	await finish("GHOST SMOKE PASSED")
