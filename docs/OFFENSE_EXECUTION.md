# Offensive abilities on a jump

> Historical results from before taps required a full grip. The window for interrupting a tap is now longer. See [current timing and rerun instructions](SIMULATION.md#situational-benchmark).

**15 of 48** encounter and trigger pairs had a different leader when we ranked attacks by average damage with a successful landing instead of peak damage. A tie that keeps any previous leader counts as unchanged.

18 attacks, 16 encounters, 23,040 comparisons and 1,280 empty grabs. Each attempt uses normal gravity, a flat deck and a 100-output Nose grab. The input variations have equal weight. They measure tolerance to mistakes; player success rates are unknown.

[Method](SIMULATION.md#execution-difficulty) · [Positioning](OFFENSE_POSITIONING.md) · [Controlled encounters](OFFENSE_BALANCE.md) · [Release windows](#release-windows) · [Hold timing](#hold-timing) · [Incoming hits](#incoming-hits) · [All scores](#all-scores)

- **Peak** is the highest net HP removed on any successful landing.
- **Landed mean** gives a failed grab zero credit and divides by **all** attempts. For During, choose the hold with the higher landed mean for that attack and encounter. Ties favor the shorter hold.
- Press 1, 5 or 9 frames after takeoff. Start and Complete use a three-frame tap. During aims for 38 or 49 frames, with release four frames early, on time or four frames late. Horizontal offsets: -24, 0, 24 px. Each frame is 1/60 s. Incoming hits are tested separately.

## Changes in the lead

| Encounter | Trigger | Peak leader | Peak | Its landed mean | Mean leader | Landed mean |
|---|---|---|---|---|---|---|
| Scrum | During | Blast Furnace | 216 | 70 | Shatter | 71 |
| Hop | Start | Blast Furnace | 99 | 68.4 | Gravity Well | 75 |
| Hop | During | Halo Blades | 117 | 52.5 | Blast Furnace | 60 |
| Primed | During | Blast Furnace | 216 | 70 | Shatter | 129 |
| Hurt | During | Blast Furnace | 216 | 70 | Void Rupture | 73.6 |
| Crossing | During | Ice Lance | 55 | 20 | Static Discharge | 33 |
| Crossing | Complete | Blast Furnace | 33 | 23.2 | Static Discharge | 28 |
| Sweep | During | Cinder Mortar | 147 | 54 | Flamethrower | 63.9 |
| Sweep | Complete | Flamethrower | 77 | 69.8 | Gravity Well | 75 |
| Curve | Start | Halo Blades | 42 | 28 | Chain Lightning | 34 |
| Curve | Complete | Frost Nova | 40 | 24.4 | Chain Lightning | 30.4 |
| File | Complete | Prism Beam | 72 | 50 | Flamethrower | 64.2 |
| Turn | Start | Flamethrower | 71 | 62.2 | Halo Blades | 63 |
| Turn | During | Cinder Mortar | 142 | 30 | Flamethrower | 60.7 |
| Host | During | Cinder Mortar | 80 | 18.9 | Flamethrower | 40 |

## Release windows

Each column is a hold duration in frames. **Yes** means every matching grab landed, including attacks that missed. No projectile hits are included. These are sampled durations.

| Charge | Press after takeoff | 34 | 38 | 42 | 45 | 49 | 53 |
|---|---|---|---|---|---|---|---|
| 32 | 1 | Yes | Yes | Yes | Yes | Yes | Yes |
| 32 | 5 | Yes | Yes | Yes | Yes | Yes | No |
| 32 | 9 | Yes | Yes | Yes | Yes | No | No |
| 26 | 1 | Yes | Yes | Yes | Yes | No | No |
| 26 | 5 | Yes | Yes | Yes | No | No | No |
| 26 | 9 | Yes | Yes | No | No | No | No |

These attacks dealt damage only on failed landings in the sampled inputs. The game still applies those hits. Check the release window before changing damage.

| Encounter | Trigger | Attack | Highest damage on a failed grab |
|---|---|---|---|
| Hop | During | Shatter | 213 |
| Hop | During | Velocity Cannon | 13 |
| Convoy | During | Static Discharge | 47 |
| Convoy | During | Void Rupture | 40 |
| Deck | During | Static Discharge | 49 |
| Deck | During | Void Rupture | 42 |

## Hold timing

For each held attack, the example is its highest peak in this grid. Ties use the first encounter. **Near peak** counts successful attempts reaching 85% of that attack’s peak across all 54 input combinations. **Plan** is the target duration with the higher landed mean. **Raw mean** uses that same plan and keeps actual damage even when the rider crashes. The last three columns show actual HP at the center input with no hit or a hit 12 or 24 frames after pressing.

| Attack | Example | Peak | Near peak | Plan | Raw mean | Landed mean | No hit | +12 | +24 |
|---|---|---|---|---|---|---|---|---|---|
| Flamethrower | Sweep | 124 | 2/54 | 49 | 98.4 | 63.9 | 99 | 10 | 28 |
| Blast Furnace | Scrum | 216 | 2/54 | 38 | 70 | 70 | 78 | 78 | 78 |
| Cinder Mortar | Convoy | 165 | 3/54 | 38 | 72 | 72 | 72 | 72 | 72 |
| Acid Spit | Solo | 60 | 3/54 | 38 | 29 | 29 | 29 | 29 | 29 |
| Spore Bloom | Scrum | 39 | 3/54 | 38 | 14 | 14 | 14 | 14 | 14 |
| Caustic Wake | Deck | 140 | 17/54 | 38 | 90.4 | 90.4 | 80 | 29 | 35 |
| Ice Lance | Sweep | 77 | 1/54 | 38 | 21.8 | 21.8 | 20 | 20 | 20 |
| Frost Nova | Scrum | 132 | 3/54 | 38 | 48 | 48 | 48 | 48 | 48 |
| Shatter | Scrum | 213 | 9/54 | 49 | 142 | 71 | 213 | 0 | 0 |
| Chain Lightning | Scrum | 75 | 3/54 | 38 | 27 | 27 | 27 | 27 | 27 |
| Velocity Cannon | Chase | 63 | 3/54 | 38 | 31.6 | 31.6 | 39 | 0 | 17 |
| Static Discharge | Scrum | 115 | 1/54 | 38 | 51.4 | 51.4 | 84 | 84 | 84 |
| Prism Beam | File | 80 | 11/54 | 38 | 47.2 | 47.2 | 61 | 4 | 24 |
| Judgment Mark | Assist | 28 | 45/54 | 38 | 28 | 28 | 28 | 28 | 28 |
| Halo Blades | Hop | 117 | 1/54 | 38 | 60 | 52.5 | 87 | 18 | 36 |
| Executioner | Focus | 40 | 45/54 | 38 | 36 | 36 | 36 | 36 | 36 |
| Gravity Well | Scrum | 109 | 1/54 | 49 | 73.9 | 48.2 | 64 | 10 | 20 |
| Void Rupture | Hurt | 165 | 1/54 | 38 | 73.6 | 73.6 | 120 | 120 | 120 |

## Incoming hits

Only matched center attempts that scored and landed without a hit enter this table. Each receives a 10 HP projectile impact through the rider’s damage handler. Cancellation ends the grab. An attack can still deal damage after cancellation. The last two columns compare actual damage with the unhit attempt.

| Trigger | Hold | Hit frame | Pairs | Canceled | Lost all | Kept ≥85% |
|---|---|---|---|---|---|---|
| Start | 3 | 12 | 197 | 197 | 1 | 195 |
| Start | 3 | 24 | 197 | 0 | 0 | 197 |
| During | 38 | 12 | 170 | 170 | 10 | 114 |
| During | 38 | 24 | 170 | 170 | 5 | 117 |
| During | 49 | 12 | 168 | 168 | 22 | 103 |
| During | 49 | 24 | 168 | 168 | 18 | 105 |
| Complete | 3 | 12 | 198 | 198 | 198 | 0 |
| Complete | 3 | 24 | 198 | 0 | 0 | 198 |

## Encounters

Charge is in frames. Time runs from takeoff, including any delay before pressing. Targets have 200 HP unless specified. The follow-up’s own damage is subtracted.

| Encounter | Charge | Seconds | Goal | Setup |
|---|---|---|---|---|
| Scrum | 32 | 1.60 | HP | Jump through three close flyers |
| Hop | 26 | 1.60 | HP | Same flyers, six fewer frames charging |
| Primed | 32 | 1.60 | HP | Same full jump with two seconds of chill supplied |
| Hurt | 32 | 1.60 | HP | Same full jump at half hull |
| Crossing | 32 | 1.60 | HP | Pass a charging flyer near the apex at 300 px/s relative speed |
| Sweep | 32 | 1.60 | HP | A close fan in front of the rider |
| Curve | 32 | 1.60 | HP | Three flyers curving behind the jump |
| File | 32 | 1.60 | HP | Four in line near the apex |
| Convoy | 32 | 1.60 | HP | Four approaching flyers at 180 px/s |
| Turn | 32 | 1.60 | HP | Same convoy reverses 14 frames after takeoff |
| Chase | 32 | 1.60 | HP | Jump at 380 px/s after a retreating flyer |
| Deck | 32 | 2.60 | HP | Ride over three 90 HP heavies at 230 px/s |
| Host | 32 | 3.00 | HP | 18 HP host in front of three 90 HP neighbors |
| Focus | 32 | 1.60 | Priority HP | Only the 40/200 HP enemy behind a healthy decoy scores |
| Solo | 32 | 3.50 | HP | Single target with time for corrosion |
| Assist | 32 | 3.50 | HP | Same target with a follow-up at 1.1 s |

## All scores

Peak / landed mean, in HP. **Bold** means at least 85% of the best positive landed mean in that column and trigger. A dot means no positive score on a successful landing. The CSV also records damage on every failed attempt.

### Start

| Attack | Scrum | Hop | Primed | Hurt | Crossing | Sweep | Curve | File |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 52 / 39.6 | 46 / 34.8 | 52 / 39.6 | 52 / 39.6 | 26 / **25** | 74 / 58.1 | 26 / 25.1 | 59 / 51.2 |
| Blast Furnace | 99 / **75.8** | 99 / **68.4** | 99 / 75.8 | 99 / 75.8 | · | 22 / 2.4 | · | · |
| Cinder Mortar | 66 / **66** | 66 / **66** | 66 / 66 | 66 / 66 | 22 / 22 | 66 / **66** | 22 / 22 | 22 / 22 |
| Acid Spit | 22 / 22 | 22 / 22 | 22 / 22 | 22 / 22 | 22 / 22 | 22 / 22 | 22 / 22 | 22 / 22 |
| Spore Bloom | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 |
| Caustic Wake | 30 / 20 | 30 / 20 | 30 / 20 | 30 / 20 | 15 / 8.3 | · | · | · |
| Ice Lance | 25 / 25 | 25 / 25 | 25 / 25 | 25 / 25 | 25 / **25** | 35 / 32.8 | 25 / 25 | 25 / 25 |
| Frost Nova | 60 / 60 | 60 / 60 | 60 / 60 | 60 / 60 | 20 / 2.2 | 20 / 6.7 | 20 / 4.4 | 20 / 4.4 |
| Shatter | · | · | 162 / **156** | · | · | · | · | · |
| Chain Lightning | 34 / 34 | 34 / 34 | 34 / 34 | 34 / 34 | 15 / 15 | 34 / 34 | 34 / **34** | 34 / 34 |
| Velocity Cannon | 10 / 10 | 10 / 10 | 10 / 10 | 10 / 10 | 20 / 20 | 10 / 10 | 10 / 10 | 10 / 10 |
| Static Discharge | 60 / 60 | 60 / 60 | 60 / 60 | 60 / 60 | 28 / **28** | · | · | · |
| Prism Beam | 36 / 20 | 36 / 20 | 36 / 20 | 36 / 20 | 18 / 18 | 36 / 36 | 18 / 18 | 18 / 18 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 42 / 32.7 | 42 / 35 | 42 / 32.7 | 42 / 32.7 | 21 / 21 | 63 / 63 | 42 / 28 | 63 / **63** |
| Executioner | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 |
| Gravity Well | 75 / **75** | 75 / **75** | 75 / 75 | 75 / 75 | 15 / 15 | 75 / **75** | 25 / 25 | 50 / 50 |
| Void Rupture | 60 / 57.8 | 60 / 53.3 | 60 / 57.8 | 108 / **104** | · | 20 / 2.2 | · | · |

| Attack | Convoy | Turn | Chase | Deck | Host | Focus | Solo | Assist |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 70 / 60.4 | 71 / **62.2** | 24 / 20.9 | 53 / 35.9 | 45 / 40.4 | 11 / 9.3 | 22 / 18.4 | 22 / 18.4 |
| Blast Furnace | · | · | · | 33 / 24.4 | · | · | · | · |
| Cinder Mortar | 88 / **83.1** | 44 / 22 | 22 / 22 | 22 / 22 | 18 / 18 | · | 22 / 22 | 22 / 22 |
| Acid Spit | 22 / 22 | 22 / 22 | 22 / 22 | 31 / 31 | 18 / 18 | · | 37 / **37** | 37 / **37** |
| Spore Bloom | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 72 / **72** | · | 18 / 18 | 18 / 18 |
| Caustic Wake | · | · | · | 106 / **78.9** | · | · | · | · |
| Ice Lance | 25 / 25 | 25 / 25 | 25 / 25 | 45 / 31.7 | 28 / 21.3 | 10 / 2.2 | 25 / 25 | 25 / 25 |
| Frost Nova | · | · | · | 40 / 26.7 | · | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 / 34 | 34 / 34 | 15 / 15 | 34 / 34 | 34 / 34 | · | 15 / 15 | 15 / 15 |
| Velocity Cannon | 10 / 10 | 10 / 10 | 34 / **34** | 25 / 25 | 10 / 10 | · | 10 / 10 | 10 / 10 |
| Static Discharge | 60 / 20 | · | · | 28 / 12.4 | · | · | · | · |
| Prism Beam | 18 / 18 | 18 / 18 | 18 / 18 | 54 / 30 | 36 / 28 | 18 / 8 | 18 / 18 | 18 / 18 |
| Judgment Mark | · | · | · | · | · | · | · | 35 / **35** |
| Halo Blades | 63 / 63 | 63 / **63** | 21 / 21 | 36 / 29.3 | 60 / 60 | 21 / 21 | 21 / 21 | 21 / 21 |
| Executioner | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 40 / **40** | 18 / 18 | 18 / 18 |
| Gravity Well | 55 / 49.4 | 65 / 51.1 | 10 / 10 | 50 / 50 | 18 / 18 | · | 25 / 25 | 25 / 25 |
| Void Rupture | · | · | · | 20 / 20 | · | · | · | · |

### During

| Attack | Scrum | Hop | Primed | Hurt | Crossing | Sweep | Curve | File |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 83 / 44.3 | 55 / 28.6 | 83 / 44.3 | 83 / 44.3 | 45 / 24.4 | 124 / **63.9** | 45 / **24.4** | 104 / **58.6** |
| Blast Furnace | 216 / **70** | 78 / **60** | 216 / 70 | 216 / **70** | 17 / 5.7 | 30 / 3.8 | · | 17 / 3.8 |
| Cinder Mortar | 147 / 54 | 54 / 48 | 147 / 54 | 147 / 54 | 49 / 18 | 147 / 54 | 49 / 18 | 49 / 18 |
| Acid Spit | 35 / 17 | 17 / 15.1 | 35 / 17 | 35 / 17 | 35 / 17 | 35 / 17 | 35 / 17 | 35 / 17 |
| Spore Bloom | 39 / 14 | 14 / 12.4 | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 |
| Caustic Wake | 51 / 23.9 | 35 / 17.5 | 51 / 23.9 | 51 / 23.9 | 14 / 11.9 | · | · | · |
| Ice Lance | 55 / 20.9 | 20 / 17.8 | 55 / 20.9 | 55 / 20.9 | 55 / 20 | 77 / 21.8 | 55 / 20 | 55 / 20.9 |
| Frost Nova | 132 / 48 | 48 / 42.7 | 132 / 48 | 132 / 48 | 16 / 10.7 | 44 / 8.9 | 44 / 7.1 | 44 / 8.9 |
| Shatter | 213 / **71** | · | 129 / **129** | 213 / **71** | · | 71 / 2.6 | · | 71 / 2.6 |
| Chain Lightning | 75 / 27 | 27 / 24 | 75 / 27 | 75 / 27 | 33 / 12 | 75 / 27 | 75 / **27** | 75 / 27 |
| Velocity Cannon | 13 / 4.3 | · | 13 / 4.3 | 13 / 4.3 | 16 / 11.9 | 13 / 4.3 | 13 / 4.3 | 13 / 4.3 |
| Static Discharge | 115 / 51.4 | 95 / 50.8 | 115 / 51.4 | 115 / 51.4 | 37 / **33** | · | · | · |
| Prism Beam | 61 / 30.7 | 41 / 23.3 | 61 / 30.7 | 61 / 30.7 | 37 / 20.2 | 61 / 25.1 | 36 / 19.6 | 80 / 47.2 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 105 / 41.6 | 117 / **52.5** | 105 / 41.6 | 105 / 41.6 | 16 / 13.4 | · | · | · |
| Executioner | 39 / 14 | 14 / 12.4 | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 |
| Gravity Well | 109 / 48.2 | 96 / 43.8 | 109 / 48.2 | 109 / 48.2 | 19 / 14.1 | 95 / 31.1 | 54 / **26.2** | 41 / 20 |
| Void Rupture | 99 / 44 | 82 / 43.6 | 99 / 44 | 165 / **73.6** | 32 / **28.1** | · | · | · |

| Attack | Convoy | Turn | Chase | Deck | Host | Focus | Solo | Assist |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 107 / 54.2 | 111 / **60.7** | 44 / 23.7 | 44 / 23.7 | 71 / **40** | 13 / 5.2 | 39 / 18.8 | 39 / 18.8 |
| Blast Furnace | 106 / 7.3 | · | 30 / 2.2 | 77 / 13.9 | · | · | · | · |
| Cinder Mortar | 165 / **72** | 142 / 30 | 49 / 18 | 49 / 18 | 80 / 18.9 | · | 49 / 18 | 49 / 18 |
| Acid Spit | 39 / 17 | 35 / 17 | 35 / 17 | 59 / 24 | 18 / 18 | · | 60 / **29** | 60 / **29** |
| Spore Bloom | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 | 25 / 2.8 | 39 / 14 | 39 / 14 |
| Caustic Wake | · | · | · | 140 / **90.4** | · | · | · | · |
| Ice Lance | 55 / 20 | 55 / 20 | 55 / 20 | 55 / 20 | 61 / 18.9 | 22 / 1.9 | 55 / 20 | 55 / 20 |
| Frost Nova | 84 / 7.3 | · | 28 / 3.1 | 72 / 21.3 | 16 / 1.8 | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 74 / 27 | 75 / 27 | 33 / 12 | 74 / 27 | 60 / 27 | · | 33 / 12 | 33 / 12 |
| Velocity Cannon | 13 / 4.3 | 13 / 4.3 | 63 / **31.6** | 36 / 17 | 13 / 4.3 | · | 13 / 4.3 | 13 / 4.3 |
| Static Discharge | · | · | · | · | · | · | · | · |
| Prism Beam | 53 / 31.6 | 49 / 32.9 | 37 / 20.2 | 36 / 19.4 | 49 / 27.6 | 12 / 2.3 | 37 / 20.2 | 37 / 20.2 |
| Judgment Mark | · | · | · | · | · | · | · | 28 / **28** |
| Halo Blades | 19 / 2.7 | · | 9 / 1.7 | 6 / 0.7 | · | · | · | · |
| Executioner | 39 / 14 | 39 / 14 | 39 / 14 | 39 / 14 | 18 / 14 | 40 / **36** | 39 / 14 | 39 / 14 |
| Gravity Well | 85 / 28.4 | · | 30 / 12.4 | 13 / 4.1 | 18 / 5.7 | · | · | · |
| Void Rupture | · | · | · | · | · | · | · | · |

### Complete

| Attack | Scrum | Hop | Primed | Hurt | Crossing | Sweep | Curve | File |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 57 / 51.4 | 46 / 34.8 | 57 / 51.4 | 57 / 51.4 | 26 / **26** | 77 / **69.8** | 26 / **25.9** | 68 / **64.2** |
| Blast Furnace | 88 / **79.4** | 99 / **89.2** | 88 / 79.4 | 88 / 79.4 | 33 / 23.2 | 22 / 7.3 | 22 / 4.9 | 22 / 7.3 |
| Cinder Mortar | 66 / 66 | 66 / 66 | 66 / 66 | 66 / 66 | 22 / 22 | 66 / **66** | 22 / 22 | 22 / 22 |
| Acid Spit | 22 / 20 | 22 / 20 | 22 / 20 | 22 / 20 | 22 / 20 | 22 / 20 | 22 / 20 | 22 / 20 |
| Spore Bloom | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 |
| Caustic Wake | 30 / 20 | 30 / 20 | 30 / 20 | 30 / 20 | 15 / 15 | · | · | · |
| Ice Lance | 35 / 29.4 | 35 / 27.2 | 35 / 29.4 | 35 / 29.4 | 25 / **25** | 25 / 25 | 25 / 25 | 45 / 37.2 |
| Frost Nova | 60 / 60 | 60 / 60 | 60 / 60 | 60 / 60 | 20 / 20 | 40 / 17.8 | 40 / 24.4 | 20 / 13.3 |
| Shatter | · | · | 162 / **162** | · | · | · | · | · |
| Chain Lightning | 34 / 34 | 34 / 34 | 34 / 34 | 34 / 34 | 15 / 15 | 34 / 34 | 34 / **30.4** | 34 / 34 |
| Velocity Cannon | 10 / 10 | 10 / 10 | 10 / 10 | 10 / 10 | 20 / 20 | 10 / 10 | 10 / 10 | 10 / 10 |
| Static Discharge | 60 / 60 | 60 / 60 | 60 / 60 | 60 / 60 | 28 / **28** | · | · | · |
| Prism Beam | 36 / 30 | 36 / 24 | 36 / 30 | 36 / 30 | 18 / 18 | 18 / 18 | 18 / 18 | 72 / 50 |
| Judgment Mark | · | · | · | · | · | · | · | · |
| Halo Blades | 63 / 42 | 42 / 30.3 | 63 / 42 | 63 / 42 | 21 / 21 | 63 / 63 | 21 / 21 | 63 / **63** |
| Executioner | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 |
| Gravity Well | 75 / **75** | 75 / 75 | 75 / 75 | 75 / 75 | 15 / 15 | 75 / **75** | 25 / 25 | 50 / 50 |
| Void Rupture | 60 / 60 | 60 / 60 | 60 / 60 | 108 / **108** | 20 / 17.8 | 20 / 6.7 | 20 / 4.4 | 20 / 6.7 |

| Attack | Convoy | Turn | Chase | Deck | Host | Focus | Solo | Assist |
|---|---|---|---|---|---|---|---|---|
| Flamethrower | 73 / 62.4 | 73 / 65.8 | 26 / 24.7 | 26 / 25.3 | 50 / 41.7 | 9 / 2.7 | 22 / 19.7 | 22 / 19.7 |
| Blast Furnace | · | · | · | · | · | · | · | · |
| Cinder Mortar | 88 / **88** | 88 / **88** | 22 / 22 | 22 / 22 | 18 / 18 | · | 22 / 22 | 22 / 22 |
| Acid Spit | 22 / 20 | 22 / 20 | 22 / 20 | 31 / 29 | 18 / 18 | · | 37 / **37** | 37 / **37** |
| Spore Bloom | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 72 / **72** | · | 18 / 18 | 18 / 18 |
| Caustic Wake | · | · | · | 141 / **103.1** | · | · | · | · |
| Ice Lance | 25 / 25 | 25 / 25 | 25 / 25 | 25 / 25 | 18 / 18 | · | 25 / 25 | 25 / 25 |
| Frost Nova | 20 / 2.2 | · | · | 40 / 11.1 | 18 / 6 | · | · | · |
| Shatter | · | · | · | · | · | · | · | · |
| Chain Lightning | 34 / 34 | 34 / 34 | 15 / 15 | 34 / 32.2 | 34 / 34 | · | 15 / 15 | 15 / 15 |
| Velocity Cannon | 10 / 10 | 10 / 10 | 34 / **34** | 25 / 25 | 10 / 10 | · | 10 / 10 | 10 / 10 |
| Static Discharge | 60 / 20 | · | · | 28 / 9.3 | · | · | · | · |
| Prism Beam | 36 / 26 | 36 / 30 | 18 / 18 | 18 / 18 | 36 / 24 | · | 18 / 18 | 18 / 18 |
| Judgment Mark | · | · | · | · | · | · | · | 35 / **35** |
| Halo Blades | 63 / 63 | 63 / 63 | 21 / 21 | 36 / 24 | 60 / 60 | 21 / 21 | 21 / 21 | 21 / 21 |
| Executioner | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 18 / 18 | 40 / **40** | 18 / 18 | 18 / 18 |
| Gravity Well | 55 / 55 | 25 / 25 | 10 / 10 | 75 / 55.6 | 18 / 18 | · | 25 / 25 | 25 / 25 |
| Void Rupture | · | · | · | · | · | · | · | · |
