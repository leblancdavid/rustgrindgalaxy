extends "res://tools/MissionSmoke.gd"

func run():
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await frames(10)
	var player = current_scene.get_node("Deck/Player")
	var deck = current_scene.get_node("Deck/ShipInterior/EnergyBoard")
	var rider = current_scene.get_node("Deck/ShipInterior/Rider")
	var body = player.get_node("VisualContainer/PlayerSprite")
	var start = player.position
	player.AirRotationRampUpTime = .01
	for angle in [0, 36, 44, -90, 165, -45]:
		player.position = start + Vector2.UP * 105
		player.velocity = Vector2.ZERO
		player.RotationSpeedDegrees = abs(angle) * 6
		var action = "ui_left" if angle < 0 else "ui_right"
		Input.action_press(action)
		await frames(12)
		Input.action_release(action)
		for i in 50:
			if player.is_on_floor(): break
			await physics_frame
		assert(player.is_on_floor())
		if angle in [0,36]:
			assert(deck.visible and not player.has_node("LooseBoard"))
			if angle==36: assert(player.LastLandingGrade=="Bad")
			continue
		assert(player.velocity.y < 0)
		var loose = player.get_node("LooseBoard")
		var origin = loose.global_position
		await frames(8)
		assert(not deck.visible and not player.is_on_floor())
		assert(loose.global_position.distance_to(origin) > 10)
		assert(abs(body.rotation) > .2)
		if angle == -45:
			# A swap while the old board is dissolving only refits the new one.
			var kit = load("res://tools/TrickFixtures.cs").new()
			var original = deck.mesh
			var debris = deck.get_parent().get_children().filter(func(m):
				return m is MeshInstance3D and m != deck and m.mesh == original)
			assert(debris.size() == 1)
			kit.DressRider(player,5,5)
			kit.free()
			await frames(2)
			assert(deck.mesh != original and debris[0].mesh == original)
			if DisplayServer.get_name() != "headless":
				assert(debris[0].material_override.get_shader_parameter("mineral").is_equal_approx(Color.WHITE))
				assert(deck.material_override.get_shader_parameter("mineral").is_equal_approx(Color("cf9bff")))
			player.ReviveAt(start)
			await frames(4)
			assert(not is_instance_valid(loose) and not is_instance_valid(debris[0]))
			assert(deck.visible and is_zero_approx(body.rotation))
			break
		await capture("fall" + str(angle))
		var bounced = false
		for i in 64:
			await physics_frame
			if deck.visible and player.velocity.y < -20:
				bounced = true
				break
		assert(bounced)
		await frames(5)
		# The reforming board must be under the nozzle in either direction.
		assert(rider.basis.y.y > .9 and rider.position.y > deck.position.y)
		assert(sign(rider.basis.x.x) == sign(angle))
		await capture("recover" + str(angle))
		await frames(60)
		assert(not is_instance_valid(loose))
		assert(deck.visible and player.is_on_floor() and is_zero_approx(body.rotation))
	await finish("RECOVERY PASSED")
