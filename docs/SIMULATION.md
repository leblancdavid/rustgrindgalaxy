# Balance simulations

These tools model the [3D campaign](CAMPAIGN_LOOP.md#current-build). A simulated failure ends the attempt. In a live mission, a destroyed rider can respawn, lose half the carried resources and still extract. Verify physical landings, repeat timing, weather and route traversal in [live playtests](GAMEPLAY_REVIEW.md#verification-and-remaining-playtests).

Run from the repository root with the game's .NET SDK. The console project references the game assembly directly. It uses in-memory builds and never opens a save or starts Godot.

```sh
dotnet run --project tools/Simulation
dotnet run --project tools/Simulation -- 2500 731 baseline.csv
dotnet run --project tools/Simulation -- 1 972
```

Arguments are **runs per strategy**, **first seed**, and optionally a new CSV path. The default is 2,500 seeds starting at 731 for each of four strategies. CSV output refuses to overwrite existing files. Replay any row with its seed and one run; compare the same strategy. Keep the code revision and .NET version alongside results.

## Reading the results

`PowerBench` feeds ten consecutive starts into the live `TrickSequence` without letting the repeat window expire. With equal base hits, the old uncapped decay delivered 1.998 full hits in total. The 25% floor delivers 3.5, including when two keys share one module. Alternating two different modules delivers 10. This isolates the repeat multiplier. Actual damage depends on completed tricks, sockets and target contact. The campaign forecast does not use these totals.

`PowerBench.cs` compares live `Campaign.Rating` with a separate 20-second starter-kit benchmark. One Ice Lance completion is possible every two seconds. Short jumps allow only 0.6 seconds. Ideal flip DPS divides hit damage by authored execution time after tuning, with no recovery. Incoming hits alternate projectile and contact, each for 20% of max HP. Hardlight triggers on two rail entries and absorbs one hit each. Effective HP divides capacity by the fraction of damage taken, with prevention capped at 75%. The window continues after nominal death. This gives 111.1 starter EHP; the older design example assumed smaller shields.

`Campaign.Rating` compares the best aerial attack at equal airtime. It counts each host’s strongest attack at full strength and additional attacks at half strength. Grind and Ultimate attacks contribute 20% and 6% of their estimated output. The benchmark checks these relationships, duplicate bindings and the absence of offensive sockets. Tuning Kickflip from −2 to +2 keeps Power at 100 and ideal DPS at 40. In the 0.6-second window, completions fall from ten to zero.

## Campaign assumptions

`CampaignSim.cs` buys five probes per sector, clears each destination’s four areas in order, then returns to the first destination for the guardian. That gives **30 probes and 126 clears** across six sectors. Each survey uses the current build Power and a random probe tier, falling back to Basic if needed. The first probe is free. Later Basic, Survey and Deep probes cost 3, 6 and 9 scrap. The first landing gets Extraction. Failed attempts retry the same area for free. There are no optional probes or repeat clears for extra loot.

Game code supplies the charts, Power bands, route lengths, quotas, deadlines, base rewards, gear budgets, cargo types, flip rolls and upgrade prices. Clears 7 and 14 in each sector grant at least two finds. Counts include unused items and the guaranteed first Nose grab. The budget roll uses a separate seed from the individual drops.

All strategies buy hull while reserving enough scrap for a Basic probe, unlock the workshop after the first clear, refine an assumed 3–7 minerals per clear, upgrade core when both systems cap, and equip the free Ultimate in sector three. Balanced buys the lower system level first. ReactorFirst and ArmorFirst prioritize one until capped. These three equip only flips that raise Power. NoDrops buys balanced systems and ignores all found equipment to stress poor gear luck.

The forecast credits base mission scrap only. It omits bonus events, caches, sales, Courier tips, retries for profit, socket installations and combo execution. Use the [mineral wheel pacing checks](COMBO_SYNERGIES.md#pacing-checks-for-playtests) to compare targeted clears with and without mining ships and drills. Temporary synergy boosts are excluded from loadout Power.

The simulator estimates speed (245–295 px/s with per-attempt variation), baseline skill (68–92%), combat seconds by goal and ship time (1–4 minutes after a clear, 45 seconds after a failure, 15 seconds per probe). Each doubling of build Power relative to mission Power adds 25 percentage points to clear chance; bosses subtract 15 points. Relative Power also scales combat time. A timeout counts as a failure. Failed attempts award nothing. Twelve failed attempts on one area, an unaffordable Basic probe or an unaffordable engine ends the simulated run. A live player can revisit a known area to earn scrap.

Finish percentiles include finishers only. Sector hours are cumulative through each guardian; sector means cover players who cleared that sector. The CSV retains stalled runs with blank fields for uncleared sectors. A dry spell counts consecutive clears without a Power increase from loot or spending. The free Ultimate at travel is excluded from that count.

## Current forecast

Landing charts, paid probes and revised Power and system costs, working tree based on `7c2ee56`. .NET SDK 9.0.307, seeds 731–3230, 2,500 runs per strategy.

| Strategy | Finished | Hours p10 / median / p90 | Median failures | Median longest dry spell (clears) | Mean build Power at final guardian |
|---|---:|---:|---:|---:|---:|
| Balanced | 2,500 | 10.0 / 10.6 / 11.3 | 19 | 10 | 615 |
| ReactorFirst | 2,500 | 10.1 / 10.6 / 11.3 | 19 | 10 | 617 |
| ArmorFirst | 2,500 | 10.1 / 10.6 / 11.4 | 20 | 10 | 605 |
| NoDrops | 2,492 | 11.3 / 12.2 / 13.2 | 42 | 11 | 273 |

Probe spending was **156 / 174 / 189 scrap** at p10 / median / p90 for finishers in every strategy. No run stalled on a probe or engine purchase under the reserve policy. Eight NoDrops runs reached the attempt limit, four at each of the last two guardians. Seeds 2051 and 906 reproduce a stall in sectors five and six respectively.

Balanced reached the first guardian clear in a median **1.7 hours**, averaging 1.31 finds per clear in Rust Belt. By Last Orbit that rose to 2.09 finds per clear. The median campaign gained Power on 31 clears. Measure the first hour, spending choices and gaps between useful drops with new players, including those who spend their last scrap before buying a probe.

The **10.6-hour** Balanced median remains below the [28–34 hour target](CAMPAIGN_LOOP.md#campaign-pacing). The forecast includes estimated ship time, unlike the campaign log’s riding clock. It does not measure time spent learning the opening controls, searching for a preferred objective or mastering trick rotations. Compare total session time, attack completions, damage and retries with live play before changing route length or guardian health.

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
