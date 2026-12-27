extends "res://tools/FirstFlightSmoke.gd"

# Settle ordinary areas by script, then ride each guardian route from the start.
const POWER := [130,180,245,315,400,500]

func run():
	var args = OS.get_cmdline_user_args()
	assert("--campaign" in args and "--ride-log" in args)
	var state = root.get_node("GameState")
	var fixture = load("res://tools/CampaignFixtures.cs").new()
	var upgraded = "--starter" not in args
	var modes = ["--compare-flips","--ranged-flips","--close-flips","--tap-grabs","--hold-grabs"].filter(func(m): return m in args)
	assert(modes.size() <= 1)
	var mode = "" if modes.is_empty() else modes[0]
	var sectors = POWER.size() if "--all-guardians" in args else 1
	for sector in sectors:
		assert(fixture.StageGuardian(state,sector,upgraded))
		var baseline = state.Power
		if mode: assert(state.Preset(1,"Store") == "Stored loadout 1.")
		await ride_signal(state,sector,upgraded,mode)
		assert(fixture.CheckStory(state,21))
		if sector == 0: assert(fixture.FirstSectorCleared(state))
		if mode:
			# Restore the baseline before surveying so the next sector gets
			# the same Power bands and cargo rolls as the control campaign.
			assert(state.Preset(1,"Use") == "Equipped loadout 1." and state.Power == baseline)
		if sector == POWER.size()-1:
			var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
			assert(saved.CompletedMissionCount == 126 and saved.ProbeLaunchCount == 30 and saved.Prestige == 0)
	fixture.free()
	await finish("KEEPER SMOKE PASSED")

func equip_spare(state,sector,mode):
	await tap(KEY_I)
	var kit = current_scene.get_node("Loadout")
	var category = kit.find_child("ItemFilter",true,false)
	var grab = mode.ends_with("-grabs")
	var filter = 12 if grab else 2
	category.select(filter)
	category.item_selected.emit(filter)
	if mode == "--ranged-flips":
		var search = kit.find_child("Search",true,false)
		search.text = "ranged"
		search.text_changed.emit(search.text)
	var sort = kit.find_child("Sort",true,false)
	sort.select(4)
	sort.item_selected.emit(4)
	await frames()
	var grid = kit.find_child("SpareItems",true,false)
	var gain = grid.get_child(0).get_meta("power_gain") if grid.get_child_count() else 0
	if gain > 0:
		var spare = grid.get_child(0)
		assert(spare.get_meta("category") == (3 if grab else 2) and kit.find_child("TargetSlot",true,false).selected == 2)
		var preview = kit.find_child("Comparison",true,false).get_node("Totals")
		if mode == "--ranged-flips":
			assert(preview.find_children("*","Label",true,false).any(func(l): return l.text.contains("Ranged · ")))
		if grab:
			assert(category.text == "Hold attacks")
			assert(preview.find_children("*","Label",true,false).any(func(l): return l.text.contains("Hold · Reach ") and l.text.contains("Release ")))
		var id = spare.get_meta("id")
		print(mode,": +",gain," Power   ",spare.accessibility_name,"   ",spare.accessibility_description)
		await capture(("guardian-grab-" if grab else "guardian-flip-")+str(sector+1))
		var before = state.Power
		kit.find_child("Equip",true,false).grab_focus()
		await tap(KEY_ENTER)
		assert(state.Power == before+gain and kit.find_child("Slot4",true,false).get_meta("id") == id)
		assert(JSON.parse_string(FileAccess.get_file_as_string(SAVE)).TrickKeys["3"] == id)
	await tap(KEY_I)
	return gain > 0

func ride_signal(state,sector,upgraded,mode):
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	var swapped = mode != "" and await equip_spare(state,sector,mode)
	await open_bridge()
	var menu = current_scene.get_node(MENU)
	var signal_card = menu.get_node("Areas/Area5")
	assert(signal_card.button_pressed and signal_card.text == "Unknown")
	assert(menu.get_node("Actions/LaunchButton").text == "Follow the signal")
	signal_card.grab_focus()
	await tap(KEY_DOWN)
	await tap(KEY_ENTER)
	var boss = current_scene.get_node("LevelRoot/TileLevelIndustrial/SpawnedActors/Guardian")
	var hp = POWER[sector]*3 if sector < POWER.size()-1 else 2300
	assert(boss.IsWarden and boss.Sector == sector and boss.MaxHealth == hp)
	var power = state.Power
	# The automatic Ultimate unlock also contributes to Power from sector 3.
	if sector == 0 and not swapped: assert(power > 130 if upgraded else power == 100)
	var ride_log = await ride_to_gate(false,mode if swapped else "")
	assert(ride_log.Goal == "Boss" and ride_log.Area == 5 and ride_log.Sector == sector+1)
	assert(ride_log.Power == POWER[sector] and ride_log.RiderPower == power)
	var fight = ride_log.Boss
	assert(fight.MaxHealth == hp and fight.EngagedSeconds > 0)
	# On the regression seed, compare the same grab with and without grip,
	# and two equal-Power flips with different targeting rules.
	if mode != "" and upgraded and sector == 0 and "--survey-seed=731" in OS.get_cmdline_user_args():
		assert(swapped and power == 167)
		var choice = ride_log.Tricks["3"]
		if mode.ends_with("-grabs"):
			assert(choice.Sockets.During == "executioner")
			assert((fight.Damage.get("executioner",0) > 0) == (mode == "--hold-grabs"))
			assert(choice.DuringAttacks == choice.Holds)
		elif mode == "--ranged-flips":
			assert(choice.Sockets.OnStart == "chain_lightning")
		else:
			assert(choice.Sockets.During == "gravity_well" and fight.Damage.gravity_well > 0)
	if swapped:
		var trick = ride_log.Tricks["3"]
		assert(trick.Attempts > 0 and not trick.Sockets.is_empty())
		if mode == "--hold-grabs":
			assert(trick.Holds > 0 and trick.HoldSeconds > 0 and trick.Sockets.has("During"))
		elif mode == "--tap-grabs":
			assert(trick.Holds == 0 and trick.DuringAttacks == 0 and trick.Sockets.has("During"))
		print("Arena trick: ",trick)
	else:
		assert(fight.Damage.ice_lance > 0 and fight.Damage.chain_lightning > 0)
	print("Guardian %d: rider P%d, %d/%d deaths during fight, %.1f hull lost, %.2fs engaged, %.2fs away (%.2fs recovering), damage: %s" % [
		sector+1,power,fight.Deaths,ride_log.Deaths,fight.HullLost,fight.EngagedSeconds,fight.AwaySeconds,fight.RecoverySeconds,fight.Damage])
