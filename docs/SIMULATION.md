# Balance simulations

These tools model the [3D campaign](CAMPAIGN_LOOP.md#current-build). A failed attempt in the forecast is distinct from destruction during a live mission: the rider can respawn, lose half the carried resources and still extract. The benchmark does not exercise physical landings, repeat-key timing, weather or route traversal. Verify those in [live playtests](GAMEPLAY_REVIEW.md#verification-and-remaining-playtests).

Run from the repository root with the game's .NET SDK. The console project references the game assembly directly. It uses in-memory builds and never opens a save or starts Godot.

```sh
dotnet run --project tools/Simulation
dotnet run --project tools/Simulation -- 2500 731 baseline.csv
dotnet run --project tools/Simulation -- 1 972
```

Arguments are **runs per strategy**, **first seed**, and optionally a new CSV path. The default is 2,500 seeds starting at 731 for each of four strategies. CSV output refuses to overwrite existing files. Replay any row with its seed and one run; compare the same strategy. Keep the code revision and .NET version alongside results.

## Reading the results

`PowerBench` also feeds ten consecutive starts into the live `TrickSequence` without letting the repeat window expire. With equal base hits, the old uncapped decay delivered 1.998 full hits in total. The 25% floor delivers 3.5; alternating two keys delivers 10. This isolates the repeat multiplier. Actual damage depends on completed tricks, sockets and target contact. The campaign forecast does not use these totals.

`PowerBench.cs` compares live `Campaign.Rating` with a separate 20-second starter-kit benchmark. One Ice Lance completion is possible every two seconds. Short jumps allow only 0.6 seconds. Ideal flip DPS divides hit damage by authored execution time after tuning, with no recovery. Incoming hits alternate projectile and contact, each for 20% of max HP. Hardlight triggers on two rail entries and absorbs one hit each. Effective HP divides capacity by the fraction of damage taken, with prevention capped at 75%. The window continues after nominal death. This gives 111.1 starter EHP; the older design example assumed smaller shields.

`CampaignSim.cs` runs each strategy through the authored contracts. All strategies buy hull, unlock the workshop after the first clear, refine 3–7 assumed minerals per clear, upgrade core when both systems cap, and equip the free Ultimate in sector three. Balanced buys the lower system level first. ReactorFirst and ArmorFirst prioritize one until capped. These three accept only flips that increase equipped Power. NoDrops buys balanced systems and ignores all found equipment to stress poor gear luck. Finds include unused items.

The forecast does not play out combos or budget individual minerals for submodule upgrades. Use the [mineral wheel pacing checks](COMBO_SYNERGIES.md#pacing-checks-for-playtests) to compare targeted clears with and without mining ships and drills. Temporary synergy boosts are excluded from loadout Power.

One random probe tier per sector fixes the site band. Game code supplies the survey, ratings, route lengths, quotas, deadlines, scrap rewards, gear budgets, cargo types, flip rolls and upgrade prices. The simulator estimates speed (245–295 px/s with per-attempt variation), baseline skill (68–92%), combat seconds by goal, and ship time (1–4 minutes). Each doubling of build Power relative to mission Power adds 25 percentage points to clear chance; bosses subtract 15 points. Relative Power also scales combat time. These assumptions require playtest data. A timeout counts as a failure. Failed attempts award nothing. Twelve failed attempts on one objective or an unaffordable engine ends that run.

Finish percentiles include finishers only. Sector hours are cumulative through each guardian; sector means cover players who cleared that sector. The CSV retains stalled runs with blank fields for uncleared sectors. A dry spell counts consecutive clears without a Power increase from loot or spending. The free Ultimate at travel is excluded from that count.

## Current forecast

The working tree based on `89e5ee6` with the [expanded trick catalog](TRICK_SUBMODULES.md#trick-identity-timing-and-power) (SDK 9.0.307, seeds 731–3230) gives a **9.6-hour** median for Balanced, ReactorFirst and ArmorFirst. All 2,500 runs per strategy finished, with mean final boss build Power of 1,102, 1,107 and 1,095 respectively. NoDrops finished 2,499 runs at a 10.8-hour median and 439 mean Power. Seed 2135 reached the attempt limit at the sector five boss. The model does not measure time spent learning the opening controls or alternating trick keys.

## Historical baseline

Seeds 731–3230, 10,000 campaigns:

| Strategy | Finished | Median hours | Median failures | Mean build Power at final boss |
|---|---:|---:|---:|---:|
| Balanced | 2,500 | 24.2 | 8 | 1,098 |
| ReactorFirst | 2,500 | 24.2 | 8 | 1,103 |
| ArmorFirst | 2,500 | 24.2 | 8 | 1,091 |
| NoDrops | 2,495 | 27.1 | 27 | 439 |

Balanced reaches the 500-Power finale earlier than the [28–34 hour target](CAMPAIGN_LOOP.md#campaign-pacing). The model uses Power to predict success, so this is a reason to test the rating independently. Measure actual attack completions, hit damage, time spent riding and retry rates before increasing boss health or route length. The older smoke forecast uses different travel speeds and ignores gear effects on survival.

## Extending a tuning pass

1. For a mechanic, add a controlled case to `PowerBench.Run` and an expected relationship. Model new triggers explicitly in `Measure` or give them a dedicated benchmark. The current benchmark covers the starter attack and shield only.
2. For a spending policy, add a `Strategy` and its choices in `CampaignSim`. `Program.cs` runs each strategy over the same seeds. Keep authored formulas in game code and player behavior assumptions in the simulator.
3. Compare CSVs using strategy and seed. Check completion counts alongside percentiles. Regression checks stop the command on broken benchmark relationships, inconsistent settlement totals or a non-repeatable first seed. Pacing targets are advisory.
