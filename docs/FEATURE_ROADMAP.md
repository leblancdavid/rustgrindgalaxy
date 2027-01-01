# 3D development roadmap

The [3D campaign](../README.md) is the sole development target. Use this checklist to decide what to verify when a system changes.

| Implemented | Remaining checks |
| --- | --- |
| Title, pause, three slots, shared settings and scalable menus | Verify save replacement, restart, rebinding and readability at smaller window sizes. |
| [Shaft Nine](GAMEPLAY_REVIEW.md#shaft-nine), Ren’s playable search for his family and automatic transfer to the ship | Watch someone learn on the lower path, then try the high rails, wall kick and wall grind. Check that the story clues make sense with sound off. |
| Rideable ship, five stations, industry, upgrades, guardians and prestige | Compare new campaigns with migrated saves. Check spending and unlock timing against [simulation results](SIMULATION.md). |
| [Mission discovery](GAMEPLAY_REVIEW.md#mission-discovery), orbital landing maps, six factions, paid probes, free revisit shortcuts and 15 objectives | Ask players to find a cleared landing and predict the patrol drops on a contested planet. Watch them recover from spending their last scrap and follow the signal after 20 clears. |
| [22 biomes, mineral worlds, rival warships and booster flight](GAMEPLAY_REVIEW.md#mineral-worlds-and-rival-ships), descents, crossings, events and collapsing lines | Ride both cache routes by hand. Check braking and re-entry on a controller, visibility in Umbra depths and locked-gate returns across one-way passages under time pressure. |
| Articulated rider, energy board, layered scenery, weather and seeded lighting | Check silhouettes, warnings and rail wear at speed in each [environment](ENVIRONMENT_INVENTORY.md). |
| [Five listening presets, ship machinery, board feedback, weapon and armor sounds, spatial patrols, biome acoustics and radio voices](SFX_PLAN.md) | With the score on, can a new player follow a patrol behind terrain, distinguish an armor crack from a hull hit, recognize Ren and Iva and jump on the Keeper’s last tick? Check long rides on headphones, a television and small speakers. |
| Three air tricks, grind, Ultimate, socketed equipment, workshop, enemy variants and cargo recovery | Check full power after landing or switching tricks, concurrent Ultimate effects and cargo settlement with the [playtest guide](GAMEPLAY_REVIEW.md). |
| [Visor, Hull and Board](RIDER_GEAR.md), mineral colors and shared passive rolls | Check whether the first three pieces help a starter kit. Compare time between useful swaps with the projected drop rates. |
| [Style grades, mastery, paint, trails, daily sprints and solo ghosts](GAMEPLAY_REVIEW.md#style-and-arcade) | Try earning the first color pair without instructions. Race the saved best with a different loadout and compare boost, rail, landing and damage feedback on a physical controller. |
| [Manual links, momentum, perfect dodges and wall rides](GAMEPLAY_REVIEW.md#manuals-momentum-and-wall-rides) | Watch a new rider try to link two jumps and find the sky rail. Check manual correction on a physical stick and the dodge window against a live patrol. |
| [Photo mode](art/Arcade.jpg) and rotating item previews | Try framing a grab with a controller at 540p. Check the saved composition on a steep slope and near a moving lift. |
| [Combo synergies and the mineral wheel](COMBO_SYNERGIES.md) | Track clears between drops, time to Focus 10, shortages by mineral and the cost of later Chromatic levels. |
| [Windows x64 export and packaged campaign check](GAMEPLAY_REVIEW.md#windows-release-check) | Verify distribution on a clean machine, including low-end GPU performance, startup, save paths and controller prompts. |

The first extraction has contextual lessons and awards Nose grab. Unlocking Augments provides Rocket Kick and the tools to install it. Ship inventory offers Practice, temporary gear trials, equipment comparisons, protected sales and five presets. Sectors have marked guardian strikes, approach transmissions, themed gantries, orbital lighting, ship trophies and a synthesized score that responds to riding and danger. With both local [Grind Radio](MUSIC_PLAN.md#grind-radio) collections installed, riders can also choose a shuffled 105-song playlist.

The [campaign story](CAMPAIGN_LOOP.md#story-progression) keeps 126 area and guardian clears across six chapters. New campaigns add 220 [approach stages](CAMPAIGN_LOOP.md#multi-stage-missions) with saved progress, direct continuation and a first-clear reward at destinations six onward. Compare the riding clock with total session time. Check for repetitive jobs, gaps between useful upgrades and late builds that outpace the Crown.

The automated [first flight](GAMEPLAY_REVIEW.md#first-hour-playtest) rides the opening and a paid landing with normal damage. The [Scrap Keeper comparison](SIMULATION.md#scrap-keeper) measures two builds and checks the arena checkpoint. A [six-sector playtest](SIMULATION.md#six-guardian-rides) cleared all six guardians in eight campaigns with the same two attacks. Two more sweeps compared [earned flips](SIMULATION.md#earned-flips) on the same routes. Filtering by range changed 20 choices and shortened 19 of those fights. Ordinary missions in these tests settle by script.

Paired [guardian input tests](SIMULATION.md#guardian-inputs) compare tapping and holding earned grabs, and starting the same flip closer to the target. [Practice](art/PracticeTricks.jpg) shows grip time, casts, interruptions and Shatter outcomes. Check whether players can use the feedback to land a burst, detonate chill and release a grab safely.

An unaided campaign still needs testing. Check whether players can find recent gear, loose parts and stored tools after extraction. Watch for missed **During** attacks and the warning when replacing the last ranged flip or grab. Test controller navigation on hardware and sustained audio comfort. [Simulation results](SIMULATION.md#current-forecast) show that mineral spending and equipment choice can both put a build far above guardian Power. Compare manual guardian fights with the scripted inputs before changing health or route length.

## Mineral rail playtest

The [six mineral rails](ENVIRONMENT_INVENTORY.md#mineral-rails) are live. Check whether riders can spot green Verdant repairs and black Umbra catches before committing to a jump. Try the Parkour rings with and without the two optional Umbra rails. Compare the value of a hull repair, a one-shot prism and a faster exit on runs with starter and late-game equipment.

## Archived integration review

Everything below records earlier recommendations and assumptions. Current behavior and priorities are described above.

This review compares the current mission code and [playtest guide](GAMEPLAY_REVIEW.md) with the [game plan](GAME_PLAN.md), [slice milestones](VERTICAL_SLICE.md), [discovery](LEVEL_DISCOVERY_PLAN.md), [modules](MODULE_SYSTEM.md), [properties](MODULE_PROPERTY_POOLS.md), [progression](PROGRESSION_SYSTEM.md), [ship](SHIP_SYSTEM.md) and the local Reqwizit feature records. It groups related requirements by player experience. Some records describe different revisions of the same rule. Recommendations below are proposals.

## What can be integrated

| Area | What plays today | Next useful change |
| --- | --- | --- |
| Movement and controls | Charged ollies, air rotation, four numbered tricks, grabs, grinds, balance, linked rails, pads and failed landings. | Test short jump buffering and edge forgiveness with charge-on-release. Preserve keyboard bindings while adding gamepad controls. Give grabs a distinct defensive or movement benefit. |
| Skill and Ultimate | Clean landings and rail travel fill Overclock; Q spends it for four seconds of protection and contact attacks. | Count completed tricks separately from takeoff and rail junctions. Reward longer landed chains progressively, show a brief landing cue, and test failed landings. |
| Equipment | Four module families plus a fixed Ultimate. The generator knows six rarities, mineral affinities and categories. Missions recreate a starter kit. | Let players compare and equip a matched pair of grind modules between missions. Lock the selection for the run. Add drops and refinement once outcomes can be saved safely. |
| Combat and enemies | Contact strikes, raiders, drones, bullets and shock hazards. Nine other enemy scenes exist outside the mission roster. | Award scrap for defeated machines, show hit and attack cues, then replace one scout with a burst drone on harder runs. Add a BombBot after its fuse and blast radius are readable in 3D. |
| Routes and rewards | Four to six handcrafted tiles per generated route; pickups generally follow the ground. Gravity, hazards, light and balance vary. | Add an optional elevated crystal line on an existing rail. Preserve guaranteed ground pickups and both directions of travel. Use mission pickup density for optional rewards. Test consistent seeds and every gap. |
| Discovery and objectives | Three probe tiers, persistent catalog, four environment profiles and replayable salvage runs. | Add a selectable standard industrial run, brief first-use prompts, unique destination labels, filters and previews of actual conditions, enemies and traversal. Follow with a marked elimination target or data theft, then sabotage. |
| Presentation | Orthographic 3D blockout driven by 2D simulation. Health, module slots, charge and balance are visible. | Add grind sparks, takeoff dust, hit flashes, audio cues, distinct interactable lighting and fading for obstructing scenery. Keep the bottom HUD compact. Check readability at 720p through 4K. |
| Mission outcomes | Falls restore position at a checkpoint. Death or abandonment ends the run and loses cargo. Extraction banks everything. | Separate a fall, a return after death, a terminal defeat and a voluntary exit. Establish the first beacon at spawn. Resolve the retention rules below before adding valuable drops. |
| Robot progression | Hull and ollie upgrades consume interchangeable salvage. Six mineral types can be collected. | Preview exact costs and resulting effects. After equipment works, introduce paired mineral conversion, then offense, defense and core injection. Preserve existing purchases during migration. |
| Ship and exploration | Terminal and probes provide the current hub. | First add a converter that can finish during a mission. Then add scanners, engines, richer systems, sector access and probe classes. Expeditions, drills, orbital collectors, transport, defense, raids and repairs depend on that economy. |
| Campaign | No persistent corporate victories or escape objective. | Use a marked target to prove tracking. Later record boss/control-point victories in any order, unlocking a replayable escape mission with both a location and an opponent goal. |
| Two-player online play | Single rider, shared world counters and one local save. | Design per-player credit and stable pickup IDs before inventory grows. Later test invitations, safe joins, personal loot, shared beacons, revival, departure, disconnects and results. Keep the solo slice playable independently. |
| Save and release quality | JSON save and an isolated mission smoke test. | Protect unreadable saves, retain unsaved awards, offer retry and block new progression until a failed save succeeds. Test old saves, actual relaunch, Windows performance and controller navigation. |

## Why modules came first (original review)

[`ModulePropertyCatalog.cs`](../scripts/modules/ModulePropertyCatalog.cs) defines **72 properties**. [`ModuleEffectResolver.cs`](../scripts/modules/ModuleEffectResolver.cs) handles seven by display name. Five values reach the player controller: launch height, burst takeoff, hang time, rail-entry armor and balance difficulty. This counts available code paths, not guaranteed starter effects.

- **Rail Speed** and **Spark Trail** are calculated but unused. Rail entry derives speed from momentum, and enemy contact currently deals a fixed two damage. Adding eight damage to a two-HP enemy would be hard to perceive. Test speed and stability first.
- **Hang Time** changes gravity throughout movement when rolled. Its description promises a slower fall during a grab. Limit the effect to that state and test ordinary jumps with and without it.
- **Flip and grab** already have distinct inputs. The four numbered rotations share the flip module. Keep their controls intact. A useful next pairing is Solar Combo Charge on successful flip hits and Lumen Shield Hold during a grab.
- **Random drops** currently risk offering ineffective properties. Restrict initial drops to implemented, compatible effects. Use stable property IDs, preserve each roll, and show the actual effect before equipping. Keep a fixed Ultimate slot until acquisition is settled.

## First playable pass

1. **Compare two rides.** Offer Solar Rail Speed and Lumen Mag Lock Stability at the terminal using the existing grind slot. Keep other slots and player upgrades unchanged. Use a free selection for this experiment, defaulting old saves to their existing behavior.
2. **Make the difference measurable.** Give Solar an entry bonus in the travel direction, once per new grind, respecting the speed cap. No stacking across ramp joints. Lumen reduces balance drift on a sustained grind. Compare both on a fixed route with identical entry velocity and balance inputs.
3. **Reward the line.** Put bonus minerals along a reachable rail, clear of supports and hazards. Let either build reach extraction. A defeated machine should drop scrap exactly once, with a visible pickup and a results tally. Keep the existing mission quota attainable without the bonus.
4. **Reward execution.** Track actual completed moves. A plain jump earns no combo award; a trick and clean landing earn one; a longer chain earns progressively more. Keep any continuous rail charge separate. Decide explicitly whether a failed landing preserves the attempt. Show a short cue for a successful chain without restoring the old information panel.
5. **Verify and replay.** Exercise both selections, leftward entry, linked rails, charge cap, cancellation, pickup collection, failure and reload. Add a no-teleport traversal check on the fixed route. Compare time on the rail, successful landings and bonus collected. Record whether players can tell which module they equipped without reading the menu.

## Decisions and risks

| Issue | Evidence and proposed treatment |
| --- | --- |
| Save safety | `GameState.LoadData` falls back to empty data on a read error. A later write can overwrite the original. `SaveData` logs failures while play continues. Protect the previous file and pending gains before introducing rare gear or converting stock. Count a visit on actual mission entry. |
| First mission | The industrial slice calls for reaching departure with optional materials; generated salvage currently requires a quota. Offer a separate, fixed introductory route with optional collection and keep quota runs as a mission type. |
| Failure retention | Current code pays zero on failure. The requirements include full retention, a death-specific exception retaining half of each material rounded up, and full retention on in-mission revival. Confirm which solo deaths end a run. Keep confirmed equipment separate from material penalties. |
| Ultimate | The current smoke test fills the meter with seven plain jumps. Requirements differ on minimum trick count and whether the first Ultimate must be found. The pass above uses one additional trick and keeps starter Overclock available for testing. |
| Input and boosts | `ui_accept` includes Enter and Space, so Enter can also charge a ground jump. Runtime binding setup erases prior events. Separate gameplay jump from menu acceptance before remapping. Reject nonpositive boost durations before applying impulses and guard off-rail boosts in the player API as well as the pad. |
| Enemy readiness | `CombatDroneEnemy` already uses the visible bullet type but needs a distinct 3D silhouette and burst warning. `RailGuard.tscn` puts `PathFollow2D` under the enemy without a `Path2D`, and nests its hurt area below where `EnemyBase` looks. Repair pathing and hit detection before enabling it. Other projectile types require visible 3D equivalents. |
| Destination identity | `DiscoveryGenerator` rolls pickup density but `TileLevelIndustrial` ignores it. Signal Interference only extends the death prompt delay. Layout selection, allowed templates and modifier previews can disagree. Generate a specific offer, preview it and launch the same conditions. |
| Longer-term scope | Resolve shared-plane versus depth-targeted attacks, rarity strength versus property count, ship raid loss limits and Windows version support before those features enter production. Keep new controls and save changes reversible. |

**Baseline verification:** The .NET build and headless `MissionSmoke.gd` passed on the reviewed working tree. The test moves actors into position and injects scrap. It verifies the current loop, including its current charge and failure rules. It does not verify route balance, held-input feel, recovery after disk failure or online play.
