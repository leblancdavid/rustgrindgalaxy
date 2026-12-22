# Gameplay review and playtest guide

Run the project in Godot 4.6.3 .NET. Start with **Basic Probe**, select a discovery, then **Launch Mission**. Probes are free. Repeating a discovery rolls a new route. `ProcGenTest.tscn` remains a separate 2D sandbox with invulnerability.

## Ride, recover, extract

| Input | Action |
| --- | --- |
| Left / Right | Accelerate, rotate in the air, or correct balance on a rail. Release to coast. |
| Space | Hold up to half a second on ground or rail, then release to ollie. |
| Shift | Hold while descending onto a gold rail. Keep the white mark centered. Ollie to leave early. |
| 1–4 / Enter | Air tricks / grab. Enter also maps to accept on the ground. Level the board before landing. |
| Esc | Pause. Esc resumes; Space abandons the cargo. |
| Space after a clear or death | Open results, then press again to return to the terminal. |

Grind or perform an active trick through a raider or drone to deal two contact damage. Ordinary contact, bullets and shock hazards still hurt. Gold pads launch; green pads boost. Blue beacons save a return point. Falling keeps cargo; destruction or abandonment loses the current haul.

Collect the HUD mineral quota, then ride through the gate at the right end. Scrap helps pay for upgrades but does not count toward extraction. The green gate saves cargo immediately. Each terminal upgrade costs 4, 7, 10, 13, then 16 salvage, spending scrap first and the most abundant minerals next. Hull adds one HP per level. The ollie module adds 16 px/s per level to ground and rail takeoffs. These are initial tuning values.

## Findings and implementation

- Startup previously entered the sandbox, bypassing mission state. The game now opens `MissionTerminal` and follows `World → MissionResults → MissionTerminal`. The save is `user://savegame.json`; new fields default to zero. Missions cannot be resumed after closing the game.
- Several tile marker groups were empty. The old route populated only the initial tiles, with the gate at a provisional position until streaming ended. `TileLevelIndustrial` now builds four to six tiles including both flat ends before spawning actors. The two ends supply eight crystals, covering the maximum quota even without random loot. The gate sits at riding height. Fall limits follow tile elevation.
- Tricking previously had no offensive contact handler. `EnemyBase` now checks the rider's trick and grind state on entry and defers damage until after the physics callback. Unstable rails increase balance noise because the current grind controller derives speed from entry momentum.
- `MissionView3D` maps `(x, y)` to `(x, -y, z)` and follows the rider with a tilted orthographic camera. `PlaceholderModels` builds primitive meshes and extrudes collision polygons. Replace individual model builders here. Keep the board origin at the existing animation pivot; its pitch and yaw come from the trick controller. Menus and HUD remain on the canvas.
- All destinations share the catwalk generator. Industrial towers, derelict structures and surface peaks use different scenery. The older small surface and derelict scenes remain available as project assets. Only the raider and drone are in the mission roster. Additional enemy types and projectiles need dedicated visuals before enabling them.

## Verification and remaining playtests

```sh
dotnet build
godot --headless --fixed-fps 60 --quit-after 550 --script res://tools/MissionSmoke.gd -- --mission-smoke
```

Require `MISSION SMOKE PASSED` with no script or engine errors. The script resets `user://mission-smoke.json`. Omit `--headless` for screenshots in `user://`. It exercises probe and launch, pause, movement, rail entry, contact combat, jump, fall recovery, pickups, extraction, purchases, upgraded takeoff, death and saved totals. It moves actors into position for some checks and injects scrap to exercise spending. It does not prove every generated route can be cleared by hand.

Playtest wide gaps, steep rail transitions and late checkpoints across tiers. Check if jump charge, landing tolerance, hazards and drone fire are readable at speed. The 3D blockout still uses the hidden sprite transforms for poses and does not reproduce every 2D animation or particle effect. The larger campaign, boss encounters and a general equipment inventory remain design goals.
