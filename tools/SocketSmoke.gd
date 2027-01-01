extends "res://tools/MissionSmoke.gd"

func check_intercept(mesh, contact):
	# The two triangles of the flash should be centered on the round.
	var camera = root.get_camera_3d()
	var arrays = mesh.surface_get_arrays(0)
	var center = Vector3.ZERO
	var count = 0
	var data = arrays[Mesh.ARRAY_TEX_UV2]
	for i in data.size():
		if is_equal_approx(data[i].x, 7):
			center += arrays[Mesh.ARRAY_VERTEX][i]
			count += 1
	assert(count == 6)
	var screen = camera.unproject_position(Vector3(contact.x,-contact.y,0))
	var flash = camera.unproject_position(center/count)
	assert(screen.distance_to(flash) < .05, "Heat Screen: round %s, flash %s" % [screen,flash])

func run():
	var fixtures = load("res://tools/TrickFixtures.cs").new()
	root.add_child(fixtures)
	var state = root.get_node("GameState")
	assert(fixtures.CheckSubmodules())
	assert(fixtures.CheckWorkshop(state))
	state.LoadData()
	assert(fixtures.CheckReload(state))
	assert(state.SaveCampaign(false))
	state.LoadData()
	assert(fixtures.CheckReload(state))
	assert(fixtures.ReplaceMovement(state))
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	await open_bridge()
	current_scene.get_node(MENU + "Navigation/Gear").pressed.emit()
	await frames()
	var loadout = current_scene.get_node("Loadout")
	var spares = loadout.find_child("SpareItems",true,false)
	spares.get_children().filter(func(b): return b.get_meta("id","") == "starter-Tail")[0].grab_focus()
	await capture("tail")
	loadout.find_child("Workshop", true, false).pressed.emit()
	await frames()
	var bench = loadout.get_node("TrickWorkshop")
	assert(bench.find_child("MainModule",true,false).has_focus())
	assert(bench.find_child("Power",true,false).is_visible_in_tree())
	assert(not bench.find_child("BuyExtractor",true,false))
	assert(not bench.find_child("Inject",true,false).is_visible_in_tree())
	var level = bench.find_child("LevelUp",true,false)
	assert(not level.disabled and level.text.contains("10 minerals"))
	assert(bench.find_child("ModuleOutput",true,false).get_child_count() == 15)
	await capture("workshop-tools")
	assert(not bench.get_v_scroll_bar().visible,str([bench.size,bench.get_child(0).get_combined_minimum_size()]))
	await tap(KEY_ENTER)
	assert(level.has_focus())
	await tap(KEY_ENTER)
	assert(level.disabled and level.text.contains("20 minerals"))
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	var tail = saved.StarterTricks.filter(func(g): return g.Id == "starter-Tail").front().Trick
	assert(tail.Level == 2 and tail.Slots.values().all(func(c): return c.Rank == 0))
	assert(saved.RecoveredMinerals.Lumen == 6)
	await tap(KEY_DOWN)
	await tap(KEY_DOWN)
	assert(bench.find_child("During",true,false).has_focus())
	await capture("workshop")
	await tap(KEY_ENTER)
	assert(bench.find_child("Inject",true,false).has_focus())
	await tap(KEY_ENTER)
	saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	tail = saved.StarterTricks.filter(func(g): return g.Id == "starter-Tail").front().Trick
	assert(tail.Level == 2 and tail.Slots.During.Rank == 1 and tail.Slots.OnStart.Rank == 0 and tail.Slots.OnComplete.Rank == 0)
	assert(saved.RecoveredMinerals.Lumen == 0)
	# Browsing the main module before closing should still return to the edited chip.
	await tap(KEY_Q)
	assert(bench.find_child("MainModule",true,false).has_focus())
	bench.find_child("Back", true, false).pressed.emit()
	await frames()
	assert(loadout.find_child("ItemGrade",true,false).text.contains("Module level 2"))
	assert(loadout.find_child("TrickSockets",true,false).get_node("During").has_focus())
	loadout.find_child("Back", true, false).pressed.emit()
	await frames()
	state.LoadData()
	assert(state.SaveCampaign(false))
	var reloaded = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(reloaded.StarterTricks.filter(func(g): return g.Id == "starter-Tail").front().Trick == tail)
	assert(reloaded.RecoveredMinerals.Lumen == 0)
	current_scene.get_node(MENU + "ProbeButtons/BasicButton").pressed.emit()
	await frames()
	current_scene.get_node(MENU + "Actions/LaunchButton").pressed.emit()
	await scene_changed
	# A parked pointer over a trick can obscure the whole attack comparison.
	current_scene.get_node("Hud/ModuleBar").mouse_filter = Control.MOUSE_FILTER_IGNORE
	await frames(40)
	var player = current_scene.get_node("Player")
	var probe = dummy(player, Vector2(100, 0), 100)
	assert(fixtures.CheckRider(probe))
	probe.queue_free()
	for mob in get_nodes_in_group("mobs"):
		mob.process_mode = Node.PROCESS_MODE_DISABLED
	fixtures.EquipSocketTest(player)
	# Keep the extra minimum-power cast in the air with the same target in reach.
	player.GravityScale = 0.05
	player.position = Vector2(80, -140)
	player.velocity = Vector2.ZERO
	await frames(3)
	# Stay outside Frost Nova's 130 px release radius with this loadout.
	var lightning_target = dummy(player, Vector2(150, 0), 20)
	Input.action_press("trick_grab")
	await frames(12)
	# The full-kit fixture uses 1 HP per socket unit. Keep the half point
	# from lightning's 1.5-unit first hit for the following repeat.
	var lightning_damage = 1.5
	assert(lightning_target.CurrentHealth == 20 - floori(lightning_damage))
	var initial = player.ChannelPower
	assert(initial >= 1.0 and initial < 1.2)
	await frames(42)
	assert(player.ChannelPower > initial + 0.6)
	Input.action_release("trick_grab")
	await frames(2)
	assert(player.ChannelPower == 0.0)
	await frames(10)
	assert(not player.IsGrabbing)
	for scale in [0.5, 0.25, 0.25]:
		Input.action_press("trick_grab")
		await frames(12)
		assert(is_equal_approx(player.ChannelPower, initial * scale))
		lightning_damage += 1.5 * scale
		assert(lightning_target.CurrentHealth == 20 - floori(lightning_damage))
		Input.action_release("trick_grab")
		await frames(18)
		assert(not player.IsGrabbing)
	lightning_target.queue_free()
	Input.action_press("trick_flip")
	await frames(3)
	Input.action_release("trick_flip")
	assert(player.IsFlipping and player.ChannelPower > 0)
	await frames(27)
	assert(not player.IsFlipping)
	await capture("trick-movement")
	# Switching restores full power. Waiting in the air still counts as consecutive.
	player.GravityScale = 0.001
	player.velocity = Vector2.ZERO
	for delay in [0, 130]:
		await frames(delay)
		var fresh = dummy(player, Vector2(110, 0), 20)
		Input.action_press("trick_grab")
		await frames(12)
		assert(is_equal_approx(player.ChannelPower, initial if delay == 0 else initial * .5))
		assert(fresh.CurrentHealth == (19 if delay == 0 else 20))
		fresh.queue_free()
		Input.action_release("trick_grab")
		await frames(18)
	player.GravityScale = 1
	player.position = Vector2(470, 80)
	player.velocity = Vector2(180, 100)
	Input.action_press("grind")
	await frames(10)
	assert(player.IsGrinding and player.ChannelPower > 0)
	Input.action_release("grind")
	Input.action_press("ride_jump")
	await frames(16)
	var target = dummy(player, Vector2(45, -25), 10)
	Input.action_release("ride_jump")
	await frames(3)
	assert(not player.IsGrinding and player.ChannelPower == 0)
	assert(target.SlowRemaining > 0 and target.CurrentHealth == 8)
	target.queue_free()
	# The boost earned in midair must still be pending after a long rail transfer.
	player.position = Vector2(75, -250)
	player.velocity = Vector2.ZERO
	player.GravityScale = 0.001
	await frames(100)
	player.position = Vector2(75, 100)
	player.GravityScale = 1
	await frames(35)
	assert(player.is_on_floor() and player.RepeatSlot == -1 and player.NextRepeatPower == 1)
	Input.action_press("ui_right")
	await frames(27)
	Input.action_release("ui_right")
	assert(player.velocity.x > player.MoveSpeed * 1.15)
	# A balance slip follows the same minimum time as a rail ollie.
	for ticks in [10,26]:
		player.ResetTransientState()
		player.position = Vector2(470, 80)
		player.velocity = Vector2(180, 100)
		await frames(2)
		Input.action_press("grind")
		await frames(ticks)
		assert(player.IsGrinding)
		var witness = dummy(player, Vector2(40, -45), 10)
		var correction = player.BalanceCorrectionSpeed
		player.BalanceCorrectionSpeed = 150
		Input.action_press("ui_right")
		await frames(2)
		Input.action_release("ui_right")
		Input.action_release("grind")
		player.BalanceCorrectionSpeed = correction
		assert(not player.IsGrinding and player.ChannelPower == 0)
		if ticks==10:
			assert(witness.SlowRemaining == 0 and witness.CurrentHealth == 10)
		else:
			assert(witness.SlowRemaining > 0 and witness.CurrentHealth == 8)
		witness.queue_free()
	player.ResetTransientState()
	player.position = Vector2(80, -300)
	player.velocity = Vector2.ZERO
	player.GravityScale = 0.001
	await frames(3)
	var battery = dummy(player, Vector2(70, 0), 100)
	for i in 9:
		if player.UltimateCharge >= 1.0:
			break
		Input.action_press("trick_grab")
		await frames(2)
		Input.action_release("trick_grab")
		await frames(20)
		Input.action_press("trick_flip")
		await frames(2)
		Input.action_release("trick_flip")
		await frames(30)
	assert(player.UltimateCharge == 1.0)
	battery.queue_free()
	Input.action_press("trick_grab")
	await frames(10)
	# Start with no fractional damage from charging or the grab's lightning.
	# Only the Ultimate's wider blasts should reach this target.
	battery = dummy(player, Vector2(150, 0), 100)
	var hp = battery.CurrentHealth
	ride_button(JOY_BUTTON_LEFT_SHOULDER,true)
	await frames(6)
	ride_button(JOY_BUTTON_LEFT_SHOULDER,false)
	assert(player.OverclockActive and player.UltimateChannelPower == 3.0)
	if DisplayServer.get_name() != "headless":
		assert(state.get_node("Sounds/Overdrive").playing)
	assert(player.ChannelPower > 1 and battery.CurrentHealth == hp - 6)
	var effects = current_scene.get_node("Hud/ActiveEffects")
	assert(effects.text.begins_with("Mirror Coil   ×") and effects.text.contains("\nULT  /  Halo Blades   ×3"),effects.text)
	var shown = effects.text.get_slice("\n",0).get_slice("×",1).to_float()
	assert(absf(shown-player.ChannelPower)<.0051,str([shown,player.ChannelPower]))
	assert(effects.get_line_count()<=3 and not effects.text.contains("elapsed"))
	var view = root.get_camera_3d().get_parent()
	var lights = view.get_node("CombatLighting").get_children()
	assert(lights.any(func(l): return l.visible and l.light_color.r > l.light_color.b))
	await capture("ultimate")
	Input.action_release("trick_grab")
	# Switch both options during Blast Furnace. Its rim should hold at the
	# full damage radius while the attack continues to fade.
	var options = load("res://tools/MobFixtures.cs").new()
	current_scene.add_child(options)
	options.SetVisualOptions(true)
	await frames(2)
	var geometry = view.get_node("AttackGeometry").mesh
	assert(geometry.get_surface_count() == 1)
	assert(view.get_node("SmokeGeometry").mesh.get_surface_count()==0)
	assert(lights.all(func(l): return not l.visible))
	await capture("ultimate-reduced")
	if DisplayServer.get_name() != "headless":
		var diameter = geometry.get_aabb().size.x
		# Starter passives: +10% from Kickflip and +20% from Overclock.
		assert(abs(diameter - 2*80*1.8*1.30) < 3, str(diameter))
		await frames(3)
		assert(abs(geometry.get_aabb().size.x - diameter) < 1)
	options.SetVisualOptions(false)
	await frames(10 if DisplayServer.get_name() != "headless" else 14)
	assert(player.ChannelPower == 0 and player.UltimateChannelPower == 3)
	assert(effects.text.begins_with("ULT  /  Halo Blades   ×3"),effects.text)
	await frames(225)
	assert(not player.OverclockActive and player.UltimateChannelPower == 0)
	assert(battery.SlowRemaining > 0 and battery.CurrentHealth == hp - 12)
	assert(player.UltimateCharge == 0, "Overclock's finishing nova must not recharge it")
	battery.queue_free()
	# A normal hit can still fill the meter during recovery. Swapping gear
	# and pressing Ultimate early must preserve both the wait and the charge.
	fixtures.EquipGrabPair(player,"updraft","blast_furnace",false,40)
	fixtures.EquipLiftUltimate(player)
	battery = dummy(player, Vector2(25,0), 100)
	Input.action_press("trick_grab")
	await frames(3)
	Input.action_release("trick_grab")
	assert(battery.CurrentHealth <= 80 and player.UltimateCharge == 1 and player.UltimateRecovery > 0)
	battery.queue_free()
	Input.action_press("ultimate")
	await frames(3)
	Input.action_release("ultimate")
	assert(not player.OverclockActive and player.UltimateCharge == 1)
	assert(not effects.text.contains("recovery") and not effects.text.contains("ULT  /  "))
	await capture("ultimate-recovery")
	await frames(55)
	assert(player.UltimateRecovery == 0 and player.UltimateCharge == 1)
	# Overclock can start alongside the grab, but its Blast Lift shares
	# the airborne use already spent by Updraft.
	Input.action_press("trick_flip")
	await frames(2)
	Input.action_release("trick_flip")
	var lifted = player.velocity.y
	assert(lifted < -100)
	Input.action_press("ultimate")
	await frames(3)
	Input.action_release("ultimate")
	assert(player.OverclockImmune and player.UltimateCharge == 0 and player.velocity.y >= lifted)
	# A held reflection must not be blocked by the repair cooldown on the same grab.
	player.ResetTransientState()
	fixtures.EquipDefenseTest(player)
	player.position = Vector2(80, -300)
	player.velocity = Vector2.ZERO
	await frames(4)
	var attacker = dummy(player, Vector2(100, 0), 10)
	Input.action_press("trick_alt_flip")
	await frames(12)
	var life = player.Life
	player.ReceiveHit(1, attacker, true, false, false)
	await frames(2)
	assert(player.IsGrabbing and player.ActiveTrickKey == 3)
	assert(player.Life == life and attacker.CurrentHealth == 9)
	# A reflected round can scar the attacker, but never the protected rider.
	for part in view.get_node("Rider").find_children("*","MeshInstance3D",true,false):
		var wear = part.get_instance_shader_parameter("impact_state")
		assert(wear==null or wear.x==0)
	assert(fixtures.IndependentCooldowns(player))
	await capture("trick-defense")
	Input.action_release("trick_alt_flip")
	attacker.queue_free()
	await frames(12)
	fixtures.EquipSocketTest(player)
	# Aim above the raider's floor origin and reach beyond the old 310 px limit.
	player.ResetTransientState()
	var tile = current_scene.get_node("LevelRoot/TileLevelIndustrial/TileGenerator").get_child(0)
	var floor_y = tile.position.y + tile.GetGroundYAt(80 - tile.position.x)
	player.position = Vector2(80, floor_y - 85)
	player.velocity = Vector2.ZERO
	await frames(25)
	var ground_target = dummy(player, Vector2(330, 0), 12)
	ground_target.position.y = tile.position.y + tile.GetGroundYAt(ground_target.position.x - tile.position.x)
	Input.action_press("trick_flip")
	# The full-kit scale needs all four attenuated ticks to remove a whole HP.
	await frames(21)
	assert(ground_target.CurrentHealth == 12)
	await frames(8)
	Input.action_release("trick_flip")
	assert(player.IsFlipping and ground_target.CurrentHealth == 11, "Flip %s, ground target %s HP" % [player.IsFlipping,ground_target.CurrentHealth])
	assert(lights.any(func(l): return l.visible and abs(l.position.x-player.position.x) < 40))
	assert(lights.any(func(l): return l.visible and abs(l.position.x-ground_target.position.x) < 20))
	await capture("flamethrower")
	ground_target.queue_free()
	await frames(35)
	if "--all-effects" in OS.get_cmdline_user_args():
		var samples = {"ice_lance": "ice-lance", "chain_lightning": "lightning",
			"velocity_cannon": "velocity-cannon", "prism_beam": "prism"}
		var rendered := DisplayServer.get_name() != "headless"
		var loops = {"flamethrower":"Torch", "prism_beam":"Beam"}
		var camera = Camera3D.new()
		current_scene.add_child(camera)
		camera.projection = Camera3D.PROJECTION_ORTHOGONAL
		camera.rotation_degrees.x = -13
		var layers = current_scene.find_children("*","CanvasLayer",true,false).filter(func(l): return l.visible)
		var impacts = view.get_node("ImpactGeometry").mesh
		# UV2.x selects the brush; each of these should exercise its own
		# texture treatment even when all geometry shares a single draw.
		var brushes = {"prism_beam":1,"flamethrower":2,"ice_lance":3,"blast_furnace":4,
			"hardlight_shield":5,"acid_spit":6,"velocity_cannon":7,"thermal_scan":8,"chain_lightning":14}
		var last = ""
		for i in 72:
			player.ResetTransientState()
			var active: String = fixtures.EquipEffect(player, i)
			# Let the preceding flip's completion effect and damage number fade.
			await frames(125 if last in ["caustic_wake","sanctuary"] else 65 if last=="gravity_well" else 40)
			if rendered and last in loops:
				assert(not state.get_node("Sounds/"+loops[last]).playing, last)
			last = active
			player.position = Vector2(80, -300)
			player.velocity = Vector2.ZERO
			if active == "caustic_wake":
				player.position.y = floor_y-70
				player.velocity.x = 160
			await frames(2)
			var aimed = active in samples or active in ["flamethrower","cinder_mortar","acid_spit","spore_bloom",
				"judgment_mark","executioner","smelter","target_lock"]
			var close = active in ["static_discharge","void_rupture"]
			var index = view.get_child_count()
			var mob = dummy(player, Vector2(145 if aimed else 25 if close else 62, 0), 500)
			var shell = view.get_child(index)
			var relays = []
			if active == "chain_lightning":
				mob.position = player.position + Vector2(85,4)
				relays = [dummy(player,Vector2(139,-39),500),dummy(player,Vector2(161,45),500)]
			if active == "caustic_wake": mob.position = Vector2(80,floor_y)
			var hazard
			if active=="cryo_lock":
				hazard = preload("res://scenes/world/ShockHazard.tscn").instantiate()
				hazard.position = player.position+Vector2(57,4)
				current_scene.add_child(hazard)
			var bullet
			var contacts: Array[Vector2] = []
			if active=="heat_screen":
				bullet = options.SampleShot(mob.get_parent(),player.position+Vector2(-48,-9),0,player)
				# The round can advance between spawning and the flip's first tick.
				bullet.tree_exiting.connect(func(): contacts.append(bullet.global_position))
			if active=="shatter": mob.Chill(2)
			if active=="rebound": ride_button(JOY_BUTTON_A,true)
			else: Input.action_press("trick_flip")
			await frames(3)
			if active!="rebound": Input.action_release("trick_flip")
			assert(player.IsFlipping and player.ChannelPower > 0)
			assert(geometry.get_surface_count()==1,active)
			if active in ["cryo_lock","smelter"]:
				var destination = hazard if active=="cryo_lock" else mob
				assert(fixtures.UtilityApplied(destination),active)
				if rendered: assert(geometry.get_aabb().end.x >= destination.global_position.x+8,active)
			if active=="heat_screen":
				assert(not is_instance_valid(bullet) and contacts.size()==1 and impacts.get_surface_count()==1)
				if rendered: check_intercept(impacts, contacts[0])
			if active in samples:
				assert(mob.CurrentHealth < 500, active)
				assert(impacts.get_surface_count()==1 and shell.position.x>mob.position.x,active)
				await capture(samples[active])
			if i == 10:
				await capture("trick-utility")
			var extra = 0
			if rendered:
				if active in loops: assert(state.get_node("Sounds/"+loops[active]).playing, active)
				assert(geometry.get_aabb().is_finite(),active)
				if active in brushes:
					var params = geometry.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
					var found = false
					for uv in params:
						if is_equal_approx(uv.x,brushes[active]):
							found = true
							break
					assert(found,"Missing brush: "+active)
				for layer in layers: layer.hide()
				var offensive = i%12 < 3
				var utility = i%12 >= 9
				if aimed and offensive: assert(fixtures.CheckOrigin(view,mob),"ride camera palm "+active)
				shell.visible = offensive or utility and active in ["target_lock","null_signal","smelter","entropy_tag"]
				camera.current = true
				camera.size = 158 if offensive or aimed or active=="sanctuary" else 126
				# Leave space for the far edge of the ring or the jet exhaust.
				if active in ["blast_furnace","frost_nova","shatter","void_rupture","salvage_magnet","blast_lift","gravity_well"]:
					camera.size = 188
				# Let the plates close and the sparks separate before the still.
				if active in ["kiln_plating","ice_aegis","overcharger","breach_charge","quickshift"]:
					extra = 9
				await frames(12 if active=="caustic_wake" else 3+extra)
				var offset = Vector3(-16,-25,0) if active=="caustic_wake" else Vector3(62 if aimed else 0,-6,0)
				if active=="blast_lift": offset.y = -40
				if active=="gravity_well": offset = Vector3(30,-23,0)
				camera.position = view.get_node("Rider").position+camera.basis.z*500+offset
				if aimed and offensive: assert(fixtures.CheckOrigin(view,mob),"palm "+active)
				await RenderingServer.frame_post_draw
				var frame = root.get_texture().get_image()
				frame.resize(640,360,Image.INTERPOLATE_LANCZOS)
				frame.save_png("user://smoke-active-%s.png"%active)
				camera.current = false
				for layer in layers: layer.show()
			await frames(32-extra)
			assert(not player.IsFlipping and player.ChannelPower == 0)
			if active == "caustic_wake":
				assert(mob.CurrentHealth < 500)
				player.velocity = Vector2.ZERO
			if active=="rebound":
				# Keeping A held after the flip should consume Rebound on a clean landing.
				player.position = Vector2(80, floor_y - 4)
				player.velocity = Vector2(0,200)
				await frames(4)
				ride_button(JOY_BUTTON_A,false)
				assert(player.velocity.y < 0 and player.JumpCharge == 0 and player.RepeatSlot == -1)
			mob.queue_free()
			for relay in relays: relay.queue_free()
			if hazard: hazard.queue_free()
		print("ALL EFFECTS DISPATCHED")
	fixtures.queue_free()
	await finish("SOCKET SMOKE PASSED")
