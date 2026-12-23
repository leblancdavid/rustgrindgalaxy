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
| C | Open character stats at the terminal or pause to inspect the current rider. I switches to inventory; C or Esc closes the sheet. |
| Q | Trigger the equipped Ultimate when the gold bar is full. |
| Esc | Pause and check the mineral target and scrap. Esc resumes; Space abandons the cargo. |
| Space after a clear or death | Open results, then press again to return to the terminal. |

Gold pads launch; green pads boost. Blue beacons save a return point. Falling keeps cargo; destruction or abandonment loses unbanked minerals and scrap. Recovered modules stay in inventory.

The red orb shows current and maximum HP. Hover over a trick slot to see its effects. The upper-left caption identifies offensive casts; “No target” means an aimed attack found no valid enemy. Damage numbers show HP removed, combining rapid hits. Cyan brackets indicate protection, gold sparks show Static Discharge is armed, and red rings warn of enemy attacks.

The seventh slot holds the equipped Ultimate. A clean landing earns 15% for one completed aerial trick, 35% for two, 60% for three. A plain jump earns no combo charge. Trick damage adds 5% per HP removed and moving grinds add 12% per second. Starter Overclock grants damage immunity and contact attacks for four seconds. The bar drains in cyan during activation.

## Trick combat and loot

**Character stats:** Overview shows equipment power and execution times after tuning and trick speed, plus the unconditional damage bonus by mineral. Grab times exclude the hold. Offense, Defense, Movement and Utility show all 72 possible passives with equipped sources first. Scroll to see the rest. The Defense tab combines the appropriate passive reductions for contact and projectile hits. Properties lists original module rolls and, mid-mission, current channels, timers, stored gains and cooldowns.

Open **Inventory (I) → Materials** to compare carried cargo with ship storage and check [material uses](CAMPAIGN_LOOP.md#materials-and-spending). Press **Esc** to return to gear. After extraction, compare each material's carried count, reward and drill output against the gain and new storage balance.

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

Collect magnetic scrap from defeated machines. Extract to bank [campaign gear, loose parts and tuners](CAMPAIGN_LOOP.md#materials-and-spending). Open **Inventory** on the ship. Drag gear from the grid onto a highlighted slot around the rider. Flip and Grab fit keys 1–4; Jump, Grind and Ultimate have dedicated slots. Replacing a binding keeps the old module in inventory. During a mission, the loadout is read-only.

The grid holds spare modules and loose parts. Drag an equipped flip or grab to another numbered slot to bind it to both keys. It returns to the grid when its last binding is replaced. Three pips show Start, During and Complete sockets in order. Hover for details or select to pin and scroll. **▶ Active** shows what triggers, **◆ Passive** lists stat changes and **◇** marks empty sockets. The HUD shows up to three live effects or cooldowns; see **Stats → Properties** for the complete list.

For keyboard controls, select a flip or grab, choose a key and press **Equip**. **Augment** opens the selected trick at the Augments station. After one clear, unlock modifications, refining and crafting. Extract a part to keep its upgrades or salvage it for scrap. Drag a loose crystal onto an equipped trick to preview an empty trigger, or select the trigger and part at Augments. **Install** spends one installer. Craft tools at the Foundry. See [Trick modules](TRICK_SUBMODULES.md#playing-and-balancing-the-first-build) for timing, scaling and caps.

The [original properties](MODULE_PROPERTY_POOLS.md) remain available on Ollie and previously rolled items:

- **Ollie:** Launch effects fire on takeoff. Landing effects require a clean floor landing. Breach Kick needs a downward speed of at least 260 px/s.
- **Grind:** Entry bonuses and contact hits apply once per continuous line. Moving faster than 120 px/s builds Overcharge Rail damage. Radiant Edge pulses while moving with the balance marker in the middle half. Corrosive Rail Wake persists for 0.7 seconds after passing a spot.
- **Flip:** Each flip can hit each enemy once. Caustic Slice deals damage over time, Radiant Cutline can hit enemies behind the target, and Void Execution adds damage at half health or below. Quick Reset forgives a nearly finished flip on touchdown.
- **Grab:** Release effects require finishing recovery. Landing effects remain pending until a clean landing; catching a rail or missing the landing clears them. Shock Snap needs at least 120 px/s at release. Repeated releases in one jump trigger one set of landing effects.

Enemy markers: green for acid, blue for chill, purple for increased incoming damage and gold for distraction. Fractional repair accumulates until it restores a whole HP. Salvage effects pull nearby crystals and accelerate magnetic loot. Break effects destroy nearby shock hazards and open loot props.

## Mission selection

Choose a scenario beside **Launch Mission**. The terminal previews the biome order, objective and extra scrap for a successful extraction. The HUD shows the current biome, segment count and objective. Every scenario ends at the gate on the right.

| Scenario | Gate condition |
| --- | --- |
| Extraction | Reach the gate. |
| Time trial | Reach the gate before the timer expires. Inventory, character inspection and pause stop the clock. |
| Hunt | Defeat 3–5 enemies, depending on tier. |
| Miniboss | Defeat the Sentinel in the final stretch. Watch for aimed shots. |
| Boss | Defeat the Warden. Its three-shot fan becomes five shots at half health. |
| Salvage | Collect 4–8 minerals. Scrap does not count toward the quota. |

The green gate saves cargo and awards the displayed bonus immediately. Each terminal upgrade costs 4, 7, 10, 13, then 16 salvage, spending scrap first and the most abundant minerals next. Hull adds one HP per level. The ollie module adds 16 px/s per level to ground and rail takeoffs. These are initial tuning values.

## Route events

The 12-segment opening extraction introduces a ravine with a high rail, a gap and a short lockdown on segments 3, 6 and 10. Full missions place one lockdown and one bonus event in random order on segment 6 and the fifth segment from the end. Events pay once per run. Missing a bonus leaves the route open.

| Event | Goal | Scrap |
| --- | --- | --- |
| Lockdown | Survive between the red fields for 14 seconds or clear three waves. The opener uses eight seconds and two waves. The mission clock stops while trapped. | 4 |
| Relay | Reach the cyan gate in 4.6 seconds. | 2 |
| Crystal run | Collect four of six minerals before the gate. | 2 |
| Intercept | Defeat two of three drones within ten seconds before passing the gate. | 2 |

Run `--headless --fixed-fps 60 --quit-after 3600 --script res://tools/EventSmoke.gd -- --mission-smoke --campaign` to test the opening barrier, inventory pause, release, repeat visits and full-mission events. Look for `EVENT SMOKE PASSED`.

## Findings and implementation

- Startup previously entered the sandbox, bypassing mission state. The game now opens `MissionTerminal` and follows `World → MissionResults → MissionTerminal`. The save is `user://savegame.json`; new fields default to zero. Missions cannot be resumed after closing the game.
- Standard routes contain 18–22 segments of 1,280 px, increasing by one per tier. The target average is at most 2:30 including combat. Boss fights and falls can extend individual missions. Checkpoints appear every five segments. Downhill acceleration stops adding speed at 1.6× ground speed. Green pads refresh the boost and add horizontal speed up to their multiplier.
- Each destination keeps a contiguous sequence of two or three biomes. Ships and stations use industrial and abandoned station sections. Planet routes follow compatible paths such as hills → jungle → ruins or mountains → caves → underwater. Underwater uses the normal hoverboard controls. Transition segments announce the region, blend the sky and deck and have no new enemy spawns.
- Ten shared layouts include flat connectors, ramps, split platforms, half-pipes and gaps with rail crossings. Each biome adds a distinct terrain profile, its reverse and its vertical inversion, with rails following the terrain. The generator aligns floor heights and limits elevation drift.
- Each full mission draws one traversal challenge near extraction. Spillway → Roller Exit links a boosted downhill grind into rolling rails. Viaduct → Drop Steps connects a high transfer route to descending rail steps. Launch Catch uses a gold pad to reach an overhead rail. Pump Track has short, separated grinds. Split Bowl offers a high shortcut above a lower rail chain. Kicker pairs a speed pad and uphill takeoff with an elevated catch. Look for the secondary mineral above each line. Missing a transfer leaves a continuous lower deck.
- Each full mission draws one of five gap crossings: the introductory rail gap, a raised landing, two jumps with a recharge island, a 510 px cable crossing or a long jump to a lower shelf. Jump onto the cable with Shift held and use left/right to balance. Gold stripes mark takeoff and cyan marks the landing. Each crossing has an approach beacon, a mineral reward and no enemy or hazard spawns.
- Standard planet missions have a three-tile descent in the first biome, with shorter terrain profiles in later biomes. Hills have short rollers, dunes have wider crests and snow peaks have the steepest sustained grade. The curve begins and ends level, with no forced launches, rails, traps or enemy spawns along its 3,840 px length. Release the direction key to coast or charge a jump for tricks. The existing 2D simulation and the smooth-shaded 3D mesh use the same height samples every 8 px.
- Tricking previously had no offensive contact handler. `EnemyBase` now checks the rider's trick and grind state on entry and defers damage until after the physics callback. Unstable rails increase balance noise because the current grind controller derives speed from entry momentum.
- `MissionView3D` maps `(x, y)` to `(x, -y, z)` and follows the rider with a tilted orthographic camera. `PlaceholderModels` builds primitive meshes and extrudes collision polygons. Replace individual model builders here. Keep the board origin at the existing animation pivot; its pitch and yaw come from the trick controller. Menus and HUD remain on the canvas.
- Alongside raiders and scouts, a Combat Drone on the second tile warns before firing three shots. Non-boss routes end with a BombBot. Distant enemies sleep until approached.

## Verification and remaining playtests

```sh
dotnet build
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/MissionSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/TrickSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 4000 --script res://tools/SocketSmoke.gd -- --mission-smoke --all-effects

godot --headless --fixed-fps 60 --quit-after 4000 --script res://tools/RouteSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 37000 --script res://tools/RouteSmoke.gd -- --mission-smoke --ride

godot --headless --fixed-fps 60 --quit-after 4000 --script res://tools/DownhillSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 3200 --script res://tools/CrossingSmoke.gd -- --mission-smoke
```

`RouteSmoke` checks 1,000 route plans, probes both sides of deck joins in live missions, completes each objective using controlled damage and positioning, and tests timeout. The separate `--ride` mode rides right, charges jumps and balances on long crossings with damage disabled. Require `ROUTE SMOKE PASSED` for each run.

`CrossingSmoke` deliberately misses the first jump, checks the checkpoint and rides all five crossings with starter equipment at 1.05× gravity. Require `CROSSING SMOKE PASSED`.

`DownhillSmoke` rides a descent in each of the three biomes and checks acceleration, distance and continuous ground contact through both internal seams. Omit `--headless` for screenshots. Require `DOWNHILL SMOKE PASSED`.

Require `MISSION SMOKE PASSED` with no script or engine errors. The script resets `user://mission-smoke.json`. Omit `--headless` for screenshots in `user://`. It exercises probe and launch, pause, movement, rail entry, contact combat, jump, fall recovery, pickups, extraction, purchases, upgraded takeoff, death and saved totals. It moves actors into position for some checks and injects scrap to exercise spending. It does not prove every generated route can be cleared by hand.

The mission test also checks starter trick hits, protection, a two-trick chain, Ultimate charging, enemy warnings, burst fire, self-destruction, gear selection and save reload. Run the tests sequentially because they share the isolated save. Require `TRICK SMOKE PASSED` for the second test. It checks all 72 legacy properties for resolution and display, samples 512 item rolls, and exercises six fixed loadouts. The third test requires `ALL EFFECTS DISPATCHED` and `SOCKET SMOKE PASSED`. It checks catalog rolls, workshop transactions, legacy migration, grab channeling, grind exit, simultaneous Q and grab, and dispatch of each active through all three slots. Dispatch coverage does not verify every effect magnitude or environmental interaction.

Playtest wide gaps, steep rail transitions and late checkpoints across tiers. Check if jump charge, landing tolerance, hazards and drone fire are readable at speed. The 3D blockout still uses the hidden sprite transforms for poses and does not reproduce every 2D animation or particle effect.
