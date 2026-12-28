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
		var rider = current_scene.get_node("Player")
		assert(current_scene.get_node("Hud/ModuleBar/Health").text == "%d/%d" % [rider.CurrentHealth,rider.MaxHealth])
		assert(not current_scene.get_node("Hud/Cargo").visible)
		assert(root.get_visible_rect().encloses(panel.get_global_rect()))
		assert(panel.get_global_rect().get_center().distance_to(root.get_visible_rect().get_center()) <= 1)
		if turn == 1: await capture("race-start")
		await tap(KEY_ENTER)
		ride_button(JOY_BUTTON_B,true)
		await frames(2)
		ride_button(JOY_BUTTON_B,false)
		assert(current_scene.has_node("Hud/RacePanel") and panel.visible)
		await frames(178)
		assert(not panel.visible)
		ride_button(JOY_BUTTON_B,true)
		await frames(2)
		ride_button(JOY_BUTTON_B,false)
		assert(current_scene.has_node("Hud/RacePanel") and rider.can_process())
		await frames(22)
		var clock = current_scene.get_node("Hud/Objective")
		var replay
		assert(clock.text.begins_with("P"+str(turn)) and clock.get_line_count() == 1)
		assert(clock.text.contains("Limit" if turn == 1 else "P1"))
		if turn == 2:
			var ghost = current_scene.find_child("Ghost",true,false)
			replay = ghost.get_node("Rider")
			assert(ghost.visible and ghost.get_node("Marker").visible)
			var deck = ghost.get_node("EnergyBoard")
			assert(not deck.get_node("BoardLight").visible)
			assert(deck.material_override.get_shader_parameter("strength") < .2)
			assert(ghost.get_node("Marker").text == "P1 + P2")
			await capture("ghost")
			await frames(36)
			assert(deck.material_override.get_shader_parameter("strength") > .95)
			assert(deck.position.y < 0)
			await capture("ghost-lead")
			assert(ghost.get_node("Marker").text == "P1")
			var flipped = false
			var pack = ghost.get_node("Rider/Torso/Pack")
			var fingers = ghost.get_node("Rider/Torso/RearArm/Elbow/Glove/Fingers")
			var rest = Vector2(pack.rotation.z,fingers.rotation.x)
			var travel = Vector2.ZERO
			for i in 84:
				await physics_frame
				travel = travel.max((Vector2(pack.rotation.z,fingers.rotation.x)-rest).abs())
				if not flipped and abs(deck.basis.x.y) > .65:
					flipped = true
					assert(ghost.rotation == Vector3.ZERO)
					await capture("ghost-flip")
			assert(flipped)
			assert(travel.x>.04 and travel.y>.04)
		ride_button(JOY_BUTTON_DPAD_RIGHT,true)
		if turn == 1:
			await frames(19)
			ride_button(JOY_BUTTON_A,true)
			await frames(32)
			ride_button(JOY_BUTTON_A,false)
			await frames(3)
			assert(rider.ActiveTrickKey == 0)
			ride_button(JOY_BUTTON_A,true)
			await frames(3)
			assert(rider.ActiveTrickKey == 1)
			ride_button(JOY_BUTTON_A,false)
			await frames(84)
			assert(rider.is_on_floor())
			ride_button(JOY_BUTTON_DPAD_RIGHT,false)
			ride_button(JOY_BUTTON_DPAD_LEFT,true)
			await frames(30)
			ride_button(JOY_BUTTON_DPAD_LEFT,false)
			ride_button(JOY_BUTTON_DPAD_RIGHT,true)
		var turned = false
		var left = false
		for i in 1700:
			await physics_frame
			if replay:
				turned = turned or replay.basis.x.normalized().z>.94
				left = left or (turned and replay.basis.x.x<-.95)
			if panel.visible: break
		ride_button(JOY_BUTTON_DPAD_RIGHT,false)
		await frames()
		print(panel.text, " x=",current_scene.get_node("Player").position.x)
		assert(panel.visible and not panel.text.contains("DNF"))
		assert(root.get_visible_rect().encloses(panel.get_global_rect()))
		if turn == 2:
			assert(turned and left and replay.basis.x.x>.95)
			assert(panel.text.contains("Rider 1 wins"))
			await capture("race-result")
		await tap(KEY_ENTER)
		await frames()
	assert(current_scene.name == "MissionTerminal")
	assert(FileAccess.get_file_as_string(SAVE) == original)
	await finish("GHOST SMOKE PASSED")
