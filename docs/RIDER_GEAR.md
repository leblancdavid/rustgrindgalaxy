# Rider gear: Visor, Hull and Board

**3D campaign.** Equip one of each alongside the six riding controls. Each piece has one mineral, a level, a quality and **1–5 distinct passive bonuses**. It has no active ability, trigger sockets or input. A rare [Attunement](#rare-combo-synergies) can appear as an extra line.

| Slot | Specialty | Empty slot | Equipped |
| --- | --- | --- | --- |
| Visor | Offense | Black glass | Tinted glass, a new lens profile and swept helmet fins |
| Hull | Defense | Gray armor with steel shoulder guards | Outer shoulder plates, a frame around the chest seal and mineral paint on the suit |
| Board | Movement and agility | White board and hover beam | Curved deck, nozzle housings, energy pattern, steering exhaust and matching light |

Open **Inventory** aboard ship or during a mission. Highlight a visor, hull or board in the bag to see Ren turn in the proposed kit. **By type** groups the spares by slot. Reduced Motion holds the preview still. Select the piece with **A**, **Enter** or a click. Focus moves to its matching slot under **Rider gear** and the inspector compares the bonuses. Select the slot to equip, or press **B / Esc** to cancel. Drag-and-drop also works. During rides, **X / F** quick-equips a spare.

Choose **3D view** to [inspect a single find](art/EquipmentReview.jpg), including cargo during a ride. On a controller, use **RT** to focus the inspector, then **Up** from its top row for **3D view**. Each mark on the dial is a 30° step. **Stop** pauses the turntable; **−30°** and **+30°** also stop the spin. With Reduced Motion on, the part starts still.

[Arcade paint and trails](GAMEPLAY_REVIEW.md#style-and-arcade) change the suit color and board wake independently. Choose **Original** and **Mineral** to follow your kit’s colors again. Cosmetics stay with the campaign slot when switching presets.

Use **LT / Tab** to switch between the bag and the rider. Press **A / Enter** on a worn piece to highlight **Unequip** above the grid. Confirm to return it to the bag and restore the slot’s original appearance, or press **Down** to browse matching spares. Other slots keep their fittings. Aboard ship, **Manage** saves the three pieces with each loadout. The permanent hull and armor upgrades at Systems still affect base HP.

[Compare the finishes](art/EquipmentFinishes.jpg). The top half shows six Legendary sets. Follow the angle of the visor fins from the pickup to the helmet, then compare Azure’s low deck with Umbra’s high tips. The bottom half keeps the mineral at Azure. Common and Uncommon share a finish, Rare and Epic gain extra trim, Legendary adds brass and Unique adds fins, plates or higher kicktails. These details are cosmetic. The listed passives and synergies determine the gameplay bonuses.

![Default rider, mineral colors and the three mission drops](art/RiderGear.jpg)

## Changing equipment on a ride

Each drop shows its name, [item icon](GAMEPLAY_REVIEW.md#reading-item-icons), mineral colors and level diamond. The diamond’s color shows quality. Look for a visor, chest plate or board with mineral-colored accents. A round trick disc shows each distinct mineral once. A loose submodule has gold chip contacts and uses its active ability’s name and symbol. Simultaneous drops stack near the rider for 2.4 seconds of riding time.

[Watch the 3D cases rotate](art/EquipmentTurntable.webp). A trick case shows **Start**, **During** and **Complete** from left to right on either face. Empty sockets expose their contacts. Kickflip’s starter Ice Lance sits on the right, under Complete. A loose part shows one larger mineral inside a brass ring. Count the pins along one edge of a case for its quality, from one for Common to six for Unique.

Open **Inventory** to pause. A mint underline marks unbanked cargo. You can equip both stored and newly found modules. Loose parts are available for inspection; installation, scrapping and preset management stay aboard ship. A swap preserves position, velocity, hull percentage, cooldowns and combo history. A trick already in progress finishes with its original technique, duration and sockets. The next activation uses the new binding.

Extraction saves the final bindings together with cargo. A failed or abandoned mission discards both the finds and the loadout edits, restoring the kit you launched with. Falling or respawning during the same mission keeps the changes. Practice still uses temporary equipment and resets its damage meter on a swap.

## Campaign drops and levels

These are initial playtest values in [Campaign.cs](../scripts/game/Campaign.cs) and [RiderGear.cs](../scripts/modules/RiderGear.cs). Successful area clears include free revisits. In a [multi-stage mission](CAMPAIGN_LOOP.md#multi-stage-missions), only the last stage can award rider gear. Each approach awards one regular find.

| Successful extraction | Extra rider gear |
| --- | --- |
| 1 | None. Nose grab with Chain Lightning is the first regular find. |
| 2 / 3 / 4 | Guaranteed Visor / Hull / Board, respectively. Mineral, quality and bonuses are rolled. |
| 5 onward | One additional piece with **35%** probability on a regular mission or **75%** on a guardian mission. Each slot is equally likely. |

Each of the six minerals has equal weight. The bonus uses a separate seed and leaves the regular cargo and tuner rolls intact. On the first eligible defeat, a 3D model appears above Ren and moves into the pack. With reduced motion the model holds still and disappears. If you extract without defeating an enemy you still get the same roll. The piece enters your inventory once, on extraction. Failure forfeits it and preserves your place in the introductory sequence.

Mission Power sets the level and quality independently of the slot. Below Power 120, gear is level 1. From 120 onward, roll `1 + floor((Power − 100) / 20)` plus −1, 0 or +1, limited to levels 1–21. Each level above 1 adds **2% of the base roll**, up to +40% at level 21. A +10% Flip damage roll at level 11 contributes +12%. Gear has a fixed level; Augments works on tricks and submodules.

The [five bars](GAMEPLAY_REVIEW.md#reading-item-icons) rate each passive before level scaling. Hover over that 12% bonus to see its 10% base roll in the 6–12% range. Only a base roll of 12% earns five gold bars. Larger reductions also earn more bars: 16% less projectile damage is the best roll and 8% is the weakest.

| Mission Power | Gear level | Common | Uncommon | Rare | Epic | Legendary | Unique |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 100 | 1 | 95% | 5% | 0% | 0% | 0% | 0% |
| 300 | 10–12 | 60% | 32.5% | 5% | 1.75% | 0.75% | 0% |
| 500 | 20–21 | 25% | 45% | 20% | 7% | 2.5% | 0.5% |

These percentages are conditional on finding a piece. Quality follows the same curve as campaign submodules. See [quality and rolls](#rider-gear-quality-and-rolls) for the number of bonuses.

## Passive pools

Each piece draws from its mineral's **five shared properties** and **four properties specific to its slot**. Boards have a fifth choice for [momentum](#momentum). Each mineral adds an [air flip bonus](#air-flips) to one slot. Visors and Boards also get up to two [trick family choices](#trick-family-damage-and-speed) in their slot-specific pool. For example, any Lumen piece can extend the combo window. A Lumen Visor can also improve flip damage, a Lumen Hull can increase shield capacity, and a Lumen Board can speed up flips.

The [shared catalog](../scripts/modules/PassiveCatalog.cs) contains **116 distinct properties**: 72 original passives, [12 new shared properties](#new-shared-passives), 18 in the **New** columns of the slot tables, eight for trick families, three for momentum and three for air flips. The Visor, Hull and Board restrictions apply only to rider gear. [Submodule rolls](#submodule-rolls) also depend on the installed trick.

Ranges are starting values for playtesting. **pp** means percentage points. A minus sign indicates a reduction. Matching mineral damage rolls in 1.5% steps: 4.5%, 6%, 7.5% or 9%.

### Shared by Visor, Hull and Board

| Mineral · element | Utility 1 | Utility 2 | Utility 3 |
| --- | --- | --- | --- |
| Cinder · Fire | +8–15% object break radius | +5–10 pp extra scrap chance on enemy defeat | +8–15% explosion radius |
| Solar · Shock | +5–10% Ultimate charge earned | −3–6% submodule cooldown time | +6–12% speed boost duration |
| Umbra · Void | −6–12% enemy detection range | +8–15% curse and weaken duration | +6–12% enemy attack delay from interrupts |
| Azure · Cold | +8–15% rail snap distance | +10–20% chill and freeze duration | +6–12% trick input buffer duration |
| Verdant · Acid | +10–20% pickup attraction radius | +10–20% pickup travel speed | +5–10 pp extra material chance from crates |
| Lumen · Radiant | +8–15% target acquisition range | +8–15% mark duration | +5–10% combo window duration |

#### New shared passives

These two choices per mineral join the three above. Each modifies an existing mechanic. They use the normal shared rolls for the item's quality.

| Mineral | Utility 4 | Utility 5 |
| --- | --- | --- |
| Cinder | +8–15% contact strike radius during flips and grinds | +10–20% enemy stagger duration from direct hits |
| Solar | +10–20% faster power buildup while holding a grab | +15–30% speed gained from perfect landings |
| Umbra | +6–12% time between an enemy's attack warning and release | −4–8% speed of enemy bullets that fly straight |
| Azure | +10–20% faster buildup of manual rotation in the air | +5–10% rail entry angle tolerance |
| Verdant | +10–20% time a worn rail supports the rider | −5–10 pp of carried minerals lost on destruction |
| Lumen | −15–25% balance shift at rail joints | +1–2 pp Ultimate charge per perfect landing |

**Example · two rewards for one landing.** Equip a Solar piece with +25% perfect landing speed and a Lumen piece with +2 pp perfect landing charge. Land one aerial trick perfectly. The speed boost rises from 0.9 to 1.125 m/s where the speed cap allows. Base landing charge rises from 20% to 22% (15% for the trick plus 7% for precision). Both use the [normal perfect landing rules](GAMEPLAY_REVIEW.md#ride-recover-extract). Neither needs a synergy roll.

**Limits after stacking:**

- **Cinder:** Keep one [contact strike](../scripts/player/PlayerController.Combat.cs) per enemy per trick. Cap extra [stagger time](../scripts/enemies/EnemyBase.Motion.cs) at 20% (0.40 → 0.48 s). Repeated hits during that stagger cannot extend it. Preserve enemy immunities.
- **Solar:** At +20% buildup, a [During socket on a grab](../scripts/player/PlayerController.Sockets.cs) reaches 2× power after 0.83 s of grip instead of 1 s. Preserve its pulse timing and the actual grip time needed for Hold Fast. Landing speed still caps at 1.6× ground speed.
- **Umbra:** Cap extra [windup time](../scripts/enemies/BiomeMob.cs) at 20% and [bullet slowdown](../scripts/projectiles/BulletProjectile.cs) at 15%. Keep each warning in sync with release and preserve bullet range. Exclude boss attacks from both rolls.
- **Azure:** Manual steering reaches full [rotation speed](../scripts/player/PlayerController.Visual.cs) sooner. Trick duration stays fixed. At +10%, the board can meet a [rail](../scripts/player/PlayerController.Utility.cs) at 66° from its slope instead of 60°. The upright safety check still applies.
- **Verdant:** At +20%, a [worn line](../scripts/world/GrindRail.cs) lasts 1.32 s instead of 1.10 s across all linked sections. Cap mineral protection at 20 pp. A 10 pp roll reduces [destruction loss](../scripts/world/World.cs) from 50% to 40% of carried minerals, rounded down across all types. Scrap loss, quotas, falls and mission failure rules stay unchanged.
- **Lumen:** Reduce only the sudden [balance change at a joint](../scripts/player/PlayerController.Grind.cs). Keep ordinary drift and steering separate. Cap the extra perfect landing reward at +4 pp before general charge modifiers. Award it once per landing with an equipped, inactive Ultimate.

### Visor · offense

| Mineral | Damage type | Attack bonus 1 | Attack bonus 2 | New · direct hits |
| --- | --- | --- | --- | --- |
| Cinder | +4.5–9% Cinder damage | +3–6% all damage dealt | +10–20% critical hit damage | +8–15% damage within 4 m |
| Solar | +4.5–9% Solar damage | +2–4 pp critical chance | +6–12% damage above normal riding speed | +8–15% damage while grinding |
| Umbra | +4.5–9% Umbra damage | +8–15% damage to targets below 30% HP | +8–15% damage below 50% hull HP | +8–15% damage to isolated targets |
| Azure | +4.5–9% Azure damage | +8–15% damage to chilled enemies | +8–15% damage to airborne enemies | +6–12% damage while the rider is airborne |
| Verdant | +4.5–9% Verdant damage | +8–15% damage over time | +6–12% damage to corroded enemies | +8–15% damage to grouped targets |
| Lumen | +4.5–9% Lumen damage | +6–12% damage to marked enemies | +6–12% damage while shielded | +8–15% damage from 10 m or farther |

Only the damage type column requires matching attack damage. Check the new conditions at impact. A target is grouped if another living enemy is within 4 m of it; otherwise it is isolated. A group of five grants the same bonus per hit as a pair. A grinding rider counts as on a rail, even high above the ground.

### Hull · defense

| Mineral | Defense 1 | Defense 2 | Defense 3 | New · protection |
| --- | --- | --- | --- | --- |
| Cinder | +5–10% maximum hull HP | −6–12% contact damage taken | −10–20% knockback received | −10–20% explosion damage taken |
| Solar | +2–4 pp dodge | +8–15% reflected damage | −6–12% damage taken while grinding | −6–12% damage taken above normal riding speed |
| Umbra | +1–3% direct trick damage converted to repairs | −8–15% damage taken below 50% hull HP | +6–12% invulnerability after taking damage | −8–15% damage from attackers within 4 m |
| Azure | −6–12% damage taken while airborne | −10–20% failed landing recovery time | −8–16% projectile damage taken | −8–15% damage from airborne enemies |
| Verdant | +6–12% hull repairs received | +0.3–0.6% maximum hull HP repaired per second | −10–20% harmful status duration | −6–12% damage taken at or above 80% hull HP |
| Lumen | +8–15% shield capacity | +8–15% shield recharge rate | Armor: −3–6% all damage taken | +10–20% timed shield duration |

Use the existing all-damage reduction stat for gear armor. The ship's Armor upgrade still adds base HP. Check hull thresholds before the hit. Shield bonuses require an existing shield source; duration extends timed Hardlight Shield and Adaptive Shell barriers only.

### Board · movement and agility

| Mineral | Movement 1 | Movement 2 | Movement 3 | New · handling |
| --- | --- | --- | --- | --- |
| Cinder | +6–12% ground acceleration | +5–10% forward burst strength | +6–12% uphill speed retention | +6–12% downhill acceleration |
| Solar | +5–10% grind speed | +4–8% maximum ground speed | +4–8% trick speed | Recover 6–12% of speed lost on rail entry |
| Umbra | +6–12% dash distance | +6–12% acceleration toward enemies | +5–10% lateral speed while descending | +10–20% acceleration when reversing direction |
| Azure | +4–8% jump height | +8–15% air acceleration | −4–8% falling gravity | +10–20% Ollie charge rate |
| Verdant | −5–10% coasting friction | +5–10% landing speed retention | +6–12% rebound height | +20–40% time to release a charged jump after leaving an edge |
| Lumen | −6–12% rail balance drift | +6–12% balance correction strength | +5–10% safe landing angle tolerance | +10–20% perfect landing angle tolerance |

- **Solar:** Recover a fraction of the speed lost when catching a rail. Joining a linked section gives no second gain. Keep the existing speed limits.
- **Azure:** Divide full charge time by `1 + charge rate` on ground and rail. At +20%, 0.50 s becomes about 0.42 s. Full jump height stays the same. The meter and Full Charge synergy use the same threshold.
- **Verdant:** At +40%, the current 0.10 s grace period becomes 0.14 s. The rider must already be charging at the edge.
- **Lumen:** At +20%, the Perfect grade extends from 5° to 6° either side of the slope. The extra speed impulse and Ultimate charge still require a completed air trick. Safe landing tolerance governs whether the rider stays on the board.

### Trick family damage and speed

Visors can roll **damage** for a family and Boards can roll **speed**. For example, an Azure Visor can roll Flip damage, Grab damage or both. Each uses one of the item's ordinary passive lines.

| Family | Eligible minerals | Visor | Board | What speeds up |
| --- | --- | --- | --- | --- |
| Flip | Solar, Azure, Lumen | +6–12% Flip damage | +6–12% Flip speed | Finish the rotation sooner and start the next trick or land. |
| Grab | Umbra, Azure, Verdant | +6–12% Grab damage | +6–12% Grab speed | Reach the board and finish the release sooner. Hold time and power buildup stay independent. |
| Grind | Cinder, Verdant, Lumen | +6–12% Grind damage | +10–20% Grind completion speed | Qualify for Complete sooner, including when you lose balance. Rail travel speed stays the same. |
| Ultimate | Cinder, Solar, Umbra | +8–15% Ultimate damage | +5–10% Ultimate attack speed | Timed attacks in the Ultimate's During socket fire more often throughout the full activation. |

Each pair of families appears together on one mineral. Opposites on the [mineral wheel](COMBO_SYNERGIES.md#wheel-of-elements) cover all four between them. Both Ultimate properties become eligible when the campaign unlocks Overclock in sector three.

**Damage follows the source.** Apply the family bonus once to damage from the trick's sockets and contact strikes, regardless of attack mineral. Delayed hits, corrosion and stored detonations keep the family that created them. A grab's Acid Spit keeps Grab damage when the rider catches a rail. A grind's own attacks get Grind damage. Solar's separate *damage while grinding* checks the rider's state at impact.

During Overclock, a Kickflip's Ice Lance gets Flip damage and Overclock's Halo Blades get Ultimate damage. For a single contact hit shared by both, use the flip or grind when present and otherwise use the Ultimate. Keep healing, shields and movement effects unchanged.

Add family damage to the applicable generic, mineral and conditional bonuses. For example, a 25-damage Ice Lance on Kickflip with +8% Flip damage from a Visor and +6% Azure damage deals **28.5** before criticals and other modifiers. Move it to an equally powerful grab and it deals **26.5**. The Visor still benefits flips.

**Speed follows the trick's timing.** For flips, grabs and grinds, add general trick speed and the matching family speed, cap the sum at 50%, then divide the [tuned time](../scripts/modules/TrickModule.cs) by `1 + combined speed`. The trick's power rating and attack intervals stay the same. With +8% trick speed and +12% Flip speed, a 0.50 s Kickflip takes about **0.42 s**. Check **Inventory → Changes** for the timing of other equipped tricks and any change in [During pulses](TRICK_SUBMODULES.md#playing-and-balancing-the-first-build). A shorter flip can lose Shatter's second pulse.

**Ultimate attack speed** divides the interval between [timed offensive pulses or ticks](../scripts/player/PlayerController.Sockets.cs) by `1 + Ultimate attack speed`. Cap this bonus separately at 50%. At +10%, Halo Blades goes from 0.150 s to about 0.136 s between cuts. Overclock still lasts four seconds. Charge gain, immunity, Start and Complete timing, distance and contact triggers keep their usual rules. Show **Inactive · needs a timed During attack** when the equipped Ultimate cannot benefit.

## Momentum

These bonuses can appear on Boards and as extra chip rolls. The bottom-left [momentum meter](GAMEPLAY_REVIEW.md#manuals-momentum-and-wall-rides) shows the current speed bonus. Check the Movement page in rider stats for your equipped bonuses.

| Minerals | Base roll | Total cap | Example |
| --- | --- | --- | --- |
| Cinder, Verdant | Maximum momentum +6–12% | +50% | At +10%, the meter holds 110 points and reaches +26.4% speed. |
| Azure, Lumen | Momentum gain +8–16% | +50% | At +10%, a 15 m grind adds 13.2 points. Landing penalties stay the same. |
| Solar, Umbra | Momentum speed bonus +5–10% | +40% | At +10%, 50 points give +13.2% speed and 100 points give +26.4%. |

## Air flips

Steer Ren through a full front flip or backflip to trigger these bonuses. Any rider can earn the [active multiplier](COMBO_SYNERGIES.md#air-flips) and momentum without gear. The damage and defense rolls apply once while the combo has at least one air flip. Speed triggers on each full turn.

| Minerals | Gear | Base roll | Total limit | Applies to |
| --- | --- | --- | --- | --- |
| Cinder, Umbra | Visor | Direct trick damage +6–12% | +40% | Direct Flip, Grab and Grind hits, added to other damage bonuses. |
| Solar, Azure | Board | Speed boost +4–8% | +20% | Adds that share of ground speed in the direction of travel, up to 1.6× ground speed. Requires at least 3 m/s horizontally. |
| Verdant, Lumen | Hull | Damage taken −8–15% | −30% | Incoming hits, including the hit that breaks the bonus. Normal mitigation limits apply. |

All three can roll on Flip and Grab chips. Grind chips can also roll the damage and defense bonuses.

## Submodule rolls

Each mineral offers five shared, four Visor, four Hull and five Board properties, one air flip bonus and **damage and speed for each of two trick families**. These are the pools before applying rider slot or trick compatibility rules:

| Mineral | Family 1 · damage and speed | Family 2 · damage and speed | Before sector 3 | Sector 3 onward |
| --- | --- | --- | ---: | ---: |
| Cinder | Grind | Ultimate | 21 | 23 |
| Solar | Flip | Ultimate | 21 | 23 |
| Umbra | Grab | Ultimate | 21 | 23 |
| Azure | Flip | Grab | 23 | 23 |
| Verdant | Grab | Grind | 23 | 23 |
| Lumen | Flip | Grind | 23 | 23 |

Each random submodule has one active plus **1–3 different passives**. The first bonus follows the trick across minerals. Offense gets matching damage or speed; Defense, Movement and Utility get speed. Ultimate uses charge gain for that speed roll. Further rolls come from compatible properties of the part's mineral. See [quality and transfer rules](TRICK_SUBMODULES.md#rolling-and-reading-the-catalog). Combo synergies stay on tricks and rider gear.

**Example:** A Rare Azure Ice Aegis with +12% Flip speed and −10% projectile damage taken gives +12% Grab speed on a grab or +20% Grind completion speed on a grind. The projectile protection works on all three. On an Ultimate the same part gives +20% Ultimate charge and −20% projectile damage taken, including the host’s 2× multiplier before caps. This example assumes rank zero.

Each family property has a single stat ID. A submodule's active determines its mineral and upgrade recipe. [Rolling](../scripts/modules/SubmoduleCatalog.cs) and [save validation](../scripts/game/GameState.Workshop.cs) use the same definitions. The [catalog checks](../tools/TrickFixtures.Gear.cs) cover 138 mineral/property combinations across 116 stats, including both sides of the unlock.

## Rider gear quality and rolls

| Quality | Slot-specific | Shared | Total |
| --- | ---: | ---: | ---: |
| Common | 1 | 0 | 1 |
| Uncommon | 1 | 1 | 2 |
| Rare | 2 | 1 | 3 |
| Epic | 3 | 1 | 4 |
| Legendary | 3 | 2 | 5 |
| Unique | 3 | 2 | 5 |

Draw without replacement from each pool. For Unique, roll each value twice and keep the more beneficial result. Choosing three slot-specific and two shared properties gives **40 five-line combinations per Hull mineral**, **200 per Visor mineral** and **350 per Board mineral** before rolling values. Before Ultimates unlock, Cinder, Solar and Umbra have 100 Visor and 200 Board combinations each.

**Example · two Rare Azure pieces:** A Board rolls +6% jump height, +15% Ollie charge rate and +10% rail snap distance. A Hull rolls −12% projectile damage taken, −15% failed landing recovery time and +8% rail snap distance. Wear both for **+18% rail snap distance** alongside the four slot-specific bonuses.

Add gear and submodule contributions together before applying [rider limits](../scripts/modules/RiderStats.cs). Gear contributes once while equipped. Keep the current 60% critical chance, 35% dodge, 15% life leech, 50% trick speed and 50% combined passive damage reduction limits. The Ultimate's double passive multiplier applies only to its own parts.

## Rare combo synergies

**Attunement** has a **2% chance per piece** at any quality, including the first three pieces. Each piece can carry one synergy in addition to its full passive count. Equipping it adds a rule to [combo chains](COMBO_SYNERGIES.md#counting-and-timing).

Finish a flip, grab or grind with at least one socket matching the gear's mineral. Once per piece per combo, give **+10%** to the matching role on the next trick that has that role: **Visor → Offense**, **Hull → Defense**, **Board → Movement**. The follow-up can use any mineral.

For example, with a Solar Visor synergy, finish Nose Grab with Chain Lightning, then start Kickflip. Its Ice Lance gains 10% (25 → 27.5 at base output). The Visor fires nothing itself. Keep the usual +50% combined cap per socket, combo resets and Ultimate exclusion. Passive values stay constant.

## Questions for the first playtest

- **Usable drops:** A critical damage roll needs critical chance. Dash distance needs Shadow Dash. Should one-line drops exclude bonuses that need a second item? Show prerequisites in the comparison so these choices are clear.
- **Stacking:** Test three pieces of the same mineral alongside upgraded submodules. Compare extra scrap and materials per clear, charge gain and time spent at stat caps. Three five-line pieces add up to 15 passives.
- **Drop frequency:** A three-passive submodule has a 3-in-21 chance (14.3%) to include a particular eligible stat after the unlock. Check how many clears it takes to find a desired combination.
- **Progression:** Across 126 required clears without revisits, expect `3 + 116 × 0.35 + 6 × 0.75 = 48.1` pieces, roughly 16 per slot. Assuming independent rolls, the chance of finding at least one Attunement is `1 − 0.98³ × 0.993¹¹⁶ × 0.985⁶ ≈ 61.9%`. Check the time between useful swaps against the [campaign forecast](SIMULATION.md#current-forecast). Power estimates favor damage and survival, so a better-handling Board can show no Power gain.
