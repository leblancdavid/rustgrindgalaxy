# Balance simulations

These tools model the [3D campaign](CAMPAIGN_LOOP.md#current-build). A simulated failure ends the attempt. In a live mission, a destroyed rider can respawn, lose half the carried resources and still extract. Verify physical landings, repeat timing, weather and route traversal in [live playtests](GAMEPLAY_REVIEW.md#verification-and-remaining-playtests).

Run from the repository root with the game's .NET SDK. The console project references the game assembly directly. It uses in-memory builds and never opens a save or starts Godot.

```sh
dotnet run --project tools/Simulation
dotnet run --project tools/Simulation -- 2500 731 baseline.csv
dotnet run --project tools/Simulation -- 1 972
```

Arguments are **runs per strategy**, **first seed**, and optionally a new CSV path. The default is 2,500 seeds starting at 731 for each of seven strategies. CSV output refuses to overwrite existing files. Replay any row with its seed and one run; compare the same strategy. Keep the code revision and .NET version alongside results.

## Reading the results

`PowerBench` feeds ten consecutive starts into the live `TrickSequence` without a landing. With equal base hits, the old uncapped decay delivered 1.998 full hits in total. The 25% floor delivers 3.5, including when two keys share one module. Alternating two different modules delivers 10. Landing between uses also restores full power. This isolates the repeat multiplier. Actual damage depends on completed tricks, sockets and target contact. The campaign forecast does not use these totals.

`PowerBench.cs` compares live `Campaign.Rating` with a separate 20-second starter-kit benchmark. One Ice Lance completion is possible every two seconds. Short jumps allow only 0.6 seconds. Ideal flip DPS divides hit damage by authored execution time after tuning, with no recovery. Incoming hits alternate projectile and contact, each for 20% of max HP. Hardlight triggers on two rail entries and absorbs one hit each. Effective HP divides capacity by the fraction of damage taken, with prevention capped at 75%. The window continues after nominal death. This gives 111.1 starter EHP; the older design example assumed smaller shields.

`Campaign.Rating` compares the best aerial attack at equal airtime. It counts each host’s strongest attack at full strength and additional attacks at half strength. Grind and Ultimate attacks contribute 20% and 6% of their estimated output. The benchmark checks these relationships, duplicate bindings and the absence of offensive sockets. Tuning Kickflip from −2 to +2 keeps Power at 100 and ideal DPS at 40. In the 0.6-second window, completions fall from ten to zero.

## Opening rides

Eight [FirstFlightSmoke](GAMEPLAY_REVIEW.md#first-hour-playtest) runs in Godot 4.6.3 .NET used survey seeds 731–738, fixed 60 Hz physics, normal hull damage and the campaign starter kit. Each run bought a second Basic probe immediately after equipping Nose grab. All 16 rides extracted. These are scripted inputs with advance knowledge of gap positions. The table uses one pass through the eight seeds before the arena checkpoint change; cargo varied on repeats.

| Ride | Seeds | Time to gate (s) | Observations |
|---|---|---:|---|
| Introductory Extraction | 731–738 | 58.5–66.6 | Median 62.8 s, mean horizontal speeds 237–270 px/s, 2.63 s in Lockdown, three perfect landings and no deaths on every ride |
| Recovery | 731, 733 | 94.8, 86.5 | Six and three defeats respectively |
| Courier | 732, 734, 735 | 84.5, 84.6, 82.0 | At least 60 s left on each 145 s clock |
| Miniboss | 736, 737 | 91.9, 176.3 | Both used Ice Lance and Chain Lightning. Three deaths on 737 left just two carried scrap and five minerals. |
| Time trial | 738 | 82.9 | 42.1 s left on a 125 s clock |

Opening cargo ranged from 8–11 scrap and 10–19 minerals before mission rewards. Paid landings returned 5–35 minerals. The Sentinel attack inputs lasted 5.7 and 8.1 seconds, excluding time outside close range and checkpoint travel.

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

Two more [KeeperSmoke sweeps](GAMEPLAY_REVIEW.md#first-guardian-comparison) used the same survey seeds, 731–738. All 96 additional rides extracted. Run seed, destination seed, mission Power and guardian HP matched the original 48 rides. The pilot opened inventory at each signal and sorted earned flips by **Power gain**. In the second sweep it searched for `ranged` first. Every selection raised Power and fit on key 3. The pilot used that flip in the arena, still followed with Nose grab, and restored the starter bindings before the next sector. It left the Ultimate unused.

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

All **144 additional rides** in three [guardian tests](GAMEPLAY_REVIEW.md#first-guardian-comparison) extracted. Seeds 731–738 matched the previous run seeds, destination seeds, sectors, mission Power and guardian HP. Each sweep accounted for all 48,880 HP in its damage log. Paired pilots matched rider Power and the selected item's name, level, execution time and socket IDs. They earned gear and upgrades through scripted settlements, restored the original bindings between sectors and left the Ultimate unused. Fight times include time away and recovery.

**Tap versus hold.** Both pilots equip the highest positive **Power gain** under **Hold attacks** on key 3. Both start the grab on ascent and queue the original Nose grab on key 2. One releases key 3 immediately. The other holds into descent, releasing when vertical speed reaches 165 px/s. This also delays the queued attack. Only time between reach and release counts as grip time.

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

`CampaignSim.cs` buys five probes per sector, clears each destination’s four areas in order, then returns to the first destination for the guardian. That gives **30 probes and 126 required clears** across six sectors. Each survey uses the current build Power and a random probe tier, falling back to Basic if needed. The first probe is free. Later Basic, Survey and Deep probes cost 3, 6 and 9 scrap. The first landing gets Extraction. Failed attempts retry the same area for free. When a Basic probe is unaffordable, the pilot revisits the first known Extraction on a full route, saves the payout and resumes surveying. This earns gear without advancing the campaign.

Game code supplies the charts, Power bands, route lengths, quotas, deadlines, base rewards, gear budgets, cargo types, equipment rolls, swap comparisons and upgrade prices. Clears 7 and 14 in each sector grant at least two finds. Counts include unused items and the guaranteed first Nose grab. The budget roll uses a separate seed from the individual drops. The simulation and Godot use different random generators; a simulation seed does not reproduce a survey sequence.

All strategies unlock the workshop after the first clear, upgrade core when both systems cap, and equip the free Ultimate in sector three. Each variant changes one part of **Balanced**, which buys hull with scrap while reserving a Basic probe, sets aside 3–7 plasma per clear for systems, prioritizes the lower of reactor and armor, and equips only flips that raise Power on key 1.

| Variant | Change from Balanced |
|---|---|
| ReactorFirst / ArmorFirst | Prioritize one system until it caps. |
| NoDrops | Ignore all found equipment to stress poor gear luck. |
| SpendFirst | Buy hull and ollie with available scrap, keeping no probe reserve except after a funding revisit. |
| RefineAll | Refine an assumed 15–25 minerals per clear and put the entire yield toward systems. This tests a larger mineral budget than the baseline. |
| CompareGear | Equip the first Nose grab, then check each new module in drop order using the ship's **Power gain** comparison. Equip a module only if it raises Power, preserving other bindings. Ignore loose parts and previously discarded options. |

The forecast credits base mission scrap only. It omits carried scrap, event bonuses, caches, sales, Courier tips, optional farming, socket installations and combo execution. It assigns plasma directly and assumes no unrefined minerals available for hull or ollie. Use the [mineral wheel pacing checks](COMBO_SYNERGIES.md#pacing-checks-for-playtests) to compare targeted clears with and without mining ships and drills. Temporary synergy boosts are excluded from loadout Power.

The simulator estimates speed (245–295 px/s with per-attempt variation), baseline skill (68–92%), combat seconds by goal and ship time (1–4 minutes after a clear, 45 seconds after a failure, 15 seconds per probe). The opening adds seven seconds for lessons, jumps and Lockdown, calibrated to the observed median. Each doubling of build Power relative to mission Power adds 25 percentage points to clear chance; bosses subtract 15 points. Relative Power also scales combat time after the opener. A timeout counts as a failure. Failed attempts award nothing. Twelve failed attempts on one area, an unaffordable Basic probe after a funding ride or an unaffordable engine ends the simulated run. A live player can keep revisiting for scrap.

Finish percentiles include finishers only. Sector hours are cumulative through each guardian; sector means cover players who cleared that sector. The CSV retains stalled runs with blank fields for uncleared sectors. `s1_ranged_air_trick` through `s6_ranged_air_trick` record whether a flip or grab had a ranged socket going into the guardian, before counting its drops. The model reports this flag without changing clear chance. First-hour clears count campaign progress at extraction. Power gains count all successful rides including funding revisits. A clear can raise Power both from gear and a purchase, and counts once in the combined total. A dry spell counts consecutive clears without either increase. The gear gap ignores purchases. These counts exclude the free Ultimate at travel.

## Current forecast

First-flight timing, spending and equipment checks with three air tricks and the ranged tie preference. .NET SDK 9.0.307, seeds 731–3230, 2,500 runs per strategy. **17,492 of 17,500** campaigns finished.

| Strategy | Finished | Hours p10 / median / p90 | Median failures | Median longest dry spell (clears) | Mean build Power at final guardian |
|---|---:|---:|---:|---:|---:|
| Balanced | 2,500 | 10.0 / 10.6 / 11.3 | 19 | 10 | 615 |
| ReactorFirst | 2,500 | 10.0 / 10.6 / 11.3 | 19 | 10 | 617 |
| ArmorFirst | 2,500 | 10.1 / 10.6 / 11.4 | 20 | 10 | 605 |
| NoDrops | 2,492 | 11.3 / 12.2 / 13.2 | 42 | 11 | 273 |
| SpendFirst | 2,500 | 10.1 / 10.7 / 11.4 | 19 | 10 | 617 |
| RefineAll | 2,500 | 9.5 / 9.9 / 10.3 | 7 | 20 | 909 |
| CompareGear | 2,500 | 9.6 / 9.9 / 10.4 | 7 | 8 | 935 |

Probe spending was **156 / 174 / 189 scrap** at p10 / median / p90 for finishers with a reserve and **153 / 171 / 189** for SpendFirst. Of the SpendFirst pilots, 423 needed no funding ride, 1,241 needed one and 836 needed two. All 2,077 recovered through free revisits. Carried scrap can reduce that need in live play. Eight NoDrops runs reached the attempt limit, four at each of the last two guardians. Seeds 2051 and 906 reproduce a stall in sectors five and six respectively.

**First hour:** Balanced reached the first clear in a median 1.3 minutes including the first probe, paid for the next probe at 18.6 minutes and cleared 13 areas in the first hour. SpendFirst took 22.2 minutes to buy its next probe and cleared 12 areas in that hour. Balanced reached the first guardian clear in a median **1.7 hours**, averaging 1.31 finds per clear in Rust Belt and 2.09 in Last Orbit.

**Gear:** Balanced gained Power from gear on a median 10 clears, from purchases on 23 and from either on 31. Comparing every new module produced counts of 27, 23 and 44. The median longest gap between gear gains fell from 30 to 15 clears. Mean Power at the Crown reached 935 against a target of 500.

**Range:** Balanced entered 3,580 of 15,000 guardian fights without a ranged flip or grab. CompareGear did so in 251 of 15,000 fights across 226 campaigns. CompareGear uses all three air tricks and equips Nose grab, so the difference includes the effect of keeping more attacks available. With four air tricks the same strategy entered 57 fights without a ranged option. See [earned flips](#earned-flips) for what happened with an input-driven rider.

The **10.6-hour** Balanced median remains below the [28–34 hour target](CAMPAIGN_LOOP.md#campaign-pacing). Median components were 4.5 hours on successful rides, 0.5 on failed attempts and 5.6 aboard ship. The campaign log's riding clock excludes ship time. The model does not measure time spent learning the opening controls, searching for a preferred objective or mastering trick rotations. Compare total session time, attack completions, damage and retries with live play before changing route length.

## Historical baseline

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
