# Combo synergies and the mineral wheel

**3D campaign.** There are 15 patterns on trick modules and Ollies, plus Attunement on [rider gear](RIDER_GEAR.md). The percentages, reach distribution, prices and power gains are initial playtest values. See [Trick modules](TRICK_SUBMODULES.md) for how to equip and use each socket.

A trick module can occasionally roll one extra line describing **what the rider does → which effects improve → by how much**. A setup rewards using the module early. A payoff rewards saving it for later. Both work with ordinary gear.

> **Kickflip · Catalyst:** Finish this Cinder trick to strengthen Solar effects by 20% for the rest of the combo.

Put Rocket Kick on that Kickflip and Velocity Cannon on a grab. The kick adds speed, the cannon rewards speed, and Catalyst strengthens the shot. Leading with the grab still makes sense if the target is about to move out of range.

## Wheel of elements

```text
            Cinder
           /      \
       Lumen      Solar
         |          |
      Verdant     Umbra
           \      /
             Azure
```

Start at any mineral and count steps in both directions. The two paths meet at the opposite mineral. This order puts fire opposite cold and light opposite void, with shock opposite acid.

| Starting mineral | One step | Two steps | Opposite |
| --- | --- | --- | --- |
| Cinder | Lumen, Solar | Verdant, Umbra | Azure |
| Solar | Cinder, Umbra | Lumen, Azure | Verdant |
| Umbra | Solar, Azure | Cinder, Verdant | Lumen |
| Azure | Umbra, Verdant | Solar, Lumen | Cinder |
| Verdant | Azure, Lumen | Umbra, Cinder | Solar |
| Lumen | Verdant, Cinder | Azure, Solar | Umbra |

### Five submodule upgrade tiers

Start at Focus 0. Buy levels 1–10 in each of the first four tiers, then continue through **Chromatic** with no level cap. The purchase after Focus 10 is Triad 1. There is no separate promotion fee. Each level spends the listed minerals directly from ship storage.

The [inventory diamond](GAMEPLAY_REVIEW.md#reading-item-icons) counts all purchases on that chip, so Triad 1 shows **11** and Convergence 10 shows **40**. From **41** onward, a star marks Chromatic. Inspect the chip to see both the total and the level within Chromatic. The diamond keeps its original quality color through every upgrade. [Compare levels 40 and 41](art/ItemIcons.png).

**Starting prices per level.** Both neighbor columns give the amount for **each** of the two minerals at that distance. The last column sums the first ten purchases in that tier.

| Tier | Main | One step, each | Two steps, each | Opposite | Level 1 total | Level 10 total | Levels 1–10 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| I · **Focus** | 6 | — | — | — | 6 | 10 | 80 |
| II · **Triad** | 6 | 2 | — | — | 10 | 22 | 160 |
| III · **Pentad** | 7 | 5 | 4 | — | 25 | 45 | 350 |
| IV · **Convergence** | 10 | 8 | 7 | 6 | 46 | 70 | 580 |
| V · **Chromatic** | 20 | 20 | 20 | 20 | 120 | 186 | 1,512 |

- **Focus through Convergence:** Use the starting recipe for levels 1–2. Add one of every required mineral at levels 3, 5, 7 and 9. Focus costs 6, 6, 7, 7, 8, 8, 9, 9, 10 and 10 matching minerals. Existing ranks keep their strength and original rolls.
- **Chromatic:** For level `n` starting at 1, charge `round(20 × 1.05^(n − 1))` of **each** mineral. Calculate from the original 20 every time and round once to the nearest whole unit per mineral. This keeps rounding errors from compounding.

| Chromatic level | Each mineral | Total for that level |
| --- | ---: | ---: |
| 1 | 20 | 120 |
| 10 | 31 | 186 |
| 20 | 51 | 306 |
| 50 | 218 | 1,308 |

At 5% growth the price roughly doubles every 14 levels. Watch for progress stalling past level 20. At **Augments**, select an installed part to see the next tier and level. The wheel circles the main mineral and lights the required ones. Each pair beside a mineral reads **stored / cost**. Red marks a shortfall. An upgrade spends the entire recipe together. Hover the wheel for a summary.

### Strength per level

Each level adds a share of the **original** active strength and passive values. A negative passive keeps its sign. The Ultimate multiplier and existing caps still apply.

| Tier | Active gain per level | Passive gain per level | Active / passive multiplier at level 10 |
| --- | ---: | ---: | ---: |
| Focus | 10% | 8% | 2× / 1.8× |
| Triad | 5% | 4% | 2.5× / 2.2× |
| Pentad | 3% | 2.4% | 2.8× / 2.44× |
| Convergence | 2% | 1.6% | 3× / 2.6× |
| Chromatic | 1% | 0.8% | 3.1× / 2.68× |

The save keeps the cumulative `Rank` on each part. Rank 41 means Chromatic 1. [MineralWheel.cs](../scripts/modules/MineralWheel.cs) holds the wheel order, levels per tier, starting recipes, step interval, Chromatic price and growth, and the weights for strength. [SubmoduleItem](../scripts/modules/SubmoduleCatalog.cs) applies those weights to the two base gains. Prices and mineral balances use arbitrary-precision integers and keep the existing numeric save format.

### Why travel matters

A **Cinder Pentad** starts at 7 Cinder, 5 each of Lumen and Solar, and 4 each of Verdant and Umbra. Across ten levels that becomes **90 Cinder, 70 Lumen, 70 Solar, 60 Verdant and 60 Umbra**. The two distant minerals account for 34% of the tier's cost, up from 12% in the original 9:3:3:1:1 recipe.

Each [planet](CAMPAIGN_LOOP.md#planetary-control) supplies a main mineral and one or both neighbors. For a Cinder build, look for a Solar planet with both Cinder and Umbra seams, then a Lumen world with Verdant. An Azure world adds the opposite mineral for Convergence. On a contested planet, choose the area whose patrols drop the mineral you need. Ride one site while a drill works another, and send the mining ship for a missing primary mineral.

### Pacing checks for playtests

- **Focus 10:** Aim for 5–8 targeted clears from empty storage. At Power 100, bringing home 7 primary units, earning 1 extraction bonus and unloading 2 matching units from the mining ship gives 10 per clear, or 8 clears. At 20 matching units per clear it takes 4. A saved stockpile can accelerate a new part.
- **Convergence 10:** All 40 levels of one part cost **1,170 minerals**: 370 main, 210 of each immediate neighbor, 150 of each distant neighbor and 80 opposite. At 20 usable minerals per clear after other spending, that takes at least 59 clears. At 10 it takes 117. This is a long-term investment in a favorite part across the 126-contract campaign.
- These are budget examples. Record actual clears per tier, how often a single mineral blocks an upgrade, and how long a replacement part takes to catch up. Compare primary and secondary minerals with and without the ship and drills. Tune the tier recipes, levels per tier and price increases against those results.

### Four tiers of synergy reach

The **submodule** keeps its upgrade tier when moved. The **trick module** carries the synergy and its rolled reach. Upgrading a Cinder part leaves it a Cinder part, even after spending all six mineral types. A Convergence synergy works on ordinary, unupgraded parts.

For example, **Cinder Resonance** always requires completing this Cinder trick. Its tier changes which later sockets receive +15%:

| Roll | Eligible effects for the rest of the combo |
| --- | --- |
| Cinder Focus | Cinder |
| Cinder Triad | Cinder, Lumen and Solar |
| Cinder Pentad | Everything except Azure |
| Convergence | All six minerals |

Use the same percentage for every eligible socket. Convergence already reaches all six minerals, so Chromatic applies only to submodule upgrades. Its infinite levels leave synergy reach and the combo bonus cap unchanged.

- **Catalyst** can aim at a different mineral. Cinder → Solar Focus keeps the original +20% to Solar. A focused roll can beat a broader roll in a specialized loadout.
- **Spectrum** already fits the wheel: Cinder → Azure Pentad covers everything except Cinder. The opposite mineral's Pentad always excludes the starting mineral.
- **Stockpile** can widen the condition instead of the target. “+10% per previous trick in the Cinder Triad” counts a mixed Solar/Lumen trick once. Family variants still use flips, grabs or grinds.
- **Full Charge** can roll a group such as Azure Triad, covering Azure, Umbra and Verdant. A Convergence Ollie strengthens every later eligible socket after a fully charged takeoff.

[ComboSynergy.cs](../scripts/modules/ComboSynergy.cs) uses mission Power for reach. These probabilities apply **after** rolling Resonance, a mineral Stockpile or Full Charge. Catalyst always targets a different Focus. Spectrum joins the pool at Power 180 with a fixed opposite Pentad. The initial chance of a synergy stays the same across Power bands.

| Mission Power | Focus | Triad | Pentad | Convergence |
| --- | ---: | ---: | ---: | ---: |
| Below 180 | 75% | 25% | — | — |
| 180–349 | 60% | 30% | 10% | — |
| 350+ | 40% | 35% | 20% | 5% |

## Roll catalog

Names of minerals and families below are examples of what a player might find. Each item keeps its specific wording. A **mineral group** or **role** targets matching active sockets. A **trick** or **family** targets every active socket on the qualifying trick. Passives stay constant.

### Set up another trick

| Roll | Condition | Target | Bonus |
| --- | --- | --- | --- |
| Resonance | Finish this Cinder trick | Cinder effects on every later trick | +15% |
| Catalyst | Finish this Cinder trick | Solar effects on every later trick | +20% |
| Spectrum | Finish this Cinder trick | Every later effect except Cinder | +8% |
| Handoff | Finish this flip | Every later grab | +12% |
| Counterattack | Finish this trick with a Defense socket | Offense effects on the next trick with Offense | +20% |
| Hold Fast | Hold this grab for at least 0.35 s, then finish recovery | The very next trick, including a grind | +25% |
| Clean Exit | Finish this grind with the needle inside the green brackets | Next flip or grab | +25% |

### Build up to this trick

| Roll | Condition | Target | Bonus |
| --- | --- | --- | --- |
| Stockpile | For each earlier trick of the named mineral or family | This trick | +10% each, up to +30% |
| Variety | For each other family already completed | This trick | +12% each, up to +24% |
| Encore | Complete this module, then one different module, then start this one again | The returning trick | +30% |
| Closer | For each earlier completed trick | Only this trick's Complete socket | +15% each, up to +45% |

Stockpile rolls one requirement, such as “+10% per earlier Cinder trick” or “+10% per earlier flip.” Variety on a grind gives +12% after two flips and +24% after a flip and a grab. Encore checks physical modules: Shove-it → Nose Grab → Shove-it qualifies. Putting one Shove-it on two keys cannot supply the middle trick.

### Ollie rolls

| Roll | Condition | Target | Bonus |
| --- | --- | --- | --- |
| Head Start | Take off | First flip or grab | +12% |
| Full Charge | Take off at full jump charge | All later Azure effects | +15% |
| Second Wind | Take off and finish one aerial trick | Second aerial trick | +25% |
| Rail Transfer | Ollie out of a successfully completed grind | Next grind before touching the floor | +30% |

Ollies can set up a combo from the ground or a rail. Each roll activates once per combo, on its first qualifying takeoff. A rail ollie preserves the earlier sequence. The rider can insert a flip between rails to restore full repeat power and still collect Rail Transfer.

### Rider gear: Attunement

Each Visor, Hull or Board has a **2% chance** of Attunement at any quality, including the introductory drops. Finish a flip, grab or grind with a socket matching the piece's mineral. The next trick with the matching role gets **+10%** on its sockets of that role. Visors target Offense, Hulls target Defense and Boards target Movement. The follow-up can use any mineral. Tricks without the role leave the bonus ready. Each piece can grant its bonus once per combo, within the usual +50% cap.

Inventory checks both requirements against the loadout you’re previewing. **Inactive** identifies a missing mineral or role. Only sockets on flips, grabs and grinds count. Once both requirements are met, a gold ring marks each socket that can receive the bonus.

For example, finish Nose grab with Solar Chain Lightning to activate a Solar Visor. A defensive grind leaves the bonus ready. Start Kickflip to boost its Azure Ice Lance on completion. The Visor's own passive rolls remain constant.

## Counting and timing

- Count successfully completed flips, grabs and grinds. A completed trick counts once for each distinct installed mineral, even if an attack missed. Three Cinder sockets give one Cinder count. Cinder plus Solar counts once for each mineral and once toward total tricks.
- A grab finishes after release recovery. Hold Fast counts time at full grip, including the minimum grip on a tap. A grind can finish on a balance slip after its minimum time. Clean Exit still requires the needle inside the green brackets. Linked rails, recurring pulses, hits and enemies struck never add counts.
- At trick start, [ComboChain](../scripts/player/ComboChain.cs) reads earlier completions and locks in the gear synergy for each socket through Start, During and Complete. Complete resolves before a queued follow-up starts. A setup can benefit a later use of itself. An interrupted trick earns no setup or count.
- Each setup grants its bonus once per physical module per combo. “Next” waits for the next qualifying start and is spent even if that trick is interrupted. “Every later” lasts through the combo. Payoffs read the history each time; repeated completions count toward explicit per-trick bonuses.
- Use the existing combo window, including Combo Keeper. Clear counts and unused bonuses on floor landing, failure, expiry, respawn or mission exit. Already triggered effects keep their earned strength for their normal lifetime.
- Ollies are sources only. They consume no “next trick” bonus and add no counts. Ultimates run independently. Keep base contact attacks, original built-in properties, passive stats, loadout Power and landing charge rules unchanged.

## Air flips

Steer the rider through a full 360° in one direction. Turning with your initial travel direction earns a **Front flip**; turning against it earns a **Backflip**. Reversing the spin starts a new sweep. Pausing the spin preserves progress in the air. Touching a rail, wall or floor clears an unfinished turn. Board tricks, automatic leveling and zero-gravity thrust earn no turns.

At full input with no modifiers, rotation ramps up to 550°/s over half a second. The first turn takes about 0.92 s. Each completed turn restarts the ramp so you can release near level or hold for another turn. On flat ground at normal gravity, starting Kickflip near the apex of a fully charged jump lets the starter Ice Lance deal 50 HP on completion instead of 25.

Each turn refreshes the combo timer and adds **+100% active output** for the rest of that combo. The first gives ×2, the second ×3, the third ×4. A moving rider also earns [momentum](GAMEPLAY_REVIEW.md#manuals-momentum-and-wall-rides). The turn appears in the combo summary and leaves repeat power, mineral counts, mastery and landing charge unchanged.

Apply `(1 + gear synergy) × (1 + completed air flips)` to the same value listed for each active below. The +50% cap applies to gear synergy. A 50% repeat with +20% synergy and one air flip delivers 120% of normal output before ability limits. Flip, Grab and Grind use the current multiplier at Start, on each During activation and at Complete. A turn can strengthen a trick already in progress. Earlier hits stay resolved and Ultimate runs independently.

A rail catch carries completed turns into the grind. Landing on the deck, losing the combo, taking an unprotected hull hit or using a portal or gravity well clears the multiplier. See [air flip passives](RIDER_GEAR.md#air-flips) for the optional damage, speed and defense rolls.

## What +20% means

Add matching bonuses **per socket**, up to **+50%**. Multiply one chosen value of that effect by `1 + bonus`, then enforce its normal limits. Calculate the value with the usual rating, rank, repeat power, hold ramp and character bonuses. Keep fractions. A 50% repeat with +20% synergy delivers 60% of normal output. Tick count, hold time, attack cadence and trick speed stay the same.

**Mixed example:** After the Catalyst Kickflip, use a Nose Grab with Stockpile (+10% per earlier flip). Its Solar Chain Lightning gets +30%: the first hit rises from 15 to 19.5 damage. Each jump still loses 25% of the previous hit. Its Lumen Hardlight Shield gets +10%: a 20 HP barrier becomes 22 HP. Reversing the order gives neither bonus on that grab.

At +20%, a 30% chance becomes 36% and a +25% speed bonus becomes +30%. The rider's base speed stays the same. Keep all limits on rewards, charge, mitigation, healing, speed and target count. Show the effective change when a limit cuts the bonus short.

### Scaling guide for the 72 actives

The value depends on the socket's mode. **Grace** adds `min(0.30 s, 1 s × bonus) × repeat power` of protection or assistance to an on/off effect. At +20% and full power this gives 0.20 s. A sustained effect grants grace once on successful completion if it actually ran. Interruption grants none.

| Offense | Value to improve |
| --- | --- |
| Flamethrower, Blast Furnace, Cinder Mortar, Ice Lance, Frost Nova, Chain Lightning, Velocity Cannon, Static Discharge, Prism Beam, Halo Blades, Executioner, Void Rupture | Damage per hit. Keep the same targets, thresholds, pulse rates and secondary effects. |
| Acid Spit, Spore Bloom, Caustic Wake, Gravity Well | Damage budget across the normal hits and ticks. Spread inherits the earned strength once. Keep field size, pull and lifetime fixed. |
| Shatter | Detonation damage against chilled targets; chill duration when applying chill instead. |
| Judgment Mark | Stored detonation damage. The triggering hit uses its own bonus separately. |

| Defense | Value to improve |
| --- | --- |
| Hardlight Shield, Adaptive Shell, Repair Nanites | Shield HP or hull HP restored. For gradual buildup, increase the rate within the existing limit. |
| Kiln Plating, Sanctuary, Dread Field | Damage reduction fraction, subject to mitigation limits. |
| Mirror Coil, Backdraft | Reflected damage or explosion damage. Keep the number of blocks fixed. |
| Ice Aegis, Cold Snap | Freeze or chill duration; sustained Cold Snap increases windup slow. |
| Heat Screen | Interception radius. |
| Flash Step | Evade duration up to 0.6 s, followed by 0.3 s of shared recovery. During a trick, the dodge contribution. |
| Capacitor Guard, Siphon Veil | Charge or repair per point absorbed or dealt. Preserve per-trick and per-second limits. |
| Softfall | Time saved on recovery; during a trick, collision mitigation. |
| Safety Net, Phase Skin | Armed or protected duration; during a trick, grace after finishing. |
| Purge | Grace against new slows after cleansing or finishing suppression. |

| Movement | Value to improve |
| --- | --- |
| Rocket Kick, Rail Accelerator, Vector Jets, Slipstream | Impulse or sustained acceleration. |
| Blast Lift, Updraft, Spring Tendon, Rebound | Lift, gravity reduction, stored launch bonus or bounce strength, as applicable. Blast Lift, Updraft and Ghost Descent share one airborne Start or Complete use until ground or rail contact. |
| Afterburner, Lubricant Burst, Air Brake | Added top speed, friction reduction or braking strength. |
| Gyroscope, Balance Servo, Guide Rails | Strength of the alignment or centering correction. Preserve steering. |
| Momentum Bank | Storage duration; during a trick, grace for a surface transition. |
| Quickshift, Shadow Dash | Reversal impulse or dash distance; during a trick, reversal assistance or pass-by burst. Terrain and rail ends still stop a dash. |
| Ghost Descent | Brief grace with reduced falling gravity after arresting a fall; during a trick, descent assistance. Never add another jump. |

| Utility | Value to improve |
| --- | --- |
| Breach Charge, Salvage Magnet, Rail Magnet | Added break, attraction or snap radius. Exclude the rider's existing reach. |
| Smelter, Reclaimer | Tag or reward window. Sustained Reclaimer scales the chance per crate, capped at 100%. One bonus item at most per target. |
| Thermal Scan, Prospector, Trajectory Lens, Survey Pulse | Reveal duration; while held, hazard range, mineral range, prediction horizon or rail highlight range respectively. |
| Cryo Lock | Suppression duration; while held, suppression radius. |
| Overcharger, Dynamo | Extra charge multiplier or charge per distance. Keep required distance and charge limits. |
| Relay | Seconds recovered or extra recharge rate. Relay remains excluded. |
| Target Lock, Threat Fade | Lock or concealment duration; while held, acquisition range or concealment grace respectively. |
| Combo Keeper | Extension time or expiration slowdown. Keep the once-per-combo extension rule. |
| Null Signal, Entropy Tag | Attack delay or added vulnerability. |

## Finding and reading a synergy

- Each randomly dropped Flip, Grab or Grind has a **5% chance**. A dropped Ollie has a **25% chance**. Quality has no effect. The extra line takes no socket and stays on the host through socket changes and tuning. Loose parts, starter modules, the first Nose grab, Practice samples and Ultimates are excluded.
- Each eligible pattern has equal weight within its host's pool. The game picks the pattern before its parameters. Source minerals come from installed sockets. Handoff picks a different family. Full Charge can target any mineral. Counterattack requires Defense; Closer needs a Complete socket. If a swap removes a requirement, the module shows “Inactive · needs …”. Installing a suitable part restores the line.
- [Campaign cargo](../scripts/game/Campaign.cs) limits Ollies to 8% of host rolls from mission Power 180. With the workshop open, 25% of regular finds are loose parts. At Power 250 with Ultimates unlocked, the chance per regular find is `0.75 × (0.08 × 0.25 + 0.92 × 0.90 × 0.05) ≈ 4.6%`. At about 1.46 regular finds per clear, expect roughly **one trick or Ollie synergy per 15 clears**. Independently, the rider gear roll adds a 0.7% chance of Attunement per ordinary clear and 1.5% per guardian clear after the introductory drops.
- A sample of 50,000 Power 250 clear rewards produced 3,376 synergies among 73,135 finds (4.62%), including 1,108 on Ollies. The median wait between clears with a synergy was 11 clears; the 90th percentile was 33. This samples only the loot rolls. Check how those waits feel in play. To repeat, draw run seeds with `new Random(731)` using `Next(2147400000)` and follow `Campaign.Budget` and [RollCargo](../scripts/game/GameState.Campaign.cs) with the workshop and Ultimates unlocked, after the guaranteed opening reward.
- Linked gold rings identify a synergy in inventory and on the results screen. In **Details**, a gold ring marks each socket that can gain a bonus. Select it to see the matching synergies.
- On the ride bar, the gold percentage beside the trick icon shows its highest socket bonus. After an air flip it shows the combined multiplier. Hover over the trick for each socket's bonus and sources. An active trick keeps its locked gear bonuses; idle tricks preview a start now. **Next 50%** refers to repeat power.
- **Bridge → Arcade → Practice** shows the most recent changes and their sources. For example, “Chain Lightning 15 → 19.5 damage · Catalyst +20%, Stockpile +10%.” Direct damage uses the first affected hit before whole-HP rounding, excluding any separate Judgment detonation. Deferred or conditional effects can show their output rating. Grace appears when granted.
