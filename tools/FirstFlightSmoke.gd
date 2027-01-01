extends "res://tools/RouteSmoke.gd"

const RIDE_LOG := "user://smoke-rides.jsonl"

# Drive the real rider from the first probe to the gate. No respawn edits,
# teleports, scripted hits, cargo grants or invulnerability.
func ride_to_gate(opening, spare := "", approach := false):
	var world = current_scene
	var rider = world.get_node("Player")
	assert(not rider.GodMode)
	var logging = "--ride-log" in OS.get_cmdline_user_args()
	var log_start = 0
	if logging and FileAccess.file_exists(RIDE_LOG):
		log_start = FileAccess.open(RIDE_LOG,FileAccess.READ).get_length()
	var fixture = load("res://tools/RouteFixtures.cs").new()
	var gaps = fixture.Gaps(world)
	fixture.free()
	var start = Engine.get_physics_frames()
	var dome_ticks = 0
	var fight_ticks = 0
	var recovery = world.Objective().contains("Defeats")
	var boss = world.get_node_or_null("LevelRoot/TileLevelIndustrial/SpawnedActors/Guardian")
	var practice = opening
	while not world.IsMissionComplete() and not world.TimedOut:
		var locked = world.EventStatus().begins_with("LOCKDOWN")
		if locked: dome_ticks += 1
		var fight = is_instance_valid(boss) and boss.Engaged and absf(rider.position.x-boss.position.x) < 265
		if recovery and world.Defeated < 3:
			fight = get_nodes_in_group("mobs").any(func(m): return rider.position.distance_to(m.position) < 260)
		if fight: fight_ticks += 1
		if locked or fight or (practice and rider.position.x > 570):
			var close = fight and spare == "--close-flips"
			# Steer on the deck, then start the flip closer to the drone's height.
			var offset = boss.position.x-rider.position.x-rider.velocity.x*.55 if close else 0
			hold("ui_right",rider.is_on_floor() and (offset > 20 or practice and not locked))
			hold("ui_left",rider.is_on_floor() and (offset < -20 if close else fight and rider.velocity.x > 20))
			hold("ride_jump",rider.is_on_floor() and rider.JumpCharge < 1)
			var start_trick = not rider.is_on_floor() and rider.velocity.y < -400
			if close: start_trick = rider.velocity.y > -350 and rider.velocity.y < -235
			var use_spare = fight and spare != ""
			var grabbing = rider.ActiveTrickKey == 3 and rider.IsGrabbing
			var sustain = grabbing and spare == "--hold-grabs" and rider.velocity.y < 165
			hold("trick_flip",start_trick and not use_spare)
			hold("trick_alt_flip",use_spare and (sustain or start_trick and not grabbing))
			# Queue Nose grab on key 2 behind either the flip or the earned grab.
			hold("trick_grab",grabbing or not opening and rider.IsFlipping and rider.velocity.y > -240)
			if rider.IsFlipping: practice = false
		else:
			hold("trick_flip",false)
			hold("trick_alt_flip",false)
			hold("trick_grab",false)
			ride(rider,gaps)
		await physics_frame
		if Engine.get_physics_frames()-start > 60*(480 if approach or spare != "" else 240):
			push_error("Ride stalled at %s: %s" % [rider.position,world.ProgressText()])
			quit(1)
			return
	for action in ["ui_left","ui_right","grind","ride_jump","trick_flip","trick_grab","trick_alt_flip"]: hold(action,false)
	print("Ride: %.2fs, Lockdown: %.2fs, attacking: %.2fs, %d kills, %d scrap carried, %d minerals"%[
		(Engine.get_physics_frames()-start)/60.0,dome_ticks/60.0,fight_ticks/60.0,world.Defeated,
		world.ScrapCollected,world.GetTotalCollectedMinerals()])
	assert(world.IsMissionComplete())
	if opening: assert(dome_ticks > 0 and not practice)
	if logging:
		var file = FileAccess.open(RIDE_LOG,FileAccess.READ)
		assert(file and file.get_length() > log_start)
		file.seek(log_start)
		var ride_log = JSON.parse_string(file.get_line()).Ride
		assert(ride_log.Outcome == "extracted" and ride_log.FirstVisit and ride_log.CampaignObjective!=approach)
		if approach: assert(ride_log.Stage.begins_with("Stage 1/"))
		var attempts = 0
		var completed = 0
		for use in ride_log.Tricks.values():
			assert(use.Attempts >= use.Completed and use.Seconds > 0 and use.Level >= 1)
			assert(use.Holds <= use.Attempts and (use.Holds > 0 or use.HoldSeconds == 0))
			assert(use.DuringAttacks == 0 or use.Sockets.has("During"))
			attempts += int(use.Attempts)
			completed += int(use.Completed)
		assert(attempts == ride_log.Attempts and completed == ride_log.Completed)
		if ride_log.Boss:
			var fight = ride_log.Boss
			assert(ride_log.Checkpoint == ride_log.Segment)
			assert(fight.Entries >= 1 and fight.EngagedSeconds > 0)
			assert(fight.EngagedSeconds + fight.AwaySeconds <= ride_log.Seconds)
			assert(fight.Deaths <= ride_log.Deaths and fight.RecoverySeconds <= fight.AwaySeconds)
			assert((fight.Deaths > 0) == (fight.RecoverySeconds > 0))
			assert(fight.HullLost <= ride_log.Received.values().reduce(func(a,b): return a+b,0) + .01)
			assert(fight.Damage.values().reduce(func(a,b): return a+b,0) == fight.MaxHealth)
			for ability in fight.Damage: assert(fight.Damage[ability] <= ride_log.Damage[ability])
		if opening:
			assert(ride_log.RiderPower == 100 and ride_log.Boss == null)
			assert(ride_log.Goal == "Extraction" and ride_log.Damage.ice_lance > 0 and ride_log.PerfectLandings > 0)
		if ride_log.Goal in ["Timed","Courier"]: print("Time left: %.2fs" % world.Remaining)
		return ride_log

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	# GameState creates a blank smoke slot on startup. Start at an empty slot in the menu.
	if FileAccess.file_exists(SAVE): DirAccess.remove_absolute(SAVE)
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	await frames()
	for button in current_scene.find_children("*","Button",true,false):
		if button.text == "New game": button.grab_focus()
	await tap(KEY_ENTER)
	assert(root.gui_get_focus_owner().text.begins_with("Slot 1"))
	await tap(KEY_ENTER)
	await tap(KEY_ESCAPE)
	await open_bridge()
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	await ride_to_gate(true)
	var first = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(first.Objective == 1 and first.Scrap >= 5 and first.Discoveries[0].Areas[0].Clears == 1)
	await tap(KEY_ENTER)
	await frames()
	assert(current_scene.name == "MissionResults")
	await tap(KEY_I)
	assert(current_scene.name == "MissionTerminal" and not current_scene.get_node("Deck").visible)
	var details = current_scene.find_child("ItemDetails",true,false)
	assert(details.get_parsed_text().contains("Reach 0.09s · Grip 0.21s · Release 0.11s"))
	assert(root.gui_get_focus_owner().has_meta("recent"))
	await tap(KEY_ENTER)
	await tap(KEY_ENTER)
	assert(current_scene.find_child("Slot3",true,false).has_focus())
	await tap(KEY_I)
	await open_bridge()
	var menu = current_scene.get_node(MENU)
	await tap(KEY_E)
	assert(menu.get_node("ProbeButtons/BasicButton").has_focus())
	await tap(KEY_ENTER)
	assert(menu.get_node("Browse/Areas/Area1").has_focus() and menu.get_node("Browse/Areas/Area1").text == "Unknown")
	await tap(KEY_ENTER)
	var paid = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(paid.TrickKeys["2"] == first.Inventory[0].Id and paid.Scrap == first.Scrap-5)
	assert(paid.ProbeLaunchCount == 2 and paid.Discoveries[1].Areas[0].Visits == 1)
	var notice = current_scene.get_node("Hud/Notice").text
	assert(not current_scene.get_node("Hud").has_node("PracticeTricks"))
	print("Paid landing: ", notice)
	assert(notice.begins_with("Discovered"))
	var ride_log = await ride_to_gate(false)
	if ride_log and "--survey-seed=736" in OS.get_cmdline_user_args():
		assert(ride_log.Goal == "Miniboss" and ride_log.Boss.Damage.chain_lightning > 0 and ride_log.Boss.Damage.ice_lance > 0)
	if ride_log and "--survey-seed=738" in OS.get_cmdline_user_args():
		assert(ride_log.Goal == "Timed" and current_scene.Remaining > 0)
	assert(JSON.parse_string(FileAccess.get_file_as_string(SAVE)).Objective == 2)
	await tap(KEY_ENTER)
	await frames()
	await capture("first-paid-clear")
	if "--ride-third" in OS.get_cmdline_user_args():
		await third_landing()
	elif "--survey-seed=736" in OS.get_cmdline_user_args():
		await compare_reward()
	await finish("FIRSTFLIGHT SMOKE PASSED")

func third_landing():
	# Spend earned scrap, keep Nose grab and ride the asteroid Salvage rush.
	await tap(KEY_ENTER)
	await open_bridge()
	await tap(KEY_E)
	await tap(KEY_ENTER)
	var menu = current_scene.get_node(MENU)
	var chart = JSON.parse_string(FileAccess.get_file_as_string(SAVE)).Discoveries
	assert(chart.size()==3 and menu.get_node("Browse/Brief/Patrol").text.contains("Patrol 3/6"))
	var index = chart[2].Areas.find_custom(func(a): return a.Goal==7) # MissionGoal.Rush
	assert(index>=0)
	menu.get_node("Browse/Areas").get_child(index).grab_focus()
	await tap(KEY_ENTER)
	assert(current_scene.get_node("Hud/Notice").text.contains("Salvage rush"))
	var report = await ride_to_gate(false)
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(current_scene.Remaining>0 and saved.Objective==3)
	var area = saved.Discoveries[2].Areas[index]
	assert(area.TrialBiomePassages and area.TrialGravityDrop==(current_scene.find_child("LowGravity",true,false)!=null))
	if report:
		print("Third destination: %.2fs left. Deaths: %d. Damage taken: "%[current_scene.Remaining,report.Deaths],report.Received)

func compare_reward():
	# The second clear includes both the bonus Visor and the seeded Gorilla grab.
	var cards = current_scene.find_child("Loot",true,false).get_children()
	assert(cards.any(func(c): return c.tooltip_text.contains("Visor")))
	var card = cards.filter(func(c): return c.tooltip_text.contains("Gorilla")).front()
	assert(card and card.has_node("PowerGain"))
	assert(card.tooltip_text.contains("Both hands · near edge"))
	var badge = card.get_node("PowerGain")
	assert(card.get_global_rect().encloses(badge.get_global_rect()))
	assert(not badge.get_global_rect().intersects(card.get_child(0).get_global_rect()))
	var gain = int(badge.text.get_slice(" ",0))
	assert(gain > 0)
	await tap(KEY_RIGHT)
	assert(current_scene.find_child("Inventory",true,false).has_focus())
	await tap(KEY_UP)
	for index in cards.size():
		if card.has_focus(): break
		await tap(KEY_UP)
	assert(card.has_focus())
	await tap(KEY_ENTER)
	await frames()
	var kit = current_scene.get_node("Loadout")
	var grid = kit.find_child("SpareItems",true,false)
	var gorilla = grid.get_children().filter(func(b): return b.accessibility_name == "Gorilla").front()
	assert(gorilla.has_meta("recent"))
	var totals = kit.find_child("Comparison",true,false).get_node("Totals")
	assert(int(totals.get_node("Power").get_child(3).text) == gain)
	assert(totals.is_visible_in_tree())
	assert(totals.find_children("*","Label",true,false).any(func(l): return l.text.contains("Burst · 4 m radius")))
	await capture("first-power-gain")
	var grab_id = gorilla.get_meta("id")
	var state = root.get_node("GameState")
	var power = state.Power
	assert(kit.find_child("Slot4",true,false).has_focus())
	await tap(KEY_ENTER)
	assert(state.Power == power + gain)
	var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	assert(saved.TrickKeys["2"] == saved.Inventory[0].Id and saved.TrickKeys["3"] == grab_id)
	assert(saved.Inventory.any(func(item): return item.Id == grab_id and item.Name == "Gorilla"))
	# Copy Gorilla to key 2. Only replacing Kickflip now would remove the last ranged trick.
	await tap(KEY_ENTER)
	kit.find_child("Slot3",true,false).grab_focus()
	assert(not totals.find_children("*","Label",true,false).any(func(l): return l.text.contains("No ranged attack")))
	await tap(KEY_ENTER)
	await frames()
	var before = FileAccess.get_file_as_string(SAVE)
	await tap(KEY_ENTER)
	kit.find_child("Slot2",true,false).grab_focus()
	await frames()
	assert(totals.find_children("*","Label",true,false).any(func(l): return l.text.contains("No ranged attack")))
	assert(FileAccess.get_file_as_string(SAVE) == before)
	await capture("last-ranged-trick")
