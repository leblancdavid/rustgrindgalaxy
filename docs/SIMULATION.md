# Balance simulations

These tools model the [3D campaign](CAMPAIGN_LOOP.md#current-build). A simulated failure ends the attempt. In a live mission, a destroyed rider can respawn, lose half the carried resources and still extract. Verify physical landings, repeat timing, weather and route traversal in [live playtests](GAMEPLAY_REVIEW.md#verification-and-remaining-playtests).

Run from the repository root with the game's .NET SDK. The console project references the game assembly directly. It uses in-memory builds and never opens a save or starts Godot.

```sh
dotnet run --project tools/Simulation
dotnet run --project tools/Simulation -- 2500 731 baseline.csv
dotnet run --project tools/Simulation -- 1 972
dotnet run --project tools/Simulation -- --prices 2500 731 prices.csv
```

Arguments are **runs per strategy**, **first seed**, and optionally a new CSV path. The default is 2,500 seeds starting at 731 for each of eight strategies. Put `--prices` first for the [price comparison](#price-comparison). CSV output refuses to overwrite existing files. Replay any row with its seed and one run; compare the same strategy. Keep the code revision and .NET version alongside results.

## Reading the results

`PowerBench` feeds ten consecutive starts into the live `TrickSequence` without a landing. With equal base hits, the old uncapped decay delivered 1.998 full hits in total. The 25% floor delivers 3.5, including when two keys share one module. Alternating two different modules delivers 10. Landing between uses also restores full power. This isolates the repeat multiplier. Actual damage depends on completed tricks, sockets and target contact. The campaign forecast does not use these totals.

`PowerBench.cs` compares live `Campaign.Rating` with a separate 20-second starter-kit benchmark. One Ice Lance completion is possible every two seconds. Short jumps allow only 0.6 seconds. Ideal flip DPS divides hit damage by authored execution time after tuning, with no recovery. Incoming hits alternate projectile and contact, each for 20% of max HP. Hardlight triggers on two rail entries and absorbs one hit each. Effective HP divides capacity by the fraction of damage taken, with prevention capped at 75%. The window continues after nominal death. This gives 111.1 starter EHP; the older design example assumed smaller shields.

`Campaign.Rating` compares the best aerial attack at equal airtime. It counts each host’s strongest attack at full strength and additional attacks at half strength. Grind and Ultimate attacks contribute 20% and 6% of their estimated output. The benchmark checks these relationships, duplicate bindings and the absence of offensive sockets. A starter Ice Lance deals 25 to one target for 12.5 DPS at one completion every two seconds. Tuning Kickflip from −2 to +2 keeps Power at 100 and ideal DPS at 50. In the 0.6-second window, completions fall from ten to zero.

The **Rider gear** benchmark adds three Common pieces to that kit. A level 11 Azure Visor scales +10% Flip damage to +12%, taking Ice Lance to 28 damage and the fixed two-second cycle to 14 DPS. A level 1 Cinder Hull adds 10% max HP, raising effective HP to 122.2. A level 1 Solar Board adds 12% Flip speed. Together the Visor and Board raise ideal flip DPS to 62.72. These are controlled rolls; the campaign forecast uses random finds.

## Offensive ability checks

[OffenseSmoke.gd](../tools/OffenseSmoke.gd) uses the mission combat code on a seeded route with controlled targets. It equips a common Nose grab at 100 output with neutral passives. A Start socket fires at full power. The first During pulse fires at grip. These are HP removed per enemy, including whole-HP rounding:

| Setup | Damage observed |
|---|---|
| Three enemies around the rider, with only the middle one in jump range of the last | Chain Lightning 15, 11, 8; Halo Blades 21, 0, 0. The first held lightning pulse deals 5, 3, 2. Two pulses total 12, 9, 6. |
| Four airborne targets in line at 90, 155, 240 and 390 px | Ice Lance 25, 10, 10, 0; Prism Beam 18 each; Halo Blades 21, 21, 21, 0. |
| Targets at 90 and 330 px in the same cone | Flamethrower 26 and 13 on Start. Over four held ticks, Flamethrower dealt 26 and 13; Prism Beam dealt 22 each. |
| A target moves clear of the predicted impact point, another stays nearby | Cinder Mortar 0 and 22 after 0.25 s. The first held shell deals 7 per enemy. |
| Target inside 40 px, grab held for 20 frames → 38 frames | Blast Furnace 11 → 26, Halo Blades 12 → 29. Blast Furnace reaches 45 by frame 49. |
| Jump at 225 px/s, tap 5 or 15 frames after takeoff, Start socket | On the same ground enemy 150 px ahead, Chain Lightning dealt 15 either way, Flamethrower 25 either way and Caustic Wake 0 → 47. Against a raised target 120 px ahead, Blast Furnace went from 0 → 22. |
| Full jump, Shatter on Nose grab, press five frames after takeoff | Release at 46 frames: chill only. At 47–49: 71 damage and a perfect landing. At 50: 71 damage and a crash. A hit after 12 frames cancels the detonation. |
| Spore Bloom hits a fresh 18 HP runner or 20 HP flyer | The runner dies and spreads corrosion. The flyer has 2 HP left and has yet to spread it. |
| Rider directly above a stationary enemy | Caustic Wake 15 on a flyer during the fall, 55 on the ground through the last of three overlapping strips, 4 for a late crossing. |
| Same close target at full and half rider hull | Void Rupture 20 and 36. |
| Most wounded enemy at 60/200 and 50/200 HP | Executioner 18 and 45. The bonus requires less than 30% HP. |

**[During buildup](TRICK_SUBMODULES.md#during-buildup):** Run `godot --headless --fixed-fps 60 --quit-after 6500 --script res://tools/ChannelSmoke.gd -- --mission-smoke --campaign`. [ChannelSmoke](../tools/ChannelSmoke.gd) uses an unobstructed target at 100 output and checks the HUD's progress against actual hits. With extended airtime, Ice Lance takes 8, 20, 34, 50 and 68 cumulative HP from grip through 1.20 s. At normal gravity, the 18 full-charge input pairs from the [jump report](OFFENSE_EXECUTION.md#release-windows) yield 15 clean landings. All 15 get at least two pulses and six get three. At the previous 0.75 s interval only one of those 15 holds lasted long enough for a second pulse.

On a moving 50-50, six Ice Lance pulses across two linked spans take 59 whole HP through two seconds of green balance. With maximum buildup, sustained damage against the same target is `25 × 0.35 × 1.25 / 0.40 = 27.34 HP/s` before other bonuses. The previous rhythm averaged `25 × 0.80 / 0.75 = 26.67 HP/s`. These rates exclude the initial hit and assume the enemy stays in range. The test holds the needle in amber and red, stops for three intervals, rolls below the speed threshold, resumes, then jumps off.

The distance test links two spans across a 12 px gap. Velocity Cannon stays silent after 99 px of rail travel and fires at 100 px, even when the last pixel is the end of the rail. A separate run subtracts ordinary rail charging to verify that Dynamo earns a buildup bonus on its first trigger and stops at 12% extra charge for the whole grind.

**Tap and hold:** [ChannelSmoke](../tools/ChannelSmoke.gd) taps Nose grab twice for two frames each, then holds a third press through the first release. The first grab fires Chain Lightning on Start, Ice Lance at grip and Prism Beam after release. Only one follow-up starts, at half power. A projectile on frame 15 (grip) or 25 (release) cancels the finish. [TechniqueSmoke](../tools/TechniqueSmoke.gd) checks hand contact and completion timing across the grab catalog, including grabs with an empty During socket.

**Repeated movement and immunity:** These are individual 60 Hz mission checks on seed 731 with test equipment. [ChannelSmoke](../tools/ChannelSmoke.gd) and [SocketSmoke](../tools/SocketSmoke.gd) check the underlying limits.

| Input | Before safeguards | With safeguards |
|---|---|---|
| Full jump holding right. Alternate level 1 Nose grab with Blast Lift and Tail grab with Updraft on Start. Press for two ticks every 15 ticks. | Extracted after 1,202 m without landing. | Returned to the deck after 1.47 s and 17.6 m. |
| Same inputs with Vector Jets and Blast Lift, both at module level 5 and chip rank 5. | Peak horizontal speed 286.7 m/s. | Peak 21.2 m/s including momentum. Returned to the deck after 34.8 m. |
| Make six short hops in succession with a test Ollie carrying 1.4× Evasive Lift. | Guaranteed evasion lasted through all six hops. | Some hops are exposed. Flash Step cannot start during Evasive Lift’s recovery. |
| Overclock finishes with four targets in Frost Nova range. | A full meter on three successive finishes. | Each target lost 60 HP. The meter stayed empty. |
| Start a jump with 40% of Overclock left. Land four speed-tuned Near edge grabs and use Flash Step on Overclock’s finish. Inject a projectile hit each physics tick through three reactivations. | All 750 hits blocked. | Recovery delayed each reactivation. Across 882 hits, 60 ticks had neither evade nor immunity, and the rider lost 27 HP. |

**Scrap Keeper with trick-specific bonuses:** On survey seed 731, the [comparison pilot](GAMEPLAY_REVIEW.md#first-guardian-comparison) selected an earned spare for key 3, then followed it with the introductory Nose grab on key 2. The fixture compares the saved spares and equips the chosen item through the normal inventory grid.

| Key 3 and approach | Rider Power | Fight time including retreats | Damage to the 390 HP guardian |
|---|---:|---:|---|
| 540 shove-it, early | 170 | 14.02 s | 257 Cinder Mortar, 120 Chain Lightning, 13 board |
| Corkscrew, early | 173 | 26.98 s | 139 Gravity Well, 237 Chain Lightning, 14 board |
| Corkscrew, steer closer and start later | 173 | 16.32 s | 224 Gravity Well, 99 Chain Lightning, 67 board |
| Nose grab, tap | 171 | 18.89 s | 390 Chain Lightning |
| Nose grab, hold | 171 | 16.83 s | 390 Chain Lightning |

The two grab rides use the mandatory grip and 0.30 s pulse interval. The earned Nose grab carried Judgment Mark on During. Ten taps completed ten grips totaling 2.17 s and produced ten casts. Seven longer grips totaling 4.07 s produced 14 casts. Both pilots lost 48 hull and survived. The log credits mark damage to the attack that detonated it. The flip examples and longer multi-seed comparisons below come from earlier runs.

These are individual scripted rides. Steering closer also made board strikes easier. Use the [offense tables](TRICK_SUBMODULES.md#choosing-an-attack) to compare all 18 abilities. The campaign model uses Power and cannot predict enemy alignment, time spent on a strip or opportunities to trigger a mark. The multi-seed ride comparisons below predate this offensive tuning pass.

## Situational benchmark

**Timing change:** The published coverage, positioning and execution tables below predate the mandatory grip. At 60 Hz a base Nose grab now spends 6 steps reaching, 14 gripping and 8 releasing, even if the button is released after three steps. Complete can no longer hit inside a 300 ms window. Use the rerun commands below for new comparisons.

**[Open the coverage report](OFFENSE_BALANCE.md)** to see the strengths and weaknesses of all 18 attacks. Start with the overview, then look up the [encounter](OFFENSE_BALANCE.md#encounters) and the actual scores for [Start](OFFENSE_BALANCE.md#start), [During](OFFENSE_BALANCE.md#during) or [Complete](OFFENSE_BALANCE.md#complete). Each column asks a separate question. For example, can the rider clear a flock before it scatters, or keep three enemies from closing in?

**[Check positioning](OFFENSE_POSITIONING.md)** to see how easily a rider can reach an enemy with each effect and what extra damage a careful approach earns. **[Check timing and interruptions](OFFENSE_EXECUTION.md)** to compare the best successful attempt with damage across early and late inputs. Both use the live jump and landing code.

### Run a comparison

From the repository root, with Python 3.10+ and Godot 4.6 .NET:

```sh
dotnet build
python -B tools/OffenseReport.py --godot godot --center
python -B tools/OffenseReport.py --godot godot -o docs/OFFENSE_BALANCE.md
python -B tools/OffenseReport.py --godot godot --positioning -o docs/OFFENSE_POSITIONING.md
python -B tools/OffenseReport.py --godot godot --execution -o docs/OFFENSE_EXECUTION.md
```

The first run previews the central position. The next three refresh the controlled, positioning and timing reports. Add `--center` to either jump mode to preview one distance. Use the path to the console executable in place of `godot`, or omit `--godot godot` to use `GODOT` or the executable on PATH. Without `-o`, the report goes beside the CSV in Godot's user data directory. The [runner](../tools/OffenseReport.py) prints both paths and checks for engine errors and incomplete data. Run each command separately from the smoke suite because they share the smoke save. `python -B tools/OffenseReportTest.py` checks scoring on synthetic attempts without launching Godot.

Preserve `user://offense-benchmark.csv`, `user://offense-positioning.csv` and `user://offense-execution.csv` before rerunning to keep individual trials. Previews use separate `-center.csv` files. Rebuild any report from saved data with `python -B tools/OffenseReport.py --csv path/to/copy.csv`. For a direct run, use `godot --headless --fixed-fps 60 --quit-after 1000000 --script res://tools/OffenseBenchmark.gd -- --mission-smoke --campaign`. For positioning append `--positioning` and allow 6,500,000 frames. For timing append `--execution` and allow 5,000,000 frames. Require `OFFENSE BENCHMARK PASSED`.

### What the tests measure

- [OffenseBenchmark.gd](../tools/OffenseBenchmark.gd) reads the offense catalog and presses the actual Nose grab input on the opening deck of replay seed 731. Every trial starts with a fresh player, 100 output and one attack. The fixture removes passive rolls from all bindings. Targets shift together by −8, 0 or +8 px horizontally. Each encounter, trigger and shift also runs once with that socket empty.
- The window starts on **input**. Start and Complete use a three-frame tap. During holds for 38 frames, or until the window closes. Pursuit and Overtake hold for 105 frames to exercise repeated pulses, traveled distance and the grip ramp. A late hit outside the window earns nothing. Compare within a trigger; tap and hold occupy the rider for different lengths of time.
- [OffenseTarget.cs](../tools/OffenseTarget.cs) uses the game's enemy damage, status and motion code with scripted paths and no loot. Its named collision shape puts the feet 16 px below the aim point for ground effects. Shots normally face 200 HP targets with full knockback resistance. **Brake** allows stagger and knockback and measures mean horizontal distance held back against the empty grab. **Set** allows the well to pull enemies into a fixed blast. **Frost** supplies two seconds of chill up front, so compare it with **Ring** before crediting the payoff.
- Most scores are HP removed, capped at the HP available. **Focus**, **Finish** and **Threshold** score only the wounded target. **Swarm**, **Pack** and **Inbound** count kills. **Combo**, **Far**, **Set**, **Tag** and **Escape** apply a 20 HP follow-up within 30 px of the first target's initial position at 1.1 s. Subtracting the empty grab's contribution leaves the attack's own damage, including extra enemies caught or a mark detonated. The empty grab misses in **Escape**.
- The CSV keeps that net `score`, the raw `control` score, damage in the first 300 ms (`damage_300ms`), and three totals through the end of the window (`damage`, `kills`, `targets_hit`). Those totals include the follow-up. Check them when similar scores hide differences in speed, targeting or overkill.

### How to use the results

Use 85% of the best positive score **at each position** as a starting definition of competitive. A weak result is below half at every position. Review attacks with no competitive case, only shared leads, broad coverage on one trigger, or a rival that always matches or beats their score. These thresholds are design choices. Changing them affects the report only. Keep [OffenseSmoke](#offensive-ability-checks) for exact mechanical expectations.

Keep `CASES` as the original 32 encounters in order. Add paired controlled cases to `EXTRA`, positioning setups to `PASSES` or timing setups to `JUMPS`. Change one factor such as speed, range or time available. Run the same cases on both versions. Look for a gain in the intended situation, a retained weakness elsewhere and a viable alternative for the player. Confirm the trade on matching [guardian rides](GAMEPLAY_REVIEW.md#first-guardian-comparison) and in Practice.

The controlled test keeps the rider airborne at very low gravity and prevents incoming damage. This isolates what a socket can do when the opportunity exists. The jump tests below add airtime limits, steering, varying inputs and incoming hits. All use scripted targets. They cannot estimate how often a formation occurs, how players distribute their inputs or how other trick hosts, passives and synergies affect a build.

### Positioning difficulty

The [positioning report](OFFENSE_POSITIONING.md) asks two questions: **Can I hit without changing my ride? What do I gain by lining up the trick?** Test all 18 attacks on all three triggers. At 225 px/s the rider jumps past a ground target, an approaching runner, a low flyer, a high flyer or three close flyers. Each starts 0–300 px ahead, in steps of 15 px. Every target starts at 200 HP. The test gives all attacks clear sight and a three-second observation window from takeoff. Positions are sampled equally within common targeting range.

- **Coast** takes a full jump and presses five frames after takeoff. The rider uses no steering or correction. **Wait** delays the grab by ten frames. **Brake** steers left for 15 frames and countersteers for 15 frames before landing. The rider touches down 180–181 px ahead, compared with 242 px on Coast. The **short hop** now uses 14 frames of charge and travels 141 px. The former 12-frame jump lands before release finishes. For During, hold for 16 frames on the short hop and 38 on the other paths. Every scored attempt must complete and land the grab.
- **Connect** counts a hit, a first chill or a mark on at least one target. Firing into empty space earns nothing. Check `affected` alongside `targets_hit` in the CSV. The fixture reads setup effects on frame 66, after the grab and before expiry. A fresh Shatter can chill and Judgment can mark without dealing damage. **Strong** counts Coast positions that deliver at least 85% of the best damage for the attack on that setup, across all distances and approaches.
- **Reachable** lets the rider choose an approach for each distance. This is an upper bound with advance knowledge. The **planned damage** test demands more tolerance: choose one approach and one takeoff distance, then average that attempt and the two samples on either side, counting misses as zero. A 30 px error in either direction corresponds to about 0.13 s of travel against a stationary target. [What lining up earns](OFFENSE_POSITIONING.md#what-lining-up-earns) also compares exact placement, ±15 px and ±60 px with Flamethrower and Chain Lightning given the same freedom to line up.
- **Timing still matters.** On a full jump, the latest safe release in the Nose grab checks is frame 54 after takeoff. A 38-frame hold on Coast releases on frame 43, leaving 11 frames to spare. Wait releases on frame 53, with only one to spare. The positioning test assumes the player can make each input. See the [jump report](OFFENSE_EXECUTION.md#release-windows) for missed releases.
- For a balance review, look for a close attack or downward drop that needs a narrow approach and still loses to automatic targeting in its intended situation. Check single targets, groups, time to impact, status effects and interruption risk before tuning. A narrow window with a clear payoff is a reason to preserve the payoff. The chance of contact damage, terrain hazards and the cost of getting into position between enemies still need human playtests.

**Stationary ground target, Start socket.** All 21 takeoff distances count in the Coast average. The final column gives the best five-position average and the intended takeoff distance, with the same allowance for error on every attack.

| Attack | Coast hits | Coast mean HP | Best individual hit | Planned mean HP and approach |
|---|---:|---:|---:|---|
| Chain Lightning | 21/21 | 15 | 15 | 15, Coast at 30 px |
| Flamethrower | 21/21 | 22.4 | 26 | 26, Coast at 90 px |
| Blast Furnace | 7/21 | 9.4 | 33 | 33, short hop at 30 px |
| Caustic Wake | 9/21 | 21.7 | 70 | 57.2, Brake at 45 px |

Blast Furnace averages less than half of Flamethrower’s damage on an ordinary pass, then beats it by 7 HP with the right hop. At ±60 px of takeoff error, the advantage flips: Blast Furnace averages 23.2 and Flamethrower still averages 26. Caustic Wake averages 50.6 even at ±60 px if the enemy stays on the strip. Compare the [runner and flyer results](OFFENSE_POSITIONING.md#start) before extending these conclusions to other targets.

**Across all five setups**, lining up the trick changed the damage leader in [11 of 15 comparisons](OFFENSE_POSITIONING.md#leaders-by-setup) at ±30 px, falling to 7 of 15 at ±60 px. Flamethrower and Chain Lightning each connected on all 105 unsteered passes per trigger. On Start, Flamethrower reached 85% of its own peak on 66 of those passes; Chain Lightning did so on all 105. Against all four single targets, Acid Spit led the ordinary pass on Start and Complete. On During, Flamethrower led with 24.2–25.1 HP. Lining up the hold let Caustic Wake lead against ground targets and Static Discharge against flyers.

**Review held Halo Blades first.** Its orbit connected on 29 of 105 ordinary passes and reached 85% of its own peak on two. Even with a planned approach it lost to Flamethrower on all five setups. Against the three close flyers it averaged 28.8 HP with ±30 px of error, compared with 66.8 from Flamethrower. Sustained contact can reverse this: in the controlled **Ring** encounter, Halo Blades dealt 87 to Flamethrower’s 26. On the **Hop** jump their landed means were 52.5 and 28.6. Check whether players can stay close long enough to earn the extra damage before adjusting the orbit. Halo Blades on Start and Complete fires a ranged fan and connected on all 105 passes.

### Execution difficulty

The [jump report](OFFENSE_EXECUTION.md) uses the mission's jump charge, normal gravity, grip, release, damage and landing code. It starts the encounter clock at **takeoff**. The rider cannot delay approaching enemies by pressing later. Each of the 16 setups gets an empty grab and each offense in each trigger. The full sweep has 23,040 comparisons and 1,280 controls.

Using the landed mean changed the leader in 13 of 48 matchups: three on Start, six on During and four on Complete. Against a lone target in **Solo**, held Flamethrower peaked at 39 but averaged 18.8 with landings. Ice Lance peaked at 34 and led with 22.7 on average. With a follow-up in **Assist**, Judgment Mark led with 28.

**When to release:** In **Solo**, holding Ice Lance for 42 frames produced 20 HP and nine clean landings across the sampled press times and positions. At 45 frames the third pulse raised damage to 34 HP with all nine landings still clean. Waiting to frame 49 or 53 kept damage at 34 but reduced clean landings to six and three. Watch the pulse strip and leave enough time for the grab's release.

| Variable | Values at 60 Hz |
|---|---|
| Jump charge | 32 frames for a full jump; 26 in **Hop** |
| Position | Shift the formation horizontally by −24, 0 or +24 px |
| Press after takeoff | 1, 5 or 9 frames |
| Start and Complete | Tap for 3 frames; the grab continues through grip and release |
| During | Aim for 38 or 49 frames; release 4 frames early, on time or 4 frames late |
| Interruption | Repeat the centered 5-frame press at each intended duration with a projectile impact 12 or 24 frames after input |

**Peak** is the best result that completed and landed the grab. For each intended duration, sum the scores on landed grabs and divide by every attempt at that duration, including misses and crashes. The higher of the two During averages is the **landed mean**. This lets the rider choose a shorter hold for an early burst or commit to a late pulse. Each choice faces the entire set of timing and position variations. An attack that requires precision can justify a high peak when few attempts deliver it.

**Raw mean** keeps damage even on a crash. Check it alongside the landed mean: losing the combo does not refund enemy HP. In [Hold timing](OFFENSE_EXECUTION.md#hold-timing), the near-peak count measures how often the rider lands and reaches 85% of that attack's own peak in its example encounter. The [full tables](OFFENSE_EXECUTION.md#all-scores) compare against the best landed mean among all attacks for the same encounter and trigger.

**Interruption** is a separate matched comparison. The fixture calls the rider's projectile hit handler directly, verifies a 10 HP loss and checks whether the hit canceled the grab. A launched shell, stored charge or ongoing corrosion can still pay off. The report gives these attacks credit for actual damage. This test does not assign a probability to getting hit. In the CSV, `press` and `touchdown` are frames since takeoff; `hold` and `hit` are frames since pressing. `hit = 0` means no impact. `outcome` distinguishes `landed`, `crash` and `interrupted`. The 300 ms damage window still starts at input.

**Close-range example:** Jump through the same three flyers. A 32-frame charge brings the rider back down on frame 63. With 26 frames of charge, touchdown comes on frame 56. The table counts successful grabs scoring at least 85% of the attack's own peak across all 54 combinations of timing and approach. Means use the indicated hold with its 27 variations.

| During | Setup | Peak on a landing | Near peak | Hold | Raw mean | Landed mean |
|---|---|---:|---:|---:|---:|---:|
| Blast Furnace | Scrum | 125 | 14/54 | 38 | 62.8 | 62.8 |
| Blast Furnace | Scrum | 125 | 14/54 | 49 | 113.4 | 75.4 |
| Shatter | Scrum | 213 | 9/54 | 49 | 142 | 71 |
| Shatter | Hop | 0 | 0/54 | 49 | 115.7 | 0 |
| Shatter | Primed | 129 | 45/54 | 38 | 129 | 129 |

Blast Furnace gets a third pulse with the longer hold. It earns 12.6 extra HP on the landed mean, even counting nine crashes in 27 attempts. For Shatter the second pulse is essential against fresh targets. On the shorter jump every damaging Shatter hold crashed. Supplying chill up front lets Shatter detonate at grip. That row gives the rider the setup for free; account for the earlier attack or a second socket when judging the payoff.

### During pulse tuning

In the [48-case sweep](OFFENSE_BALANCE.md#review-flags), all 54 attack and trigger combinations reached 85% of the leader in at least one setup. **51** led outright. Held Blast Furnace, Acid Spit and Ice Lance were competitive without an outright win. Held Flamethrower reached the threshold in 20 of 48 cases. The fixed 38-frame hold in most cases gives ordinary attacks two pulses. Check the [longer holds](OFFENSE_EXECUTION.md#hold-timing) and the shorter **Snap** window before changing damage.

Repeated pulses from one hold can strengthen a pending effect up to one full application. In **Host**, two Spore Bloom hits killed the 12 HP host and spread 14 damage to each neighbor for 54 total. In **Combo**, two Judgment Mark pulses added 28 HP to a single follow-up. A third pulse on the same enemy reaches the 35 HP cap at base output. A follow-up is still required.

### Base attack tuning

The following two sections record the earlier 0.75 s grab tests. For the current 0.30 s results, use [During pulse tuning](#during-pulse-tuning) and the [coverage report](OFFENSE_BALANCE.md).

The same 32 encounters, three triggers and three placements produced 5,184 measurements and 288 empty-socket controls per run. Before tuning, **51 of 54** attack and trigger combinations were competitive and **46** led outright somewhere. After tuning, **54 of 54** were competitive and **52** led outright. Every attack led outright on at least one trigger in both runs. Removing the remaining starter passives left all 5,184 measurements unchanged. An independent center run matched all 1,728 center trials.

- **Held Flamethrower** fell from 16 competitive encounters to 11, and from nine outright wins to two. It still leads against groups in a close cone. Against a distant line, Prism Beam keeps its damage and reaches the fourth target.
- **Held Chain Lightning** now reaches a third target. In **Arc**, damage across the three flyers rose from 21 to 27. Flamethrower hit one for 26, down from 31.
- **Held Halo Blades** previously dealt 195 to the three enemies in **Ring** during a 38-frame hold. Smaller, more frequent cuts now total 87. Blast Furnace went from 75 to 78. With chill already applied, Shatter wins with 129. On fresh targets the same short Shatter hold deals zero.
- **Held Velocity Cannon** fired more bolts at higher speeds and each bolt also hit harder. Reducing the damage bonus per bolt brought the **Overtake** total from 170 to 152. It still wins that fast chase. Ice Lance wins the slower one.
- **Spore Bloom** now kills an 18 HP runner on Start or Complete, spreading corrosion immediately. A fresh 20 HP flyer survives. During still needs a wounded host or a follow-up against either one.

The two combinations without an outright win in the original 32 lead on **early damage**. In **Crowd**, Cinder Mortar on Start dealt 88 by 300 ms, ahead of Gravity Well at 40. After a second the well reached 100. In **Ring**, held Blast Furnace had already dealt 78 by 300 ms, against 36 from Halo Blades. Compare `damage_300ms` with `damage` in the CSV when enemies might escape or interrupt the rider.

### Expanded encounters

The 48-case run kept every original measurement unchanged and added 2,592 comparisons and 144 empty grabs. **Flash** and **Surprise** turn the two 300 ms snapshots above into explicit objectives. All 324 scores matched the original snapshots. The longer **Convoy** also gave Cinder Mortar on Start a win. With these cases all 54 combinations lead somewhere, with the same damage settings. This tells us the choice of situations affects coverage.

Held Flamethrower reached the competitive threshold in eight of the 16 additions, bringing its count to 19 of 48. Several of those additions put enemies close together in front of the rider. Check the [jump results](OFFENSE_EXECUTION.md#during) and actual approach angles before treating those wins as evidence for a damage change.

### Changing one condition

These examples use the same equipment and show mean HP removed across three positions. For a follow-up, the numbers exclude the follow-up's own damage.

| Trigger | Change | First result | Second result |
|---|---|---|---|
| Start | Short opening → four seconds on the same target | Ice Lance 25, Acid Spit 10 | Ice Lance 25, Acid Spit 37 |
| Start | Shallow bend → arc reaching behind the rider | Halo Blades 42, Chain Lightning 34 | Halo Blades 21, Chain Lightning 34 |
| During | Chase at 260 → 380 px/s | Ice Lance 85, Velocity Cannon 91, Flamethrower 83.3 | Ice Lance 85, Velocity Cannon 152, Flamethrower 94.3 |
| During | Follow-up at 195 → 320 px | Flamethrower 20, Judgment Mark 28 | Flamethrower 13, Judgment Mark 28 |
| Start | Enemy stays on the acid → crosses the strip late | Caustic Wake 55 | Caustic Wake 12 |
| Start | Approaching convoy → reverses four frames after input | Cinder Mortar 88 | Cinder Mortar 0 |
| Start | Open air → wall screening two flyers | Flamethrower 69.3, Chain Lightning 34 | Flamethrower 26, Chain Lightning 15 |
| Start | Host health 18 → 20 HP | Spore Bloom 72, Halo Blades 60 | Spore Bloom 18, Halo Blades 62 |
| During | Four 20 HP flyers in line → two moved 32 px off the line | Prism Beam 80, Flamethrower 55 | Prism Beam 40, Flamethrower 55 |
| Start | Priority target at 59 → 60 HP out of 200 | Executioner 45, Halo Blades 21 | Executioner 18, Halo Blades 21 |
| Start | Retreat just inside → just outside the follow-up blast | Judgment Mark 35, Ice Lance 25 | Judgment Mark 0, Ice Lance 25 |

Check the spread as well. Held Caustic Wake dealt 111, 117 and 82 in **Pass** at −8, 0 and +8 px. It led at all three placements, but the centered result alone overstates what a rider can expect from a slightly different line.

**Static Discharge** led against a charging enemy. Its stored charge was the only Start attack that cleared all three flyers in **Inbound**, where the closest flyer starts 390 px away. On Complete, five attacks cleared the flock at every position.

**Timing check:** With three fresh targets inside the inner **Ring**, compare the same holds under reduced gravity. Damage totals include the grip ramp and whole-HP rounding on each target.

| During, three fresh targets | 20 frames | 38 frames | 49 frames | 55 frames |
|---|---:|---:|---:|---:|
| Blast Furnace | 33 | 78 | 135 | 135 |
| Halo Blades | **36** | **87** | 117 | 147 |
| Shatter | 0 | 0 | **213** | **213** |

Shatter pulses at grip and again 0.65 s later. The [charged-jump check](#offensive-ability-checks) waits for the takeoff frame and four more frames before pressing. In that setup the rider has three release frames to detonate and land safely. In playtests, check how often the rider can keep a moving enemy in range for both pulses, especially under fire. A prepared target lets the rider detonate on the first pulse and release early.

## Opening rides

The multi-seed comparisons from **Earlier routes** through **Guardian inputs** predate adaptive submodule rolls and the +6% Grab speed on the first Nose grab. For current builds see the [live pilot instructions](GAMEPLAY_REVIEW.md#first-guardian-comparison) and [campaign forecast](#current-forecast).

**Ranked patrols:** [FirstFlightSmoke](GAMEPLAY_REVIEW.md#first-hour-playtest) rides with normal damage, scripted inputs and advance knowledge of gap positions. All four opening Extractions cleared with zero deaths. The rider then equipped Nose grab (Power 102) and bought a second Basic probe. These are individual rides timed by the test pilot. The campaign forecast uses estimated combat time and success rates; it does not simulate individual attacks.

| Survey seed | Second landing | Ride time | Deaths | Result |
| --- | --- | ---: | ---: | --- |
| 731 | Recovery | 118.33 s | 1 | Six kills, 4.12 s in Lockdown |
| 732 | Courier | 90.40 s | 1 | 55.57 s left |
| 736 | Miniboss | 113.23 s | 2 | 8.70 s attacking the Sentinel |
| 738 | Time trial | 91.35 s | 1 | 34.62 s left |

On 738 with `--ride-third`, the pilot bought a third Basic probe with earned scrap, kept the same equipment and rode the asteroid Salvage rush through the [24 m gravity drop](art/RegionalPlayback.webp). It extracted after 92.05 s, with one death and 53.67 s left. The pilot could still race past every enemy on this job. Patrols inflicted 145 damage and hazards dealt another 10.

On the funded `PatrolSmoke` chart (731), the third Basic destination had 23 patrol enemies. Only three had 25 HP or less. The ground guard had 56 HP and the scout had 34 HP. Across seven missions, the test found 23 optional [mineral lines](ENVIRONMENT_INVENTORY.md#mineral-rails), including one at a biome boundary, and 24 worn lines.

To isolate attack timing, the test starts the rider 21 m to the left of the shooter, then brakes on the first shot. Times below are physics ticks at 60 Hz. Repeat measures the time between the first shots of consecutive attacks, including all rounds in a volley. The rank 3 Sun Idol held its aim fixed throughout the 0.50 s warning.

| Shooter | Patrol rank | Warning begins | First shot | Repeat |
| --- | ---: | ---: | ---: | ---: |
| Sun Idol | 0 | 38 | 73 | 156 |
| Sun Idol | 3 | 24 | 54 | 117 |
| Sun Idol | 6 | 15 | 42 | 92 |
| Arc Welder | 0 | 53 | 79 | 161 |
| Arc Welder | 3 | 39 | 61 | 125 |

**Before patrol ranks:** With normal damage, the 96 px tractor beam and the Power 102 kit including Nose grab, seed 731 completed Recovery in 110.95 s with 28 minerals. Seed 732 completed Courier in 116.80 s with 24 minerals.

**Earlier routes:** Eight runs in Godot 4.6.3 .NET used survey seeds 731–738, fixed 60 Hz physics, normal hull damage and the campaign starter kit. Each run bought a second Basic probe immediately after equipping Nose grab. All 16 rides extracted. The table uses one pass through the eight seeds before the arena checkpoint and survey changes; cargo varied on repeats.

| Ride | Seeds | Time to gate (s) | Observations |
|---|---|---:|---|
| Introductory Extraction | 731–738 | 58.5–66.6 | Median 62.8 s, mean horizontal speeds 237–270 px/s, 2.63 s in Lockdown, three perfect landings and no deaths on every ride |
| Recovery | 731, 733 | 94.8, 86.5 | Six and three defeats respectively |
| Courier | 732, 734, 735 | 84.5, 84.6, 82.0 | At least 60 s left on each 145 s clock |
| Miniboss | 736, 737 | 91.9, 176.3 | Both used Ice Lance and Chain Lightning. Three deaths on 737 left just two carried scrap and five minerals. |
| Time trial | 738 | 82.9 | 42.1 s left on a 125 s clock |

Opening cargo ranged from 8–11 scrap and 10–19 minerals before mission rewards. Paid landings returned 5–35 minerals. The Sentinel attack inputs lasted 5.7 and 8.1 seconds, excluding time outside close range and checkpoint travel.

**First planet spending check:** With the revised prices, three separate Basic starts (seeds 731, 736 and 738) used scripted riding inputs to clear Extraction, Salvage and Freestyle on the same planet. The pilot avoided most combat and saved all cargo. The three balances after rewards were **39 scrap / 55 minerals**, **43 / 78** and **39 / 60**. The first hull upgrade was affordable after one clear on two starts and after two clears on the third. All three could buy two hull levels after three clears, spending some raw minerals. These are single runs; pickup totals vary.

With the arena checkpoint and [combat diagnostics](GAMEPLAY_REVIEW.md#ride-diagnostics), repeats of 736 and 737 took 91.9 and 147.0 seconds. The pilot spent 6.75 and 9.08 seconds engaged with the Sentinel. All three deaths on the second ride occurred outside the fight. The model's 90-second Miniboss allowance combines many possible delays; tracking combat separately helps identify where a ride slows down.

## Scrap Keeper

The guardian comparisons below predate the staged campaign. The fixture still buys the same reference builds, with [updated test allowances](GAMEPLAY_REVIEW.md#first-guardian-comparison). Extra launches and finds can change the route seeds and spare equipment from Glass Reach onward.

[KeeperSmoke](GAMEPLAY_REVIEW.md#first-guardian-comparison) settled the first 20 areas by script and rode the entire signal mission with normal damage. Both builds alternated Kickflip and Nose grab against the same Power 130 guardian (390 HP). The upgraded build spent earned resources on hull 5, core 1, reactor 4 and armor 4. Survey seeds 731–738 produced matching route and destination seeds for all four groups. All 32 rides extracted.

Times below are medians in seconds across eight rides per row. Engaged time counts live combat in the arena. Away time includes death, return travel and any other movement outside the arena between first contact and victory. Death counts cover the full rides.

| Build | Last checkpoint | Ride | Engaged | Away | Total deaths |
|---|---:|---:|---:|---:|---:|
| Starter, P100 | Segment 12 | 139.8 | 19.1 | 33.4 | 10 |
| Starter, P100 | Arena entrance, segment 18 | 107.8 | 18.2 | 5.2 | 8 |
| Upgraded, P159 | Segment 12 | 100.7 | 13.0 | 2.3 | 0 |
| Upgraded, P159 | Arena entrance, segment 18 | 100.7 | 13.0 | 2.2 | 0 |

With the new beacon, seven starter deaths happened during the fight and one on the approach. Returning after a combat death took 1.32–1.58 seconds, median 1.33, including the restart delay. Median hull lost during the fight was 52 for the starter and 36 for the upgraded build. The checkpoint also applies to Sentinel arenas. Enemy health, route length and the cargo penalty stayed the same.

## Six guardian rides

Eight `KeeperSmoke.gd --all-guardians` campaigns used survey seeds 731–738 and the arena beacon. Each launched 30 Basic probes, settled 120 ordinary landings by script and rode the six signal missions with normal damage. The pilot bought hull 5 and raised reactor and armor together to levels 4, 6, 8, 9, 10 and 11 across the six sectors. It passed up all gear after Nose grab. Overclock contributes to Power from sector three; the pilot never activated it.

All **48 guardian rides** extracted. Times are medians in seconds across eight runs per guardian. The fight column measures first contact to victory, including time spent out of range and recovering. The model column applies the simulator's combat allowance at the same rider and mission Power: `150 / clamp(rider Power / mission Power, 0.5, 2)`. It excludes approach, exit and failed attempts. Deaths are totals across the eight runs.

| Guardian | Rider / mission Power | Full ride | Engaged | Fight | Model | Deaths in fight / whole ride |
|---|---:|---:|---:|---:|---:|---:|
| Scrap Keeper | 159 / 130 | 100.7 | 13.0 | 15.2 | 122.6 | 0 / 0 |
| Glass Fang | 180 / 180 | 110.0 | 19.5 | 23.3 | 150.0 | 3 / 3 |
| Spore Engine | 241 / 245 | 111.1 | 19.4 | 21.4 | 152.5 | 2 / 3 |
| Sun Eater | 253 / 315 | 125.9 | 25.5 | 33.5 | 186.8 | 8 / 10 |
| The Hollow | 266 / 400 | 142.0 | 31.3 | 45.8 | 225.6 | 13 / 15 |
| Crown of Rust | 278 / 500 | 172.2 | 57.3 | 75.0 | 269.8 | 16 / 19 |

The pilot died one to three times per Crown fight and crossed into attack range 13–21 times. The camera, health bar and music now stay in combat mode through short retreats. Diagnostics still use the actual attack boundary.

The forecast substantially overestimates time in these fights. The pilot knows every gap, alternates two attacks, keeps the damage already dealt after a death and never abandons a ride. The **NoDrops** simulation has similar Power but ignores Nose grab and treats a failure as a lost attempt. Keep these measurements separate from unaided campaign timing.

## Earned flips

Two more [KeeperSmoke sweeps](GAMEPLAY_REVIEW.md#first-guardian-comparison) used the same survey seeds, 731–738. All 96 additional rides extracted. Run seed, destination seed, mission Power and guardian HP matched the original 48 rides. The pilot selected the earned flip with the largest Power increase. The second sweep considered only ranged attacks. Every selection raised Power and fit on key 3. The pilot used that flip in the arena, still followed with Nose grab, and restored the starter bindings before the next sector. It left the Ultimate unused.

Fight times are medians in seconds across eight rides per guardian, including time away. Deaths are totals during those fights. The last column gives the number of routes where filtering changed the selected flip.

| Guardian | Kickflip | Highest Power gain | Highest ranged gain | Deaths: Kickflip / all / ranged | Changed picks |
|---|---:|---:|---:|---:|---:|
| Scrap Keeper | 15.2 | 13.6 | 12.3 | 0 / 0 / 0 | 4 |
| Glass Fang | 23.3 | 23.5 | 11.5 | 3 / 3 / 1 | 4 |
| Spore Engine | 21.4 | 10.6 | 9.7 | 2 / 2 / 0 | 3 |
| Sun Eater | 33.5 | 31.5 | 11.7 | 8 / 7 / 4 | 4 |
| The Hollow | 45.8 | 41.5 | 15.2 | 13 / 13 / 6 | 4 |
| Crown of Rust | 75.0 | 26.5 | 26.5 | 16 / 7 / 6 | 1 |

Across all 48 routes, median fight times were 28.12 seconds with Kickflip, 21.24 with the highest Power gain and 13.47 with the highest ranged gain. Median full rides took 118.88, 116.77 and 102.52 seconds respectively. The first two sweeps preceded the expanded damage logging, so some delayed hits and board strikes appear under `periodic` or `other` in those logs.

The unfiltered choice beat Kickflip in 30 of 48 fights. When that flip had a ranged socket it won 27 of 28 comparisons. Close-range choices won 3 of 20. Completion rates were similar: 195 of 231 ranged flips and 427 of 504 close-range flips completed.

Filtering changed **20 choices**. Those 20 fights took a median 44.3 seconds unfiltered and 14.0 seconds filtered. The filtered choice was faster on 19 of those routes, with 8 combat deaths instead of 23. Median rider Power fell from 315 to 311. Across all 48 routes the filtered pilot beat Kickflip in 47 fights and completed 337 of 387 arena flips. Total time recovering from combat deaths was 57.9 seconds with Kickflip, 44.5 unfiltered and 23.7 filtered.

**Glass Fang, seed 731:** both choices gave Power 229. Corkscrew finished 18 of 27 attempts. Shatter needs a chilled enemy nearby to deal damage and registered no damage in the 60.1-second fight. The ranged choice, 360 shove-it, finished 8 of 9 attempts. Cinder Mortar dealt 258 of the 540 HP in 16.7 seconds. Nose grab's Chain Lightning and board strikes accounted for the rest.

**Scrap Keeper accounted for both exceptions.** On seed 731, the close-range Gravity Well on Corkscrew's During trigger beat the ranged Varial kickflip, 12.6 seconds to 14.3. On seed 733 both lists picked 360 inward heel with Gravity Well on Complete. The pilot completed six of eight attempts and the wells dealt 231 of 390 HP. That fight took 14.7 seconds against Kickflip's 13.9.

This pilot starts a charged jump within 265 horizontal pixels of the boss. It does not aim to make contact or set up chill, and other passives and trick times change with each swap. The comparison supports showing reach and preserving a ranged option on tied swaps.

## Guardian inputs

These multi-seed results use the earlier 0.75 s grab interval and allowed taps to skip grip. See [the current Scrap Keeper comparison](#offensive-ability-checks) for the mandatory grip and 0.30 s interval.

All **144 additional rides** in three [guardian tests](GAMEPLAY_REVIEW.md#first-guardian-comparison) extracted. Seeds 731–738 matched the previous run seeds, destination seeds, sectors, mission Power and guardian HP. Each sweep accounted for all 48,880 HP in its damage log. Paired pilots matched rider Power and the selected item's name, level, execution time and socket IDs. They earned gear and upgrades through scripted settlements, restored the original bindings between sectors and left the Ultimate unused. Fight times include time away and recovery.

**Tap versus hold.** Both pilots equip the highest Power upgrade among grabs with an offensive During socket on key 3. Both start the grab on ascent and queue the original Nose grab on key 2. One releases key 3 immediately. The other holds into descent, releasing when vertical speed reaches 165 px/s. This also delays the queued attack. Only time between reach and release counts as grip time.

Scrap Keeper on seeds 733 and 738 had no eligible spare. Both pilots reverted to Kickflip on those two routes. The table excludes them and groups the other 46 fights by the targeting rule of the **During** socket. Some grabs also attacked on Start or Complete. Times are medians in seconds; deaths are combat totals.

| During attack | Fights | Tap | Hold | Hold faster | Deaths: tap / hold |
|---|---:|---:|---:|---:|---:|
| Ranged | 25 | 40.73 | 18.08 | 20 | 23 / 19 |
| Close range | 21 | 41.38 | 49.38 | 7 | 20 / 23 |
| All eligible | 46 | 41.10 | 25.49 | 27 | 43 / 42 |

The median time saved **per pair** was 3.94 seconds. Holding won 18 of 27 fights when During was the grab's only attack, and 9 of 19 when another trigger also attacked. The tap pilot completed 911 of 1,027 grabs with zero During activations. The hold pilot completed 485 of 714, established 618 grips lasting a combined 316.17 seconds and recorded 727 During activations. These include misses and attacks before interruptions. Four contact builds never touched the boss, and one Velocity Cannon build never traveled far enough during grip to fire.

- On seed 731 against Scrap Keeper, both pilots equipped Roast beef at Power 167. The tap pilot completed 15 grabs without firing Executioner. Holding established nine grips for a total of 3.93 seconds. Executioner dealt 205 of 390 HP, cutting the fight from 31.9 to 16.3 seconds.
- The same seed gave the pilot Truckdriver with Velocity Cannon on Start and Ice Lance during the hold. Against Sun Eater, taps finished in 6.5 seconds and holds took 14.5. In the held run the opening attack still dealt 813 of 945 HP.
- On seed 732 against Spore Engine, Stalefish needed contact for Static Discharge. All 22 grips missed contact. Nose grab's Chain Lightning accounted for the entire 735 HP.

**Approach and timing.** The closer pilot takes the same unfiltered flip, steers on the ground toward the guardian and starts later in the jump, while rising at 235–350 px/s. The earlier pilot starts while rising faster than 400 px/s. This changes both position and timing, so the test cannot separate their effects.

| Selected flip | Fights | Earlier / closer median seconds | Closer faster | Deaths: earlier / closer |
|---|---:|---:|---:|---:|
| Close range only | 20 | 44.33 / 19.19 | 19 | 23 / 16 |
| Includes ranged | 28 | 12.91 / 12.11 | 11 | 9 / 14 |
| All | 48 | 21.24 / 15.65 | 30 | 32 / 30 |

On the 20 close-range routes, the pilot finished 164 of 186 flips and dealt 9,602 of 16,805 HP with the selected flip's sockets. The rest came from Chain Lightning (4,960) and board strikes (2,243). Only Double hardflip with Caustic Wake on Complete on seed 738 took longer from close up. The [ranged alternatives](#earned-flips) still beat the closer pilot on 16 of those 20 routes, with eight combat deaths.

On seed 731 against Glass Fang, the same Power 229 Corkscrew that dealt no Shatter damage in the first sweep now dealt 250 of 540 HP through Shatter. Fight time fell from 60.1 to 18.7 seconds. The [Practice example](art/PracticeTricks.jpg) shows how range, pulse timing and chill affect this attack.

The **HOLD** cue tells players how to use a socket. A short tap can still be useful to reach the next attack sooner. These pilots used one release threshold and one approach for every guardian. Power weights, guardian HP, guardian route lengths and the model's combat allowance for guardians remain unchanged pending unaided playtests.

## Campaign assumptions

`CampaignSim.cs` buys five probes per sector, clears each destination’s four areas in order, then returns to the first destination for the guardian. That gives **30 probes, 220 approach stages and 126 area or guardian clears** across six sectors. Each survey uses the current build Power and a random probe tier, falling back to Basic if needed. The first probe is free. Later Basic, Survey and Deep probes cost 5, 15 and 25 scrap. The first landing gets Extraction. Failed attempts retry the current stage for free. When short of scrap for a Basic probe or engine travel, the pilot repeats the first known Extraction on a full route until the purchase is affordable. These rides earn gear and minerals and save all scrap without advancing the campaign. Each repeat gets fresh rolls from a separate random stream so it leaves later objectives paired by seed.

The pilots complete the [saved stages](CAMPAIGN_LOOP.md#multi-stage-missions) in sequence. An approach covers two passes, earns one find and banks two mineral rolls. The pilot can equip a better drop on the ride. The model allows **15 seconds** to read results and continue, with no visit to Systems between stages. Hunt and Recovery double their combat allowance for the extra targets. Vault and Siege still have one Sentinel. The final ride pays the contract scrap and uses the standard route, deadline, gear and bonus rolls. The pilots never buy a sixth probe in a sector, so their forecasts exclude exploration bonuses.

Game code supplies the charts, Power bands, route lengths, quotas, deadlines, base rewards, gear budgets, cargo types, equipment rolls, swap comparisons and upgrade prices. Clears 7 and 14 in each sector grant at least two regular finds. Counts include unused items, the guaranteed first Nose grab and [bonus rider gear](RIDER_GEAR.md#campaign-drops-and-levels). The regular budget, rider gear and individual regular finds use separate rolls. The simulation and Godot use different random generators; a simulation seed does not reproduce a survey sequence.

All strategies unlock the workshop after the first clear, upgrade core when both systems cap, and equip the free Ultimate in sector three. Before buying hull or ollie they budget for the engine in sectors 1–5, saving a share of the travel price proportional to progress out of 21 clears. This is a simulated spending choice. The game leaves all stored scrap available to spend.

Each variant changes one part of **Balanced**, which buys hull with scrap while reserving a Basic probe, sets aside 3–7 minerals per pass for systems, prioritizes the lower of reactor and armor, and equips only flips that raise Power on key 1.

| Variant | Change from Balanced |
|---|---|
| ReactorFirst / ArmorFirst | Prioritize one system until it caps. |
| NoDrops | Ignore all found equipment to stress poor gear luck. |
| SpendFirst | Buy hull and ollie with available scrap, keeping no probe reserve except after a funding revisit. |
| AllMinerals | Put an assumed 15–25 minerals per pass toward systems. This tests a larger mineral budget than the baseline. |
| CompareTricks | Equip the first Nose grab, then check each new trick and Ollie in drop order using the reward card’s best-swap estimate. Equip a module only if it raises Power, preserving other bindings. Leave the three passive slots empty. Ignore loose parts and previously discarded options. |
| CompareGear | Follow CompareTricks and also try each new Visor, Hull and Board before regular finds. Equip the piece if it maintains or raises Power, allowing for useful handling bonuses that have no Power weight. |

The forecast credits base mission scrap only. It omits carried scrap, event bonuses, caches, sales, Courier tips, optional farming, crafting, socket installations and combo execution. It reserves the modeled mineral income for systems and pays for hull and ollie entirely in scrap. Use the [mineral wheel pacing checks](COMBO_SYNERGIES.md#pacing-checks-for-playtests) to compare targeted clears with and without mining ships and drills. Temporary synergy boosts are excluded from loadout Power.

The simulator estimates speed (245–295 px/s with per-attempt variation), baseline skill (68–92%), combat seconds by goal and time off the board (1–4 minutes after an area clear or revisit, 45 seconds after a failure, 15 seconds per probe or stage transition). The opening adds seven seconds for lessons, jumps and Lockdown, calibrated to the observed median. Each doubling of build Power relative to mission Power adds 25 percentage points to clear chance; bosses subtract 15 points. Relative Power also scales combat time after the opener. A timeout counts as a failure. Failed attempts award nothing. Twelve consecutive failed attempts on one job end the simulated run.

Finish percentiles include finishers only. Sector hours are cumulative through each guardian; sector means cover players who cleared that sector. The CSV retains stalled runs with blank fields for uncleared sectors. `s1_ranged_air_trick` through `s6_ranged_air_trick` record whether a flip or grab had a ranged socket going into the guardian, before counting its drops. The model reports this flag without changing clear chance. `clears` and `first_hour_clears` count campaign progress only. Power gains, finds and ride seconds count all successful rides including approaches and funding revisits. An extraction can raise Power both from gear and a purchase, and counts once in the combined total. A dry spell counts consecutive extractions without either increase. The gear gap ignores purchases. These counts exclude the free Ultimate at travel.

## Current forecast

With staged areas and the [current prices](CAMPAIGN_LOOP.md#materials-and-spending), **19,946 of 20,000** campaigns finished. All 54 stalls hit the attempt limit under NoDrops, including 19 at the Crown. No run stopped for lack of probe or engine funds. Seeds 731–3230, 2,500 runs per strategy.

| Strategy | Finished | Hours p10 / median / p90 | Median failures | Median longest dry spell (rides) | Mean build Power at final guardian |
|---|---:|---:|---:|---:|---:|
| Balanced | 2,500 | 26.5 / 28.9 / 31.9 | 64 | 38 | 597 |
| ReactorFirst | 2,500 | 26.6 / 29.0 / 32.0 | 66 | 43 | 599 |
| ArmorFirst | 2,500 | 26.7 / 29.1 / 32.0 | 67 | 43 | 588 |
| NoDrops | 2,446 | 33.8 / 37.4 / 42.3 | 158 | 43 | 232 |
| SpendFirst | 2,500 | 26.6 / 29.0 / 31.9 | 66 | 39 | 596 |
| AllMinerals | 2,500 | 24.6 / 26.2 / 28.4 | 28 | 19 | 837 |
| CompareTricks | 2,500 | 24.0 / 25.3 / 26.9 | 18 | 31 | 975 |
| CompareGear | 2,500 | 23.8 / 25.1 / 26.5 | 16 | 29 | 1,043 |

**Pacing:** The Balanced median rose from **11.4 to 28.9 hours**, with 1,669 of 2,500 runs in the [28–34 hour window](CAMPAIGN_LOOP.md#campaign-pacing). The new medians are 19.4 hours on successful rides, 2.4 on failed attempts and 7.1 on results, ship visits and probes. The campaign log would show a median **21.8 riding hours**. Cumulative median hours at each guardian: **1.82 / 5.25 / 10.21 / 15.21 / 22.08 / 28.92**. Each additional minute spent between every pair of stages would add 3 hours 40 minutes across 220 transitions.

**Opening and costs:** Balanced reached the first clear in a median 1.3 minutes including the first probe, paid for the next probe at 19.5 minutes and cleared 12 areas in the first hour. Mean Power at Scrap Keeper was 144 against 130. No Balanced pilot needed a funding revisit. Probe spending was **375 / 435 / 485 scrap** at p10 / median / p90 for Balanced and **365 / 415 / 475** for SpendFirst. The 641 SpendFirst pilots who needed funding made 676 extra clears in total.

**Equipment:** Balanced gained Power from gear on a median 13 rides, purchases on 19 and either source on 30. CompareTricks produced counts of 36, 19 and 50. CompareGear produced 40, 19 and 54. The median longest gap between gear gains was 83, 47 and 43 rides respectively. Check these gaps in play: an upgrade to handling, a new technique or an improved socket fit can still be useful with no Power increase.

**Late balance:** CompareTricks and CompareGear follow the same trick selection rules. Allowing Visors, Hulls and Boards raised mean Power from 177 to 182 at the first guardian and from 975 to 1,043 at the last. Of the CompareGear pilots, 68.4% reached at least twice the Crown’s Power 500. Only 12 of 2,500 took 28–34 hours. Test whether players can translate that Power into hits and how much time they spend comparing equipment. The model omits positioning, handling, many conditional bonuses and Attunement.

**Range:** Out of 15,000 guardian fights per strategy, Balanced cleared 3,091 without a ranged flip or grab. CompareTricks did so in 270 fights; CompareGear in 272. Both comparison strategies use all three air tricks and equip Nose grab. See [earned flips](#earned-flips) for the earlier input-driven comparison.

**Live check:** `StagesSmoke.gd --ride` on survey seed 731 rode a fixed Last Orbit Salvage assignment with normal damage and automated movement inputs. The 40 segments took about **4:23**. Repeat runs brought back 26–28 minerals and four or five scrap. The test scripts the later stages, including positioning the rider on two rails and using balance inputs to reach the distance quota. One route cannot establish a typical speed, income or campaign time. Measure stage transitions and watch for fatigue during the longer sectors.

## Price comparison

**Where the hours went:** In `d5e3952`, standard routes changed from 96–112 segments to 18–22 for a target average of 2:30 including combat. The [earlier pacing forecast](CAMPAIGN_LOOP.md#validation) fell from 29.7 to 11.7 hours in that revision. It also changed quotas and deadlines. To isolate distance, take a tier-three route at 275 px/s: cutting 104 segments to 20 saves `84 × 1,280 / 275` seconds, about 6:31 per ride. Across the 125 required rides after the opener, that example saves **13.6 hours** before retries. The current Power-based forecast uses a different model.

`--prices` tests hypothetical prices in the simulator. It leaves the game and save files alone. Each case uses the same seeds for Balanced, AllMinerals and CompareGear. **Upgrades** covers the hull, reactor, armor and core purchases these pilots make. **Levels 3+** keeps each upgrade’s first two prices. **Skip upgrades** still buys probes and engine travel and equips eligible drops. **All** multiplies upgrades, engine travel and paid probes. The first probe stays free. These pilots make no purchases at the Foundry, Hangar or Augments.

**Cargo** is extra scrap per successful ride, including repeats. Zero uses the standard forecast. Five tests how much the conclusion depends on picking up scrap. The pilots always return to their first Extraction to cover a shortfall. Players can instead choose higher-paying jobs, sell gear, spend on other items or take shorter breaks between rides.

### Staged campaign

**134,903 of 135,000** campaigns finished across 54 combinations of prices, strategies and cargo, each using seeds 731–3230. The 7,500 rows with live prices and zero extra scrap matched the main forecast. These are Balanced finishers’ medians. Each multiplier applies on top of the [live price curve](CAMPAIGN_LOOP.md#materials-and-spending).

| Prices | Hours | Funding rides | Hours with +5 scrap per extraction | Funding rides with +5 |
|---|---:|---:|---:|---:|
| Current | 28.92 | 0 | 28.58 | 0 |
| Levels 3+ doubled | 30.01 | 0 | 29.70 | 0 |
| Upgrades doubled | 30.25 | 0 | 29.93 | 0 |
| Skip upgrades | 36.49 | 0 | 36.49 | 0 |
| Probes doubled | 29.08 | 0 | 28.62 | 0 |
| Engine doubled | 30.71 | 23 | 28.63 | 0 |
| All ×2 | 34.60 | 55 | 30.16 | 0 |
| All ×3 | 43.42 | 169 | 31.48 | 5 |
| All ×4 | 50.54 | 268 | 36.62 | 73 |

With zero extra cargo, doubling the revised prices from level 3 cut Balanced’s mean Power at the Crown from **597 to 511**. Median failures rose from 64 to 78 and the number of rides with a Power increase from purchases fell from 19 to 14. For CompareGear, that change cut mean Power from **1,043 to 914** and shifted the median from 25.08 to 25.48 hours. Doubling all costs added 3.96 hours of funding rides to the Balanced median, but five extra scrap per ride erased the median need for repeats. Keep the introductory prices and check late fights and gaps between upgrades with players before raising prices further.

### Before staged missions

**Historical comparison before stages and the level-three price increase, 28 December 2026:** 134,854 of 135,000 modeled campaigns finished. The other 146 reached the attempt limit. Each of the 54 combinations used seeds 731–3230. The table shows Balanced finishers’ median hours and successful rides repeated solely for scrap. The final column gives finisher counts out of 2,500 for each cargo assumption. `Current` in this table refers to the old prices. Running `--prices` now uses the live stages and revised prices.

| Prices | Base hours | Repeats | Hours with +5 | Repeats with +5 | Finished, base / +5 |
|---|---:|---:|---:|---:|---:|
| Current | 11.38 | 0 | 11.31 | 0 | 2,499 / 2,499 |
| Levels 3+ doubled | 11.61 | 0 | 11.53 | 0 | 2,498 / 2,499 |
| Upgrades doubled | 11.77 | 0 | 11.69 | 0 | 2,498 / 2,498 |
| Skip upgrades | 13.24 | 0 | 13.24 | 0 | 2,475 / 2,475 |
| Probes doubled | 11.44 | 0 | 11.32 | 0 | 2,499 / 2,499 |
| Engine doubled | 13.11 | 23 | 11.36 | 0 | 2,499 / 2,499 |
| All ×2 | 15.99 | 55 | 12.12 | 4 | 2,496 / 2,497 |
| All ×3 | 24.08 | 169 | 16.65 | 62 | 2,496 / 2,494 |
| All ×4 | 31.42 | 268 | 21.63 | 131 | 2,496 / 2,495 |

With base rewards, **All ×4** reached the 28–34 hour target. The median pilot spent **19.62 hours** repeating Extraction and visiting the ship between those rides. Of 268 median repeats, 253 funded travel. Comparing the same seeds that finished both cases, the median increase after subtracting repeat time was only **0.35 hours**. At five extra scrap per clear, **All ×4** took 9.53 hours of repeats and fell short of the campaign target.

Doubling upgrades alone reduced mean Power at the Crown from 481 to 398 for Balanced, 696 to 570 for AllMinerals and 877 to 760 for CompareGear with base rewards. The respective median times increased by 0.39, 0.57 and 0.31 hours. Use upgrade prices to tune build strength and purchase frequency. Keep the first hull upgrade and the one-Extraction Basic probe affordable while testing the length and variety of later missions.

**Why timing matters:** A new campaign using only Basic probes earns 1,273 base scrap through the fifth guardian. The first 24 paid probes cost 120 and five engine upgrades cost 600. That leaves 553 before optional spending. Doubling both prices puts the pilot **167 scrap short** of reaching Last Orbit, even if they skip every optional purchase. Last Orbit’s 305 base scrap comes too late to pay for that trip. A pilot bringing home five extra scrap per extraction would have another 525 by that point on the old route, or 1,325 on the staged route.

**Reading the report:** `Repeats` counts successful funding rides. `Engine` counts the subset for travel. `Repeat h` includes those rides, their failed attempts and the corresponding time aboard ship. `Job fails` excludes funding attempts. `Buy +P` counts clears with a Power increase from purchases. `Scrap` is the final balance. Sector time stops at guardian victory; that sector’s revisit count includes any travel funding that follows. To compare individual CSV rows, match `strategy` and `seed` across `prices` and `carried_scrap`. The default forecast keeps its original CSV layout.

**Opening check:** Four [FirstFlight runs](GAMEPLAY_REVIEW.md#first-hour-playtest) with survey seeds 731, 732, 736 and 738 returned **49, 31, 30 and 38** combined scrap and minerals from the opener, including the five-scrap reward. All four could afford the 25-unit hull upgrade. None could afford it at 50. The next landings carried 4, 6, 10 and 3 scrap respectively before rewards. These scripted rides check affordability early in the game; five extra scrap per extraction is a test assumption for later sectors.

## Historical baseline

Before the price changes and engine budget, Balanced finished all 2,500 seeds at a median 10.6 hours and 615 mean Power at the Crown. Purchases raised Power on a median 23 clears. RefineAll finished at 909 mean Power, with purchases raising Power on a median 17 clears.

Before landing charts, the [expanded trick catalog](TRICK_SUBMODULES.md#trick-identity-timing-and-power) forecast gave a **9.6-hour** median for Balanced, ReactorFirst and ArmorFirst (same SDK and seeds). Mean build Power at the final guardian was 1,102, 1,107 and 1,095 respectively. NoDrops finished 2,499 runs at a 10.8-hour median and 439 mean Power. Both the rating formula and the simulated spending policy have since changed.

Earlier baseline, seeds 731–3230, 10,000 campaigns:

| Strategy | Finished | Median hours | Median failures | Mean build Power at final boss |
|---|---:|---:|---:|---:|
| Balanced | 2,500 | 24.2 | 8 | 1,098 |
| ReactorFirst | 2,500 | 24.2 | 8 | 1,103 |
| ArmorFirst | 2,500 | 24.2 | 8 | 1,091 |
| NoDrops | 2,495 | 27.1 | 27 | 439 |

## Extending a tuning pass

1. For a mechanic, add a controlled case to `PowerBench.Run` and an expected relationship. Model new triggers explicitly in `Measure` or give them a dedicated benchmark. The current benchmark covers the starter attack and shield only.
2. For a spending policy, add a `Strategy` and its choices in `CampaignSim`. `Program.cs` runs each strategy over the same seeds. Keep authored formulas in game code and player behavior assumptions in the simulator.
3. Compare CSVs using strategy and seed. Check completion counts alongside percentiles. Regression checks stop the command on broken benchmark relationships, inconsistent settlement totals or a non-repeatable first seed. Pacing targets are advisory.
