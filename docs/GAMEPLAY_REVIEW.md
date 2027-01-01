# Gameplay review and playtest guide

See the [feature roadmap](FEATURE_ROADMAP.md) for integration priorities, design decisions and gaps between the plans and the playable build.

Run the [3D project](../README.md) in Godot 4.6 .NET. Start a new game and follow the knocks out of [Shaft Nine](#shaft-nine). Once aboard your ship, press **E** at the **Bridge**, send your free first probe and choose an **Unknown** area. Basic is the easiest start. Landing reveals the objective.

## Menus and saves

**[Overdrive](art/RideFeedback.jpg)** is the default across the menus, ship stations, equipment, mission HUD and results. Look for the **amber button or thick outline** to see where your next press will go. Cyan marks the active tab, the original item during a swap and primary buttons that are available. Coral marks destructive actions. A warning triangle marks an occupied slot in **New game** or an action that ends the current ride. Destructive confirmations start on **Cancel**.

| Keyboard | Controller | Menu action |
| --- | --- | --- |
| Enter | A | Pick up an item, place it or activate the highlighted action. On a map marker, launch immediately. |
| Q / E | LB / RB | Switch tabs in Settings, the Bridge, stats, Augments and the inventory inspector. Switch columns in the Foundry or Hangar. |
| Arrows | D-pad or left stick | Move between available actions. Left/Right changes the value between arrows. Hold to browse long lists. |
| Tab | LT | Switch between inventory and equipment, destinations and areas, or the two sides of a station. |
| R | RT | Inspect the selected item or return to it. |
| PgUp / PgDn | Right stick | Scroll a long comparison while choosing a slot. The right stick also scrolls stats, Augments, results and the campaign log. |
| I | View | Open Inventory. From Results, return to the ship with Inventory open. |
| C | R3 | Open rider stats. |
| F | X | Upgrade a trick or chip aboard ship, quick-equip a spare during a ride, apply settings, skip a song while paused or confirm a destructive prompt. |
| Delete | Y | Review scrapping the highlighted spare or removable chip aboard ship. |
| M | L3 | Manage the selected item and saved loadouts aboard ship. |
| Esc | B | Go back. If you opened a list with the mouse, close just that list. |

The shortcut strip follows the current selection. Where available, inventory and stats bindings take priority if you remap them to a shortcut. While assigning a control, finish or cancel the edit first. With a mouse, click either arrow to step through options or click the value to see the full list.

New campaigns start with [four animated shots](ENVIRONMENT_INVENTORY.md#title-and-opening-shots). Enter, A or a left click advances. Each shot advances automatically after eight seconds. The closing signal is visible with sound off. **E / D-pad down** starts the ride immediately. **Esc / B / Start** skips the entire opening to the ship. Read the transcript and unlocked messages in **Bridge → Log**. Scroll with Up/Down. The active riding clock counts time in settled missions, including failures and side jobs. It excludes the tutorial on Rill, menus, the ship, Practice and races.

If you leave before reaching the ship, the slot reads **Rill · Tutorial**. Continue or Load restarts at the mine entrance with the board ready. **Pause → Skip tutorial** takes you to the ship after confirmation. Completed, skipped and older campaigns open aboard ship.

**Continue** opens the most recently saved readable campaign. **New game** and **Load game** show three slots with sector, clears and timestamp. Files are `user://savegame.json`, `user://savegame-2.json` and `user://savegame-3.json`. Replacing a campaign creates a timestamped `.bak` beside that slot. Unreadable files are protected. Save on the ship; leaving a mission forfeits unbanked cargo. There is no mid-ride resume.

Each successful save over an existing slot keeps the previous file as `.previous`. If the live file is unreadable and the backup passes validation, choose **Load game → Restore slot**. Check the sector, clear count and time. **Cancel** is selected initially. **Restore and load** keeps a timestamped `.damaged` copy and resumes the backup at the mine or on the ship. Progress since that backup may be lost.

Settings are shared across slots in `user://settings.cfg`. Open a category, then switch tabs with **LB/RB** or **Q/E**. Your edits stay on each tab until you leave the settings editor. **Apply** (X or F) saves changes across tabs. **Back** discards unapplied edits.

Settings highlights **Keyboard** or **Controller** based on the device you used to open it. Select an action and press the new key or button. Assigning an occupied control swaps the bindings. Press Esc or Start to cancel capture. **Display and volume** includes window mode and size, VSync, frame limit, MSAA, 3D render scale and master volume. Use Left/Right to change a choice or A to cycle forward. Controls below use defaults.

**Controller:** Ride with the left stick or D-pad. On the ground or a rail, hold A to charge a jump and release to take off. On a wall, A jumps again. In free flight, press A for trick 1, B for trick 2 or X for trick 3. Hold Y to grind and tap RB to toggle [manuals and wall rides](#manuals-momentum-and-wall-rides). Press LB for Ultimate. D-pad down operates stations, View opens inventory, R3 opens stats and Start pauses. B goes back in menus. Button prompts follow the active device and saved bindings.

Jump can share a controller button with any one air trick. A fresh press in midair uses that trick, including on descent. You can still release a charged jump just after riding off an edge. With Rebound equipped, keep A held after a flip to bounce on a clean landing. To buffer a regular jump just before landing, assign jump its own button or use Space. Rebinding one action to an unused button separates the pair. Swapping occupied buttons moves both actions together.

**Sound and accessibility** starts on the [listening preset](SFX_PLAN.md#listening-presets). **Balanced** is the default. Try **Immersive** for more ambience, **Headphones** for wider directional cues, **Night mode** for softer peaks or **Combat focus** to bring out threats. Choose **Apply** to save. Switching presets preserves your six volume settings. [Compare the same two encounters in all five presets](audio/PresetCheck.mp3) with the volume fixed.

**Mission music** appears when the local [Grind Radio](MUSIC_PLAN.md#grind-radio) library is installed. Start a ride and press **Esc / Start**. Check the title at the lower right, then press **F / X** or click **Next track**. Resume to hear the selection. Return to the ship and launch again: the song should continue from where you left it. Try **Adaptive score** in Settings, choose **Apply**, then resume and land a trick to hear the lead come in. Both modes use the Music slider.

Adjust Music, SFX, Ambience and UI independently. Within SFX, turn down **Motor & grind** (75% by default) to soften long rides. **Reverb & echo** (70%) controls environmental reflections and the short room sound in the [music mix](MUSIC_PLAN.md#music-mix). Listen for the decay between notes aboard ship. Try the same landing in a desert and a cave, then above and below a bridge. Listen for footsteps and rotors approaching from either side, even before an attack starts. At 0:25.53 in the [spatial preview](audio/SpaceCheck.mp3), listen for the rotor as a wall comes between you and the patrol. Setting reflections to zero keeps the direction and distance information.

On a fast descent, listen for the wind changing and for air rushing past individual trees or machines. **Ambience** controls these sounds and occasional calls, rattles and machinery around you. **Motor & grind** includes clacks at rail joints. The short whistle of a close shot, the chirp when a patrol spots you and the sputter of a damaged enemy follow **SFX**.

Try [the ship and combat comparison](audio/DeckCheck.mp3). Ride between the five stations, open the Hangar and listen for the seal as you leave. Compare an uphill grind with a descent, lean toward the edge of balance, then land two air tricks perfectly. In combat, listen for a heavy's plates cracking at half health and the higher accent on a critical hit. Listen for a loose board fitting while moving at low hull.

**Hear Ren** cycles through Ren, Iva and the crew at the saved UI volume. Disable **Dialogue chirps** and choose **Apply** to silence the radio voices while keeping captions, knocks and warnings. On the Scrap Keeper’s marked attack, charge on the first tick and release on the third. The on-screen warning works with sound muted.

**Highlight rails and strike edges** strengthens rail outlines, adds [dashed boundaries](art/RideFeedback.jpg) to guardian attacks and brightens the [arrows and countdown marks](art/EnemyWarnings.jpg) on patrol attacks. This page also controls damage numbers, controller vibration and ride lessons.

With vibration on, a short tap marks a block. A sharper snap means the last shield point is gone. Hull damage adds a low kick proportional to the damage that got through. Hard landings rumble longer than light ones. A grind or boost cannot cut a hard landing or hull hit short. Try the [sound check](SFX_PLAN.md#contact-feedback) alongside the controller.

**Steady camera and reduce motion** fixes the camera lead, holds the opening and guardian scenes still, shows extraction totals immediately, softens landing compression and removes the board wake, steering jets, long projectile trails, drifting smoke, hit recoil animation and loose impact particles. Shield panels light up in place. Shockwaves appear at their full radius and fade in place. Board rotations, grips, balance corrections, actual knockback and attack warnings remain readable. **Reduce impact flashes** dims casts, shield pulses, sparks and glowing smoke. It suppresses the glow in damaged armor, the extra light from grinds and combat, and the corresponding wet-deck reflections. Both options steady lightning, rail glints and board lighting.

Slot previews and loading share campaign and equipment validation. Failed ship transactions, including probe launches, equip changes and purchases, roll back. If settlement cannot save, the results screen retains the earned rewards in memory. Resolve the storage issue and choose **Retry save and return** before closing the game.

### Menu design previews (debug only)

Press **F6** on a simple menu to cycle **Overdrive → Orbit → Ticket → Original → Overdrive**. The selection stays on the same action. Detailed settings, stations and the HUD always use Overdrive. Restarting restores Overdrive. The buttons still perform real actions; use `godot --path . -- --mission-smoke --campaign` for disposable saves and settings.

[Compare the title screens](art/MenuCandidates.jpg) · [Choosing a slot](art/MenuSlots.jpg) · [Pausing a mission](art/MenuPause.jpg)

## Shaft Nine

In the [opening](art/Opening.jpg), look for the striped beam across Ren’s legs and the bent piston at its right end. The flashback shows the same hoist before the collapse. The two amber coils above his boots should turn cyan under the deck during the repair. The three hover rings should stay between the board and Ren as he lifts off. Look for the wrecked hoist behind the start of the ride.

Ren wakes up in the wreckage of the ore lift. Follow the arrows between the lift wheels, then follow his sister’s knock signal [from the caves to the loading yard](art/ShaftNine.jpg). Look for the **LOADING YARD** sign just past the charging bays. The radio captions stay visible with hints off. With hints on, the guide above the trick bar follows your bindings and a checklist marks the moves you try. You can turn back to retry a move or take the lower path all the way to the gate.

| Stretch | What to try |
| --- | --- |
| 1–2 · Mine | Ride right through the crystals. Hold **Space / A** for half a second and release to ollie. Coast by releasing direction. Tap **1 / A** in the air to Kickflip. Finish near the damaged sentry to fire Ice Lance. Its guns are offline. |
| 3 · Ore line | Jump toward the high rail. Hold **Shift / Y** as you descend. Release direction, then tap left or right to center the balance needle. |
| 4 · Charging bays | While moving, tap **Ctrl / RB** to manual. Balance as on a rail. Jump to link tricks, then press again for another manual. |
| 5 · Violet wall | Jump toward the arrows and turn on **Ctrl / RB** in the air. Press **Space / A** again to kick off. Finish a high trick to reveal a sky rail and hold **Shift / Y** to catch it. |
| 6 · Wall grinds | Jump to the first glowing ledge and hold **Shift / Y** to grind along the wall. Jump between ledges. Watch for the blue checkpoint. |
| 7–8 · Berth | Ride over the launch pad, release direction and tap **2 / B** in the air for a full Nose grab. Hold to extend the grip. Leave enough time to release before landing. The speed pad leads to the green gate. Cross at any height to teleport to the ship automatically. |

There is no time limit or required trick count. Damage is disabled. The practice crystals and temporary grab stay on Rill. The ride leaves inventory, minerals, mission counts and mastery unchanged.

The game saves as you cross the gate. If the save fails, free up space and press **Enter / A** to retry without riding the course again. With **Steady camera and reduce motion** on, the ship appears immediately after the save.

## Crew deck

Ren starts at the **Bridge**. The amber pointer on the [deck plan](art/ShipStations.jpg) follows the board. Each station has the same icon on its sign, the plan and its console.

| Station | Look for | Use it to |
| --- | --- | --- |
| Foundry | Green crucible, pressure gauge and three tanks | Preview recipes and craft chips and tools. |
| Augments | Orange welding arms working on a chip | Equip gear, upgrade tricks and install chips. Unlock crafting here after one clear. |
| Bridge | Cyan radar and a globe with a tiny satellite | Send probes, choose a mission, read the log or enter Arcade. |
| Systems | Violet crystal between two banks of coils | Upgrade hull, ollie, mining ship and power systems. |
| Hangar | Gold hoist and docking cradle | Send the mining ship, collect its cargo or deploy drills. |

**[Try the ride](art/DeckTour.webp):** Click a station on the plan or its visible machinery. **Shift+Tab / LT** selects the previous stop; **Tab / RT** selects the next. Tap again to change the destination on the way. Watch the arrows on the floor and listen for the arrival chime. Press **E / D-pad down**, click the lit bay or click its prompt to open the station. **Esc / B** returns to the same spot.

Steer or charge a jump to take over. Try the overhead rail, then land on the deck to use a station. **Steady camera and reduce motion** widens the view and holds the camera level. **Reduce impact flashes** softens the lights. Either setting removes the arrival pulse.

**[Watch the machinery](art/DeckMachinery.webp):** Ride past the Foundry and Augments in both directions. The stream should meet the crucible and the sparks should stay on the welding tips. At Systems, count the lit bars for hull on the left and ollie on the right. Armor adds amber fittings outside the left meter; reactor upgrades add cyan fittings outside the right. Each side shows up to three fittings. At the Hangar, check for arrows while the mining ship is away and three canisters under the drillship when it returns. Read the prompt for the mineral count.

**[Inspect the mining ship](art/Drillship.webp):** Watch the cutter turn inside its fixed collar as the ship swings over the cradle. With **Steady camera and reduce motion** on, the ship and cutter should both stop. Open the Hangar and cycle through expedition targets. The ship should face the selected destination in the left pane. Changing the drill site on the right should leave that view alone.

Choose the same planet on the Bridge and in both Hangar panes. Compare the coastlines and mineral colors. The orbit markers show the primary mineral for the mining ship and the secondary mineral for the drills.

On the Bridge, [compare the silhouettes](art/FleetReview.jpg). The abandoned ship has a bent drill and a torn side panel. Look for a row of gun mounts on Iron Vow ships and a forked bow on Tidebreak ships. The illuminated tips of the station’s antennae should fit inside its preview. In the [launch bay](art/Frontier.jpg), the parked interceptor should carry the same stripe count as the fleet: one for Iron Vow, two for Tidebreak.

## First flight

Whichever coordinate you choose first, you land on a short Extraction route. After touchdown, follow the amber underline above the trick bar: **hold Space → release → tap 1 → land level**. The sequence uses your assigned controls and stays on screen through the jump. The first raider is a stationary, harmless practice target. Finish the flip before landing, hold **Shift** to catch a rail, and cross the gap. The lessons are optional. If you leave before extracting, the Bridge keeps that landing selected for a free retry. Extract to unlock the other areas.

Release direction as the board leaves the ground to coast. Steer in the air to rotate. At the ravine, jump toward the suspended cable and hold **Shift / Y** on the way down. The cable leads to four extra crystals. The lower deck is safe. Your first continuous **15 m** grind on this opening ride gives a short speed boost.

On the first results screen, look for **Learn Chain Lightning** on Nose grab. If another find offers more Power, its card says **Best Power gain**. Each shows a suggested slot. Press **Up** to browse equipment and **Enter / A** to compare the selected find in Inventory, or click its card. You can still open Inventory with **I / View** to start on Nose grab when an air slot is open. Pick it up, then select an open trick slot.

Close Inventory and ride one station left to **Augments**. Highlight Kickflip, press **X / F** and unlock the workshop for free. Preview Rocket Kick in the empty Start socket. **Install** uses one of your two installers. Try the burst in Practice before the next landing.

The Rocket Kick and Spring Tendon previews illustrate an example jump. Compare the gray path without the chip to the cyan path with it. The amber circle marks the forward burst or the boosted takeoff. Rocket Kick carries you farther at the same height. Spring Tendon affects the next launch. Speed, timing and terrain determine where you actually land. **Steady camera and reduce motion** keeps the diagram still.

**Next 50%** shows the power of the next consecutive use of that trick or grind. Practice explains this above the bar. Repeating it in one jump gives 100%, 50%, then 25% on every further repeat. Land or switch tricks to restore full power immediately. For example, Kickflip → Nose grab → Kickflip gives three full-strength attacks. Two keys bound to the same item share the penalty. Ultimate is independent.

### First-hour playtest

Start a fresh slot. Watch whether the player follows the knocks, sees the wall prompt in time and distinguishes a wall ride from a ledge grind. Record time to the ship and whether they skipped either part of the opening. Let them find the Bridge without directions. Record elapsed time to the first landing, extraction, equipment change, second mission discovery and first paid probe. Note which came first: exploring another area on the first planet or launching another probe. If the player runs out of scrap, watch whether they can find a free revisit.

For the [price comparison](SIMULATION.md#price-comparison), record carried scrap separately from the guaranteed payout. Note the first upgrade the player wants, when they can afford it and what they buy instead if they have to choose. At each guardian, count rides taken solely to fund travel or the next probe. Time those rides and their ship visits separately from retries and voluntary exploration.

Watch which way the player takes the ravine and whether they release direction to coast. On a Freestyle landing, check whether the player can explain why a stationary perfect trick earns mastery but leaves the objective unchanged. If they reach Iva’s first signal, record whether they recognize the grind prompt in time and understand they can still extract after a miss.

Let a new player try the first jump without coaching. At a cache fork, ask which route pays extra scrap while there’s still time to jump. If the Courier case goes dark, ask what a successful delivery will pay. At the Scrap Keeper, check whether the player can follow the board through the press and still see the strike countdown.

For a follow-up with a controller, ask the player to upgrade one chip they can’t yet afford. Watch whether they find **Pin**, read the shortage in **Materials** and choose a matching landing. Ask them to review a filtered bulk sale and cancel it. Check that they can identify which installed chips the sale would destroy.

After the session, ask the player to point out an unvisited area, a known but unfinished mission and a cleared area. Check whether they can predict which ones advance the campaign. Compare elapsed time with the riding clock in **Bridge → Log** and, when enabled, the [ride log](#ride-diagnostics). The [simulation](SIMULATION.md#current-forecast) estimates time aboard ship and cannot measure how long learning the controls takes.

**Automated comparison, debug only:** start a disposable campaign at the title menu, ride the opener, equip Nose grab, buy a Basic probe and ride the first area of that discovery:

```sh
godot --headless --fixed-fps 60 --quit-after 20000 --script res://tools/FirstFlightSmoke.gd -- --mission-smoke --campaign --ride-log --survey-seed=736
```

Require `FIRSTFLIGHT SMOKE PASSED` and no errors. Repeat with `738` for Time trial, `732` for Courier or `731` for Recovery. On `738`, add `--ride-third` and raise `--quit-after` to 30000 to spend the earned scrap on a third Basic survey and ride Salvage rush on the asteroid. The rider uses the route's gap positions to time inputs. It takes normal damage and must defeat enemies with equipped tricks. [Read the observations](SIMULATION.md#opening-rides) alongside the modeled first hour. The scripted pilot buys another probe after one clear; the model finishes the first chart before buying it.

**Windowed comparison with `8fd6b65`:** Replace `--headless` with `--windowed` and append `--540p` or `--1080p`. To measure prompts, record changes to the visible text of `Hud/RideGuide` after each rendered frame. Count a changing charge percentage as one prompt. The ride log records the run summary separately.

On seeds 732 and 736, each opening guide went from 19 messages (10 shorter than a second) to nine. The shortest lasted 2.63 seconds at both resolutions. On 732, the fork guide stayed visible for 121 frames from the Relay finish to the lower cache. The fifth hull hit left nine scrap in base pay. These timings reflect the scripted inputs; pickups can vary.

## Ride, recover, extract

Distances use meters (m) and speeds use meters per second (m/s). Ren stands about 2 m tall on the board. Base riding speed is **11.25 m/s** (40.5 km/h). [RideUnits](../scripts/game/RideUnits.cs) converts 20 world pixels to 1 m for display. Physics, saved records and objective thresholds keep their original units. Live grind counters round down to tenths until you reach the goal.

| Input | Action |
| --- | --- |
| Left / Right | Accelerate, rotate in the air, or correct balance during a grind or manual. Release to coast. |
| Space | Hold up to half a second on ground or rail, then release to ollie. Release up to 0.10 s after riding off an edge. Press up to 0.12 s before landing to queue the next jump. |
| Shift | Hold while descending onto a glowing edge for 0.15 m of extra catch range above and below it. Keep the white needle centered. Ollie to leave early. |
| Ctrl / RB | Toggle manuals and wall rides. Rebind **Manual / wall ride** or switch to **Hold** under Settings → Keyboard or Controller. |
| Arrows / left stick in zero gravity | Thrust in two axes. Release to drift. Hold the grind control (Shift / Y by default) to brake. |
| 1–3 | Tap for a flip. Follow the grab’s **TAP** or **HOLD** cue. Release and level the board before landing. |
| 4 | Trigger the equipped Ultimate when the gold bar is full. |
| I | Inspect inventory. During a mission, this pauses the ride. Press I or Esc to resume. |
| C | Open character stats at the terminal or pause to inspect the current rider. I switches to inventory; C or Esc closes the sheet. |
| E | Use a nearby [ship station](CAMPAIGN_LOOP.md#current-build) or return to unfinished tasks at a locked extraction gate. On a controller use D-pad down. |
| Esc | Pause or resume. During a ride, **Return to ship**, **Return to title** and **Exit game** show **Fail mission**. Confirming forfeits unbanked cargo. |
| Enter after a clear or timeout | Open results, then confirm the highlighted action. On the first clear of a guardian, press Enter once during the scene to skip to results. |

Gold pads launch; green pads boost. A [checkpoint](art/RouteSignals.jpg) shows a check mark and fires a cyan beam straight up out of view as soon as you pass it. **Steady camera and reduce motion** shows the full beam immediately and holds the arrows still. **Reduce impact flashes** dims the beam and removes its bright leading edge.

With tutorial hints enabled, look for **DROP AHEAD** as the deck runs out or **RAIL END** before an unconnected rail ends. After a fall, the hint reports the board angle and correction direction, or suggests starting a flip or releasing a grab earlier. Controller vibration distinguishes boost, rail contact, landing weight and hull damage. Heavy landings and blows briefly move the camera. **Steady camera and reduce motion** disables these impulses, combat slow motion and automatic preview rotation.

**Pause → Photo mode** freezes the mission and hides the HUD. Turn the camera, cycle tilt and zoom, and choose Live, Salute, Reach or Guard with natural, ice, amber or lilac lighting. **Save PNG** captures the window without the controls and displays the saved path (`user://Ren-…png`). Back restores the live pose, camera and HUD and leaves the mission paused. Practice and races use the pause button to leave instead.

A fall returns you to the last activated beacon or the start, with health and cargo unchanged. Destruction restores full health there and removes half the carried scrap and, by default, half the total carried minerals, rounding each loss down. Verdant mineral retention reduces mineral loss by up to 20 percentage points. Minerals already found still count toward quotas. Timeout or abandonment forfeits unbanked cargo.

Regular beacons default to every sixth segment, excluding the final tile. Powered sticky rail crossings always have a beacon at the entry. Miniboss, Vault, Siege and guardian missions have one extra beacon just before the final fight. If you die there, you [return just outside the arena](art/ArenaCheckpoint.jpg). The enemy keeps the damage you dealt and the usual cargo loss applies.

Landing with an unfinished trick or outside the slope tolerance ejects the board, cancels the combo and starts a rebound, slide and remount. Recovery depends on impact angle and bonuses; the push-off waits for ground contact.

**Hull and tricks:** The ten plates beside Ren’s helmet show hull integrity. Each plate represents 10% of maximum HP. The gauge turns amber at half health and red at 25% or less, when **HULL LOW** appears. The cyan **SHIELD** row shows extra HP that can absorb a hit. The trick bar lights the active binding and shows jump charge, repeat power and Ultimate readiness. Hover over a binding for details.

![Full hull, damaged hull and low hull with one shield HP in the full-kit test](art/HullIntegrity.png)

**Rail balance:** Keep the white needle inside the green brackets above Ren. They mark the middle half of the meter, where Radiant Edge works. The taller amber and red marks show increasing drift. A prompt on the side to steer toward shows the assigned correction control. Reaching either end drops Ren off the rail with the [momentum](#manuals-momentum-and-wall-rides) earned so far.

**Watch the trick:** [Play four clips at half speed](art/TrickPlayback.webp) or compare the [lift, tuck and catch](art/TrickMotion.jpg) on a Corkscrew. Hold a Crail to see the rear hand reach across to the nose. On a free jump, steer against your direction of travel. Check that the two short jets stay attached to the backpack as Ren turns around and goes upside down. The board trail should quickly narrow and fade. Try a 50-50 and alternate corrections: Ren's shoulders and arms move while the deck stays planted. A slide can put the nose or tail beside the rail.

**[Front flips and backflips at full speed](art/AirFlips.webp):** Fully charge a jump, then hold the direction of travel for a front flip or the opposite direction for a backflip. Release as the board comes level. Each full 360° gives **+100% active output** for the rest of the combo: ×2, ×3, ×4. Watch the gold multiplier on the trick bar. Try starting Kickflip near the top of a full jump so Ice Lance fires just after the turn. A long drop or a low-gravity jump gives more room to time a grab or a second rotation. Catch a rail to carry the bonus into your grind. [How the bonus stacks](COMBO_SYNERGIES.md#air-flips) · [Air flip gear](RIDER_GEAR.md#air-flips).

**Free jumps:** [Watch the board and nearby enemies at half speed](art/MovementPlayback.webp). Coast off a lip, then try a charged jump in each direction. The nose lifts at takeoff, the board drifts away from the boots near the top and Ren catches it on the way down. Steering loads one edge. The extra movement switches off for grabs, flips, grinds, recovery and Reduced Motion. Landing tolerance stays the same.

**[Biome trails](art/BiomeTrails.webp):** Stop underwater, then flip. Bubbles should rise at different intervals from Ren’s backpack and beneath the board. Check that the visor and deck stay easy to follow. Repeat a hard landing in Cinder vents, Jungle and Desert. Watch how the embers scatter, the leaves tumble and the dust billows differently each time. In a sandstorm, jump above the headwind and watch the new grains change direction. Reduced Motion turns off these trails and Reduced Flash dims them.

**Reversals:** [Watch Ren, a raider, a Briar Hare and a gunner turn at quarter speed](art/Turning.webp). Change direction on the ship or mid-ride, then turn back halfway through. Ren looks into the turn, shifts weight and keeps the board under control. Stop while facing left to check that the stance holds. Ride past a charging gunner and watch both warning lamps. Cross behind a punching raider: the fist should finish on the original side before the raider pivots. Reduced Motion switches facing immediately.

**Route and cargo:** The top right shows the objective, the current segment in amber and the segments behind it in cyan. The biome name uses its region color. The top left shows scrap and carried minerals during missions. Above three mineral types or during a boss fight, the HUD switches to the mineral total. Open **Inventory → Materials** for the breakdown. Practice and races hide the cargo counters.

**[Trackside signs](SCENERY_REVIEW.md):** Look for the region name above the short striped posts. Cyan checks mark an event finish. A checkpoint sends up a beam when you pass it. The small lamps in metal cages only light the track.

Cast names appear below the active timers. “No target” means an aimed attack found no valid enemy. A segmented cyan shield around Ren shows protection, including brief immunity after a hit. Gold sparks show Static Discharge is armed.

**Incoming burst:** [Watch the warning at half speed](art/BurstPlayback.webp). Three slanted marks light up in sequence toward the muzzle. A glint on the lens means the first shot is about to leave. Watch both pods on a combat drone or the side of the visor on an Arc Welder. The marks stay lit between rounds. A drone that staggers or backs away at close range has to charge again.

**Incoming fire:** [Compare the attack warnings](art/EnemyWarnings.jpg). The red line shows the path of an aimed attack. Three arrows light toward the destination as release approaches. On a Bomb Bot, the red circle marks the blast radius and fills along both sides as the fuse runs down. **Highlight rails and strike edges** adds a stronger outline and turns the arrows and ticks from amber to ivory. [Follow a round through the smoke](art/EffectReview.jpg), then [watch the shield cells light up on the side that blocks it](art/EffectReview.webp). Try both reduced settings separately: the warning should stay visible and the block should happen at the same time.

**Patrol response:** Compare the second and third Basic destinations using the starter kit. Check [patrol rank](CAMPAIGN_LOOP.md#patrol-rank) before launching. A fast approach draws an earlier lunge. Snipers and divers lead the board when they commit; brake, reverse or jump after the line appears. Interrupting a windup buys time, but expect a fresh warning soon after the stagger. Periodic damage keeps hurting ranked heavies while they finish an attack.

**[Patrol movement](art/PatrolMotion.webp):** Watch a plow come to a stop. Its track links should stop with the wheels. Pass a moth or ray and check that the markings stay on both wings through a turn. On a sniper, look for the flash at the barrel tip. Try **Steady camera and reduce motion**: wheels, tracks, fans and wing beats should hold still while the red optic continues to signal attacks.

Tap Space just before a clean touchdown to hop again, or keep holding to continue charging. Falling past the grace window cancels a held charge. For an extra jump in midair, catch a [rideable wall](#manuals-momentum-and-wall-rides). The camera looks farther ahead at speed, follows reversals and lowers its aim on descents.

On a steep ramp or freight lift, watch a treetop on the [ridge behind the track](art/Parallax.jpg). It should move down as you climb and back up as you descend. Distant roofs move less and the horizon barely shifts. Try a jump at the foot of a long descent, then ride over a boost pad. The view ahead should open gradually, with no sudden sweep of the scenery. **Steady camera and reduce motion** disables speed-based look-ahead and camera shake, hides the nearest foreground plants and stops independent scenery animation. Perspective still gives the stationary landscape depth as you ride.

**[Wildlife](art/Wildlife.jpg):** Stop a few board lengths from the back edge of the trail and [watch the animals wander](art/WildlifeWalk.webp). A cottontail may stop to sniff or flick an ear before hopping on or turning back. On the reef, watch a shore crab sidestep and wave a claw. Approach slowly and the animal bolts. Stop there and it settles down. Catch up and it [leaps into the scenery](art/WildlifeEscape.webp). Ride a little farther before turning back to see it again. Jump high near a passing flock or school to scatter it. The animals are scenery: you can ride past them safely and attacks ignore them. **Steady camera and reduce motion** holds them in place. [Watch six examples at half speed](art/Wildlife.webp).

[Compare the fur, scales and feathers up close](art/WildlifeDetails.jpg). As a red panda turns, the longer hairs should follow its striped tail. Check that the cottontail’s inner ears stay smooth when they flick and the owl’s feather pattern moves with each wing. At [riding distance](art/WildlifeRide.jpg), look for clear silhouettes without flickering highlights.

The last slot holds the equipped Ultimate. Before bonuses, a clean landing earns 15% for one completed aerial trick, 35% for two, 60% for three. A **Perfect** grade with at least one completed aerial trick adds 5 percentage points of base Ultimate charge and up to 0.9 m/s in the direction of travel, once per landing. The boost stops at 1.6× ground speed and preserves higher speeds. A plain jump earns no combo charge. Trick damage also fills the meter, and moving grinds add 12% per second.

Newly awarded Overclock grants 10% more charge while equipped. A single clean trick without a perfect landing or a hit earns 16.5% with this bonus. Activate Overclock for four seconds of damage immunity and contact attacks. The bar drains in cyan during activation. Afterward, **Wait** counts down 0.9 s. Regular tricks can refill the bar during recovery. Press again once it says **READY**. The Ultimate’s own damage never charges the meter, even on its final hit.

### Manuals, momentum and wall rides

[See the meter build, then try a manual, perfect dodge, wall ride and sky rail](art/Momentum.jpg). The first three frames show Practice. The rest show a campaign revisit with test projectiles at a region boundary.

**Manual:** Tap **Ctrl / RB** once. At **3 m/s** on the deck, Ren lifts the nose and keeps riding in the same direction. Release the direction and use short taps left or right to center the **MANUAL** needle. Tap **Ctrl / RB** again to stop. Prefer to release to stop? Choose **Hold** under **Settings → Keyboard** or **Controller**. Both devices share the setting.

**Link two jumps:** Travel at least **4 m** horizontally during a trick jump. Start a manual on touchdown and balance while charging the next jump. Ollie out of the manual, then land another moving trick for a **+25%** style bonus on that jump. A normal landing still earns the link.

**Keep the line going:** Each ollie out of a manual switches it off. Tap **Ctrl / RB** again in midair to land in another manual. In **Hold** mode, release after takeoff and hold again before landing. Ending the manual on the deck or riding onto a launch pad breaks the link. You keep the points from every jump you landed.

**Losing balance:** If you slip out of a manual or grind, or coast from a wall ride to the deck, the combo ends and you keep your speed, momentum and completed tricks. The return has no landing grade, bonus or penalty. Press **Ctrl / RB** again to start a new manual. In Hold mode, release first. You can still catch another rail before touchdown. A wall jump or a new air trick brings back normal landing grades.

**Momentum:** Watch the meter at the bottom left. The speed bonus rises as you ride, up to **+24% at 100 points** before [gear bonuses](RIDER_GEAR.md#momentum). The board leaves a longer, brighter trail. When you stop earning momentum, the meter holds for **1.5 seconds** and drains over the next **1.5 seconds**. After a balance slip or a wall ride, this countdown waits until you reach the deck. Crashes, collapsing rails, unprotected hull hits, respawns and assisted transfers such as phase gates clear it.

- At **3 m/s** or faster, a Kickflip builds **13 points** throughout the spin. More half turns and harder techniques pay more. A Nose grab gives **5** on the way in, **18 per second** while held and **5** on release. Two-handed grabs give more on entry and release.
- A full front flip or backflip at **3 m/s** or faster gives **12 points** immediately, even with no equipped trick running.
- Per **5 m** traveled, earn **1** for a manual, **4** for a 50-50 and **5** for a wall ride. Grind difficulty affects the rate.

**[Landing grades](art/Landings.jpg):** The automatic drop onto the starting deck shows no grade. Jump and match the slope under the board. Look above the momentum arc for the grade and angle error. When you land tricks, the [same readout](art/RideFeedback.jpg) shows the moves, style multiplier, points earned and any manual link. The marks along the bottom count linked tricks up to five. After a fall, look here for a tip on the next attempt if ride lessons are on. At speed, touching down level gives **+12 momentum**, or **+18** into a manual. The bonus tapers to zero at **20°**. Beyond that, each degree costs **0.6 points**, up to **12**. A 25° landing costs three points.

| Error before gear | Grade | What to look for |
| --- | --- | --- |
| 0–5° | Perfect | Ren springs up and opens both arms. |
| Over 5° to 15° | Good | A short dip toward the first edge down. |
| Over 15° to 30° | OK | A deeper crouch and a side correction. |
| Over 30° to 40° | Bad | A pronounced wobble and a second arm swing. |
| Over 40° | Fall | The board flies loose and momentum resets. |

Perfect-angle gear widens the first band. Landing tolerance can extend the Bad band. Unfinished flips and late grabs still cause falls even on level ground.

**Perfect dodge:** Ollie while moving at least 3 m/s, or kick away from a wall. A damaging round that passes **1.05–1.8 m** from the hull center within the first **0.4 seconds** gives up to **2.75 m/s** in your direction of travel, once per takeoff. The boost stops at 1.6× ground speed. Listen for a chime over the whistle. The move grants no invulnerability.

**Wall ride:** On the last straight in **Practice**, look for three columns of violet arrows between two dashed lines. After your opening ride, watch for the same marks on [local scenery at region changes](art/RideWalls.jpg). With **Ctrl / RB** on, jump into any part of the face from either side. The board banks into the wall. A cyan highlight follows it even with Reduced Motion on. You keep your speed and can reverse direction, climb or descend under reduced gravity. Ride off an edge to continue your arc, or press **Space / A** for one extra jump. You have **0.10 s** of grace after leaving an edge with wall rides still enabled. The deck and lower rails stay open.

**Sky rail:** The dashed lines mark the rideable span. Arrows brighten around the board on contact. Jump off the wall and finish a flip or grab at least **9.5 m** above the deck to reveal a neon rail. Look for the violet chevrons pointing down to the rail. On a controller, press **A** to jump, then **A** again for trick 1. You can also queue a trick on a separate button during the ride. Hold **Shift / Y** to catch the rail and balance for **8 m** to get a speed boost. Each sky rail pays **three primary minerals** once in a mission. Practice and races give no cargo.

## Trick combat and loot

**Character stats:** Overview shows equipment output and duration after tuning and trick speed, plus the unconditional damage bonus for each mineral and element. Grab times include reach, minimum grip and release. **Sockets** counts installed parts: **2/3** means one slot is free. Hover over the count for the parts and their triggers, or the diamond for the quality name and item level.

Offense, Defense, Movement and Utility show all 116 possible passives with equipped sources first. Each total includes rider gear levels, rank upgrades, Ultimate scaling and the stat limit. The rows below show the contributing pieces, tricks, sockets and parts. **pp** means percentage points: +3 pp takes a 10% chance to 13%. Defense compares contact and projectile reductions on the ground, in the air and on rails. Properties lists original module rolls and, mid-mission, current channels, timers, stored gains and cooldowns. Left/Right switches tabs immediately. Use Up/Down to scroll.

Open **Inventory (I) → Materials** to compare carried cargo with ship storage and check [material uses](CAMPAIGN_LOOP.md#materials-and-spending). Press **Esc** to return to gear. After extraction, the three totals show scrap, raw minerals and tuners earned. The **Gained** column combines carried cargo, mission rewards and drill output. **Stored** shows the new balance. The meter above counts objectives cleared in the current sector. Equipment appears beside the receipt. Use Up/Down or the D-pad to scroll extra rewards.

**New campaign:** Complete Kickflip to fire Ice Lance. The first-flight prompts follow Kickflip if you move it to another slot. If you take it off, open Inventory and equip it again to restore the attack. The starter grind grants Hardlight Shield when you catch a rail. Extract once for Nose Grab with Chain Lightning. Overclock unlocks in sector three.

**[Rider gear](RIDER_GEAR.md):** Successful extractions 2, 3 and 4 award a **Visor** (offense), **Hull** (defense) and **Board** (movement) in order. Later area clears have a 35% chance of a bonus piece, or 75% on guardian missions. In a staged mission only the final ride rolls rider gear. Watch for a mineral-colored model above the rider on the first eligible defeat. A no-kill extraction still rolls the bonus. Each piece has 1–5 passives and can also carry [Attunement](COMBO_SYNERGIES.md#rider-gear-attunement).

**[Try a fitting](art/RiderGear.jpg):** Open **Inventory** aboard ship. Highlight a spare visor, hull or board in the bag and watch the rotating preview. Look for fins, shoulder plates and the height of the board tips. Select the piece, then its matching slot under **Rider gear**. Select the worn item and choose **Unequip** to restore its default: black glass, gray armor or a white board and beam. Check that the other fittings stay put. These slots sit below the riding controls and have no buttons to activate in a mission.

**[Inspect a find](art/EquipmentReview.jpg):** Choose **3D view** on the starter Kickflip. Step around the case six times with **+30°**. Ice Lance’s blue crystal should still sit in the right socket when you see the other face. A loose part has a single large crystal. Inspect a visor and check its glass and fins against Ren’s preview. With Reduced Motion enabled, the part waits for a manual turn or **Spin**.

**[Visual playtest](art/LandingReview.jpg):** Wait aboard ship for Ren to look down at the deck, check a glove and scan the bay. Launch a mission and ride immediately. The [orbital beam](art/OrbitalArrival.webp) should extend off the top of the screen and fade over the starting deck as you move away. Charge a jump and land a level flip to see the gold sweep follow the slope. Try a marginal landing and lean near the limit on a rail. Check the board’s lower edge on ice and neon. Watch the debris change between timber, vines, ice and metal. The visor should remain visible through a resting shield.

On a guardian approach, check that the camera includes both Ren and the guardian during the introduction. [Watch the covers break away](art/GuardianPhases.webp) at half health and the Crown open again below one third. Check both muzzle warnings and the marked ground during the change. On the Scrap Keeper, look for the needle sweeping across the dial as the press descends. With **Steady camera and reduce motion** on, the covers disappear immediately, the drives hold still and the needle stays parked.

**[Landing and extraction](art/OrbitalTransfer.webp):** Ride through the green gate, then try jumping through it on another run. The landing animation plays in reverse over 1.35 seconds. The ring should stay on the deck while the beam lifts Ren and the board together. You can go straight to results at any time. Reduced Flash softens the beam and removes its bright pulse. With Reduced Motion on, both transfers should disappear, the gear preview should stay still and guardians should change phase without throwing plates.

Watch the red attack warning disappear at the [gate crossing](art/GateMotion.webp). In a live mission, check that the objective clears at the same time. Pickups already collected can finish their trip to the backpack. Reward labels stay beside the beam so you can read them during lift-off.

**[Track lighting and overhead lines](art/ExtractionReview.jpg):** Check that you can see the individual lamp cells and distinguish the crystal outcrops from floating pickups. Look up at the [freight hooks, gondolas and trams](art/CableLines.webp) while coasting. The windows and straps should swing with the load. The trolleys should stay on the cable. Repeat with Reduced Motion on to check that the loads hold still.

Look for a small wrist, visor or nozzle movement as the socket fires. A held grab keeps both the grip and the board angle. Compare [offensive attacks](art/OffenseEffects.jpg), [defenses](art/DefenseEffects.jpg), [movement assists](art/MovementEffects.jpg) and [utility effects](art/UtilityEffects.jpg). A tracking attack follows its target. Instant hits apply damage on release; the moving crest shows the path. On an unblocked hit, look for [recoil and elemental debris](art/ElementalHits.jpg).

[Watch five casts at half speed](art/CastPlayback.webp). Follow the frost behind Ice Lance, then watch the plates close in pairs on Kiln Plating. Rocket Kick leaves embers behind as Ren accelerates. Overcharger throws sparks from the ends of its arcs. Cinder Mortar leaves a smoke trail on the way up and throws a second spray of sparks when the shell lands. With **Steady camera and reduce motion** on, check that the loose particles disappear and the mortar still bursts on time.

**Taking a hit:** [Compare four defenses at half speed](art/DefensePlayback.webp). Watch the panels facing the incoming shot. A cyan pulse spreads along the shield and follows Ren. Mirror Coil sends a gold arc back toward the shooter. A full block preserves the trick, grip and rail balance. If a shot breaks through, the remaining damage determines the shove, flinch, controller vibration and balance loss. For example, when Adaptive Shell absorbs 12 of 20 damage, Ren takes 8 and feels 40% of the usual shove. Safety Net protects the trick and stops the shove while hull damage still applies. Heat Screen leaves an orange spark and smoke where it intercepts a round.

In the [half-speed impact playback](art/ImpactPlayback.webp), watch the sparks slow and fall, the fire lift off the armor, and the smoke drift away from the tumbling carrier panels. In a live ride, check that the red optic, attack warning and landing surface stay visible during a burst. A smoking hull signals low health. Smoke and debris do no damage.

[Watch the landing and grind at half speed](art/LightingPlayback.webp), then compare the [light on nearby surfaces](art/LightAndShadow.jpg). Look for the shoulders to dip on landing and the helmet to settle a little later. Grind sparks should light the fasteners below the board. A beam should light the track between the glove and the target. Check that shadows stay under the rider and patrols on slopes, stairs and lifts.

After a hit, watch [Ren and a raider cool down](art/BattleWear.jpg). You should still see the paint through the soot. Cinder concentrates the orange glow along the cracks. The glow fades within 1.8 seconds and temporary marks clear by 5.8 seconds. A block should leave the armor clean. Fading marks do not restore hull points. Scratches from low enemy health remain visible.

Hit a charging raider from the side. A glancing blow makes it brace and skid. A hard hit can knock a surviving raider, crab, beetle or beast onto its side. The enemy gets up within the usual 0.4-second stagger. Heavies resist the shove and planted guns stay put. Reduced Motion keeps the physical shove and removes the extra recoil and fall animation.

**Full-kit smoke fixture:** These bindings are supplied by the test runner.

| Fixture equipment | Attack | Protection | Movement |
| --- | --- | --- | --- |
| Impact Ollie | Clean floor landing bursts within 2.8 m | 0.25s after landing | +1.1 m/s directional takeoff |
| 50-50 Grind | Static Discharge on contact | Hardlight Shield on entry | Rail Accelerator on exit after 0.30 s, including a balance slip |
| 1 Kickflip | Flamethrower during rotation | Kiln Plating on start | Rocket Kick on completion |
| 2 Nose Grab | Frost Nova after release recovery | Heat Screen, then Mirror Coil while held | Hold longer to ramp the shield; leave time for release |
| 3 Varial | Ice Lance on start, Chain Lightning on completion | — | Salvage Magnet pulls pickups during rotation |
| Spare Tail Grab | Entropy Tag, sustained Prism Beam, Acid Spit on release | Longer invulnerability after taking damage | Wider safe landing angle |
| Overclock | Blast Furnace, Halo Blades and Frost Nova | Four seconds of immunity | Ride and perform normal tricks while active |

A failed landing cancels pending landing effects and unfinished tricks. Catching a rail consumes the pending ollie. For a quick combo, fully charge Space, release, press 1 and tap 2 during the flip. Leave time for the grab to finish before touchdown.

Ride through a gold-sealed container, scrap pile or mineral patch to break it open. Defeated machines drop scrap, and [faction patrols](CAMPAIGN_LOOP.md#planetary-control) also drop one unit of their mineral. Ordinary route crystals lock onto Ren within **4.8 m** of the rider’s center, about two rider lengths, even without a magnet bonus. They follow a fast pass and count once they reach the rider. Caches and objective keys still require contact. Look for the [thin blue beam and rising shimmer](art/SalvagePlayback.webp). **Steady camera and reduce motion** skips the transfer animation and debris. **Reduce impact flashes** dims the beam and shimmer.

**[Recognize the six minerals](art/MineralCuts.webp):** Compare the chipped Cinder cluster and banded Verdant cubes with Azure’s blue ice, Solar’s gold bolt, Lumen’s pearl star and Umbra’s violet hexagon. Watch the reflections move as the pickups turn. Check a loose drop against the same mineral on the route, both in shadow and under a work light. Reduced Motion steadies the crystals. Reduced Flash softens their highlights.

Extract to bank [campaign gear, loose parts and tuners](CAMPAIGN_LOOP.md#materials-and-spending). Open **Inventory** on the ship or while riding. Spare modules and loose parts are on the left, Ren’s equipped slots are in the middle and the inspector is on the right. Flip and Grab fit keys 1–3; Jump, Grind and Ultimate have dedicated slots. Older saves and presets drop the fourth air binding. Its item stays in inventory with all installed parts.

**Try a drop mid-ride:** Defeat an enemy and look for the name, mineral colors and level diamond above Ren. Open Inventory to pause. A mint underline marks new cargo. Select the module, then its slot, and resume. Check the action bar, rider colors and hull percentage. A trick in progress should finish with its original sockets. Extract to keep the loadout and finds. Failure restores your launch kit. Loose submodules can be inspected here and installed at Augments aboard ship.

**Find your haul:** The [results header](art/RideFeedback.jpg) features a 3D preview of the highest-quality find. Among equipment of equal quality, the larger Power gain takes priority. Press **Up** from the actions to browse spare equipment. On the first clear, **Up** from **Return to ship** starts on Nose grab if it is still in the bag. Select a card to compare that find on the ship. You can cancel the comparison without changing equipment. The medal beside Ren marks a new award. Hover over the podium for the full list of medals and records.

Press **I / View** at results. **Newest** puts the last haul at the front of the bag, including loose parts. Look for mint underlines both there and on Ren’s equipped slots. The markers stay through reload until the next successful extraction. Check **Materials** for scrap, minerals and tools.

**Find an upgrade:** The mint **+Power** on a reward card is the best available swap. Select a spare and move between compatible slots to see the actual change for each. The first Nose grab adds a second attack and +6% Grab speed, taking an otherwise untouched starter kit from Power 100 to 102.

**Check attack range:** Inspect each offensive socket. For example, a Gravity Well on **Start** opens at the target. On **During** it opens just ahead of you.

**Changes** and **Details** show range with the proposed loadout's bonuses. Watch for the warning when a swap would leave all three air tricks without a ranged attack. Grind and Ultimate attacks can still work, but require a rail or charge. The warning leaves the choice to you.

**Tap or hold:** The first Nose grab fires Chain Lightning on **Start**. Tap its key in the air for a full grab. **During** runs once the hand reaches the board, even if you already let go. Hold to extend the grip for extra pulses or protection. **Complete** waits for the rider to release the board. Landing too soon or taking an interrupting hit cancels the finish. Additional presses queue at most one follow-up. **Changes** and **Details** show reach, minimum grip and release times. **TAP** and **HOLD** on the action bar suggest how to use the installed gear.

**Check movement limits:** Each trick takes one Movement chip. Try Blast Lift on one grab and Updraft on another. Only the first airborne boost fires. Ghost Descent shares that use when it cancels a fall. Land or catch a rail to get it back. During effects can still slow descent. Older loadouts keep the earliest Movement trigger and return extra chips to the bag.

**Time an evade:** Flash Step, Evasive Lift and Voltage Buffer share 0.3 s of recovery after each guaranteed evade. You can still jump, grind and perform tricks during recovery. Open **Character** to check the remaining wait and whether you’ve spent your air lift.

**Build During power:** Watch the mint multiplier beside the active trick. Hold a grab for one second of grip to reach **×2**. Grind in green for two seconds to reach **×1.25**. Amber holds the bonus and red drains it. Linked rails keep your progress. Stopping pauses it; leaving the rail resets it. The cyan strip fills toward the next pulse or distance trigger. **Next** still shows what a repeat of the whole trick will earn.

**Time a pulse:** Ordinary offensive pulses fire at grip or rail entry, then every **0.30 s on a grab** or **0.40 s on a moving grind**. Each starts at 35% of a single hit. Try Ice Lance on a charged jump: release after two pulses for 20 HP or risk a third for 34 HP at base power. A late landing can still break the combo. Shatter needs its own timing below. [See exceptions and limits](TRICK_SUBMODULES.md#during-buildup).

**Match the attack to the pack:** At base power, Ice Lance on Start or Complete deals 25 to the lead target and 10 to each enemy lined up behind it. Chain Lightning opens for 15 and jumps up to twice. Each jump needs a clear path to another enemy within 5.25 m and loses 25% damage. On a Power 100 Industrial route, that opener can clear three Weld Fleas (6 HP each). A rank 3 Spark Rat has 24 HP and survives a Spore Bloom opener. Target a flea or a wounded runner to spread acid immediately. For a long line, Prism Beam reaches 20.7 m and hits each target for 18. [Compare all 18 attacks](TRICK_SUBMODULES.md#choosing-an-attack).

**Time a close pass:** Try Blast Furnace as you enter a group, then try held Halo Blades along the same line. The blast hits immediately; the blades need time within 2.3 m to overtake it. For enemies bunched ahead, try Flamethrower within 6 m. Its damage falls by half at 14 m.

**Drop Caustic Wake:** Jump over an enemy and trigger the attack just before passing overhead. Watch a green drop hit on the way down, then look for bubbles along the ground. A runner crossing the strip takes a tick; a stationary enemy takes repeated damage. Check a heavy patrol on a ramp: its stance should follow the slope and damage should continue while its feet are in the acid. Start and Complete drop acid three times over 0.3 s. During keeps dropping it as you travel. Overlapping strips share damage timers. Try a pass over a gap to see where the trail breaks.

**Set up Shatter:** Steer toward a flying enemy before jumping. Start a **During** burst near the enemy’s height. For a **Complete** burst, start earlier so you finish the flip there. The first Shatter chills a fresh target without dealing damage. Use Shatter again while the cyan **CHILL** countdown is visible to detonate it. On a charged jump, grab early and keep the target within 4 m at grip and again 0.65 s later. Release in time to land. Frost Nova can supply the initial chill. Ice Lance leaves enemies unchilled. Check the pulse count on a flip: a fast rotation may only fire once.

**Compare positioning:** In Practice, pass the fixed target with a full jump and an early grab. Try the same line with Flamethrower or Chain Lightning, then with a close burst or Caustic Wake. Move takeoff earlier and later by about one board length. Try a short hop over the target. In a live mission, delay the grab until you reach a flyer’s height. Record whether the effect connects and how much damage it deals. Compare with [the takeoff distances for each attack](OFFENSE_POSITIONING.md#takeoff-distances-by-attack).

**Compare timing:** Use the same approach and jump charge for ten attempts with each attack. Count grabs that both hit and land. Record misses, late releases and damage on failed landings separately. Repeat on the moving target. In a live mission, also note which attacks still deal damage after a projectile interrupts the grab. Compare with the [scripted jump tests](OFFENSE_EXECUTION.md); those tests give early and late inputs equal weight.

### Swapping equipment

**[Swap from either side](art/InventorySwap.jpg):** In **Inventory** and at **Augments**, move with the D-pad, left stick or arrows. **LT / Tab** jumps between bag and rider. Press **A / Enter** or click a spare to pick it up, then choose a compatible slot. You can also start on an empty slot to see matching spares. Amber outlines the active section and item. Cyan marks the item you started from. Move to preview each match on the right. Press **A / Enter** again to confirm. **B / Esc** steps back, restoring the original page and selection when you cancel. Dragging a spare to a slot also works. **X / F** opens upgrades aboard ship and quick-equips a spare during a mission or Practice.

**Unequip:** Press **A / Enter** on a worn item. Focus starts on **Unequip** above the bag, even when you have matching spares. Review **Proposed: Empty** and press **A / Enter** again to return the item to the bag. For a swap, press **Down** to browse replacements and confirm the one you want. The returned item follows the current sort. Empty slots stay empty across saves and loadout changes. You can still jump and grind without modules.

**Inspect:** **RT / R** moves to the inspector. Press it again or use **B / Esc** to return to the highlighted item without confirming a swap. **LB/RB** or **Q/E** turns pages in a multi-page grid. While choosing a slot or reading the inspector, the same buttons cycle through the visible tabs. With just one page, you can switch tabs or cycle sockets directly from the highlighted item. Check the shortcuts along the bottom for **Page**, **Tabs** or **Cycle socket**. The right stick scrolls without moving the selection.

- **Changes** shows **Current → Proposed** with both items, rider Power, output, timing, chip effects and changed bonuses. Mint ▲ marks a gain and red ▼ marks a loss. Protection reads as damage reduction, so losing protection shows a smaller number in red. Duration changes appear in cyan. For flips and grabs, output per second divides the technique rating by minimum execution time. Actual damage also depends on which effects fire and hit.
- **Parts** groups the outgoing and incoming contributions by stat. Each heading shows equipped totals before and after the swap, with caps applied to both totals and the net change on the right. For example, losing Flamethrower (−10%) and adding Blast Furnace (+14%) takes explosion radius from 30% to 34%. Confirm with **Parts** open to keep the breakdown on screen. The cards change to **Before → Equipped**.
- **Details** keeps **Start**, **During** and **Complete** in view. The lit mark shows when each chip fires. **Combined passives** adds matching stats on this trick, with Ultimate scaling included. Watch for the rider cap beside a capped total. Highlight a socket for its active effect, timing, individual bonuses and level. **B / Esc** returns to the item summary. An [empty socket](art/TrickSockets.jpg) shows a plus sign and **Empty**. Aboard ship, select a socket to [manage its chip](#managing-chips).
- **[Combo synergies](COMBO_SYNERGIES.md)** appear as linked gold rings on occasional drops. In **Details**, a gold ring marks each socket that can gain a bonus. On the ride bar, the gold percentage beside the trick icon shows the largest boost. Hover for each socket's bonus and source. **Next** previews repeat power. In Practice, compare the same trick alone and after its setup.

Select an equipped flip or grab and press **LT / Tab** to link a second key instead of returning it to the bag. You can also click or drag to another numbered slot. **Shared** means another key keeps that module active. Its bonuses count once. Returning a shared trick clears only the selected key. The module returns to the grid when you clear or replace its last binding.

### Reading item icons

The bag names each trick below its icon. Longer names use short forms, such as **2× heel** for Double heelflip. Loose chips, rider gear and jump modules use icons without captions. Highlight an item for a [larger icon, full name and quality](art/ItemIcons.png). The bag counts modules, loose chips and rider gear separately.

- **Diamond color** shows quality: **white** Common, **green** Uncommon, **blue** Rare, **purple** Epic, **orange** Legendary and **gold** Unique.
- **Diamond number** shows the item’s level. For example, a blue **12** means Rare, level 12. An Ollie has no individual level, so its diamond is plain. Trick levels above 99 show **99+**; inspect the trick for the exact number.
- **Star inside the diamond** means the chip has reached [Chromatic](COMBO_SYNERGIES.md#five-submodule-upgrade-tiers). Chips start at **0** and count upgrades across tiers through **40**. At **41** the number becomes a star. Highlight a loose chip or select its socket in **Details** to read the exact total and Chromatic level. [See the same chip at 40 and 41](art/ItemIcons.png).

[Compare all 72 techniques and 72 chips](art/TrickAndChipIcons.png) or use the shapes to see where each item goes:

- **Round disc:** Equip the module in an action slot. The upward arrow goes in Jump and the bolt, star and planet are Ultimates. Flips and grabs share the three numbered trick slots.
- **Flip:** Read one row per active axis: **X** rolls the deck, **Y** spins it flat and **Z** tips it end over end. Each Roman numeral counts half turns: **I** = 180°, **II** = 360°, **IV** = 720°. A minus sign reverses the direction. Kickflip shows **X II** and Heelflip shows **X −II**. The inspector gives the signed angles in degrees.
- **Grab:** Read the board with its nose on the right and the far edge above the near one. Each glove marks a grip. Cannonball holds both ends. The board tilts with the trick, so Tailbone has a steeper angle than Nose grab.
- **Grind:** Look for the rail under the board. The spark sits over the point of contact. A curved arrow shows a spinning or flipping entry. The inspector names the contact point and shows the turn in degrees or the board position, such as **Inverted** for Darkslide.
- **Chip with gold contacts:** The center symbol identifies the effect and the color matches the mineral. The separate badge shows its role: sword for Attack, shield for Defense, double chevron for Movement and wrench for Utility. A gray chip with a plus marks an empty socket.
- **Rider gear:** Match the visor, armor or board to its slot below Ren. The colored glass, armor plates or thrusters show the mineral.
- **Minerals:** One mineral fills the icon. Two split it into equal vertical halves, three into thirds. Read left to right in **Start → During → Complete** order, skipping empty sockets and repeated minerals. For example, Lumen / Solar / Solar gives one ivory half and one yellow half. A trick with no parts has a white icon. **Details** names the mineral and effect in each socket. Mint numbers show passive bonuses.
- **Passive rolls:** One lit bar marks the weakest possible roll, two to four show intermediate rolls, and five gold bars mark the best. Hover over a bonus in **Details** to see [its base roll and both ends of the range](art/PassiveRolls.png). The number beside the bars includes level and Ultimate bonuses. When several chips add to the same stat, select each socket to see its roll.

Highlight a loose chip to see each passive once. **Trick damage** and **Trick speed** follow the trick you choose. The numbers include chip upgrades. Press **A / Enter** aboard ship to preview the fit and exact bonuses on a trick.

The HUD shows up to three live effects or cooldowns; see **Stats → Properties** for the complete list.

[Full-kit example: rail correction, a mixed Varial module and the rider overview](art/RiderConsole.jpg)

Use Left/Right on the sort control to switch between **Newest** and **By type**. Both show 20 spares per page. Press A or Enter to jump to the grid. **Manage** (L3 / M) protects a selected item with a favorite heart or lock and saves five loadouts, including rider gear. Presets reference the actual items; tuning an item changes it in every preset.

**Manage → Filter spares** combines type, quality, mineral and status. Try **Loose chips → Common → Cinder → Scrappable**. Filters apply across pages while Inventory is open. Use **Edit filters → Clear filters** to see everything again. **Bulk scrap** lists eligible items from the filtered bag. Check individual rows or select all matching spares, press Up from the select-all row to reach **Review**, then check the number of installed chips and total payout before confirming.

Set **Status → Power upgrades** to see spare modules and gear that raise Power in at least one slot. The hint shows the gain and suggested slot using the same calculation as Results. Pick up an item to compare other slots and check for **No ranged attack** before replacing your last ranged air trick. Loose chips need a host and stay out of this filter.

**Scrap aboard ship:** Highlight a spare and press **Y / Delete**, right-click it or select **Scrap**. Review the payout and any installed parts you’ll lose. The prompt starts on **Cancel**. **X / F** confirms, **B / Esc** cancels, and **A / Enter** activates the highlighted button. Starter items, equipped items, favorites, locks, preset items, pinned chips and hosts containing protected parts are safe.

To remove just one chip, highlight its socket on an unequipped trick. **Y / Delete** now reviews **Scrap chip** for that chip alone. **Extract** in the upgrade window keeps the chip and its upgrades.

**Practice** starts a separate four-segment deck with two harmless targets and a rail line. The damage clock starts on the first hit. [The last two air tricks](art/PracticeTricks.jpg) stay visible after landing. Compare grip time and casts on a tap and a hold, and try queuing Shatter after Frost Nova. Cast counts include misses. Check the damage meter for hits. Changing gear resets both displays. An equipped Ultimate refills between activations. Esc or the gate returns to the ship. Practice changes, rewards, deaths and clears never enter the campaign.

**Try any trick:** Open **Bridge → Arcade → Practice** aboard ship, then press **I → [Trick library](art/PracticeLibrary.jpg)**. Pick **Flips**, **Grabs** or **Grinds**. Each has three pages of eight techniques. Turn pages with Q/E or LB/RB to keep the same row highlighted. Select a sample, then its slot, or use **X / F** to quick-equip. Close Inventory and tap its number in the air for a flip or grab. Hold to extend a grab, or catch a rail with Shift for a grind. Library samples have empty sockets and no level diamond. The inspector and Stats label them **Practice**. Choose **My gear** to compare a trick with your own equipped effects. Unequipping a sample returns it to the library. Compact slots abbreviate some names; the inspector shows the full name.

**Bridge → Arcade → Local race** starts a local two-player time trial on a fixed four-segment course. Press Enter or A for a three-second countdown. Cross the green gate within 120 seconds. The checkered stripe above the arch marks the finish for jumps, too. After P1 finishes, pass the controls and confirm the handoff. P2 races a cyan ghost of P1. The clock shows P1’s finish time beside P2’s elapsed time. The fastest time wins; equal times tie. Esc or Start leaves the match. Both turns use the ship’s equipped kit, with no equipment changes, rewards or penalties.

![Riders together, P1 ahead and P1 flipping above the course](art/GhostRace.jpg)

The replay stores P1’s body, joints and board pose in memory for this match only. The projection uses the equipped board shape, helmet fins, armor and jets. The ghost fades near P2 and the marker reads **P1 + P2** when the riders overlap. The marker stays upright through flips. The projection casts no shadows and its board light stays off.

### Style and Arcade

[See Arcade, photo mode and the personal-best ghost](art/Arcade.jpg) · [Compare the inventory, landing screen and results](art/ArcadeComparison.jpg)

The lower right of the [ride HUD](art/RideFeedback.jpg) shows your running style total. Your letter grade appears with the first points. Look to the left for the points from the last trick or linked landing. The arc on the far left shows your current speed bonus.

Each landed air trick starts at **100 style**, plus **50** for each trick after the first in that chain. A perfect chain adds **75**. Travel at least **4 m horizontally** between takeoff and touchdown to earn full points. A chain with mixed techniques, a direct combat hit and landing at 11.25 m/s or faster each add **25%**. Linking a completed grind of at least 4 m into the jump adds **50%**. Bonuses add together. Each completed grind earns 10 points per meter, rounded down to whole points, up to 500. Transferring between grinds of at least 4 m without touching down earns another **100** per transfer.

Linked [manuals](#manuals-momentum-and-wall-rides) count toward the highest-scoring combo. Each jump still settles its own mastery, Ultimate charge, socket effects, longest airborne chain and Freestyle credit. For example, two single perfect Kickflips linked at 9.5 m/s score **175 + 218 = 393** on a clear deck.

Short jumps still count for perfect mastery. Their style starts capped at 225, then halves on each repeat and reaches zero on the fourth. For example, repeating a perfect Kickflip in place scores **175, 87, 43, 0**. Land a moving trick to reset this. Freestyle requires the same 4 m of travel and uses a separate objective score. Grades start at **D**, then **C** at 100, **B** at 350, **A** at 700 and **S** at 1,200. Extract to bank records. Results show your grade, longest air time, longest grind and highest-scoring combo. Hover for the full list of improvements.

Air time runs from leaving the ground or a rail until a successful touchdown or rail catch. A failed landing, respawn, return to an unfinished task or entry into zero-gravity flight interrupts the attempt. The initial drop from orbit doesn’t count.

Back on the [crew deck](art/ArcadeRide.jpg), watch the cargo unload and listen for short exchanges with the crew. Armor and reactor upgrades add hardware to the machinery. Each guardian you defeat earns a [miniature above the Bridge](art/GuardianModels.jpg). Match the medal to the emblem on its left drive cover. Look above the Bridge, Foundry and Hangar for family members after their [rescues](CAMPAIGN_LOOP.md#story-progression).

On the ship, open **Bridge → Arcade**. **LT / Tab** switches between courses and mastery. **Left / Right** changes the route, trick type, paint or trail on the highlighted row. Press **A / Enter** on any trick in the mastery list to jump to Paint.

The three mastery lists track 24 flips, 24 grabs and 24 grinds by technique. The air record is the longest landed chain containing that trick. For mastery, land it perfectly. For a grind, finish at least **15 m** in one continuous grind with that technique installed. Mix any unlocked paint and trail, then choose **Apply colors**. Each slot keeps its own records and appearance.

| Techniques mastered | Paint | Trail |
| ---: | --- | --- |
| 1 | Glacier | Mint |
| 3 | Solar flare | Ember |
| 6 | Wild orchid | Ultraviolet |
| 12 | Verdigris | Lime |
| 24 | Cherry | Rose |
| 48 | Midnight | Ion blue |
| 72 | Starlight | Gold |

**Daily sprint** offers the same course to every rider for one UTC day. The starting terrain follows the [mineral wheel](COMBO_SYNERGIES.md#wheel-of-elements): each day starts on the next mineral and ends on its clockwise neighbor. The date also determines the layout. **Cleared routes** uses the layout of the first ride that cleared each area, including the final stage of a multi-stage job. Older clears without a recorded seed get a stable course based on the destination and area. Campaign revisits still roll fresh routes.

Solo races use the current kit, a three-second countdown and a **300-second** limit. Look for the vertical checkered stripe above the green gate and cross at any height. The course keeps its region signs but omits bonus event posts and Lockdown warnings. There are no enemy encounters, mission objectives or campaign payouts. Esc or Start during the countdown or ride abandons the attempt. Practice and races never bank style or mastery.

Your fastest solo finish sets a local target. A cyan rider marked **PB** replays the previous best on that course. At the first crossing of each segment boundary, a negative split means you’re ahead of the ghost. Local two-player races compare against P1. At a solo finish, **R / X** retries from the countdown. **Enter / A** returns to the ship. If the UTC date changed, the new daily course appears before the next countdown.

Times are saved in the campaign slot; compressed body and board recordings live beside it in `savegame*.json.*.ghost` files. Missing, damaged or incompatible recordings leave the saved time available. Playback checks the recording format, course seed, physics rate and personal-best ID. A faster run replaces the recording. Older times use the original 60 Hz clock.

### Combat feedback

Health bars follow wounded enemies for 2.4 seconds. A bar hides briefly if it crosses Ren or the balance meter. Damage numbers combine rapid hits. Gold criticals with an exclamation mark get the first available space, followed by white direct hits and mineral-colored periodic damage. Up to 12 enemy numbers can appear at once. In a crowd, a number can drop out to keep the rider, balance meter, health bars and mission text clear. Cyan marks absorbed damage, salmon marks hull loss and green marks repairs. See the [attack comparisons](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance) for standard and reduced effects.

The upper left shows up to three active effects with a mint line. A held ability shows its current power there, including equipment, repeats and synergy. The mint multiplier beside the trick icon tracks how much you’ve built up during this grab or grind. **Stats** gives the full list and elapsed times. Small colored marks identify new casts, including misses. [Ultimate casts](art/TrickEffects.jpg) keep their **ULT** label when several abilities trigger together. The lower bar lights active keys in cyan and shows Ultimate charge in gold. [Inspect the balance meter and hits during a crowded grind](art/RailReadouts.jpg).

Fast successive hits with different minerals can produce steam, arcs or paired trails. These effects leave damage and status rules unchanged. Heavy finishing hits briefly slow the action. A guardian’s last hit frames the breakup and staggered detonations; you can head straight for the gate. **Reduce impact flashes** dims the blasts. [See combat and riding captures](art/ArcadeRide.jpg).

When a Sentinel or guardian engages, its name and HP appear at the top center. The view widens briefly to frame both opponents. A light crosses the guardian’s armor in its sector color and gives way to the attack warning. Keep riding throughout the introduction. The health bar, wider arena view and faster adaptive score stay active through a short retreat or a respawn at the arena beacon. Grind Radio keeps the song at its recorded tempo. Ride farther back to return to the normal view. **Steady camera and reduce motion** keeps the usual zoom throughout.

Ride through the Scrap Keeper’s press. A blue-white outline traces the parts of Ren and the board hidden by boss armor. Follow the board angle through a flip and check the warning along the deck. **Reduce impact flashes** dims the outline. Photo mode hides it.

Guardians enter phase II at half health. The Crown enters phase III below one third. Marks on the bar show these thresholds. Cargo switches to a total mineral count during the fight. Pause to review the detailed objective and HP. Watch for a transmission at the first region change on a guardian approach. During a strike, two white lights move toward each other along the lower edge of the danger zone. Get clear before they meet. The [sector table](CAMPAIGN_LOOP.md#sectors-and-progression) lists the counters.

[Compare each warning with its impact](art/GuardianStrikes.jpg). The Keeper lowers a striped press. Glass Fang closes quartz blades above the deck. Spore Engine grows hooked roots on both sides of a safe gap. Sun Eater focuses a vertical beam, and the Hollow splits the marked lanes with violet cracks. The Crown borrows these patterns. The whole span between the end markers is dangerous up to the pair of small upper marks, including the space between blades or roots. Enable **Highlight rails and strike edges** in Sound and accessibility to see dashed guides on both sides.

### Managing chips

In the ship’s **Inventory** or at **Augments**, highlight a trick in the bag or on the rider and press **X / F** to [open its upgrades](art/TrickSockets.jpg). After one clear, choose **Unlock Augments & Foundry** for free. The selected trick stays fixed.

In **Details**, highlight a socket and press **A / Enter** to install, extract or swap chips. On an occupied socket, **Extract** is the first choice when available. Confirm the named action to spend tools. **X / F** on a highlighted chip opens its upgrades. On an empty socket, **X / F** opens the main module’s upgrades.

In **Upgrades**, **Up/Down** chooses **Main module** or a chip. **A / Enter** moves to the chip selector or available actions. Use **Left/Right** to browse there, **LT / Tab** to switch sides and **LB/RB or Q/E** to switch between the main module and the last chip. **B / Esc** steps back to the cards, then returns to the items.

On a **loose chip**, **X / F** previews its next level and cost without installing it. **A / Enter** starts installation with that chip selected. Choose the destination trick with **Left/Right** and a socket with **Up/Down**. Equipped tricks appear first. You can also drag the chip onto an equipped trick.

| Action | What happens when you confirm |
| --- | --- |
| **Upgrade module** | Spend 10 × the current module level in stored minerals, largest stacks first. Gain 10 base power. Compare current and next output for each installed chip. Chip levels, timing and passive bonuses stay the same. |
| **Faster / Stronger** | Spend a tuner to trade output for speed or speed for output. The module keeps its level. |
| **Upgrade chip** | Spend the displayed recipe to increase this chip’s active output and passive bonuses. The module and other chips keep their levels. |
| **Install** | Spend one installer to fit the previewed chip in an empty socket. |
| **Swap chip…** | Compare **Current** and **After swap**. A dash means that chip gives no bonus for that stat. Confirm **Swap** to spend one extractor and one installer. The old chip returns to the bag with its rolls and upgrades. |
| **Extract** | Spend one extractor to move the chip intact to the bag. |
| **Scrap…** | Destroy a removable chip on an unequipped trick for one scrap. The confirmation starts on **Cancel**. |

The starter Ice Lance and Hardlight Shield are permanent. You can swap a trick’s only removable chip. To extract or scrap its last chip, fill another socket first. Equipped tricks and all their installed chips are protected from scrap, including a trick still linked to another key. Craft chips and tools at the **Foundry** using [scrap and minerals](CAMPAIGN_LOOP.md#materials-and-spending).

**Upgrade chip** compares the current chip with its next level. The wheel lights the required minerals. Read **stored / required** and look for shortages in red. Focus, Triad, Pentad and Convergence each have ten levels. [Chromatic](COMBO_SYNERGIES.md#five-submodule-upgrade-tiers) has no gameplay cap. Record how many successful missions it takes to reach Focus 10 from empty storage; the initial target is 5–8.

**Pin** tracks one loose or installed chip’s next upgrade. Check **Inventory → Materials** for shortages, including any cargo you’re carrying. **◆** marks destinations with a matching deposit or patrol drop. The landing brief lists the matching minerals for that area. The pin follows the chip through extraction and swaps, protects it from scrapping and clears when you upgrade it. To remove it yourself, select **Unpin** in Materials aboard ship or in the chip upgrade window.

### Original properties

The [original properties](MODULE_PROPERTY_POOLS.md) remain available on Ollie and previously rolled items:

- **Ollie:** Launch effects fire on takeoff. Landing effects require a clean floor landing. Breach Kick needs a downward speed of at least 13 m/s. New Ollie drops also improve charge rate, launch height or the time to release a charged jump past a ledge. Check **Changes** and **Stats → Movement** when you equip one.
- **Grind:** Entry bonuses and contact hits apply once per continuous line. Moving faster than 6 m/s builds Overcharge Rail damage. Radiant Edge pulses while moving with the balance marker in the middle half. Corrosive Rail Wake persists for 0.7 seconds after passing a spot.
- **Flip:** Each flip can hit each enemy once. Caustic Slice deals damage over time, Radiant Cutline can hit enemies behind the target, and Void Execution adds damage at half health or below. Quick Reset forgives a nearly finished flip on touchdown.
- **Grab:** Release effects require finishing recovery. Landing effects remain pending until a clean landing; catching a rail or missing the landing clears them. Shock Snap needs at least 6 m/s at release. Repeated releases in one jump trigger one set of landing effects.

Enemy markers: green for acid, blue for chill, purple for increased incoming damage and gold for distraction. Fractional repair accumulates until it restores a whole HP. Salvage effects pull nearby crystals and accelerate magnetic loot. Break effects destroy nearby shock hazards and open loot props.

## Mission discovery

[Watch a scan, first landing, sector arrival and guardian introduction](art/Reveals.webp) · [Cleared landing, contested planet, arrival and retry](art/OrbitalMap.jpg) · [Probe and landing screens](art/MissionDiscovery.jpg)

The scan passes behind the pins. You can select a landing immediately. A first visit opens on a wider view with light matching the main mineral moving along the deck. Steering and the mission clock start as usual. After sector travel, the mining ship flies into view inside the campaign log. Scroll during the transmission or close it immediately to launch a probe. **Steady camera and reduce motion** keeps the map, camera and arrival portrait still. **Reduce impact flashes** removes the scan and extra mission lighting.

1. **Discovery:** Choose a probe tier. The first launch per campaign is free, including Survey and Deep, and finds a planet. Further Basic / Survey / Deep launches cost **5 / 15 / 25 scrap**. After the first extraction, Survey and Deep let you divert the scheduled discovery to an abandoned ship or station. Deep also lets you target any main mineral and suggests the largest pinned shortage. Use Left/Right to choose, then **Launch** to spend scrap. Back cancels.
2. **Missions:** Use Left/Right to select a marker on the orbital map. Press **Enter or A to launch**. Up returns to destinations. With a mouse, click the point or its label and use the launch button below. **?** means unvisited, a filled dot marks a known mission, and a mint check means cleared. The [preview](ENVIRONMENT_INVENTORY.md#crew-deck-equipment) shows control, minerals, patrol drops, biome order, tier and Power range. The mission and exact payout stay hidden until you land.
3. **Land:** Read the discovery notice and top-right HUD. Each ride ends at the gate on the right. From Glass Reach onward, new areas have [two to four stages](CAMPAIGN_LOOP.md#multi-stage-missions). Extract to keep your cargo and save your progress. Press **Enter / A** on **Next stage** to continue or **Esc / B** to return to the ship. A failed ride keeps the same stage and objective. A free retry rolls new terrain.
4. **Explore:** The first full clear of an area in the current sector advances the campaign once, up to 20. Starting at destination six in each sector, the first area you finish at each site pays six extra main minerals, an extractor and an installer. Use **Find next area** to locate unfinished work. At 20 clears, follow the signal at the sector's first discovery. Its Power can exceed the original survey range and appears on the chart after landing. After travel, close the transmission to return to Discovery.

**Stage playtest:** Leave after a stage, reload and find **Continue** at the Bridge. Check the current stage number, job, Power and route. Finish the other stages and revisit. You should land directly on the final job. Record how often players use **Next stage**, how long they spend in results and which jobs feel repetitive. Check whether they notice the exploration bonus before spending on a sixth probe.

**Short on scrap:** **Retry** means the mission is known but unfinished. **Revisit** means you have cleared it. If you cannot afford a Basic probe, **Discovery** focuses a shortcut back to a free landing. A known Extraction awards at least five scrap. If your next engine upgrade would leave too little for a probe, the Bridge warns you before travel. You can still depart and earn scrap at an earlier destination.

The table gives standard gate conditions. On a two-pass approach, double Hunt marks, Recovery defeats, mineral quotas, Freestyle points and Rail rush distance. Vault and Siege keep two marks and one Sentinel. Timed jobs always use a standard route.

| Scenario | Gate condition |
| --- | --- |
| Extraction | Reach the gate. |
| Time trial | Reach the gate before the timer expires. Inventory, character inspection and pause stop the clock. |
| Hunt | Defeat 3–5 marked targets, depending on tier. Follow the distance arrow. |
| Miniboss | Defeat the Sentinel in the final stretch. Watch for aimed shots. |
| Boss | Defeat the sector guardian. The final Crown encounter adds a third phase. |
| Recovery | Meet both mineral and kill quotas. |
| Salvage rush | Meet the mineral quota and extract within the time trial limit plus 20 seconds. |
| Bounty | Pursue and defeat the marked elite and extract within the time trial limit plus 45 seconds. |
| Vault | Collect both marked keys and defeat the Sentinel. Ordinary crystals cannot replace a key. If you miss one, return from the locked gate and ride along the ground to the marker. |
| Siege | Destroy both marked turrets and defeat the Sentinel. |
| Salvage | Collect 4–8 minerals. Scrap does not count toward the quota. |
| Courier | Deliver the case within the time trial limit plus 20 seconds. The HUD separates base pay from the tip. Each hull hit costs one of five tip points and extinguishes one case light. A full shield block keeps the tip intact. Base pay stays the same even with all five lights out. |
| Freestyle | Score 5–9 points. Travel at least 4 m horizontally in the air and land cleanly. Each aerial trick is worth one, with one extra point per perfect landing. |
| Rail rush | Grind 24–40 m in total, or 48–80 m on a two-pass approach. You can switch rails or stop between grinds. |
| Escape | Outrun the [regional hazard](ENVIRONMENT_INVENTORY.md#escape-hazards). You get a 12-second head start. It reaches the gate at the deadline. |

**[Watch an Escape chase](art/EscapePlayback.webp):** Check the hazard name and your lead in meters below the route. A sandstorm can still be chasing you into Snow peaks. When it reaches the border, the blowing sand turns to snow and the HUD changes to **Avalanche**. Loose particles can blow past safely. The chase ends when the dense crest reaches the board, even in midair.

**[Reading the gates](art/GateStudy.jpg):** Ride right under **START** as soon as you land. The last gantry marks **EXTRACTION**, **SENTINEL** or the sector **GUARDIAN**. The warning dims during combat and switches to green extraction arrows once the gate opens. At the exit itself, an amber cross means tasks are still open. When three green arrows light up, the bolts retract and you can cross on the ground or in the air to bank cargo. A finish with one or two hull points shows the remaining hull in the results prompt. [Watch the gate unlock and Ren return to orbit](art/GateMotion.webp).

When Ren is destroyed, check the source of the lethal hit during the respawn countdown. A red cross on the route bar marks the last wreck until you pass it. The permanent route display names the region. With lessons enabled, a wall ride prompt stays above the trick bar until you catch or pass the wall.

Approach results show the next job. The last stage pays the mission scrap and shows your ride time, personal best, longest landed combo and perfect landings. If you pass a required target or miss a quota, press **E** near the locked gate. You return to the first remaining mark, the long grind line for Rail rush, or the route start for other tasks. The return sets a new respawn point and rearms later beacons. Health, cargo, task progress, spent events and loot persist; the timer keeps running.

On the Bridge, a visited multi-stage area has a segmented rim. Each mint segment marks one saved stage. **2/4 saved** beside a destination means you can resume on stage 3 of 4. If several areas are in progress, the row shows the one with the most stages saved.

If time runs out or the hazard catches you, results show distance remaining, lost cargo and a riding tip. **Retry stage** returns directly to the failed stage on a fresh route. Single rides and revisits use **Retry area**. Each landing counts as a visit. A failed ride leaves saved stages, the objective, stored cargo and mastery records unchanged.

Hull and ollie upgrades each cost 25, 50, 130, 260, then 465 salvage, spending scrap first and the most abundant minerals next. Hull adds 10 base HP per campaign level (one HP in the full-kit fixture). The ollie module adds 0.8 m/s per level to ground and rail takeoffs. See [system prices and a three-mission example](CAMPAIGN_LOOP.md#materials-and-spending).

### Mineral worlds and rival ships

In a new Rust Belt save, use Basic probes from the Bridge. Probe numbers include the free first survey. Select areas 01 and 02 on a mineral world and compare the [two factions](CAMPAIGN_LOOP.md#planetary-control). On the second probe, look for red Iron Vow robots dropping Cinder in 01 and gold Sun Guild robots dropping Solar in 02. Changing the area can reverse the ride or add a third region. Compare the minerals from robots with the ground crystals as you cross a biome boundary. The local seam changes; the patrol stays the same.

| Probe | What to look for |
| --- | --- |
| 2 | **Cinder / Solar** — ride past lava vents and molten falls, then watch for shock traps under the magnetic coils. |
| 3 | **Asteroid field** — cross a belt of fractured rock to a faction relay base, or approach the craters from the base. |
| 4 | **Barren planet** — follow exposed basalt and a long descent into the relay compound. |
| 5, 10 | **Rival ship** — enter via the launch bay, gun deck or drive core. Each ship has one Siege job among its four hidden missions. |
| 6 | **Lumen / Verdant** — ride over glaring desert crests and catch a rail among the roots of a hanging grove. |
| 8 | **Azure / Umbra** — descend the ice chute into dark caverns. Look for silver edges and the paired white clamps on black Umbra rails. |

**Raid defense:** Iron Vow uses red and ivory with a single slash. Tidebreak uses blue and cyan with two slashes. Look for the same colors on the chart, bulkheads and patrols. On a warship's Siege landing, both marked turrets and the Sentinel must fall before extraction. You choose when to board. Ignoring a raid costs nothing.

**Gravity outage:** Each pass through a rival ship has one stretch of floating cargo between cyan gates. The board lifts automatically. Use the ride keys and Up/Down or the left stick to steer toward the elevated pickup. Counterthrust changes direction gradually. Brake to a stop with the grind control, then thrust to start moving again. Try backtracking across the field. Gravity resumes at either exit, and holding your previous direction through re-entry keeps the board level. The prompt shows alternate vertical keys if custom bindings occupy Up or Down. The separate gravity inverter still performs its guided flip.

## Route events

The 12-segment opening extraction introduces a ravine with a high rail, a gap and Lockdown on segments 3, 6 and 10. Each standard pass places two distinct events on segment 6 and the fifth segment from the end. An approach has four events across two passes. Siege always includes Lockdown. Hunt, Recovery, Miniboss and Vault can roll it. Timed missions skip it. Rail rush and Freestyle include the matching challenge, Salvage and Salvage rush include Crystal run, and Courier, Time trial and Escape include Relay. The top-center panel tracks event progress independently of the mission.

**Lockdown:** A red force field closes around the rider and one wave spawns inside. The dome spans 32 m and rises 14 m above the deck. Ride the middle rail and jump off it to attack. Clear the whole wave to release the field and earn scrap. Waiting it out won’t open the dome. If Ren is destroyed, the field, remaining wave and its shots disappear immediately. Normal cargo loss and checkpoint recovery apply. The mission countdown pauses while the dome is up.

**Bonus events:** Look for [cyan checks and a pair of timing strips](art/RouteMarkerStudy.jpg). Reach the line to finish a Relay. For the other bonuses, meet the target before crossing it. On a steep approach, watch for the second checkered panel at the foot of the post. You can ride past a challenge or turn back within its segment to try a missed jump again. Leaving the segment, running out of time or getting destroyed ends the attempt. Each event activates once per run, including after a respawn.

[See the dome, parkour rings, grind line, damage challenge and freestyle course](art/RouteEvents.jpg)

| Event | Goal | Scrap |
| --- | --- | --- |
| Lockdown | Defeat two Scrap Springers in the opener. On full missions, defeat a Springer and the local ground and flying enemies. | 4 opening, 5 full |
| Parkour | Jump through all three cyan rings. Charge on the flats and release before each dip. In Caves and Umbra depths, hold grind to catch the black rails between jumps. Each ring counts once. | 2 |
| Grind line | Cover 24 m in one continuous grind. Jump early and hold **Shift** as you descend onto the long rail. Leaving it resets the distance. | 2 |
| Damage rush | Deal the displayed damage to the two armored heavies within ten seconds. Damage to either counts, including periodic hits. The target is 30 HP at mission power 100 and scales with power. | 2 |
| Freestyle | Land three aerial tricks cleanly. Travel at least 4 m horizontally per jump. The gold pad gives extra airtime. | 2 |
| [Iva’s signals](CAMPAIGN_LOOP.md#story-progression) | On sector clears 7 and 14, pass through two or three numbered rings in order. Perform the move marked on the amber ring. A mint pulse confirms a match. Extract for a medal. | 4 / 6 |
| Relay | Reach the cyan gate in 4.6 seconds. | 2 |
| Crystal run | Collect four of six minerals before the gate. | 2 |
| Intercept | Defeat two of three drones within ten seconds before passing the gate. | 2 |

Run `godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/EventSmoke.gd -- --mission-smoke --campaign` and require `EVENT SMOKE PASSED` with no errors. The test clears the opener with starter flips and damage immunity. A test-only timed route checks death, release, shot cleanup, repeat visits and every bonus, using scripted hits for combat and riding inputs for jumps, tricks and balance. The separate `RouteSmoke --ride` traversal test clears the dome enemies by script.

## Route generation and encounters

- Standard routes contain 18–22 segments of 64 m, increasing by one per tier. Approach stages connect two passes for 36–44 segments with two crossings and a single gate. Ordinary hills accelerate the board up to 1.6× ground speed. Green pads refresh the boost and add horizontal speed up to their multiplier.
- Each pass keeps its own order of two or three biomes. Abandoned ships and stations use industrial and abandoned station sections. Planet [biomes](ENVIRONMENT_INVENTORY.md#planet-identity) follow the surveyed minerals. For example, a Verdant world with Azure and Lumen seams can connect jungle, desert and snow peaks. Underwater uses the normal hoverboard controls. Transition segments announce the region and blend the sky and deck.
- Spend a full 96 seconds on an open stretch to see dawn, daylight, sunset and night. Watch the shadows change length, the stars brighten and distant lights stand out. Pause and resume to check that the local hour holds. Retries start at the same hour.
- [Watch a 24 m gravity drop, reef jets, a geyser and a sandstorm](art/RegionalPlayback.webp). In an asteroid **Gravity Pocket**, rolling drums and bouncing rocks lead to a drop of **18, 24 or 27.8 m**. Hold right as you ride off the lip. At base speed you float past the crystal and land level on the shelf. Release and press a direction again to rotate. Rival ships keep their separate booster flight.
- Follow rising bubbles to two or three **Reef Jets**. Each splash lifts you about **7 m**. A charged jump can clear a jet. In **Cinder vents**, look for smoke and arcs of molten rock. Ride through one to three **Lava Geysers** for **12 m** launches. Watch the water foam or lava crust rise around the board on contact. Hold forward for a level landing. Stop on a vent to check that you can land and leave.
- In a **Sandstorm** on Desert or Lumen dunes, watch the windsocks at each pole. Low amber dust blows against you. Jump above the split between the socks to catch a tailwind and release direction to stay level. Expect one long gust or up to three shorter gusts at different heights. Ordinary blowing sand elsewhere affects visibility only.
- [Watch three dodges](art/TransferPlayback.webp). A crack, loose debris and a glowing seam warn of **avalanches** on snow and **landslides** in rocky regions. In the hills, jungle and Verdant grove, **thorn roots** sprout along the track. Charge at the first warning and release before reaching the seam, or brake and let the danger pass. Watch for up to three waves.
- Ten shared layouts include flat connectors, ramps, split platforms, half-pipes and gaps with rail crossings. Each biome adds a distinct terrain profile, its reverse and its vertical inversion, with rails following the terrain. The generator aligns floor heights and limits elevation drift.
- Each full mission has a pair of caches on a grind route. Watch for **Choose one cache** above the trick bar and two arrows with mineral symbols beside the track. When a Relay leads into the fork, the Relay payout appears beside scrap as you pass the cyan gate. Take the upper rail for two secondary minerals and three scrap or stay low for two primary minerals. Taking either removes both and turns off the sign. Magnets leave the caches in place. Mineral missions also have elevated double pickups and enough ordinary pickups to meet the quota without caches.
- At a biome change, look for gold arrows above the deck. Charge a jump and hold grind to reach the [overlook rail](art/ArcadeRide.jpg). Approaching at rail height reveals a separate cache of three secondary minerals. Ride through it to collect them. Solo trials keep the rail clear of loot.
- Routes with room for a second challenge near extraction can link Spillway → Roller Exit or Viaduct → Drop Steps. Launch Catch uses a gold pad to reach an overhead rail. Pump Track has short, separated grinds. Split Bowl offers a high shortcut above a lower rail chain. Kicker pairs a speed pad and uphill takeoff with an elevated catch. Missing a transfer leaves a continuous lower deck.
- Five ordinary crossings offer a mineral and a clear run: the introductory rail gap, a raised landing, two jumps with a recharge island, a 25.5 m cable crossing or a long jump to a lower shelf. Gold stripes mark takeoff and cyan marks the landing. The last 64 m before the first gap are clear of launch pads. At boost speed, shorten the first hop onto the island and release direction in the air so you land level and can charge again. Jump onto the cable with Shift held and use left/right to balance.
- **[Mineral rails](ENVIRONMENT_INVENTORY.md#mineral-rails):** Look for the local mineral color or a neighboring color near a biome change. Red-orange vents damage enemies. Ice-blue snowflakes send Chill ahead for Shatter. Yellow chevrons accelerate the board in either direction.
- **Repairs and shields:** On green crosses, each lit square below the balance meter is one repair. Grind 3 m while damaged to restore 2% of maximum hull. The line holds five repairs. On white diamonds, grind 3 m for **PRISM READY**. The prism blocks one projectile. After you leave, the **Lumen prism** timer shows the last second of protection. Remounting either line preserves its remaining charges.
- **Black Umbra rails** have silver edges and pairs of white clamps. Catch one with **Shift / Y**. An infinity symbol replaces the balance meter. Grind for the entire connected line without correcting drift, even uphill. Jump off with **Space / A** or ride to the end. Every other mineral and gray steel still need balance.
- **[Powered crossings](art/PoweredCrossings.jpg):** Hold grind before reaching the first rail. Each catch boosts the board. Hold jump at **CHARGE**. The top bar shows actual charge, with a white mark at 25%. Watch the lower needle move toward the gold strip. Release when it crosses gold and keep holding grind to catch the lit landing. A held jump started just before a catch carries into the next charge. You can release up to 0.6 m early. If you reach the edge with at least 25% charge, the landing stays lit for about four more physics ticks while you can still release. Missing a jump returns you to the entrance beacon.
- **[Eight layouts](ENVIRONMENT_INVENTORY.md#grind-segments):** Try both paths on High Road. Charge at least 90% to light the upper rail and catch it for two extra minerals. Watch Breakaway drop behind you, jump through the Steam Lift plumes and chain all three transfers on Cascade. The rival can jump alongside you. Watch its crouch and the interceptor’s dive warning.
- **Style bonuses:** Release in the raised mint section, 0.9–2.3 m from the end, and catch the target for **Perfect Transfer** (+100). Finish a flip or grab between takeoff and catch for **Death Defying** (+150). Each awards once per gap. Complete the whole crossing without hull damage for **Rail Surfer** (+200). Defeat the riding rival during the crossing for **King of the Rails** (+125). Each awards once per crossing. A retry can earn a missed bonus.
- Look for a silver edge and paired marks at each end of an ordinary [grindable surface](ENVIRONMENT_INVENTORY.md#grind-surfaces). Enable **Highlight rails and strike edges** for a stronger outline. Fine cracks and amber edges mark destructible rails. The line trembles lightly during a grind and stops when you jump off. Connected spans share strain and collapse after 1.1 seconds of cumulative contact. A mounted speed boost falls with the broken rail and stops working. After four seconds, the fragments fade and the line reforms over 1.5 seconds. The boost returns when you can catch the rail again.
- On a [freight lift](ENVIRONMENT_INVENTORY.md#dynamic-passages), steer both ways and try a short ollie back onto the rising platform. Hold right to ride straight off when the edge turns green. If you drop off the left side, wait below for the car to return.
- Charge a jump before a phase gate and release it on the upper deck. The camera follows a cyan pulse between rings for 0.3 seconds. You can steer and release the jump during the pan. Reduced Motion cuts directly to the exit. Try a low jump through the ring to keep your height and speed. The gravity inverter guides the flip and releases you upright. Coast off a cascade or jump the striped trapdoor to skip the lower cache.
- On **High Falls Lift**, ride the car to the green light, then roll off the short upper ledge for a 34.4 m drop. **Plunge Gate** drops 31.2 m to a pool with a phase ring at the far end. **Powder Falls** drops 28 m through blowing snow in Snow peaks and Azure fjord. On all three, keep holding right as you roll off to stay level. Release and press a direction to rotate, or ollie from the lip for normal air controls.
- On **River Rapids**, stay on the rushing water for a push up to 2.15× ground speed. Jump or steer uphill to break out of the current. Release right as the channel widens to coast across the pool. The same boost works on the safe lava in **Cinder vents** and the ice chutes in **Snow peaks** and **Azure fjord**. The frozen lake cuts coasting friction by 85%. Steer against your motion to brake.
- Compare [the four surface effects](art/PassagePlayback.webp). Water fans out behind the board and splashes to both sides on landing. Lava throws glowing droplets, ice scatters shards and powder leaves a cloud and a pair of tracks. The snowfield uses normal coasting friction.
- Standard planet missions have a three-tile descent in the first biome, with shorter terrain profiles in later biomes. Hills have short rollers, dunes have wider crests and snow peaks have the steepest sustained grade. The curve begins and ends level, with no forced launches, rails or traps along its 192 m length. Release the direction key to coast or charge a jump for tricks. The existing 2D simulation and the smooth-shaded 3D mesh use the same height samples every 0.4 m.
- A local flyer can patrol a descent, biome transition, crossing, passage or traversal event. Look for one during a gravity change, where the odds are higher. A stretch can also be clear. Scouts are optional targets. Powered crossings and combat events keep their own guards and waves.
- Tricking previously had no offensive contact handler. `EnemyBase` now checks the rider's trick and grind state on entry and defers damage until after the physics callback. Unstable rails increase balance noise because the current grind controller derives speed from entry momentum.
- `MissionView3D` maps `(x, y)` to `(x, -y, z)` and follows the rider with a perspective camera tilted down 13°. [Cliffs and piers](ENVIRONMENT_INVENTORY.md#ground-faces-and-catwalks) follow the terrain profile and deck undersides. Only the marked rail and gameplay surfaces catch the board. The trick controller owns the board pivot and landing angle. `RiderModel` adds suspension travel around that pivot. Menus and HUD remain on the canvas. The ship keeps its fixed orthographic camera.
- `MobRoster` defines 146 regular species and 44 rail guards. Of the regular species, six are shared, 16 regions have eight each, and the six mineral biomes each add a ground and an air species while sharing alternates and reinforcements with related habitats. Watch for slow armored heavies, fast runners, packs of four ground pouncers and flocks of three diving flyers. The shared **Siege Walker** lobs a mortar at your last position. Move out from under the **Storm Carrier** before it drops a fan of shots.
- Approach the same pack at different speeds. Watch for runners braking or surging, separate flight heights and changes of direction between attacks. A jumping enemy picks its landing as the warning begins. A diver commits to the red line. Dodge after the warning and check that the attack follows the promised path.
- Extra encounters rotate through five options (the shared heavies alternate in the fifth slot). They use spare space starting on the third tile, at least two tiles apart until rank 3 or density 1.4. Traversal, transition, downhill and final tiles are excluded. Local backup can also fill an open lane away from marked targets and crossing approaches. At Power 100 and rank 3, heavies have 99 HP, runners 24 and pack members 6 each. Time a Frost Nova or Blast Furnace as you reach the middle of a pack, before it scatters. Extra kills count for Recovery. Hunt requires marked enemies.

## Ride diagnostics

Build with `dotnet build` and use the Godot 4.6 .NET debug executable from the project root. Both flags are optional:

- `godot --path . -- --ride-debug` starts the usual menu and shows live frame timing, physics, draw calls, route, movement and combat data during a ride. F3 toggles the panel unless bound to a game action. The panel shows speed in m/s. The local log keeps world pixels and pixels per second for comparison with older runs. This flag alone writes no diagnostics.
- Add `--ride-log` to record locally. Used alone, it starts with the panel hidden. It replaces `user://last-launch.json` with a copy of the campaign and launch inputs at mission start and appends a summary to `user://rides.jsonl` at extraction, timeout or scene exit. These files stay on the machine. Delete them to clear them; the log has no automatic size limit.

Seeds are decimal strings to preserve signed 64-bit values. `Sector` and `Area` are one-based (area 5 is the signal, 0 indicates no campaign coordinate). `Stage` shows the current step on a staged first clear. `FirstVisit`, `CampaignObjective` and `Retraces` distinguish new landings, progression and returns from locked gates. Only the final stage can set `CampaignObjective`. Speed uses absolute horizontal velocity; distance integrates sampled velocity. `GrindDistance` sums actual movement along rails, including transfers, using the same measurement as Rail rush. Ride time excludes inventory and pause time. `Received` counts actual hull loss. `ScrapFound` and `MineralsFound` include pickups later lost on death.

`Tricks` records flips and grabs by numbered slot and item. The first item used on a key keeps the numeric entry, such as `1`. A replacement gets `1:<instance ID>`. Re-equipping the first item resumes its original counters. Each entry has `Key`, `InstanceId`, name, level, minimum execution seconds, socket IDs by trigger, attempts and completions. `Holds` counts established grips, including taps and interrupted grips. `HoldSeconds` sums actual grip time across attempts, excluding reach and release. `DuringAttacks` counts offensive casts from the During socket, including misses. For contact attacks it counts each new enemy touched per trick. Completing a trick does not guarantee an attack hit or a safe landing.

Average DPS divides credited damage by ride time, including travel. `Damage` groups hits by ability across bindings. Wells, pools, corrosion, stored discharges, Backdraft explosions and Mirror Coil reflections retain their ability IDs. Board contact uses `strike`. Judgment Mark's bonus counts toward the hit that detonates it. Other hits can appear under `periodic` or `other`.

Compare `RiderPower` at launch with the mission's `Power`. A ride with a Sentinel or guardian also records a `Boss` object:

- `MaxHealth` and `Damage` isolate the target's starting HP and damage by attack. The ride-wide `Damage` includes these hits.
- `EngagedSeconds` counts time alive within the arena while the boss is alive. `AwaySeconds` counts time dead or outside the arena after the first engagement until the fight ends. Neither includes the initial approach or the ride to the gate after victory.
- `Entries` counts each engagement. A rider can leave and re-enter without dying. `RecoverySeconds` is the part of `AwaySeconds` spent dead and getting back into the fight after a death.
- `Boss.Deaths` and `Boss.HullLost` count deaths and hull loss from any source between the first engagement and the boss's defeat. `Ride.Deaths` covers the whole ride.

### First guardian comparison

```sh
godot --headless --fixed-fps 60 --quit-after 16000 --script res://tools/KeeperSmoke.gd -- --mission-smoke --campaign --ride-log --survey-seed=731
```

Run again with `--starter` appended. Require `KEEPER SMOKE PASSED` on each run. Both pilots use Kickflip and Nose grab. The test settles the first 20 areas by script with 45 carried scrap and 30 collected minerals per clear, then launches the signal through the Bridge. These test allowances fund a fixed reference build independently of typical player income. The default pilot buys hull 5, core 1, reactor 4 and armor 4. The starter pilot skips those purchases. Both ride the full guardian route with normal damage and the same input rules as [FirstFlightSmoke](#first-hour-playtest). See the [checkpoint comparison](SIMULATION.md#scrap-keeper).

**Press visibility:** In a windowed run with the default pilot (162 Power), count frames from the first rendered mission frame. On frame 5331 the press took Ren from 70 hull to 58. On frame 5335, look just left of the gauge for the tilted board. Across frames 5322–5358, the projected rider and guardian positions and hull values matched `8fd6b65` with both normal and reduced flashes.

To ride all six guardian missions, use `--quit-after 96000` and append `--all-guardians` to the default command. The test pays for travel, settles each sector's ordinary areas by script with 30 collected minerals per approach and the allowances above for the final stage, buys upgrades and reloads the save before following each signal. Reactor and armor reach levels 4, 6, 8, 9, 10 and 11 respectively. The pilot keeps the two introductory attacks throughout and leaves the Ultimate unused.

To [compare earned flips](SIMULATION.md#earned-flips), repeat the same survey with `--compare-flips` and then `--ranged-flips`. For six sectors, allow `--quit-after 180000`. The test fixture ranks earned spares by their Power change on key 3. The second run considers only ranged flips. If the top flip raises Power, the pilot finds it in the bag, equips it on key 3, uses it in the arena and still follows with Nose grab. The pilot restores the original bindings from a preset before the next survey so that equipment cannot change future Power bands. Check `Seed`, `DestinationSeed`, `Power` and `Boss.MaxHealth` across the three runs.

For an [input comparison](SIMULATION.md#guardian-inputs), use one of these options per run, again restoring the original bindings between sectors:

- `--close-flips` takes the same flip as `--compare-flips`. The pilot steers toward the guardian while charging and starts the trick later in the ascent.
- `--tap-grabs` and `--hold-grabs` both select the highest positive Power gain among grabs with an offensive During socket. Tap releases key 3 early and plays the minimum grip. Hold keeps it down into descent. Both queue Nose grab on key 2. Compare the name, level, duration and sockets on key 3 as well as rider Power. If there is no upgrade, both use the baseline combo.

### Reproduce a mission

```sh
godot --path . --script res://tools/Replay.gd -- --mission-smoke --campaign --last --ride-debug
godot --path . --script res://tools/Replay.gd -- --mission-smoke --campaign --seed=731 --ride-debug
```

`--last` restores the logged launch, including destination, loadout and campaign state. Add `--seed=42` to change its run seed. A seed alone uses a fixed test planet and starter equipment. Replay regenerates the route and initial encounter layout; player actions, combat randomness and loot may vary. Replay, benchmarks and smoke checks share a disposable save. Run them separately. Logs from these runs use `smoke-launch.json` and `smoke-rides.jsonl`.

To repeat a sequence of discoveries and rides, use `--mission-smoke --campaign --survey-seed=736` in a debug build. Start a fresh campaign and repeat the same probe and launch choices in order. The sequence starts over when the game starts. Pickup amounts and combat can still vary. The option has no effect on normal saves or release builds.

### Windowed performance benchmark

```sh
godot --path . --windowed --fixed-fps 60 --script res://tools/RideBenchmark.gd -- --mission-smoke --campaign
```

Require `RIDE BENCHMARK PASSED`. Compare `user://ride-benchmark.json` across repeated runs on the same hardware. Each scenario warms up for 60 ticks and samples 240 real frame intervals with fixed simulation steps, VSync off, 1280×720, 100% render scale and 4× MSAA. Check the maximum frame time and the count over the 16.67 ms budget alongside the percentiles. `slow_frames` lists the zero-based sample indices. `slow_frame_jit_ms` gives the time .NET spent compiling methods on the game thread during each of those frames, in the same order. Combat also reports the peak interval in each of the first two 100-tick cycles, with identical jump and flip inputs.

The inventory test adds 500 tricks to the starter kit. For both opening and reopening, it measures synchronous input handling, total delay until the next process frame and .NET compilation within that interval. It also measures 12 page turns with a free trick slot, then opens **Changes** for the last selected spare. The default **Details** view defers building the comparison tables until requested. Headless output is separate and excludes rendering costs.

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

Median scene load was 899 ms and median inventory opening time was 86 ms. Combat p99 ranged from 10.14 to 11.47 ms.

The next comparison starts with the parallax, grind surface and robot updates. Each cell shows **before → after** adding the more varied vegetation, rocks, building details and rail fittings. Both versions used three windowed runs on the same RTX 4070 with the seed and settings above. Frame times are medians across runs in milliseconds. Draw calls and node counts are peaks across runs.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.54 → 1.62 | 2.17 → 2.43 | 3.96 → 4.06 | 319 → 324 | 2,734 → 2,845 |
| Downhill | 1.37 → 1.52 | 1.63 → 1.88 | 2.03 → 2.30 | 246 → 256 | 2,594 → 2,709 |
| Combat with 20 added raiders | 3.08 → 3.30 | 4.60 → 5.12 | 8.81 → 9.12 | 385 → 394 | 3,204 → 3,319 |
| Inventory with 500 added items | 1.29 → 1.33 | 1.70 → 1.75 | 1.86 → 2.05 | 708 → 710 | 3,402 → 3,517 |

Median scene load rose from 912 to 918 ms and median inventory opening time from 83 to 85 ms. Combat p99 ranged from 8.42 to 10.09 ms after the vegetation update. Inventory p99 was 1.81 and 2.05 ms in two runs and 8.68 ms in the third.

The rider, enemy, salvage and wildlife updates added four surface textures and more moving parts. Three more windowed runs used the same RTX 4070, settings and seed. The rider finished each scenario within 0.01 px of the previous runs. Times are in milliseconds; draw calls and nodes are peaks.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.71 | 2.70 | 4.28 | 321 | 2,841 |
| Downhill | 1.51 | 1.87 | 2.20 | 256 | 2,711 |
| Combat with 20 added raiders | 3.54 | 5.28 | 9.64 | 397 | 3,321 |
| Inventory with 500 added items | 1.36 | 1.86 | 2.09 | 706 | 3,519 |

Compared with the vegetation update, median frame time increased by 0.09 ms on the ride and 0.25 ms in combat. Combat p99 ranged from 9.37 to 9.76 ms. Median scene load rose from 918 to 946 ms. Inventory still took about 85 ms to open.

**Tricks and combat effects.** Six windowed runs used the same RTX 4070, settings and seed. Each time below is the median of the six runs' corresponding percentiles, in milliseconds. Draw calls and nodes are peaks. All four end positions stayed within 0.01 px of the previous build.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.74 | 2.41 | 4.31 | 325 | 2,860 |
| Downhill | 1.51 | 1.80 | 2.30 | 256 | 2,720 |
| Combat with 20 added raiders | 3.32 | 4.78 | 9.29 | 394 | 3,330 |
| Inventory with 500 added items | 1.38 | 1.68 | 1.88 | 710 | 3,536 |

Median scene load was 943 ms and inventory took 86 ms to open. Combat p99 ranged from 8.96 to 9.80 ms. The first three runs included a downhill p99 of 3.38 ms and an inventory p99 of 11.02 ms. The repeat set measured 2.25–2.30 ms and 1.74–2.06 ms respectively.

**Textured trails, impacts and smoke.** Six more runs used the same RTX 4070, 1280×720 settings and seed. The table gives the median of each percentile in milliseconds and the peak draw and node counts. All four end positions matched the preceding six runs within 0.01 px.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.73 | 3.14 | 4.41 | 326 | 2,869 |
| Downhill | 1.53 | 1.97 | 2.39 | 257 | 2,721 |
| Combat with 20 added raiders | 3.38 | 4.82 | 9.09 | 397 | 3,331 |
| Inventory with 500 added items | 1.38 | 1.73 | 1.92 | 707 | 3,537 |

Median combat frame time rose by 0.06 ms and peak combat draws rose by three. Ride p95 rose from 2.41 to 3.14 ms and varied from 2.41 to 3.96 ms across the six runs. Median scene load rose from 943 to 985 ms. Inventory took 85 ms to open.

**Local lighting, shadows, animation and armor damage.** Six windowed runs on the same RTX 4070 used seed 731 and the 1280×720 settings above. Times are medians across runs in milliseconds. Draw calls and nodes are peaks. All four end positions matched the preceding six runs within 0.01 px.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.66 | 2.36 | 4.34 | 305 | 2,867 |
| Downhill | 1.49 | 1.79 | 2.20 | 263 | 2,727 |
| Combat with 20 added raiders | 3.32 | 4.92 | 9.27 | 341 | 3,337 |
| Inventory with 500 added items | 1.38 | 1.83 | 2.04 | 644 | 3,543 |

Ride p95 ranged from 2.27 to 3.04 ms. Combat p99 rose from 9.09 to 9.27 ms while peak combat draws fell from 397 to 341. Median scene load was 970 ms and inventory took 87 ms to open.

**Board travel, enemy movement and defensive hits.** Six windowed runs on the same RTX 4070 used seed 731 and the same 1280×720 settings. These runs used the gameplay changes with the menus from `caef26e` to keep the UI consistent with the previous comparison. All four end positions matched within 0.01 px.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.76 | 3.00 | 4.93 | 305 | 2,867 |
| Downhill | 1.58 | 2.33 | 2.86 | 264 | 2,733 |
| Combat with 20 added raiders | 3.62 | 5.33 | 10.21 | 299 | 3,401 |
| Inventory with 500 added items | 1.50 | 2.25 | 2.71 | 607 | 3,609 |

Median combat frame time rose by 0.30 ms over the previous build. Combat p99 ranged from 9.40 to 12.01 ms. One ride run reached 29.83 ms at p99, above the 16.67 ms budget for 60 fps. The other five measured 3.99–6.96 ms. Median scene load was 1,076 ms and inventory took 92 ms to open.

**Checkpoint beam and articulated models.** Each cell compares `7c2ee56` → the updated models with the same Overdrive HUD. After one warmup run per build, six pairs alternated which build ran first on the RTX 4070 at 1280×720, seed 731. Times are medians of the six runs’ percentiles in milliseconds. Draw calls and nodes are peaks. The rider’s final positions matched within 0.01 px in all four scenarios.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 4.29 → 3.84 | 7.78 → 8.62 | 11.93 → 10.92 | 319 → 328 | 2,871 → 2,853 |
| Downhill | 4.63 → 3.39 | 8.25 → 7.25 | 11.06 → 11.74 | 277 → 283 | 2,731 → 2,713 |
| Combat with 20 added raiders | 7.98 → 6.66 | 12.89 → 12.04 | 18.82 → 16.83 | 316 → 326 | 3,399 → 3,321 |
| Inventory with 500 added items | 4.08 → 3.17 | 8.19 → 5.60 | 11.88 → 6.65 | 689 → 699 | 3,607 → 3,535 |

Combat p99 exceeded 16.67 ms in five of six baseline runs and three of six runs with the updated models. The latter ranged from 13.02 to 19.99 ms. Timing varied widely: in separate sets of three runs, median combat time rose from 4.01 to 4.88 ms. The measurements do not establish a consistent speedup. Grouping raider armor by joint reduced the number of nodes while the new moving parts added draw calls. Use `DownhillSmoke.gd` to check the beam itself; the benchmark follows the normal route with its original beacon placement.

**Landing charts and mission events.** Three windowed runs on the RTX 4070 used Godot 4.6.3 .NET, seed 731 and the same 1280×720 settings. Times are the medians of each run’s percentiles in milliseconds. Draw calls and nodes are peaks.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.76 | 2.58 | 4.26 | 328 | 3,334 |
| Downhill | 1.57 | 1.90 | 2.26 | 280 | 3,194 |
| Combat with 20 added raiders | 3.26 | 4.88 | 9.80 | 326 | 3,802 |
| Inventory with 500 added items | 1.48 | 1.80 | 2.03 | 699 | 4,016 |

Median scene load was 1,024 ms and inventory opened in 92 ms. Combat p99 ranged from 9.50 to 10.64 ms. A single run before the discovery changes measured 973 ms, 92 ms and 11.36 ms respectively. Mission-specific event selection changed the generated course: the downhill sample ended 45 px earlier than in that run, and the peak ride node count rose from 2,791 to 3,334. All three new runs agreed on end positions. Use these measurements as a new baseline; a direct speed comparison needs matching routes and repeated runs of both builds.

**Scenery, props and backgrounds.** Each cell compares the environment from `91fd634` with the [updated scenery](art/WorldComparison.jpg). Both builds used the same gameplay, audio and UI code. After one warmup per build, four pairs alternated which build ran first on the RTX 4070 at 1280×720 with 4× MSAA and seed 731. Times are medians of the four runs’ percentiles in milliseconds. Draw calls and nodes are peaks. All four scenarios ended at identical rider positions in both builds.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.87 → 1.89 | 2.88 → 3.05 | 5.43 → 5.28 | 348 → 346 | 3,399 → 3,400 |
| Downhill | 1.74 → 1.69 | 2.48 → 2.28 | 3.18 → 2.87 | 300 → 300 | 3,279 → 3,280 |
| Combat with 20 added raiders | 4.52 → 3.72 | 6.70 → 5.57 | 12.34 → 12.26 | 346 → 344 | 4,009 → 4,010 |
| Inventory with 500 added items | 1.83 → 1.67 | 2.44 → 2.44 | 3.00 → 2.82 | 714 → 713 | 4,212 → 4,213 |

Median scene load went from 1,219 to 1,204 ms. Ride p95 rose by 0.17 ms. Combat medians varied from 3.75 to 5.58 ms on the baseline and 3.63 to 3.89 ms with the new scenery. The ranges overlap, so these runs do not establish a consistent speedup. The [eight new finishes](ENVIRONMENT_INVENTORY.md#surface-textures) add about 5.3 MiB across the pigment and relief arrays.

**[Regional wildlife](art/WildlifeRide.jpg).** Three windowed runs used seed 731 on the RTX 4070 at 1280×720 with 4× MSAA. Frame times are medians of each run’s percentiles in milliseconds. Draw calls and nodes are peaks.

| Scenario | Median | p95 | p99 | Draw calls | Nodes |
|---|---:|---:|---:|---:|---:|
| Ride | 1.89 | 2.84 | 6.33 | 372 | 3,559 |
| Downhill | 1.64 | 2.39 | 2.79 | 307 | 3,448 |
| Combat with 20 added raiders | 3.83 | 5.67 | 11.65 | 365 | 4,178 |
| Inventory with 500 added items | 1.83 | 2.76 | 3.01 | 759 | 4,382 |

The rider finished all four scenarios within 0.01 px of the run recorded just before the wildlife expansion. Median scene load was 1,339 ms and inventory took 128 ms to open. The benchmark covers a single route. Use `WildlifeSmoke` to see all 22 pairs.

**Riding mastery and inventory.** Three windowed runs used Godot 4.6.3 .NET, the RTX 4070, seed 731 and the same 1280×720 settings. Times below are in milliseconds. Each percentile is the median of the three runs. The maximum is the worst individual frame. The last column counts frames over 16.67 ms out of 240 in each run. The rider finished at the same position across all three runs of each scenario.

| Scenario | Median | p95 | p99 | Maximum | Over budget by run |
|---|---:|---:|---:|---:|---:|
| Ride | 2.05 | 3.48 | 6.65 | 14.17 | 0 / 0 / 0 |
| Downhill | 1.76 | 3.27 | 4.77 | 31.96 | 1 / 2 / 1 |
| Combat with 20 added raiders | 4.72 | 7.75 | 13.11 | 18.17 | 1 / 2 / 0 |
| Inventory open with 500 added items | 2.34 | 3.67 | 4.13 | 5.47 | 0 / 0 / 0 |

Median scene load was 1.41 seconds. Opening Inventory for the first time took **215 / 144 / 141 ms**, including **58 / 55 / 55 ms** of .NET compilation on the game thread. Reopening took **33 / 37 / 34 ms**, with less than 0.5 ms of compilation each time. The median of the three page-turn medians was **10.4 ms**. The slowest turn reached 28.0 ms. Opening **Changes** for the first time took 15.9–17.1 ms.

The first combat cycle peaked at 16.3–18.2 ms, the second at 8.2–11.3 ms. All three over-budget combat frames occurred on samples 35 or 65 during the first attack cycle. The game thread spent 10.0–11.8 ms compiling methods in each. All four slow downhill frames recorded zero compilation time. The first inventory opening and occasional frame spikes remain visible costs. Repeat on lower-end hardware and in an exported build before drawing conclusions about release performance.

**[3D art pass](art/ArtReview.jpg).** Three runs at 1280×720 on the RTX 4070 with 4× MSAA and seed 731 reached the same end positions. Median p95 frame times were 3.18 ms riding, 2.53 ms downhill, 5.83 ms against 20 added raiders and 2.53 ms with 500 added items. All 1,440 riding and downhill frames stayed below 16.67 ms. One combat frame reached 16.93 ms. Each inventory run had one slow frame (19.37–30.32 ms), and the first open took 117–123 ms. We recorded the earlier build for visual comparison only, so these timings cannot establish a change in performance.

**[Orbital arrival, minerals and board](art/LandingReview.jpg).** We compared the two sets of artwork on matching gameplay code in Godot 4.6.3 .NET. Each test ran once to warm up each build, then twice per build, reversing the order for the second pair. The RTX 4070 already showed 71–99% utilization before the measured launches. This limits timing comparisons, including comparisons with earlier runs. Both versions used seed 731 and 4× MSAA and finished at the same rider positions.

| Scenario | Earlier art, p95 ms | Updated art, p95 ms | Peak draw calls, earlier → updated |
|---|---:|---:|---:|
| First 1.9 seconds at 1080p | 16.09 / 16.92 | 15.72 / 15.03 | 355 → 347 |
| Ride at 720p | 7.74 / 7.80 | 7.76 / 7.19 | 456 → 456 |
| Downhill at 720p | 7.07 / 7.51 | 7.71 / 7.22 | 366 → 366 |
| Combat with 20 added raiders at 720p | 13.82 / 13.52 | 12.62 / 13.31 | 418 → 418 |
| Inventory with 500 added items at 720p | 7.99 / 7.81 | 7.87 / 7.45 | 706 → 706 |

The [landing comparison](art/ArrivalComparison.webp) uses a fixed simulation step. For timing, we repeated the same inputs without recording, held right from tick 30 and measured 114 intervals between draws after the first mission frame. **The first interval still took 120–123 ms**, compared with 125–127 ms for the shuttle. Both spent about 26 ms of it compiling .NET methods on the game thread. Of the remaining 226 intervals, seven exceeded 16.67 ms with the beam and eight with the shuttle. With the updated art, the first inventory open took 169–179 ms.

**[Orbital extraction, lamps and cable cars](art/ExtractionReview.jpg).** Two windowed runs per test used Godot 4.6.3 .NET, seed 731, 4× MSAA and the RTX 4070. GPU utilization was already 83–97% before launch. The following measurements show where frames exceeded the 16.67 ms budget. Background load limits comparisons with earlier runs.

For the 1080p exit test, we placed Ren 234 px before the first campaign gate, held right and timed 90 intervals between draws starting with the crossing. The measurements include mission settlement and saving. We took no screenshots during either transfer test.

| 1080p transfer | First interval, ms | p95, ms | Intervals over budget after the first | Peak draws |
|---|---:|---:|---:|---:|
| Landing, same inputs as above | 142.49 / 139.30 | 16.87 / 14.05 | 8 of 226 | 347 |
| Extraction | 36.56 / 36.92 | 9.55 / 9.70 | 0 of 178 | 281 |

The first interval of each transfer still hitches. The game thread spent 28 ms compiling .NET methods on landing and 14–15 ms at the gate. During a separate 60 Hz check, the [beam played backwards](art/OrbitalTransfer.webp) on all 80 sampled ticks shared by the two transfers. The temporary light came on at the same 61 points in both directions.

At 720p, both ride benchmarks finished within 0.01 px of the earlier run in every scenario. Peak draw calls changed from 456 to 455 riding and held at 366 downhill, 418 in combat and 706 in Inventory. Across the two runs, 3 of 480 riding frames, 0 downhill, 8 in combat and 2 in Inventory exceeded 16.67 ms.

**[Ren, gear and passing ships](art/EquipmentReview.jpg).** One baseline run and three runs with the updated art used Godot 4.6.3 .NET, the RTX 4070, 1280×720, 4× MSAA and seed 731. All four runs matched the rider’s end positions and peak draw counts. GPU use was already 32–38% before the final three launches. With a single baseline and varying background load, the timings cannot establish a speedup.

| Scenario | Baseline p95, ms | Updated median p95, ms | Updated frames over 16.67 ms | Peak draws |
|---|---:|---:|---:|---:|
| Ride | 7.25 | 6.38 | 3 of 720 | 455 |
| Downhill | 6.36 | 4.97 | 0 of 720 | 366 |
| Combat with 20 added raiders | 12.08 | 8.59 | 1 of 720 | 418 |
| Inventory with 500 added items | 7.05 | 6.48 | 3 of 720 | 706 |

The longest sampled frame took 26.08 ms during the ride. Opening Inventory for the first time took 126–134 ms, including 53–56 ms of .NET compilation on the game thread. Reopening took 30–32 ms. These measurements cover the inventory grid. Use `ArcadeSmoke` to check the separate [3D inspection view](art/EquipmentReview.jpg) and its manual rotation controls.

### Guardians and Bridge trophies at 1080p

```sh
godot --windowed --fixed-fps 60 --quit-after 5000 --script res://tools/GuardianBenchmark.gd -- --mission-smoke --campaign --survey-seed=731 --1080p
```

This test uses the [guardian ride fixture](#first-guardian-comparison) to settle ordinary areas and equip Ren. It then places the invulnerable rider in each arena and applies damage by script. Each 360-frame sample starts at armor release and includes the first marked strike. The Crown enters its third phase at tick 48. The final sample shows all six [trophies](art/GuardianModels.jpg) together on the Bridge. Loading, saving and the final hit happen outside the samples.

Look for seven `SAMPLE` lines and `GUARDIAN BENCHMARK PASSED`. Each line reports real frame intervals in milliseconds, the count over 16.67 ms (`slow`), peak draw calls and peak rendered primitives for the whole scene. Use the [separate recording run](ENVIRONMENT_INVENTORY.md#guardian-captures) for images.

We ran the [earlier and updated models](art/GuardianReview.jpg) twice each in Godot 4.6.3 .NET on an RTX 4070, at 1920×1080 with 4× MSAA, full render scale and VSync off. The two updated runs fell between the two baseline runs. GPU use before launch varied from 14% to 36%. Each p95 column lists both runs in milliseconds. Counts cover 720 frames per scene and build.

| Scene | Baseline p95 | Updated p95 | Frames over 16.67 ms, before → after | Peak draws, before → after |
|---|---:|---:|---:|---:|
| Scrap Keeper | 8.32 / 8.12 | 9.00 / 9.02 | 6 → 6 | 441 → 437 |
| Glass Fang | 7.69 / 7.99 | 7.84 / 8.06 | 0 → 0 | 485 → 484 |
| Spore Engine | 7.67 / 7.43 | 7.54 / 9.31 | 3 → 5 | 488 → 486 |
| Sun Eater | 7.70 / 7.68 | 7.94 / 7.84 | 0 → 0 | 491 → 484 |
| The Hollow | 7.41 / 7.27 | 8.02 / 7.92 | 0 → 0 | 458 → 456 |
| Crown of Rust | 7.45 / 7.28 | 7.31 / 7.52 | 0 → 0 | 454 → 455 |
| Bridge, all six trophies | 6.15 / 6.32 | 6.62 / 6.62 | 1 → 2 | 646 → 535 |

The two builds exceeded the frame budget on 9 and 11 of 4,320 arena frames respectively. The longest updated frame took 31.89 ms in the Keeper fight. The Bridge drew fewer primitives at its peak (761,275 → 583,015), but its p95 rose slightly. Background load varied enough that small timing differences need more runs to interpret.

In the separate [720p ride benchmark](#windowed-performance-benchmark), all three updated runs matched the baseline rider positions within 0.01 px. Peak draws held at 455 riding, 366 downhill, 418 in combat and 706 in Inventory. Of 720 frames per scenario, one ride frame and three Inventory frames exceeded 16.67 ms. The first Inventory opening still took 125–129 ms, including 54–56 ms of .NET compilation on the game thread. Reopening took 31–33 ms.

### Crew deck at 1080p

```sh
godot --windowed --fixed-fps 60 --quit-after 5000 --script res://tools/DeckStudy.gd -- --mission-smoke --survey-seed=731 --1080p --timings
```

This run uses the full-kit test save and the normal riding camera. It moves Ren to each stop, lets the camera settle for 60 ticks and measures 240 consecutive frame intervals. Look for five `SAMPLE` lines and `DECK STUDY PASSED`. `p95` and `max` are in milliseconds. `slow` counts intervals over 16.67 ms. Draw calls and rendered primitives are peaks for the whole scene. Capture the [stills and animation](ENVIRONMENT_INVENTORY.md#crew-deck-captures) separately. The [guardian benchmark](#guardians-and-bridge-trophies-at-1080p) supplies a separate 360-frame sample with all six trophies on display.

We compared the [two versions of the deck](art/DeckReview.jpg) in Godot 4.6.3 .NET on an RTX 4070, with Forward Plus, full render scale, 4× MSAA and VSync off. Both builds used the same game logic and tests. The two updated runs fell between the two baseline runs. The last row comes from one guardian run per build.

| Stop | Earlier p95 (ms) | Updated p95 (ms) | Peak draws, before → after | Peak primitives, before → after |
|---|---:|---:|---:|---:|
| Foundry | 6.04 / 6.53 | 6.44 / 6.22 | 350 → 333 | 290,757 → 298,289 |
| Augments | 5.56 / 5.55 | 5.71 / 5.54 | 377 → 360 | 321,499 → 322,703 |
| Bridge | 4.97 / 5.42 | 5.25 / 5.41 | 399 → 382 | 345,819 → 339,857 |
| Systems | 4.63 / 5.05 | 4.81 / 4.56 | 388 → 370 | 337,165 → 324,593 |
| Hangar | 4.36 / 4.24 | 4.14 / 4.34 | 347 → 333 | 303,357 → 294,069 |
| Bridge, all six trophies | 6.77 | 5.80 | 535 → 517 | 583,015 → 577,053 |

All 2,400 station frames and 360 trophy frames per build stayed below 16.67 ms. The longest updated deck frame took 16.48 ms at the Bridge. Batching the floor and fittings helped cut peak draw calls at every stop. The Foundry and Augments gained geometry. GPU use before launch ranged from 31% to 97%, so these measurements leave the effect on frame time uncertain. They cover settled views on one machine. Station travel, loading and combat need separate measurements.

### Crowded combat at 1080p

```sh
godot --path . --windowed --fixed-fps 60 --script res://tools/EffectBenchmark.gd -- --mission-smoke --1080p --survey-seed=731
```

The ride benchmark repeats a starter flip against raiders. This separate [staged volley](art/EffectVolley.jpg) holds Ren and six targets in place on an industrial deck. Every 15 ticks it launches five types of hostile round and, eight ticks later, hits the targets with all six minerals. Three blasts go off every 18 ticks. The camera, projectiles, debris, lights and smoke update in the live mission. Each of three passes warms up for 60 ticks and samples 240 real frame intervals. Run it separately from other tests and require `EFFECT BENCHMARK PASSED` with no engine or script errors.

On the same RTX 4070 at 1920×1080, 100% render scale and 4× MSAA, the original textured effects measured 7.79–8.70 ms median, 9.51–12.05 ms p95 and 10.93–13.11 ms p99 over three passes, with a peak of 367 draw calls.

With the new lighting, shadows and armor damage, two runs gave the following frame times. Each cell lists the three passes in order, in milliseconds.

| Run | Median | p95 | p99 | Peak draw calls |
|---|---|---|---|---:|
| First | 4.65 / 5.12 / 5.29 | 6.05 / 11.15 / 8.10 | 6.73 / 22.35 / 14.74 | 311 |
| Repeat | 5.01 / 5.41 / 4.95 | 6.50 / 6.97 / 7.14 | 7.04 / 7.94 / 8.80 | 311 |

The second pass exceeded the 16.67 ms frame budget for 60 fps at p99. This did not recur in the repeat run. All six passes peaked at 23 hostile rounds, ended with all 96 smoke plumes in use and cleared every round, impact and plume within 156 ticks after firing stopped. The first pass saves `user://smoke-effect-volley.png`. Run `combat_gallery()` after the [other combat captures](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance) to refresh the image.

**After the [rider and environment changes](art/VisualComparison.jpg):** The benchmark waits for the landing effect to finish and checks that the camera has returned to its normal 400 px view. Two runs on the RTX 4070 at 1080p with 4× MSAA gave six passes with medians of 5.69–8.30 ms, p95 of 8.27–11.66 ms and p99 of 9.82–13.64 ms. Peak draw calls reached 396. All six passes reached 23 rounds and 96 plumes and passed the cleanup checks. This sample covers the stationary volley after arrival. It excludes the landing sequence and guardian fights.

With the movement and defensive hit changes and the HUD from `caef26e`, six passes measured 5.23–5.83 ms median, 7.12–8.16 ms p95 and 8.88–12.72 ms p99. Draw calls peaked at 317. Three further passes with the Overdrive HUD measured 6.33–8.48 ms median, 9.10–11.09 ms p95 and 9.98–12.69 ms p99, with 361 peak draws. The same 23-round peak, 96-plume limit and cleanup checks held. This fixture uses God Mode and measures the crowded scene. `DefenseSmoke.gd` separately checks shield hits during a grab and a grind.

**Arcade update.** Two 1080p runs on the RTX 4070 with 4× MSAA measured 4.01–5.13 ms median and 5.39–8.22 ms p95. The six p99 values were 6.90, 5.77, **18.40**, 9.80, 8.08 and 9.82 ms. One pass exceeded the 16.67 ms budget at p99. Draw calls peaked at 396. All six passes reached 23 hostile rounds and 96 plumes and cleared every effect. The targets survive the volley; the test excludes finishing slow motion.

**3D art pass.** Two runs of the [staged volley](art/EffectVolley.jpg) on the RTX 4070 at 1080p with 4× MSAA gave six passes with p95 frame times of 5.65–7.21 ms and p99 of 6.70–9.08 ms. Draw calls peaked at 480. All six passes reached 23 rounds and 96 plumes and passed the cleanup checks.

**Mineral and board comparison.** In the two alternating pairs above, the six passes with the earlier art measured 10.76–16.16 ms at p95 and 11.99–21.90 ms at p99. The six with the new art measured 10.74–11.90 ms and 11.60–13.08 ms respectively. Both peaked at 480 draw calls, 23 rounds and 96 plumes. All passes cleared the effects. The varying background GPU load makes the timing difference inconclusive.

**[Projectile trails, mineral impacts and smoke](art/EffectReview.jpg).** We ran the volley in Godot 4.6.3 .NET on the RTX 4070 at 1920×1080 with 4× MSAA and seed 731. Each row reports one run, using the median of the three passes’ corresponding percentiles. Every pass reached 23 rounds and 96 plumes and cleared all rounds, plumes and impact geometry within 156 ticks.

| Build | p50 (ms) | p95 (ms) | p99 (ms) | Peak draw calls |
|---|---:|---:|---:|---:|
| `b35c11a` | 4.603 | 6.325 | 7.739 | 477 |
| [Updated effects](art/EffectReview.webp) | 4.175 | 6.052 | 6.794 | 461 |
| [Effects, rider reactions and revised HUD](art/RailReadouts.jpg) | 7.762 | 10.599 | 11.989 | 461 |

The final run took longer than the earlier two. Its individual p99 values were 11.989, 10.929 and 12.029 ms, all below the 16.67 ms target for 60 fps.

We also ran two comparisons back to back, reversing build order for the second pair. These preceded the final change to refresh the active trick multiplier. Across six passes per build, p99 ranged from 9.214 to 15.285 ms on `b35c11a` and from 10.281 to 16.839 ms with the revised HUD. One updated pass exceeded the target. GPU use before each launch varied from 4% to 78%, so these timings cannot isolate the cost of the changes. Peak draw calls fell from 477 to 461 in both pairs. Simultaneous Ultimates and tricks, lower-end hardware and resolutions above 1080p still need separate performance checks.

## Verification and remaining playtests

`pwsh -File tools/RunTests.ps1` builds, imports missing assets and runs the logic tests, sequential smoke checks and seeded simulation. Use `-Import` to refresh existing imports. Use `-Clean` in a Git working tree to build and import a temporary copy with tracked and new non-ignored project files. It excludes local Godot caches, ignored source assets and previous .NET outputs. The temporary project uses a separate Godot data folder, `Rust Grind Galaxy Clean Tests`, for its test slots, settings and recordings. Tests within each suite share these files. Run only one suite at a time.

Use the [windowed audio tests](SFX_PLAN.md#recording-the-game-mix) to check listening presets, radio, opening, first ride, inventory and the Keeper warning. `AcousticsSmoke` checks the original ten biome profiles, a border in both directions, ground and air sources, handoffs, terrain, Doppler and pause. Its recording mode also measures left/right separation. `FieldAudioSmoke` checks landings, fast travel, rail joints, near misses, enemy reactions, six guardian introductions and stationary sound sources in the same gallery.

Run [RadioSmoke](MUSIC_PLAN.md#grind-radio) in a window with the local playlist, then in a copy without it using `--no-radio`. Use `--longplay` for the full Side Roads and Night Service shuffle. It checks playback, pause controls, mode changes, every song through the shuffle boundary, the ship and a second launch. Windowed Tutorial and Route checks exercise the trick lead and combat tempo with the adaptive score selected; with the playlist they check that the recordings keep their pitch and the synth layers stay silent.

`MixSmoke` checks the 18 offensive sockets, shell materials, armor wear, criticals, board feedback, ship and passage acoustics. Add `--long-mix` for 50 encounters across the five presets or `--long-grind` for 40 downhill grinds. Windowed `MotionSmoke` checks a charging drone through pause, retreat and rearming. `SocketSmoke --all-effects` checks the sustained beam, flame and Overclock layers. `SectorSmoke --campaign` covers the guardian sounds and final dock latches. Headless runs skip playback.

`GhostSmoke --campaign` rides both turns, checks the overlap fade, the recorded pack and finger motion through a flip and a left-right reversal, checks the winner after delaying P2 and compares the save before and after. Add `--gear` to equip the staged Azure visor, Verdant hull and Umbra board before racing. The test compares the ghost’s board mesh with P1’s and checks the hologram material on all four types of fitting. For the [gallery](art/GhostRace.jpg), run `GhostSmoke.gd` in a window at `--fixed-fps 60` with `-- --mission-smoke --campaign --gear --1080p`, then `python -B -c "from tools.CharacterGallery import ghost_gallery; ghost_gallery()"`.

To refresh the [ride details](art/RideDetails.jpg), [rail HUD](art/RailReadouts.jpg) and [entrances](art/Reveals.webp), run `DiscoverySmoke.gd` and `SectorSmoke.gd` sequentially with `--windowed --fixed-fps 60` and `-- --mission-smoke --campaign --reveals --survey-seed=731 --1080p`. Run `RidingSmoke.gd`, `DefenseSmoke.gd`, `WeatherSmoke.gd` and `BiomeTrailSmoke.gd` with the same flags except `--campaign --reveals`. These use staged encounters and equipment. Run `python -B -c "from tools.CharacterGallery import ride_detail_gallery, reveal_gallery; ride_detail_gallery(); reveal_gallery()"`. The rail test compares the same paused frame with damage numbers on and off. The snow test hides the effects mesh for a second render after the powder settles.

`MenuSmoke` advances the shots and skips to the ship. Windowed runs check the framing of the mining ship, Iron Vow warship and Storm Carrier during the raid. `PrologueSmoke` rides from Shaft Nine through the loading yard, checks the transfer and launches the first free probe. It deliberately blocks one write to `mission-smoke.json.tmp` at `FinishPrologue()`. Expect one save warning there, a successful retry and `PROLOGUE SMOKE PASSED`.

`CampaignSmoke` checks the first extraction rewards, Power filter, contract milestones, prestige archive, ship and station labels and matching Bridge and Hangar planet surfaces. For a separate controller check, add `--survey-seed=731 --compare-reward` after `--mission-smoke --campaign`. It selects the highest Power gain on the first receipt, opens the suggested slot, verifies the save is unchanged and stops with `CAMPAIGN COMPARISON PASSED`. `FirstFlightSmoke` on 736 opens the second haul’s Gorilla card, equips it and checks the warning about losing the final ranged attack.

`MenuSmoke.gd -- --mission-smoke --menu-preview` cycles all four designs and checks button bounds, return focus, settings tabs, pending edits, quick Apply, arrow choices, mouse list cancellation and remapped inventory and stats shortcuts. It uses mouse, keyboard and simulated controller input. Windowed comparisons use 960×540. Add `--1080p` and run `python -B -c "from tools.CharacterGallery import menu_gallery; menu_gallery()"` to refresh the [menu previews](#menu-design-previews-debug-only).

To refresh the [Overdrive gallery](art/Overdrive.jpg), run `MenuSmoke.gd`, `CampaignSmoke.gd` and `UiSmoke.gd` sequentially with `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p`. Append `--menu-preview` for Menu and `--campaign` for Campaign. Use `--540p` in place of `--1080p` to check the smallest window. Then run `python -B -c "from tools.CharacterGallery import overdrive_gallery; overdrive_gallery()"`. The inventory and rail images use the full-kit test save.

For the current [ride HUD and menus](art/RideFeedback.jpg), [guardian attacks](art/GuardianStrikes.jpg) and [story scenes (ending spoilers)](art/Homecoming.jpg), run `MenuSmoke.gd` at 1080p as above, then `CampaignSmoke.gd`, `MomentumSmoke.gd`, `MineralRailSmoke.gd`, `MasterySmoke.gd` and `SectorSmoke.gd` in sequence with `--windowed --fixed-fps 60` and `-- --mission-smoke --campaign --survey-seed=731 --1080p`. Run `python -B -c "from tools.CharacterGallery import feedback_gallery; feedback_gallery()"`. In the attack gallery, each warning is on the left and the corresponding impact on the right.

For the [orbital map](art/OrbitalMap.jpg) and [probe sequence](art/MissionDiscovery.jpg), run `DiscoverySmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --survey-seed=731 --1080p`, then `python -B -c "from tools.CharacterGallery import discovery_gallery; discovery_gallery()"`. This seed shows an Iron Vow planet with a cleared Extraction, followed by a contested world where the Sun Guild patrols area 04.

For the [Power comparison](art/PowerGain.jpg), run [FirstFlightSmoke](#first-hour-playtest) with seed 736 and then [KeeperSmoke](#first-guardian-comparison) with seed 731 and `--ranged-flips`. For both commands, replace `--headless` with `--windowed` and append `--540p`. Then run `python -B -c "from tools.CharacterGallery import power_gallery; power_gallery()"`.

For [grab timing and Shatter](art/PracticeTricks.jpg), run `PracticeSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --540p`, then `python -B -c "from tools.CharacterGallery import practice_gallery; practice_gallery()"`.

For the [movement](art/Momentum.jpg) and [landing](art/Landings.jpg) galleries, run `MomentumSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --survey-seed=731 --1080p`, then `python -B -c "from tools.CharacterGallery import momentum_gallery; momentum_gallery()"`. The four landing examples use the same Kickflip at 0°, 15°, 25° and 40° of error. See the [wall capture instructions](ENVIRONMENT_INVENTORY.md#rideable-scenery) for both variants of each region.

`SectorSmoke --campaign` checks protected sales, preset reload, controller input, all nine Practice library pages, temporary bindings, save isolation, five Rust Belt probes, 20 first clears, the guardian signal, travel and all six guardian arenas. It checks grounded and airborne extraction, the reversed beam clock, rider and board alignment, approach messages, armor release, the reduced-flash rider outline through photo mode, Reduced Motion, the Crown’s third phase and HUD clearance, attack warnings and finale layout. The test supplies quota items, trick and grind credit and defeats enemies by script. Human playtesting is still needed for route difficulty, attack readability, controller comfort and music mix.

Windowed runs check the Keeper’s pressure needle, earned Bridge medals, both gantries and the full swing of the entrance hoist. They capture warnings and impacts in pairs, plus the Hollow’s dashed guides with motion and flashes reduced. Add `--guardian-motion` in a separate run for the [six armor releases](ENVIRONMENT_INVENTORY.md#guardian-captures) or `--extraction` to record the first exit and the next landing for [playback](ENVIRONMENT_INVENTORY.md#rider-and-track-visuals).

`RidingSmoke` uses standard gravity for repeatable jump timing and camera travel. It checks jump buffering, landing compression and rebound, dust, a moving perfect landing, the **Kickflip + Nose grab ×2** announcement, both edge warnings, camera lead and a descending rail catch. It tests releasing A inside and outside the edge window, pressing A for a trick just after riding off an edge, and restoring full power on the first frame off a rail that ends on the floor. A windowed run checks both wake ribbons through takeoff. It also verifies both gold strokes after an unsocketed flip and saves `smoke-perfect-sweep.png` alongside `smoke-perfect.png` and `smoke-edge-jump.png`. In ride logs, `PerfectLandings` is a subset of `CleanLandings`.

For the inventory and HUD examples, run `UiSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --4k`, then run `python -B -c "from tools.CharacterGallery import console_gallery; console_gallery()"`. The test adds spare modules, a loose submodule and an installer to the isolated full-kit save.

For the [item icon key](art/ItemIcons.png), run Ui, Sector, Gear, Campaign and Synergy sequentially with `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p`. Add `--campaign` to all except Ui. Run `python -B -c "from tools.CharacterGallery import item_icon_gallery; item_icon_gallery()"`. The grid uses a late campaign bag. Heelflip, Corkscrew, Cannonball and Darkslide come from the [Practice library](art/PracticeLibrary.jpg). The bottom row pairs the quality key with the Kiln Plating socket before and after its first Chromatic upgrade.

For the [technique and chip catalog](art/TrickAndChipIcons.png), run `SectorSmoke.gd` and `ShipSmoke.gd` sequentially with `--windowed --fixed-fps 60` and `-- --mission-smoke --540p --icon-guide`. Add `--campaign` to Sector only. Then run `python -B -c "from tools.CharacterGallery import icon_catalog; icon_catalog()"`. This checks for repeated icons within each family and across the Foundry recipes.

`dotnet run --project tools/LogicTests` exercises the shared trick sequence and effect timers without Godot. The runner also invokes `ReplaySmoke` with `--mission-smoke --campaign --ride-debug --ride-log` to compare regenerated layouts, check F3 and verify recorded actions, grip time, delayed damage and one contact per enemy per trick. Release exports exclude the C# smoke fixtures.

Run `pwsh -File tools/RunTests.ps1` for the build, rider logic, sequential Godot checks and 20,000 simulated campaigns. The runner checks success markers and engine errors because a Godot assertion can exit with code zero. `SaveSmoke` checks migration of controls, pre-Arcade saves and four-key loadouts, then intentionally blocks writes to the isolated slot and emits save warnings. `TutorialSmoke` verifies prompts, repeat power, audio resources and first Grab equipment. It compares Ice Lance damage on consecutive jumps using a fresh A press in midair and a keyboard trick queued during the jump charge. Run it windowed to check the blue light, the music lead after a landing and the screenshots.

`ArcadeSmoke.gd` checks grading, all 72 mastery IDs, the 4 m Freestyle boundary, grind progress just below 24 m, a perfect landing, simulated controller input and vibration requests, cosmetics, navigation, rewards and photo controls. It tests retries and ghost splits, compares finish times across physics rates and checks that missing, damaged or incompatible recordings leave the best time intact. It checks starting minerals and itineraries for six consecutive UTC dates. Legendary and Unique finds are staged.

The short checks record inputs and move the rider to the gate. Add `--ride` to drive the opening solo course twice with ordinary controls, first to save a best and then to race against it. `--ride-daily` does the same for the current UTC course. Allow 15,000 frames for the seeded opener. For both courses, allow 54,000 frames to accommodate longer daily rides. The daily course changes independently of `--survey-seed`.

```sh
godot --headless --fixed-fps 60 --quit-after 54000 --script res://tools/ArcadeSmoke.gd -- --mission-smoke --campaign --survey-seed=731 --ride --ride-daily
```

For a repeatable daily sprint, add `--sprint-date=2026-12-28` after `--mission-smoke` in the command above. This option applies only to the debug Arcade test. It prints the course date and itinerary. Regular slots always use UTC.

**Presentation checks, 31 December 2026.** The build and rider logic passed. We ran 24 distinct smoke scripts in Forward+ windows at 960×540 or 1920×1080, plus 30 headless cases. Checks covered all 72 tricks, alignment on slopes, the balance meter during a volley, channel power, shield depletion, terrain reactions, guardian entrances and reduced effects. The [recorded contact sounds](SFX_PLAN.md#contact-feedback) line up with the landing, strike and block in the mixer. Controller tests checked Godot’s vibration requests. The strength and timing still need a physical controller playtest.

**Movement checks, 29 December 2026.** A clean copy built with zero warnings or errors. Rider logic and all 54 sequential Godot checks passed. Of 20,000 simulated campaigns, 19,946 finished. All 54 stalls occurred in the NoDrops scenario. The Balanced median remained 28.9 hours.

At 960×540 in Forward+, the rider linked five jumps, reached full momentum and crossed a rail joint with a live gear swap. Manual slips, grind slips and wall returns preserved momentum and ended the combo on the deck. Releasing grind before a slip left the lower rail clear. A fresh press caught it. Starting a flip too late during the drop still caused a fall. The landing checks covered both sides of every grade boundary, the 20° midpoint and the compression before a Perfect rebound. The menu saved Hold across a restart.

The wall test rode all 44 scenery variants in 22 regions, alternating direction and height. Each allowed an extra jump and kept the scenery behind the rider. Reduced Motion stopped the arrow animation. A separate campaign revisit checked the ordinary deck route and the one-time sky rail payout.

**Staged campaign checks, 28 December 2026.** A clean copy built and imported successfully. Rider logic and all 51 sequential Godot cases passed, including both route modes, rides on both solo courses and a four-stage mission. The campaign fixture reloaded the finale after 346 successful extractions and 126 area or guardian clears. Of [20,000 simulated campaigns](SIMULATION.md#current-forecast), 19,946 finished. The Balanced median was 28.9 hours, including 7.1 hours for results, probes and ship visits. Compare stage transitions, time between useful upgrades and guardian fights with [unaided play](#first-hour-playtest).

Windowed checks at 960×540 and 1920×1080 covered the staged chart, HUD, receipt, **Load game** from the title screen, resuming on stage three, retrying stage four and the exploration payout. Save recovery was checked at both sizes. The 960×540 checks also covered the ravine, signal prompts, probe targeting, recipe pins and filtered sales.

**Arcade playtest, 28 December 2026.** Rider logic and all 48 sequential Godot checks passed, followed by the 20,000-campaign simulation. The route checks also passed with survey seeds 736, 738 and 745. At 1080p, the saved photo matched the preview pixel for pixel above the control strip. All 24 grabs kept their grip after cycling through the poses, leaving photo mode and resuming play. These tests check vibration requests in the engine; physical controller feel still needs a playtest.

With the starter loadout, the automated rider finished the opening trial twice and six daily sprints twice each, including a race against each saved ghost. The test dates ran from 28 December 2026 through 2 January 2027, covering every starting mineral and the turn of the year. The rider used ordinary movement, jump and balance inputs.

All 12 downhill runs recorded zero airborne frames and no false drop warnings in both headless and windowed 1080p tests. Eleven full rides with the crossing changes reached extraction, including the double gaps on seeds 1504 and 1789.

To refresh the [Arcade](art/Arcade.jpg) and [ride](art/ArcadeRide.jpg) galleries, run Arcade, Gear and Sector with `--campaign`, then Riding, Route, CombatArt, Weather and Downhill without it. Use `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p --survey-seed=731` for all eight. Add `--ride --sprint-date=2026-12-28` to Arcade for a full-length best and the pictured daily course. Add `--photo-grabs` to Downhill for Crail and Rocket air. Run `python -B -c "from tools.CharacterGallery import arcade_gallery; arcade_gallery()"`. The [comparison](art/ArcadeComparison.jpg) also requires the original matching frames in `_staging/visual-before/`. The saved photo comes from **Save PNG** inside the game.

Run scripts sequentially. `--mission-smoke` isolates saves and settings and normally selects the full-kit fixture. Add `--campaign` for the campaign, save, tutorial and event tests. For example:

```sh
godot --headless --fixed-fps 60 --script res://tools/CampaignSmoke.gd -- --mission-smoke --campaign
```

| Scripts in `tools/` | Arguments after `--` | Coverage |
| --- | --- | --- |
| `DiscoverySmoke.gd` | `--mission-smoke --campaign` | Mission pool coverage, first probe, tier costs, canceled launches, chart migration, shoulder navigation, focus restoration, direct keyboard and simulated controller launches, saved reveals, free retries, first installation, crafting an installer and funding probes after spending the last scrap on a probe or travel |
| `FirstFlightSmoke.gd` | `--mission-smoke --campaign --ride-log --survey-seed=736`, then `738 --ride-third` | Normal-damage opening and paid rides. Select Nose grab, confirm its slot and check Ice Lance and Chain Lightning against the Sentinel. The second seed tests Time trial and the third destination's Salvage rush. Allow 20,000 and 30,000 frames respectively. |
| `PatrolSmoke.gd` | `--mission-smoke --campaign --survey-seed=731` | Checks optional flyers in gravity passages, events, descents, biome transitions and other traversal stretches. Counts patrols and checks third-site armor on a funded test chart. Checks random mineral and worn rails across seven missions, including mineral rails at biome changes. Times the Sun Idol at ranks 0, 3 and 6, Arc Welder volleys at ranks 0 and 3, and a Siege Walker's response to periodic damage and stagger. |
| `MineralRailSmoke.gd` | `--mission-smoke --campaign` | Rides six local minerals, gray steel and a neighboring Lumen line with starter gear. Checks ground and air damage, moving targets crossing frost waves in both directions, shared repair counts, exit speed, prism consumption, one-second expiry and remounts. Clears Parkour on the rails and from the deck. Finally, equips a test grab to detonate Azure Chill with Shatter. Add `--1080p` in a window to check color and [capture the rails](art/MineralRails.jpg). |
| `BiomeSmoke.gd` | `--mission-smoke` | Checks charged jumps, trick input, the 24 m drop, crystal pickup, level landing, gravity on exit, vent launches and wind speeds. Checks that reef fish tails and windsocks move and that Reduced Motion holds them still. Repeat with `--layout=1` and `--layout=2` for the 27.8 and 18 m drops and alternate vent and wind patterns. Run the default layout windowed with `--motion` for [playback](ENVIRONMENT_INVENTORY.md#dynamic-passages). |
| `BiomeTrailSmoke.gd` | `--mission-smoke` | Checks [riding and landing in all 22 biomes](art/BiomeTrails.jpg), bubbles at rest and during a flip, a reef boundary, accessibility settings and cleanup. Windowed runs check the landing particles, plant rebound and visibility of snow grooves after 1.4 seconds at rest. Add `--1080p --survey-seed=731 --motion` to record the [four trail clips](art/BiomeTrails.webp). |
| `TransferSmoke.gd` | `--mission-smoke` | Jump, brake, wait and ride back through each hazard. Repeat with `--layout=1` and `--layout=2` for double and triple dodges. Check board contact, attack warnings, a missed jump and both exits from a four-span sticky grind. Use `--polish --survey-seed=731` for five more layouts, both High Road branches, late release expiry, a chilled rival hit in flight and repeat bonus checks with Highlight rails and strike edges, Reduced Motion and Reduced Flash. Repeat with `--campaign` for starter gear and normal damage. A rival defeated on a retry should pay +125 exactly once. Windowed runs check the black cap and silver rim on each sticky span. Add `--late` for a shorter approach and later release. Run `--course=0` through `--course=7` separately with at least 16,500 frames each to ride all 176 course and biome combinations at 0.595× and 1.05× gravity. Require `TRANSFER SMOKE PASSED`. |
| `KeeperSmoke.gd` | `--mission-smoke --campaign --ride-log --survey-seed=731` with each of `--starter`, `--all-guardians`, `--compare-flips`, `--ranged-flips`, `--close-flips`, `--tap-grabs`, `--hold-grabs` | [First guardian comparison](#first-guardian-comparison), six baseline guardian rides, earned flips, approach timing and held grabs. Allow 16,000 frames for one ride or 96,000 for the baseline sweep. |
| `PracticeSmoke.gd` | `--mission-smoke --campaign` | Test equipment in an isolated slot: spare grab selection, tuned reach, grip and release, beam casts after taps and holds, late release, Shatter with and without Frost Nova, meter reset and unchanged save. |
| `OffenseSmoke.gd` | `--mission-smoke --campaign` | [Compare all 18 attacks](SIMULATION.md#offensive-ability-checks) in a live mission. Checks relay order and cover, range, speed, holds, enemy HP thresholds, delayed blasts, acid crossings, moving slopes and cleanup. Verifies stance and repeated acid damage on a heavy on a 37° climb and a raider on a 60° descent. Compare early and delayed grabs on the same jump, then check successful, interrupted and late-release Shatter jumps. Require `OFFENSE SMOKE PASSED`. |
| `ChannelSmoke.gd` | `--mission-smoke --campaign` | Check minimum grip, repeated taps, one queued follow-up, hits and early touchdown. Check shared air lift, Ghost Descent, simultaneous boosts, evade recovery across short hops and Flash Step, pulse damage, grip and balance buildup, repeat power, stored marks and infections, release windows, coverage, rail joints, stalls and exits. Test a front flip with a charged jump, a live grab, two turns and all three air flip passives. Verify Velocity Cannon at the last pixel of travel and Dynamo's 12% cap. In a window, inspect `smoke-air-flip-power.png`, `smoke-during-grab.png` and `smoke-during-grind.png` for multipliers and the cyan progress bar. Require `CHANNEL SMOKE PASSED`. |
| `OffenseBenchmark.gd` | `--mission-smoke --campaign`, optional `--center` | [Run the situational benchmark](SIMULATION.md#situational-benchmark) separately, headless at 60 Hz. Compare all 18 attacks in [48 controlled encounters](OFFENSE_BALANCE.md), including partial cover, changes of direction and campaign HP thresholds. |
| `OffenseBenchmark.gd` | `--mission-smoke --campaign --positioning`, optional `--center` | [Measure positioning difficulty](SIMULATION.md#positioning-difficulty). Vary takeoff by 15 px across five target setups. Compare reach and damage when coasting, delaying, steering and shortening a jump in the [positioning report](OFFENSE_POSITIONING.md). |
| `OffenseBenchmark.gd` | `--mission-smoke --campaign --execution`, optional `--center` | [Measure execution difficulty](SIMULATION.md#execution-difficulty) in 16 normal-gravity encounters. Vary the approach, grab timing and release. Check actual damage, completed landings and projectile interruptions in the [jump report](OFFENSE_EXECUTION.md). |
| `PrologueSmoke.gd` | `--mission-smoke --campaign` | Skip, older slot, lower path, Reduced Motion, blocked save and retry, interrupted tutorial, keyboard and pad inputs, wall kick, sky rail, wall grind, temporary grab, automatic teleport and first probe. Allow 7,500 frames. Windowed runs capture the lessons and beam. |
| `CampaignSmoke.gd`, `EventSmoke.gd`, `SaveSmoke.gd`, `TutorialSmoke.gd` | `--mission-smoke --campaign` | First Extraction, extraction totals, station navigation, destination choices, prestige, events, write failures and onboarding. Campaign checks the featured find against the Power gains on the reward cards. Use `--survey-seed=731` to exercise a tie in quality. Windowed Campaign runs also check all six quality colors in the empty bag. |
| `MomentumSmoke.gd` | `--mission-smoke --campaign --survey-seed=731` | Allow 7,500 frames. Enters Practice through the title and ship. Checks five linked jumps with fresh presses and a linked normal landing in both Toggle and Hold. Covers landing boundaries, held grabs, flip difficulty, gear swaps, rail joints, slips and wall returns, deliberate rail catches, unfinished tricks, wall reversals, late jumps and the Practice exit. A staged campaign revisit checks the dodge, one-time sky rail reward and ordinary deck. |
| `RideWallSmoke.gd` | `--mission-smoke` | Stages both rideable props in each of the 22 regions. Checks the marked area, forward and reverse travel, ascent, descent, board banking and the extra jump. Windowed runs also check depth, verify that Reduced Motion stops the arrow animation and capture the [scenery gallery](art/RideWalls.jpg). |
| `MasterySmoke.gd` | `--mission-smoke --campaign --survey-seed=731` | Staged inventory, combined filters, protected bulk sale, recipe tracking, probe cancellation and targeting, timed retry, stationary and moving Freestyle, all six signal patterns and preserved solo terrain. The test places the rider at the entrance to each challenge, then follows the HUD with riding inputs and damage disabled. It triggers extraction by script. It also skips Yard switch, reloads the save and earns the medal on a revisit without advancing the story twice. `TutorialSmoke` rides both paths across the ravine. `SaveSmoke` cancels recovery, then restores a deliberately damaged smoke slot. |
| `StagesSmoke.gd` | `--mission-smoke --campaign --survey-seed=731 --ride --ride-log` | Allow 31,000 frames. Checks level-three purchases and a four-stage Last Orbit job on discovery six. Rides all 40 Salvage segments with normal damage, defeats Hunt targets by script, positions the rider on both grind lines and uses balance inputs to reach 64 m. A forced timeout checks retry and retained cargo. Also covers direct continuation, reload, drills, expeditions, rewards on discoveries six and seven, Arcade, revisits and replay. For a short windowed check omit `--ride` and add `--540p` or `--1080p`. |
| `GearSmoke.gd` | `--mission-smoke --campaign` | Uses staged items to check animated and still previews, quick equip, drag-and-drop, removal, presets and save reload. Checks landing alignment and accessibility, three drops, labels, mid-flip swaps, loose parts, failure and extraction. Compares the dropped board with the preview. Run windowed with `--fixed-fps 60` and `--1080p` after the campaign flag to check the beam at the screen edge and confirm the collection scan covers every vertex of the [three gear drops](art/RiderGear.jpg). Require `GEAR SMOKE PASSED`. Repeat with `--arrival` for a [short ride off the starting mark](art/OrbitalArrival.webp) and require `Arrival smoke passed`. Run `python -B -c "from tools.CharacterGallery import gear_gallery, arrival_playback; gear_gallery(); arrival_playback()"`. |
| `MenuSmoke.gd` | `--mission-smoke --keep-menu`, then `--mission-smoke --verify-menu` | Saves and settings across restarts |
| `UiSmoke.gd` | `--mission-smoke` | Full-kit inventory with simulated stick, trigger, D-pad, keyboard and pointer input. Checks both swap directions, section focus, cancellation, gain and loss colors, removal previews, shared keys, sorting, Manage, chip installation and extraction, loose-chip upgrade costs and persistence, pins and scrap protection. Also checks scrolling, stats, mid-ride quick equip, hull warnings and rail correction. Windowed runs check the rendered Nose and Tail grab gloves and the mineral stripes, including repeated minerals and an empty middle socket. Default 960×540; add `--1080p` or `--4k` for higher resolutions. |
| `ShipSmoke.gd`, `MobSmoke.gd` | `--mission-smoke` | Ship checks cover map and console clicks, keyboard and trigger travel, interruptions, camera tracking, lighting, a midair flip, reduced feedback, expeditions and upgrades. Windowed runs supply the [crew deck gallery and tour](ENVIRONMENT_INVENTORY.md#crew-deck-equipment). Allow 12,500 frames for MobSmoke. It checks all 146 regular species at the end of each attack, before recovery movement can obscure the distance traveled. An interrupted attack checks that the optic and warning clear immediately as the chassis settles. Other checks cover shell materials, sniper muzzle alignment, pack spacing, HP and collision sizes. Windowed runs check the projected warning radius, attack endpoints, charge and Reduced Flash, then save `smoke-packs.png`. |
| `DeckStudy.gd` | `--mission-smoke --1080p` | Windowed only. Captures the five stations up close. Add `--motion` to record machinery or `--campaign` to check a saved set of upgrades. `--refit` checks for at least two pixels between the largest ship and its cargo at 1080p and 540p. Use `--timings` separately with the normal camera. See [capture instructions](ENVIRONMENT_INVENTORY.md#crew-deck-captures). |
| `TechniqueSmoke.gd` | `--mission-smoke` | All 72 forms, compact names, suspension travel into flips, arm movement, grip contact and casting through one- and two-handed reversals, backpack jet alignment and length through backflips in both directions, balance and rail clearance on flat, uphill and downhill lines. Checks all six mineral profiles and seven debris types. Use `--1080p` in a window for the [detail sheets](ENVIRONMENT_INVENTORY.md#rider-and-track-visuals). |
| `LightingSmoke.gd` | `--mission-smoke` | Checks rail light alignment, ricochets, pickup lights, raider foot placement, shared paint, temporary damage and accessibility settings. Add `--1080p` in a window to check shadows from Ren, a crate and a raider, spark filaments on hits and grinds, bloom, Flamethrower, impact lighting and cooled paint. Add `--motion` for the [half-speed close-ups](ENVIRONMENT_INVENTORY.md#mission-lighting). |
| `MotionSmoke.gd` | `--mission-smoke` | Rider and enemy reversals, changing direction mid-turn, idle facing, free jumps, deck travel, pack and finger motion, landing, directional knockback, ground contact during a fall, heavy and rooted enemies, repeated hits, recovery, pounces, dives, scout paths and rotor attachment, and two raider swings. Checks burst timing, interruption and both accessibility switches. Add `--1080p --motion` in a window for the [turns](art/Turning.jpg), [movement](art/MovementPlayback.webp) and [burst](art/BurstPlayback.webp) clips. |
| `RidingSmoke.gd` | `--mission-smoke` | Checks contact shadows, the landing pose, jump buffering, camera travel and grinding. In a window, checks that the lit dust spreads along the deck and that the board wake stays connected through the jump. |
| `DefenseSmoke.gd` | `--mission-smoke` | Fires live rounds from both sides during a grab. Checks blocks, near misses, reflection, breakthrough damage, Safety Net, a held Mirror Coil over Hardlight, cooldowns, controller pulse priority, both accessibility switches and impacts on a moving rail. Compares contact with projectile hits for Phase Skin, held Kiln Plating and passive resistance. Windowed runs check the lit side of a block, shield depletion and damage numbers around the balance meter. Add `--1080p --motion` for the [defense clips](art/DefensePlayback.webp). |
| `CombatArtSmoke.gd` | `--mission-smoke` | Mission paint, armor wear, five projectile paths, reversal, six elemental hits, opposing knockback, recoil and return, light limits and both accessibility switches independently. A synthetic path checks trail spacing at 30, 60, 90, 120 and 144 Hz and resets after a stall. Checks instant Ice Lance damage, delayed mortar damage and Kiln Plating debris without a hit. An 18-blast stress case checks cleanup. Windowed runs check the projectile layers, mineral strokes, detached panel markings, shared texture, visibility, plume rise and 96-puff cap. Add `--motion` for the [cast and impact clips](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance). |
| `MobGallery.gd` | `--mission-smoke --1080p` | Windowed fixture for [19 body types](art/PatrolReview.jpg) and the [robot paint comparison](ENVIRONMENT_INVENTORY.md#robot-paint-templates). Checks prints, mirrored wings, track travel, wheel, fan, claw and tail pivots, Reduced Motion and reuse of fittings within each palette. A separate `--motion` run records six moving bodies. |
| `FleetStudy.gd` | `--mission-smoke --1080p` | Windowed only. Checks the intact and damaged hulls, both end faces of the shared auger blade, distinct warship profiles and transparent borders of all eight portraits. Add `--motion` to check and capture a full rotation. `ShipSmoke` checks cutter motion and Reduced Motion. `DeckStudy --refit` checks clearance over cargo at maximum upgrade at 1080p and 540p. See [crew deck captures](ENVIRONMENT_INVENTORY.md#crew-deck-captures). |
| `ModelTurntable.gd` | `--mission-smoke --1080p` | Checks Ren’s shoulder alignment and stance, paired enemy optics and weapon pod positions. Windowed runs check the 36 armor masks, Ren and raider markings, all six guardians’ paired drives and covers, the gauge, gills and outward-facing visor normals. Capture [ten views of the mission models](ENVIRONMENT_INVENTORY.md#3d-model-prompts-and-review), add `--closeup` for Ren, the raider, gunner, cannon, beast and beetle, or use `--guardians` for [three pairs of guardians](ENVIRONMENT_INVENTORY.md#guardian-captures). |
| `ModelTurntable.gd` | `--mission-smoke --1080p --equipment` | Stages six Legendary outfits, matching pickups and module cases. Checks shared glass and board meshes, mineral cuts, socket order on both faces and the mesh layout used during collection. Repeat with `--grades` for [all six qualities](art/EquipmentFinishes.jpg) and cached trim, or `--motion` for [one full turn](art/EquipmentTurntable.webp). Require `EQUIPMENT TURNTABLE PASSED`. |
| `RespawnSmoke.gd`, `RecoverySmoke.gd` | `--mission-smoke` | Cargo penalties, beacons and failed landings. Recovery swaps equipment while an ejected board dissolves and checks that it keeps its original shape and color. Respawn clears random containers near the starting point so the cargo sample stays at four minerals and five scrap before destruction. It checks both accessibility options, trap suppression, pad dimensions, container materials, ore clusters, extraction bolts and debris cleanup. Run windowed to check the beam at the top edge and capture the [route comparison](ENVIRONMENT_INVENTORY.md#route-signals-and-patrols). |
| `SalvageSmoke.gd` | `--mission-smoke` then repeat with `--campaign` | Check Varial’s +15% reach and the starter’s unassisted 4.8 m tractor beam. Both runs check fast passes, direct collection, single credit, discarded pickups, pack alignment during a flip, inventory pause, both accessibility options and all three breakable types. Run windowed with `--1080p` to check the six cuts, facet geometry, shared materials and the single beam quad behind the helmet. Add `--motion` for the [mineral and salvage close-ups](ENVIRONMENT_INVENTORY.md#salvage-and-pickups). |
| `DownhillSmoke.gd` | `--mission-smoke` | Ground contact, ridge and skyline travel and vertical beam alignment during a fast descent. The test moves a beacon onto each slope and checks a low-gravity Mountain start where the board used to snag at the first joint. Add `--all-biomes` to test all 12 downhill environments. Add `--1080p --motion` here and in Respawn for the [signal playback](art/SignalPlayback.webp). |
| `PassageSmoke.gd` | `--mission-smoke` | The five original passages, lift controls and reboarding, gate momentum, inverter respawn, three high drops and three chute surfaces. Allow 8,000 frames. Checks both gate pans, rider reappearance, Reduced Motion, slope contact, boost, coasting, steering and landings. Run windowed for spray, sounds and [captures](ENVIRONMENT_INVENTORY.md#dynamic-passages). Add `--motion` to record all four surface effects. |
| `FrontierSmoke.gd` | `--mission-smoke --campaign --survey-seed=731 --ride` | Allow 15,000 frames. The test checks survey rotation, wheel neighbors and biome coverage in all six sectors, including charts with five older sites. It funds probes, reloads the chart, checks patrol paint and collects drops from all six factions, boards both fleets' ships and rides all 12 regional approaches. It checks local deposits, turret and Sentinel gate conditions using scripted hits, booster input from keyboard actions and simulated pad events, drift, braking, collecting the high mineral, flight bounds, re-entry and respawn. Omit `--ride` for a shorter run with [windowed captures](art/Frontier.jpg). |
| `EscapeSmoke.gd` | `--mission-smoke` | Follows the pursuit through all 22 biomes. Checks the HUD, four moving chases, a region change behind the rider, pause, reduced effects and a catch above a descent. Add `--540p --motion --survey-seed=731` in a window for the [gallery and replay](ENVIRONMENT_INVENTORY.md#escape-hazards). |
| `EnvironmentSmoke.gd`, `WeatherSmoke.gd` | `--mission-smoke` | Deck geometry, placement of 58 scenery forms, six lamp designs, cable pivots, wildlife motion, passing shadows, [four times of day](art/PlanetLight.jpg), weather and reflected combat lighting on wet metal. Windowed runs check [traffic](art/Traffic.jpg) glazing and visible exhaust against the sky. Add `--cables` to record [three overhead lines](art/CableLines.webp). Add `--props` to the windowed environment check to photograph the [22 regional props](art/RegionalProps.jpg) and check the relay and observatory share a dome with outward-facing normals. See [windowed checks](ENVIRONMENT_INVENTORY.md#verification-and-replacement). |
| `WildlifeSmoke.gd` | `--mission-smoke` | Allow 11,000 frames. Checks all 22 pairs, shared meshes and materials, [fur and smooth facial details](art/WildlifeDetails.jpg), pauses and direction choices, blinks, ear flicks, a stationary observer, Reduced Motion during a leap, escape from either direction, offscreen returns, a charged jump into a group and foot placement on rolling terrain and beside a gap. A windowed run also checks flight lanes and captures the [wildlife gallery](art/Wildlife.jpg). Add `--1080p --motion` for the [walks](art/WildlifeWalk.webp), [close-ups](art/Wildlife.webp) and [two ride passes](art/WildlifeEscape.webp). |

```sh
dotnet build
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/MissionSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/TrickSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/TechniqueSmoke.gd -- --mission-smoke
godot --windowed --fixed-fps 60 --quit-after 1500 --script res://tools/LightingSmoke.gd -- --mission-smoke --1080p
godot --headless --fixed-fps 60 --quit-after 9000 --script res://tools/SocketSmoke.gd -- --mission-smoke --all-effects
godot --headless --fixed-fps 60 --quit-after 6500 --script res://tools/OffenseSmoke.gd -- --mission-smoke --campaign
godot --headless --fixed-fps 60 --quit-after 6500 --script res://tools/ChannelSmoke.gd -- --mission-smoke --campaign
godot --headless --fixed-fps 60 --quit-after 6500 --script res://tools/SynergySmoke.gd -- --mission-smoke --campaign

godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/RouteSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 39000 --script res://tools/RouteSmoke.gd -- --mission-smoke --ride

godot --headless --fixed-fps 60 --quit-after 31000 --script res://tools/StagesSmoke.gd -- --mission-smoke --campaign --survey-seed=731 --ride --ride-log

godot --headless --fixed-fps 60 --quit-after 7000 --script res://tools/DownhillSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 10000 --script res://tools/CrossingSmoke.gd -- --mission-smoke
```

`RouteSmoke` checks 2,500 regular route plans across 22 biomes, 128 segment designs, eight powered crossing layouts and 17 passage types, plus 2,500 two-pass approaches. It checks all 21 regional layouts and the earlier course selections for saved trials. The plans include Iva’s signals alongside required events on standard routes. Each approach checks both crossings, grind lines, event counts, transitions and objective quotas. The test probes both sides of deck joins in live missions and exercises all 15 objectives. It uses positioning and scripted damage, collects real mineral pickups and sends riding inputs for Freestyle and Rail rush. In Vault it defeats the Sentinel first, returns from the locked gate twice and rides to each key without jumping. The gate must stay locked until the second pickup. It checks both cache choices and rides a charged jump from the lower deck to the overlook for three more minerals. It also covers checkpoint reactivation, simultaneous rider and boss death, airborne extraction, timeout and both Escape outcomes. At the guardian checkpoint it checks cargo loss, phase retention, attack range, camera and HUD behavior. A windowed run also checks music tempo and captures `smoke-guardian-respawn.png`. The separate `--ride` mode rides right, charges jumps and balances on long crossings with damage disabled. Require `ROUTE SMOKE PASSED` for each run.

To repeat the Vault check on 180 layouts, run the optional sweep separately. It includes split decks and routes where a randomly placed launch pad used to send the rider over a key. Require 180 `Completed scenario 9` lines and `ROUTE SMOKE PASSED`.

```sh
godot --headless --fixed-fps 60 --quit-after 128000 --script res://tools/RouteSmoke.gd -- --mission-smoke --survey-seed=745 --vault-sweep
```

For the [arena checkpoint comparison](art/ArenaCheckpoint.jpg), run `RouteSmoke.gd` with `--windowed --fixed-fps 60` and `-- --mission-smoke --540p`, then `python -B -c "from tools.CharacterGallery import arena_gallery; arena_gallery()"`. Run the gallery command before another windowed sector test replaces the guardian capture. These two frames use the full-kit test's health values.

`CrossingSmoke` deliberately misses the first jump before any beacon, checks the return to spawn, repositions for the rail approach and rides all five crossings at 1.05× gravity. It repeats the double gap at 450 px/s and 0.7× gravity and requires two clean landings. For full approaches, run `RouteSmoke.gd -- --mission-smoke --ride` with `--survey-seed=1504` for a boost pad and `--survey-seed=1789` for the former late launch pad.

`CrossingSmoke` mounts a boost on a sloped span of the worn cable. It checks that the boost drops with the debris and stays inactive through repair, that opening Inventory pauses the repair and that the rider can catch the restored line. Run it in a window to capture `smoke-fallen-grind-boost.png`, `smoke-rail-reforming.png` and `smoke-rail-repair-sweep.png`.

The windowed [grind surface gallery](ENVIRONMENT_INVENTORY.md#grind-surfaces) checks that all sixteen profiles use the same strip, with matching end sections, full-width top corners and a narrower underside. Check the contact shadow as the board crosses a bend. The paired end marks should appear only at the ends of the connected line.

`PassageSmoke` and the three hazard courses in `TransferSmoke` exclude optional scouts so the damage checks measure falls and hazards alone. `TransferSmoke` keeps the rail rivals. `PatrolSmoke` checks both occupied and clear stretches on generated routes.

The test also checks transfers and lower routes in [the original ten biomes](art/GrindLines.jpg). The windowed test verifies the outlines of five rock openings across four of those layouts, including both sides of the recharge island. It checks the rail joints, matching strand ends and clearance beneath the grind line, including the tops of upright supports on slopes. It also photographs [all 16 grind profiles](art/GrindSurfaces.jpg). Require `CROSSING SMOKE PASSED`.

`DownhillSmoke` rides descents in Hills, Desert, Mountain and Jungle and checks acceleration, distance, continuous ground contact and false edge warnings through both internal seams. Omit `--headless` to compare each 8 px trail sample against the mesh, check the separation between the near ridge, passing traffic and more distant scenery, and capture the [four descents](art/Terrain.jpg). Require `DOWNHILL SMOKE PASSED`.

Add `--photo-grabs` to pause all 24 grabs above the Mountain descent. The fixture equips each technique, cycles the four poses and checks the gloves against the board when returning to Live, leaving the camera and resuming the ride. It also checks that a previously hidden HUD stays hidden. Allow 19,000 frames when combining this with `--all-biomes`.

For a windowed check of [all 12 descents](art/Trails.jpg), including Basalt wastes, Lumen dunes and Azure fjord, include `--all-biomes`. The station itinerary has no downhill run. The [checkpoint comparison](art/BeaconViews.jpg) shows the beam 23 frames after activation in the original nine regions.

```sh
godot --windowed --fixed-fps 60 --quit-after 17000 --script res://tools/DownhillSmoke.gd -- --mission-smoke --1080p --all-biomes
python -B -c "from tools.CharacterGallery import beacon_gallery; beacon_gallery()"
```

Require `MISSION SMOKE PASSED` with no script or engine errors. The script resets `user://mission-smoke.json`. Omit `--headless` for screenshots in `user://`. It exercises probe and launch, pause, movement, rail entry, contact combat, jump, fall recovery, pickups, extraction, purchases, upgraded takeoff, death and saved totals. It moves actors into position for some checks and injects scrap to exercise spending. It does not prove every generated route can be cleared by hand.

The mission test also checks starter trick hits, protection, a two-trick chain, Ultimate charging, enemy warnings, burst fire, self-destruction, gear selection and save reload. Run the tests sequentially because they share the isolated save. Require `TRICK SMOKE PASSED` for the legacy property checks, 512 item rolls and six fixed loadouts. `TechniqueSmoke` requires `TECHNIQUE SMOKE PASSED`.

`SocketSmoke` requires `ALL EFFECTS DISPATCHED` and `SOCKET SMOKE PASSED`. It checks the Movement limit on drops and workshop transactions, recovery of upgraded chips from old saves, grab channeling, grind exit, simultaneous Ultimate and grab, Heat Screen interception, Smelter tagging and Cryo Lock suppression. A test-only loadout repeats one effect across all three slots to check dispatch, including Movement effects.

Overclock’s finishing nova and delayed damage must leave the meter empty. A grab detonating an Ultimate mark earns charge only for its own hit. An ordinary attack can fill the meter during recovery, and an early button press must preserve that charge. Also check that Updraft on a grab spends the lift before Blast Lift on the Ultimate. In a window, check `smoke-ultimate-recovery.png` for the **Wait** countdown above a full bar. Windowed runs also check nine cast brushes including Chain Lightning, the alignment of aimed casts with Ren's palm and the center of Heat Screen's flash against the intercepted round. Dispatch coverage does not verify every effect magnitude or environmental interaction.

`UiSmoke` checks that **A** moves gear and **X** opens upgrades at Augments. It cancels a swap, returns a trick to the bag and equips it again. It also checks chip transfers and verifies that duplicate bonuses combine correctly on an Ultimate. `SocketSmoke` spends 10 minerals on the stored Tail grab and six on its During chip, then reloads to check the two levels and the remaining balance. `SaveSmoke` checks that a failed write restores the level and minerals.

For a quick check of [rider gear](RIDER_GEAR.md), run `TrickSmoke.gd` with `--mission-smoke --catalog-only`. It checks every possible roll grade across the 116 passives, mineral pools before and after the Ultimate unlock, quality rolls, drop rates, trick timing and Attunement. It also checks that trick captions fit and that chip diamonds display total levels 0–40 followed by a star. Require `SUBMODULE CATALOG PASSED`. `SocketSmoke` includes these checks in the full suite.

`SynergySmoke` checks recipes around all six wheel positions, old ranks, large prices, atomic spending, eligibility, all 15 trick and Ollie patterns and shared bindings. The test slot contains deterministic gear. Inspect Kiln Plating before and after the upgrade from Convergence 10 to Chromatic 1. The ride checks a queued grab, damage, shields, mitigation limits, grace, repeat power, timeout, interruption, a transfer between two rails and independent Ultimate output. Require `SYNERGY SMOKE PASSED`. Headless runs also measure Blast Lift and Salvage Magnet and require `ALL BOOSTED EFFECTS DISPATCHED` for the 72 actives with two stacked bonuses. Windowed runs save `user://smoke-synergy-{bag,wheel,chromatic,ride}.png`.

**Movement playtest:** On a physical controller, try linking three jumps in Practice with Toggle, then Hold. Note any accidental exits or uncomfortable button combinations. Compare ten landings on the flat with ten on the training slope. Record the grade, angle and whether the gain or loss matched what you expected. With hints off, ask a new rider to find the wall and try the extra jump before explaining the arrows.

Playtest wide gaps, steep rail transitions and late checkpoints across tiers. Check if jump charge, landing tolerance, hazards and drone fire are readable at speed. Try a two-handed grab during an Ultimate, then switch to a slide on a worn line. Check that the grip, strike direction and balance prompt remain legible against rain and bright scenery.

### Windows release check

Run the [Windows export script](../README.md#package-for-windows-x64) separately from smoke tests. It stages the runtime directories, builds C#, imports assets and exports with a temporary preset. A headless editor warning about `RendererDummy` preview textures at shutdown after `savepack` is reported separately. Game errors fail verification.

For one headless launch the script attaches `PackageSmoke.gd` through a temporary `override.cfg`. It checks the release binary, title scene, Bridge, first free probe, unknown area 03 and landing notification. It moves the rider to the gate for an airborne extraction, reloads the isolated campaign, finds Nose grab in the bag, checks its tap cue, timing and range, then equips it. It buys a second Basic probe for five scrap, abandons area 04, reloads again and checks that only that area reveals its mission. A free retry must keep the same objective and bindings, increment visits and leave scrap and campaign progress unchanged.

The package includes Godot's license and third-party notices, the game and font licenses, and notices for the bundled .NET runtime. The script requires `PACKAGE SMOKE PASSED`, removes the override and copies the verified directory to the destination. Test normal startup, graphics, controls and sound on a second machine before distribution.
