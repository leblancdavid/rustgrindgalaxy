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
	for angle in [0, 36, -90, 165, -45]:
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
		if angle == 0:
			assert(deck.visible and not player.has_node("LooseBoard"))
			continue
		assert(player.velocity.y < 0)
		var loose = player.get_node("LooseBoard")
		var origin = loose.global_position
		await frames(8)
		assert(not deck.visible and not player.is_on_floor())
		assert(loose.global_position.distance_to(origin) > 10)
		assert(abs(body.rotation) > .2)
		if angle == -45:
			player.ReviveAt(start)
			await frames(4)
			assert(not is_instance_valid(loose) and deck.visible and is_zero_approx(body.rotation))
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
