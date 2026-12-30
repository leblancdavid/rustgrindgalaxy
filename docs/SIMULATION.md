# Balance simulations

These tools model the [3D campaign](CAMPAIGN_LOOP.md#current-build). A simulated failure ends the attempt. In a live mission, a destroyed rider can respawn, lose half the carried resources and still extract. Verify physical landings, repeat timing, weather and route traversal in [live playtests](GAMEPLAY_REVIEW.md#verification-and-remaining-playtests).

Run from the repository root with the game's .NET SDK. The console project references the game assembly directly. It uses in-memory builds and never opens a save or starts Godot.

```sh
dotnet run --project tools/Simulation
dotnet run --project tools/Simulation -- 2500 731 baseline.csv
dotnet run --project tools/Simulation -- 1 972
```

Arguments are **runs per strategy**, **first seed**, and optionally a new CSV path. The default is 2,500 seeds starting at 731 for each of eight strategies. CSV output refuses to overwrite existing files. Replay any row with its seed and one run; compare the same strategy. Keep the code revision and .NET version alongside results.

## Reading the results

`PowerBench` feeds ten consecutive starts into the live `TrickSequence` without a landing. With equal base hits, the old uncapped decay delivered 1.998 full hits in total. The 25% floor delivers 3.5, including when two keys share one module. Alternating two different modules delivers 10. Landing between uses also restores full power. This isolates the repeat multiplier. Actual damage depends on completed tricks, sockets and target contact. The campaign forecast does not use these totals.

`PowerBench.cs` compares live `Campaign.Rating` with a separate 20-second starter-kit benchmark. One Ice Lance completion is possible every two seconds. Short jumps allow only 0.6 seconds. Ideal flip DPS divides hit damage by authored execution time after tuning, with no recovery. Incoming hits alternate projectile and contact, each for 20% of max HP. Hardlight triggers on two rail entries and absorbs one hit each. Effective HP divides capacity by the fraction of damage taken, with prevention capped at 75%. The window continues after nominal death. This gives 111.1 starter EHP; the older design example assumed smaller shields.

`Campaign.Rating` compares the best aerial attack at equal airtime. It counts each host’s strongest attack at full strength and additional attacks at half strength. Grind and Ultimate attacks contribute 20% and 6% of their estimated output. The benchmark checks these relationships, duplicate bindings and the absence of offensive sockets. A starter Ice Lance deals 25 to one target for 12.5 DPS at one completion every two seconds. Tuning Kickflip from −2 to +2 keeps Power at 100 and ideal DPS at 50. In the 0.6-second window, completions fall from ten to zero.

The **Rider gear** benchmark adds three Common pieces to that kit. A level 11 Azure Visor scales +10% Flip damage to +12%, taking Ice Lance to 28 damage and the fixed two-second cycle to 14 DPS. A level 1 Cinder Hull adds 10% max HP, raising effective HP to 122.2. A level 1 Solar Board adds 12% Flip speed. Together the Visor and Board raise ideal flip DPS to 62.72. These are controlled rolls; the campaign forecast uses random finds.

## Offensive ability checks

[OffenseSmoke.gd](../tools/OffenseSmoke.gd) uses the mission combat code on a seeded route with controlled targets. It equips a common Nose grab at 100 output with neutral passives. A Start socket fires at full power. The first During pulse fires at grip. These are HP removed per enemy, including whole-HP rounding:

| Setup | Damage observed |
|---|---|
| Three enemies around the rider, with only the middle one in jump range of the last | Chain Lightning 15, 11, 8; Halo Blades 21, 0, 0. A held lightning pulse deals 12, 9, 6. |
| Four airborne targets in line at 90, 155, 240 and 390 px | Ice Lance 25, 10, 10, 0; Prism Beam 18 each; Halo Blades 21, 21, 21, 0. |
| Targets at 90 and 330 px in the same cone | Flamethrower 26 and 13 on Start. Over four held ticks, Flamethrower dealt 26 and 13; Prism Beam dealt 22 each. |
| A target moves clear of the predicted impact point, another stays nearby | Cinder Mortar 0 and 22 after 0.25 s. A held shell deals 18 per enemy. |
| Target inside 40 px, grab held for 20 frames → 38 frames | Blast Furnace 26 → 26, Halo Blades 12 → 29. |
| Jump at 225 px/s, tap 5 or 15 frames after takeoff, Start socket | On the same ground enemy 150 px ahead, Chain Lightning dealt 15 either way, Flamethrower 25 either way and Caustic Wake 0 → 47. Against a raised target 120 px ahead, Blast Furnace went from 0 → 22. |
| Full jump, Shatter on Nose grab, press five frames after takeoff | Release at 46 frames: chill only. At 47–49: 71 damage and a perfect landing. At 50: 71 damage and a crash. A hit after 12 frames cancels the detonation. |
| Spore Bloom hits a fresh 18 HP runner or 20 HP flyer | The runner dies and spreads corrosion. The flyer has 2 HP left and has yet to spread it. |
| Rider directly above a stationary enemy | Caustic Wake 15 on a flyer during the fall, 55 on the ground through the last of three overlapping strips, 4 for a late crossing. |
| Same close target at full and half rider hull | Void Rupture 20 and 36. |
| Most wounded enemy at 60/200 and 50/200 HP | Executioner 18 and 45. The bonus requires less than 30% HP. |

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
| Nose grab, tap | 171 | 16.00 s | 390 Chain Lightning |
| Nose grab, hold | 171 | 16.83 s | 390 Chain Lightning |

The earned Nose grab carried Judgment Mark on During. With the minimum grip and the 0.75 s pulse interval, eight taps reached grip and fired eight marks. Seven grabs finished, with 1.53 s of grip across all eight attempts. Seven longer holds totaled 4.07 s of grip and fired seven marks. All seven finished. Both pilots lost 48 hull and survived. The log credits mark damage to the attack that detonated it. The flip examples and longer multi-seed comparisons below come from earlier runs.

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
- [OffenseTarget.cs](../tools/OffenseTarget.cs) uses the game's enemy damage, status and motion code with scripted paths and no loot. Shots normally face 200 HP targets with full knockback resistance. **Brake** allows stagger and knockback and measures mean horizontal distance held back against the empty grab. **Set** allows the well to pull enemies into a fixed blast. **Frost** supplies two seconds of chill up front, so compare it with **Ring** before crediting the payoff.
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

**Across all five setups**, lining up the trick changed the damage leader in [11 of 15 comparisons](OFFENSE_POSITIONING.md#leaders-by-setup) at ±30 px, falling to 7 of 15 at ±60 px. Flamethrower and Chain Lightning each connected on all 105 unsteered passes per trigger. On Start, Flamethrower reached 85% of its own peak on 66 of those passes; Chain Lightning did so on all 105. Acid Spit led the ordinary pass against all four single targets on all three triggers. The three-second window favors corrosion: Acid Spit on Start dealt 10 in the first 300 ms and 34 by the end.

**Review held Halo Blades first.** Its orbit connected on 28 of 105 ordinary passes and reached 85% of its own peak on two. Even with a planned approach it lost to Flamethrower on all five setups. Against the three close flyers it averaged 28.8 HP with ±30 px of error, compared with 68 from Flamethrower. Sustained contact can reverse this: in the controlled **Ring** encounter, Halo Blades dealt 87 to Flamethrower’s 26. On the **Hop** jump their landed means were 52.5 and 28.6. Check whether players can stay close long enough to earn the extra damage before adjusting the orbit. Halo Blades on Start and Complete fires a ranged fan and connected on all 105 passes.

### Execution difficulty

The [jump report](OFFENSE_EXECUTION.md) uses the mission's jump charge, normal gravity, grip, release, damage and landing code. It starts the encounter clock at **takeoff**. The rider cannot delay approaching enemies by pressing later. Each of the 16 setups gets an empty grab and each offense in each trigger. The full sweep has 23,040 comparisons and 1,280 controls.

Using the landed mean changed the leader in 15 of 48 matchups: three on Start, eight on During and four on Complete. For example, when a convoy turned, held Cinder Mortar peaked at 142 but averaged 30 with landings. Held Flamethrower peaked at 111 and averaged 60.7. When the convoy stayed on course, Mortar led with 72 on average.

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
| Blast Furnace | Scrum | 216 | 2/54 | 38 | 70 | 70 |
| Blast Furnace | Scrum | 216 | 2/54 | 49 | 100.9 | 60.3 |
| Shatter | Scrum | 213 | 9/54 | 49 | 142 | 71 |
| Shatter | Hop | 0 | 0/54 | 49 | 115.7 | 0 |
| Shatter | Primed | 129 | 45/54 | 38 | 129 | 129 |

For Blast Furnace the shorter hold loses damage but preserves the combo more often. For Shatter the second pulse is essential against fresh targets. On the shorter jump every damaging Shatter hold crashed. Supplying chill up front lets Shatter detonate at grip. That row gives the rider the setup for free; account for the earlier attack or a second socket when judging the payoff.

### Base attack tuning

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
| During | Chase at 260 → 380 px/s | Ice Lance 95, Velocity Cannon 90, Flamethrower 81 | Ice Lance 95, Velocity Cannon 152, Flamethrower 94 |
| During | Follow-up at 195 → 320 px | Flamethrower 20, Judgment Mark 28 | Flamethrower 13, Judgment Mark 28 |
| Start | Enemy stays on the acid → crosses the strip late | Caustic Wake 55 | Caustic Wake 12 |
| Start | Approaching convoy → reverses four frames after input | Cinder Mortar 88 | Cinder Mortar 0 |
| Start | Open air → wall screening two flyers | Flamethrower 69.3, Chain Lightning 34 | Flamethrower 26, Chain Lightning 15 |
| Start | Host health 18 → 20 HP | Spore Bloom 72, Halo Blades 60 | Spore Bloom 18, Halo Blades 62 |
| During | Four 20 HP flyers in line → two moved 32 px off the line | Prism Beam 80, Flamethrower 55 | Prism Beam 40, Flamethrower 55 |
| Start | Priority target at 59 → 60 HP out of 200 | Executioner 45, Halo Blades 21 | Executioner 18, Halo Blades 21 |
| Start | Retreat just inside → just outside the follow-up blast | Judgment Mark 35, Ice Lance 25 | Judgment Mark 0, Ice Lance 25 |

Check the spread as well. Held Caustic Wake dealt 111, 124 and 82 in **Pass** at −8, 0 and +8 px. It led at all three placements, but the centered result alone overstates what a rider can expect from a slightly different line.

**Static Discharge** led against a charging enemy. Its stored charge was the only Start attack that cleared all three flyers in **Inbound**, where the closest flyer starts 390 px away. On Complete, five attacks cleared the flock at every position.

**Timing check:** In a separate test with the same **Ring** formation and a 96-frame observation window, changing only the hold duration changed the winner three times. Damage totals include the grip ramp. All four holds use reduced gravity.

| During, three fresh targets | 20 frames | 38 frames | 49 frames | 55 frames |
|---|---:|---:|---:|---:|
| Blast Furnace | **78** | 78 | 78 | **216** |
| Halo Blades | 36 | **87** | 117 | 147 |
| Shatter | 0 | 0 | **213** | 213 |

Shatter pulses at grip and again 0.65 s later. The [charged-jump check](#offensive-ability-checks) waits for the takeoff frame and four more frames before pressing. In that setup the rider has three release frames to detonate and land safely. In playtests, check how often the rider can keep a moving enemy in range for both pulses, especially under fire. A prepared target lets the rider detonate on the first pulse and release early.

## Opening rides

The multi-seed comparisons from **Earlier routes** through **Guardian inputs** predate adaptive submodule rolls and the +6% Grab speed on the first Nose grab. For current builds see the [live pilot instructions](GAMEPLAY_REVIEW.md#first-guardian-comparison) and [campaign forecast](#current-forecast).

**Ranked patrols:** [FirstFlightSmoke](GAMEPLAY_REVIEW.md#first-hour-playtest) cleared both opening Extractions without a death, equipped Nose grab (Power 102) and bought a second Basic probe. The pilot used normal damage and knew the gap positions in advance. The ride log recorded these individual runs:

| Survey seed | Destination | Mission | Ride time | Deaths | Defeats |
| --- | --- | --- | ---: | ---: | ---: |
| 736 | Second | Miniboss | 96.65 s | 2 | 1 |
| 738 | Second | Time trial | 90.97 s | 1 | 0 |
| 738 | Third | Salvage rush | 91.08 s | 1 | 0 |

On 738 with `--ride-third`, the pilot bought the third probe with earned scrap and kept the same equipment. It rode past every enemy on the asteroid and extracted with 19 minerals. Patrols dealt 145 damage and hazards dealt another 10.

On the funded `PatrolSmoke` chart (731), the third Basic destination had 23 patrol enemies. Only three had 25 HP or less. The ground guard had 56 HP and the scout had 34 HP. Across seven missions, the test found 23 optional [mineral lines](ENVIRONMENT_INVENTORY.md#mineral-rails), including one at a biome boundary, and 24 worn lines.

To isolate attack timing, the test starts the rider 21 m to the left of the shooter, then brakes on the first shot. Times below are physics ticks at 60 Hz. Repeat measures the time between the first shots of consecutive attacks, including all rounds in a volley. The rank 3 Sun Idol held its aim fixed throughout the 0.50 s warning.

| Shooter | Patrol rank | Warning begins | First shot | Repeat |
| --- | ---: | ---: | ---: | ---: |
| Sun Idol | 0 | 38 | 73 | 156 |
| Sun Idol | 3 | 24 | 54 | 117 |
| Sun Idol | 6 | 15 | 42 | 92 |
| Arc Welder | 0 | 53 | 79 | 161 |
| Arc Welder | 3 | 39 | 61 | 125 |

**Before patrol ranks:** With normal damage, the 4.8 m tractor beam and the Power 102 kit including Nose grab, seed 731 completed Recovery in 110.95 s with 28 minerals. Seed 732 completed Courier in 116.80 s with 24 minerals.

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

These multi-seed results predate the minimum grip. Taps could skip During in those runs. See [the current Scrap Keeper comparison](#offensive-ability-checks) for the full grab motion.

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

The **HOLD** cue tells players how to use a socket. A short tap can still be useful to reach the next attack sooner. These pilots used one release threshold and one approach for every guardian. Power weights, guardian HP, route lengths and the campaign model's combat allowance remain unchanged pending unaided playtests.

## Campaign assumptions

`CampaignSim.cs` buys five probes per sector, clears each destination’s four areas in order, then returns to the first destination for the guardian. That gives **30 probes and 126 required clears** across six sectors. Each survey uses the current build Power and a random probe tier, falling back to Basic if needed. The first probe is free. Later Basic, Survey and Deep probes cost 5, 15 and 25 scrap. The first landing gets Extraction. Failed attempts retry the same area for free. When a Basic probe is unaffordable, the pilot revisits the first known Extraction on a full route, saves the payout and resumes surveying. This earns gear without advancing the campaign.

Game code supplies the charts, Power bands, route lengths, quotas, deadlines, base rewards, gear budgets, cargo types, equipment rolls, swap comparisons and upgrade prices. Clears 7 and 14 in each sector grant at least two regular finds. Counts include unused items, the guaranteed first Nose grab and [bonus rider gear](RIDER_GEAR.md#campaign-drops-and-levels). The regular budget, rider gear and individual regular finds use separate rolls. The simulation and Godot use different random generators; a simulation seed does not reproduce a survey sequence.

All strategies unlock the workshop after the first clear, upgrade core when both systems cap, and equip the free Ultimate in sector three. Before buying hull or ollie they budget for the engine in sectors 1–5, saving a share of the travel price proportional to progress out of 21 clears. This is a simulated spending choice. The game leaves all stored scrap available to spend.

Each variant changes one part of **Balanced**, which buys hull with scrap while reserving a Basic probe, sets aside 3–7 minerals per clear for systems, prioritizes the lower of reactor and armor, and equips only flips that raise Power on key 1.

| Variant | Change from Balanced |
|---|---|
| ReactorFirst / ArmorFirst | Prioritize one system until it caps. |
| NoDrops | Ignore all found equipment to stress poor gear luck. |
| SpendFirst | Buy hull and ollie with available scrap, keeping no probe reserve except after a funding revisit. |
| AllMinerals | Put an assumed 15–25 minerals per clear toward systems. This tests a larger mineral budget than the baseline. |
| CompareTricks | Equip the first Nose grab, then check each new trick and Ollie in drop order using the reward card’s best-swap estimate. Equip a module only if it raises Power, preserving other bindings. Leave the three passive slots empty. Ignore loose parts and previously discarded options. |
| CompareGear | Follow CompareTricks and also try each new Visor, Hull and Board before regular finds. Equip the piece if it maintains or raises Power, allowing for useful handling bonuses that have no Power weight. |

The forecast credits base mission scrap only. It omits carried scrap, event bonuses, caches, sales, Courier tips, optional farming, crafting, socket installations and combo execution. It reserves the modeled mineral income for systems and pays for hull and ollie entirely in scrap. Use the [mineral wheel pacing checks](COMBO_SYNERGIES.md#pacing-checks-for-playtests) to compare targeted clears with and without mining ships and drills. Temporary synergy boosts are excluded from loadout Power.

The simulator estimates speed (245–295 px/s with per-attempt variation), baseline skill (68–92%), combat seconds by goal and ship time (1–4 minutes after a clear, 45 seconds after a failure, 15 seconds per probe). The opening adds seven seconds for lessons, jumps and Lockdown, calibrated to the observed median. Each doubling of build Power relative to mission Power adds 25 percentage points to clear chance; bosses subtract 15 points. Relative Power also scales combat time after the opener. A timeout counts as a failure. Failed attempts award nothing. Twelve failed attempts on one area, an unaffordable Basic probe after a funding ride or an unaffordable engine ends the simulated run. A live player can keep revisiting for scrap.

Finish percentiles include finishers only. Sector hours are cumulative through each guardian; sector means cover players who cleared that sector. The CSV retains stalled runs with blank fields for uncleared sectors. `s1_ranged_air_trick` through `s6_ranged_air_trick` record whether a flip or grab had a ranged socket going into the guardian, before counting its drops. The model reports this flag without changing clear chance. First-hour clears count campaign progress at extraction. Power gains count all successful rides including funding revisits. A clear can raise Power both from gear and a purchase, and counts once in the combined total. A dry spell counts consecutive clears without either increase. The gear gap ignores purchases. These counts exclude the free Ultimate at travel.

## Current forecast

With [adaptive passives](RIDER_GEAR.md#submodule-rolls) and the [current prices](CAMPAIGN_LOOP.md#materials-and-spending), **19,932 of 20,000** campaigns finished. All 68 stalls hit the attempt limit. No run stopped for lack of probe or engine funds. .NET SDK 9.0.307, seeds 731–3230, 2,500 runs per strategy.

| Strategy | Finished | Hours p10 / median / p90 | Median failures | Median longest dry spell (clears) | Mean build Power at final guardian |
|---|---:|---:|---:|---:|---:|
| Balanced | 2,499 | 10.6 / 11.4 / 12.3 | 31 | 15 | 481 |
| ReactorFirst | 2,499 | 10.7 / 11.4 / 12.3 | 32 | 15 | 481 |
| ArmorFirst | 2,499 | 10.7 / 11.4 / 12.3 | 32 | 15 | 473 |
| NoDrops | 2,436 | 12.3 / 13.4 / 14.9 | 60 | 18 | 209 |
| SpendFirst | 2,499 | 10.7 / 11.4 / 12.3 | 32 | 15 | 475 |
| AllMinerals | 2,500 | 9.9 / 10.5 / 11.2 | 17 | 9 | 696 |
| CompareTricks | 2,500 | 9.8 / 10.3 / 10.9 | 14 | 10 | 818 |
| CompareGear | 2,500 | 9.7 / 10.2 / 10.8 | 12 | 10 | 877 |

Probe spending was **375 / 435 / 485 scrap** at p10 / median / p90 for finishers with a probe reserve and **355 / 415 / 465** for SpendFirst. The 861 SpendFirst pilots who needed funding rides made 1,018 extra clears in total. Carried scrap can reduce that need in live play.

**Opening:** Balanced reached the first clear in a median 1.3 minutes including the first probe, paid for the next probe at 19.5 minutes and cleared 12 areas in the first hour. The first guardian clear took a median **1.8 hours**, with mean rider Power 144 against 130. AllMinerals reached that fight at mean Power 175. Separately, `CampaignSmoke.gd` stages 80 scrap and 50 minerals over three clears to verify the [example purchases](CAMPAIGN_LOOP.md#materials-and-spending) in Godot.

**Equipment:** Balanced gained Power from gear on a median 11 clears, from purchases on 15 and from either on 25. CompareTricks produced counts of 29, 16 and 41. CompareGear produced 33, 16 and 44. The median longest gap between gear gains was 31, 15 and 13 clears respectively. NoDrops accounted for 64 stalls, including 34 at the Crown. Seed 2135 reached the attempt limit at The Hollow with Balanced, ReactorFirst, ArmorFirst and SpendFirst.

**Rider gear:** CompareTricks and CompareGear follow the same trick selection rules. Allowing Visors, Hulls and Boards raised mean Power from 177 to 182 at the first guardian and from 818 to 877 at the last. The effect includes changes to later surveys, retries and equipment choices as Power changes. Check late guardian difficulty in game: both strategies already exceed the Crown's Power 500, and the model omits handling, many conditional bonuses and Attunement.

**Range:** Balanced cleared 3,753 of 14,998 guardian fights without a ranged flip or grab. CompareTricks did so in 353 of 15,000 fights; CompareGear in 372. Both comparison strategies use all three air tricks and equip Nose grab. See [earned flips](#earned-flips) for what happened with an input-driven rider.

The **11.4-hour** Balanced median remains below the [28–34 hour target](CAMPAIGN_LOOP.md#campaign-pacing). Median components were 4.8 hours on successful rides, 0.8 on failed attempts and 5.8 aboard ship. The campaign log's riding clock excludes ship time. The model does not measure time spent learning the opening controls, searching for a preferred objective or mastering trick rotations. Compare total session time, attack completions, damage and retries with live play before changing route length.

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
