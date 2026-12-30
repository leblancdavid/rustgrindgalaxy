# Offensive ability coverage

> Historical results from before taps required a full grip. Complete now fires later. See [current timing and rerun instructions](SIMULATION.md#situational-benchmark).

18 attacks × 48 encounters × 3 triggers × 3 positions = **7,776 comparisons** with an empty socket. All use one Nose grab at 100 output. [Method and rerun instructions](SIMULATION.md#situational-benchmark).

Check [how precisely to line up each attack](OFFENSE_POSITIONING.md) and [how much time the rider has to land](OFFENSE_EXECUTION.md) before tuning damage. The controlled encounters below give the rider extended airtime and protection from hits.

[Review flags](#review-flags) · [Encounters](#encounters) · [Start](#start) · [During](#during) · [Complete](#complete)

## What the extra encounters change

Counts cover attack and trigger combinations with at least one competitive result or outright lead in each set. The last three columns split outright leads by trigger.

| Set | Cases | Competitive | Led outright | Start | During | Complete |
|---|---|---|---|---|---|---|
| Original | 32 | 54 | 52 | 17 | 17 | 18 |
| Added | 16 | 29 | 24 | 9 | 6 | 9 |
| All | 48 | 54 | 54 | 18 | 18 | 18 |

First outright lead for **Cinder Mortar (Start)**: Flash, Convoy.

First outright lead for **Blast Furnace (During)**: Surprise.

## Where each attack competes

Each entry reached at least 85% of the best result for that encounter and trigger at **every** tested position. **Bold names** led outright at every position. Weak counts how many of the 144 encounter/trigger pairs scored below half the leader at every position. These cases have no campaign frequency weights.

| Attack | Start | During | Complete | Weak |
|---|---|---|---|---|
| Flamethrower | Charge, Line, Swarm, Pack, **Cone**, Flyby, Clash, Reversal, **Open**, Runners, Zigzag | Sprint, Dodge, Fan, Bend, Arc, Crowd, Swarm, Pack, **Cone**, **Cross**, Inbound, Flash, **Open**, **Cover**, **Runners**, **Patrol**, **Fragile**, **Sturdy**, **Zigzag** | Charge, Line, Swarm, Pack, **Cone**, Cross, **Open**, Zigzag | 44 |
| Blast Furnace | **Ring**, Risk, **Surprise** | Ring, Risk, **Surprise** | **Ring**, Risk, **Flyby**, Clash, **Surprise** | 124 |
| Cinder Mortar | Snap, Crowd, Swarm, **Flash**, **Convoy**, Escape | Pursuit, **Crowd**, Swarm, **Convoy**, **Reversal** | Dodge, **Crowd**, Swarm, Cross, Inbound, **Convoy**, **Reversal**, Escape | 63 |
| Acid Spit | **Duel**, **Pursuit**, **Cross** | **Duel**, Cross | **Duel**, Pursuit, Cross | 113 |
| Spore Bloom | Pack, **Host**, **Fragile** | Pack, **Host** | Pack, **Host**, Inbound, **Fragile** | 90 |
| Caustic Wake | Pack, **Below**, **Pass** | Pack, **Below**, **Pass** | Pack, **Below**, **Pass** | 128 |
| Ice Lance | **Snap**, Pursuit, **Dodge**, Charge, Flyby, Clash, Cross, Escape | **Snap**, Sprint, **Pursuit**, Dodge, Escape | **Snap**, Pursuit, **Dodge**, Charge, Cross, Escape | 82 |
| Frost Nova | **Wide**, Brake | **Wide**, **Brake** | **Wide** | 117 |
| Shatter | **Frost** | **Frost** | **Frost** | 140 |
| Chain Lightning | **Arc**, Swarm | Fan, **Bend**, **Arc**, Swarm, Flash | **Arc**, Swarm, Inbound | 91 |
| Velocity Cannon | **Sprint**, Pursuit, **Overtake**, Flyby, Clash | Pursuit, **Overtake** | **Sprint**, **Pursuit**, **Overtake** | 130 |
| Static Discharge | **Charge**, **Flyby**, **Clash**, **Inbound** | **Charge**, **Flyby** | **Charge**, Inbound | 122 |
| Prism Beam | **Reach**, **Line**, **File** | **Reach**, Sprint, Pursuit, Dodge, **Line**, Fan, Swarm, Cross, Inbound, **File**, **Escape** | **Reach**, **Line**, **File** | 69 |
| Judgment Mark | **Combo**, **Far**, **Tag** | **Combo**, **Far**, **Tag** | **Combo**, **Far**, **Tag** | 135 |
| Halo Blades | Line, **Fan**, **Bend**, Swarm, Reversal, Open, **Sturdy**, **Zigzag**, **Threshold** | **Ring**, **Risk** | Line, **Fan**, **Bend**, Swarm, **Flash**, Open, **Cover**, **Sturdy**, **Zigzag**, **Threshold** | 68 |
| Executioner | **Focus**, **Finish**, Threshold | **Focus**, **Finish**, **Threshold** | **Focus**, **Finish**, Threshold | 93 |
| Gravity Well | **Crowd**, Swarm, Pack, **Brake**, **Set**, **Cover**, **Runners**, **Patrol**, Escape | Arc, **Set**, Cover | Crowd, Swarm, Pack, **Brake**, **Set**, Inbound, Cover, **Runners**, **Patrol**, Escape | 85 |
| Void Rupture | **Risk** | **Clash** | **Risk**, **Clash** | 126 |

## Review flags

**18 of 18** attacks were competitive in at least one case. **18** led outright in at least one case at every tested position. Across triggers, **54 of 54** attack and trigger combinations were competitive and **54** led outright at least once. The encounters deliberately test specialist setups. Check how often these arise on real rides.

| Trigger | Widest coverage | Competitive cases | No competitive case | Competitive without an outright lead |
|---|---|---|---|---|
| Start | Flamethrower | 11 / 48 | — | — |
| During | Flamethrower | 19 / 48 | — | — |
| Complete | Halo Blades, Gravity Well | 10 / 48 | — | — |

No attack was outperformed by the same alternative across an entire trigger. This check allows ties but requires the alternative to win at least once.

## Encounters

Time starts at input. HP counts health removed, capped at remaining health. Scores subtract the empty socket, including its follow-up when applicable.

| Case | Seconds | Goal | Setup |
|---|---|---|---|
| Snap | 0.30 | HP | One enemy at 210 px, short opening |
| Duel | 4.00 | HP | Same enemy, time for delayed damage |
| Reach | 0.80 | HP | One distant flyer at 390 px |
| Sprint | 0.70 | HP | Ride at 380 px/s toward one enemy |
| Pursuit | 2.20 | HP | Chase at 260 px/s with room for a long hold |
| Overtake | 2.20 | HP | Same chase at 380 px/s, passing the target |
| Dodge | 0.80 | HP | A retreating enemy reverses course just after input |
| Charge | 1.00 | HP | One enemy charges through the stationary rider |
| Line | 0.80 | HP | Four in line, last one distant |
| Fan | 0.70 | HP | Three flyers spread above and below the aim line |
| Bend | 0.67 | HP | Shallow bend, two flyers share a firing cone |
| Arc | 0.67 | HP | Three flyers curving behind the rider |
| Crowd | 1.00 | HP | Four enemies clustered at range |
| Swarm | 0.60 | Kills | Clear three 6 HP flyers before they scatter |
| Pack | 1.50 | Kills | Clear four 6 HP runners passing below |
| Host | 3.00 | HP | One 12 HP host with three 90 HP neighbors |
| Focus | 0.80 | Priority HP | Damage a 40/200 HP enemy past a healthy decoy |
| Cone | 0.70 | HP | Several enemies close in front |
| Ring | 0.80 | HP | Surrounded at full hull |
| Risk | 0.80 | HP | Same ring at half hull |
| Frost | 0.80 | HP | Same ring with 2 s of chill already applied |
| Wide | 0.80 | HP | Surrounded at full hull, enemies 87 px out |
| Flyby | 1.00 | HP | Ride into the same charge at 230 px/s |
| Clash | 1.00 | HP | Same fast contact at half hull |
| Brake | 1.20 | Pixels held back | Hold back three advancing enemies, including stagger and knockback |
| Set | 1.17 | HP | Group enemies for a fixed 30 px follow-up blast |
| Combo | 1.17 | HP | One enemy at 195 px with a guaranteed follow-up |
| Far | 1.17 | HP | Same follow-up with the enemy at 320 px |
| Below | 3.00 | HP | One stationary ground target under the board |
| Cross | 2.20 | HP | A runner crosses below after the rider fires |
| Pass | 3.00 | HP | Ride over three ground targets |
| Inbound | 1.50 | Kills | Fire early and ride into the 6 HP flock from outside normal range |
| Flash | 0.30 | HP | Crowd with only 300 ms to hit the cluster |
| Surprise | 0.30 | HP | Ring with only 300 ms to respond |
| Convoy | 0.80 | HP | Crowd flying toward the rider at 180 px/s |
| Reversal | 0.80 | HP | Same convoy turns away four frames after input |
| Open | 1.00 | HP | Four flyers in open air, one above the group |
| Cover | 1.00 | HP | Same formation with a wall screening the two lower rear flyers |
| Runners | 1.33 | HP | Three 18 HP runners crossing the deck at 120 px/s |
| Patrol | 1.33 | HP | Same path with 40 HP ground enemies |
| Fragile | 3.00 | HP | Host at the 18 HP runner breakpoint |
| Sturdy | 3.00 | HP | Same host at the 20 HP flyer breakpoint |
| File | 0.80 | HP | Line with four 20 HP flyers |
| Zigzag | 0.80 | HP | Same file with middle flyers 32 px off the line |
| Finish | 0.80 | Priority HP | Get past a healthy decoy to a 59/200 HP target |
| Threshold | 0.80 | Priority HP | Same target at exactly 30% HP |
| Tag | 1.17 | HP | Slow retreat, still inside the follow-up blast |
| Escape | 1.17 | HP | Retreat at 36 px/s, outside the blast unless slowed |

## Scores

Mean score across positions, in the units above. **Bold** reached the competitive threshold at every position, *italics* at some positions. A dot means zero at every position. Compare attacks within one column and trigger.

### Start

| Attack | Snap | Duel | Reach | Sprint | Pursuit | Overtake | Dodge | Charge |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 14 | 18 | · | 14.7 | 14.3 | 15.7 | 17 | **25.7** |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | **22** | 22 | · | 22 | 22 | 22 | · | 22 |
| Acid Spit | 10 | **37** | · | 16 | **28** | 28 | 16 | 16 |
| Spore Bloom | 18 | 18 | · | 18 | 18 | 18 | 18 | 18 |
| Caustic Wake | · | · | · | · | · | · | · | · |
| Ice Lance | **25** | 25 | · | 25 | **25** | 25 | **25** | **25** |
| Frost Nova | · | · | · | · | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 15 | 15 | · | 15 | 15 | 15 | 15 | 15 |
| Velocity Cannon | 10 | 10 | · | **34** | **27** | **34** | 10 | 10 |
| Static Discharge | · | · | · | · | · | 28 | · | **28** |
| Prism Beam | 18 | 18 | **18** | 18 | 18 | 18 | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 21 | 21 | · | 21 | 21 | 21 | 21 | 21 |
| Executioner | 18 | 18 | · | 18 | 18 | 18 | 18 | 18 |
| Gravity Well | 10 | 25 | · | 20 | 10 | 10 | 15 | 15 |
| Void Rupture | · | · | · | · | · | · | · | · |

| Attack | Line | Fan | Bend | Arc | Crowd | Swarm | Pack | Host |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | **64.7** | 22.3 | 25.3 | 26 | 65.7 | **3** | **4** | 35 |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | 22 | 22 | 22 | 22 | **88** | **3** | 3 | 12 |
| Acid Spit | 16 | 16 | 13 | 13 | 16 | 1 | 1 | 12 |
| Spore Bloom | 18 | 18 | 18 | 18 | 18 | 1 | **4** | **66** |
| Caustic Wake | · | · | · | · | · | · | **4** | · |
| Ice Lance | 45 | 25 | 25 | 25 | 25 | 2 | 1 | 12 |
| Frost Nova | 20 | · | · | 6.7 | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 | 26 | 34 | **34** | 34 | **3** | 3 | 31 |
| Velocity Cannon | 10 | 10 | 10 | 10 | 10 | 1 | 1 | 10 |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | **72** | 18 | 18 | 18 | 36 | 2 | 1 | 12 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | **63** | **63** | **42** | 21 | 63 | **3** | 3 | 54 |
| Executioner | 18 | 18 | 18 | 18 | 18 | 1 | 1 | 12 |
| Gravity Well | 40 | 20 | 20 | 20 | **100** | **3** | **4** | 12 |
| Void Rupture | · | · | · | · | · | · | · | · |

| Attack | Focus | Cone | Ring | Risk | Frost | Wide | Flyby | Clash |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | · | **77.3** | 26 | 26 | 26 | 26 | **25.7** | **25.7** |
| Blast Furnace | · | 14.7 | **99** | **99** | 99 | 14.7 | · | · |
| Cinder Mortar | · | *66* | 66 | 66 | 66 | 22 | 22 | 22 |
| Acid Spit | · | 16 | 16 | 16 | 16 | 16 | 16 | 16 |
| Spore Bloom | · | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Caustic Wake | · | · | 5 | 5 | 5 | · | 15 | 15 |
| Ice Lance | · | 25 | 25 | 25 | 25 | 25 | **25** | **25** |
| Frost Nova | · | 26.7 | 60 | 60 | 60 | **60** | · | · |
| Shatter | · | · | · | · | **162** | · | · | · |
| Chain Lightning | · | 34 | 34 | 34 | 34 | 15 | 15 | 15 |
| Velocity Cannon | · | 10 | 10 | 10 | 10 | 10 | **25** | **25** |
| Static Discharge | · | · | 60 | 60 | 60 | · | **28** | **28** |
| Prism Beam | · | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 21 | 63 | 21 | 21 | 21 | 21 | 21 | 21 |
| Executioner | **40** | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Gravity Well | · | 60 | 60 | 60 | 60 | 20 | 15 | 15 |
| Void Rupture | · | 13.3 | 60 | **108** | 60 | 13.3 | · | · |

| Attack | Brake | Set | Combo | Far | Below | Cross | Pass | Inbound |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 37.7 | 26 | 20 | 13 | 26 | 20 | 25 | · |
| Blast Furnace | 8.8 | 36.7 | · | · | · | · | · | · |
| Cinder Mortar | 24 | 66 | 22 | 22 | 22 | 22 | 22 | · |
| Acid Spit | 20.9 | 19 | 19 | 19 | 34 | **28** | 34 | · |
| Spore Bloom | 13.1 | 18 | 18 | 18 | 18 | 18 | 18 | · |
| Caustic Wake | · | · | · | · | **55** | 12 | **99.3** | · |
| Ice Lance | 13.2 | 25 | 25 | 25 | 25 | **25** | 25 | · |
| Frost Nova | **51.6** | 60 | · | · | · | · | · | · |
| Shatter | 6.3 | · | · | · | · | · | · | · |
| Chain Lightning | 29 | 26 | 15 | 15 | 15 | 15 | 34 | · |
| Velocity Cannon | 12.9 | 10 | 10 | 10 | 10 | 10 | 25 | · |
| Static Discharge | 24.7 | · | · | · | · | · | · | **3** |
| Prism Beam | 13.1 | 18 | 18 | 18 | 18 | 18 | 18 | 1 |
| Judgment Mark | · | 35 | **35** | **35** | · | · | · | · |
| Halo Blades | 38.7 | 21 | 21 | 21 | 12 | 12 | 24 | · |
| Executioner | 13.1 | 18 | 18 | 18 | 18 | 18 | 18 | · |
| Gravity Well | **60** | **115** | 25 | 25 | 25 | 15 | 50 | · |
| Void Rupture | 8.7 | 33.3 | · | · | · | · | · | · |

| Attack | Flash | Surprise | Convoy | Reversal | Open | Cover | Runners | Patrol |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 51 | 20 | 69.7 | **63.3** | **69.3** | 26 | **47** | 50.7 |
| Blast Furnace | · | **99** | · | · | · | · | · | · |
| Cinder Mortar | **88** | 66 | **88** | · | 22 | 22 | 36 | 44 |
| Acid Spit | 10 | 10 | 16 | 16 | 16 | 16 | 18 | 19 |
| Spore Bloom | 18 | 18 | 18 | 18 | 18 | 18 | 36 | 18 |
| Caustic Wake | · | 5 | · | · | · | · | 13.3 | 13.3 |
| Ice Lance | 25 | 25 | 25 | 25 | 35 | 25 | 18 | 25 |
| Frost Nova | · | 60 | · | · | 13.3 | 13.3 | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 | 34 | 34 | 34 | 34 | 15 | 34 | 34 |
| Velocity Cannon | 10 | 10 | 10 | 10 | 10 | 10 | 10 | 10 |
| Static Discharge | · | 60 | · | · | · | · | · | · |
| Prism Beam | 36 | 18 | 36 | 36 | 36 | 18 | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 63 | 21 | 63 | **63** | **63** | 42 | 36 | 36 |
| Executioner | 18 | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Gravity Well | 40 | 30 | 60 | 40 | 50 | **50** | **54** | **65** |
| Void Rupture | · | 60 | · | · | · | · | · | · |

| Attack | Fragile | Sturdy | File | Zigzag | Finish | Threshold | Tag | Escape |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 38.3 | 40.3 | 54.7 | **51.3** | · | · | 19 | 19 |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | 18 | 20 | 20 | 20 | · | · | 22 | **22** |
| Acid Spit | 18 | 20 | 16 | 16 | · | · | 19 | 19 |
| Spore Bloom | **72** | 18 | 18 | 18 | · | · | 18 | 18 |
| Caustic Wake | · | · | · | · | · | · | · | · |
| Ice Lance | 18 | 20 | 40 | 20 | · | · | 25 | **25** |
| Frost Nova | · | · | 20 | 20 | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 | 34 | 34 | 26 | · | · | 15 | 15 |
| Velocity Cannon | 10 | 10 | 10 | 10 | · | · | 10 | 10 |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | 18 | 18 | **72** | 36 | · | · | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | **35** | · |
| Halo Blades | 60 | **62** | 60 | **60** | 21 | **21** | 21 | 21 |
| Executioner | 18 | 18 | 18 | 18 | **45** | **18** | 18 | 18 |
| Gravity Well | 18 | 20 | 40 | 20 | · | · | 25 | **25** |
| Void Rupture | · | · | · | · | · | · | · | · |

### During

| Attack | Snap | Duel | Reach | Sprint | Pursuit | Overtake | Dodge | Charge |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 7.7 | 18 | · | **21.3** | *81* | 94 | **22** | 26 |
| Blast Furnace | · | · | · | · | · | 45.3 | · | · |
| Cinder Mortar | · | 18 | · | 18 | **85** | 85 | 18 | 18 |
| Acid Spit | 8 | **29** | · | 10 | 60 | 60 | 12 | 12 |
| Spore Bloom | 14 | 14 | · | 14 | 68 | 68 | 14 | 14 |
| Caustic Wake | · | · | · | · | · | 20 | · | 9.3 |
| Ice Lance | **20** | 20 | · | **20** | **95** | 95 | **20** | 20 |
| Frost Nova | · | · | · | · | · | 28 | · | 10.7 |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 12 | 12 | · | 12 | 57 | 57 | 12 | 12 |
| Velocity Cannon | · | · | · | 18 | **90** | **152** | · | · |
| Static Discharge | · | · | · | · | · | 56 | · | **38.7** |
| Prism Beam | 9 | 22 | **22** | **22** | **81** | 81 | **22** | 22 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | · | · | · | · | · | 36 | · | 13.3 |
| Executioner | 14 | 14 | · | 14 | 68 | 68 | 14 | 14 |
| Gravity Well | · | · | · | 7 | · | 46.7 | · | 24 |
| Void Rupture | · | · | · | · | · | 48 | · | *33* |

| Attack | Line | Fan | Bend | Arc | Crowd | Swarm | Pack | Host |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 65.7 | **23** | **26** | **26** | **67.3** | **3** | **4** | 33.3 |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | 18 | 18 | 18 | 18 | **72** | **3** | 3 | 12 |
| Acid Spit | 12 | 10 | 10 | 10 | 12 | 1 | 1 | 12 |
| Spore Bloom | 14 | 14 | 14 | 14 | 14 | 1 | **4** | **54** |
| Caustic Wake | · | · | · | · | · | · | **4** | · |
| Ice Lance | 36 | *20* | 20 | 20 | 20 | 2 | 1 | 12 |
| Frost Nova | 16 | · | · | 5.3 | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 27 | **21** | **27** | **27** | 27 | **3** | 3 | 27 |
| Velocity Cannon | · | · | · | · | · | · | · | · |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | **88** | **22** | 22 | 22 | 44 | **3** | 2 | 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | · | · | · | · | · | · | · | · |
| Executioner | 14 | 14 | 14 | 14 | 14 | 1 | 1 | 12 |
| Gravity Well | 24 | · | · | **24** | · | 0.3 | · | 4 |
| Void Rupture | · | · | · | · | · | · | · | · |

| Attack | Focus | Cone | Ring | Risk | Frost | Wide | Flyby | Clash |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | · | **78** | 26 | 26 | 26 | 26 | *26* | 26 |
| Blast Furnace | · | 11.3 | **78** | **78** | 78 | 11.3 | 11.3 | 11.3 |
| Cinder Mortar | · | 54 | 54 | 54 | 54 | 18 | 18 | 18 |
| Acid Spit | · | 10 | 12 | 12 | 12 | 12 | 12 | 12 |
| Spore Bloom | · | 14 | 14 | 14 | 14 | 14 | 14 | 14 |
| Caustic Wake | · | · | 3.3 | 3.3 | 3.3 | · | 11 | 11 |
| Ice Lance | · | 20 | 20 | 20 | 20 | 20 | 20 | 20 |
| Frost Nova | · | 21.3 | 48 | 48 | 48 | **48** | 16 | 16 |
| Shatter | · | · | · | · | **129** | · | · | · |
| Chain Lightning | · | 27 | 27 | 27 | 27 | 12 | 12 | 12 |
| Velocity Cannon | · | · | · | · | · | · | 17 | 17 |
| Static Discharge | · | · | 37.3 | 37.3 | 37.3 | · | **30.7** | 30.7 |
| Prism Beam | · | 22 | 22 | 22 | 22 | 22 | 22 | 22 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | · | · | **87** | **87** | 87 | · | 8.7 | 8.7 |
| Executioner | **36** | 14 | 14 | 14 | 14 | 14 | 14 | 14 |
| Gravity Well | · | *56* | 56 | 56 | 56 | 24 | 10 | 10 |
| Void Rupture | · | · | 32 | *53.3* | 32 | · | *26.3* | **44** |

| Attack | Brake | Set | Combo | Far | Below | Cross | Pass | Inbound |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 39.3 | 26 | 20 | 13 | 26 | **23.7** | 25.7 | **3** |
| Blast Furnace | 17 | 28.3 | · | · | · | · | · | · |
| Cinder Mortar | 24 | 54 | 18 | 18 | 18 | 18 | 18 | *1* |
| Acid Spit | 20.9 | 15 | 15 | 15 | 27 | **22** | 27 | 0.3 |
| Spore Bloom | 13 | 14 | 14 | 14 | 14 | 14 | 14 | *1* |
| Caustic Wake | · | · | · | · | **44** | 13 | **105.7** | · |
| Ice Lance | 13.1 | 20 | 20 | 20 | 20 | *20* | 20 | 0.3 |
| Frost Nova | **48.9** | 48 | · | · | · | · | · | · |
| Shatter | 11.6 | · | · | · | · | · | · | · |
| Chain Lightning | 28.9 | 21 | 12 | 12 | 12 | 12 | 27 | *1* |
| Velocity Cannon | · | · | · | · | · | · | 17 | 1 |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | 39.3 | 22 | 22 | 22 | 22 | **22** | 21 | **3** |
| Judgment Mark | · | 28 | **28** | **28** | · | · | · | · |
| Halo Blades | 4.1 | · | · | · | · | · | · | · |
| Executioner | 13 | 14 | 14 | 14 | 14 | 14 | 14 | 0.3 |
| Gravity Well | 22.8 | **112** | · | · | · | · | · | · |
| Void Rupture | · | · | · | · | · | · | · | · |

| Attack | Flash | Surprise | Convoy | Reversal | Open | Cover | Runners | Patrol |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | **28.7** | 11 | *66.7* | 57.3 | **71.3** | **26** | **41.7** | **50.3** |
| Blast Furnace | · | **78** | · | · | · | · | · | · |
| Cinder Mortar | · | · | **72** | **72** | 18 | 18 | *36* | 36 |
| Acid Spit | 8 | 8 | 12 | 12 | 12 | 12 | 15 | 15 |
| Spore Bloom | 14 | 14 | 14 | 14 | 14 | 14 | 14 | 14 |
| Caustic Wake | · | 3.3 | · | · | · | · | 16 | 19 |
| Ice Lance | 20 | 20 | 20 | 20 | 28 | 20 | 18 | 20 |
| Frost Nova | · | 48 | · | · | 10.7 | 10.7 | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | **27** | 27 | 27 | 27 | 27 | 12 | 27 | 27 |
| Velocity Cannon | · | · | · | · | · | · | · | · |
| Static Discharge | · | 37.3 | · | · | · | · | · | · |
| Prism Beam | 18 | 9 | 44 | 44 | 44 | 22 | 18 | 22 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | · | 36 | · | · | · | · | · | · |
| Executioner | 14 | 14 | 14 | 14 | 14 | 14 | 14 | 14 |
| Gravity Well | · | 23.3 | 9 | · | 24 | **24** | · | · |
| Void Rupture | · | 32 | · | · | · | · | · | · |

| Attack | Fragile | Sturdy | File | Zigzag | Finish | Threshold | Tag | Escape |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | **39.3** | **38** | 55 | **55** | · | · | 19 | *19* |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | 18 | 18 | 18 | 18 | · | · | 18 | 18 |
| Acid Spit | 18 | 20 | 12 | 12 | · | · | 15 | 15 |
| Spore Bloom | 14 | 14 | 14 | 14 | · | · | 14 | 14 |
| Caustic Wake | · | · | · | · | · | · | · | · |
| Ice Lance | 18 | 20 | 36 | 20 | · | · | 20 | **20** |
| Frost Nova | · | · | 16 | 16 | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 27 | 27 | 27 | 21 | · | · | 12 | 12 |
| Velocity Cannon | · | · | · | · | · | · | · | · |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | 18 | 20 | **80** | 40 | · | · | 22 | **22** |
| Judgment Mark | · | · | · | · | · | · | **28** | · |
| Halo Blades | · | · | · | · | · | · | · | · |
| Executioner | 14 | 14 | 14 | 14 | **36** | **14** | 14 | 14 |
| Gravity Well | 6 | 6.7 | 20 | 20 | · | · | · | · |
| Void Rupture | · | · | · | · | · | · | · | · |

### Complete

| Attack | Snap | Duel | Reach | Sprint | Pursuit | Overtake | Dodge | Charge |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 10.3 | 18 | · | 20 | 16 | 20 | *21* | **26** |
| Blast Furnace | · | · | · | · | · | · | · | 14.7 |
| Cinder Mortar | · | 22 | · | 22 | 22 | 22 | **22** | 22 |
| Acid Spit | 10 | **37** | · | 13 | **25** | 25 | 13 | 16 |
| Spore Bloom | 18 | 18 | · | 18 | 18 | 18 | 18 | 18 |
| Caustic Wake | · | · | · | · | · | · | · | 10 |
| Ice Lance | **25** | 25 | · | 25 | **25** | 25 | **25** | **25** |
| Frost Nova | · | · | · | · | · | · | · | 20 |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 15 | 15 | · | 15 | 15 | 15 | 15 | 15 |
| Velocity Cannon | 10 | 10 | · | **34** | **27** | **34** | 10 | 10 |
| Static Discharge | · | · | · | · | · | 28 | · | **28** |
| Prism Beam | 18 | 18 | **18** | 18 | 18 | 18 | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 21 | 21 | · | 21 | 21 | 21 | 21 | 21 |
| Executioner | 18 | 18 | · | 18 | 18 | 18 | 18 | 18 |
| Gravity Well | 5 | 25 | · | 15 | 10 | 10 | 10 | 10 |
| Void Rupture | · | · | · | · | · | · | · | 13.3 |

| Attack | Line | Fan | Bend | Arc | Crowd | Swarm | Pack | Host |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | **64.7** | 22.3 | 25.3 | 26 | 65.7 | **3** | **4** | 35 |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | 22 | 22 | 22 | 22 | **88** | **3** | 3 | 12 |
| Acid Spit | 13 | 13 | 13 | 13 | 16 | 1 | 1 | 12 |
| Spore Bloom | 18 | 18 | 18 | 18 | 18 | 1 | **4** | **66** |
| Caustic Wake | · | · | · | · | · | · | **4** | · |
| Ice Lance | 45 | 25 | 25 | 25 | 25 | 2 | 1 | 12 |
| Frost Nova | 20 | · | · | 6.7 | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 | 26 | 34 | **34** | 34 | **3** | 3 | 31 |
| Velocity Cannon | 10 | 10 | 10 | 10 | 10 | 1 | 1 | 10 |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | **72** | 18 | 18 | 18 | 36 | 2 | 1 | 12 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | **63** | **63** | **42** | 21 | 63 | **3** | 3 | 54 |
| Executioner | 18 | 18 | 18 | 18 | 18 | 1 | 1 | 12 |
| Gravity Well | 30 | 15 | 10 | 10 | **80** | **3** | **4** | 12 |
| Void Rupture | · | · | · | · | · | · | · | · |

| Attack | Focus | Cone | Ring | Risk | Frost | Wide | Flyby | Clash |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | · | **77.3** | 26 | 26 | 26 | 26 | 25.7 | 25.7 |
| Blast Furnace | · | 14.7 | **99** | **99** | 99 | 14.7 | **33** | **33** |
| Cinder Mortar | · | *66* | 66 | 66 | 66 | 22 | 22 | 22 |
| Acid Spit | · | 13 | 13 | 13 | 13 | 13 | 16 | 16 |
| Spore Bloom | · | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Caustic Wake | · | · | 5 | 5 | 5 | · | 10 | 10 |
| Ice Lance | · | 25 | 25 | 25 | 25 | 25 | 25 | 25 |
| Frost Nova | · | 26.7 | 60 | 60 | 60 | **60** | 20 | 20 |
| Shatter | · | · | · | · | **162** | · | · | · |
| Chain Lightning | · | 34 | 34 | 34 | 34 | 15 | 15 | 15 |
| Velocity Cannon | · | 10 | 10 | 10 | 10 | 10 | 25 | 25 |
| Static Discharge | · | · | 60 | 60 | 60 | · | 28 | 28 |
| Prism Beam | · | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 21 | 63 | 21 | 21 | 21 | 21 | 21 | 21 |
| Executioner | **40** | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Gravity Well | · | 45 | 45 | 45 | 45 | 15 | 10 | 10 |
| Void Rupture | · | 13.3 | 60 | **108** | 60 | 13.3 | 20 | **36** |

| Attack | Brake | Set | Combo | Far | Below | Cross | Pass | Inbound |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 37.1 | 26 | 20 | 13 | 26 | **22.7** | 25.7 | 2 |
| Blast Furnace | 29.7 | 36.7 | · | · | · | · | · | · |
| Cinder Mortar | 24 | 66 | 22 | 22 | 22 | **22** | 22 | **3** |
| Acid Spit | 18.8 | 16 | 16 | 16 | 34 | **25** | 34 | 1 |
| Spore Bloom | 13 | 18 | 18 | 18 | 18 | 18 | 18 | **3** |
| Caustic Wake | · | · | · | · | **55** | 12 | **99.3** | · |
| Ice Lance | 13.1 | 25 | 25 | 25 | 25 | **25** | 25 | 1 |
| Frost Nova | 45.7 | 60 | · | · | · | · | · | · |
| Shatter | 17.7 | · | · | · | · | · | · | · |
| Chain Lightning | 28.9 | 26 | 15 | 15 | 15 | 15 | 31.3 | **3** |
| Velocity Cannon | 12.8 | 10 | 10 | 10 | 10 | 10 | 25 | 1 |
| Static Discharge | 24.7 | · | · | · | · | · | · | **3** |
| Prism Beam | 13 | 18 | 18 | 18 | 18 | 18 | 18 | 2 |
| Judgment Mark | · | 35 | **35** | **35** | · | · | · | · |
| Halo Blades | 38.1 | 21 | 21 | 21 | 12 | 12 | 28 | 2 |
| Executioner | 13 | 18 | 18 | 18 | 18 | 18 | 18 | 1 |
| Gravity Well | **57** | **115** | 25 | 25 | 25 | 15 | 50 | **3** |
| Void Rupture | 29.6 | 33.3 | · | · | · | · | · | · |

| Attack | Flash | Surprise | Convoy | Reversal | Open | Cover | Runners | Patrol |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 37 | 15 | 69.3 | 55.7 | **69.3** | 26 | 40 | 46.7 |
| Blast Furnace | · | **99** | · | · | · | · | · | · |
| Cinder Mortar | · | · | **88** | **88** | 22 | 22 | 36 | 44 |
| Acid Spit | 10 | 10 | 13 | 13 | 16 | 16 | 18 | 19 |
| Spore Bloom | 18 | 18 | 18 | 18 | 18 | 18 | 36 | 18 |
| Caustic Wake | · | 5 | · | · | · | · | 15.3 | 18.3 |
| Ice Lance | 25 | 25 | 25 | 25 | 35 | 25 | 18 | 25 |
| Frost Nova | · | 60 | · | · | 13.3 | 13.3 | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 | 34 | 34 | 34 | 34 | 15 | 34 | 34 |
| Velocity Cannon | 10 | 10 | 10 | 10 | 10 | 10 | 10 | 10 |
| Static Discharge | · | 60 | · | · | · | · | · | · |
| Prism Beam | 36 | 18 | 36 | 36 | 36 | 18 | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | **63** | 21 | 63 | 63 | **63** | **42** | 36 | 36 |
| Executioner | 18 | 18 | 18 | 18 | 18 | 18 | 18 | 18 |
| Gravity Well | 20 | 15 | 50 | 25 | 40 | **40** | **51** | **60** |
| Void Rupture | · | 60 | · | · | · | · | · | · |

| Attack | Fragile | Sturdy | File | Zigzag | Finish | Threshold | Tag | Escape |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 38.3 | 40.3 | 54.7 | **51.3** | · | · | 19 | 18 |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | 18 | 20 | 20 | 20 | · | · | 22 | **22** |
| Acid Spit | 18 | 20 | 13 | 13 | · | · | 16 | 16 |
| Spore Bloom | **72** | 18 | 18 | 18 | · | · | 18 | 18 |
| Caustic Wake | · | · | · | · | · | · | · | · |
| Ice Lance | 18 | 20 | 40 | 20 | · | · | 25 | **25** |
| Frost Nova | · | · | 20 | 20 | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 | 34 | 34 | 26 | · | · | 15 | 15 |
| Velocity Cannon | 10 | 10 | 10 | 10 | · | · | 10 | 10 |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | 18 | 18 | **72** | 36 | · | · | 18 | 18 |
| Judgment Mark | · | · | · | · | · | · | **35** | · |
| Halo Blades | 60 | **62** | 60 | **60** | 21 | **21** | 21 | 21 |
| Executioner | 18 | 18 | 18 | 18 | **45** | **18** | 18 | 18 |
| Gravity Well | 18 | 20 | 30 | 15 | · | · | 25 | **25** |
| Void Rupture | · | · | · | · | · | · | · | · |
