# Gameplay review and playtest guide

See the [feature roadmap](FEATURE_ROADMAP.md) for integration priorities, design decisions and gaps between the plans and the playable build.

Run the [3D project](../README.md) in Godot 4.6 .NET. Start a new game, ride to the **Bridge**, press **E**, send your free first probe and choose an **Unknown** area. Basic is the easiest start. Landing reveals the objective.

## Menus and saves

**[Overdrive](art/Overdrive.jpg)** is the default across the menus, ship stations, equipment, mission HUD and results. Look for the **amber button or thick outline** to see where your next press will go. Cyan marks the active tab, the slot targeted by a swap and primary buttons that are available. Coral marks destructive actions. A warning triangle marks an occupied slot in **New game** or an action that ends the current ride. Destructive confirmations start on **Cancel**.

| Keyboard | Controller | Menu action |
| --- | --- | --- |
| Enter | A | Select an item, place it or activate the highlighted action. On a landing card, launch immediately. |
| Q / E | LB / RB | Switch tabs in Settings, the Bridge, stats, Augments and the inventory inspector. Switch columns in the Foundry or Hangar. |
| Arrows | D-pad or left stick | Move between available actions. Left/Right changes the value between arrows. Hold to browse long lists. |
| Tab | LT | Switch between inventory and equipment, destinations and areas, or the two sides of a station. |
| R | RT | Inspect the selected item or return to it. |
| PgUp / PgDn | Right stick | Scroll a long comparison while choosing a slot. The right stick also scrolls stats, Augments, results and the campaign log. |
| I | View | Open Inventory. From Results, return to the ship with Inventory open. |
| C | R3 | Open rider stats. |
| F | X | Quick-equip the highlighted spare, apply settings or confirm an open Scrap prompt. |
| Delete | Y | Review a spare for scrapping aboard ship. |
| M | L3 | Manage the selected item and saved loadouts aboard ship. |
| Esc | B | Go back. If you opened a list with the mouse, close just that list. |

The shortcut strip follows the current selection. Where available, inventory and stats bindings take priority if you remap them to a shortcut. While typing a search or assigning a control, finish or cancel the edit first. With a mouse, click either arrow to step through options or click the value to see the full list.

New campaigns start with [four animated shots](ENVIRONMENT_INVENTORY.md#title-and-opening-shots). Enter, A or a left click advances; Esc, B or Start skips to the ship. Each shot advances automatically after eight seconds. The closing signal is visible with sound off. Continue and Load go directly to the ship. Read the transcript and unlocked messages in **Bridge → Log**. Scroll with Up/Down. The active riding clock counts time in settled missions, including failures and side jobs. It excludes menus, the ship, Practice and races. Older saves begin counting from their first ride after the update.

**Continue** opens the most recently saved readable campaign. **New game** and **Load game** show three slots with sector, clears and timestamp. Files are `user://savegame.json`, `user://savegame-2.json` and `user://savegame-3.json`. Replacing a campaign creates a timestamped `.bak` beside that slot. Unreadable files are protected. Save on the ship; leaving a mission forfeits unbanked cargo. There is no mid-ride resume.

Settings are shared across slots in `user://settings.cfg`. Open a category, then switch tabs with **LB/RB** or **Q/E**. Your edits stay on each tab until you leave the settings editor. **Apply** (X or F) saves changes across tabs. **Back** discards unapplied edits.

Settings highlights **Keyboard** or **Controller** based on the device you used to open it. Select an action and press the new key or button. Assigning an occupied control swaps the bindings. Press Esc or Start to cancel capture. **Display and volume** includes window mode and size, VSync, frame limit, MSAA, 3D render scale and master volume. Use Left/Right to change a choice or A to cycle forward. Controls below use defaults.

**Controller:** Ride with the left stick or D-pad. On the ground or a rail, hold A to charge a jump and release to take off. In the air, press A again for trick 1, B for trick 2 or X for trick 3. Hold Y to grind. Press LB for Ultimate. D-pad down operates stations, View opens inventory, R3 opens stats and Start pauses. B goes back in menus. Button prompts follow the active device and saved bindings.

Jump can share a controller button with any one air trick. A fresh press in midair uses that trick, including on descent. You can still release a charged jump just after riding off an edge. With Rebound equipped, keep A held after a flip to bounce on a clean landing. To buffer a regular jump just before landing, assign jump its own button or use Space. Rebinding one action to an unused button separates the pair. Swapping occupied buttons moves both actions together.

**Sound and accessibility** starts on the [listening preset](SFX_PLAN.md#listening-presets). **Balanced** is the default. Try **Immersive** for more ambience, **Headphones** for wider directional cues, **Night mode** for softer peaks or **Combat focus** to bring out threats. Choose **Apply** to save. Switching presets preserves your six volume settings. [Compare the same two encounters in all five presets](audio/PresetCheck.mp3) with the volume fixed.

Adjust Music, SFX, Ambience and UI independently. Within SFX, turn down **Motor & grind** (75% by default) to soften long rides. **Reverb & echo** (70%) controls environmental reflections. Try the same landing in a desert and a cave, then above and below a bridge. Listen for footsteps and rotors approaching from either side, even before an attack starts. At 0:25.53 in the [spatial preview](audio/SpaceCheck.mp3), listen for the rotor as a wall comes between you and the patrol. Setting reflections to zero keeps the direction and distance information.

On a fast descent, listen for the wind changing and for air rushing past individual trees or machines. **Ambience** controls these sounds and occasional calls, rattles and machinery around you. **Motor & grind** includes clacks at rail joints. The short whistle of a close shot, the chirp when a patrol spots you and the sputter of a damaged enemy follow **SFX**.

Try [the ship and combat comparison](audio/DeckCheck.mp3). Ride between the five stations, open the Hangar and listen for the seal as you leave. Compare an uphill grind with a descent, lean toward the edge of balance, then land two air tricks perfectly. In combat, listen for a heavy's plates cracking at half health and the higher accent on a critical hit. Listen for a loose board fitting while moving at low hull.

**Hear Ren** cycles through Ren, Iva and the crew at the saved UI volume. Disable **Dialogue chirps** and choose **Apply** to silence the radio voices while keeping captions, knocks and warnings. On the Scrap Keeper’s marked attack, charge on the first tick and release on the third. The on-screen warning works with sound muted.

This page also controls damage numbers, rail highlights, controller vibration and tutorial hints. **Steady camera and reduce motion** fixes the camera lead, holds the opening shots still, softens landing compression and removes the board wake, steering jets, long projectile trails, drifting smoke, hit recoil animation and loose impact particles. Shield panels light up in place. Shockwaves appear at their full radius and fade in place. Board rotations, grips, balance corrections, actual knockback and attack warnings remain readable. **Reduce impact flashes** dims casts, shield pulses, sparks and glowing smoke. It suppresses the glow in damaged armor, the extra light from grinds and combat, and the corresponding wet-deck reflections. Both options steady lightning, rail glints and board lighting.

Slot previews and loading share campaign and equipment validation. Failed ship transactions, including probe launches, equip changes and purchases, roll back. If settlement cannot save, the results screen retains the earned rewards in memory. Resolve the storage issue and choose **Retry save and return** before closing the game.

### Menu design previews (debug only)

Press **F6** on a simple menu to cycle **Overdrive → Orbit → Ticket → Original → Overdrive**. The selection stays on the same action. Detailed settings, stations and the HUD always use Overdrive. Restarting restores Overdrive. The buttons still perform real actions; use `godot --path . -- --mission-smoke --campaign` for disposable saves and settings.

[Compare the title screens](art/MenuCandidates.jpg) · [Choosing a slot](art/MenuSlots.jpg) · [Pausing a mission](art/MenuPause.jpg)

## First flight

Whichever coordinate you choose first, you land on a short Extraction route. The guide above the trick bar uses your assigned keys. Try a fully charged jump and tap **1** as you rise. The first raider is a stationary, harmless practice target. Finish the flip before landing, hold **Shift** to catch a rail, and cross the gap. The lessons are optional. If you leave before extracting, the Bridge keeps that landing selected for a free retry. Extract to unlock the other areas.

On the results screen, press **I** or **View** to return to the ship with **Inventory** open. Nose grab is highlighted when possible. Select it, then select an open trick slot. Close Inventory and ride one station left to **Augments** to unlock the workshop for free. Preview Rocket Kick in the empty Start socket of your Kickflip. **Install** uses one of your two installers. Try the burst in Practice before the next landing.

**Next 50%** shows the power of the next consecutive use of that trick or grind. Repeating it in one jump gives 100%, 50%, then 25% on every further repeat. Land or switch tricks to restore full power immediately. For example, Kickflip → Nose grab → Kickflip gives three full-strength attacks. Two keys bound to the same item share the penalty. Ultimate is independent.

### First-hour playtest

Start a fresh slot and let the player find the Bridge without directions. Record elapsed time to the first landing, extraction, equipment change, second mission discovery and first paid probe. Note which came first: exploring another area on the first planet or launching another probe. If the player runs out of scrap, watch whether they can find a free revisit.

After the session, ask the player to point out an unvisited area, a known but unfinished mission and a cleared area. Check whether they can predict which ones advance the campaign. Compare elapsed time with the riding clock in **Bridge → Log** and, when enabled, the [ride log](#ride-diagnostics). The [simulation](SIMULATION.md#current-forecast) estimates time aboard ship and cannot measure how long learning the controls takes.

**Automated comparison, debug only:** start a disposable campaign at the title menu, ride the opener, equip Nose grab, buy a Basic probe and ride the first area of that discovery:

```sh
godot --headless --fixed-fps 60 --quit-after 20000 --script res://tools/FirstFlightSmoke.gd -- --mission-smoke --campaign --ride-log --survey-seed=736
```

Require `FIRSTFLIGHT SMOKE PASSED` and no errors. Repeat with `738` for Time trial, `732` for Courier or `731` for Recovery. The rider uses the route's gap positions to time inputs. It takes normal damage and must defeat enemies with equipped tricks. [Read the observations](SIMULATION.md#opening-rides) alongside the modeled first hour. The scripted pilot buys another probe after one clear; the model finishes the first chart before buying it.

## Ride, recover, extract

| Input | Action |
| --- | --- |
| Left / Right | Accelerate, rotate in the air, or correct balance on a rail. Release to coast. |
| Space | Hold up to half a second on ground or rail, then release to ollie. Release up to 0.10 s after riding off an edge. Press up to 0.12 s before landing to queue the next jump. |
| Shift | Hold while descending onto a glowing edge for 3 extra pixels of catch range above and below it. Keep the white needle centered. Ollie to leave early. |
| 1–3 | Tap for a flip. Follow the grab’s **TAP** or **HOLD** cue. Release and level the board before landing. |
| 4 | Trigger the equipped Ultimate when the gold bar is full. |
| I | Inspect inventory. During a mission, this pauses the ride. Press I or Esc to resume. |
| C | Open character stats at the terminal or pause to inspect the current rider. I switches to inventory; C or Esc closes the sheet. |
| E | Use a nearby [ship station](CAMPAIGN_LOOP.md#current-build) or return to unfinished tasks at a locked extraction gate. On a controller use D-pad down. |
| Esc | Pause or resume. During a ride, **Return to ship**, **Return to title** and **Exit game** show **Fail mission**. Confirming forfeits unbanked cargo. |
| Enter after a clear or timeout | Open results, then confirm again to return to the ship. |

Gold pads launch; green pads boost. A [checkpoint](art/RouteSignals.jpg) shows a check mark and fires a cyan beam straight up out of view as soon as you pass it. **Steady camera and reduce motion** shows the full beam immediately and holds the arrows still. **Reduce impact flashes** dims the beam and removes its bright leading edge.

A fall returns you to the last activated beacon or the start, with health and cargo unchanged. Destruction restores full health there and removes half the carried scrap and, by default, half the total carried minerals, rounding each loss down. Verdant mineral retention reduces mineral loss by up to 20 percentage points. Minerals already found still count toward quotas. Timeout or abandonment forfeits unbanked cargo.

Regular beacons default to every sixth segment, excluding the final tile. Miniboss, Vault, Siege and guardian missions have one extra beacon just before the final fight. If you die there, you [return just outside the arena](art/ArenaCheckpoint.jpg). The enemy keeps the damage you dealt and the usual cargo loss applies. Crossings have no guaranteed extra beacon.

Landing with an unfinished trick or outside the slope tolerance ejects the board, cancels the combo and starts a rebound, slide and remount. Recovery depends on impact angle and bonuses; the push-off waits for ground contact.

**Hull and tricks:** The ten plates beside Ren’s helmet show hull integrity. Each plate represents 10% of maximum HP. The gauge turns amber at half health and red at 25% or less, when **HULL LOW** appears. The cyan **SHIELD** row shows extra HP that can absorb a hit. The trick bar lights the active binding and shows jump charge, repeat power and Ultimate readiness. Hover over a binding for details.

![Full hull, damaged hull and low hull with one shield HP in the full-kit test](art/HullIntegrity.png)

**Rail balance:** Keep the white needle inside the green brackets above Ren. They mark the middle half of the meter, where Radiant Edge works. The taller amber and red marks show increasing drift. A prompt on the side to steer toward shows the assigned correction control. Reaching either end throws Ren off the rail.

**Watch the trick:** [Play four clips at half speed](art/TrickPlayback.webp) or compare the [lift, tuck and catch](art/TrickMotion.jpg) on a Corkscrew. Hold a Crail to see the rear hand reach across to the nose, then steer in the air. A short jet fires from the vane on the side that lifts. Try a 50-50 and alternate corrections: Ren's shoulders and arms move while the deck stays planted. A slide can put the nose or tail beside the rail.

**Free jumps:** [Watch the board and nearby enemies at half speed](art/MovementPlayback.webp). Coast off a lip, then try a charged jump in each direction. The nose lifts at takeoff, the board drifts away from the boots near the top and Ren catches it on the way down. Steering loads one edge. The extra movement switches off for grabs, flips, grinds, recovery and Reduced Motion. Landing tolerance stays the same.

**Reversals:** [Watch Ren, a raider, a Briar Hare and a gunner turn at quarter speed](art/Turning.webp). Change direction on the ship or mid-ride, then turn back halfway through. Ren looks into the turn, shifts weight and keeps the board under control. Stop while facing left to check that the stance holds. Ride past a charging gunner and watch both warning lamps. Cross behind a punching raider: the fist should finish on the original side before the raider pivots. Reduced Motion switches facing immediately.

**Route and cargo:** The top right shows the objective, the current segment in amber and the segments behind it in cyan. The biome name uses its region color. The top left shows scrap and carried minerals during missions. Above three mineral types or during a boss fight, the HUD switches to the mineral total. Open **Inventory → Materials** for the breakdown. Practice and races hide the cargo counters.

Cast names appear below the active timers. “No target” means an aimed attack found no valid enemy. A segmented cyan shield around Ren shows protection, including brief immunity after a hit. Gold sparks show Static Discharge is armed.

**Incoming burst:** [Watch the warning at half speed](art/BurstPlayback.webp). Three slanted marks light up in sequence toward the muzzle. A glint on the lens means the first shot is about to leave. Watch both pods on a combat drone or the side of the visor on an Arc Welder. The marks stay lit between rounds. A drone that staggers or backs away at close range has to charge again. A Bomb Bot's red circle still shows its blast radius.

Tap Space just before a clean touchdown to hop again, or keep holding to continue charging. Falling past the grace window cancels a held charge. Jumping and leaving a rail do not grant another jump. The camera looks farther ahead at speed, follows reversals and lowers its aim on descents.

On a steep ramp or freight lift, watch a treetop or rooftop on the [ridge behind the track](art/Parallax.jpg). It should hold its height on screen as the deck moves past. The distant skyline and sky shift slightly with elevation. **Steady camera and reduce motion** turns off that shift.

The last slot holds the equipped Ultimate. A clean landing earns 15% for one completed aerial trick, 35% for two, 60% for three. **Perfect landing** means completing at least one aerial trick and touching down within 5° of the slope. It adds 5 percentage points of base Ultimate charge and up to 18 px/s in the direction of travel, once per landing. The boost stops at 1.6× ground speed and preserves higher speeds. A plain jump earns no combo charge. Trick damage adds 5% per HP removed and moving grinds add 12% per second. Starter Overclock grants damage immunity and contact attacks for four seconds. The bar drains in cyan during activation.

## Trick combat and loot

**Character stats:** Overview shows equipment output and duration after tuning and trick speed, plus the unconditional damage bonus for each mineral and element. Grab times exclude the hold. **Sockets** counts installed parts: **2/3** means one slot is free. Hover over the count for the parts and their triggers, or the numbered bolt for the quality name.

Offense, Defense, Movement and Utility show all 110 possible passives with equipped sources first. Each total includes rider gear levels, rank upgrades, Ultimate scaling and the stat limit. The rows below show the contributing pieces, tricks, sockets and parts. **pp** means percentage points: +3 pp takes a 10% chance to 13%. Defense compares contact and projectile reductions on the ground, in the air and on rails. Properties lists original module rolls and, mid-mission, current channels, timers, stored gains and cooldowns. Left/Right switches tabs immediately. Use Up/Down to scroll.

Open **Inventory (I) → Materials** to compare carried cargo with ship storage and check [material uses](CAMPAIGN_LOOP.md#materials-and-spending). Press **Esc** to return to gear. After extraction, the **Gained** column combines carried cargo, mission rewards and drill output. **Stored** shows the new balance. The meter above counts objectives cleared in the current sector. Use Up/Down or the D-pad to scroll extra rewards.

**New campaign:** Complete Kickflip to fire Ice Lance. The first-flight prompts follow Kickflip if you move it to another slot. If you take it off, open Inventory and equip it again to restore the attack. The starter grind grants Hardlight Shield when you catch a rail. Extract once for Nose Grab with Chain Lightning. Overclock unlocks in sector three.

**[Rider gear](RIDER_GEAR.md):** Successful extractions 2, 3 and 4 award a **Visor** (offense), **Hull** (defense) and **Board** (movement) in order. Later clears have a 35% chance of a bonus piece, or 75% on guardian missions. Watch for a mineral-colored model above the rider on the first eligible defeat. A no-kill extraction still rolls the bonus. Each piece has 1–5 passives and can also carry [Attunement](COMBO_SYNERGIES.md#rider-gear-attunement).

**[Try a color](art/RiderGear.jpg):** Open **Inventory → Rider gear** aboard ship. Highlight a spare to preview its mineral on the visor, armor or board and hover beam. Select the piece, then its matching slot. Select the worn item and place it on a **+** in the bag to restore its default: black glass, gray armor or a white board and beam. Check that the other colors stay put. These slots sit below the riding controls and have no buttons to activate in a mission.

Look for a small wrist, visor or nozzle movement as the socket fires. A held grab keeps both the grip and the board angle. Compare [offensive attacks](art/OffenseEffects.jpg), [defenses](art/DefenseEffects.jpg), [movement assists](art/MovementEffects.jpg) and [utility effects](art/UtilityEffects.jpg). A tracking attack follows its target. Instant hits apply damage on release; the moving crest shows the path. On an unblocked hit, look for [recoil and elemental debris](art/ElementalHits.jpg).

**Taking a hit:** [Compare four defenses at half speed](art/DefensePlayback.webp). Watch the panels facing the incoming shot. A cyan pulse spreads along the shield and follows Ren. Mirror Coil sends a gold arc back toward the shooter. A full block preserves the trick, grip and rail balance. If a shot breaks through, the remaining damage determines the shove, flinch, controller vibration and balance loss. For example, when Adaptive Shell absorbs 12 of 20 damage, Ren takes 8 and feels 40% of the usual shove. Safety Net protects the trick and stops the shove while hull damage still applies. Heat Screen leaves an orange spark and smoke where it intercepts a round.

In the [half-speed impact playback](art/ImpactPlayback.webp), watch the sparks slow and fall, the fire lift off the armor, and the smoke drift away from the tumbling carrier panels. In a live ride, check that the red optic, attack warning and landing surface stay visible during a burst. A smoking hull signals low health. Smoke and debris do no damage.

[Watch the landing and grind at half speed](art/LightingPlayback.webp), then compare the [light on nearby surfaces](art/LightAndShadow.jpg). Look for the shoulders to dip on landing and the helmet to settle a little later. Grind sparks should light the fasteners below the board. A beam should light the track between the glove and the target. Check that shadows stay under the rider and patrols on slopes, stairs and lifts.

After a hit, watch [Ren and a raider cool down](art/BattleWear.jpg). You should still see the paint through the soot. Cinder concentrates the orange glow along the cracks. The glow fades within 1.8 seconds and temporary marks clear by 5.8 seconds. A block should leave the armor clean. Fading marks do not restore hull points. Scratches from low enemy health remain visible.

Hit a charging raider from the side. A glancing blow makes it brace and skid. A hard hit can knock a surviving raider, crab, beetle or beast onto its side. The enemy gets up within the usual 0.4-second stagger. Heavies resist the shove and planted guns stay put. Reduced Motion keeps the physical shove and removes the extra recoil and fall animation.

**Full-kit smoke fixture:** These bindings are supplied by the test runner.

| Fixture equipment | Attack | Protection | Movement |
| --- | --- | --- | --- |
| Impact Ollie | Clean floor landing bursts within 56 px | 0.25s after landing | +22 px/s directional takeoff |
| 50-50 Grind | Static Discharge on contact | Hardlight Shield on entry | Rail Accelerator on controlled exit after 0.30 s |
| 1 Kickflip | Flamethrower during rotation | Kiln Plating on start | Rocket Kick on completion |
| 2 Nose Grab | Frost Nova after release recovery | Heat Screen, then Mirror Coil while held | Hold longer to ramp the shield; leave time for release |
| 3 Varial | Ice Lance on start, Chain Lightning on completion | — | Salvage Magnet pulls pickups during rotation |
| Spare Tail Grab | Entropy Tag, sustained Prism Beam, Acid Spit on release | Longer invulnerability after taking damage | Wider safe landing angle |
| Overclock | Blast Furnace, Halo Blades and Frost Nova | Four seconds of immunity | Ride and perform normal tricks while active |

A failed landing cancels pending landing effects and unfinished tricks. Catching a rail consumes the pending ollie. For a quick combo, fully charge Space, release, press 1 and tap 2 during the flip. Leave time for the grab to finish before touchdown.

Ride through a gold-sealed container, scrap pile or mineral patch to break it open. The drops and scrap from defeated machines fly toward Ren. Look for the [thin blue beam and rising shimmer](art/SalvagePlayback.webp) as each pickup disappears into the pack. Cargo counts on contact, so you can keep riding. **Steady camera and reduce motion** skips the transfer animation and debris. **Reduce impact flashes** dims the beam and shimmer.

Extract to bank [campaign gear, loose parts and tuners](CAMPAIGN_LOOP.md#materials-and-spending). Open **Inventory** on the ship or while riding. Spare modules and loose parts are on the left, Ren’s equipped slots are in the middle and the inspector is on the right. Flip and Grab fit keys 1–3; Jump, Grind and Ultimate have dedicated slots. Older saves and presets drop the fourth air binding. Its item stays in inventory with all installed parts.

**Try a drop mid-ride:** Defeat an enemy and look for the name, mineral colors and quality bolt above Ren. Open Inventory to pause. A mint underline marks new cargo. Select the module, then its slot, and resume. Check the action bar, rider colors and hull percentage. A trick in progress should finish with its original sockets. Extract to keep the loadout and finds. Failure restores your launch kit. Loose submodules can be inspected here and installed at Augments aboard ship.

**Find an upgrade:** Look for a mint **+Power** on a reward card. Aboard ship, change the inventory sort from **Newest** to **Power gain**. The grid shows the best change for each module in place of its level. Select a flip or grab to preview the highest-rated key. Ties favor an empty key, then a swap that keeps a ranged flip or grab. You can change the key before equipping. The list updates after each swap. Loose parts appear last because their effects depend on installation. Nose grab gives you a second attack at the same Power.

**Check attack range:** Change **All items** to **Ranged** for tricks that aim at visible enemies or **Close range** for attacks near the rider. A mixed trick appears in both lists. Only installed offensive sockets count. To narrow a type, select **Flips** or **Grabs** and search for `ranged` or `close range`. You can combine either search with **Power gain**. For example, a Gravity Well on **Start** opens at the target. On **During** it opens just ahead of you.

**Changes** and **Details** show range with the proposed loadout's bonuses. Watch for the warning when a swap would leave all three air tricks without a ranged attack. Grind and Ultimate attacks can still work, but require a rail or charge. The warning leaves the choice to you.

**Tap or hold:** The first Nose grab fires Chain Lightning on **Start**. Tap its key in the air. **Hold attacks** finds grabs with an offensive **During** socket. Keep the key down through the reach, then release early enough to finish before landing. **Changes** and **Details** show the reach and release times with the proposed gear. The action bar shows **TAP** or **HOLD** beside a grab unless a synergy percentage occupies that space.

**Match the attack to the pack:** At base power, Ice Lance deals 25 to the lead target and 10 to each enemy lined up behind it. Chain Lightning opens for 15 (12 on During) and jumps up to twice. Each jump needs a clear path to another enemy within 105 px and loses 25% damage. On a Power 100 Industrial route, either chain can clear three Weld Fleas (6 HP each) but leaves a lone Spark Rat (18 HP) alive. A Spore Bloom opener kills that runner and spreads acid. For a long line, Prism Beam reaches 414 px and hits each target for 18. [Compare all 18 attacks](TRICK_SUBMODULES.md#choosing-an-attack).

**Time a close pass:** Try Blast Furnace as you enter a group, then try held Halo Blades along the same line. The blast hits immediately; the blades need time within 46 px to overtake it. For enemies bunched ahead, try Flamethrower within 120 px. Its damage falls by half at 280 px.

**Drop Caustic Wake:** Jump over an enemy and trigger the attack just before passing overhead. Watch a green drop hit on the way down, then look for bubbles along the ground. A runner crossing the strip takes a tick; a stationary enemy takes repeated damage. Start and Complete drop acid three times over 0.3 s. During keeps dropping it as you travel. Overlapping strips share damage timers. Try a pass over a gap to see where the trail breaks.

**Set up Shatter:** Steer toward a flying enemy before jumping. Start a **During** burst near the enemy’s height. For a **Complete** burst, start earlier so you finish the flip there. The first Shatter chills a fresh target without dealing damage. Use Shatter again while the cyan **CHILL** countdown is visible to detonate it. On a charged jump, grab early and keep the target within 80 px at grip and again 0.65 s later. Release in time to land. Frost Nova can supply the initial chill. Ice Lance leaves enemies unchilled. Check the pulse count on a flip: a fast rotation may only fire once.

**Compare positioning:** In Practice, pass the fixed target with a full jump and an early grab. Try the same line with Flamethrower or Chain Lightning, then with a close burst or Caustic Wake. Move takeoff earlier and later by about one board length. Try a short hop over the target. In a live mission, delay the grab until you reach a flyer’s height. Record whether the effect connects and how much damage it deals. Compare with [the takeoff distances for each attack](OFFENSE_POSITIONING.md#takeoff-distances-by-attack).

**Compare timing:** Use the same approach and jump charge for ten attempts with each attack. Count grabs that both hit and land. Record misses, late releases and damage on failed landings separately. Repeat on the moving target. In a live mission, also note which attacks still deal damage after a projectile interrupts the grab. Compare with the [scripted jump tests](OFFENSE_EXECUTION.md); those tests give early and late inputs equal weight.

[Example: Gorilla adds 4 Power on key 3. Compare the reach of its burst with a ranged flip and see the warning on a replacement.](art/PowerGain.jpg)

**Equip:** Select a spare with **A**, **Enter** or a click. Focus moves to a compatible slot on the rider. The other slots dim and navigation skips them. Move between compatible slots to compare the changes. Select the destination to equip or replace there. **B**, **Esc** or a right-click cancels and returns focus to the original item. You can also quick-equip to the cyan slot with **X / F**, or drag a spare over a slot and drop to confirm.

**Unequip:** Press **LT / Tab** to switch between the grid and the rider. Select a worn item, then choose any **+** in the bag. The grid opens space even when the page is full or the bag is empty. The returned item follows the current sort. Filters that would hide it clear automatically. Empty slots stay empty across saves and loadout changes. You can still jump and grind without modules.

**Inspect:** **RT / R** moves to the inspector. Press it again or use **B / Esc** to return to the item. **LB/RB** or **Q/E** turns pages in a multi-page grid. While choosing a slot or reading the inspector, the same buttons cycle through the visible tabs. With just one page of spares, you can also switch tabs directly from the highlighted spare. On equipped tricks without a comparison, the buttons cycle through sockets. Check the shortcut strip for **Page**, **Tabs** or **Sockets**.

- **Changes** compares rider Power, output, timing, socket effects and effective bonuses before and after the swap. For flips and grabs, output per second divides the technique rating by execution time, excluding the grab hold. Actual damage also depends on which effects fire and hit. Mint marks a gain, including less damage taken. Red marks a loss. Duration changes appear in cyan.
- **Parts** groups the outgoing and incoming contributions by stat. Each heading shows equipped totals before and after the swap, with caps applied to both totals and the net change on the right. In the [full-kit example](art/InventorySwap.jpg), losing Flamethrower (−10%) and adding Blast Furnace (+14%) takes explosion radius from 30% to 34%. Press **Replace** with **Parts** open to keep the breakdown on screen. The heading changes from **Preview** to **Equipped**.
- **Details** keeps all three trick sockets in view: **Start**, **During** and **Complete**. Select a socket to read its effect, quality and rank. Press Down to read the whole trick’s bonuses and scroll longer lists. An [empty socket](art/TrickSockets.jpg) shows a plus sign and **Empty**. Select it to see when it triggers. With Augments unlocked, use **Choose part…** aboard ship to preview an installation.
- **[Combo synergies](COMBO_SYNERGIES.md)** appear as a gold diamond on occasional drops. Search spares for `synergy`. In **Details**, gold rings mark sockets that can gain a bonus. On the ride bar, the gold percentage beside the trick icon shows the largest boost. Hover for each socket's bonus and source. **Next** previews repeat power. In Practice, compare the same trick alone and after its setup.

Select an equipped flip or grab and press **LT / Tab** to link a second key instead of returning it to the bag. You can also click or drag to another numbered slot. **Shared** means another key keeps that module active. Its bonuses count once. Returning a shared trick clears only the selected key. The module returns to the grid when you clear or replace its last binding.

- **Silhouette:** An upward arrow is a jump, sparks over a rail mean grind, a circular arrow means flip, a hand means grab and a bolt in a ring means Ultimate.
- **Minerals:** One mineral fills the icon. Two split it into equal vertical halves, three into thirds. Read left to right in **Start → During → Complete** order, skipping empty sockets and repeated minerals. For example, Lumen / Solar / Solar gives one ivory half and one yellow half. A trick with no parts has a white icon. **Details** names the mineral and effect in each socket. Mint numbers show passive bonuses.
- **Quality:** Read the number on the amber hex bolt: **1** Common, **2** Uncommon, **3** Rare, **4** Epic, **5** Legendary, **6** Unique. **Lv** shows the trick or rider gear level. A star marks a favorite.

The HUD shows up to three live effects or cooldowns; see **Stats → Properties** for the complete list.

[Full-kit example: rail correction, a mixed Varial module and the rider overview](art/RiderConsole.jpg)

Change the filter or sort with Left/Right and press A or Enter to jump to the first match. You can also search spares by name, type, rarity, active, passive, synergy or mineral. The grid displays 20 results per page. **Manage** (L3 / M) protects a selected item with a favorite star or lock and saves five loadouts, including rider gear. Presets reference the actual items; tuning an item changes it in every preset.

**Scrap aboard ship:** Highlight a spare and press **Y / Delete**, right-click it or select **Scrap**. Review the payout and installed parts. The prompt starts on **Cancel**. **X / F** confirms, **B / Esc** cancels, and **A / Enter** activates the highlighted button. Scrapping destroys the item and all installed parts. Starter items, equipped items, favorites, locks, preset items and hosts containing protected parts are safe. **Scrap filtered spares** in Manage includes eligible matches on every page.

**Practice** starts a separate four-segment deck with two harmless targets and a rail line. The damage clock starts on the first hit. [The last two air tricks](art/PracticeTricks.jpg) stay visible after landing. Compare a tap with a hold, check for skipped attacks and try queuing Shatter after Frost Nova. Cast counts include misses. Check the damage meter for hits. Changing gear resets both displays. An equipped Ultimate refills between activations. Esc or the gate returns to the ship. Practice changes, rewards, deaths and clears never enter the campaign.

**Try any trick:** Open **Inventory → Practice** aboard ship, then press **I → [Trick library](art/PracticeLibrary.jpg)**. Pick **Flips**, **Grabs** or **Grinds**. Each has three pages of eight techniques. Turn pages with Q/E or LB/RB to keep the same row highlighted. Search by name or sort by name or base time. Select a sample, then its slot, or use **X / F** to quick-equip. Close Inventory and tap its number for a flip, hold it for a grab, or catch a rail with Shift for a grind. Library samples have empty sockets. Choose **My gear** to compare a trick with your own equipped effects. Unequipping a sample returns it to the library. Compact slots abbreviate some names; the inspector shows the full name.

**Inventory → Race** starts a local two-player time trial on a fixed four-segment course. Press Enter or A for a three-second countdown. Cross the green gate within 120 seconds; jumping over it counts. After P1 finishes, pass the controls and confirm the handoff. P2 races a cyan ghost of P1. The clock shows P1’s finish time beside P2’s elapsed time. The fastest time wins; equal times tie. Esc or Start leaves the match. Both turns use the ship’s equipped kit, with no equipment changes, rewards or penalties.

![Riders together, P1 ahead and P1 flipping above the course](art/GhostRace.jpg)

The replay stores P1’s body, joints and board pose in memory for this match only. The ghost fades near P2 and the marker reads **P1 + P2** when the riders overlap. The marker stays upright through flips. The projection casts no shadows and its board light stays off.

Health bars follow wounded enemies for 2.4 seconds. Damage numbers combine rapid hits and appear above the enemy's status and health. Direct damage appears in white, criticals in gold with an exclamation mark and periodic damage in mineral colors. Cyan marks absorbed damage, salmon marks hull loss and green marks repairs. See the [attack comparisons](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance) for standard and reduced effects.

When a Sentinel or guardian engages, its name and HP appear at the top center. The health bar, wider camera view and combat music stay active through a short retreat or a respawn at the arena beacon. Ride farther back to return to the normal view. **Steady camera and reduce motion** keeps the usual zoom throughout.

Guardians enter phase II at half health. The Crown enters phase III below one third. Marks on the bar show these thresholds. Cargo switches to a total mineral count during the fight. Pause to review the detailed objective and HP. Watch for a transmission at the first region change on a guardian approach. During a strike, get clear of the marked rectangles before the white lines fill. The [sector table](CAMPAIGN_LOOP.md#sectors-and-progression) lists the counters.

**Augment** opens the selected socket at the Augments station. After one clear, unlock modifications, refining and crafting. Press Enter or A on a socket or loose crystal to open a preview. You can also drag a crystal onto an equipped trick. Choose a module and move between triggers to compare effects. Enter or A on a trigger moves focus to the available action. Only **Install** spends an installer. Back returns to the loose part if you kept it, or the updated socket if you installed it.

**Extract** keeps the part and its upgrades. **Salvage** asks for confirmation before destroying the part for one scrap. Craft tools at the Foundry. See [Trick modules](TRICK_SUBMODULES.md#playing-and-balancing-the-first-build) for timing, scaling and caps.

Check **Next** at Augments for the item's next tier and level. The wheel lights the required plasma types. Read **stored / cost** and look for shortages in red. Focus, Triad, Pentad and Convergence each have ten levels. [Chromatic](COMBO_SYNERGIES.md#five-submodule-upgrade-tiers) has no gameplay cap. Record how many successful missions it takes to reach Focus 10 from empty storage; the initial target is 5–8.

The [original properties](MODULE_PROPERTY_POOLS.md) remain available on Ollie and previously rolled items:

- **Ollie:** Launch effects fire on takeoff. Landing effects require a clean floor landing. Breach Kick needs a downward speed of at least 260 px/s.
- **Grind:** Entry bonuses and contact hits apply once per continuous line. Moving faster than 120 px/s builds Overcharge Rail damage. Radiant Edge pulses while moving with the balance marker in the middle half. Corrosive Rail Wake persists for 0.7 seconds after passing a spot.
- **Flip:** Each flip can hit each enemy once. Caustic Slice deals damage over time, Radiant Cutline can hit enemies behind the target, and Void Execution adds damage at half health or below. Quick Reset forgives a nearly finished flip on touchdown.
- **Grab:** Release effects require finishing recovery. Landing effects remain pending until a clean landing; catching a rail or missing the landing clears them. Shock Snap needs at least 120 px/s at release. Repeated releases in one jump trigger one set of landing effects.

Enemy markers: green for acid, blue for chill, purple for increased incoming damage and gold for distraction. Fractional repair accumulates until it restores a whole HP. Salvage effects pull nearby crystals and accelerate magnetic loot. Break effects destroy nearby shock hazards and open loot props.

## Mission discovery

[See the free probe, a paid scan and the landing chart before and after a visit](art/MissionDiscovery.jpg)

1. **Discovery:** Choose a probe tier. The first launch per campaign is free, including Survey and Deep. Further Basic / Survey / Deep launches cost **3 / 6 / 9 scrap**. The first destination is a planet. Later probes can also find abandoned ships and stations.
2. **Missions:** Move left or right to preview a landing. Press **Enter or A on the highlighted card to launch**. Up returns to the destinations list. With a mouse, click a card to preview it and use the launch button below. The [preview](ENVIRONMENT_INVENTORY.md#crew-deck-equipment) shows the landing marker, minerals, biome order, tier and Power range. The mission and exact payout stay hidden until you land.
3. **Land:** Read the discovery notice and top-right HUD. Every mission ends at the gate on the right. A failed or abandoned ride keeps the mission revealed. The same coordinate always gives the same objective. Return visits change the route and cost nothing.
4. **Explore:** Each new area cleared in the current sector advances the campaign once, up to 20. Revisit cleared areas for loot to buy more probes. Use **Find next area** to locate unfinished work. At 20 clears, follow the signal at the sector's first discovery. Its Power can exceed the original survey range and appears on the chart after landing. After travel, close the transmission to return to Discovery.

**Short on scrap:** **Retry** means the mission is known but unfinished. **Revisit** means you have cleared it. If you cannot afford a Basic probe, **Discovery** focuses a shortcut back to a free landing. A known Extraction awards at least five scrap. If your next engine upgrade would leave too little for a probe, the Bridge warns you before travel. You can still depart and earn scrap at an earlier destination.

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
| Courier | Deliver the case within the time trial limit plus 20 seconds. Each hit through the shield reduces the five-scrap tip by one, down to zero. |
| Freestyle | Score 5–9 points from clean landings. Each aerial trick is worth one, with one extra point per perfect landing. |
| Rail rush | Grind 480–800 px in total. You can switch rails or stop between grinds. |
| Escape | Stay ahead of the shockwave. It starts 12 seconds behind and reaches the gate at the deadline. |

Crossing the green gate on the ground or in the air banks cargo and the mission payout once. Results show your ride time, personal best, longest landed combo and perfect landings. If you pass a required target or miss a quota, press **E** near the locked gate. You return to the first remaining mark, the long grind line for Rail rush, or the route start for other tasks. The return sets a new respawn point and rearms later beacons. Health, cargo, task progress, spent events and loot persist; the timer keeps running.

Hull and ollie upgrades cost 4, 7, 10, 13, then 16 salvage, spending scrap first and the most abundant minerals next. Hull adds 10 base HP per campaign level (one HP in the full-kit fixture). The ollie module adds 16 px/s per level to ground and rail takeoffs.

## Route events

The 12-segment opening extraction introduces a ravine with a high rail, a gap and Lockdown on segments 3, 6 and 10. Full missions place two distinct events on segment 6 and the fifth segment from the end. Siege always includes Lockdown. Hunt, Recovery, Miniboss and Vault can roll it. Timed missions skip it. Rail rush and Freestyle include the matching challenge, Salvage and Salvage rush include Crystal run, and Courier, Time trial and Escape include Relay. The top-center panel tracks event progress independently of the mission.

**Lockdown:** A red force field closes around the rider and one wave spawns inside. The dome curves overhead, so you can ride the middle rail and jump off it to attack. Clear the whole wave to release the field and earn scrap. Waiting it out won’t open the dome. If Ren is destroyed, the field, remaining wave and its shots disappear immediately. Normal cargo loss and checkpoint recovery apply. The mission countdown pauses while the dome is up.

**Bonus events:** Finish before the cyan gate. You can ride past a challenge or turn back within its segment to try a missed jump again. Leaving the segment, running out of time or getting destroyed ends the attempt. Each event activates once per run, including after a respawn.

[See the dome, parkour rings, grind line, damage challenge and freestyle course](art/RouteEvents.jpg)

| Event | Goal | Scrap |
| --- | --- | --- |
| Lockdown | Defeat two Scrap Springers in the opener. On full missions, defeat a Springer and the local ground and flying enemies. | 4 opening, 5 full |
| Parkour | Jump through all three cyan rings. Charge on the flat stretches and release before each dip. Each ring counts once. | 2 |
| Grind line | Cover 480 px in one continuous grind. Jump early and hold **Shift** as you descend onto the long rail. Leaving it resets the distance. | 2 |
| Damage rush | Deal the displayed damage to the two armored heavies within ten seconds. Damage to either counts, including periodic hits. The target is 30 HP at mission power 100 and scales with power. | 2 |
| Freestyle | Land three aerial tricks cleanly. Chain tricks or spread them over several jumps. The gold pad gives extra airtime. | 2 |
| Relay | Reach the cyan gate in 4.6 seconds. | 2 |
| Crystal run | Collect four of six minerals before the gate. | 2 |
| Intercept | Defeat two of three drones within ten seconds before passing the gate. | 2 |

Run `godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/EventSmoke.gd -- --mission-smoke --campaign` and require `EVENT SMOKE PASSED` with no errors. The test clears the opener with starter flips and damage immunity. A test-only timed route checks death, release, shot cleanup, repeat visits and every bonus, using scripted hits for combat and riding inputs for jumps, tricks and balance. The separate `RouteSmoke --ride` traversal test clears the dome enemies by script.

## Route generation and encounters

- Standard routes contain 18–22 segments of 1,280 px, increasing by one per tier. The target average is at most 2:30 including combat. Downhill acceleration stops adding speed at 1.6× ground speed. Green pads refresh the boost and add horizontal speed up to their multiplier.
- Each landing area keeps its own order of two or three biomes, drawn from the destination's geography. Ships and stations use industrial and abandoned station sections. Planet routes include hills → jungle → ruins or mountains → caves → underwater. Underwater uses the normal hoverboard controls. Transition segments announce the region, blend the sky and deck and have no new enemy spawns.
- Ten shared layouts include flat connectors, ramps, split platforms, half-pipes and gaps with rail crossings. Each biome adds a distinct terrain profile, its reverse and its vertical inversion, with rails following the terrain. The generator aligns floor heights and limits elevation drift.
- Each full mission has a pair of caches on a grind route. Take the upper rail for two secondary minerals and three scrap or stay low for two primary minerals. Taking either removes both. Magnets leave them in place. Mineral missions also have elevated double pickups and enough ordinary pickups to meet the quota without caches.
- Routes with room for a second challenge near extraction can link Spillway → Roller Exit or Viaduct → Drop Steps. Launch Catch uses a gold pad to reach an overhead rail. Pump Track has short, separated grinds. Split Bowl offers a high shortcut above a lower rail chain. Kicker pairs a speed pad and uphill takeoff with an elevated catch. Missing a transfer leaves a continuous lower deck.
- Full missions draw from five gap crossings: the introductory rail gap, a raised landing, two jumps with a recharge island, a 510 px cable crossing or a long jump to a lower shelf. Jump onto the cable with Shift held and use left/right to balance. Gold stripes mark takeoff and cyan marks the landing. Crossings offer a mineral reward and omit enemy and hazard spawns.
- Look for a fine amber edge and paired marks at each end of a [grindable surface](ENVIRONMENT_INVENTORY.md#grind-surfaces). Enable **Highlight rails** for a stronger outline. Red stripes warn of wear. Connected worn lines share strain and collapse after 1.1 seconds of cumulative contact. They repair after four seconds. Fallen pieces cannot catch the board.
- Watch for [dynamic passages](ENVIRONMENT_INVENTORY.md#dynamic-passages): falls, freight lifts, gravity inverters, phase gates and trapdoors.
- Standard planet missions have a three-tile descent in the first biome, with shorter terrain profiles in later biomes. Hills have short rollers, dunes have wider crests and snow peaks have the steepest sustained grade. The curve begins and ends level, with no forced launches, rails, traps or enemy spawns along its 3,840 px length. Release the direction key to coast or charge a jump for tricks. The existing 2D simulation and the smooth-shaded 3D mesh use the same height samples every 8 px.
- Tricking previously had no offensive contact handler. `EnemyBase` now checks the rider's trick and grind state on entry and defers damage until after the physics callback. Unstable rails increase balance noise because the current grind controller derives speed from entry momentum.
- `MissionView3D` maps `(x, y)` to `(x, -y, z)` and follows the rider with a tilted orthographic camera. [Cliffs and piers](ENVIRONMENT_INVENTORY.md#ground-faces-and-catwalks) follow the terrain profile and deck undersides. Only the marked rail and gameplay surfaces catch the board. The trick controller owns the board pivot and landing angle. `RiderModel` adds suspension travel around that pivot. Menus and HUD remain on the canvas.
- `MobRoster` defines 86 species: six shared and eight per biome. Each biome has two regular ground and two airborne variants, a slow armored heavy, a fast runner, a pack of four ground pouncers and a flock of three diving flyers. The shared **Siege Walker** lobs a mortar at your last position. Move out from under the **Storm Carrier** before it drops a fan of shots.
- Approach the same pack at different speeds. Watch for runners braking or surging, separate flight heights and changes of direction between attacks. A jumping enemy picks its landing as the warning begins. A diver commits to the red line. Dodge after the warning and check that the attack follows the promised path.
- Extra encounters rotate through these five options (the two shared heavies alternate in the fifth slot). They use spare space starting on the third tile, at least two tiles apart unless enemy density reaches 1.4. Traversal, transition, downhill and final tiles are excluded. At mission power 100, heavies have 90 HP, runners 18 and pack members 6 each. Time a Frost Nova or Blast Furnace as you reach the middle of a pack, before it scatters. Extra kills count for Recovery. Hunt requires marked enemies.

## Ride diagnostics

Build with `dotnet build` and use the Godot 4.6 .NET debug executable from the project root. Both flags are optional:

- `godot --path . -- --ride-debug` starts the usual menu and shows live frame timing, physics, draw calls, route, movement and combat data during a ride. F3 toggles the panel unless bound to a game action. This flag alone writes no diagnostics.
- Add `--ride-log` to record locally. Used alone, it starts with the panel hidden. It replaces `user://last-launch.json` with a copy of the campaign and launch inputs at mission start and appends a summary to `user://rides.jsonl` at extraction, timeout or scene exit. These files stay on the machine. Delete them to clear them; the log has no automatic size limit.

Seeds are decimal strings to preserve signed 64-bit values. `Sector` and `Area` are one-based (area 5 is the signal, 0 indicates no campaign coordinate). `FirstVisit`, `CampaignObjective` and `Retraces` distinguish new landings, progression and returns from locked gates. Speed uses absolute horizontal velocity; distance integrates sampled velocity. `GrindDistance` sums actual movement along rails, including transfers, using the same measurement as Rail rush. Ride time excludes inventory and pause time. `Received` counts actual hull loss. `ScrapFound` and `MineralsFound` include pickups later lost on death.

`Tricks` records flips and grabs by numbered slot used, including separate counts for shared bindings. Each entry has the name, level, execution seconds excluding grab hold, socket IDs by trigger, attempts and completions. `Holds` counts established grips, including interrupted ones. `HoldSeconds` sums active grip time across attempts, excluding reach and release. `DuringAttacks` counts offensive casts from the During socket, including misses. For contact attacks it counts each new enemy touched per trick. Completing a trick does not guarantee an attack hit or a safe landing.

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

Run again with `--starter` appended. Require `KEEPER SMOKE PASSED` on each run. Both pilots use Kickflip and Nose grab. The test settles the first 20 areas by script with five collected minerals per clear, then launches the signal through the Bridge. The default pilot spends the proceeds on hull 5, core 1, reactor 4 and armor 4. The starter pilot skips those purchases. Both ride the full guardian route with normal damage and the same input rules as [FirstFlightSmoke](#first-hour-playtest). See the [checkpoint comparison](SIMULATION.md#scrap-keeper).

To ride all six guardian missions, use `--quit-after 96000` and append `--all-guardians` to the default command. The test pays for travel, settles each sector's ordinary areas by script, buys upgrades and reloads the save before following each signal. Reactor and armor reach levels 4, 6, 8, 9, 10 and 11 respectively. The pilot keeps the two introductory attacks throughout and leaves the Ultimate unused.

To [compare earned flips](SIMULATION.md#earned-flips), repeat the same survey with `--compare-flips` and then `--ranged-flips`. For six sectors, allow `--quit-after 180000`. Both use the ship's **Flips → Power gain** list. The second searches for `ranged` first. If the top flip raises Power, the pilot equips it on key 3, uses it in the arena and still follows with Nose grab. The pilot restores the original bindings from a preset before the next survey so that equipment cannot change future Power bands. Check `Seed`, `DestinationSeed`, `Power` and `Boss.MaxHealth` across the three runs.

For an [input comparison](SIMULATION.md#guardian-inputs), use one of these options per run, again restoring the original bindings between sectors:

- `--close-flips` takes the same flip as `--compare-flips`. The pilot steers toward the guardian while charging and starts the trick later in the ascent.
- `--tap-grabs` and `--hold-grabs` both select the highest positive **Power gain** under **Hold attacks**. Tap releases key 3 before grip. Hold keeps it down into descent. Both queue Nose grab on key 2. Compare the name, level, duration and sockets on key 3 as well as rider Power. If there is no upgrade, both use the baseline combo.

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

### Crowded combat at 1080p

```sh
godot --path . --windowed --fixed-fps 60 --script res://tools/EffectBenchmark.gd -- --mission-smoke --1080p
```

The ride benchmark repeats a starter flip against raiders. This separate [staged volley](art/EffectVolley.jpg) holds Ren and six targets in place on an industrial deck. Every 15 ticks it launches five types of hostile round and, eight ticks later, hits the targets with all six minerals. Three blasts go off every 18 ticks. The camera, projectiles, debris, lights and smoke update in the live mission. Each of three passes warms up for 60 ticks and samples 240 real frame intervals. Run it separately from other tests and require `EFFECT BENCHMARK PASSED` with no engine or script errors.

On the same RTX 4070 at 1920×1080, 100% render scale and 4× MSAA, the original textured effects measured 7.79–8.70 ms median, 9.51–12.05 ms p95 and 10.93–13.11 ms p99 over three passes, with a peak of 367 draw calls.

With the new lighting, shadows and armor damage, two runs gave the following frame times. Each cell lists the three passes in order, in milliseconds.

| Run | Median | p95 | p99 | Peak draw calls |
|---|---|---|---|---:|
| First | 4.65 / 5.12 / 5.29 | 6.05 / 11.15 / 8.10 | 6.73 / 22.35 / 14.74 | 311 |
| Repeat | 5.01 / 5.41 / 4.95 | 6.50 / 6.97 / 7.14 | 7.04 / 7.94 / 8.80 | 311 |

The second pass exceeded the 16.67 ms frame budget for 60 fps at p99. This did not recur in the repeat run. All six passes peaked at 23 hostile rounds, ended with all 96 smoke plumes in use and cleared every round, impact and plume within 156 ticks after firing stopped. The first pass saves `user://smoke-effect-volley.png`. Run `combat_gallery()` after the [other combat captures](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance) to refresh the image.

With the movement and defensive hit changes and the HUD from `caef26e`, six passes measured 5.23–5.83 ms median, 7.12–8.16 ms p95 and 8.88–12.72 ms p99. Draw calls peaked at 317. Three further passes with the Overdrive HUD measured 6.33–8.48 ms median, 9.10–11.09 ms p95 and 9.98–12.69 ms p99, with 361 peak draws. The same 23-round peak, 96-plume limit and cleanup checks held. This fixture uses God Mode and measures the crowded scene. `DefenseSmoke.gd` separately checks shield hits during a grab and a grind.

These timings cover one machine. Simultaneous Ultimates and tricks, lower-end hardware and resolutions above 1080p still need separate performance checks.

## Verification and remaining playtests

Use the [windowed audio tests](SFX_PLAN.md#recording-the-game-mix) to check listening presets, radio, opening, first ride, inventory and the Keeper warning. `AcousticsSmoke` checks all ten biome profiles, a border in both directions, ground and air sources, handoffs, terrain, Doppler and pause. Its recording mode also measures left/right separation. `FieldAudioSmoke` checks landings, fast travel, rail joints, near misses, enemy reactions, six guardian introductions and stationary sound sources in all ten biomes.

`MixSmoke` checks the 18 offensive sockets, shell materials, armor wear, criticals, board feedback, ship and passage acoustics. Add `--long-mix` for 50 encounters across the five presets or `--long-grind` for 40 downhill grinds. Windowed `MotionSmoke` checks a charging drone through pause, retreat and rearming. `SocketSmoke --all-effects` checks the sustained beam, flame and Overclock layers. `SectorSmoke --campaign` covers the guardian sounds and final dock latches. Headless runs skip playback.

`GhostSmoke --campaign` rides both turns, checks the overlap fade, the recorded pack and finger motion through a flip and a left-right reversal, checks the winner after delaying P2 and compares the save before and after. For the gallery, run `GhostSmoke.gd` in a 16:9 window at `--fixed-fps 60` with `-- --mission-smoke --campaign`, then `python -B -c "from tools.CharacterGallery import ghost_gallery; ghost_gallery()"`. `MenuSmoke` advances and skips the prologue. `CampaignSmoke` checks the contract milestones and prestige archive, and `SectorSmoke` checks the final message on the results screen.

`MenuSmoke.gd -- --mission-smoke --menu-preview` cycles all four designs and checks button bounds, return focus, settings tabs, pending edits, quick Apply, arrow choices, mouse list cancellation and remapped inventory and stats shortcuts. It uses mouse, keyboard and simulated controller input. Windowed comparisons use 960×540. Add `--1080p` and run `python -B -c "from tools.CharacterGallery import menu_gallery; menu_gallery()"` to refresh the [menu previews](#menu-design-previews-debug-only).

To refresh the [Overdrive gallery](art/Overdrive.jpg), run `MenuSmoke.gd`, `CampaignSmoke.gd` and `UiSmoke.gd` sequentially with `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p`. Append `--menu-preview` for Menu and `--campaign` for Campaign. Use `--540p` in place of `--1080p` to check the smallest window. Then run `python -B -c "from tools.CharacterGallery import overdrive_gallery; overdrive_gallery()"`. The inventory and rail images use the full-kit test save.

For the [landing chart example](art/MissionDiscovery.jpg), run `DiscoverySmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --1080p`, then `python -B -c "from tools.CharacterGallery import discovery_gallery; discovery_gallery()"`. All six frames come from the same campaign. The second destination and its hidden assignments vary by run.

For the [Power comparison](art/PowerGain.jpg), run [FirstFlightSmoke](#first-hour-playtest) with seed 736 and then [KeeperSmoke](#first-guardian-comparison) with seed 731 and `--ranged-flips`. For both commands, replace `--headless` with `--windowed` and append `--540p`. Then run `python -B -c "from tools.CharacterGallery import power_gallery; power_gallery()"`.

For [grab timing and Shatter](art/PracticeTricks.jpg), run `PracticeSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --540p`, then `python -B -c "from tools.CharacterGallery import practice_gallery; practice_gallery()"`.

`SectorSmoke --campaign` checks protected sales, preset reload, controller input, all nine Practice library pages, temporary bindings, save isolation, five Rust Belt probes, 20 first clears, the guardian signal, travel and all six guardian arenas. It checks the approach messages, attack warnings and finale layout. Windowed runs check scenery against both gantries and the full swing of the entrance hoist on each route. The test supplies quota items, trick and grind credit and defeats enemies by script. Human playtesting is still needed for route difficulty, attack readability, controller comfort and music mix.

`RidingSmoke` checks jump buffering, landing compression and rebound, dust, a moving perfect landing, camera lead and a descending rail catch. It tests releasing A inside and outside the edge window, pressing A for a trick just after riding off an edge, and restoring full power on the first frame off a rail that ends on the floor. Run windowed to check that the two wake ribbons stay connected through takeoff and save `smoke-perfect.png` and `smoke-edge-jump.png`. In ride logs, `PerfectLandings` is a subset of `CleanLandings`.

For the inventory and HUD examples, run `UiSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --4k`, then run `python -B -c "from tools.CharacterGallery import console_gallery; console_gallery()"`. The test adds spare modules, a loose submodule and an installer to the isolated full-kit save.

`dotnet run --project tools/LogicTests` exercises the shared trick sequence and effect timers without Godot. The runner also invokes `ReplaySmoke` with `--mission-smoke --campaign --ride-debug --ride-log` to compare regenerated layouts, check F3 and verify recorded actions, grip time, delayed damage and one contact per enemy per trick. Release exports exclude the C# smoke fixtures.

Run `pwsh -File tools/RunTests.ps1` for the build, rider logic, 45 sequential Godot checks and 20,000 simulated campaigns. The runner checks success markers and engine errors because a Godot assertion can exit with code zero. `SaveSmoke` checks migration of controls and four-key loadouts, then intentionally blocks writes to the isolated slot and emits save warnings. `TutorialSmoke` verifies prompts, repeat power, audio resources and first Grab equipment. It compares Ice Lance damage on consecutive jumps using a fresh A press in midair and a keyboard trick queued during the jump charge. Run it windowed to check the blue light, the music lead after a landing and the screenshots.

Run scripts sequentially. `--mission-smoke` isolates saves and settings and normally selects the full-kit fixture. Add `--campaign` for the campaign, save, tutorial and event tests. For example:

```sh
godot --headless --fixed-fps 60 --script res://tools/CampaignSmoke.gd -- --mission-smoke --campaign
```

| Scripts in `tools/` | Arguments after `--` | Coverage |
| --- | --- | --- |
| `DiscoverySmoke.gd` | `--mission-smoke --campaign` | Mission pool coverage, first probe, tier costs, canceled launches, chart migration, shoulder navigation, focus restoration, direct keyboard and simulated controller launches, saved reveals, free retries, first installation and funding probes after spending the last scrap on an installer or travel |
| `FirstFlightSmoke.gd` | `--mission-smoke --campaign --ride-log --survey-seed=736`, then `738` | Normal-damage opening and paid rides. Open Inventory from Results, quick-equip Nose grab and check Ice Lance and Chain Lightning against the Sentinel. The second seed tests timed extraction. Allow 20,000 frames each. |
| `KeeperSmoke.gd` | `--mission-smoke --campaign --ride-log --survey-seed=731` with each of `--starter`, `--all-guardians`, `--compare-flips`, `--ranged-flips`, `--close-flips`, `--tap-grabs`, `--hold-grabs` | [First guardian comparison](#first-guardian-comparison), six baseline guardian rides, earned flips, approach timing and held grabs. Allow 16,000 frames for one ride or 96,000 for the baseline sweep. |
| `PracticeSmoke.gd` | `--mission-smoke --campaign` | Test equipment in an isolated slot: grab filtering, tuned reach and release, beam casts after taps and holds, late release, Shatter with and without Frost Nova, meter reset and unchanged save. |
| `OffenseSmoke.gd` | `--mission-smoke --campaign` | [Compare all 18 attacks](SIMULATION.md#offensive-ability-checks) in a live mission. Checks relay order and cover, range, speed, holds, enemy HP thresholds, delayed blasts, acid crossings, moving slopes and cleanup. Compare early and delayed grabs on the same jump, then check successful, interrupted and late-release Shatter jumps. Require `OFFENSE SMOKE PASSED`. |
| `OffenseBenchmark.gd` | `--mission-smoke --campaign`, optional `--center` | [Run the situational benchmark](SIMULATION.md#situational-benchmark) separately, headless at 60 Hz. Compare all 18 attacks in [48 controlled encounters](OFFENSE_BALANCE.md), including partial cover, changes of direction and campaign HP thresholds. |
| `OffenseBenchmark.gd` | `--mission-smoke --campaign --positioning`, optional `--center` | [Measure positioning difficulty](SIMULATION.md#positioning-difficulty). Vary takeoff by 15 px across five target setups. Compare reach and damage when coasting, delaying, steering and shortening a jump in the [positioning report](OFFENSE_POSITIONING.md). |
| `OffenseBenchmark.gd` | `--mission-smoke --campaign --execution`, optional `--center` | [Measure execution difficulty](SIMULATION.md#execution-difficulty) in 16 normal-gravity encounters. Vary the approach, grab timing and release. Check actual damage, completed landings and projectile interruptions in the [jump report](OFFENSE_EXECUTION.md). |
| `CampaignSmoke.gd`, `EventSmoke.gd`, `SaveSmoke.gd`, `TutorialSmoke.gd` | `--mission-smoke --campaign` | Opening, extraction totals, station navigation, destination choices, prestige, events, write failures and onboarding |
| `GearSmoke.gd` | `--mission-smoke --campaign` | Uses staged items to check previews, quick equip, drag-and-drop, removal, presets and save reload. Checks all three drops, labels, mid-flip swaps, loose parts, failure and extraction. Run windowed with `--fixed-fps 60` and `--1080p` after the campaign flag for the shader checks and [gallery](art/RiderGear.jpg), then run `python -B -c "from tools.CharacterGallery import gear_gallery; gear_gallery()"`. Require `GEAR SMOKE PASSED`. |
| `MenuSmoke.gd` | `--mission-smoke --keep-menu`, then `--mission-smoke --verify-menu` | Saves and settings across restarts |
| `UiSmoke.gd` | `--mission-smoke` | Full-kit inventory, simulated stick, trigger and D-pad input, compatible destinations, cancellation, Scrap prompts, comparison tabs, quick equip, search, Manage, pointer previews, shared bindings, caps, loose part previews, installation, salvage cancellation, stat tabs, mid-ride equipment changes, hull warnings and rail correction. Checks that scrolling keeps the selected destination and stops behind a dialog. Windowed runs check the rendered mineral stripes, including repeated minerals and an empty middle socket. Default 960×540; add `--1080p` or `--4k` for higher resolutions. |
| `ShipSmoke.gd`, `MobSmoke.gd` | `--mission-smoke` | Ship stations, a midair flip with effects and lighting, Reduced Motion, expedition indicators and both upgrade meters. Windowed ship runs supply the [crew deck gallery](ENVIRONMENT_INVENTORY.md#crew-deck-equipment). Allow 10,000 frames for MobSmoke. It checks all 86 species at the end of each attack, before recovery movement can obscure the distance traveled. An interrupted attack checks that the optic clears immediately as the chassis settles. Other checks cover shell materials, pack spacing, HP and collision sizes. Windowed runs save `smoke-packs.png`. |
| `TechniqueSmoke.gd` | `--mission-smoke` | All 72 forms, compact names, suspension travel into flips, arm movement, grip contact and casting through one- and two-handed reversals, steering jets, balance and rail clearance on flat, uphill and downhill lines. Use `--1080p` in a window for the pose galleries. |
| `LightingSmoke.gd` | `--mission-smoke` | Checks rail light alignment, ricochets, pickup lights, raider foot placement, shared paint, temporary damage and accessibility settings. Add `--1080p` in a window to check shadows from Ren, a crate and a raider, spark filaments on hits and grinds, bloom, Flamethrower, impact lighting and cooled paint. Add `--motion` for the [half-speed close-ups](ENVIRONMENT_INVENTORY.md#mission-lighting). |
| `MotionSmoke.gd` | `--mission-smoke` | Rider and enemy reversals, changing direction mid-turn, idle facing, free jumps, deck travel, pack and finger motion, landing, directional knockback, ground contact during a fall, heavy and rooted enemies, repeated hits, recovery, pounces, dives, scout paths and rotor attachment, and two raider swings. Checks burst timing, interruption and both accessibility switches. Add `--1080p --motion` in a window for the [turns](art/Turning.jpg), [movement](art/MovementPlayback.webp) and [burst](art/BurstPlayback.webp) clips. |
| `DefenseSmoke.gd` | `--mission-smoke` | Fires live rounds from both sides during a grab. Checks blocks, near misses, reflection, breakthrough damage, Safety Net, a held Mirror Coil over Hardlight, cooldowns, both accessibility switches and impacts on a moving rail. Compares contact with projectile hits for Phase Skin, held Kiln Plating and passive resistance. Add `--1080p --motion` in a window for the [defense clips](art/DefensePlayback.webp). |
| `CombatArtSmoke.gd` | `--mission-smoke` | Mission paint, armor wear, five projectile paths, reversal, six elemental hits, opposing knockback, recoil and return, light limits and both accessibility switches independently. An 18-blast stress case checks cleanup. Windowed runs check that detached panels keep their markings, then check the shared texture, visibility, plume rise and 96-puff cap. Add `--motion` for the [impact playback](ENVIRONMENT_INVENTORY.md#combat-at-ride-distance). |
| `MobGallery.gd` | `--mission-smoke --1080p` | Windowed fixture for 19 body types and the [robot paint comparison](ENVIRONMENT_INVENTORY.md#robot-paint-templates). Checks wheel, fan, claw and tail pivots, Reduced Motion and reuse of fittings within each palette. |
| `ModelTurntable.gd` | `--mission-smoke --1080p` | Checks Ren’s shoulder alignment and stance, paired enemy optics and weapon pod positions. Windowed runs also check the shared armor textures and markings. Capture [ten views of the mission models](ENVIRONMENT_INVENTORY.md#3d-model-prompts-and-review), or add `--closeup` for larger views of Ren, the raider, gunner, cannon, beast and beetle. |
| `RespawnSmoke.gd`, `RecoverySmoke.gd` | `--mission-smoke` | Cargo penalties, beacons and failed landings. Respawn clears random containers near the starting point so the cargo sample stays at four minerals and five scrap before destruction. It checks both accessibility options, trap suppression, pad dimensions, container materials, ore clusters, extraction bolts and debris cleanup. Run windowed to check the beam at the top edge and capture the [route comparison](ENVIRONMENT_INVENTORY.md#route-signals-and-patrols). |
| `SalvageSmoke.gd` | `--mission-smoke` | Magnetic pull, direct collection, single credit, discarded pickups, pack alignment during a flip, inventory pause, both accessibility options and all three breakable types. Run windowed with `--1080p` to check the beam at riding distance. Add `--motion` for the [salvage close-ups](ENVIRONMENT_INVENTORY.md#salvage-and-pickups). |
| `DownhillSmoke.gd` | `--mission-smoke` | Ground contact, steady background layers, skyline travel and vertical beam alignment during a fast descent. The test moves one beacon onto each slope. Add `--1080p --motion` here and in Respawn for the [signal playback](art/SignalPlayback.webp). |
| `PassageSmoke.gd`, `EnvironmentSmoke.gd`, `WeatherSmoke.gd` | `--mission-smoke` | Transfers, deck geometry, material layers, wildlife motion, vehicle batches, weather and reflected combat lighting on wet metal. See [windowed checks](ENVIRONMENT_INVENTORY.md#verification-and-replacement). |

```sh
dotnet build
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/MissionSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 1800 --script res://tools/TrickSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/TechniqueSmoke.gd -- --mission-smoke
godot --windowed --fixed-fps 60 --quit-after 1500 --script res://tools/LightingSmoke.gd -- --mission-smoke --1080p
godot --headless --fixed-fps 60 --quit-after 9000 --script res://tools/SocketSmoke.gd -- --mission-smoke --all-effects
godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/OffenseSmoke.gd -- --mission-smoke --campaign
godot --headless --fixed-fps 60 --quit-after 5000 --script res://tools/SynergySmoke.gd -- --mission-smoke --campaign

godot --headless --fixed-fps 60 --quit-after 4000 --script res://tools/RouteSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 37000 --script res://tools/RouteSmoke.gd -- --mission-smoke --ride

godot --headless --fixed-fps 60 --quit-after 7000 --script res://tools/DownhillSmoke.gd -- --mission-smoke

godot --headless --fixed-fps 60 --quit-after 10000 --script res://tools/CrossingSmoke.gd -- --mission-smoke
```

`RouteSmoke` checks 1,000 route plans, probes both sides of deck joins in live missions and exercises all 15 objectives. It uses positioning and scripted damage, collects real mineral pickups and sends riding inputs for Freestyle and Rail rush. In Vault it defeats the Sentinel first, returns from the locked gate twice and rides to each key without jumping. The gate must stay locked until the second pickup. It also checks both cache choices, checkpoint reactivation, simultaneous rider and boss death, airborne extraction, timeout and the shockwave. At the guardian checkpoint it checks cargo loss, phase retention, attack range, camera and HUD behavior. A windowed run also checks music tempo and captures `smoke-guardian-respawn.png`. The separate `--ride` mode rides right, charges jumps and balances on long crossings with damage disabled. Require `ROUTE SMOKE PASSED` for each run.

To repeat the Vault check on 180 layouts, run the optional sweep separately. It includes split decks and routes where a randomly placed launch pad used to send the rider over a key. Require 180 `Completed scenario 9` lines and `ROUTE SMOKE PASSED`.

```sh
godot --headless --fixed-fps 60 --quit-after 128000 --script res://tools/RouteSmoke.gd -- --mission-smoke --survey-seed=745 --vault-sweep
```

For the [arena checkpoint comparison](art/ArenaCheckpoint.jpg), run `RouteSmoke.gd` with `--windowed --fixed-fps 60` and `-- --mission-smoke --540p`, then `python -B -c "from tools.CharacterGallery import arena_gallery; arena_gallery()"`. Run the gallery command before another windowed sector test replaces the guardian capture. These two frames use the full-kit test's health values.

`CrossingSmoke` deliberately misses the first jump before any beacon, checks the return to spawn, repositions for the rail approach and rides all five crossings at 1.05× gravity. It checks transfers and lower routes in [all ten biomes](art/GrindLines.jpg). The windowed test verifies the outlines of five rock openings across four of those layouts, including both sides of the recharge island. It checks the rail joints, matching strand ends and clearance beneath the grind line, including the tops of upright supports on slopes. It also photographs [all 16 grind profiles](art/GrindSurfaces.jpg). Require `CROSSING SMOKE PASSED`.

`DownhillSmoke` rides descents in Hills, Desert, Mountain and Jungle and checks acceleration, distance and continuous ground contact through both internal seams. Omit `--headless` to compare each 8 px trail sample against the mesh, check the separation between the near ridge, passing traffic and more distant scenery, and capture the [four descents](art/Terrain.jpg). Require `DOWNHILL SMOKE PASSED`.

For a windowed check of [all nine planetary descents](art/Trails.jpg), include `--all-biomes`. This adds Caves, Underwater, Ruins, City and Industrial. The last four start the test ride at the end of the approach deck. The station itinerary has no downhill run. The [checkpoint comparison](art/BeaconViews.jpg) shows the beam 23 frames after activation in each region.

```sh
godot --windowed --fixed-fps 60 --quit-after 17000 --script res://tools/DownhillSmoke.gd -- --mission-smoke --1080p --all-biomes
python -B -c "from tools.CharacterGallery import beacon_gallery; beacon_gallery()"
```

Require `MISSION SMOKE PASSED` with no script or engine errors. The script resets `user://mission-smoke.json`. Omit `--headless` for screenshots in `user://`. It exercises probe and launch, pause, movement, rail entry, contact combat, jump, fall recovery, pickups, extraction, purchases, upgraded takeoff, death and saved totals. It moves actors into position for some checks and injects scrap to exercise spending. It does not prove every generated route can be cleared by hand.

The mission test also checks starter trick hits, protection, a two-trick chain, Ultimate charging, enemy warnings, burst fire, self-destruction, gear selection and save reload. Run the tests sequentially because they share the isolated save. Require `TRICK SMOKE PASSED` for the legacy property checks, 512 item rolls and six fixed loadouts. `TechniqueSmoke` requires `TECHNIQUE SMOKE PASSED`. `SocketSmoke` requires `ALL EFFECTS DISPATCHED` and `SOCKET SMOKE PASSED`. It checks catalog rolls and reload, workshop transactions, legacy migration, grab channeling, grind exit, simultaneous Ultimate and grab, Heat Screen interception, Smelter tagging, Cryo Lock suppression and dispatch of each active through all three slots. Windowed runs also check the eight shader brushes, the alignment of aimed casts with Ren's palm and the center of Heat Screen's flash against the intercepted round. Dispatch coverage does not verify every effect magnitude or environmental interaction.

For a quick check of [rider gear](RIDER_GEAR.md), run `TrickSmoke.gd` with `--mission-smoke --catalog-only`. It checks the 110 passives, mineral pools before and after the Ultimate unlock, quality rolls, drop rates, trick timing and Attunement. Require `SUBMODULE CATALOG PASSED`. `SocketSmoke` includes these checks in the full suite.

`SynergySmoke` checks recipes around all six wheel positions, old ranks, large prices, atomic spending, eligibility, all 15 trick and Ollie patterns and shared bindings. The test slot contains deterministic gear. The ride checks a queued grab, damage, shields, mitigation limits, grace, repeat power, timeout, interruption, a transfer between two rails and independent Ultimate output. Require `SYNERGY SMOKE PASSED`. Headless runs also measure Blast Lift and Salvage Magnet and require `ALL BOOSTED EFFECTS DISPATCHED` for the 72 actives with two stacked bonuses. Windowed runs save `user://smoke-synergy-{bag,wheel,ride}.png`.

Playtest wide gaps, steep rail transitions and late checkpoints across tiers. Check if jump charge, landing tolerance, hazards and drone fire are readable at speed. Try a two-handed grab during an Ultimate, then switch to a slide on a worn line. Check that the grip, strike direction and balance prompt remain legible against rain and bright scenery.

### Windows release check

Run the [Windows export script](../README.md#package-for-windows-x64) separately from smoke tests. It stages the runtime directories, builds C#, imports assets and exports with a temporary preset. A headless editor warning about `RendererDummy` preview textures at shutdown after `savepack` is reported separately. Game errors fail verification.

For one headless launch the script attaches `PackageSmoke.gd` through a temporary `override.cfg`. It checks the release binary, title scene, Bridge, first free probe, unknown area 03 and landing notification. It moves the rider to the gate for an airborne extraction, reloads the isolated campaign, finds Nose grab with the **Ranged** filter, checks its tap cue, timing and range, then equips it. It buys a second Basic probe for three scrap, abandons area 04, reloads again and checks that only that area reveals its mission. A free retry must keep the same objective and bindings, increment visits and leave scrap and campaign progress unchanged.

The package includes Godot's license and third-party notices, the game and font licenses, and notices for the bundled .NET runtime. The script requires `PACKAGE SMOKE PASSED`, removes the override and copies the verified directory to the destination. Test normal startup, graphics, controls and sound on a second machine before distribution.
