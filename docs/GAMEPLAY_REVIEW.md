# Gameplay review and playtest guide

See the [feature roadmap](FEATURE_ROADMAP.md) for integration priorities, design decisions and gaps between the plans and the playable build.

Run the [3D project](../README.md) in Godot 4.6 .NET. Start a new game, ride to **Bridge**, press **E**, send a free **Basic Probe**, select a discovery and choose **Launch Mission**. Repeating a discovery rolls a new route.

## Menus and saves

New campaigns start with [four animated shots](ENVIRONMENT_INVENTORY.md#title-and-opening-shots). Enter, A or a left click advances; Esc or Start skips to the ship. Each shot advances automatically after eight seconds. The closing signal is visible with sound off. Continue and Load go directly to the ship. Read the transcript and unlocked messages in **Bridge → Log**. The active riding clock counts time in settled missions, including failures and side jobs. It excludes menus, the ship, Practice and races. Older saves begin counting from their first ride after the update.

**Continue** opens the most recently saved readable campaign. **New game** and **Load game** show three slots with sector, clears and timestamp. Files are `user://savegame.json`, `user://savegame-2.json` and `user://savegame-3.json`. Replacing a campaign creates a timestamped `.bak` beside that slot. Unreadable files are protected. Save on the ship; leaving a mission forfeits unbanked cargo. There is no mid-ride resume.

Settings are shared across slots in `user://settings.cfg`. Assigning an occupied key swaps the bindings. Graphics and audio include window mode and size, VSync, frame limit, MSAA, 3D render scale and volume. Choose **Apply** to save. Controls below use defaults.

**Controller** swaps assigned buttons. Use the left stick or D-pad to ride, A to jump, LB to grind, X/Y/RB/D-pad up for tricks and L3 for Ultimate. D-pad down operates stations, View opens inventory, R3 opens stats and Start pauses. Button prompts follow the active device.

**Sound and accessibility** controls four audio buses, damage numbers, rail highlights, controller vibration and tutorial hints. **Steady camera and reduce motion** fixes the camera lead, holds the opening shots still, removes the board wake and pauses decorative movement. Shockwaves appear at their full radius and fade in place. **Reduce impact flashes** dims casts and sparks and turns off the extra light from attacks and explosions. Both options steady lightning, rail glints and board lighting. Attack warnings and moving platforms remain visible.

Slot previews and loading share campaign and equipment validation. Failed ship transactions, including probe launches, equip changes and purchases, roll back. If settlement cannot save, the results screen retains the earned rewards in memory. Resolve the storage issue and choose **Retry save and return** before closing the game.

## First flight

Follow the Bridge prompts to launch Extraction. The guide above the trick bar uses your assigned keys. Try a fully charged jump and tap **1** as you rise. The first raider is a stationary, harmless practice target. Finish the flip before landing, hold **Shift** to catch a rail, and cross the gap. The lessons are optional and repeat on opening attempts until your first clear. On return, open **I**. Nose grab is selected with an available key when possible. Choose **Equip** to add it.

**Next 50%** on a trick or grind slot shows how much active power another immediate use would have. Repeats drop to 25% and stay there. Start a different numbered trick or grind, or let the window expire while off the rail and out of tricks. The Ultimate is independent.

## Ride, recover, extract

| Input | Action |
| --- | --- |
| Left / Right | Accelerate, rotate in the air, or correct balance on a rail. Release to coast. |
| Space | Hold up to half a second on ground or rail, then release to ollie. Release up to 0.10 s after riding off an edge. Press up to 0.12 s before landing to queue the next jump. |
| Shift | Hold while descending onto a gold rail for 3 extra pixels of catch range above and below it. Keep the white needle centered. Ollie to leave early. |
| 1–4 | Tap for a flip, hold for a grab, according to the equipped technique. Level the board before landing. |
| I | Inspect inventory. During a mission, this pauses the ride. Press I or Esc to resume. |
| C | Open character stats at the terminal or pause to inspect the current rider. I switches to inventory; C or Esc closes the sheet. |
| Q | Trigger the equipped Ultimate when the gold bar is full. |
| E | Use a nearby [ship station](CAMPAIGN_LOOP.md#current-build). |
| Esc | Pause or resume. The pause menu includes settings and an explicit Abandon mission action during a ride. |
| Enter after a clear or timeout | Open results, then confirm again to return to the ship. |

Gold pads launch; green pads boost. A fall returns you to the last activated beacon or the start, with health and cargo unchanged. Destruction restores full health there and removes half the carried scrap and half the total carried minerals, rounding each loss down. Minerals already found still count toward quotas. Timeout or abandonment forfeits unbanked cargo.

**Working-tree changes:** Regular beacons default to every sixth segment, excluding the final tile. Crossings no longer guarantee an extra beacon. Landing with an unfinished trick or outside the slope tolerance ejects the board, cancels the combo and starts a rebound, slide and remount. Recovery depends on impact angle and bonuses; the push-off waits for ground contact.

**Hull and tricks:** The ten plates beside Ren’s helmet show hull integrity. Each plate represents 10% of maximum HP. The gauge turns amber at half health and red at 25% or less, when **HULL LOW** appears. The cyan **SHIELD** row shows extra HP that can absorb a hit. The trick bar lights the active binding and shows jump charge, repeat power and Ultimate readiness. Hover over a binding for details.

![Full hull, damaged hull and low hull with one shield HP in the full-kit test](art/HullIntegrity.png)

**Rail balance:** Keep the white needle inside the green brackets above Ren. They mark the middle half of the meter, where Radiant Edge works. The taller amber and red marks show increasing drift. A prompt on the side to steer toward shows the assigned correction control. Reaching either end throws Ren off the rail.

**Route and cargo:** The top right shows the objective and current segment (white). Completed segments use the biome color. The top left shows scrap and carried minerals. Above three mineral types or during a boss fight, the HUD switches to the mineral total. Open **Inventory → Materials** for the breakdown.

Cast names appear below the active timers. “No target” means an aimed attack found no valid enemy. A segmented cyan shield around Ren shows protection, including brief immunity after a hit. Gold sparks show Static Discharge is armed, and red rings warn of enemy attacks.

Tap Space just before a clean touchdown to hop again, or keep holding to continue charging. Falling past the grace window cancels a held charge. Jumping and leaving a rail do not grant another jump. The camera looks farther ahead at speed, follows reversals and lowers its aim on descents.

The seventh slot holds the equipped Ultimate. A clean landing earns 15% for one completed aerial trick, 35% for two, 60% for three. **Perfect landing** means completing at least one aerial trick and touching down within 5° of the slope. It adds 5 percentage points of base Ultimate charge and up to 18 px/s in the direction of travel, once per landing. The boost stops at 1.6× ground speed and preserves higher speeds. A plain jump earns no combo charge. Trick damage adds 5% per HP removed and moving grinds add 12% per second. Starter Overclock grants damage immunity and contact attacks for four seconds. The bar drains in cyan during activation.

## Trick combat and loot

**Character stats:** Overview shows equipment output and duration after tuning and trick speed, plus the unconditional damage bonus for each mineral and element. Grab times exclude the hold. Hover over a numbered bolt for the quality name or the socket lights for the installed parts.

Offense, Defense, Movement and Utility show all 72 possible passives with equipped sources first. Each total includes rank upgrades, Ultimate scaling and the stat limit. The rows below show the contributing tricks, sockets and parts. **pp** means percentage points: +3 pp takes a 10% chance to 13%. Defense compares contact and projectile reductions on the ground, in the air and on rails. Properties lists original module rolls and, mid-mission, current channels, timers, stored gains and cooldowns. Select a tab with Enter or controller A and scroll with Up/Down or the D-pad.

Open **Inventory (I) → Materials** to compare carried cargo with ship storage and check [material uses](CAMPAIGN_LOOP.md#materials-and-spending). Press **Esc** to return to gear. After extraction, compare each material's carried count, reward and drill output against the gain and new storage balance.

**New campaign:** Complete Kickflip to fire Ice Lance. Enter a grind to gain Hardlight Shield. Extract once for Nose Grab with Chain Lightning. Overclock unlocks in sector three. The table below shows the **full-kit smoke fixture**.

| Fixture equipment | Attack | Protection | Movement |
| --- | --- | --- | --- |
| Impact Ollie | Clean floor landing bursts within 56 px | 0.25s after landing | +22 px/s directional takeoff |
| 50-50 Grind | Static Discharge on contact | Hardlight Shield on entry | Rail Accelerator on controlled exit after 0.30 s |
| 1 Kickflip | Flamethrower during rotation | Kiln Plating on start | Rocket Kick on completion |
| 2 Nose Grab | Frost Nova after release recovery | Heat Screen, then Mirror Coil while held | Hold longer to ramp the shield; leave time for release |
| 3 Varial | Ice Lance on start, Chain Lightning on completion | — | Salvage Magnet pulls pickups during rotation |
| 4 Tail Grab | Entropy Tag, sustained Prism Beam, Acid Spit on release | Longer invulnerability after taking damage | Wider safe landing angle |
| Overclock | Blast Furnace, Halo Blades and Frost Nova | Four seconds of immunity | Ride and perform normal tricks while active |

A failed landing cancels pending landing effects and unfinished tricks. Catching a rail consumes the pending ollie. For a quick combo, fully charge Space, release, press 1 and tap 2 during the flip. Leave time for the grab to finish before touchdown.

Collect magnetic scrap from defeated machines. Extract to bank [campaign gear, loose parts and tuners](CAMPAIGN_LOOP.md#materials-and-spending). Open **Inventory** on the ship. Spare modules and loose parts are on the left, Ren’s equipped slots are in the middle and the inspector is on the right. Flip and Grab fit keys 1–4; Jump, Grind and Ultimate have dedicated slots. During a mission, the loadout is read-only.

**Compare a swap:** Select a spare and choose the destination beside **Equipped**, or hold it over a compatible slot. Cyan outlines the target. With a keyboard or controller, press Enter or A on a spare trick to focus the key selector. Move right to the inspector tabs or down to **Equip** or **Replace**. Dropping the module also confirms the swap. The result stays in the inspector after replacement.

- **Changes** compares rider power, output, timing and effective bonuses before and after the swap. Mint marks a gain, including less damage taken. Red marks a loss. Duration changes appear in cyan.
- **Parts** groups the outgoing and incoming contributions by stat. Each heading shows equipped totals before and after the swap, with caps applied to both totals and the net change on the right. In the [full-kit example](art/InventorySwap.jpg), losing Flamethrower (−10%) and adding Blast Furnace (+14%) takes explosion radius from 30% to 34%. Press **Replace** with **Parts** open to keep the breakdown on screen. The heading changes from **Preview** to **Equipped**.
- **Details** keeps all three trick sockets in view: **Start**, **During** and **Complete**. Select a socket to read its effect, quality and rank. Press Down to read the whole trick’s bonuses and scroll longer lists. An [empty socket](art/TrickSockets.jpg) shows a plus sign and **Empty**. Select it to see when it triggers. With Augments unlocked, use **Choose part…** aboard ship to preview an installation.
- **[Combo synergies](COMBO_SYNERGIES.md)** appear as a gold diamond on occasional drops. Search spares for `synergy`. Gold borders show potential matches in inventory and current matches during a ride. The percentage above the sockets shows the largest boost; **Next** still previews repeat power. In Practice, compare the same trick alone and after its setup. Look for the before/after readout with the names of contributing rolls.

Drag an equipped flip or grab to another numbered slot to bind it to both keys. **Shared** means another key keeps that module active. Its bonuses count once. The module returns to the grid when you replace its last binding.

- **Silhouette:** An upward arrow is a jump, sparks over a rail mean grind, a circular arrow means flip, a hand means grab and a bolt in a ring means Ultimate.
- **Minerals:** Three socket lights read **Start → During → Complete**. A hollow light is empty. A single mineral tints the trick icon. Mixed tricks keep a neutral icon. Each filled socket's mineral and effect are named in the inspector. Cyan marks triggers; mint numbers show passive bonuses.
- **Quality:** Read the number on the amber hex bolt: **1** Common, **2** Uncommon, **3** Rare, **4** Epic, **5** Legendary, **6** Unique. **Lv** shows the trick level. A star marks a favorite.

The HUD shows up to three live effects or cooldowns; see **Stats → Properties** for the complete list.

[Full-kit example: rail correction, a mixed Varial module and the rider overview](art/RiderConsole.jpg)

Search spares by name, type, rarity, active or mineral. The grid displays 20 results per page. **Manage** protects a selected item with a favorite star or lock and saves five sets of bindings. Presets reference the actual items; tuning an item changes it in every preset. Bulk sale includes eligible matches on every page. Read the confirmation carefully.

**Practice** starts a separate four-segment deck with two harmless targets and a rail line. The damage clock starts on the first hit. Open inventory to try a different binding and reset the meter. An equipped Ultimate refills between activations. Esc or the gate returns to the ship. Practice changes, rewards, deaths and clears never enter the campaign.

**Inventory → Race** starts a local two-player time trial on a fixed four-segment course. Press Enter or A for a three-second countdown. Cross the green gate within 120 seconds; jumping over it counts. After P1 finishes, pass the controls and confirm the handoff. P2 races a cyan ghost of P1. The fastest time wins; equal times tie. Esc or Start leaves the match. Both turns use the ship’s equipped kit, with no equipment changes, rewards or penalties.

![Riders together, P1 ahead and P1 flipping above the course](art/GhostRace.jpg)

The replay stores P1’s body, joints and board pose in memory for this match only. The ghost fades near P2 and the marker reads **P1 + P2** when the riders overlap. The marker stays upright through flips. The projection casts no shadows and its board light stays off.

Health bars follow wounded enemies for 2.4 seconds. Damage numbers combine rapid hits and appear above the enemy's status and health. Direct damage appears in white, criticals in gold with an exclamation mark and periodic damage in mineral colors. Cyan marks absorbed damage, salmon marks hull loss and green marks repairs. See the [attack comparisons](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance) for standard and reduced effects.

When a Sentinel or guardian engages, its name and HP appear at the top center. Guardians enter phase II at half health. The Crown enters phase III below one third. Marks on the bar show these thresholds. Cargo switches to a total mineral count during the fight. Pause to review the detailed objective and HP. When the Scrap Keeper marks a rectangle, jump above it or ride outside before the white line fills. The strike widens in phase II.

**Augment** opens the selected socket at the Augments station. You can also press Enter or controller A while the socket has focus. After one clear, unlock modifications, refining and crafting. Extract a part to keep its upgrades or salvage it for scrap. Drag a loose crystal onto an equipped trick to preview an empty trigger, or select the trigger and part at Augments. Only **Install** spends an installer. Returning to inventory shows the updated socket. Craft tools at the Foundry. See [Trick modules](TRICK_SUBMODULES.md#playing-and-balancing-the-first-build) for timing, scaling and caps.

Check **Next** at Augments for the item's next tier and level. The wheel lights the required plasma types. Read **stored / cost** and look for shortages in red. Focus, Triad, Pentad and Convergence each have ten levels. [Chromatic](COMBO_SYNERGIES.md#five-submodule-upgrade-tiers) has no gameplay cap. Record how many successful missions it takes to reach Focus 10 from empty storage; the initial target is 5–8.

The [original properties](MODULE_PROPERTY_POOLS.md) remain available on Ollie and previously rolled items:

- **Ollie:** Launch effects fire on takeoff. Landing effects require a clean floor landing. Breach Kick needs a downward speed of at least 260 px/s.
- **Grind:** Entry bonuses and contact hits apply once per continuous line. Moving faster than 120 px/s builds Overcharge Rail damage. Radiant Edge pulses while moving with the balance marker in the middle half. Corrosive Rail Wake persists for 0.7 seconds after passing a spot.
- **Flip:** Each flip can hit each enemy once. Caustic Slice deals damage over time, Radiant Cutline can hit enemies behind the target, and Void Execution adds damage at half health or below. Quick Reset forgives a nearly finished flip on touchdown.
- **Grab:** Release effects require finishing recovery. Landing effects remain pending until a clean landing; catching a rail or missing the landing clears them. Shock Snap needs at least 120 px/s at release. Repeated releases in one jump trigger one set of landing effects.

Enemy markers: green for acid, blue for chill, purple for increased incoming damage and gold for distraction. Fractional repair accumulates until it restores a whole HP. Salvage effects pull nearby crystals and accelerate magnetic loot. Break effects destroy nearby shock hazards and open loot props.

## Mission selection

Choose a scenario beside **Launch Mission**. The [destination preview](ENVIRONMENT_INVENTORY.md#crew-deck-equipment) identifies a planet, abandoned ship or station and shows your visit and clear counts. The terminal lists the biome order, objective and extra scrap for a successful extraction. The HUD shows the current biome, segment count and objective. Every scenario ends at the gate on the right.

| Scenario | Gate condition |
| --- | --- |
| Extraction | Reach the gate. |
| Time trial | Reach the gate before the timer expires. Inventory, character inspection and pause stop the clock. |
| Hunt | Defeat 3–5 enemies, depending on tier. |
| Miniboss | Defeat the Sentinel in the final stretch. Watch for aimed shots. |
| Boss | Defeat the sector guardian. The final Crown encounter adds a third phase. |
| Recovery | Meet both mineral and kill quotas. |
| Salvage rush | Meet the mineral quota and extract within the time trial limit plus 20 seconds. |
| Bounty | Meet the kill quota and extract within the time trial limit plus 45 seconds. |
| Vault | Defeat the Sentinel and meet the mineral quota. |
| Siege | Meet the kill quota, including the Sentinel. |
| Salvage | Collect 4–8 minerals. Scrap does not count toward the quota. |

The green gate saves cargo and awards the displayed bonus immediately. Each terminal upgrade costs 4, 7, 10, 13, then 16 salvage, spending scrap first and the most abundant minerals next. Hull adds 10 base HP per campaign level (one HP in the full-kit fixture). The ollie module adds 16 px/s per level to ground and rail takeoffs. These are initial tuning values.

## Route events

The 12-segment opening extraction introduces a ravine with a high rail, a gap and a short lockdown on segments 3, 6 and 10. Full missions place one lockdown and one bonus event in random order on segment 6 and the fifth segment from the end. Events pay once per run. Missing a bonus leaves the route open.

| Event | Goal | Scrap |
| --- | --- | --- |
| Lockdown | Survive between the red fields for 14 seconds or clear three waves. For one extra scrap, defeat a wave flyer in Station, Mountain, City, Jungle or Underwater, or a wave ground unit elsewhere. The opener uses eight seconds and two waves without the bonus. The mission clock stops while trapped. | 4–5 |
| Relay | Reach the cyan gate in 4.6 seconds. | 2 |
| Crystal run | Collect four of six minerals before the gate. | 2 |
| Intercept | Defeat two of three drones within ten seconds before passing the gate. | 2 |

Run `--headless --fixed-fps 60 --quit-after 3600 --script res://tools/EventSmoke.gd -- --mission-smoke --campaign` to test the opening barrier, inventory pause, release, repeat visits and full-mission events. Look for `EVENT SMOKE PASSED`.

## Route generation and encounters

- Standard routes contain 18–22 segments of 1,280 px, increasing by one per tier. The target average is at most 2:30 including combat. Downhill acceleration stops adding speed at 1.6× ground speed. Green pads refresh the boost and add horizontal speed up to their multiplier.
- Each destination keeps a contiguous sequence of two or three biomes. Ships and stations use industrial and abandoned station sections. Planet routes follow compatible paths such as hills → jungle → ruins or mountains → caves → underwater. Underwater uses the normal hoverboard controls. Transition segments announce the region, blend the sky and deck and have no new enemy spawns.
- Ten shared layouts include flat connectors, ramps, split platforms, half-pipes and gaps with rail crossings. Each biome adds a distinct terrain profile, its reverse and its vertical inversion, with rails following the terrain. The generator aligns floor heights and limits elevation drift.
- Each full mission draws one traversal challenge near extraction. Spillway → Roller Exit links a boosted downhill grind into rolling rails. Viaduct → Drop Steps connects a high transfer route to descending rail steps. Launch Catch uses a gold pad to reach an overhead rail. Pump Track has short, separated grinds. Split Bowl offers a high shortcut above a lower rail chain. Kicker pairs a speed pad and uphill takeoff with an elevated catch. Look for the secondary mineral above each line. Missing a transfer leaves a continuous lower deck.
- Full missions draw from five gap crossings: the introductory rail gap, a raised landing, two jumps with a recharge island, a 510 px cable crossing or a long jump to a lower shelf. Jump onto the cable with Shift held and use left/right to balance. Gold stripes mark takeoff and cyan marks the landing. Crossings offer a mineral reward and omit enemy and hazard spawns.
- Watch for [dynamic passages](ENVIRONMENT_INVENTORY.md#dynamic-passages): falls, freight lifts, gravity inverters, phase gates and trapdoors. Worn connected grind lines share strain and collapse after 1.1 seconds of cumulative contact. They repair after four seconds.
- Standard planet missions have a three-tile descent in the first biome, with shorter terrain profiles in later biomes. Hills have short rollers, dunes have wider crests and snow peaks have the steepest sustained grade. The curve begins and ends level, with no forced launches, rails, traps or enemy spawns along its 3,840 px length. Release the direction key to coast or charge a jump for tricks. The existing 2D simulation and the smooth-shaded 3D mesh use the same height samples every 8 px.
- Tricking previously had no offensive contact handler. `EnemyBase` now checks the rider's trick and grind state on entry and defers damage until after the physics callback. Unstable rails increase balance noise because the current grind controller derives speed from entry momentum.
- `MissionView3D` maps `(x, y)` to `(x, -y, z)` and follows the rider with a tilted orthographic camera. [Cliffs and piers](ENVIRONMENT_INVENTORY.md#ground-faces-and-catwalks) follow the terrain profile and deck undersides. Only the marked rail and gameplay surfaces catch the board. Keep the board origin at the existing animation pivot; its pitch and yaw come from the trick controller. Menus and HUD remain on the canvas.
- `MobRoster` defines 86 species: six shared and eight per biome. Each biome has two regular ground and two airborne variants, a slow armored heavy, a fast runner, a pack of four ground pouncers and a flock of three diving flyers. The shared **Siege Walker** lobs a mortar at your last position. Move out from under the **Storm Carrier** before it drops a fan of shots.
- Extra encounters rotate through these five options (the two shared heavies alternate in the fifth slot). They use spare space starting on the third tile, at least two tiles apart unless enemy density reaches 1.4. Traversal, transition, downhill and final tiles are excluded. At mission power 100, heavies have 90 HP, runners 18 and pack members 6 each. Time a Frost Nova or Blast Furnace as you reach the middle of a pack, before it scatters. Each kill counts for hunts and rolls loot.

## Ride diagnostics

Build with `dotnet build` and use the Godot 4.6 .NET debug executable from the project root. Both flags are optional:

- `godot --path . -- --ride-debug` starts the usual menu and shows live frame timing, physics, draw calls, route, movement and combat data during a ride. F3 toggles the panel unless bound to a game action. This flag alone writes no diagnostics.
- Add `--ride-log` to record locally. Used alone, it starts with the panel hidden. It replaces `user://last-launch.json` with a copy of the campaign and launch inputs at mission start and appends a summary to `user://rides.jsonl` at extraction, timeout or scene exit. These files stay on the machine. Delete them to clear them; the log has no automatic size limit.

Seeds are decimal strings to preserve signed 64-bit values. Speed uses absolute horizontal velocity; distance integrates sampled velocity. Ride time excludes inventory and pause time. Attempts count started flips and grabs. Average DPS divides credited damage by ride time, including travel. Direct socket attacks use ability IDs; indirect hits can appear under `periodic` or `other`. `Received` counts actual hull loss. `ScrapFound` and `MineralsFound` include pickups later lost on death.

### Reproduce a mission

```sh
godot --path . --script res://tools/Replay.gd -- --mission-smoke --campaign --last --ride-debug
godot --path . --script res://tools/Replay.gd -- --mission-smoke --campaign --seed=731 --ride-debug
```

`--last` restores the logged launch, including destination, loadout and campaign state. Add `--seed=42` to change its run seed. A seed alone uses a fixed test planet and starter equipment. Replay regenerates the route and initial encounter layout; player actions, combat randomness and loot may vary. Replay, benchmarks and smoke checks share a disposable save. Run them separately. Logs from these runs use `smoke-launch.json` and `smoke-rides.jsonl`.

### Windowed performance benchmark

```sh
godot --path . --windowed --fixed-fps 60 --script res://tools/RideBenchmark.gd -- --mission-smoke --campaign
```

Require `RIDE BENCHMARK PASSED`. Compare `user://ride-benchmark.json` across repeated runs on the same hardware. Each scenario warms up for 60 ticks and samples 240 real frame intervals with fixed simulation steps, VSync off, 1280×720, 100% render scale and 4× MSAA. Headless output is separate and excludes rendering costs.

Initial Forward Plus run, Godot 4.6.3 .NET, RTX 4070, seed 731. Times in milliseconds:

| Scenario | Median | p95 | p99 | Peak draw calls |
|---|---:|---:|---:|---:|
| Ride | 1.81 | 2.43 | 3.95 | 308 |
| Downhill | 2.32 | 3.05 | 3.46 | 255 |
| Combat with 20 added raiders | 4.89 | 6.32 | 11.95 | 539 |
| Inventory with 500 added items | 1.86 | 2.77 | 4.37 | 804 |

Scene load took 495 ms. Opening inventory took 137 ms from input to the next process frame, measured separately from steady rendering. These are single-run observations; the automated suite has no hardware timing threshold.

After pagination, a repeat on the same machine measured 59 ms to open inventory, 1.39 ms median for the open grid and 570 ms for scene load. The new scene includes music synthesis and sector scenery. Profile these separately before attributing the load-time change to either.

Three windowed runs on the same RTX 4070 used the settings above with the new terrain, vegetation, surface maps and lighting. Each timing column gives the median of the three runs' corresponding frame intervals in milliseconds. The draw count is the highest observed across the runs.

| Scenario | Median | p95 | p99 | Peak draw calls |
|---|---:|---:|---:|---:|
| Ride | 2.43 | 4.10 | 5.60 | 337 |
| Downhill | 1.74 | 2.30 | 2.89 | 248 |
| Combat with 20 added raiders | 3.79 | 5.85 | 11.19 | 390 |
| Inventory with 500 added items | 1.52 | 1.96 | 2.21 | 695 |

Median scene load was 899 ms and median inventory opening time was 86 ms. Combat p99 ranged from 10.14 to 11.47 ms. Frame pacing on lower-end hardware and at higher resolutions remains unverified.

## Verification and remaining playtests

`GhostSmoke --campaign` rides both turns, checks the overlap fade and a recorded flip, checks the winner after delaying P2 and compares the save before and after. For the gallery, run `GhostSmoke.gd` in a 16:9 window at `--fixed-fps 60` with `-- --mission-smoke --campaign`, then `python -B -c "from tools.CharacterGallery import ghost_gallery; ghost_gallery()"`. `MenuSmoke` advances and skips the prologue. `CampaignSmoke` checks the contract milestones and prestige archive, and `SectorSmoke` checks the final message on the results screen.

`SectorSmoke --campaign` checks protected sales, preset reload, controller input, practice gear and save isolation, all 21 first-sector contracts, the Keeper's marked strike, travel and the five later guardian arenas. It supplies quota items and defeats enemies by script. Human playtesting is still needed for route difficulty, attack readability, controller comfort and music mix.

`RidingSmoke` checks buffered jump expiry and launch, a moving perfect landing, camera lead, charged releases inside and outside the edge window, and a descending rail catch. Run windowed for `smoke-perfect.png` and `smoke-edge-jump.png`. In ride logs, `PerfectLandings` is a subset of `CleanLandings`.

For the inventory and HUD examples, run `UiSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --4k`, then run `python -B -c "from tools.CharacterGallery import console_gallery; console_gallery()"`. The test adds spare modules, a loose submodule and an installer to the isolated full-kit save.

`dotnet run --project tools/LogicTests` exercises the shared trick sequence and effect timers without Godot. The runner also invokes `ReplaySmoke` with `--mission-smoke --campaign --ride-debug --ride-log` to compare regenerated layouts, check F3 and verify recorded actions and damage. Release exports exclude the C# smoke fixtures.

Run `pwsh -File tools/RunTests.ps1` for the build, smoke suite and 10,000 simulated campaigns. The runner checks success markers and engine errors because a Godot assertion can exit with code zero. `SaveSmoke` intentionally blocks writes to the isolated slot and emits save warnings. `TutorialSmoke` verifies prompts, repeat power, audio resources and first Grab equipment. It adds a durable target to check the campaign Kickflip's Ice Lance hit and the lifetime of its blue light. Omit `--headless` on that individual test for screenshots.

Run scripts sequentially. `--mission-smoke` isolates saves and settings and normally selects the full-kit fixture. Add `--campaign` for the campaign, save, tutorial and event tests. For example:

```sh
godot --headless --fixed-fps 60 --script res://tools/CampaignSmoke.gd -- --mission-smoke --campaign
```

| Scripts in `tools/` | Arguments after `--` | Coverage |
| --- | --- | --- |
| `CampaignSmoke.gd`, `EventSmoke.gd`, `SaveSmoke.gd`, `TutorialSmoke.gd` | `--mission-smoke --campaign` | Opening, progression, prestige, events, write failures and onboarding |
| `MenuSmoke.gd` | `--mission-smoke --keep-menu`, then `--mission-smoke --verify-menu` | Saves and settings across restarts |
| `UiSmoke.gd` | `--mission-smoke` | Full-kit inventory, swap previews and applied results, shared bindings, caps, empty and filled sockets, installation, mixed minerals, stat tabs, simulated controller input, hull warnings and rail correction. Windowed runs use 960×540 by default. Add `--1080p` or `--4k` to check the same layouts at higher resolution. |
| `ShipSmoke.gd`, `MobSmoke.gd` | `--mission-smoke` | Ship stations, Reduced Motion, expedition indicators and both upgrade meters. Windowed ship runs supply the [crew deck gallery](ENVIRONMENT_INVENTORY.md#crew-deck-equipment). Allow 10,000 frames for MobSmoke. It checks all 86 attacks, pack spacing, HP and collision sizes. Windowed runs save `smoke-packs.png`. |
| `CombatArtSmoke.gd` | `--mission-smoke` | Checks armor wear, five hostile shot shapes, debris cleanup, overlapping blast lights, rider priority and Reduced Flash. Run windowed for the [combat comparison](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance). |
| `RespawnSmoke.gd`, `RecoverySmoke.gd` | `--mission-smoke` | Cargo penalties, beacons and failed landings. Respawn also checks trap suppression, pad dimensions, scrap, extraction signals, debris cleanup and Reduced Motion. Run windowed for the [route comparison](ENVIRONMENT_INVENTORY.md#route-signals-and-patrols). |
| `PassageSmoke.gd`, `EnvironmentSmoke.gd`, `WeatherSmoke.gd` | `--mission-smoke` | Transfers, deck geometry and weather. See [windowed checks](ENVIRONMENT_INVENTORY.md#verification-and-replacement). |

```sh
dotnet build
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/MissionSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/TrickSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 4000 --script res://tools/SocketSmoke.gd -- --mission-smoke --all-effects
godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/SynergySmoke.gd -- --mission-smoke --campaign

godot --headless --fixed-fps 60 --quit-after 4000 --script res://tools/RouteSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 37000 --script res://tools/RouteSmoke.gd -- --mission-smoke --ride

godot --headless --fixed-fps 60 --quit-after 7000 --script res://tools/DownhillSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 10000 --script res://tools/CrossingSmoke.gd -- --mission-smoke
```

`RouteSmoke` checks 1,000 route plans, probes both sides of deck joins in live missions, completes each objective using controlled damage and positioning, and tests timeout. The separate `--ride` mode rides right, charges jumps and balances on long crossings with damage disabled. Require `ROUTE SMOKE PASSED` for each run.

`CrossingSmoke` deliberately misses the first jump before any beacon, checks the return to spawn, repositions for the rail approach and rides all five crossings at 1.05× gravity. The windowed test also verifies the outlines of five rock openings across four of those layouts, including both sides of the recharge island. Require `CROSSING SMOKE PASSED`.

`DownhillSmoke` rides descents in Hills, Desert, Mountain and Jungle and checks acceleration, distance and continuous ground contact through both internal seams. Omit `--headless` to compare each 8 px trail sample against the mesh and capture the [four descents](art/Terrain.jpg). Require `DOWNHILL SMOKE PASSED`.

For a windowed check of [all nine planetary descents](art/Trails.jpg), include `--all-biomes`. This adds Caves, Underwater, Ruins, City and Industrial. The last four start the test ride at the end of the approach deck. The station itinerary has no downhill run.

```sh
godot --windowed --fixed-fps 60 --quit-after 17000 --script res://tools/DownhillSmoke.gd -- --mission-smoke --1080p --all-biomes
```

Require `MISSION SMOKE PASSED` with no script or engine errors. The script resets `user://mission-smoke.json`. Omit `--headless` for screenshots in `user://`. It exercises probe and launch, pause, movement, rail entry, contact combat, jump, fall recovery, pickups, extraction, purchases, upgraded takeoff, death and saved totals. It moves actors into position for some checks and injects scrap to exercise spending. It does not prove every generated route can be cleared by hand.

The mission test also checks starter trick hits, protection, a two-trick chain, Ultimate charging, enemy warnings, burst fire, self-destruction, gear selection and save reload. Run the tests sequentially because they share the isolated save. Require `TRICK SMOKE PASSED` for the second test. It checks all 72 legacy properties for resolution and display, samples 512 item rolls, and exercises six fixed loadouts. The third test requires `ALL EFFECTS DISPATCHED` and `SOCKET SMOKE PASSED`. It checks catalog rolls, workshop transactions, legacy migration, grab channeling, grind exit, simultaneous Q and grab, and dispatch of each active through all three slots. Dispatch coverage does not verify every effect magnitude or environmental interaction.

`SynergySmoke` checks recipes around all six wheel positions, old ranks, large prices, atomic spending, eligibility, all 15 patterns and shared bindings. The test slot contains deterministic gear. The ride checks a queued grab, damage, shields, mitigation limits, grace, repeat power, timeout, interruption, a transfer between two rails and independent Ultimate output. Require `SYNERGY SMOKE PASSED`. Headless runs also measure Blast Lift and Salvage Magnet and require `ALL BOOSTED EFFECTS DISPATCHED` for the 72 actives with two stacked bonuses. Windowed runs save `user://smoke-synergy-{bag,wheel,ride}.png`.

Playtest wide gaps, steep rail transitions and late checkpoints across tiers. Check if jump charge, landing tolerance, hazards and drone fire are readable at speed. The 3D blockout still uses the hidden sprite transforms for poses and does not reproduce every 2D animation or particle effect.
