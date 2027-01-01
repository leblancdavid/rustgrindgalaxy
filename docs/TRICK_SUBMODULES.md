# Trick modules, submodules and effect catalog

**3D campaign:** Flip, Grab, Grind and Ultimate share three trigger slots. Ollie and older gear retain [original properties](MODULE_PROPERTY_POOLS.md). A new rider starts with Kickflip (Ice Lance on completion, 10% shorter recovery from failed landings) and Grind (Hardlight Shield on entry, +6% balance correction). The first extraction awards Nose Grab with Chain Lightning. Entering Verdant Rift adds Overclock. The full-kit test fixture starts with all six action bindings populated.

The offense rows give live base damage for the 3D campaign. Other rows include design targets; see [playtest priorities](#playtest-priorities) for current approximations.

## Playing and balancing the first build

- **Inventory (I):** Bind a flip or grab to each of 1–3 (A, B, X). Tap for a full grab or hold to extend the grip. A physical module bound to several keys contributes passives once. Space (A) jumps, Shift (Y) grinds and 4 (LB) activates the Ultimate. Release A to take off, then press it again for trick 1. Controls are remappable.
- **Reading equipment:** The [icon key](GAMEPLAY_REVIEW.md#reading-item-icons) explains grip positions, half turns, socket chips, mineral stripes and level diamonds. The diamond color shows quality. A star inside it marks a Chromatic chip. For a replacement, **Changes** shows effective totals and **Parts** lists each outgoing and incoming source under the stat it affects. The result includes ranks, Ultimate scaling, shared bindings and caps. A negative value such as −10% contact damage taken reduces incoming damage.
- **Trick details:** Start, During and Complete always appear in that order. The lit segment shows the trigger. **Combined passives** adds matching bonuses across the trick’s chips, including level and Ultimate multipliers. A shared trick counts once. Select a chip to see when it fires and its own contribution. The five bars rate the base roll for the fitted trick. Hover over a bonus for its range. These passive bonuses apply while the trick is equipped.

- **[Air flips](COMBO_SYNERGIES.md#air-flips):** Steer the rider through 360° for ×2 active output on Flip, Grab and Grind sockets for the rest of the combo. Two turns give ×3. A turn during a trick can boost its next pulse or finish. Equipped board tricks have their own rotation and timing.
- **Attack range:** The [inventory inspector](GAMEPLAY_REVIEW.md#trick-combat-and-loot) uses the targeting rule for the installed trigger. Halo Blades aims on Start or Complete and orbits during a hold. Gravity Well aims on Start or Complete and opens 2.25 m ahead during the trick. Void Rupture changes from a burst to a contact attack during the trick. A grab runs During while the rider grips the board, even on a tap.
- **Repeat scaling:** Consecutive starts of the same equipped module scale active output to 100%, 50%, then 25% for all further repeats. Landing on the ground or starting a different module immediately restores full power. A grind counts as a trick. Linked rail sections continue the same grind. Keys that share an item share its penalty; a separate copy counts as a different item. **Next** previews repeat power on every affected key. Empty Start sockets and canceled tricks count. Waiting in the air leaves the penalty in place even if the scoring combo expires. A weaker repeat cannot prolong a stronger timed buff. Ultimate output is independent.
- **Character (C):** The terminal preview uses the player scene and the same equipment and upgrade calculations as the mission. A mission snapshot includes fractional hull and shield HP, speed, charge and temporary effects. The four passive pages show upgraded contributions, including the Ultimate multiplier, then apply caps to the sum. Intrinsic flip and grab properties apply to their own techniques. A mixed strike applies each mineral bonus to its own damage component.
- **Timing:** A separate trick key can queue an attack up to 200 ms before starting a jump or during the charge. A shared jump button needs a fresh press in the air. Trick buffer extends the pre-jump interval and the grind input window. Repair, Heat Screen, Hardlight Shield and individual reactive defenses have separate cooldowns. Relay advances these timers; shield recharge affects Hardlight and Adaptive Shell.
- **Power:** Start at 100 and add 10 per level above one. Multiply by the technique's difficulty and its authored time relative to the family baseline (Flip 0.50 s, Grab 0.44 s, Grind 0.30 s, Ultimate 4 s). Divide power by 100 to get the active multiplier. The workshop displays this as an output rating. Repeated flip attacks split a fixed budget across their ticks.
- **[During buildup](#during-buildup):** A grab reaches 2× power after one second of grip. A moving grind reaches 1.25× after two seconds in green. Amber holds that bonus and red drains it. Watch the multiplier beside the active icon and the cyan bar for the next pulse or distance trigger.
- **Grind:** Start on rail entry and sustain while moving. After the technique's minimum time, an ollie, the end of the rail or a balance slip triggers Complete. Linked rails preserve progress. Slipping early still preserves [momentum](GAMEPLAY_REVIEW.md#manuals-momentum-and-wall-rides).
- **[Mineral rails](ENVIRONMENT_INVENTORY.md#mineral-rails):** The line’s effect works alongside grind sockets. Green Verdant repairs hull, blue Azure sets up Shatter and black Umbra centers balance on climbs. Each airborne transfer starts a new grind. A charged jump from the gold bars uses a launch speed set for local gravity and the next landing. The usual sockets still fire; takeoff impulses share the powered jump’s speed limit. Complete a flip or grab in the gap and catch the target rail to earn Death Defying. The bonus adds style points without firing extra sockets or advancing a trick objective.
- **[Tap and hold](art/PracticeTricks.jpg):** A tap plays the whole grab. At base speed, Nose grab takes 0.10 s to reach, 0.22 s to grip and 0.12 s to release. Each phase rounds up to a physics step. The first campaign Nose grab has +6% Grab speed. Hold to extend the grip. Timed attacks first fire at grip. Contact attacks require a new enemy and distance attacks require travel. Further presses can queue one follow-up, which starts after release. Compare the last two air tricks with the damage meter in Practice.
- **Movement:** Fit one Movement chip per trick. Blast Lift, Updraft and Ghost Descent share one airborne use of their Start or Complete effect across all tricks and the Ultimate. Land or catch a rail to restore it. Their During effects can still slow your fall.
- **Shatter:** The first pulse chills a fresh target without damaging it. A hit on a chilled enemy consumes the chill for a heavy burst. Watch the **CHILL** timer. For a quick detonation, open with Frost Nova. For a solo attack, hold through 0.65 s of grip or use a long flip. A 0.68 s Double flip pulses twice. At +8% trick speed it takes about 0.63 s, so only the first pulse fires.
- **Ground storage:** Airborne Afterburner and Lubricant Burst keep the strongest pending value through rail transitions until grounded. Their 1.5 s timers start then. Respawning or dying clears stored effects.
- **Drops:** [Campaign cargo](CAMPAIGN_LOOP.md#discoveries-and-cargo) scales with mission Power and requires extraction. The full-kit test fixture uses the earlier independent module, loose part and tuner rolls.
- **[Combo synergies](COMBO_SYNERGIES.md):** Random Flip, Grab and Grind drops have a 5% chance of a bonus line, Ollies 25% and rider gear 2%. Linked gold rings mark the host. Complete the listed condition in a combo to boost matching active sockets, up to +50% per socket. A trick locks in its bonus on start. Passives, Ultimate, base contact attacks and loadout Power are independent of these temporary bonuses.
- **Augments:** Complete a mission, then press **X / F** on a trick at the station to unlock Rocket Kick, one extractor and two installers. [Upgrade the main module or an individual chip](GAMEPLAY_REVIEW.md#managing-chips). A **Common · Module level 3** trick can carry level 0 chips: mission Power determines the starting module level, and the chips start unupgraded. Raising the main module increases the output rating for every socket. Raising one chip increases only that chip’s output and passives.
- **Transfers:** [Craft tools and Common socket parts](CAMPAIGN_LOOP.md#materials-and-spending) at the Foundry. Keep at least one submodule installed. The starter Ice Lance and Hardlight Shield stay installed. You can scrap a loose chip or a removable chip on an unequipped trick for one scrap. Extracted items retain rank, identity and original rolls.
- **Minerals:** Focus 1–10 costs 80 matching minerals in total. Triad, Pentad and Convergence each add ten more levels. Chromatic continues indefinitely. See [recipes](COMBO_SYNERGIES.md#five-submodule-upgrade-tiers) and [gains per level](COMBO_SYNERGIES.md#strength-per-level). Aggregate limits include 35% dodge, 60% critical chance, 15% life leech, 50% trick speed and 50% passive damage reduction. The default limit is 85%; some [shared bonuses](RIDER_GEAR.md#new-shared-passives) have lower caps. The ship's core governs reactor and armor capacity.

## Ultimate tricks

Only a module of type **Ultimate** fits the last action slot. The submodules inside it use the ordinary inventory, extraction, installation and mineral rules. **The host grants the multiplier.** Moving a submodule out removes the Ultimate scaling and keeps its rank.

| Parameter | First playtest value |
| --- | --- |
| Acquisition | Overclock on entering sector three; Ultimate rolls become eligible from that sector. |
| Active | 3× base rating before technique, level, tuning and injection adjustments |
| Passive | 2× upgraded values while equipped, including while the Ultimate is charging; rider caps still apply |
| Timing | Press 4 or LB when the slot reads **READY** to fire Start. During runs independently of normal tricks and Complete fires at expiry. Trick speed leaves the duration intact. |
| Forms | Overclock: 4 s, immune. Supernova: 3 s, 1.25 difficulty. Event Horizon: 5 s, 1.0 difficulty. All support contact attacks. Only Overclock grants inherent immunity. |
| Presentation | Mineral-colored bursts on trigger, with larger attack areas for cones, novas and orbiting blades. The Ultimate can light the ship or mission while Ren continues a normal trick. |

Starter Overclock opens with **Blast Furnace**, sustains **Halo Blades**, and finishes with **Frost Nova**. It stays active when you release a grab, finish a flip or leave a rail. When you unlock Overclock, Halo Blades adds 5% charge gain. The Ultimate slot doubles it to 10%. The full-kit fixture retains its targeting range bonus.

The meter pauses while an Ultimate runs. Damage dealt by an Ultimate, including its finishing attack and delayed hits, earns no charge. If a grab detonates an Ultimate’s Judgment Mark, only the grab’s own damage earns charge.

After Overclock, the Ultimate slot needs **0.9 s** to recover. Landings, normal attacks and moving grinds can refill the meter immediately. Wait for **READY** before activating again. Swapping equipment and using Relay leave the recovery time intact. Supernova and Event Horizon have no inherent immunity or recovery period.

### Catalog in code

- [SubmoduleCatalog.cs](../scripts/modules/SubmoduleCatalog.cs) exposes the pools, quality rules, roll generation, trigger descriptions and mineral damage calculation. `Roll` accepts a seeded `System.Random` for repeatable effect choices and values; each physical item gets a fresh ID.
- [Active definitions](../scripts/modules/SubmoduleCatalog.Actives.cs) have permanent IDs, a role, a mineral, one-shot and sustained descriptions, and a During mode. Pulses fire on entry and repeat at the listed interval. Reactive intervals limit how often a response can fire. Per-target effects remember affected objects until the trick ends. [RideUnits](../scripts/game/RideUnits.cs) displays distances at 20 world pixels per meter.
- [PassiveCatalog](../scripts/modules/PassiveCatalog.cs) specifies minerals, roles, signed roll ranges, steps, units and limits for both submodules and rider gear. `BaseDamageMultiplier` handles generic and matching elemental bonuses only. Combat also checks the originating trick family and conditions at impact.
- Keep IDs stable when editing names or tuning. [TrickModule](../scripts/modules/TrickModule.cs) stores placement, variant, level and tuning. [Workshop operations](../scripts/game/GameState.Workshop.cs) handle transfers and save validation. [Trigger timing](../scripts/player/PlayerController.Sockets.cs) and [combat handlers](../scripts/player/PlayerController.SocketCombat.cs) drive the rider.

Build the .NET project, then run the catalog checks independently of the playable mission:

```sh
godot --headless --script res://tools/TrickSmoke.gd -- --mission-smoke --catalog-only
```

Expect `SUBMODULE CATALOG PASSED`. The check uses the isolated mission smoke save.

## What the player equips

**[Visor, Hull and Board](RIDER_GEAR.md)** each occupy a dedicated passive slot. They roll 1–5 bonuses from the same catalog as submodules. Only rider gear restricts the eligible categories by slot. Compare the [submodule pools](RIDER_GEAR.md#submodule-rolls) and [damage and speed by trick family](RIDER_GEAR.md#trick-family-damage-and-speed).

**Ollie** drops from Power 180 onward. In addition to its takeoff and landing properties, each new jump module rolls one built-in bonus: +10–20% charge rate, +4–8% launch height or +20–40% time to release a charged jump past a ledge. This bonus stays with the Ollie. Starter and previously saved jumps keep their existing properties.

**Flip, Grab, Grind and Ultimate** drop with one to three **submodules**, one per occupied trigger slot. The slot sets **when** the active fires. The submodule sets **what** happens. Moving a submodule requires the [terminal technology and appropriate items](#loot-and-terminal-modification). Its rolls and upgrades travel with it.

| On Start | During | On Complete |
| --- | --- | --- |
| Fires once when the trick actually begins. Queuing an input does nothing yet. | Runs while the trick is being performed. | Fires once on a successful finish, even if the rider is still airborne. |

Each submodule has **one mineral, one active and one to three distinct passives**. Its active belongs to Offense, Defense, Movement or Utility. Any trigger can take a Movement chip, up to **one per trick** including Grind and Ultimate. Swap that chip directly to replace it. Other roles can repeat. Drops follow the same rule. When loading older gear, the first Movement chip in Start → During → Complete order stays installed. Extra Movement chips return to the bag with their rolls and upgrades at no cost.

**Passives count while the host is equipped.** Flip damage benefits all equipped flips. General bonuses such as maximum hull apply across the loadout. Stowed equipment contributes nothing. The same active can have different results on another trick because timing, power rating and channel duration can change.

### Two example items

| Equipped trick | Slot | Submodule | Always-on bonuses | What happens |
| --- | --- | --- | --- | --- |
| Kickflip | On Start | Red Cinder · Offense · **Flamethrower** | +8% Flip damage, +8% maximum hull | Starting the flip sends a short cone of fire toward the nearest enemy. The rider keeps the extra hull while grinding, grabbing and skating. |
| Indy Grab | During | Yellow Solar · Defense · **Mirror Coil** | +7% Grab speed, +7.5% Solar damage, +3 percentage points dodge | A reflective shield appears while the coil is ready during the hold. The Solar damage bonus also boosts Solar attacks installed on other tricks. |

### Trigger boundaries

| Trick | On Start | During | On Complete | Interrupted |
| --- | --- | --- | --- | --- |
| Flip | First frame of rotation | While rotating | Required rotation finishes | Touchdown before completion cancels the finish. |
| Grab | Rider reaches for the board | Full grip, including the minimum grip on a tap | Rider finishes releasing the board | An interruption or landing during reach, grip or release cancels Complete and the trick's combo credit. |
| Grind | First rail attachment | While attached and traveling | Ollie, rail end or balance slip after the minimum grind time | Early exits and collapsing rails skip the finish. Linked rail joints continue the same grind. |

Starting a queued follow-up resolves the previous trick's completion first. Death, respawn and mission exit clear pending triggers. Already-fired attacks resolve normally when a trick is interrupted. Sustained shields, auras and movement modifiers stop immediately. A triggered effect cannot start another trick or recursively trigger itself.

**Defense on hit:** A full block keeps the trick going. If damage gets through, the share left after active protection scales the shove, loss of rail balance, recoil animation and vibration. Passive damage reduction sets the baseline for that comparison. Knockback received applies separately. Safety Net stops nonlethal interruption and knockback while the rider still takes damage. [Compare four defensive sockets on the same grab](art/DefensePlayback.webp).

For a layered defense, start a grab with Hardlight Shield and hold Mirror Coil. The coil reflects its share first. The barrier absorbs the remainder up to its available HP. During the coil's cooldown, the barrier can still catch a second shot.

**Optional fourth slot — On Land:** Recommend reserving this for later testing. It would use the one-shot column below on the next clean floor landing after a completed trick. Once per equipped trick per airborne chain, even if the same flip is repeated. A failed landing clears pending activations. A rail catch continues the chain. This separates a midair finish from a successful touchdown without requiring another set of effects. No fourth slot is assumed in the counts below.

## Trick identity, timing and power

Two tricks in the same family can be different pieces of equipment even when their submodules are identical. Compare the trick's **level, variant, execution time and power rating** alongside its installed effects.

The [riding catalog](../scripts/modules/TrickModule.Forms.cs) has **24 flips, 24 grabs and 24 grinds or slides**. Each can roll as a campaign drop. A saved variant is an index within its family. Keep the original six flip, four grab and four grind indices in place. The three Ultimate forms have their own indices. The **72 active abilities** are a separate set: [Offense](art/OffenseEffects.jpg), [Defense](art/DefenseEffects.jpg), [Movement](art/MovementEffects.jpg) and [Utility](art/UtilityEffects.jpg), 18 each.

| Family | What distinguishes the trick | What to time |
| --- | --- | --- |
| [Flip](art/FlipLibrary.jpg) | Signed half-turns about the deck’s long, upright and depth axes. Kickflip `(2, 0, 0)` and Heelflip `(−2, 0, 0)` roll opposite ways. Shoulders, elbows and wrists open and tuck at different points in the rotation. | 0.34–0.78 s from release into the spin to the catch. All axes finish together. |
| [Grab](art/GrabLibrary.jpg) | Hand, grip point, lean, lift, tilt, roll and yaw. Compare a rear-hand Indy with a lead-hand Weddle, or try both hands on the nose in Rocket air. | 0.34–0.62 s minimum, including 0.17–0.31 s at full grip. Hold to extend. |
| [Grind or slide](art/GrindLibrary.jpg) | Contact point, pitch, yaw, roll and counterbalance. Compare the level 50-50, a crooked nose, a sideways slide and the inverted Darkslide. | 0.30–0.48 s minimum for Complete. Keep balancing as long as the line lasts. |

These are base times before tuning and speed bonuses. To compare poses without socket effects, open **Bridge → Arcade → Practice** on the ship, then **I → Trick library**. Choose a family and page through its techniques. Bind a sample to a numbered key or the Grind slot. **My gear** returns to owned spares. The library is confined to Practice; its temporary copies cannot be sold, upgraded, saved into presets or brought into a race.

**Movement references.** [Skatephone](https://skatephone.com/skateboard-trick-list), [SkateboardHere](https://skateboardhere.com/skateboard-trick-list.html) and [Fillow](https://fillow.net/en/tricks) informed the choices of spin direction, flip combinations, grind contact and slide entries. The [FIS snowboard trick list](https://www.fis-ski.com/DB/v2/tricks?discipline=SB&event=HP) and [Whitelines grab guide](https://whitelines.com/snowboarding-advice/basics/indys-tindys-essential-guide-grabs) informed hand and edge placement. Ren rides a hovering deck: the nozzle and arms provide body counterweight, telescoping forearms cover the long reaches, and rail contact moves along the underside where a skateboard would use its trucks.

**Level sets base power.** Apply a difficulty and execution-time modifier to get the trick's power rating. At equal level, harder, longer tricks deliver stronger individual effects. Quick tricks trade strength per use for more opportunities to act, easier timing and less exposure before completion.

Power rating scales the **active** carried by each trigger. For attacks, scale damage. For defense and sustain, scale the amount absorbed, blocked or healed. For movement and utility, choose an appropriate magnitude per effect, such as impulse, range or duration. A binary effect such as clearing a status needs its own scaling decision. The host trick's power does not multiply the item's always-on passives.

### Balancing fast and slow tricks

Aim for roughly comparable sustained damage per second at equal level, with the same submodules and successful execution. Preserve the difference in burst damage and commitment. Compare the full repeatable cycle, including recovery. Also measure how often players miss a completion or run out of airtime.

**Illustrative comparison:** with the same On Complete attack, a 0.5 s flip dealing 50 damage and a 1.0 s flip dealing 100 damage both deliver 100 DPS under ideal conditions. The shorter flip can fit a smaller gap. The longer flip can defeat a tougher enemy in one hit.

For a direct hit:

1. `trick rating = base power at level × difficulty/time modifier × tuning multiplier` (also ×3 for an Ultimate).
2. `socket power = trick rating / 100 × submodule upgrade multiplier × repeat power`. Apply [buildup](#during-buildup) to the During effect on a grab or grind. A flip divides the attack budget of a pulsing or continuous channel across its expected ticks.
3. `hit = base hit × socket power × (1 + socket synergy)` before character and target modifiers. [Other effects](COMBO_SYNERGIES.md#scaling-guide-for-the-72-actives) apply the bonus to a specific quantity, such as shield HP, range or duration. Existing limits still apply.

Use authored timing for the difficulty modifier. A speed bonus lets the player perform a trick faster without reducing its base rating.

### Trick speed and optional tuning item

- **Trick speed:** Add Solar's +4–8% general speed to the matching Flip, Grab or Grind speed bonus. `Effective time = tuned time / (1 + min(0.50, combined speed))`. This shortens flip execution, all three grab phases and the minimum grind time. Grab reach, grip and release take 10/44, 22/44 and 12/44 of the minimum respectively. Power buildup and Hold Fast use actual grip time. Ultimate attack speed changes only its timed offensive During intervals.
- **Tuner:** move one step toward more power and slower execution or less power and faster execution. Each step changes both power and duration by 15% of base, up to two steps in either direction. Reversing a step uses another tuner.

## During buildup

**Start** pays out immediately. **During** rewards holding the board or keeping a grind balanced. **Complete** pays out once the technique finishes. All pulses in a hold share the same repeat penalty and combo bonuses. A miss costs that pulse, but the rider keeps building power. The mint multiplier on the action bar shows buildup alone. Gold shows synergy and the next repeat's power separately.

| Host | Ordinary offensive pulses | How buildup works |
|---|---|---|
| Grab | At grip, then every 0.30 s | `1 + min(1, grip seconds × (1 + held grab power buildup))`. At +20% buildup, reach 2× after 0.83 s. Reach, release, pauses and queuing add no time. Release or interruption ends the channel. Leave time for recovery before landing. |
| Grind | On entry, then every 0.40 s of travel | Starts at 1×. Green (offset under 50%) adds 0.125× per second, amber holds and red (80% or more) removes 0.125× per second. Stays within 1–1.25×. Linked spans carry the bonus and pulse progress across the joint. Leaving the rail resets both. |
| Flip | At rotation start, then every 0.75 s | Split a fixed attack budget across the available ticks. |
| Ultimate | On activation, then every 0.75 s before Ultimate speed bonuses | Independent of the normal trick, its buildup and its repeat power. |

Ordinary offensive pulses use **35% of the one-shot amount** on grabs and grinds, **80%** on flips and Ultimates. **Shatter** retains its 0.65 s cycle and 80% detonation. Continuous attacks tick every 0.15 s. Ultimate speed modifies timed offensive intervals. **Smelter** keeps its 0.75 s utility timer.

**Ice Lance example:** At 100 output, a Start hit deals 25 HP. During a grab, the same enemy takes 8.75 immediately, 11.375 after 0.30 s and 14 after 0.60 s, for 34 whole HP with the fraction carried forward. A balanced 50-50 delivers six hits for 59 whole HP through the two-second mark. See [the release tests](SIMULATION.md#offensive-ability-checks).

Below the minimum rail speed (1 m/s by default), buildup and pulse progress freeze. Resuming continues the interval. Velocity Cannon and Dynamo require actual distance along the rail. Moving platforms and gaps between linked spans contribute nothing. Grind completion still uses time attached.

Continuous effects scale their damage, healing, force, range or other relevant amount. Reactive defenses keep their cooldowns. Contact attacks still require a new enemy; stronger late contacts never reset the list. Dynamo, Capacitor Guard, Siphon Veil and crate rewards keep their limits. Purge, Phase Skin, Safety Net and Threat Fade provide coverage throughout the hold and have no buildup meter. Passives, Hold Fast's grip requirement and the other two sockets stay independent.

## Storing movement gains

Some movement effects can fire before the rider can use them. **Store ground-only gains until a valid ground state** instead of consuming them in midair. Track the earned amount, its required surface or action and any remaining duration.

Example: a flip completes in the air and earns a ground acceleration buff. The rider catches a rail, grinds and jumps off. The bonus remains pending through the rail sequence. On the next eligible ground contact, apply it once and start its usable-duration timer. A stored benefit is distinct from a potential On Land trigger: the trick already earned the benefit.

Proposed safeguards: keep the strongest pending instance of the same effect, consume it once, and clear pending gains on death, respawn or mission exit. Decide whether a failed landing forfeits a stored gain, how long it can wait and how different bonuses combine. Rail-compatible impulses and vertical assists retain their own rules below.

## Mineral upgrades and stat limits

Upgrade a submodule with minerals from its [mineral wheel](COMBO_SYNERGIES.md#wheel-of-elements). A Cinder part uses Cinder alone in Focus and adds Lumen and Solar in Triad. Its host's other sockets have no effect on the recipe. Extraction and reinstallation preserve the investment.

Choose **Pin** on an installed chip to track its next upgrade. Each slot remembers one chip, including when you move it into the bag or onto another trick. **Materials** shows the remaining quantities and includes what you’re carrying during a mission. Extract to bank those minerals. The Bridge marks matching sites with **◆**, and Deep probes suggest the largest shortage. The pin protects the chip and any host containing it from scrapping. Upgrading it clears the pin. To stop tracking early, choose **Unpin** at Augments or in Materials aboard ship.

- Upgrading improves the item's passive values and increases its active's strength. Identity and quality stay fixed. The price curve and strength gains need campaign playtesting.
- Apply character stat limits **after** aggregating all equipped bonuses. Several items must not bypass the dodge cap. Distinguish a passive's initial roll range, its upgraded value and the final character cap. The candidate caps below remain provisional.
- Preview the old and new passive values, active output on the current trick, mineral cost and any bonus lost to a cap. For example, with a 35% dodge cap, adding 3 percentage points at 34% yields only 1 effective point.

## Loot and terminal modification

**3D view** rotates a trick case with three inlays in trigger order, or shows a loose part’s mineral. In the comparison, mint marks improvements, coral marks losses and cyan marks timing changes that depend on your play style. Legendary and Unique pickups get a longer visual reveal and a separate chime. The cargo is available immediately. Extract to keep it.

Trick modules normally come from loot. Each drop has its own level, trick variant, timing and resulting rating. Roll **one to three occupied slots**, choose distinct slots at random from On Start, During and On Complete, then generate one submodule per occupied slot. A single-submodule drop can occupy any slot. Mineral types roll independently, so a trick can mix minerals or specialize in one. Submodules also drop as standalone items for later installation.

Players can equip a found trick with its existing contents. Unlocking modification technology at the terminal enables changes between missions:

| Operation | Requires | Result |
| --- | --- | --- |
| Scrap | A removable chip on an unequipped trick and explicit confirmation | Destroy the installed submodule and free the slot. Recover one scrap. |
| Extract | An occupied slot and an extractor | Free the slot and return the intact submodule to inventory with its rolls and upgrades. |
| Install | An empty slot, a loose chip and one installer | Move the chip into the selected slot. Its active now uses that trigger and its passives contribute while the trick is equipped. |
| Swap | An occupied slot, a loose chip, one extractor and one installer | Preview both chips on the same trick, then return the installed chip intact to the bag and fit the replacement in one transaction. |

Extraction and scrapping must leave at least one chip installed. Swapping keeps the socket occupied, so it also works on a trick with just one chip. The campaign’s starter Ice Lance and Hardlight Shield stay fixed. A failed operation preserves the original equipment and materials.

## Rolling and reading the catalog

- **72 actives:** six minerals × four roles × three choices. Choose the mineral, then the role, then one of that role's three actives. Start with equal weights within each pool.
- **Trick bonuses:** A random part’s first passive follows the trick. Offense can roll matching damage or speed. The other roles get speed. On Ultimate, speed becomes charge gain. Extra rolls draw from the mineral’s compatible bonuses without repeating a stat. The [shared catalog](RIDER_GEAR.md#submodule-rolls) contains 116 properties, including three [momentum bonuses](RIDER_GEAR.md#momentum) and three [air flip bonuses](RIDER_GEAR.md#air-flips). Starter and older parts keep their authored or saved rolls.
- **Moving parts:** The loose chip lists each upgraded roll once. For example, **+9% Trick damage** becomes **+9% Grab damage** on a grab. Preview a specific trick at Augments to see its fitted values. Moving a part to a family with a different range maps its roll to the nearest step in that range. A rail-only bonus adapts when installed in an air trick. Returning the part restores its original roll. General bonuses stay in place.
- **Submodule quality:** Common and Uncommon roll one passive; Rare and Epic roll two; Legendary and Unique roll three. The Foundry makes Common parts with the minimum damage roll for Offense or the minimum speed or charge roll for the other roles.
- **Stacking:** Add matching bonuses across equipped pieces and installed parts. Keep fractional life and damage internally; round the final displayed total. `pp` means percentage points. Caps include 35% dodge, 60% critical chance, 50% total passive damage reduction and 50% cooldown reduction. Changing maximum life during a ride preserves the current hull percentage.
- **One-shot** means On Start or On Complete. Unless specified, temporary one-shot buffs last 1.5 seconds. **During** effects run while the trick is active. [Pulse timing depends on the host](#during-buildup). Matching temporary effects refresh. Limits on repair, extra loot and free charge appear below.
- **Targeting:** In the tables, nearest means the closest living enemy within a base range of 17.25 m with a clear line of sight. Nearby means within 4 m. No valid target means no shot and no cost. Forward follows travel direction, falling back to facing when stationary. A marked enemy is visibly tagged for the specified effect.
- **Movement:** Horizontal socket impulses share a speed limit of 21 m/s off rails or the rider’s rail limit while grinding. A faster entry keeps its speed. Blast Lift and Updraft on the ground or a rail store a launch bonus for two seconds. In the air, the first lift or fall cancellation spends the shared use. Ghost Descent only spends it while falling and can reduce downward speed to zero. A queued trick, rider rotation, inventory swap or combo timeout cannot restore the use.
- **Guaranteed evades:** Flash Step, Evasive Lift on takeoff and Voltage Buffer on rail entry share a timer. The first evade lasts up to 0.6 s. Afterward, allow 0.3 s before triggering another. Relay cannot shorten the wait. Flash Step’s During dodge chance remains available. Check **Character** for spent lift and evade recovery.
- **Damage:** Direct active damage uses the source mineral's element. Reflected damage cannot be reflected again. Percentages in the active tables are starting values for tuning. These effects need playtesting against the short duration of a flip and the much longer duration of a grind.

### Mineral damage bonuses

Each mineral's passive pool includes a bonus to its own damage type. For the same roll, the mineral bonus is **50% stronger** than generic damage. Roll the generic value first and multiply by 1.5, keeping fractions.

| Generic damage | +3% | +4% | +5% | +6% |
| --- | --- | --- | --- | --- |
| Matching mineral damage | +4.5% | +6% | +7.5% | +9% |

Apply the bonus to each matching damage component across all equipped tricks. With +5% generic damage and +7.5% Solar damage, shock damage gains 12.5% and other damage gains 5%. A mixed attack gets the Solar bonus only on its shock portion.

### Choosing an attack

**Base damage** below is in campaign HP at 100 output, before upgrades, passives, repeats, buildup and synergies. The full-kit test fixture uses one tenth of this scale. Fractional damage carries over on each enemy. During values are per pulse, tick or contact on a grab or grind at 1×. For ordinary pulses on flips and Ultimates use [their own timing and strength](#during-buildup).

- **Starter pair:** Finish Kickflip for 25 from Ice Lance. Tap the first Nose grab for 15 from Chain Lightning. Landing or alternating the two gives full power. A single isolated enemy takes 40 from the pair.
- **Lining up a jump:** When you need to watch the landing, Chain Lightning and Flamethrower aim for a visible enemy in range. For Blast Furnace on Start, try a short hop just before a ground enemy. On a full jump the rider can already be too high when the burst fires. For Caustic Wake, delay the grab until the drops will cross the enemy’s path.
- **A tough target:** Acid Spit can deal 37 if the enemy lives through three seconds of corrosion. With an immediate follow-up, Judgment Mark adds 35 to that hit. Executioner is a weaker opener, but jumps to 45 once the enemy drops below 30% HP.
- **Enemy formations:** Aim Prism Beam along a line, Halo Blades into a fan of flyers or Chain Lightning through a pack that curves behind you. Gravity Well pulls lighter enemies together. Cinder Mortar hits the whole cluster if it stays together through the flight.
- **Up close:** Track a group in front of you with Flamethrower inside 6 m. For a quick hit on both sides, use Blast Furnace within 2 m. If you can stay beside the pack, held Halo Blades can overtake the first blast. At half hull, a Void Rupture burst beats even the inner blast, but leaves you fighting close to enemies while injured.
- **A fast pass:** Velocity Cannon hits harder at speed. A held cannon needs 5 m of travel before the first shot. Arm Static Discharge before you enter a pack if you can get within 1.6 m in the next 1.5 s.
- **Enemies below the board:** Drop Caustic Wake as you pass overhead. A falling drop can hit a flyer and continue to the track. Each splash coats up to 4 m of ground, follows slopes and rides moving platforms. Ground ticks check where the enemy stands on the surface, including on steep ramps. Drops disappear over open gaps after 0.9 s. Overlapping strips extend coverage. Each enemy can take one impact per 0.5 s and one ground tick per 0.25 s across all drops, using the strongest eligible hit of each kind. Leaving the strip stops the ground damage.
- **Setup and payoff:** Slow a pack with Frost Nova, then move closer to detonate Shatter. In the Power 100 benchmark, a Spore Bloom opener kills an 18 HP runner and spreads immediately. A 20 HP flyer needs a follow-up within three seconds. At [patrol rank 3](CAMPAIGN_LOOP.md#patrol-rank), even a fresh runner survives that opener. Start with a pack member or a wounded enemy to spread the spores. Acid Spit and secondary spores share one corrosion timer. A weaker dose cannot replace or extend a stronger dose.

Watch the enemy health bar: **MARK** means the next hit detonates Judgment, **LOCK** means Target Lock is tracking the enemy and **SPORE** means a kill spreads acid.

See [the mission comparisons](SIMULATION.md#offensive-ability-checks) for measured damage and the [coverage report](OFFENSE_BALANCE.md) for each attack's results by encounter and trigger. Check [takeoff distances and steering](OFFENSE_POSITIONING.md) to see where an effect connects, then [jump timing and interruptions](OFFENSE_EXECUTION.md) to find the release window. The inventory's Power estimate compares equipment strength; actual damage depends on the enemies, the trigger and the rider's timing.

## Cinder · Red · Fire

Cinder rewards closing distance, hitting hard and breaking through obstacles.

| Role | Active | One-shot | During |
| --- | --- | --- | --- |
| Offense | Flamethrower | Track the nearest enemy for 0.4 s: 15 up front, then two ticks of 5.5. Damage falls from 100% at 6 m to 50% at 14 m. | 5.5 per tick in a tracking cone, with the same falloff. |
| Offense | Blast Furnace | Hit all around the rider for 33 within 2 m, 22 out to 4 m. | Pulse for 11.55 in the inner half and 7.7 in the outer half. |
| Offense | Cinder Mortar | Lead the nearest enemy. After 0.25 s, deal 22.5 within 3.2 m of the predicted position. A change of course can dodge it. | Lob one shell per pulse for 7.875 per enemy. |
| Defense | Kiln Plating | Reduce the next incoming hit by 60%. | Reduce incoming contact damage by 35%. |
| Defense | Backdraft | Surround the rider with a shell that absorbs one hit and explodes. | The shell absorbs one hit, then takes 2 s to reform while the trick continues. |
| Defense | Heat Screen | Vaporize nearby hostile bullets. | Burn one incoming bullet every 0.4 s within 2.25 m. |
| Movement | Rocket Kick | Add a forward burst without changing vertical speed. | Apply sustained forward thrust up to the speed cap. |
| Movement | Blast Lift | Fire a downward jet for a short upward impulse. | Apply upward thrust while falling, slowing descent. |
| Movement | Afterburner | Raise top speed by 25% for 1.5 s. | Raise top speed progressively to +35% over 2 s of uninterrupted travel. |
| Utility | Breach Charge | Break nearby crates and weak barricades, releasing their contents. | Break destructible props as the rider passes within 2 m. |
| Utility | Smelter | Tag the nearest enemy. Its next defeat within 4 s yields one extra scrap. | Tag one untagged nearby enemy per pulse. One scrap bonus per enemy. |
| Utility | Thermal Scan | Reveal nearby hazards and destructible objects for 4 s. | Continuously highlight hazards and breakable objects ahead. |

| Passive category | Bonus 1 | Bonus 2 | Bonus 3 |
| --- | --- | --- | --- |
| Offense | +3–6% all damage dealt | +4.5–9% Cinder damage | +10–20% critical hit damage |
| Defense | +5–10% maximum life | −6–12% contact damage taken | −10–20% knockback received |
| Movement | +6–12% ground acceleration | +5–10% forward burst strength | +6–12% uphill speed retention |
| Utility | +8–15% destructible object break radius | +5–10 pp extra scrap chance on enemy defeat | +8–15% explosion radius |

## Verdant · Green · Acid

Verdant rewards sustained contact, recovery and collecting resources along a route.

| Role | Active | One-shot | During |
| --- | --- | --- | --- |
| Offense | Acid Spit | Hit for 10, then corrode for nine ticks of 3 over 3 s. | Hit for 3.5 per pulse and refresh nine ticks of 1.05. Corrosion doesn't stack. |
| Offense | Spore Bloom | Hit for 18 and infect for 3 s. If the host dies, enemies within 5.25 m take six ticks of 3 over 2 s. Secondary spores cannot spread. | Hit for 6.3 per pulse. Each hit on the same host in one hold adds 1.05 per spread tick before buildup, capped at one full dose. A kill spreads it once. |
| Offense | Caustic Wake | Drop acid three times over 0.3 s. Deal 15 on impact and 4 per ground tick for up to 2 s per strip. | Drop acid along the ride. Deal 10 on impact and 3.2 per ground tick for up to 1.5 s per strip. |
| Defense | Repair Nanites | Restore 8% of maximum life over 2 s. A 5 s cooldown prevents repeated healing. | Regenerate 3% maximum life per second while moving. |
| Defense | Adaptive Shell | Gain a barrier worth 12% maximum life, lasting up to 3 s. | Grow a barrier at 5% maximum life per second, capped at 20%. |
| Defense | Purge | Remove corrosion, burn and movement slows. | Suppress those conditions for the duration of the trick. |
| Movement | Spring Tendon | Increase the next launch impulse by 25%. | Build up to +35% launch impulse over 1 s, consumed by the next launch. |
| Movement | Lubricant Burst | Cut coasting friction by 60% for 1.5 s. | Reduce ground and rail friction by 45%. |
| Movement | Rebound | Store one assisted bounce for the next clean landing; hold jump to use it. | Build bounce strength while traveling. Release jump before landing to decline it. |
| Utility | Salvage Magnet | Extend the 4.8 m tractor beam by 3.75 m and pull loose scrap. | Extend the beam by 1.25 m and pull loose scrap while active. |
| Utility | Prospector | Highlight the nearest mineral patch and its mineral type for 5 s. | Highlight all visible patches and point toward the nearest uncollected one. |
| Utility | Reclaimer | Mark the next crate opened within 4 s to yield one bonus material. | Each opened crate has a 30% chance of one bonus material. Roll once per crate. |

| Passive category | Bonus 1 | Bonus 2 | Bonus 3 |
| --- | --- | --- | --- |
| Offense | +4.5–9% Verdant damage | +8–15% damage over time | +6–12% damage against corroded enemies |
| Defense | +6–12% healing received | +0.3–0.6% maximum life regenerated per second | −10–20% harmful status duration |
| Movement | −5–10% coasting friction | +5–10% landing speed retention | +6–12% rebound height |
| Utility | +10–20% pickup attraction radius | +10–20% pickup travel speed | +5–10 pp extra material chance from crates |

## Azure · Blue · Cold

Azure rewards aerial positioning, precise corrections and controlling enemy movement.

| Role | Active | One-shot | During |
| --- | --- | --- | --- |
| Offense | Ice Lance | Deal 25 to the nearest enemy and 10 to others in a narrow line. Leaves targets unchilled. | Pulse for 8.75 on the main target, 3.5 on each aligned enemy. |
| Offense | Frost Nova | Deal 20 within 5 m and chill for 2 s, slowing movement by 40%. | Pulse for 7 in the same wide circle and refresh chill. |
| Offense | Shatter | Within 4 m, consume chill for 54 or apply chill for 2 s with zero damage. | Pulse every 0.65 s, alternating chill and detonation for 43.2 per chilled target. |
| Defense | Ice Aegis | Block one projectile and freeze its shooter for 0.5 s. | Block one projectile per second and briefly chill its shooter. |
| Defense | Cold Snap | Freeze nearby melee attackers for 0.6 s. | Slow nearby enemy attack windups by 35%. |
| Defense | Softfall | Protect against the next failed landing's damage and halve its recovery time. | Limit descent speed and reduce collision damage while falling. |
| Movement | Updraft | Add a small vertical lift without resetting trick progress. | Reduce falling gravity by 40%. |
| Movement | Vector Jets | Push horizontally in the held direction, preserving vertical velocity. | Double horizontal air acceleration and improve direction changes. |
| Movement | Air Brake | Remove 40% of horizontal speed for a tight landing. | Brake gradually while the rider holds opposite the direction of travel. |
| Utility | Rail Magnet | Widen the next rail capture window for 2 s. | Increase rail snap range and highlight compatible rails. |
| Utility | Trajectory Lens | Show the predicted landing point for 2 s. | Continuously update the landing projection and flag unsafe ground. |
| Utility | Cryo Lock | Disable the nearest electrical hazard for 3 s. | Suppress electrical hazards within 3.25 m, restoring them after the rider passes. |

| Passive category | Bonus 1 | Bonus 2 | Bonus 3 |
| --- | --- | --- | --- |
| Offense | +4.5–9% Azure damage | +8–15% damage against chilled enemies | +8–15% damage against airborne enemies |
| Defense | −6–12% damage taken while airborne | −10–20% failed landing recovery time | −8–16% projectile damage taken |
| Movement | +4–8% launch height | +8–15% air acceleration | −4–8% falling gravity |
| Utility | +8–15% rail snap distance | +10–20% chill and freeze duration | +6–12% trick input buffer duration |

## Solar · Yellow · Shock

Solar rewards sustained speed, evasive timing and charging the Ultimate.

| Role | Active | One-shot | During |
| --- | --- | --- | --- |
| Offense | Chain Lightning | Strike for 15, then jump up to twice, losing 25% per jump. Each link needs a new visible enemy within 5.25 m of the last. Ultimate allows five jumps with longer reach. | Pulse for 5.25 and jump up to twice, losing 25% per jump. |
| Offense | Velocity Cannon | Fire one bolt for 10 at rest, 25 at normal riding speed and up to 34 at 1.6× speed. Uses horizontal or rail speed. | Fire every 5 m traveled for 8–14.4. Speed also increases the firing rate. |
| Offense | Static Discharge | Store one charge for 1.5 s. Get within 1.6 m to deal 28 to that enemy and 16 to others within 2.75 m of it. | Deal 28 once per enemy within 1.5 m of the board per trick. |
| Defense | Mirror Coil | For 1.5 s, block the next direct hit and reflect its damage at the attacker. | Block up to 2 HP × hold power and return the blocked damage once every 0.75 s. The shield reappears when the coil is ready. Environmental damage bypasses it. |
| Defense | Flash Step | Evade for 0.2 s at base power, up to 0.6 s. Shares 0.3 s of recovery with Evasive Lift and Voltage Buffer. | Gain 25 pp dodge while moving above normal riding speed. |
| Defense | Capacitor Guard | Absorb the next hit and convert each point absorbed into 3% Ultimate charge. | Reduce damage by 25% and convert prevented damage into charge, capped at 10% per trick. |
| Movement | Rail Accelerator | Add speed in the current travel direction; double the impulse on a rail. | Accelerate toward the speed cap, with stronger thrust on rails. |
| Movement | Momentum Bank | Store current speed for 2 s and restore lost speed at the next surface transition. | Preserve the highest speed reached through rail joints and clean transitions. |
| Movement | Quickshift | Immediately reverse horizontal travel if the opposite direction is held. | Reduce reversal time by 60% while steering against momentum. |
| Utility | Overcharger | Increase earned Ultimate charge by 30% for 2 s. | Increase earned charge by 20% from hits and rail travel. |
| Utility | Dynamo | Store the next 6 m of uninterrupted travel as 5% Ultimate charge. | Earn 2% per 5 m traveled, capped at 12% per trick. |
| Utility | Relay | Shorten the remaining cooldown of the rider's other submodules by 0.5 s. | Other submodule cooldowns recover 25% faster. Relay never affects another Relay. |

| Passive category | Bonus 1 | Bonus 2 | Bonus 3 |
| --- | --- | --- | --- |
| Offense | +4.5–9% Solar damage | +2–4 pp critical chance | +6–12% damage above normal riding speed |
| Defense | +2–4 pp dodge | +8–15% reflected damage | −6–12% damage taken while grinding |
| Movement | +5–10% grind speed | +4–8% maximum ground speed | +4–8% trick speed |
| Utility | +5–10% Ultimate charge earned | −3–6% submodule cooldown time | +6–12% speed boost duration |

## Lumen · White · Radiant

Lumen rewards accuracy, shielding, landing quality and balance.

| Role | Active | One-shot | During |
| --- | --- | --- | --- |
| Offense | Prism Beam | Deal 18 to each enemy along a line with 20.7 m reach. | Track the nearest target for 4.5 per tick on each aligned enemy. |
| Offense | Judgment Mark | Store 35 on the nearest enemy. The next hit within 3 s detonates it once. Target Lock cannot prolong it. | Store 12.25 per pulse before buildup. Favor unmarked enemies, then reinforce a mark from this hold up to one full detonation. |
| Offense | Halo Blades | Fan out to three targets at most. Each takes one hit: 21 in the air or 12.5 on the ground. | Orbit within 2.3 m for 6 per enemy every 0.15 s. |
| Defense | Hardlight Shield | Gain a barrier worth 20% maximum life for 2 s. | Maintain a barrier worth 15% maximum life. It reforms after 2 s without damage. |
| Defense | Safety Net | Prevent the next interruption from a nonlethal hit. Damage still applies. | Resist knockback and hit interruption while the trick continues. |
| Defense | Sanctuary | Leave a 2 s protective field that reduces incoming damage inside by 40%. | Carry a smaller field that reduces incoming damage by 20%. |
| Movement | Gyroscope | Rotate the board partway toward the next surface's angle. | Dampen over-rotation near a safe landing angle without taking away steering. |
| Movement | Balance Servo | Pull the balance marker halfway toward center, or store the correction for the next rail entry. | Apply gentle centering torque while grinding and reduce spin drift in the air. |
| Movement | Guide Rails | Nudge travel toward the tangent of the next reachable rail or floor. | Smooth speed and direction changes across connected surfaces. |
| Utility | Target Lock | Mark the nearest enemy for 3 s so aimed attacks prioritize it. | Maintain a lock while the target is visible, then acquire another. |
| Utility | Survey Pulse | Reveal the closest safe route to the next beacon or gate for 4 s. | Highlight reachable rails, safe landing surfaces and the next objective. |
| Utility | Combo Keeper | Extend the current combo window by 0.5 s once per chain. | Slow combo expiration by 35%. A failed landing still breaks the combo. |

| Passive category | Bonus 1 | Bonus 2 | Bonus 3 |
| --- | --- | --- | --- |
| Offense | +4.5–9% Lumen damage | +6–12% damage against marked enemies | +6–12% damage while shielded |
| Defense | +8–15% shield capacity | +8–15% shield recharge rate | −3–6% all damage taken |
| Movement | −6–12% rail balance drift | +6–12% balance correction strength | +5–10% safe landing angle tolerance |
| Utility | +8–15% target acquisition range | +8–15% mark duration | +5–10% combo window duration |

## Umbra · Purple · Void

Umbra rewards risky proximity, weakening enemies and finishing fights.

| Role | Active | One-shot | During |
| --- | --- | --- | --- |
| Offense | Executioner | Target the lowest visible HP percentage. Deal 18, or 45 below 30% HP. | Pulse for 6.3, or 15.75 below the same threshold. |
| Offense | Gravity Well | Pull enemies within 3.6 m toward the nearest target's initial position. Five ticks of 5 over 1 s if they stay inside. Knockback resistance reduces pull. | Pull and deal 5 per tick in a field centered 2.25 m ahead. |
| Offense | Void Rupture | Burst within 4 m for 20 at full hull, plus 3.2 per 10% hull missing. | Deal 24 plus the same missing-hull bonus once per enemy within 1.5 m per trick. |
| Defense | Siphon Veil | Convert 20% of the next trick hit's actual damage into life. | Leech 8% of actual trick damage, capped at 10% maximum life per second. |
| Defense | Phase Skin | Ignore enemy body contact for 0.4 s. Terrain and projectiles remain solid. | Pass through enemy bodies while performing the trick. Contact attacks still register. |
| Defense | Dread Field | Weaken nearby enemies, reducing their outgoing damage by 30% for 2 s. | Enemies nearby deal 20% less damage while inside the field. |
| Movement | Shadow Dash | Dash forward up to 3 m, stopping at solid terrain or the end of a rail. | Gain a burst of forward speed on passing each new enemy. |
| Movement | Slipstream | Pull toward the nearest enemy ahead, stopping short of contact. | Gain acceleration when closing on a visible enemy ahead. |
| Movement | Ghost Descent | Cancel downward speed once, then resume falling normally. | Reduce falling speed and allow faster lateral repositioning while descending. |
| Utility | Threat Fade | Break enemy target locks and reduce detection range for 2 s. | Reduce detection range and enemy aim accuracy while active. |
| Utility | Null Signal | Interrupt the nearest enemy's telegraphed attack. | Delay the next attack of each nearby enemy once per trick. |
| Utility | Entropy Tag | Curse the nearest enemy for 3 s. It takes 20% more damage from other effects. | Nearby enemies take 12% more damage from other effects. Identical curses refresh. |

| Passive category | Bonus 1 | Bonus 2 | Bonus 3 |
| --- | --- | --- | --- |
| Offense | +4.5–9% Umbra damage | +8–15% damage against targets below 30% life | +8–15% damage while below half life |
| Defense | +1–3% life leech from direct trick damage | −8–15% incoming damage below half life | +6–12% invulnerability duration after taking damage |
| Movement | +6–12% dash distance | +6–12% acceleration toward enemies | +5–10% lateral speed while descending |
| Utility | −6–12% enemy detection range | +8–15% curse and weaken duration | +6–12% enemy attack delay from interrupts |

## Playtest priorities

1. **Three slots first.** Compare a Flip that shoots on start, shields during rotation and boosts on completion against the same three items rearranged. Test whether a separate landing reward adds a decision worth a fourth slot and up to three more passives.
2. **Short versus long tricks.** A short flip must get immediate value from During. A long grind should reward sustained play without making a held trick the safest source of unlimited healing or charge. Test the pulse rates and caps before setting drop weights.
3. **Approximations.** Most targeted hits resolve on cast. Check Cinder Mortar at impact and Caustic Wake during the fall and after ground contact. Survey Pulse points to the next beacon or extraction, highlights nearby rails and flags projected contact near electrical hazards. It does not solve the full route. Purge clears and suppresses shock slow. The current mission has no player burn or corrosion sources, and a failed landing causes a tumble without direct HP damage. Softfall shortens that tumble. Reflection depends on direct attacks carrying a source.
4. **Legacy gear.** Compare original built-in properties plus installed submodules with newly generated items. The two sources of power may favor earlier drops.
