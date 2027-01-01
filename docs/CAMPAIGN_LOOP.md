# Campaign and ship terminal

**Playable campaign, first balance pass.** New campaigns open on Rill with four animated shots and a [playable ride through Shaft Nine](GAMEPLAY_REVIEW.md#shaft-nine). The green gate teleports Ren to his ship. His first probe is free, and the first Extraction awards his permanent Nose grab.

## Story progression

Ren, a mining robot, was finishing his shift on the remote planet Rill when the Iron Vow brought down the ore lift. He wakes up alone and salvages the coils from his crushed legs to turn his old skateboard into a hoverboard. Two taps on a pipe, a pause, then two more: his sister Iva’s signal for “wait for me.” Ren follows the sound through the mine, looking for Iva, Ma and Pa. In the loading yard he finds a recorder playing the knocks on a loop and tracks leading to an empty berth.

**Bridge → Log** shows the latest message and a newest-first archive. Each sector has an arrival message, then transmissions on story clears 1, 7, 14, 20 and 21. The first biome change on each guardian approach brings a short radio hint about the upcoming attack. Side jobs, failures and prestige never advance the story. The archive derives all 36 messages and the prologue transcript from saved sector and objective progress, so an existing campaign can catch up without replaying missions.

The first successful extraction from each guardian plays an eight-second scene with that sector’s final transmission. **Enter / A**, **Esc / B** or a left click takes you straight to the rewards. The message stays on the results screen and in the log. The crew deck reflects each rescue immediately, even before you fund the engine: Iva joins the Bridge after Spore Engine, Pa joins the Foundry after Sun Eater and Ma joins the Hangar after the Crown. [All six scenes and the crew deck (ending spoilers)](art/Homecoming.jpg).

**Iva’s signals.** On the ride for each sector’s seventh clear, answer the first two rings in order. For clear 14, answer all three. Look for the numbered move above each ring. The next ring lights up amber with a pair of lights on each side. Ride means stay on deck, Jump means be airborne, Grind means stay on the rail, and Trick means flip or grab inside the ring. The event pays **4 / 6 scrap**. Extract to bank the cargo and a medal for that pattern. Missing the event leaves the mission playable. Once you clear the area, you can revisit it for the medal. Solo trials retain the terrain and skip the challenge.

| Sector | Signal | Three-ring pattern |
| --- | --- | --- |
| Rust Belt | Yard switch | Grind → Grind → Grind |
| Glass Reach | Ice echoes | Jump → Jump → Jump |
| Verdant Rift | Tug rescue | Ride → Jump → Ride |
| Solar Foundry | Mirror array | Trick → Trick → Trick |
| Hollow Crown | False signal | Grind → Jump → Grind |
| Last Orbit | Fleet channel | Trick → Grind → Trick |

<details>
<summary>Six-sector plot and ending (spoilers)</summary>

| Sector | What changes |
| --- | --- |
| Rust Belt | Iva’s survey spike leads Ren to a transport record. The flight recorder confirms that the Vow took his family along with forty other miners. |
| Glass Reach | Iva gets a minute on the drill radio. The Vow forces the miners to work for charge and has split the family across three crews. |
| Verdant Rift | Ren cuts two prison tugs free of the Spore Engine. Iva joins him at the helm. |
| Solar Foundry | Pa turns the furnace mirrors away from the welders. Ren breaks the last latch and brings Pa and the crew aboard. |
| Hollow Crown | Six ships broadcast Ma’s voice. The family uses knocks to find the real lift crew and learns what the Vow is rebuilding. |
| Last Orbit | Ma goes back for the night shift while Ren breaks the Crown of Rust. Three taps mean “open up.” The cages open and the family returns home together. |

</details>

## Current build

After the ride on Rill, Ren boards the ship at the **Bridge**. Press **E / D-pad down** or click the lit Bridge to use it. The Bridge opens Discovery when you have no local destination. Otherwise it highlights an unfinished landing when available. The Campaign log shows progress, sector conditions and medals.

On return from extraction, watch the Hangar unload while maintenance robots work overhead. The crew comments on deliveries. Each family member joins the conversation after their rescue. Reactor and armor upgrades add lit coils at Systems. Guardian medals put miniature trophies above the deck. The signal landing shows tactical advice for that guardian and suggests a ranged trick from the kit or inventory when available. Inspect the proposed swap before launching.

Successful extractions bank [style records and trick mastery](GAMEPLAY_REVIEW.md#style-and-arcade). Clearing an area unlocks its final course under **Bridge → Arcade**. A daily sprint is available even before the first clear. Solo attempts leave cargo, visits, objectives, expeditions and riding time unchanged.

After the opening extraction, a gap in Caves or Umbra depths always gets a [powered rail crossing](ENVIRONMENT_INVENTORY.md#grind-segments). Other regions have a one-in-three chance. Its two guards scale with the patrol. A fall returns you to the entrance beacon. On High Road, catching the upper branch earns two units of the mineral opposite the mission's primary mineral on the wheel. The bonus goes into cargo once per crossing and follows normal extraction rules.

Solo trials keep the layout and [mineral rails](ENVIRONMENT_INVENTORY.md#mineral-rails) and omit patrols, random wear and payouts. A first clear saves `TrialExpandedRoute`, `TrialNewCrossings` and `TrialMineralRails` with the course seed. Earlier recordings retain their original crossing selection and optional sticky placements. The black Umbra finish applies to those sticky rails too.

| Station | Current functions |
| --- | --- |
| Foundry | Craft a Common socket part, extractor, installer or tuner with scrap and minerals. |
| Augments | Press **A / Enter** to move gear. Press **X / F** on a trick in the bag or on the rider to upgrade its main module, [manage individual chips](TRICK_SUBMODULES.md) or tune power and speed. After one clear, the upgrade window offers a free unlock for Augments and the Foundry. |
| Bridge | **Discovery** compares probe prices and tiers. **Missions** shows destinations, landing areas and objectives discovered so far. **Log** opens the campaign archive. After a guardian, fund engine travel here. |
| Systems | Spend scrap and minerals on hull and ollie, minerals on reactor, armor and core, and scrap on the mining ship. |
| Hangar | Deploy drills or dispatch a mining ship. After one extraction, collect its primary mineral. Yield is two plus the mining ship level at dispatch. |

Use **LB/RB** or **Q/E** to switch Bridge tabs, move between [Main module and chips](GAMEPLAY_REVIEW.md#managing-chips) in the upgrade window, or switch sides at the Foundry and Hangar. For sectors, modules, loose parts and expedition sites, move **Left/Right** to preview a choice. Press **A** or **Enter** to move on. Installing a part, sending a ship or deploying a drill takes a separate press on the named action.

A drill costs 15 scrap and requires a cleared site. It pays that site's secondary mineral for five extractions, at two plus the zero-based sector index per extraction. Only one drill site can be active at once.

### Discoveries and cargo

The first probe **of any tier** is free once per campaign and finds a planet. Subsequent probes cost **5 scrap for Basic, 15 for Survey and 25 for Deep**, including after sector travel. Payment and the new destination save together. Retries and revisits cost nothing. One successful Extraction pays for a Basic probe even if you bring back no scrap.

With default probe choices, discoveries 2–5 in each sector cover a [mineral world, asteroid field, barren planet and rival ship](GAMEPLAY_REVIEW.md#mineral-worlds-and-rival-ships). This is the Rust Belt order. It rotates by sector along with the mission pools. The first mineral pair rotates from Cinder/Solar to Lumen/Verdant to Azure/Umbra. Probes 6 and 8 complete the set, and 10 finds another warship. Further probes repeat all four destination types among ordinary planets, abandoned ships and stations. Older slots keep their discoveries and jobs; the next probe uses the current count in that sector.

After the first extraction, **Survey** and **Deep** let you keep the scheduled destination or replace it with an abandoned ship or station. Each launch uses one place in the sequence. **Deep** also offers a main mineral of your choice and suggests the largest shortage in your [pinned recipe](TRICK_SUBMODULES.md). Choose **Natural deposit** for the usual roll. Backing out before **Launch** spends nothing and leaves the next discovery unchanged. These choices keep all four assignments hidden.

**Exploration bonus:** Starting with the sixth destination surveyed in each sector, clear any one area at a site for **6 extra units of its main mineral, 1 extractor and 1 installer**. That gives you enough tools for a chip swap. The first such clear also earns the sector’s explorer medal. The Bridge shows the offer before launch. Each eligible site pays once, even if several areas are in progress. A failed ride keeps the offer open. You can earn it after leaving the sector.

Iron Vow and Tidebreak control the asteroid bases and warships. The saved site seed determines ownership on every visit. Each warship has a Siege landing: board the raider, silence its two marked turrets and defeat the Sentinel to defend your ship. This is an optional Bridge mission with the usual cargo rules. There is no timed attack on the crew deck or penalty for leaving the destination alone.

If a Basic probe costs more than you have, **Discovery** shows the shortfall and focuses a shortcut to a free landing. It takes you to the chart so you can review the route before launching. Cleared areas come first, with preference for a known Extraction at low Power. During the first lesson it leads back to your unfinished landing. If every area is unknown, the shortcut uses public survey information and keeps all the objectives hidden.

Each destination has **four unknown landing areas**. The first five discoveries per sector cover every ordinary [mission type](GAMEPLAY_REVIEW.md#mission-discovery); further sites draw four distinct objectives from the pool. The chart saves the shuffled assignments. Any first coordinate gets the introductory Extraction by swapping two unseen assignments. The mission is revealed and saved when the ride opens. Leaving early retains that knowledge. The first extraction unlocks the rest of the chart. Hover over a marker to see visits, clears and the best successful ride time.

`Campaign.Survey` fixes a discovery's Power range at approximately ±10% of rider Power, bounded by sector limits. Probe tier and sector set difficulty from 1 to 5. Extraction uses the low end; Hunt, Miniboss, Vault, Siege and Bounty use the high end. Other ordinary missions use the midpoint. The Bridge shows exact Power and payout after landing. Boss and prestige ratings follow the progression below. `MissionRoute` keeps the biome order and landscape seed for each coordinate while each launch rolls a route.

Older campaigns keep destinations, site totals, gear and campaign milestones. Saves predating landing histories get a deterministic chart of unknown areas at no charge. Progress already earned counts toward the signal. The earlier full-kit mission selector is available only to the isolated debug fixture.

#### Multi-stage missions

The Rust Belt and all guardian signals remain single rides. New charts in Glass Reach have **two stages** per ordinary area, Verdant Rift and Solar Foundry have **three**, and Hollow Crown and Last Orbit have **four**. Previously charted areas keep their original jobs. The Bridge shows the stage count before the first visit and the current job after landing. A mint arc on a landing pin marks each saved stage. The destination list shows the furthest unfinished area, so **2/4 saved** means stage 3 is next.

An approach stage runs through two passes of 18–22 segments each. It links two routes under the same patrol and has no deadline. Each approach in an area draws from a different group: **Rail rush or Freestyle**, **Salvage or Recovery**, **Hunt, Vault or Siege**. The chart saves the order. The last stage has a different objective on a standard route, with the usual clock for timed jobs. For example, a four-stage area can run **Salvage → Hunt → Rail rush → Time trial**.

- **At each gate**, bank surviving cargo, style and equipment changes. An approach awards one regular find. It also advances mining expeditions and drills. The slot and log count every extraction.
- **Next stage** launches directly from results. You can also return to the ship, change equipment, ride somewhere else or reload. The Bridge prioritizes work in progress. A failure costs the current ride’s cargo and leaves earlier stages saved. Each retry is free.
- **The last gate** pays the mission scrap, rolls the normal gear budget and rider bonus, records the area time and unlocks the solo course. This is the stage that can carry Iva’s rings or advance the story. Revisits return directly to the last job. The first successful final route stays available in Arcade.

#### Planetary control

The first default probe in each sector finds a planet with the main mineral below. The same six factions can be encountered elsewhere. On the [orbital map](art/OrbitalMap.jpg), check the strip below the globe for control and the selected marker's briefing for local patrols. Each defeated faction robot drops **one raw mineral** of its faction alongside the usual scrap. Collect the drops to count toward quotas and extract to bank them. Gear rolls follow the usual mission budget.

| Sector | First planet's main mineral | Faction | Robot paint |
|---|---|---|---|
| Rust Belt | Cinder | Iron Vow | Red and ivory |
| Glass Reach | Azure | Tidebreak | Blue and cyan |
| Verdant Rift | Verdant | Briar Pact | Green and lime |
| Solar Foundry | Solar | Sun Guild | Gold and yellow |
| Hollow Crown | Umbra | Nightfall | Violet and lilac |
| Last Orbit | Lumen | Halo Guard | Ivory and gold |

The main faction holds the whole planet unless the chart reads **Contested**. The secondary mineral's faction holds areas 02 and 04 on every mineral world and about a third of ordinary and barren planets. The main faction keeps areas 01 and 03 and any guardian signal. Clearing a mission leaves control in place. Abandoned ships and stations have independent patrols.

### Patrol rank

The first extraction keeps its training enemies. Afterward, the landing brief shows a rank from **1 to 6**. Add survey tier, sector index (Rust Belt = 0) and the number of earlier discoveries in that sector (up to three). The first four Basic destinations in Rust Belt have ranks 1, 2, 3 and 4. Buying another probe or upgrading gear leaves existing patrol ranks alone.

Rank affects local patrols, marked enemies and Lockdown waves. At rank 3 and Power 100, a standard scout has **31 HP**, a ground guard **51 HP** and a pack member **6 HP**. A first Ice Lance leaves the scout open to a follow-up. Direct patrol damage gains 3% per rank before rounding. Attack recovery at rank 3 is 28% shorter, and ranged enemies can start a warning 2.55 m farther away. Guardians keep their own health, phase changes and attack timers.

Planets have one or both neighbors of their main mineral on the [mineral wheel](COMBO_SYNERGIES.md). Expeditions still return the main mineral, and drills return the first listed secondary. Areas 03 and 04 and all two-pass approach stages reach the third deposit when present. Loading an older planet preserves its main mineral and replaces an incompatible secondary with a stable neighbor. Existing visits, clears and assignments stay at their saved coordinates.

Mission Power sets a seeded gear budget. Story clears 7 and 14 in each sector guarantee at least two finds. The first eligible defeat rolls cargo; subsequent defeats have an 8% chance while budget remains. Extraction fills any remaining rolls. Each roll can also add a tuner (12%). Hosts, loose parts and tuners enter storage on a successful extraction. The test fixture's immediate drops use different rules.

**[Rider gear](RIDER_GEAR.md#campaign-drops-and-levels)** uses an independent bonus roll. After the first Nose grab, successful extractions 2, 3 and 4 add a Visor, Hull and Board in order. Revisits count. Later area clears have a **35%** chance of one piece, rising to **75%** for guardians. Approach stages skip this roll. A piece can appear in the field on the first eligible defeat or go straight onto the receipt after a no-kill clear. Power sets the quality and level (1–21). Gear has 1–5 passive bonuses and a 2% chance of Attunement. These values are provisional.

**[Changing equipment on a ride](RIDER_GEAR.md#changing-equipment-on-a-ride):** The paused inventory includes new cargo immediately. Extraction commits the final bindings and banks each item once. Timeout or abandonment restores the previous bindings and forfeits unbanked items.

The [extraction screen](art/RideFeedback.jpg) previews the highest-quality find in the header. For equipment of equal quality, it favors the larger Power gain. The list below keeps the original order.

A mint **+Power** on a reward card shows the gain from equipping that module in its best slot. Each comparison starts with the current kit. Gains on different cards can compete for the same slot. At the first extraction, **Learn Chain Lightning** identifies Nose grab even when another find gives more Power.

Whenever the results show **↑ Compare gear**, press **Up** to browse spare equipment. Select a card to return to the ship with [Changes](GAMEPLAY_REVIEW.md#trick-combat-and-loot) open on the suggested slot. Move between compatible slots to compare, then confirm or cancel. **Manage → Filter spares → Status → Power upgrades** applies the same calculation across the bag. Loose parts go into the bag and equipment worn at extraction stays on Ren. **Newest** and the mint underlines carry over when you reload the ship.

### Materials and spending

Open **Inventory → Materials** on the ship or during a ride. **Carried** is at risk until extraction. On the results screen, **Gained** adds surviving cargo, extraction rewards and automatic drill production. **Stored** already includes those gains. Hangar cargo enters storage when you unload it. Older saves convert each unit of plasma into one matching mineral on load.

**Courier:** The case starts with five lights, worth one scrap each. A hit that reaches the hull extinguishes one light. Shield blocks preserve the tip. Delivery pays the listed base fee plus the remaining tip, together in the **Reward** column.

| Resource | How to get it | What spends it |
| --- | --- | --- |
| Scrap | Defeated machines, upper caches, events, mission rewards, scrapping spares and salvaging installed parts (1 each) | Probes (5/15/25), hull and ollie upgrades, engine travel, mining ship upgrades, drills (15) and Foundry recipes |
| Minerals | Faction robots, route pickups, patches, crates, mining ship and drills. Extract with at least one unit to earn `floor(sqrt(mission Power / 100))` extra primary units. | Systems, Foundry recipes, main modules and [chip upgrades](COMBO_SYNERGIES.md#five-submodule-upgrade-tiers) at Augments. Purchases accepting any mineral draw from the largest stacks first. |
| Tuners | Campaign cargo rolls, first guardian clears and Foundry crafting | Each tuning adjustment at Augments costs one tuner. Move a trick toward power or speed, up to two steps from neutral. |
| Extractors and installers | Unlock Augments after one clear for 1 extractor and 2 installers. Craft replacements at the Foundry or earn a pair with an exploration bonus. | Spend an extractor to return a chip to the bag with its upgrades. Spend an installer to fill an empty socket. **Swap** spends one of each to replace a chip and keep the original. |

**Main module:** The initial playtest price is **10 × the current module level** in stored minerals of any kind. For example, a level 3 trick costs 30 minerals to raise to level 4. Each step adds 10 base power before technique and tuning multipliers. Chip levels, quality, passive rolls and timing stay the same.

**Foundry** opens for crafting when you unlock Augments. Pick a mineral, one of its 12 effects and a trick to preview. The resulting Common part goes into the bag. Previewing another trick shows how its bonus will adapt on installation. Each trick can carry one Movement chip. To change it, use **Swap** on that socket. The three tools go to **Materials**.

| Recipe | Scrap | Minerals |
| --- | ---: | --- |
| Common socket part | 8 | 8 of the selected mineral |
| Extractor | 9 | 3 of any kind |
| Installer | 6 | 2 of any kind |
| Tuner | 12 | 6 of any kind |

**Systems** prices rise separately for each upgrade:

| Upgrade | Currency | Cost per level, starting at level 1 |
| --- | --- | --- |
| Hull or ollie | Scrap, then minerals | 25, 50, 130, 260, 465 |
| Mining ship | Scrap | 30, 45, 90, 150, 225 |
| Reactor, armor or core | Any minerals | 20, 35, 75, 130, 200, 285, then 45 more per level |

Levels 1 and 2 keep their original prices. Levels 3, 4 and 5 cost 1.5×, 2× and 2.5× the original base, rounded up to a multiple of five. The multiplier caps at 3× from level 6. This affects future purchases on existing saves. Owned levels, probe prices, engine travel and workshop recipes are unchanged.

For example, with **80 scrap and 50 minerals**, you can buy hull 2 or split the scrap between hull 1 and ollie 1. The first option leaves 5 scrap for a Basic probe. Either way, buying reactor 1 and armor 1 leaves 10 minerals.

The wheel runs **Cinder** (fire) → **Solar** (shock) → **Umbra** (void) → **Azure** (cold) → **Verdant** (acid) → **Lumen** (radiant) → **Cinder**. Focus uses only the part's own mineral. Triad adds its two neighbors, Pentad adds the next two, and Convergence adds the opposite. After ten levels of each, Chromatic levels continue with growing costs in all six minerals. Check the next recipe before buying a system upgrade.

Random trick drops can carry [combo synergies](COMBO_SYNERGIES.md#roll-catalog). Power 180 opens Ollie drops and Pentad reach. New Ollies improve charge rate, launch height or the time to release a jump past a ledge. This bonus stays with the jump module. At Power 350, some mineral rolls can cover the whole wheel. Guaranteed starter gear and the first Nose Grab have no synergy.

**Finding specific minerals:** Check **Main** and **Other** on the orbital map. The first planet in Verdant Rift has Verdant as its main mineral, and the first in Last Orbit has Lumen. Earlier, the Rust Belt's sixth probe finds a Lumen world with Verdant seams. Its Briar Pact patrols also drop Verdant. Mining ships and the Power bonus yield only primary minerals.

### Sectors and progression

There are **126 required clears** across six sectors. Extract from 20 different areas in the current sector to locate a signal at its first discovery. Land at the signal, defeat the guardian and extract for clear 21. You can explore extra destinations to find different jobs. Repeating a cleared area yields loot and advances industry. After defeating a sector guardian, pay 60 / 90 / 120 / 150 / 180 scrap to travel, then launch a probe in the next sector. Prior discoveries remain accessible.

In a new campaign the 120 ordinary areas include **220 approach stages** before their final rides. With six guardians that makes **346 successful extractions** on the direct path. The [current forecast](SIMULATION.md#current-forecast) models direct continuation between stages. Players who return to the ship more often may take longer.

The Bridge shows how much scrap the engine still needs. If travel would leave you with less than five scrap, it shows the remaining balance before departure. You can travel with zero left, revisit a previous sector for free and use the payout to scan the new one. A clear in the old sector leaves the new sector's progress unchanged.

| Sector | Special condition | Guardian | Power | Marked strike |
| --- | --- | --- | ---: | --- |
| Rust Belt | Extra seams | Scrap Keeper | 130 | Jump over the deck press or move clear. |
| Glass Reach | Lower gravity | Glass Fang | 180 | Stay low under the aerial sweep. |
| Verdant Rift | More enemies | Spore Engine | 245 | Hold the gap between the two strikes. |
| Solar Foundry | More shock traps | Sun Eater | 315 | Ride out of the vertical beam. |
| Hollow Crown | Unstable rails | The Hollow | 400 | Move toward the center of the arena into the safe lane. |
| Last Orbit | More combat drones | Crown of Rust | 500 | Watch for a rotation of the five earlier patterns. |

Guardians share a Warden chassis with sector-specific crests, [strike warnings](art/GuardianStrikes.jpg) and movement. Follow the cue under the health bar and reach safety before the two white lights meet. [Both drive covers come off](art/GuardianPhases.webp) at half health. The Crown raises its diadem again below one third. A [checkpoint](GAMEPLAY_REVIEW.md#ride-recover-extract) at the arena entrance lets you resume the fight after a death.

Each guardian’s first objective clear adds one guaranteed tuner and lights a [miniature above the Bridge](art/GuardianModels.jpg). Look for the emblem from the left drive cover on the medal above it. After victory, challenge the Crown again at Power 525, increasing by 25 per prestige clear. Medals reward 1, 10 and 25 prestige victories, clearing without hull damage and winning below 80% of the challenge rating.

The opening is a short 12-segment extraction with a basic jump, a Kickflip that fires Ice Lance and a grind that grants a two-second Hardlight Shield worth 20% of hull. In new campaigns, Kickflip shortens recovery from failed landings by 10% and Grind adds 6% balance correction. First extraction guarantees a Nose grab with Chain Lightning and +6% Grab speed. At base power Ice Lance deals 25 to the lead enemy and Chain Lightning opens for 15. See [choosing an attack](TRICK_SUBMODULES.md#choosing-an-attack) for piercing, jumps and other options. Unlock Augments after one clear for Rocket Kick, two installers and one extractor. Spend minerals on the reactor (attack), armor (hull), core (system capacity) or submodules. Entering Verdant Rift unlocks Overclock with +10% Ultimate charge earned.

Death restores full hull at the last activated beacon or the mission start. The rider loses half of carried scrap and, by default, half of total carried minerals, rounding each loss down. Verdant retention can lower mineral loss to 30%. Collection quotas count all minerals found during the run. Extraction pays out the surviving cargo. Falls return the rider without a cargo penalty or heal. Aborting forfeits unbanked loot and resources. If time runs out or the [Escape hazard](ENVIRONMENT_INVENTORY.md#escape-hazards) catches you, results show the cargo lost and distance to the gate. **Retry stage** or **Retry area** starts a free visit with the same objective and a fresh route. You can also retry from the Bridge.

`Campaign.Rating` normalizes aerial attacks for execution time and takes the best equipped attack. Each host counts its strongest offensive effect fully and subsequent effects at half value. Rail attacks contribute 20% and Ultimate attacks 6% of their estimated output. Family damage, aerial execution speed and timed Ultimate attack speed enter the estimate. Survival uses hull, defense effects, mitigation and dodge. The weighted geometric mean starts at 100. Handling, situational bonuses and temporary Attunement boosts can improve a ride without changing Power. The detailed rotation test below is a proposed refinement.

`ShipDeck` and `MissionView3D` share the 3D model builders and articulated rider. Movement and collision run in the XY simulation, and hidden transforms drive posing. The camera projects rider and target positions for screen-space combat cues. See the [environment inventory](ENVIRONMENT_INVENTORY.md) for the rendering pipeline.

### Validation

Run `dotnet run --project tools/Simulation` for the [Power benchmarks and progression simulator](SIMULATION.md). The older smoke forecast below remains a separate comparison with fixed success probabilities.

Build with `dotnet build`. Run `godot --headless --fixed-fps 60 --script res://tools/CampaignSmoke.gd -- --mission-smoke --campaign` with Godot .NET. This runs the opening and finale scenes with scripted completion, simulates intermediate settlements, reloads the save and checks prestige and equipment comparisons. `DiscoverySmoke.gd` checks paid probes, discovery, migration, retries, first installation and running out of scrap before and after travel. [FirstFlightSmoke](GAMEPLAY_REVIEW.md#first-hour-playtest) uses riding inputs and normal damage. `RouteSmoke.gd` exercises all 15 gate conditions using the separate full-kit fixture. Run these tests sequentially.

10,000 seeded loot rolls per rating yielded 1.194, 1.468, 2.149 and 2.501 regular finds per final clear at Power 100, 250, 500 and 700 respectively. **Historical forecast before stages:** with 18–22 segments per standard route, the model estimated 2:28 per successful mission for travel and combat. The forecast across 10,000 campaigns including retries and ship time was **10.8 / 11.7 / 12.8 hours** at p10 / median / p90. Inputs included 215–295 px/s travel speed, 68–92% baseline clear probabilities, an additional 15 percentage points of failure risk for bosses and 1–4 minutes of ship time per clear. Actual completion time and difficulty need playtesting.

## Design targets for iteration

The following design notes and older forecasts are proposals. Use [Current build](#current-build) for live rules and [Balance simulations](SIMULATION.md) for current estimates.

## First trip out

1. New Game opens at the robot's ship terminal. Show **Power 100**, the two equipped items and one primary action: **Launch free probe**. Continue opens the last safe terminal state between missions.
2. The first probe finds a planet. Show **Planet 90–110 · You 100** and highlight the first unknown area. Reveal the objective on touchdown.
3. The short extraction route puts a rail before incoming fire and gives the player room to land a flip against an isolated raider. Include a mineral seam and an obvious exit. No mandatory kill or timed section.
4. First successful extraction yields enough scrap for one basic improvement and a guaranteed level 1 common attack module with a different attack pattern. It counts toward the mission's gear total. Preview it against the starter; allow keeping both.
5. Back at the terminal, compare the changed stats and Power, buy an upgrade and choose between an unexplored landing area and a new probe. A failed run offers **Retry** and **Return to ship**. Never charge for retries or remove the last accessible route.

### Fresh robot

| Property | Starting target |
| --- | --- |
| Hull | 100 HP, full at deployment; no innate regeneration |
| Barrier, passive mitigation, dodge, crit and leech | 0 |
| Attack, trick speed and movement multipliers | 1×; preserve current traversal physics |
| Trick input buffer / combo window | 0.20 s / 2 s |
| Key 1: common Kickflip | One OnComplete attack: 20 damage to one nearby enemy; no damage on cancellation |
| Grind: common defensive module | One OnStart barrier: absorb 15 damage for 2 s, 5 s cooldown; no stacking or refresh at linked rails |
| Other slots | Keys 2 and 3 empty; Ultimate locked. Basic jump, movement and rail riding always available |

Keep both starters recoverable and protected from sale, salvage and extraction of their last submodule. Allow replacements. Warn if a loadout has no attack and offer to restore the starter before a combat mission. Avoid mandatory drops for basic traversal.

## Playable hub: ride around the ship

Ren returns to the Bridge after mission results. Ride with the arrow keys, jump with Space and grind the overhead rail with Shift. To [visit a station](GAMEPLAY_REVIEW.md#crew-deck), click its bay or its icon on the deck plan, or step left and right with **Shift+Tab / Tab** or **LT / RT**. Steer or charge a jump to cancel. On arrival, press **E / D-pad down** or click the lit station to open it. **Esc / B** returns to that bay. Inventory (I) and Stats (C) also work anywhere on deck.

The [stations](#current-build) are listed left to right. Open Inventory to compare, equip or scrap gear. Select a spare and its destination, or select a worn item and choose a replacement or **Unequip**. **Upgrade** (X / F) opens the selected trick or chip. **Scrap** (Y / Delete) shows the payout and asks for confirmation. Loose parts pay one scrap; gear pays one plus its installed part count. Starter items, equipped gear and its chips, favorites, locks, saved bindings and hosts containing protected parts cannot be scrapped. **Manage** (L3 / M) protects items and saves presets.

The Hangar shows the docked ship, outbound arrows or returned crates. Dispatch is free and locks in 2 primary minerals plus 1 per [mining ship upgrade](#materials-and-spending). One successful mission anywhere brings the ship back. Failed attempts leave it away. Look for **Unload cargo!** on the deck plan and collect before dispatching again. Mission-count timing is a prototype for the longer industry loop below.

Test the deck and expedition loop using `godot --headless --fixed-fps 60 --script res://tools/ShipSmoke.gd -- --mission-smoke` with the .NET build. Run smoke tests sequentially because they share an isolated save.

## Terminal navigation

The Bridge and Systems share shortcuts to Missions, Discovery, Systems, Inventory, Stats and Campaign. The current mission browser still uses difficulty tiers. The table below describes the broader campaign target.

Keep Power, scrap, current system and the tracked upgrade visible. Selecting a missing material should open a source that provides it. Reveal controls as they become useful. A locked feature shows its requirement.

| Screen | Decision and feedback | First availability |
| --- | --- | --- |
| Bridge | Resume a known mission, review completed jobs, follow the next sector objective or launch a probe | Start |
| Navigation → Probes | Choose sector, probe class and optional mineral bias. Show cost, success chance and predicted Power band before launch. Save results to the map | Free local scan at start; crafted deep-space probes later |
| Navigation → System → Planet | Compare Power ranges, minerals, richness and hazards; pin or revisit a destination. Scanner reveals mining/expedition sites | First discovery |
| Destination → Landings | Explore unknown areas. For visited areas, compare Power, objective, estimated duration, threats, rewards and failure rules | First landing teaches Extraction |
| Cargo & Loadout | Review new gear, compare trigger effects, occupied sockets, damage, defense and projected Power. Equip, store, lock, sell or salvage | Start |
| Workshop | Spend minerals on offense, defense or core. Preview costs, caps and changes. Extract, install, upgrade and tune individual components. | Basic upgrades first; ship workshop upgrades unlock tools in stages |
| Industry | Allocate minerals to conversion, review drill reserves, collection rate, transport status and time to depletion. Locate available seams | Conversion after first return; drills and orbital collection later |
| Expeditions | Pick a scanned source and eligible AMES mining ship; show duration, expected yield and loss risk. Dispatch, track and collect | First mining ship |
| Shipyard | Compare class upgrades, cost, production change and unlocks for engine, scanner, converter, workshop, mining, transport and defenses | First return |
| Records | Track boss completions, highest cleared Power and challenge achievements | First clear; prestige goals after the final boss |

**Cargo rules:** Stored gear stays available across runs. Selling pays scrap; salvaging returns matching materials for crafting. Show exact proceeds and all installed parts consumed before confirmation. Block destructive actions on equipped, locked or starter items. Never silently dispose of overflow. Loose submodules share the same review queue.

**Industry rules:** A probe finds a system and its mission planets; scanning finds resource sites within it. Call down a planetary drill on a seam during a mission. Orbital collectors and transports deliver its output while away. Expeditions work separate sites. Start with active play time for jobs, including missions. Background production supplies materials only. Keep manual routes viable without timers, ships or paid probes. See [ship systems](SHIP_SYSTEM.md) for class ranks, raids and logistics.

## Equipped Power

Power is a forecast of the current build's combat strength. There is no kill XP. Use permanent robot upgrades and equipped effects after caps, counting a physical item once across bindings. Exclude cargo, empty socket capacity, ship wealth, current wounds, temporary buffs and player performance. Keep the existing individual trick rating labeled separately.

Proposed reference test: 20 seconds against a neutral target, ten attack opportunities two seconds apart, rail entry at seconds 0 and 10, one 20-damage hit each second starting at 0.5 s. Split hits evenly between projectile and contact, and assign fixed rail/air/ground windows across builds. Simulate the full window even after nominal death.

- **D** = expected damage per second, using a feasible rotation of equipped attacks. Respect timing, trigger conditions, cooldowns, expected crits and charge generation. Count each available action window once. A second binding cannot double throughput.
- **E** = max HP divided by the fraction of incoming damage that reaches hull. Include expected dodge, shields and mitigation; credit healing only up to missing health. Cap combined prevention at 75% for rating purposes. Scale test hits with max HP (20% each) to keep flat barriers in proportion.
- **Power** = `round(100 × (D / D₀)^0.6 × (E / E₀)^0.4)`. Use the same reference test for the starter denominators: `D₀ = 10`, `E₀ = 100 / (370 / 400) ≈ 108.1`. Doubling offense alone gives 152; doubling both gives 200. Zero offense yields 0 and a loadout warning; keep the free route available.

Recalculate on equip, binding or upgrade changes. Use the same calculation in preview, character sheet and probe launch. Cross-check area attacks against packs and defensive builds against bosses before trusting the score. If equal-Power builds perform very differently, inspect the test rotation and conditional effects first.

### What scales and when

1. Snapshot Power when launching a probe. For ordinary discoveries start with a range of 90–110% of that value, rounded to integers and bounded by the selected sector. Preview any sector limit. Bias rich sites toward the upper end. Provide a free local fallback if a probe fails.
2. Save the seed, range and each mission's exact rating **M** on discovery. Easier objectives sit near the low end, hunts and bosses near the high end. Changing gear updates the comparison only. Returning stronger should make a familiar mission easier. Repeated scans cannot reroll a known planet.
3. Use **M** for enemies, resource budgets and loot. Never rescale on deployment. Engine class opens sectors; core limits investment in gear. Use authored sector milestones and a fixed final boss rating so unequipping gear cannot lower campaign gates. This proposes simplifying the overlapping access rules in [progression](PROGRESSION_SYSTEM.md).

## Mission balance

At M = 100, try a raider at 40 HP / 12 contact damage and a drone at 20 HP / 8 projectile damage. That gives two clean starter attacks per raider and one per drone. Start with isolated threats, then combine roles. Telegraph heavy attacks and allow space to recover. Increase pattern complexity through sectors; keep projectile speed and traversal requirements independent of Power.

For the first simulation use `s = M / 100`. Multiply base enemy HP and damage by `s`, rounding once at spawn. This assumes balanced offense and defense growth. Check hits to kill and survive separately for specialized builds. Bosses need their own phase and damage budgets. Avoid multiplying enemy count, HP and damage together as difficulty rises.

**Resources:** For a standard extraction, try 4 guaranteed scrap plus 8 recoverable mineral units at M = 100. Multiply both by `sqrt(s)` and round; split minerals roughly 75/25 primary/secondary. First route guarantees at least 4 scrap, enough for the first hull upgrade. Give Salvage extra scrap and rich sites extra minerals. Track rewards per minute, including travel, retries and terminal time. Aim for a useful purchase every 1–2 early clears even with poor gear luck.

**Settlement proposal:** Stage finds during play. At extraction commit cargo, minerals, scrap, objective progress and the mission receipt together, once. On failure discard unbanked finds, preserve prior inventory and show what was lost. A retry must never duplicate rewards. This changes the prototype's immediate gear banking and needs a playtest.

### Gear scarcity and quality

Roll a budget for the whole mission. A host with installed parts counts as one find; a loose submodule counts as one. Consumables, scrap and minerals are separate. Allocate finds to eligible encounters or caches and deliver any unclaimed guaranteed reward at extraction. Extra spawns never mint more rolls. Seed the budget per attempt and persist it through reloads.

| Campaign anchor | Gear per successful mission | Installed parts on trick hosts: 1 / 2 / 3 | Submodule quality: common / uncommon / rare or better |
| --- | --- | --- | --- |
| Opening | 1 guaranteed + 20% second | 100 / 0 / 0% | 95 / 5 / 0% |
| Midpoint | 1 + 50% second | 70 / 28 / 2% | 60 / 32 / 8% |
| Final sector | 1 + 90% second + 25% third | 25 / 55 / 20% | 25 / 45 / 30% |
| Postgame initial target | 2 + 50% third | 10 / 50 / 40% | 10 / 40 / 50% |

Interpolate probabilities using mission Power between fixed campaign anchors, never hours played. Keep opening hosts level 1 with low base damage. For initial tests map M = 100 to level 1, add one host level per 20 Power above 100, and introduce ±1 variation after the opening. Tune against the existing +10 base trick rating per level and additional socket effects. Keep loose parts and Ultimates out of the pool until usable. Start with 75% hosts after loose parts unlock. Split the upper rarity pool only after testing rare items. Keep increasing item level and challenge after the campaign while capping drop volume.

## Campaign pacing

| Active hours | Milestone and new decision |
| --- | --- |
| 0–2 | First clear, replacement attack, local hunts, basic upgrades and first engine objective |
| 2–10 | Target minerals with probes, unlock additional bindings and workshop tools, deploy a drill, beat a sector guardian |
| 10–20 | Coordinate expeditions and orbital collection, build around an Ultimate, specialize sockets and tackle mixed enemy groups |
| 20–30 | Optimize a build against sector bosses, complete the final approach and defeat the campaign boss |
| 30+ | Keep ship, planets and equipment. Discover higher-Power missions and modifiers, chase stronger rolls, earn prestige for no-hit bosses, restricted builds and escalating clears |

The original 96-clear forecast had a 22.4-hour median. Adding five objectives per sector brought the forecast near 30 hours when routes were 96–112 segments long. Shortening them to 18–22 segments cut travel time. The [price comparison](SIMULATION.md#price-comparison) tested the effect of asking players to fund more expensive upgrades and travel. The current build adds [saved stages](#multi-stage-missions) to later missions. Validate mission lengths with real runs. Gate the finale on objectives, never elapsed hours. Avoid mandatory idle waits or dependence on a particular random drop.

## Development and validation order

1. **Playable round trip.** Reuse `MissionTerminal`, `GameState`, `DiscoveryRecord` and `MissionResults`. Add an isolated fresh-save fixture and a save version. `TrickModule.Starters()`, equipment validation and `PlayerLoadout` currently supply extra gear or bindings. Support genuinely empty slots throughout combat and UI. Preserve existing saves and keep the full kit for test scenes. Rescale the current 5 HP player, enemy hits, healing, hazards and barriers together.
2. **One persistent planet.** Share a deterministic C# Power calculator between terminal and simulator. Store the band and mission ratings. Verify starter = 100, duplicate bindings have no effect, changing gear moves the preview, and a saved hunt stays at 110 after an upgrade and reload.
3. **One complete economy.** Replace per-kill `GameState.DropEquipment` rolls and immediate saves with the mission budget and settlement. Add cargo decisions, one ship upgrade and a second probe. Test failure, retry, save interruption, full storage and dismantling protections. Current playtest behavior is documented in [trick submodules](TRICK_SUBMODULES.md).
4. **Simulate before expanding.** Run at least 10,000 seeded campaigns per tuning pass using shared combat, reward and cost functions. Compare balanced, attack-heavy, defensive and unlucky builds; vary execution skill, route choice, job usage and spending. Log seeds and report p10/median/p90 for clear time, deaths, finds, meaningful upgrades, resource shortages, time per gate and first boss victory. Include players who stall or never finish.
5. **Playtest gates.** Check early/mid means against 1.2–1.5 finds per clear, no forced waits, a median first victory near 30 hours (initial window 28–34), and manageable gaps between equal-Power builds. Compare simulated times to recorded runs before adding sectors. Investigate dominant farming routes, power inflation and dry spells. Test ten postgame difficulty steps for continued viable upgrades.
6. **Expand in order.** Add workshop depth, mining and expeditions, sector bosses and finale, then prestige challenges. Plan the cinematic and tutorial around the proven opening.

## Decisions for the first playtest

- Should a failed mission lose all new gear, or let the player rescue one find?
- Should selling pay scrap, or is there a separate currency with a distinct use?
- Should industry advance only during active play, or also while the game is closed?
