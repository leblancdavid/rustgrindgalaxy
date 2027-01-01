# How positioning affects offensive abilities

> Historical results from before taps required a full grip. The rider now travels farther before Complete. See [current timing and rerun instructions](SIMULATION.md#situational-benchmark).

18 attacks × 3 triggers × 5 target setups × 21 takeoff distances × 4 approaches = **22,680 comparisons** plus 1,260 empty grabs. All use a 100-output Nose grab and land successfully.

Choosing the approach and takeoff distance changed the highest-damage attack in **11 of 15** setup and trigger pairs with ±30 px of takeoff error, and **7 of 15** with ±60 px. The comparison is against a full jump with an early grab across all distances. A tie retaining any previous leader counts as unchanged.

[What lining up earns](#what-lining-up-earns) · [Leaders by setup](#leaders-by-setup)

[Method](SIMULATION.md#positioning-difficulty) · [Timing and interruptions](OFFENSE_EXECUTION.md) · [Controlled encounters](OFFENSE_BALANCE.md) · [Start](#start) · [During](#during) · [Complete](#complete)

## How often the effect connects

Each trigger has **105** starting situations. The first number counts how many connect on a full jump with no steering and an early grab. The arrow shows the total reachable if the rider can choose any tested approach for each situation. A single number means no additional reach.

A connection means at least one target lost HP or received chill or Judgment. The last three columns count unsteered early grabs dealing at least 85% of the attack’s own best damage for that setup and trigger across all approaches. An easy first hit can still be hard to maximize. Setup-only attacks earn connections but no damage credit.

| Attack | Start | During | Complete | Strong Start | Strong During | Strong Complete |
|---|---|---|---|---|---|---|
| Flamethrower | 105 | 105 | 105 | 66 | 74 | 70 |
| Blast Furnace | 31 → 45 | 50 → 67 | 32 → 59 | 11 | 2 | 10 |
| Cinder Mortar | 105 | 105 | 105 | 105 | 105 | 105 |
| Acid Spit | 105 | 105 | 105 | 105 | 93 | 105 |
| Spore Bloom | 105 | 105 | 105 | 105 | 105 | 105 |
| Caustic Wake | 45 → 56 | 58 → 71 | 47 → 62 | 13 | 19 | 30 |
| Ice Lance | 105 | 105 | 105 | 95 | 99 | 88 |
| Frost Nova | 41 → 54 | 62 → 72 | 40 → 68 | 38 | 40 | 36 |
| Shatter | 31 → 45 | 40 → 52 | 32 → 59 | — | — | — |
| Chain Lightning | 105 | 105 | 105 | 105 | 105 | 105 |
| Velocity Cannon | 105 | 105 | 105 | 105 | 105 | 105 |
| Static Discharge | 46 → 85 | 24 → 48 | 36 → 66 | 46 | 4 | 36 |
| Prism Beam | 105 | 105 | 105 | 84 | 85 | 84 |
| Judgment Mark | 105 | 105 | 105 | — | — | — |
| Halo Blades | 105 | 29 → 54 | 105 | 100 | 2 | 99 |
| Executioner | 105 | 105 | 105 | 105 | 105 | 105 |
| Gravity Well | 105 | 56 → 78 | 105 | 105 | 11 | 105 |
| Void Rupture | 31 → 45 | 24 → 48 | 32 → 59 | 27 | 4 | 25 |

## Approaches

The rider takes off moving right at 225 px/s. Wait delays the press. Brake holds left for 15 frames after takeoff and right for 15 frames before landing. The short hop trades airtime for proximity to the deck. Durations are in 60 Hz frames. Start and Complete use a three-frame tap.

| Approach | Charge | Press | During hold | Touchdown | Travel (px) |
|---|---|---|---|---|---|
| Coast | 32 | 5 | 38 | 63 | 242 |
| Wait | 32 | 15 | 38 | 63 | 241 |
| Brake | 32 | 5 | 38 | 63 | 181 |
| Short hop | 12 | 5 | 16 | 33 | 126 |

| Setup | Target at takeoff |
|---|---|
| Ground | Stationary ground target |
| Runner | Ground target running toward the rider at 105 px/s |
| Low | Flyer 72 px above the deck |
| High | Flyer 128 px above the deck |
| Group | Three close flyers around the low flight path |

Distances measure how far ahead the target or group center is at takeoff. The same rider jumps past fresh 200 HP targets. No follow-up, prior chill or incoming hit is supplied. These samples have equal weight; actual encounter frequencies are unknown.

## What lining up earns

**Coast** averages all starting distances without steering. **Planned** takes the best mean over five neighboring launch positions using one fixed approach. This leaves room for a 30 px error either way. The tracking reference is the higher planned score of Flamethrower and Chain Lightning. Each attack gets the same choice of approaches.

The table shows **extra HP removed over the better tracking attack** at four levels of takeoff precision. Each column chooses a fresh plan for every attack, including both references. Exact uses the best single attempt. The other columns average 3, 5 or 9 neighboring distances, including misses. A positive value that turns negative shows where accuracy changes the choice.

Rows require at least one miss on Coast and a damage advantage in at least one column. Control, preparation and follow-up effects still matter for attacks outside this table.

| Attack | Trigger | Setup | Exact | ±15 px | ±30 px | ±60 px |
|---|---|---|---|---|---|---|
| Blast Furnace | Start | Ground | **+7** | **+7** | **+7** | -2.8 |
| Blast Furnace | Start | Runner | **+7** | **+7** | **+7** | -0.3 |
| Blast Furnace | Start | Low | **+7** | **+7** | **+4.8** | -0.3 |
| Blast Furnace | Start | High | **+7** | **+7** | **+2.6** | -0.3 |
| Blast Furnace | Start | Group | **+29** | **+22.7** | **+21.2** | **+11.3** |
| Blast Furnace | Complete | Ground | **+7** | **+7** | **+7** | **+2.1** |
| Blast Furnace | Complete | Runner | **+7** | **+7** | **+4.8** | **+1** |
| Blast Furnace | Complete | Low | **+7** | **+3.3** | **+0.4** | -1.6 |
| Blast Furnace | Complete | High | **+7** | **+7** | **+7** | **+3.3** |
| Blast Furnace | Complete | Group | **+4** | **+9.7** | **+10.6** | -3.2 |
| Caustic Wake | Start | Ground | **+44** | **+34** | **+31.2** | **+24.6** |
| Caustic Wake | Start | Runner | **+13** | **+11.7** | **+9.8** | **+6.8** |
| Caustic Wake | During | Ground | **+33** | **+24.3** | **+21.6** | **+16.7** |
| Caustic Wake | During | Runner | **+10** | **+9.3** | **+7.8** | **+5** |
| Caustic Wake | Complete | Ground | **+29** | **+27.7** | **+26.6** | **+24.1** |
| Caustic Wake | Complete | Runner | **+13** | **+10.3** | **+9** | **+6.1** |
| Static Discharge | Start | Ground | **+2** | **+2** | **+2** | **+2** |
| Static Discharge | Start | Runner | **+2** | **+2** | **+2** | **+2** |
| Static Discharge | Start | Low | **+2** | **+2** | **+2** | -4.2 |
| Static Discharge | Start | High | **+2** | **+2** | **+2** | **+2** |
| Static Discharge | During | Ground | **+5** | **+3** | **+2.6** | -10.1 |
| Static Discharge | During | Runner | **+4** | **+3** | **+2.6** | -7 |
| Static Discharge | During | Low | **+16** | **+14.7** | **+14** | -3.8 |
| Static Discharge | During | High | **+15** | **+13** | **+11** | **+8** |
| Static Discharge | During | Group | **+45** | **+22.3** | **+17.8** | **+2.8** |
| Static Discharge | Complete | Ground | **+2** | **+2** | **+2** | **+2** |
| Static Discharge | Complete | Runner | **+2** | **+2** | **+2** | **+2.1** |
| Static Discharge | Complete | Low | **+2** | **+2** | **+2** | -10.4 |
| Static Discharge | Complete | High | **+2** | **+2** | **+2** | **+2** |
| Void Rupture | During | Low | **+10** | **+8.7** | **+8.4** | -6.9 |
| Void Rupture | During | High | **+9** | **+7.3** | **+5.6** | **+3.1** |
| Void Rupture | During | Group | **+29** | **+9.7** | **+6** | -6.3 |

## Leaders by setup

These scores are HP removed. Planned uses ±30 px of takeoff error.

| Setup | Trigger | Coast leader (HP) | Planned leader (HP) | Tracking reference (HP) |
|---|---|---|---|---|
| Ground | Start | Acid Spit 34 | Caustic Wake 57.2 | Flamethrower 26 |
| Ground | During | Flamethrower 24.2 | Caustic Wake 47.6 | Flamethrower 26 |
| Ground | Complete | Acid Spit 34 | Caustic Wake 52.6 | Flamethrower 26 |
| Runner | Start | Acid Spit 34 | Caustic Wake 35.8 | Flamethrower 26 |
| Runner | During | Flamethrower 24.4 | Caustic Wake 33.8 | Flamethrower 26 |
| Runner | Complete | Acid Spit 34 | Caustic Wake 35 | Flamethrower 26 |
| Low | Start | Acid Spit 34 | Acid Spit 34 | Flamethrower 26 |
| Low | During | Flamethrower 25 | Static Discharge 40 | Flamethrower 26 |
| Low | Complete | Acid Spit 34 | Acid Spit 34 | Flamethrower 26 |
| High | Start | Acid Spit 34 | Acid Spit 34 | Flamethrower 26 |
| High | During | Flamethrower 25.1 | Static Discharge 37 | Flamethrower 26 |
| High | Complete | Acid Spit 34 | Acid Spit 34 | Flamethrower 26 |
| Group | Start | Gravity Well 75 | Blast Furnace 90.2 | Flamethrower 69 |
| Group | During | Cinder Mortar 54 | Static Discharge 84.6 | Flamethrower 66.8 |
| Group | Complete | Gravity Well 75 | Blast Furnace 77 | Flamethrower 66.4 |

## Takeoff distances by attack

The first table for each trigger shows **where Coast connects** in pixels. A gap between ranges means the attack missed there. A dash means no effect. The grid samples every 15 px.

The second shows **Coast → planned damage in HP**, the chosen approach and the distance to aim for. Coast includes misses across all distances. Planned damage averages the full ±30 px band. Ties use the first listed approach, then the shortest distance. **Bold** beats both tracking attacks on planned damage. A dash means no damage.

### Start

| Coast (px) | Ground | Runner | Low | High | Group |
|---|---|---|---|---|---|
| Flamethrower | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Blast Furnace | 0–90 | 0–105 | 0–90 | — | 0–120 |
| Cinder Mortar | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Acid Spit | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Spore Bloom | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Caustic Wake | 0–120 | 15–300 | 45–105 | 75–105 | 30–135 |
| Ice Lance | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Frost Nova | 0–105 | 0–120 | 0–105 | 0–75 | 0–135 |
| Shatter | 0–90 | 0–105 | 0–90 | — | 0–120 |
| Chain Lightning | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Velocity Cannon | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Static Discharge | 195–300 | 300 | 15–75, 165–225 | 45–180 | 0–105, 135–255 |
| Prism Beam | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Judgment Mark | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Halo Blades | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Executioner | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Gravity Well | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Void Rupture | 0–90 | 0–105 | 0–90 | — | 0–120 |

| Coast → planned HP · approach and px | Ground | Runner | Low | High | Group |
|---|---|---|---|---|---|
| Flamethrower | 22.4 → 26 · Coast 90 | 23 → 26 · Short hop 60 | 23 → 26 · Coast 30 | 22.6 → 26 · Coast 30 | 52.6 → 69 · Short hop 165 |
| Blast Furnace | 9.4 → **33** · Short hop 30 | 10 → **33** · Short hop 30 | 9.4 → **30.8** · Coast 30 | 0 → **28.6** · Wait 45 | 24.1 → **90.2** · Wait 60 |
| Cinder Mortar | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 66 → 66 · Coast 30 |
| Acid Spit | 34 → **34** · Coast 30 | 34 → **34** · Coast 30 | 34 → **34** · Coast 30 | 34 → **34** · Coast 30 | 34 → 34 · Coast 30 |
| Spore Bloom | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 |
| Caustic Wake | 21.7 → **57.2** · Brake 45 | 24.9 → **35.8** · Short hop 150 | 3.6 → 15 · Coast 75 | 2.1 → 12 · Wait 105 | 10 → 39 · Wait 90 |
| Ice Lance | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 30.2 → 35 · Coast 210 |
| Frost Nova | 7.6 → 20 · Coast 30 | 8.6 → 20 · Coast 30 | 7.6 → 20 · Coast 30 | 5.7 → 20 · Coast 30 | 23.8 → 60 · Coast 30 |
| Shatter | — | — | — | — | — |
| Chain Lightning | 15 → 15 · Coast 30 | 15 → 15 · Coast 30 | 15 → 15 · Coast 30 | 15 → 15 · Coast 30 | 34 → 34 · Coast 30 |
| Velocity Cannon | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 |
| Static Discharge | 10.7 → **28** · Coast 225 | 1.3 → **28** · Brake 270 | 13.3 → **28** · Coast 45 | 13.3 → **28** · Coast 75 | 48.6 → 60 · Coast 30 |
| Prism Beam | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 32.6 → 39.6 · Short hop 165 |
| Judgment Mark | — | — | — | — | — |
| Halo Blades | 12 → 12 · Coast 30 | 12 → 12 · Coast 30 | 21 → 21 · Coast 30 | 21 → 21 · Coast 30 | 56 → 63 · Coast 105 |
| Executioner | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 |
| Gravity Well | 25 → 25 · Coast 30 | 20 → 20 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 75 → **75** · Coast 30 |
| Void Rupture | 6.7 → 20 · Coast 30 | 7.6 → 20 · Coast 30 | 6.7 → 20 · Coast 30 | 0 → 20 · Wait 30 | 19 → 60 · Coast 30 |

### During

| Coast (px) | Ground | Runner | Low | High | Group |
|---|---|---|---|---|---|
| Flamethrower | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Blast Furnace | 15–90 | 30–105 | 0–165 | 0–180 | 0–180 |
| Cinder Mortar | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Acid Spit | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Spore Bloom | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Caustic Wake | 15–180 | 60–300 | 30–165 | 75–165 | 15–180 |
| Ice Lance | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Frost Nova | 0–120 | 0–135 | 0–180 | 0–210 | 0–210 |
| Shatter | 15–90 | 30–105 | 0–120 | 0–105 | 0–150 |
| Chain Lightning | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Velocity Cannon | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Static Discharge | — | — | 30–75 | 60–180 | 0–90, 135–180 |
| Prism Beam | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Judgment Mark | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Halo Blades | — | — | 15–90 | 45–180 | 0–180 |
| Executioner | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Gravity Well | 75–105 | 90–135 | 30–240 | 45–255 | 0–270 |
| Void Rupture | — | — | 30–75 | 60–180 | 0–90, 135–180 |

| Coast → planned HP · approach and px | Ground | Runner | Low | High | Group |
|---|---|---|---|---|---|
| Flamethrower | 24.2 → 26 · Coast 60 | 24.4 → 26 · Coast 120 | 25 → 26 · Coast 30 | 25.1 → 26 · Coast 30 | 53.1 → 66.8 · Brake 225 |
| Blast Furnace | 2 → 11 · Short hop 45 | 2 → 10.2 · Short hop 60 | 7.3 → 19.4 · Brake 75 | 8.9 → 22.4 · Wait 120 | 23.8 → 57.8 · Brake 60 |
| Cinder Mortar | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 54 → 54 · Coast 30 |
| Acid Spit | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 21 → 25 · Coast 75 |
| Spore Bloom | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 |
| Caustic Wake | 22.3 → **47.6** · Brake 105 | 20.4 → **33.8** · Coast 240 | 5.7 → 13.6 · Coast 135 | 4.3 → 13.6 · Coast 135 | 15 → 37 · Coast 105 |
| Ice Lance | 20 → 20 · Coast 30 | 20 → 20 · Coast 30 | 20 → 20 · Coast 30 | 20 → 20 · Coast 30 | 22.9 → 25.4 · Coast 165 |
| Frost Nova | 3 → 7 · Coast 30 | 3.3 → 7 · Coast 30 | 7.6 → 16 · Coast 75 | 9 → 16 · Coast 45 | 24.6 → 48 · Brake 60 |
| Shatter | — | — | — | — | — |
| Chain Lightning | 12 → 12 · Coast 30 | 12 → 12 · Coast 30 | 12 → 12 · Coast 30 | 12 → 12 · Coast 30 | 26.6 → 27 · Coast 210 |
| Velocity Cannon | 16 → 16 · Coast 30 | 16 → 16 · Coast 30 | 16 → 16 · Coast 30 | 16 → 16 · Coast 30 | 16 → 16 · Coast 30 |
| Static Discharge | 0 → **28.6** · Short hop 60 | 0 → **28.6** · Short hop 90 | 5.3 → **40** · Wait 195 | 14.6 → **37** · Coast 150 | 25.1 → **84.6** · Wait 180 |
| Prism Beam | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 30.2 → 37 · Wait 75 |
| Judgment Mark | — | — | — | — | — |
| Halo Blades | 0 → 6 · Short hop 45 | 0 → 6 · Short hop 60 | 1.7 → 8 · Wait 180 | 6.7 → 19.8 · Brake 90 | 10 → 28.8 · Brake 60 |
| Executioner | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 | 14 → 14 · Coast 30 |
| Gravity Well | 0.7 → 5 · Short hop 60 | 1 → 5 · Short hop 75 | 8 → 22.6 · Brake 120 | 10.3 → 23 · Brake 120 | 26.4 → 60.6 · Brake 120 |
| Void Rupture | 0 → 24.4 · Short hop 60 | 0 → 24.6 · Short hop 90 | 4.6 → **34.4** · Wait 195 | 12.5 → **31.6** · Coast 150 | 21.5 → **72.8** · Wait 180 |

### Complete

| Coast (px) | Ground | Runner | Low | High | Group |
|---|---|---|---|---|---|
| Flamethrower | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Blast Furnace | — | — | 15–135 | 0–150 | 0–165 |
| Cinder Mortar | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Acid Spit | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Spore Bloom | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Caustic Wake | 45–180 | 105–300 | 60–150 | 75–150 | 45–180 |
| Ice Lance | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Frost Nova | 75 | 105–120 | 0–165 | 0–165 | 0–180 |
| Shatter | — | — | 15–135 | 0–150 | 0–165 |
| Chain Lightning | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Velocity Cannon | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Static Discharge | 195–300 | 300 | 165–225 | 60–180 | 60–105, 135–255 |
| Prism Beam | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Judgment Mark | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Halo Blades | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Executioner | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Gravity Well | 0–300 | 0–300 | 0–300 | 0–300 | 0–300 |
| Void Rupture | — | — | 15–135 | 0–150 | 0–165 |

| Coast → planned HP · approach and px | Ground | Runner | Low | High | Group |
|---|---|---|---|---|---|
| Flamethrower | 23.4 → 26 · Short hop 75 | 23.7 → 26 · Short hop 150 | 24.6 → 26 · Coast 75 | 24.7 → 26 · Coast 75 | 51 → 66.4 · Short hop 180 |
| Blast Furnace | 0 → **33** · Short hop 75 | 0 → **30.8** · Short hop 105 | 9.4 → **26.4** · Short hop 60 | 14.1 → **33** · Coast 75 | 32 → **77** · Coast 75 |
| Cinder Mortar | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 22 → 22 · Coast 30 | 66 → 66 · Coast 30 |
| Acid Spit | 34 → **34** · Coast 30 | 34 → **34** · Coast 30 | 34 → **34** · Coast 30 | 34 → **34** · Coast 30 | 34 → 34 · Coast 30 |
| Spore Bloom | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 |
| Caustic Wake | 23.7 → **52.6** · Brake 75 | 18.9 → **35** · Coast 240 | 5 → 15 · Coast 90 | 4.3 → 15 · Coast 105 | 14.3 → 39 · Coast 105 |
| Ice Lance | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 26.9 → 33 · Coast 75 |
| Frost Nova | 1 → 20 · Short hop 30 | 1.9 → 20 · Short hop 45 | 11.4 → 20 · Coast 30 | 11.4 → 20 · Coast 30 | 32.4 → 60 · Coast 45 |
| Shatter | — | — | — | — | — |
| Chain Lightning | 15 → 15 · Coast 30 | 15 → 15 · Coast 30 | 15 → 15 · Coast 30 | 15 → 15 · Coast 30 | 34 → 34 · Coast 30 |
| Velocity Cannon | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 |
| Static Discharge | 10.7 → **28** · Coast 225 | 1.3 → **28** · Brake 270 | 6.7 → **28** · Coast 195 | 12 → **28** · Coast 90 | 37.1 → 60 · Coast 165 |
| Prism Beam | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 25.7 → 39.6 · Short hop 180 |
| Judgment Mark | — | — | — | — | — |
| Halo Blades | 12 → 12 · Coast 30 | 12 → 12 · Coast 30 | 21 → 21 · Coast 30 | 21 → 21 · Coast 30 | 57 → 63 · Coast 165 |
| Executioner | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 | 18 → 18 · Coast 30 |
| Gravity Well | 25 → 25 · Coast 30 | 20 → 20 · Coast 30 | 25 → 25 · Coast 30 | 25 → 25 · Coast 30 | 75 → **75** · Coast 30 |
| Void Rupture | 0 → 20 · Short hop 30 | 0 → 20 · Short hop 75 | 8.6 → 20 · Coast 45 | 10.5 → 20 · Coast 30 | 26.7 → 60 · Coast 75 |
