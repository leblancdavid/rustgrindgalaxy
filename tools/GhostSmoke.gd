extends "res://tools/MissionSmoke.gd"

func run():
	var geared = "--gear" in OS.get_cmdline_user_args()
	if geared:
		var fixtures = load("res://tools/CampaignFixtures.cs").new()
		assert(fixtures.StageRiderGear(root.get_node("GameState")))
		fixtures.free()
	var original = FileAccess.get_file_as_string(SAVE)
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames(12)
	await tap(KEY_I)
	var bag = current_scene.get_node("Loadout")
	if geared:
		var grid = bag.find_child("SpareItems",true,false)
		for slot in [14,15,16]:
			grid.get_children().filter(func(b): return b.get_meta("category",-1)==slot).back().grab_focus()
			await tap(KEY_ENTER)
			await tap(KEY_ENTER)
		original = FileAccess.get_file_as_string(SAVE)
		assert(JSON.parse_string(original).Equipped.size()==3)
	assert(not bag.find_child("Race",true,false))
	await open_arcade()
	var race = current_scene.find_child("Race",true,false)
	var first_board
	race.pressed.emit()
	await scene_changed
	for turn in [1,2]:
		await frames(12)
		assert(not current_scene.find_child("CourierShuttle",true,false))
		assert(not current_scene.find_child("OrbitalBeam",true,false))
		var gate = root.get_camera_3d().get_parent().get_node("ExtractionGate")
		assert(gate.has_node("RaceFinish"))
		assert(gate.position.x == current_scene.get_node("LevelRoot/TileLevelIndustrial/ExtractionZone").position.x)
		var panel = current_scene.get_node("Hud/RacePanel")
		assert(panel.visible and panel.text.contains("Rider "+str(turn)))
		var rider = current_scene.get_node("Player")
		assert(current_scene.get_node("Hud/ModuleBar/Health").text == "%d/%d" % [rider.CurrentHealth,rider.MaxHealth])
		assert(not current_scene.get_node("Hud/Cargo").visible)
		assert(root.get_visible_rect().encloses(panel.get_global_rect()))
		assert(panel.get_global_rect().get_center().distance_to(root.get_visible_rect().get_center()) <= 1)
		if turn == 1:
			first_board = root.get_camera_3d().get_parent().get_node("EnergyBoard").mesh
			if geared: assert(first_board.get_aabb().size.y>7)
			await capture("race-start")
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
			assert(deck.mesh == first_board)
			if geared:
				for part in ["Brow","Chest","Shoulder","Jet"]:
					var fitting = replay.find_child(part,true,false)
					assert(fitting.is_visible_in_tree() and fitting.material_override==deck.material_override)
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
			assert(rider.is_on_floor() and not rider.IsRecovering, "Held-right jump must land cleanly before reversing")
			ride_button(JOY_BUTTON_DPAD_RIGHT,false)
			ride_button(JOY_BUTTON_DPAD_LEFT,true)
			await frames(30)
			ride_button(JOY_BUTTON_DPAD_LEFT,false)
			ride_button(JOY_BUTTON_DPAD_RIGHT,true)
		var turned = false
		var left = false
		var approach = false
		for i in 1700:
			await physics_frame
			if turn == 1 and not approach and rider.position.x >= gate.position.x-155:
				approach = true
				await capture("race-finish")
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
