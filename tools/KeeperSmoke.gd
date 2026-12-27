extends "res://tools/FirstFlightSmoke.gd"

# Settle ordinary areas by script, then ride each guardian route from the start.
const POWER := [130,180,245,315,400,500]

func run():
	var args = OS.get_cmdline_user_args()
	assert("--campaign" in args and "--ride-log" in args)
	var state = root.get_node("GameState")
	var fixture = load("res://tools/CampaignFixtures.cs").new()
	var upgraded = "--starter" not in args
	var ranged = "--ranged-flips" in args
	var compare = ranged or "--compare-flips" in args
	var sectors = POWER.size() if "--all-guardians" in args else 1
	for sector in sectors:
		assert(fixture.StageGuardian(state,sector,upgraded))
		var baseline = state.Power
		if compare: assert(state.Preset(1,"Store") == "Stored loadout 1.")
		await ride_signal(state,sector,upgraded,compare,ranged)
		assert(fixture.CheckStory(state,21))
		if sector == 0: assert(fixture.FirstSectorCleared(state))
		if compare:
			# Restore the baseline before surveying so the next sector gets
			# the same Power bands and cargo rolls as the control campaign.
			assert(state.Preset(1,"Use") == "Equipped loadout 1." and state.Power == baseline)
		if sector == POWER.size()-1:
			var saved = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
			assert(saved.CompletedMissionCount == 126 and saved.ProbeLaunchCount == 30 and saved.Prestige == 0)
	fixture.free()
	await finish("KEEPER SMOKE PASSED")

func equip_flip(state,sector,ranged):
	await tap(KEY_I)
	var kit = current_scene.get_node("Loadout")
	var category = kit.find_child("ItemFilter",true,false)
	category.select(2)
	category.item_selected.emit(2)
	if ranged:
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
		assert(spare.get_meta("category") == 2 and kit.find_child("TargetSlot",true,false).selected == 2)
		if ranged:
			var preview = kit.find_child("Comparison",true,false).get_node("Totals")
			assert(preview.find_children("*","Label",true,false).any(func(l): return l.text.contains("Ranged · ")))
		var id = spare.get_meta("id")
		print("Flip: +",gain," Power   ",spare.accessibility_name,"   ",spare.accessibility_description)
		await capture("guardian-flip-"+str(sector+1))
		var before = state.Power
		kit.find_child("Equip",true,false).grab_focus()
		await tap(KEY_ENTER)
		assert(state.Power == before+gain and kit.find_child("Slot4",true,false).get_meta("id") == id)
		assert(JSON.parse_string(FileAccess.get_file_as_string(SAVE)).TrickKeys["3"] == id)
	await tap(KEY_I)
	return gain > 0

func ride_signal(state,sector,upgraded,compare,ranged):
	change_scene_to_file("res://scenes/game/MissionTerminal.tscn")
	await scene_changed
	var swapped = compare and await equip_flip(state,sector,ranged)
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
	var ride_log = await ride_to_gate(false,swapped)
	assert(ride_log.Goal == "Boss" and ride_log.Area == 5 and ride_log.Sector == sector+1)
	assert(ride_log.Power == POWER[sector] and ride_log.RiderPower == power)
	var fight = ride_log.Boss
	assert(fight.MaxHealth == hp and fight.EngagedSeconds > 0)
	# On the regression seed, equal Power hides two different targeting rules.
	if compare and upgraded and sector == 0 and "--survey-seed=731" in OS.get_cmdline_user_args():
		assert(swapped and power == 167)
		var sockets = ride_log.Tricks["3"].Sockets
		if ranged:
			assert(sockets.OnStart == "chain_lightning")
		else:
			assert(sockets.During == "gravity_well" and fight.Damage.gravity_well > 0)
	if swapped:
		var flip = ride_log.Tricks["3"]
		assert(flip.Attempts > 0 and not flip.Sockets.is_empty())
		print("Arena flip: ",flip)
	else:
		assert(fight.Damage.ice_lance > 0 and fight.Damage.chain_lightning > 0)
	print("Guardian %d: rider P%d, %d/%d deaths during fight, %.1f hull lost, %.2fs engaged, %.2fs away (%.2fs recovering), damage: %s" % [
		sector+1,power,fight.Deaths,ride_log.Deaths,fight.HullLost,fight.EngagedSeconds,fight.AwaySeconds,fight.RecoverySeconds,fight.Damage])
