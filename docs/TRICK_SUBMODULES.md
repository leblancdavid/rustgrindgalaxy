# Trick modules, submodules and effect catalog

**3D campaign:** Flip, Grab, Grind and Ultimate share three trigger slots. Ollie and older gear retain [original properties](MODULE_PROPERTY_POOLS.md). A new rider starts with Kickflip (Ice Lance on completion) and Grind (Hardlight Shield on entry). The first extraction awards Nose Grab with Chain Lightning. Entering Verdant Rift adds Overclock. The full-kit test fixture starts with all six equipment slots populated.

The tables below describe the design targets. The live numbers, controls and current approximations are summarized here for playtesting.

## Playing and balancing the first build

- **Inventory (I):** Bind a flip or grab to each of 1–3 (A, B, X). Hold the assigned key to channel a grab. A physical module bound to several keys contributes passives once. Space (A) jumps, Shift (Y) grinds and 4 (LB) activates the Ultimate. Release A to take off, then press it again for trick 1. Controls are remappable.
- **Reading equipment:** The [equipment key](GAMEPLAY_REVIEW.md#trick-combat-and-loot) explains trick silhouettes, mineral stripes and the numbered quality bolt. For a replacement, **Changes** shows effective totals and **Parts** lists each outgoing and incoming source under the stat it affects. The result includes ranks, Ultimate scaling, shared bindings and caps. A negative value such as −10% contact damage taken reduces incoming damage.
- **Trick details:** Start, During and Complete always appear in that order. Each socket shows the installed submodule or **+ Empty**. Select one to inspect its effect or open Augments at that trigger. Passive bonuses from all installed parts apply while the host is equipped.
- **Attack range:** The [inventory filters](GAMEPLAY_REVIEW.md#trick-combat-and-loot) use the targeting rule for the installed trigger. Halo Blades aims on Start or Complete and orbits during a hold. Gravity Well aims on Start or Complete and opens 45 px ahead during the trick. Void Rupture changes from a burst to a contact attack during the trick. A grab needs a hold to run its During socket.
- **Repeat scaling:** Consecutive starts of the same equipped module scale active output to 100%, 50%, then 25% for all further repeats. Landing on the ground or starting a different module immediately restores full power. A grind counts as a trick. Linked rail sections continue the same grind. Keys that share an item share its penalty; a separate copy counts as a different item. **Next** previews repeat power on every affected key. Empty Start sockets and canceled tricks count. Waiting in the air leaves the penalty in place even if the scoring combo expires. A weaker repeat cannot prolong a stronger timed buff. Ultimate output is independent.
- **Character (C):** The terminal preview uses the player scene and the same equipment and upgrade calculations as the mission. A mission snapshot includes fractional hull and shield HP, speed, charge and temporary effects. The four passive pages show upgraded contributions, including the Ultimate multiplier, then apply caps to the sum. Intrinsic flip and grab properties apply to their own techniques. A mixed strike applies each mineral bonus to its own damage component.
- **Timing:** A separate trick key can queue an attack up to 200 ms before starting a jump or during the charge. A shared jump button needs a fresh press in the air. Trick buffer extends the pre-jump interval and the grind input window. Repair, Heat Screen, Hardlight Shield and individual reactive defenses have separate cooldowns. Relay advances these timers; shield recharge affects Hardlight and Adaptive Shell.
- **Power:** Start at 100 and add 10 per level above one. Multiply by the technique's difficulty and its authored time relative to the family baseline (Flip 0.50 s, Grab 0.22 s, Grind 0.30 s, Ultimate 4 s). Divide power by 100 to get the active multiplier. The workshop displays this as an output rating, not HP. Repeated flip attacks split a fixed budget across their ticks.
- **Grab:** During power grows from 1× to 2× over one second of established grip. Reach and recovery are outside the channel. **Grind:** Start on rail entry, sustain while moving, and complete on a controlled exit after the technique's minimum time. Short exits and lost balance skip completion. Linked rails preserve progress.
- **[Tap and hold](art/PracticeTricks.jpg):** A tap can trigger Start and Complete while skipping During entirely. Reach takes 10/22 of a grab’s execution time and release takes 12/22, rounded up to physics steps in play. **Hold attacks** filters for offensive During sockets on grabs. Timed attacks first fire at grip. Contact attacks require a new enemy and distance attacks require travel. In Practice, compare the last two air tricks with the damage meter.
- **Shatter:** A pulse chills an unchilled target without damaging it. Each pulse that finds chill deals double damage and consumes it. Use Frost Nova or another Shatter first. The **CHILL** timer shows the time left. A 0.78 s Corkscrew can pulse at 0 and 0.75 s. At +8% trick speed it takes about 0.72 s, so only the first pulse fires.
- **Ground storage:** Airborne Afterburner and Lubricant Burst keep the strongest pending value through rail transitions until grounded. Their 1.5 s timers start then. Respawning or dying clears stored effects.
- **Drops:** [Campaign cargo](CAMPAIGN_LOOP.md#discoveries-and-cargo) scales with mission Power and requires extraction. The full-kit test fixture uses the earlier independent module, loose part and tuner rolls.
- **[Combo synergies](COMBO_SYNERGIES.md):** Random Flip, Grab and Grind drops have a 5% chance of a bonus line, Ollies 25%. A gold diamond marks the host. Complete the listed condition in a combo to boost matching active sockets, up to +50% per socket. A trick locks in its bonus on start. Passives, Ultimate, base contact attacks and loadout Power are independent of these temporary bonuses.
- **Augments:** Complete a mission, then unlock the station for Rocket Kick, one extractor and two installers. Craft replacement tools at the Foundry for three and two scrap respectively. Keep at least one submodule installed. The starter Ice Lance and Hardlight Shield stay installed. Salvage destroys a submodule for one scrap. Extracted items retain rank, identity and original rolls.
- **Plasma:** Refine one raw mineral into one matching plasma. The first ten ranks are Focus 1–10, with the original prices and bonuses. Triad, Pentad and Convergence each add ten more levels. Chromatic continues indefinitely. See [recipes](COMBO_SYNERGIES.md#five-submodule-upgrade-tiers) and [gains per level](COMBO_SYNERGIES.md#strength-per-level). Aggregate limits include 35% dodge, 60% critical chance, 15% life leech, 50% trick speed and 50% passive damage reduction. Other stats have an 85% safety limit. The ship's core governs reactor and armor capacity.

## Ultimate tricks

Only a module of type **Ultimate** fits the last equipment slot. The submodules inside it use the ordinary inventory, extraction, installation and plasma rules. **The host grants the multiplier.** Moving a submodule out removes the Ultimate scaling and keeps its rank.

| Parameter | First playtest value |
| --- | --- |
| Acquisition | Overclock on entering sector three; Ultimate rolls become eligible from that sector. |
| Active | 3× base rating before technique, level, tuning and injection adjustments |
| Passive | 2× upgraded values while equipped, including while the Ultimate is charging; rider caps still apply |
| Timing | Press 4 or LB at full charge to fire Start. During runs independently of normal tricks and Complete fires at expiry. Trick speed leaves the duration intact. |
| Forms | Overclock: 4 s, immune. Supernova: 3 s, 1.25 difficulty. Event Horizon: 5 s, 1.0 difficulty. All support contact attacks. Only Overclock grants inherent immunity. |
| Presentation | Mineral-colored bursts on trigger, with larger attack areas for cones, novas and orbiting blades. The Ultimate can light the ship or mission while Ren continues a normal trick. |

Starter Overclock opens with **Blast Furnace**, sustains **Halo Blades**, and finishes with **Frost Nova**. It stays active when you release a grab, finish a flip or leave a rail. The meter cannot refill during its active window. Check for weak combinations such as charge gain during Overclock, defense during immunity and movement effects that hit safety limits.

### Catalog in code

- [SubmoduleCatalog.cs](../scripts/modules/SubmoduleCatalog.cs) exposes the pools, quality rules, roll generation, trigger descriptions and mineral damage calculation. `Roll` accepts a seeded `System.Random` for repeatable effect choices and values; each physical item gets a fresh ID.
- [Active definitions](../scripts/modules/SubmoduleCatalog.Actives.cs) have permanent IDs, a role, a mineral, one-shot and sustained descriptions, and a During mode. Pulses fire on entry and repeat at the listed interval. Reactive intervals limit how often a response can fire. Per-target effects remember affected objects until the trick ends. Distance effects measure travel in pixels.
- [Passive definitions](../scripts/modules/SubmoduleCatalog.Passives.cs) specify signed roll ranges, steps and units. `BaseDamageMultiplier` handles generic and matching elemental bonuses only. Apply conditional stats separately when the hit context is known.
- Keep IDs stable when editing names or tuning. [TrickModule](../scripts/modules/TrickModule.cs) stores placement, variant, level and tuning. [Workshop operations](../scripts/game/GameState.Workshop.cs) handle transfers and save validation. [Trigger timing](../scripts/player/PlayerController.Sockets.cs) and [combat handlers](../scripts/player/PlayerController.SocketCombat.cs) drive the rider.

Build the .NET project, then run the catalog checks independently of the playable mission:

```sh
godot --headless --script res://tools/TrickSmoke.gd -- --mission-smoke --catalog-only
```

Expect `SUBMODULE CATALOG PASSED`. The check uses the isolated mission smoke save.

## What the player equips

The rider equips a **trick module** to perform a specific trick. Each trick drops with one to three **submodules**, one per occupied trigger slot. The slot sets **when** the active fires. The submodule sets **what** happens. Moving a submodule requires the [terminal technology and appropriate items](#loot-and-terminal-modification). Its rolls and upgrades travel with it.

| On Start | During | On Complete |
| --- | --- | --- |
| Fires once when the trick actually begins. Queuing an input does nothing yet. | Runs while the trick is being performed. | Fires once on a successful finish, even if the rider is still airborne. |

Each submodule has **one mineral, one active and one to three distinct passives**. Its active belongs to Offense, Defense, Movement or Utility. The three slots accept all four roles. A rider can install three attacks, three movement effects, or any mix. Each physical item occupies only one slot.

**Passives apply to the whole rider** for as long as the submodule is installed in an equipped trick. They work while skating normally and while performing other tricks. Stowed equipment contributes nothing. The same active can have different results on another trick because timing, power rating and channel duration can change.

### Two example items

| Equipped trick | Slot | Submodule | Always-on bonuses | What happens |
| --- | --- | --- | --- | --- |
| Kickflip | On Start | Red Cinder · Offense · **Flamethrower** | +5% damage dealt, +8% maximum life | Starting the flip sends a short cone of fire toward the nearest enemy. The rider keeps both bonuses while grinding, grabbing and skating. |
| Indy Grab | During | Yellow Solar · Defense · **Mirror Coil** | +7.5% Solar damage, +3 percentage points dodge, +7% grind speed | A reflective shield appears while the coil is ready during the hold. The Solar damage bonus also boosts Solar attacks installed on other tricks. |

### Trigger boundaries

| Trick | On Start | During | On Complete | Interrupted |
| --- | --- | --- | --- | --- |
| Flip | First frame of rotation | While rotating | Required rotation finishes | Touchdown before completion cancels the finish. |
| Grab | Rider reaches for the board | Established hold only | Board is released and recovery finishes | A forced release or collision that cancels recovery skips the finish. A tap can finish without entering the hold. |
| Grind | First rail attachment | While attached and traveling | Controlled rail exit, including an ollie or riding off the end in balance | A balance failure or forced detachment skips the finish. Linked rail joints continue the same grind. |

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
| [Grab](art/GrabLibrary.jpg) | Hand, grip point, lean, lift, tilt, roll and yaw. Compare a rear-hand Indy with a lead-hand Weddle, or try both hands on the nose in Rocket air. | 0.17–0.31 s for reach and release together. Add the time spent holding the board. |
| [Grind or slide](art/GrindLibrary.jpg) | Contact point, pitch, yaw, roll and counterbalance. Compare the level 50-50, a crooked nose, a sideways slide and the inverted Darkslide. | 0.30–0.48 s minimum for Complete. Keep balancing as long as the line lasts. |

These are base times before tuning and speed bonuses. To compare poses without socket effects, open **Inventory → Practice** on the ship, then **I → Trick library**. Choose a family, search by name or sort by base time. Bind a sample to a numbered key or the Grind slot. **My gear** returns to owned spares. The library is confined to Practice; its temporary copies cannot be sold, upgraded, saved into presets or brought into a race.

**Movement references.** [Skatephone](https://skatephone.com/skateboard-trick-list), [SkateboardHere](https://skateboardhere.com/skateboard-trick-list.html) and [Fillow](https://fillow.net/en/tricks) informed the choices of spin direction, flip combinations, grind contact and slide entries. The [FIS snowboard trick list](https://www.fis-ski.com/DB/v2/tricks?discipline=SB&event=HP) and [Whitelines grab guide](https://whitelines.com/snowboarding-advice/basics/indys-tindys-essential-guide-grabs) informed hand and edge placement. Ren rides a hovering deck: the nozzle and arms provide body counterweight, telescoping forearms cover the long reaches, and rail contact moves along the underside where a skateboard would use its trucks.

**Level sets base power.** Apply a difficulty and execution-time modifier to get the trick's power rating. At equal level, harder, longer tricks deliver stronger individual effects. Quick tricks trade strength per use for more opportunities to act, easier timing and less exposure before completion.

Power rating scales the **active** carried by each trigger. For attacks, scale damage. For defense and sustain, scale the amount absorbed, blocked or healed. For movement and utility, choose an appropriate magnitude per effect, such as impulse, range or duration. A binary effect such as clearing a status needs its own scaling decision. The host trick's power does not multiply the item's always-on passives.

### Balancing fast and slow tricks

Aim for roughly comparable sustained damage per second at equal level, with the same submodules and successful execution. Preserve the difference in burst damage and commitment. Compare the full repeatable cycle, including recovery. Also measure how often players miss a completion or run out of airtime.

**Illustrative comparison:** with the same On Complete attack, a 0.5 s flip dealing 50 damage and a 1.0 s flip dealing 100 damage both deliver 100 DPS under ideal conditions. The shorter flip can fit a smaller gap. The longer flip can defeat a tougher enemy in one hit.

For a direct hit:

1. `trick rating = base power at level × difficulty/time modifier × tuning multiplier` (also ×3 for an Ultimate).
2. `socket power = trick rating / 100 × submodule upgrade multiplier × repeat power`. A held grab ramps up over the first second of grip. A flip divides the attack budget of a pulsing or continuous channel across its expected ticks.
3. `hit = base hit × socket power × (1 + socket synergy)` before character and target modifiers. [Other effects](COMBO_SYNERGIES.md#scaling-guide-for-the-72-actives) apply the bonus to a specific quantity, such as shield HP, range or duration. Existing limits still apply.

Use authored timing for the difficulty modifier. A speed bonus lets the player perform a trick faster without reducing its base rating.

### Trick speed and optional tuning item

- **Required passive: +X% trick speed.** As a character-wide bonus, it shortens flip execution and grab reach/release. It should apply to timed grind actions where relevant. It does not increase travel speed, shorten the player's chosen hold, or accelerate the grab channel clock. Proposed formula: `effective time = authored time / (1 + speed bonus)`.
- Solar Movement rolls +4–8% trick speed in place of reversal acceleration.
- **Tuner:** move one step toward more power and slower execution or less power and faster execution. Each step changes both power and duration by 15% of base, up to two steps in either direction. Reversing a step uses another tuner.

## Grabs as channeled skills

A grab's **During** slot should have a greater overall impact when the rider commits to a sustained hold. The benefit grows with actual time held. A longer hold also leaves less time to release safely before landing.

- Start the channel clock when the grip is established. Exclude reach, release recovery, paused time and time spent queuing the grab. Reset on release or interruption. A tap that never establishes the grip earns no channel benefit.
- Give immediate value on entering the hold, then increase the strength of subsequent ticks or the sustained effect. On Start and On Complete remain single events. Passives stay constant throughout.
- For a flamethrower, ramp damage per second. For healing, ramp life restored per second. For a reflective shield such as **Mirror Coil**, increase the amount it can block or return as the hold continues. A long hold should outperform a series of taps at the same total hold time.
- **Proposed curve:** start at normal strength, ramp to a capped multiplier, then sustain it. Use elapsed seconds and integrate over time so frame rate cannot change the result. Avoid increasing both tick rate and tick strength by default. Keep the hold bonus separate from the trick's authored difficulty rating.
- For movement and utility effects, select a useful scaling dimension per effect. Respect per-target limits and avoid unlimited rewards. Test how often players choose utility over damage, defense or movement, and whether it changes a route, prevents a hit or improves recovery.

## Storing movement gains

Some movement effects can fire before the rider can use them. **Store ground-only gains until a valid ground state** instead of consuming them in midair. Track the earned amount, its required surface or action and any remaining duration.

Example: a flip completes in the air and earns a ground acceleration buff. The rider catches a rail, grinds and jumps off. The bonus remains pending through the rail sequence. On the next eligible ground contact, apply it once and start its usable-duration timer. A stored benefit is distinct from a potential On Land trigger: the trick already earned the benefit.

Proposed safeguards: keep the strongest pending instance of the same effect, consume it once, and clear pending gains on death, respawn or mission exit. Decide whether a failed landing forfeits a stored gain, how long it can wait and how different bonuses combine. Rail-compatible impulses and vertical assists retain their own rules below.

## Plasma upgrades and stat limits

Inject a submodule with plasma from its [mineral wheel](COMBO_SYNERGIES.md#wheel-of-elements). A Cinder part uses Cinder alone in Focus and adds Lumen and Solar in Triad. Its host's other sockets have no effect on the recipe. Extraction and reinstallation preserve the investment.

- Injection improves the item's existing passive values and increases its active's strength. Identity and quality stay fixed. The price curve and strength gains need campaign playtesting.
- Apply character stat limits **after** aggregating all equipped bonuses. Several items must not bypass the dodge cap. Distinguish a passive's initial roll range, its upgraded value and the final character cap. The candidate caps below remain provisional.
- Preview the old and new passive values, active output on the current trick, plasma cost and any bonus lost to a cap. For example, with a proposed 35% dodge cap, adding 3 percentage points at 34% yields only 1 effective point.

## Loot and terminal modification

Trick modules normally come from loot. Each drop has its own level, trick variant, timing and resulting rating. Roll **one to three occupied slots**, choose distinct slots at random from On Start, During and On Complete, then generate one submodule per occupied slot. A single-submodule drop can occupy any slot. Mineral types roll independently, so a trick can mix minerals or specialize in one. Submodules also drop as standalone items for later installation.

Players can equip a found trick with its existing contents. Unlocking modification technology at the terminal enables changes between missions:

| Operation | Requires | Result |
| --- | --- | --- |
| Salvage | An occupied slot and explicit destruction confirmation | Destroy the installed submodule and free the slot. Recover one scrap and no plasma. |
| Extract | An occupied slot and the required removal item | Free the slot and return the intact submodule to inventory with its rolls and plasma investment. |
| Install | An empty slot, an inventory submodule and the required installation item | Move the item into the selected slot. Its active now uses that trigger and its passives contribute while the trick is equipped. |

An occupied slot must be cleared before installation. A failed operation preserves the original equipment and materials.

## Rolling and reading the catalog

- **72 actives:** six minerals × four roles × three choices. Choose the mineral, then the role, then one of that role's three actives. Start with equal weights within each pool.
- **72 passives:** six minerals × four stat categories × three bonuses. Draw from **all 12** bonuses of the item's mineral, without replacement. Active role places no restriction on passive categories. For example, a defensive item can roll three offensive bonuses.
- **Proposed quality mapping:** Common and Uncommon roll one passive; Rare and Epic roll two; Legendary and Unique roll three. Quality belongs to the submodule. Each passive range is independent of the active. Roll uniformly in whole numbers, or tenths where a range shows decimals. If a quality has special rules later, preserve the one-to-three limit.
- **Stacking:** Add matching bonuses across installed items. Keep fractional life and damage internally; round the final displayed total. `pp` means percentage points added to a chance. Proposed caps: 35% dodge, 60% critical chance, 50% total damage reduction, 50% cooldown reduction. Changing maximum life must not refill missing life for free.
- **One-shot** means On Start or On Complete. Unless specified, temporary one-shot buffs last 1.5 seconds. **During** means continuous while active, or a pulse on entry and every 0.75 seconds while active. A pulse stops repeating when the trick ends. Refresh a matching temporary effect instead of stacking copies. Limit repair, extra loot and free charge from repeated activations to once per target or reward event as described below.
- **Targeting:** In the tables, nearest means the closest living enemy within a base range of 345 px with a clear line of sight. Nearby means within 80 px. No valid target means no shot and no cost. Forward follows travel direction, falling back to facing when stationary. A marked enemy is visibly tagged for the specified effect.
- **Movement:** Preserve steering, collision and rail attachment. Apply forward speed along the rail tangent while grinding. Vertical assists wait for the next voluntary launch if grounded or grinding, expire after two seconds, and never stack extra jumps. During vertical assists on a grind apply to the rail exit. No effect forces the rider off a rail.
- **Damage:** Direct active damage uses the source mineral's element. Reflected damage cannot be reflected again. Percentages in the active tables are starting values for tuning. These effects need playtesting against the short duration of a flip and the much longer duration of a grind.

### Mineral damage bonuses

Each mineral's 12-passive pool includes a bonus to its own damage type. It rolls like any other passive. For the same roll, the mineral bonus is **50% stronger** than generic damage. Roll the generic value first and multiply by 1.5, keeping fractions.

| Generic damage | +3% | +4% | +5% | +6% |
| --- | --- | --- | --- | --- |
| Matching mineral damage | +4.5% | +6% | +7.5% | +9% |

Apply the bonus to each matching damage component across all equipped tricks. With +5% generic damage and +7.5% Solar damage, shock damage gains 12.5% and other damage gains 5%. A mixed attack gets the Solar bonus only on its shock portion.

## Cinder · Red · Fire

Cinder rewards closing distance, hitting hard and breaking through obstacles.

| Role | Active | One-shot | During |
| --- | --- | --- | --- |
| Offense | Flamethrower | Spray a 0.4 s cone toward the nearest enemy. | Sustain the cone, tracking the nearest enemy as the rider moves. |
| Offense | Blast Furnace | Detonate a fire ring around the rider, knocking nearby enemies outward. | Pulse smaller rings around the rider. |
| Offense | Cinder Mortar | Lob an explosive ember at the nearest enemy's predicted position. | Lob one smaller ember per pulse. |
| Defense | Kiln Plating | Reduce the next incoming hit by 60%. | Reduce incoming contact damage by 35%. |
| Defense | Backdraft | Surround the rider with a shell that absorbs one hit and explodes. | The shell absorbs one hit, then takes 2 s to reform while the trick continues. |
| Defense | Heat Screen | Vaporize nearby hostile bullets. | Burn one incoming bullet every 0.4 s within 45 px. |
| Movement | Rocket Kick | Add a forward burst without changing vertical speed. | Apply sustained forward thrust up to the speed cap. |
| Movement | Blast Lift | Fire a downward jet for a short upward impulse. | Apply upward thrust while falling, slowing descent. |
| Movement | Afterburner | Raise top speed by 25% for 1.5 s. | Raise top speed progressively to +35% over 2 s of uninterrupted travel. |
| Utility | Breach Charge | Break nearby crates and weak barricades, releasing their contents. | Break destructible props as the rider passes within 40 px. |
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
| Offense | Acid Spit | Launch a corrosive glob that damages the nearest enemy over 3 s. | Spit at the nearest enemy each pulse, refreshing corrosion. |
| Offense | Spore Bloom | Infect a target. Its defeat spreads infection to nearby enemies once. | Infect one new nearby target each pulse. Secondary infections cannot spread. |
| Offense | Caustic Wake | Leave an acid pool at the trigger position for 2 s. | Leave a short damaging trail along the travel path. |
| Defense | Repair Nanites | Restore 8% of maximum life over 2 s. A 5 s cooldown prevents repeated healing. | Regenerate 3% maximum life per second while moving. |
| Defense | Adaptive Shell | Gain a barrier worth 12% maximum life, lasting up to 3 s. | Grow a barrier at 5% maximum life per second, capped at 20%. |
| Defense | Purge | Remove corrosion, burn and movement slows. | Suppress those conditions for the duration of the trick. |
| Movement | Spring Tendon | Increase the next launch impulse by 25%. | Build up to +35% launch impulse over 1 s, consumed by the next launch. |
| Movement | Lubricant Burst | Cut coasting friction by 60% for 1.5 s. | Reduce ground and rail friction by 45%. |
| Movement | Rebound | Store one assisted bounce for the next clean landing; hold jump to use it. | Build bounce strength while traveling. Release jump before landing to decline it. |
| Utility | Salvage Magnet | Pull loose scrap and crystals within 150 px toward the rider. | Attract loose pickups within 100 px continuously. |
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
| Offense | Ice Lance | Fire a piercing shard through the nearest enemy and targets behind it. | Fire smaller piercing shards on each pulse. |
| Offense | Frost Nova | Damage and chill nearby enemies, slowing them by 40% for 2 s. | Pulse a smaller damaging chill field. |
| Offense | Shatter | Detonate existing chill on nearby enemies for bonus damage; otherwise apply chill. | Alternate applying chill and detonating it on each affected target. |
| Defense | Ice Aegis | Block one projectile and freeze its shooter for 0.5 s. | Block one projectile per second and briefly chill its shooter. |
| Defense | Cold Snap | Freeze nearby melee attackers for 0.6 s. | Slow nearby enemy attack windups by 35%. |
| Defense | Softfall | Protect against the next failed landing's damage and halve its recovery time. | Limit descent speed and reduce collision damage while falling. |
| Movement | Updraft | Add a small vertical lift without resetting trick progress. | Reduce falling gravity by 40%. |
| Movement | Vector Jets | Push horizontally in the held direction, preserving vertical velocity. | Double horizontal air acceleration and improve direction changes. |
| Movement | Air Brake | Remove 40% of horizontal speed for a tight landing. | Brake gradually while the rider holds opposite the direction of travel. |
| Utility | Rail Magnet | Widen the next rail capture window for 2 s. | Increase rail snap range and highlight compatible rails. |
| Utility | Trajectory Lens | Show the predicted landing point for 2 s. | Continuously update the landing projection and flag unsafe ground. |
| Utility | Cryo Lock | Disable the nearest electrical hazard for 3 s. | Suppress electrical hazards within 65 px, restoring them after the rider passes. |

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
| Offense | Chain Lightning | Strike the nearest enemy and arc to two additional targets. | Pulse lightning to the nearest enemy and one neighbor. |
| Offense | Velocity Cannon | Fire a bolt whose damage scales with current travel speed. | Build charge from distance traveled and fire every 100 px. |
| Offense | Static Discharge | Electrify the next enemy touched, releasing a shock burst. | Discharge on contact once per enemy per trick. |
| Defense | Mirror Coil | For 1.5 s, block the next direct hit and reflect its damage at the attacker. | Block up to 2 HP × hold power and return the blocked damage once every 0.75 s. The shield reappears when the coil is ready. Environmental damage bypasses it. |
| Defense | Flash Step | Evade direct hits for 0.2 s. | Gain 25 pp dodge while moving above normal riding speed. |
| Defense | Capacitor Guard | Absorb the next hit and convert each point absorbed into 3% Ultimate charge. | Reduce damage by 25% and convert prevented damage into charge, capped at 10% per trick. |
| Movement | Rail Accelerator | Add speed in the current travel direction; double the impulse on a rail. | Accelerate toward the speed cap, with stronger thrust on rails. |
| Movement | Momentum Bank | Store current speed for 2 s and restore lost speed at the next surface transition. | Preserve the highest speed reached through rail joints and clean transitions. |
| Movement | Quickshift | Immediately reverse horizontal travel if the opposite direction is held. | Reduce reversal time by 60% while steering against momentum. |
| Utility | Overcharger | Increase earned Ultimate charge by 30% for 2 s. | Increase earned charge by 20% from hits and rail travel. |
| Utility | Dynamo | Store the next 120 px of uninterrupted travel as 5% Ultimate charge. | Earn 2% per 100 px traveled, capped at 12% per trick. |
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
| Offense | Prism Beam | Fire a narrow beam at the nearest enemy, piercing aligned targets. | Sweep the beam toward the nearest target, dealing sustained damage. |
| Offense | Judgment Mark | Mark the nearest enemy for 3 s. The next trick hit detonates the mark. | Mark one unmarked target per pulse. Each mark detonates once. |
| Offense | Halo Blades | Send three blades outward in a fan toward the nearest enemy. | Orbit the rider with blades that strike each target at most twice per second. |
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
| Offense | Executioner | Strike the lowest-life visible enemy in range for double damage below 30% life. | Pulse weaker strikes against wounded enemies, prioritizing the lowest life fraction. |
| Offense | Gravity Well | Open a short-lived vortex at the nearest enemy, pulling nearby mobs into its center and damaging them. | Maintain a smaller damaging vortex just ahead of the rider. |
| Offense | Void Rupture | Detonate a close-range burst that grows stronger as rider life falls. | Emit a pulse on each new enemy contact, with the same missing-life scaling. |
| Defense | Siphon Veil | Convert 20% of the next trick hit's actual damage into life. | Leech 8% of actual trick damage, capped at 10% maximum life per second. |
| Defense | Phase Skin | Ignore enemy body contact for 0.4 s. Terrain and projectiles remain solid. | Pass through enemy bodies while performing the trick. Contact attacks still register. |
| Defense | Dread Field | Weaken nearby enemies, reducing their outgoing damage by 30% for 2 s. | Enemies nearby deal 20% less damage while inside the field. |
| Movement | Shadow Dash | Dash forward up to 60 px, stopping at solid terrain or the end of a rail. | Gain a burst of forward speed on passing each new enemy. |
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
3. **Approximations.** Targeted attacks use immediate hits and colored feedback. Survey Pulse points to the next beacon or extraction, highlights nearby rails and flags projected contact near electrical hazards. It does not solve the full route. Purge clears and suppresses shock slow. The current mission has no player burn or corrosion sources, and a failed landing causes a tumble without direct HP damage. Softfall shortens that tumble. Reflection depends on direct attacks carrying a source.
4. **Legacy gear.** Compare original built-in properties plus installed submodules with newly generated items. The two sources of power may favor earlier drops.
