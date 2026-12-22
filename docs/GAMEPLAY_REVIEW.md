# Gameplay review and playtest guide

See the [feature roadmap](FEATURE_ROADMAP.md) for integration priorities, design decisions and gaps between the plans and the playable build.

Run the project in Godot 4.6.3 .NET. Start with **Basic Probe**, select a discovery, then **Launch Mission**. Probes are free. Repeating a discovery rolls a new route. `ProcGenTest.tscn` remains a separate 2D sandbox with invulnerability.

## Ride, recover, extract

| Input | Action |
| --- | --- |
| Left / Right | Accelerate, rotate in the air, or correct balance on a rail. Release to coast. |
| Space | Hold up to half a second on ground or rail, then release to ollie. |
| Shift | Hold while descending onto a gold rail. Keep the white mark centered. Ollie to leave early. |
| 1–4 | Tap for a flip, hold for a grab, according to the equipped technique. Level the board before landing. |
| I | Inspect inventory. During a mission, this pauses the ride. Press I or Esc to resume. |
| Q | Trigger the equipped Ultimate when the gold bar is full. |
| Esc | Pause and check the mineral target and scrap. Esc resumes; Space abandons the cargo. |
| Space after a clear or death | Open results, then press again to return to the terminal. |

Gold pads launch; green pads boost. Blue beacons save a return point. Falling keeps cargo; destruction or abandonment loses unbanked minerals and scrap. Recovered modules stay in inventory.

The red orb shows current and maximum HP. Hover over a trick slot to see its effects. The upper-left caption identifies offensive casts; “No target” means an aimed attack found no valid enemy. Damage numbers show HP removed, combining rapid hits. Cyan brackets indicate protection, gold sparks show Static Discharge is armed, and red rings warn of enemy attacks.

The seventh slot holds the equipped Ultimate. A clean landing earns 15% for one completed aerial trick, 35% for two, 60% for three. A plain jump earns no combo charge. Trick damage adds 5% per HP removed and moving grinds add 12% per second. Starter Overclock grants damage immunity and contact attacks for four seconds. The bar drains in cyan during activation.

## Trick combat and loot

| Starter | Attack | Protection | Movement |
| --- | --- | --- | --- |
| Impact Ollie | Clean floor landing bursts within 56 px | 0.25s after landing | +22 px/s directional takeoff |
| 50-50 Grind | Static Discharge on contact | Hardlight Shield on entry | Rail Accelerator on controlled exit after 0.30 s |
| 1 Kickflip | Flamethrower during rotation | Kiln Plating on start | Rocket Kick on completion |
| 2 Nose Grab | Frost Nova after release recovery | Heat Screen, then Mirror Coil while held | Hold longer to ramp the shield; leave time for release |
| 3 Varial | Ice Lance on start, Chain Lightning on completion | — | Salvage Magnet pulls pickups during rotation |
| 4 Tail Grab | Entropy Tag, sustained Prism Beam, Acid Spit on release | Longer invulnerability after taking damage | Wider safe landing angle |
| Overclock | Blast Furnace, Halo Blades and Frost Nova | Four seconds of immunity | Ride and perform normal tricks while active |

A failed landing cancels pending landing effects and unfinished tricks. Catching a rail consumes the pending ollie. For a quick combo, fully charge Space, release, press 1 and tap 2 during the flip. Leave time for the grab to finish before touchdown.

Defeating a machine drops one magnetic scrap pickup. The first kill each mission also awards a module directly; subsequent kills have a 35% chance. Open **Inventory** at the terminal. The left column shows equipped gear. The grid includes all modules with their bound keys, three mineral sockets in trigger order and loose crystals. Hover to inspect, select to keep the details open and scroll to compare with the item being replaced. Swaps apply to the next launch.

See [Trick modules](TRICK_SUBMODULES.md#playing-and-balancing-the-first-build) for timing, drop rates, scaling and caps. Select a flip or grab, choose a key and press **Equip**. Select **Workshop** to inspect a trick, then unlock modifications after one clear. Extract an item to keep its upgrades, or salvage it for scrap. Choose an empty trigger and a loose item to install. The Ultimate slot accepts only Ultimate tricks and amplifies the installed submodules.

The [original properties](MODULE_PROPERTY_POOLS.md) remain available on Ollie and previously rolled items:

- **Ollie:** Launch effects fire on takeoff. Landing effects require a clean floor landing. Breach Kick needs a downward speed of at least 260 px/s.
- **Grind:** Entry bonuses and contact hits apply once per continuous line. Moving faster than 120 px/s builds Overcharge Rail damage. Radiant Edge pulses while moving with the balance marker in the middle half. Corrosive Rail Wake persists for 0.7 seconds after passing a spot.
- **Flip:** Each flip can hit each enemy once. Caustic Slice deals damage over time, Radiant Cutline can hit enemies behind the target, and Void Execution adds damage at half health or below. Quick Reset forgives a nearly finished flip on touchdown.
- **Grab:** Release effects require finishing recovery. Landing effects remain pending until a clean landing; catching a rail or missing the landing clears them. Shock Snap needs at least 120 px/s at release. Repeated releases in one jump trigger one set of landing effects.

Enemy markers: green for acid, blue for chill, purple for increased incoming damage and gold for distraction. Fractional repair accumulates until it restores a whole HP. Salvage effects pull nearby crystals and accelerate magnetic loot. Break effects destroy nearby shock hazards and open loot props.

Collect the mineral quota, then ride through the gate at the right end. Scrap helps pay for upgrades but does not count toward extraction. The green gate saves cargo immediately. Each terminal upgrade costs 4, 7, 10, 13, then 16 salvage, spending scrap first and the most abundant minerals next. Hull adds one HP per level. The ollie module adds 16 px/s per level to ground and rail takeoffs. These are initial tuning values.

## Findings and implementation

- Startup previously entered the sandbox, bypassing mission state. The game now opens `MissionTerminal` and follows `World → MissionResults → MissionTerminal`. The save is `user://savegame.json`; new fields default to zero. Missions cannot be resumed after closing the game.
- Several tile marker groups were empty. The old route populated only the initial tiles, with the gate at a provisional position until streaming ended. `TileLevelIndustrial` now builds four to six tiles including both flat ends before spawning actors. The two ends supply eight crystals, covering the maximum quota even without random loot. The gate sits at riding height. Fall limits follow tile elevation.
- Tricking previously had no offensive contact handler. `EnemyBase` now checks the rider's trick and grind state on entry and defers damage until after the physics callback. Unstable rails increase balance noise because the current grind controller derives speed from entry momentum.
- `MissionView3D` maps `(x, y)` to `(x, -y, z)` and follows the rider with a tilted orthographic camera. `PlaceholderModels` builds primitive meshes and extrudes collision polygons. Replace individual model builders here. Keep the board origin at the existing animation pivot; its pitch and yaw come from the trick controller. Menus and HUD remain on the canvas.
- All destinations share the catwalk generator. Industrial towers, derelict structures and surface peaks use different scenery. Alongside raiders and scouts, a Combat Drone on the second tile warns before firing three shots. The final BombBot chases for four seconds and explodes for two damage within 48 px. Destroying it early disarms it.

## Verification and remaining playtests

```sh
dotnet build
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/MissionSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/TrickSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 4000 --script res://tools/SocketSmoke.gd -- --mission-smoke --all-effects
```

Require `MISSION SMOKE PASSED` with no script or engine errors. The script resets `user://mission-smoke.json`. Omit `--headless` for screenshots in `user://`. It exercises probe and launch, pause, movement, rail entry, contact combat, jump, fall recovery, pickups, extraction, purchases, upgraded takeoff, death and saved totals. It moves actors into position for some checks and injects scrap to exercise spending. It does not prove every generated route can be cleared by hand.

The mission test also checks starter trick hits, protection, a two-trick chain, Ultimate charging, enemy warnings, burst fire, self-destruction, gear selection and save reload. Run the tests sequentially because they share the isolated save. Require `TRICK SMOKE PASSED` for the second test. It checks all 72 legacy properties for resolution and display, samples 512 item rolls, and exercises six fixed loadouts. The third test requires `ALL EFFECTS DISPATCHED` and `SOCKET SMOKE PASSED`. It checks catalog rolls, workshop transactions, legacy migration, grab channeling, grind exit, simultaneous Q and grab, and dispatch of each active through all three slots. Dispatch coverage does not verify every effect magnitude or environmental interaction.

Playtest wide gaps, steep rail transitions and late checkpoints across tiers. Check if jump charge, landing tolerance, hazards and drone fire are readable at speed. The 3D blockout still uses the hidden sprite transforms for poses and does not reproduce every 2D animation or particle effect.
