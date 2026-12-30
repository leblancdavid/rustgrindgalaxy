extends "res://tools/OffenseSmoke.gd"

# Fixed 60 Hz. Positions are aim points relative to the airborne test origin.
# Targets have 200 HP unless listed. Priority scores only the last target.
# Keep paired encounters identical except for the variable under test.
const TARGET = preload("res://tools/OffenseTarget.cs")
const PLAYER = preload("res://scenes/player/Player.tscn")
const SLOTS := ["Start", "During", "Complete"]
const RING := [Vector2(-28,0),Vector2(10,-30),Vector2(26,0)]
const CROWD := [Vector2(195,0),Vector2(213,48),Vector2(226,-44),Vector2(253,15)]
const LINE := [Vector2(90,0),Vector2(155,0),Vector2(240,0),Vector2(390,0)]
const DECOY := [Vector2(96,0),Vector2(220,-80)]
const HOST := [Vector2(120,0),Vector2(195,-60),Vector2(190,70),Vector2(210,18)]
# Preserve the original 32 cases in their original order for direct comparisons.
const CASES := [
	{"name":"Snap", "ticks":18, "at":[Vector2(210,0)], "label":"One enemy at 210 px, short opening"},
	{"name":"Duel", "ticks":240, "at":[Vector2(210,0)], "label":"Same enemy, time for delayed damage"},
	{"name":"Reach", "ticks":48, "at":[Vector2(390,0)], "label":"One distant flyer at 390 px"},
	{"name":"Sprint", "ticks":42, "at":[Vector2(315,0)], "ride":380, "label":"Ride at 380 px/s toward one enemy"},
	{"name":"Pursuit", "ticks":132, "at":[Vector2(255,0)], "ride":260, "travel":185, "hold":105,
		"label":"Chase at 260 px/s with room for a long hold"},
	{"name":"Overtake", "ticks":132, "at":[Vector2(255,0)], "ride":380, "travel":185, "hold":105,
		"label":"Same chase at 380 px/s, passing the target"},
	{"name":"Dodge", "ticks":48, "at":[Vector2(230,0)], "travel":200, "turn":3,
		"label":"A retreating enemy reverses course just after input"},
	{"name":"Charge", "ticks":60, "at":[Vector2(120,0)], "travel":-180,
		"label":"One enemy charges through the stationary rider"},

	{"name":"Line", "ticks":48, "at":LINE,
		"label":"Four in line, last one distant"},
	{"name":"Fan", "ticks":42, "at":[Vector2(170,0),Vector2(205,-90),Vector2(208,88)],
		"label":"Three flyers spread above and below the aim line"},
	{"name":"Bend", "ticks":40, "at":[Vector2(126,0),Vector2(151,-83),Vector2(83,-145)],
		"label":"Shallow bend, two flyers share a firing cone"},
	{"name":"Arc", "ticks":40, "at":[Vector2(105,0),Vector2(66,-91),Vector2(-30,-120)],
		"label":"Three flyers curving behind the rider"},
	{"name":"Crowd", "ticks":60, "at":CROWD,
		"label":"Four enemies clustered at range"},
	{"name":"Swarm", "ticks":36, "at":[Vector2(120,0),Vector2(146,-24),Vector2(172,0)],
		"hp":[6,6,6], "goal":"kills", "label":"Clear three 6 HP flyers before they scatter"},
	{"name":"Pack", "ticks":90, "at":[Vector2(96,104),Vector2(122,104),Vector2(148,104),Vector2(174,104)],
		"ground":true, "travel":-135, "hp":[6,6,6,6], "goal":"kills", "label":"Clear four 6 HP runners passing below"},
	{"name":"Host", "ticks":180, "at":HOST,
		"hp":[12,90,90,90], "label":"One 12 HP host with three 90 HP neighbors"},

	{"name":"Focus", "ticks":48, "at":DECOY, "wounded":40, "goal":"priority",
		"label":"Damage a 40/200 HP enemy past a healthy decoy"},
	{"name":"Cone", "ticks":42, "at":[Vector2(78,0),Vector2(102,-26),Vector2(118,29)],
		"label":"Several enemies close in front"},
	{"name":"Ring", "ticks":48, "at":RING,
		"label":"Surrounded at full hull"},
	{"name":"Risk", "ticks":48, "at":RING, "low_hull":true,
		"label":"Same ring at half hull"},
	{"name":"Frost", "ticks":48, "at":RING, "chill":true,
		"label":"Same ring with 2 s of chill already applied"},
	{"name":"Wide", "ticks":48, "at":[Vector2(-87,0),Vector2(0,-87),Vector2(87,0)],
		"label":"Surrounded at full hull, enemies 87 px out"},
	{"name":"Flyby", "ticks":60, "at":[Vector2(120,0)], "travel":-180, "ride":230,
		"label":"Ride into the same charge at 230 px/s"},
	{"name":"Clash", "ticks":60, "at":[Vector2(120,0)], "travel":-180, "ride":230, "low_hull":true,
		"label":"Same fast contact at half hull"},

	{"name":"Brake", "ticks":72, "at":[Vector2(80,0),Vector2(80,40),Vector2(80,-40)],
		"travel":-60, "goal":"delay", "label":"Hold back three advancing enemies, including stagger and knockback"},
	{"name":"Set", "ticks":70, "at":[Vector2(62,0),Vector2(62,57),Vector2(62,-57)],
		"follow":true, "pull":true, "label":"Group enemies for a fixed 30 px follow-up blast"},
	{"name":"Combo", "ticks":70, "at":[Vector2(195,0)], "follow":true,
		"label":"One enemy at 195 px with a guaranteed follow-up"},
	{"name":"Far", "ticks":70, "at":[Vector2(320,0)], "follow":true,
		"label":"Same follow-up with the enemy at 320 px"},
	{"name":"Below", "ticks":180, "at":[Vector2(0,104)], "ground":true,
		"label":"One stationary ground target under the board"},
	{"name":"Cross", "ticks":132, "at":[Vector2(175,104)], "ground":true, "travel":-135,
		"label":"A runner crosses below after the rider fires"},
	{"name":"Pass", "ticks":180, "at":[Vector2(25,104),Vector2(92,104),Vector2(170,104)],
		"ground":true, "ride":230, "label":"Ride over three ground targets"},
	{"name":"Inbound", "ticks":90, "at":[Vector2(390,0),Vector2(416,-24),Vector2(442,0)],
		"hp":[6,6,6], "goal":"kills", "ride":230, "travel":-105,
		"label":"Fire early and ride into the 6 HP flock from outside normal range"}
]

const SCREEN := [Vector2(95,0),Vector2(160,0),Vector2(186,30),Vector2(165,-83)]
const RUNNERS := [Vector2(140,104),Vector2(181,104),Vector2(235,104)]
const EXTRA := [
	{"name":"Flash", "ticks":18, "at":CROWD, "label":"Crowd with only 300 ms to hit the cluster"},
	{"name":"Surprise", "ticks":18, "at":RING, "label":"Ring with only 300 ms to respond"},
	{"name":"Convoy", "ticks":48, "at":CROWD, "travel":-180, "label":"Crowd flying toward the rider at 180 px/s"},
	{"name":"Reversal", "ticks":48, "at":CROWD, "travel":-180, "turn":4,
		"label":"Same convoy turns away four frames after input"},
	{"name":"Open", "ticks":60, "at":SCREEN, "label":"Four flyers in open air, one above the group"},
	{"name":"Cover", "ticks":60, "at":SCREEN, "wall":true,
		"label":"Same formation with a wall screening the two lower rear flyers"},
	{"name":"Runners", "ticks":80, "at":RUNNERS, "ground":true, "travel":-120, "hp":[18,18,18],
		"label":"Three 18 HP runners crossing the deck at 120 px/s"},
	{"name":"Patrol", "ticks":80, "at":RUNNERS, "ground":true, "travel":-120, "hp":[40,40,40],
		"label":"Same path with 40 HP ground enemies"},
	{"name":"Fragile", "ticks":180, "at":HOST, "hp":[18,90,90,90], "label":"Host at the 18 HP runner breakpoint"},
	{"name":"Sturdy", "ticks":180, "at":HOST, "hp":[20,90,90,90], "label":"Same host at the 20 HP flyer breakpoint"},
	{"name":"File", "ticks":48, "at":LINE, "hp":[20,20,20,20], "label":"Line with four 20 HP flyers"},
	{"name":"Zigzag", "ticks":48, "at":[Vector2(90,0),Vector2(155,-32),Vector2(240,32),Vector2(390,0)],
		"hp":[20,20,20,20], "label":"Same file with middle flyers 32 px off the line"},
	{"name":"Finish", "ticks":48, "at":DECOY, "wounded":59, "goal":"priority",
		"label":"Get past a healthy decoy to a 59/200 HP target"},
	{"name":"Threshold", "ticks":48, "at":DECOY, "wounded":60, "goal":"priority",
		"label":"Same target at exactly 30% HP"},
	{"name":"Tag", "ticks":70, "at":[Vector2(195,0)], "follow":true, "travel":24,
		"label":"Slow retreat, still inside the follow-up blast"},
	{"name":"Escape", "ticks":70, "at":[Vector2(195,0)], "follow":true, "travel":36, "miss":true,
		"label":"Retreat at 36 px/s, outside the blast unless slowed"}
]

# Jump trials start at takeoff. The deck lies 120 px below the reference point.
# Keep the enemies on the same clock even if the player presses late.
const SCRUM := [Vector2(-28,48),Vector2(10,25),Vector2(26,48)]
const JUMPS := [
	{"name":"Scrum", "ticks":96, "at":SCRUM, "label":"Jump through three close flyers"},
	{"name":"Hop", "ticks":96, "at":SCRUM, "charge":26, "label":"Same flyers, six fewer frames charging"},
	{"name":"Primed", "ticks":96, "at":SCRUM, "chill":true, "label":"Same full jump with two seconds of chill supplied"},
	{"name":"Hurt", "ticks":96, "at":SCRUM, "low_hull":true, "label":"Same full jump at half hull"},
	{"name":"Crossing", "ticks":96, "at":[Vector2(142,0)], "ride":150, "travel":-150,
		"label":"Pass a charging flyer near the apex at 300 px/s relative speed"},
	{"name":"Sweep", "ticks":96, "at":[Vector2(85,8),Vector2(117,-22),Vector2(132,37)],
		"label":"A close fan in front of the rider"},
	{"name":"Curve", "ticks":96, "at":[Vector2(105,28),Vector2(66,-63),Vector2(-30,-92)],
		"label":"Three flyers curving behind the jump"},
	{"name":"File", "ticks":96, "at":LINE, "label":"Four in line near the apex"},
	{"name":"Convoy", "ticks":96, "at":CROWD, "travel":-180, "label":"Four approaching flyers at 180 px/s"},
	{"name":"Turn", "ticks":96, "at":CROWD, "travel":-180, "turn":14,
		"label":"Same convoy reverses 14 frames after takeoff"},
	{"name":"Chase", "ticks":96, "at":[Vector2(210,0)], "ride":380, "travel":185,
		"label":"Jump at 380 px/s after a retreating flyer"},
	{"name":"Deck", "ticks":156, "at":[Vector2(60,104),Vector2(125,104),Vector2(190,104)],
		"hp":[90,90,90], "ground":true, "ride":230, "label":"Ride over three 90 HP heavies at 230 px/s"},
	{"name":"Host", "ticks":180, "at":HOST, "hp":[18,90,90,90], "label":"18 HP host in front of three 90 HP neighbors"},
	{"name":"Focus", "ticks":96, "at":DECOY, "wounded":40, "goal":"priority",
		"label":"Only the 40/200 HP enemy behind a healthy decoy scores"},
	{"name":"Solo", "ticks":210, "at":[Vector2(195,0)], "label":"Single target with time for corrosion"},
	{"name":"Assist", "ticks":210, "at":[Vector2(195,0)], "follow":true, "label":"Same target with a follow-up at 1.1 s"}
]

# Shift the target along the deck relative to takeoff. Never put the rider
# directly on the desired cast point: the jump and the trick have to reach it.
const PASSES := [
	{"name":"Ground", "ticks":180, "at":[Vector2(0,104)], "ground":true, "ride":225,
		"label":"Stationary ground target"},
	{"name":"Runner", "ticks":180, "at":[Vector2(0,104)], "ground":true, "ride":225, "travel":-105,
		"label":"Ground target running toward the rider at 105 px/s"},
	{"name":"Low", "ticks":180, "at":[Vector2(0,48)], "ride":225, "label":"Flyer 72 px above the deck"},
	{"name":"High", "ticks":180, "at":[Vector2(0,-8)], "ride":225, "label":"Flyer 128 px above the deck"},
	{"name":"Group", "ticks":180, "at":[Vector2(-26,48),Vector2(0,22),Vector2(26,48)], "ride":225,
		"label":"Three close flyers around the low flight path"}
]

func approaches(slot):
	var hold = 38 if slot == 1 else 3
	return [
		{"approach":"Coast","press":5,"hold":hold,"charge":32},
		{"approach":"Wait","press":15,"hold":hold,"charge":32},
		{"approach":"Brake","press":5,"hold":hold,"charge":32},
		# Leave room for the minimum grip and release even on a short hop.
		{"approach":"Low","press":5,"hold":16 if slot == 1 else 3,"charge":14}
	]

func trial(scene, slot, id, shift, attempt = {}):
	# A fresh player keeps all absolute timers at the same time origin even
	# when an entire sweep runs for more than an hour of simulated time.
	var parts = ["","",""]
	parts[slot] = id
	rider = PLAYER.instantiate()
	var jump = not attempt.is_empty()
	var positioning = attempt.has("approach")
	var brake = attempt.get("approach","") == "Brake"
	rider.position = start + Vector2(0,116) if jump else start
	if not jump: rider.GravityScale = .001
	current_scene.add_child(rider)
	kit.EquipGrab(rider,parts[0],parts[1],parts[2],false)
	if scene.get("low_hull",false): rider.TakeDamage(5)
	rider.GodMode = not jump
	var barrier
	if scene.get("wall",false):
		barrier = StaticBody2D.new()
		var wall = CollisionShape2D.new()
		wall.shape = RectangleShape2D.new()
		wall.shape.size = Vector2(8,80)
		barrier.add_child(wall)
		barrier.position = start+Vector2(128,0)
		current_scene.add_child(barrier)
	var mobs = []
	for i in scene.at.size():
		var mob = TARGET.new()
		mob.position = start + scene.at[i] + Vector2(shift,0)
		mob.MaxHealth = scene.hp[i] if scene.has("hp") else 200
		mob.OnDeck = scene.get("ground",false)
		mob.RespondToHits = scene.get("goal","") == "delay"
		mob.KnockbackResistance = 0 if mob.RespondToHits or scene.get("pull",false) else 1
		current_scene.add_child(mob)
		mobs.append(mob)
	await frames(12 if jump else 3)
	if jump:
		assert(rider.is_on_floor() and rider.GravityScale == 1)
		Input.action_press("ride_jump")
		await frames(attempt.get("charge",scene.get("charge",32)))
		Input.action_release("ride_jump")
	assert(get_node_count_in_group("mobs") == mobs.size())
	assert(get_first_node_in_group("player") == rider)
	assert(rider.CurrentHealth == (50 if scene.get("low_hull",false) else 100))
	if scene.has("wounded"):
		mobs.back().TakeDamage(mobs.back().MaxHealth-scene.wounded,rider)
	var before = mobs.map(func(m): return m.CurrentHealth)
	var center = mobs[0].position
	for mob in mobs:
		assert(mob.is_on_floor() == mob.OnDeck)
		if scene.get("chill",false): mob.Chill(2)
		mob.Travel = scene.get("travel",0)
		mob.velocity.x = mob.Travel
	rider.velocity.x = scene.get("ride",0)
	var press = attempt.get("press",0)
	var hold = attempt.get("hold",scene.get("hold",38) if slot==1 else 3)
	var release = mini(scene.ticks,press+hold)
	var shot = press + attempt.get("hit",0)
	var turn = scene.get("turn",0)
	var early = 0
	var touchdown = 0
	var landing_x = 0
	var setups = 0
	var interrupted = false
	for tick in range(1,scene.ticks+1):
		if tick == press+1: Input.action_press("trick_grab")
		await physics_frame
		if tick == release: Input.action_release("trick_grab")
		if jump:
			if tick == 1: assert(not rider.is_on_floor() and rider.velocity.y < 0)
			if not touchdown and rider.is_on_floor():
				touchdown = tick
				landing_x = roundi(rider.position.x-start.x)
			if brake:
				# Slow down just after takeoff and countersteer before landing.
				match tick:
					1: Input.action_press("ui_left")
					16:
						Input.action_release("ui_left")
						assert(rider.velocity.x < 150)
					46: Input.action_press("ui_right")
					61:
						Input.action_release("ui_right")
						assert(rider.velocity.x > 220)
			if positioning and tick == 66:
				# All grabs have finished and chill/mark are still live.
				for i in mobs.size():
					if mobs[i].HasSetup and mobs[i].CurrentHealth == before[i]: setups += 1
			if tick == shot and shot > press:
				interrupted = rider.IsGrabbing
				var hull = rider.CurrentHealth
				rider.ReceiveHit(1,null,true,false,false)
				assert(rider.CurrentHealth == hull-10 and not rider.IsGrabbing)
		if tick == turn:
			for mob in mobs:
				mob.Travel *= -1
				mob.velocity.x = mob.Travel
		if tick == press+18:
			for i in mobs.size(): early += before[i]-mobs[i].CurrentHealth
		if tick == 66 and scene.get("follow",false):
			for mob in mobs:
				if center.distance_to(mob.position) <= 30: mob.FollowUp()
	assert(rider.TrickStartSequence == 1 and not rider.IsGrinding)
	if jump:
		assert(touchdown > press and not rider.IsGrabbing)
	else:
		assert(not rider.is_on_floor())
	var damage = 0
	var kills = 0
	var tagged = 0
	var offset = 0.0
	for i in mobs.size():
		var left = mobs[i].CurrentHealth
		assert(left >= 0 and left <= before[i])
		damage += before[i]-left
		if left == 0: kills += 1
		if left < before[i]: tagged += 1
		offset += mobs[i].position.x - start.x
	var score = float(damage)
	match scene.get("goal","damage"):
		"kills": score = kills
		"priority": score = before.back()-mobs.back().CurrentHealth
		"delay": score = offset/mobs.size()
	var result = [score,damage,early,kills,tagged]
	if jump:
		var landed = rider.LastLandedComboSummary.contains(rider.LastStartedTrickName)
		assert(not (landed and interrupted))
		result.append_array([touchdown,"landed" if landed else ("interrupted" if interrupted else "crash")])
		if positioning:
			assert(landed and tagged+setups <= mobs.size(),str([scene.name,attempt,landing_x]))
			result.append_array([landing_x,tagged+setups])
	if barrier: barrier.queue_free()
	for mob in mobs: mob.queue_free()
	rider.remove_from_group("player")
	rider.queue_free()
	return result

func attempts(slot, shift, jumps):
	if not jumps: return [{}]
	var inputs = []
	# ±4 frames around a 38 or 49 frame hold. Taps play the minimum grip.
	for press in [1,5,9]:
		for hold in ([34,38,42,45,49,53] if slot == 1 else [3]):
			inputs.append({"press":press,"hold":hold,"hit":0})
			# Match each undisturbed center input to two actual projectile impacts.
			if shift == 0 and press == 5 and hold in [3,38,49]:
				for hit in [12,24]:
					inputs.append({"press":press,"hold":hold,"hit":hit})
	return inputs

func run():
	assert("--campaign" in OS.get_cmdline_user_args())
	assert(Engine.physics_ticks_per_second == 60 and DisplayServer.get_name() == "headless")
	await prepare_offense()
	# Keep the mission's physical deck. Park the original rider and skip
	# presentation and route events for these headless trials.
	current_scene.set_process(false)
	root.get_camera_3d().get_parent().process_mode = Node.PROCESS_MODE_DISABLED
	current_scene.get_node("Hud").process_mode = Node.PROCESS_MODE_DISABLED
	rider.process_mode = Node.PROCESS_MODE_DISABLED
	rider.remove_from_group("player")
	for mob in get_nodes_in_group("mobs"): mob.queue_free()
	await frames(3)
	var ids = kit.OffenseIds()
	var flags = OS.get_cmdline_user_args()
	var jumps = "--execution" in flags
	var center = "--center" in flags
	var positioning = "--positioning" in flags
	assert(not (jumps and positioning))
	var spacing = 24 if jumps else 8
	var shifts = [0] if center else [-spacing,0,spacing]
	var cases = JUMPS if jumps else CASES + EXTRA
	var path = "user://offense-execution" if jumps else "user://offense"
	if positioning:
		cases = PASSES
		shifts = [150] if center else range(0,301,15)
		path = "user://offense-positioning"
	path += "-center.csv" if center else (".csv" if jumps or positioning else "-benchmark.csv")
	var output = FileAccess.open(path,FileAccess.WRITE)
	assert(output != null and ids.size() > 0)
	var inputs = []
	for slot in SLOTS.size():
		for shift in shifts:
			var conditions = approaches(slot) if positioning else attempts(slot,shift,jumps)
			for attempt in conditions:
				inputs.append([slot,shift,attempt])
	var expected = cases.size()*inputs.size()*ids.size()
	var header = ["case","description","goal","frames","slot","shift","ability","score",
		"control","damage","damage_300ms","kills","targets_hit"]
	if jumps: header.append_array(["touchdown","outcome","charge","press","hold","hit"])
	if positioning:
		header.append_array(["touchdown","outcome","landing_x","affected","charge","press","hold","approach","targets"])
	header.append("expected_rows")
	output.store_csv_line(PackedStringArray(header))
	var count = 0
	for scene in cases:
		for input in inputs:
			var slot = input[0]
			var shift = input[1]
			var attempt = input[2]
			var blank = await trial(scene,slot,"",shift,attempt)
			var follow = scene.get("follow",false) and not scene.get("miss",false)
			assert(blank[1] == (20 if follow else 0))
			for id in ids:
				var result = await trial(scene,slot,id,shift,attempt)
				var row = [scene.name,scene.label,scene.get("goal","damage"),scene.ticks,SLOTS[slot],
					shift,id,snappedf(result[0]-blank[0],0.01),snappedf(blank[0],0.01)]
				row.append_array(result.slice(1))
				if jumps: row.append_array([scene.get("charge",32),attempt.press,attempt.hold,attempt.hit])
				if positioning:
					assert(result[5] == blank[5] and result[7] == blank[7] and blank[8] == 0)
					row.append_array([attempt.charge,attempt.press,attempt.hold,attempt.approach,scene.at.size()])
				row.append(expected)
				output.store_csv_line(PackedStringArray(row))
				count += 1
		print(scene.name,": ",count," comparisons")
	output.close()
	assert(count == expected)
	print(ProjectSettings.globalize_path(path))
	await finish("OFFENSE BENCHMARK PASSED")
