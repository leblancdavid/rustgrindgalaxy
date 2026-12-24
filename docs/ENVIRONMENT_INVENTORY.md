# Mission environment inventory

This is the active art and level guide for the [3D game](../README.md). The mission view and crew deck share the articulated rider and energy board. The [2D prop catalog](PROP_CATALOG.md) is historical reference.

## Building for the ride camera

Use `MissionView3D.Point`'s mapping `(x, y) → (x, -y, z)` when matching meshes to simulation coordinates. Preserve the ride surface and board pivot through slope changes. Author decoration in depth layers; keep the route, warning cues and rewards readable through the tilted orthographic camera. Verify ship and mission poses with the shared `RiderModel`.

`MissionRoute` chooses segment types. `TileLevelGenerator` places the gameplay surfaces. Pair `PassageTile` transfers with `PassageModels` visuals, and use the same samples for `DownhillRun` collision and deck relief. Check that moving platforms, broken lines and their replacements appear at the positions where the rider can actually interact. For role-specific trick cues, see the [combat playtest](GAMEPLAY_REVIEW.md#trick-combat-and-loot).

![3D rider, energy board, biome lighting and crew deck](art/RidePreview.jpg)

### Crew deck equipment

![Five station displays, hangar expedition states and the active bridge](art/CrewDeck.jpg)

`ShipDeck.Equipment.cs` builds the five displays. The Foundry vessels cycle independently. A rotating gear sits between the Augments tools. `StarChart.gdshader` draws the Bridge globe beneath its orbital marker. These three displays are decorative. The Systems scanner passes over a power core with two five-step meters: hull on the left, ollie on the right.

The Hangar shows the mining ship while docked, three directional arrows during an expedition and cargo crates on return. The crates signal availability; the Hangar menu gives the exact yield. Collecting clears the crates. Ship size follows mining ship level. Reduced Motion freezes the equipment while the meters and expedition status continue to update.

Run `ShipSmoke.gd` windowed at 16:9 with `--fixed-fps 60` and `-- --mission-smoke`, then `python -B -c "from tools.CharacterGallery import ship_gallery; ship_gallery()"` to refresh the gallery.

### Rider and track visuals

`RiderModel.cs` follows the controller's body and board transforms. The helmet, antenna, shoulders and elbows move independently. `EnergyBoard.gdshader` runs on a curved mesh whose cross-sections taper toward both ends. The translucent field keeps a brighter rim and moving filaments anchored in local coordinates through flips. The hover rings and cyan light follow the board and nozzle.

`VistaModels.cs` batches the middle-distance scenery by mesh shape. `SurfaceArt.gdshader` projects grayscale material textures onto the deck and foundation faces in world coordinates. `RailCap.gdshader` uses local distance so the highlights follow the rails through inclines. The moving glints, projected light cones and board light have no collision geometry.

### Materials and markings

`Enamel.gdshader` anchors chips and panel fasteners to each moving part. Use `Box` or `Hull` for painted machinery. `Scenery.tres` switches the same shader to per-instance color, cool lower faces and broken bands on batched scenery. Keep these meshes centered with unit dimensions before scaling. Natural trails and cliffs share `SurfaceArt` in world coordinates; ice has a smoother finish. Keep the paired ivory slashes on the deck shoulder, away from the gold rail and red hazard lip.

Ren wears twin ivory stripes, an amber glass visor and exposed shoulder bearings. `ArmorDetails` combines clockwise, convex plate profiles, braces and hinges into one mesh per rigid assembly. Keep moving parts on their existing pose anchors. `Hardware.gdshader` fades fine scratches at ride distance.

`MobArmor.cs` caches fittings per species and joint. Assign hull parts in `MobShapes` and their matching hardware in `MobArmor` to the same `MobJoint`. `MobShell` rotates each group around its hinge in the original model coordinates. The optic tracks the rider or the locked attack line and heats during windup. Heavies carry a reinforced diamond, runners have slashes and swarms have a second lens. `WardenRig` moves the guardian equipment with burst and press warnings. Decorative parts have no hitboxes.

Ren's wrists angle during grabs, the arms fold during flips, and the torso and nozzle vanes compress on landing. On rails the torso and arms counterbalance the grind. The paired conductors on the board are part of the same field as the rim, including during a fall and recharge.

`CombatFeedback.Trail.cs` samples the board edges for 0.19 seconds of wake. Landing spray follows the floor normal and scales with descent speed. Rain produces droplets, snow and sand tint the dust, and wind carries it sideways. Sparks cool toward the rail's rendered finish. Reduced Motion removes the wake and thins the spray; Reduced Flash steadies the contact glow and dims sparks.

![Takeoff, landing and grind from the windowed RidingSmoke test](art/RidingEffects.jpg)

`PlaceholderModels.Contact` projects soft shadows onto layer 19 of the 3D track. Keep layer 1 on these receivers for the normal camera and lights. Deck lips, natural trails, ship floor panels, passage tracks, lifts and hatches receive the shadow directly on their meshes. The projection fades over the first 120 pixels below the actor. Rails and pickups stay clear. Rain adds a broken cyan reflection to metal decks, scaled by board height, projected width and power.

![Contact shadows, moving lift and wet board reflection](art/TrackLighting.jpg)

Run `RidingSmoke.gd`, `PassageSmoke.gd` and `WeatherSmoke.gd` sequentially at 1920×1080 with `--fixed-fps 60` and `--mission-smoke`, then run `python tools/CharacterGallery.py` with the other gallery captures available. The jump and wet landing pairs toggle only the indicated effect on a paused frame.

![Nineteen enemy body types at equal scale](art/MobGallery.jpg)

![Test poses sampled at 0.1 second intervals, with a fixed movement speed](art/MobMotion.jpg)

![Six sector guardians in live missions](art/GuardianGallery.jpg)

For a test-only comparison, run `godot --windowed --resolution 1920x1080 --fixed-fps 60 --script res://tools/MobGallery.gd -- --mission-smoke`. The fixture pauses a mission and places one shell of each body type at equal scale for `user://smoke-mob-gallery.png`. Use `MobSmoke.gd` for real pack sizes and attack checks. For guardians use `SectorSmoke.gd` with `--mission-smoke --campaign`.

The gallery also saves three poses at 80 units per second with a fixed target. These samples show joint movement at equal scale. Run `python tools/CharacterGallery.py` after the windowed captures to rebuild the comparison sheets.

### Combat at ride distance

![Bomb Bot fuse stages and combat drone before firing](art/EnemyWarnings.jpg)

`OrdnanceRig` rolls the Bomb Bot tread with horizontal velocity. Its five lamps extinguish from gold to red as the fuse runs down. The blast radius stays visible throughout the chase while the fuse is active. Drone weapon pods extend on the burst warning and retract when it clears. The visor on each biome mob tracks its aim. Reduced Motion stops tread rotation and limits pod travel; Reduced Flash suppresses the rise in optic brightness. Warning rings and fuse indicators stay visible with either setting.

`MissionSmoke.gd` uses a shortened 0.4 second fuse and a paused close-up camera for the comparison. It checks wheel motion, the countdown, pod deployment and the projectile burst. Normal missions use the enemy's configured timers.

`BattleWear.gdshaderinc` darkens cuts in painted panels and exposes glowing metal at low health. `PlaceholderModels.Worn` caches six damage levels per finish. Keep the original material available for undamaged actors and shared scenery. The red optic and warning rings stay clear of the wear effect.

`ProjectileModel` reads the configured projectile on its first render tick. The red center follows the collision box, and the wake follows the direction of travel through a turn or reversal. Mortars have steel bands, recall blades spin, seekers have swept fins and helix pairs leave forked tails. `BreakupModel` copies up to six panels when an enemy explodes. The panels have no collision and fade over 0.55 seconds. Reduced Motion shortens their travel and limits enemy debris to two panels. Reduced Flash dims the blast and sparks.

![Carrier hull damage, hostile shot shapes, blast and debris with standard and reduced effects](art/CombatArt.jpg)

![The same paused explosion with combat lights off and on](art/CombatLighting.jpg)

`CombatLighting.cs` reuses four shadowless lights for blasts, muzzle flashes, impacts and mineral-colored ultimate flares. The explosion light cools from gold to ember as the debris disperses. Sources within 48 pixels share a light, attacks near Ren receive priority, and combined energy is capped at 18. Reduced Flash disables these extra lights while retaining the dimmed effects. The comparison shows the same frame with only the combat lights toggled.

Test-only comparison: run `godot --windowed --resolution 1920x1080 --fixed-fps 60 --script res://tools/CombatArtSmoke.gd -- --mission-smoke`. The fixture stages three stationary carriers and five moving shots above a live mission. The rightmost carrier uses both reduced settings at destruction. Run `python tools/CharacterGallery.py` to rebuild the sheet.

### Windowed slope study

![Ten biome samples: flat deck, shallow descent, steep descent and steep ascent](art/EnvironmentGallery.jpg)

## Biome packs

The first four asset columns are the exact `Form` IDs in `scripts/world/EnvironmentModels.cs`. Together with the ten regional features below there are **33 silhouette designs**. Each row also uses regional lighting, three column variants and all three breakables below. A pack defines the available pool; individual screens show a selection.

| Biome | Deck edge | Foreground scatter | Near | Middle landmark | Far skyline | Grind surfaces |
|---|---|---|---|---|---|---|
| Industrial | Vent | Scrap | Tank | Stack | Factory blocks, chimneys | Pipe / Girder / Ledge / Wall |
| Station | Pipes | Scrap | Antenna | Dish | Docking platforms | Cable / Pipe / Ledge |
| Jungle | Fern | Grass | Broadleaf | Mushroom | Layered canopy | Vine / Wall / Stone |
| Hills | Grass | Rubble | Broadleaf | Cairn | Rounded ridges | Girder / Vine / Wall |
| Desert | Rubble | Grass | Cactus | Spire | Dunes, mesas | Pipe / Stone / Wall |
| Mountain | Shards | Rubble | Pine | Spire | Snowcaps | Cable / IceShelf / Ledge |
| Underwater | Coral | Shards | Kelp | Coral | Reef fans | Pipe / Neon / Vine |
| Caves | Shards | Rubble | Mushroom | Spire | Hanging rock, crystal teeth | Stone / Neon / Ledge |
| Ruins | Rubble | Fern | Pillar | Arch | Capped columns | Wall / Stone / Vine |
| City | Vent | Pipes | Billboard | Tower | Windowed high-rises | Neon / Ledge / Wall |

### Regional features and moving scenery

`EnvironmentDepth.cs` places signature props on ridges, beside the track and in the foreground. High spans connect two supports along a sagging curve. Moving groups travel in both directions behind the rider, at three different heights and speeds. Flock wings change height, fish turn side to side, and ships bob in flight. These actors are decorative and have no hitboxes.

| Biome | Signature `Form` | Overhead span | Moving groups |
|---|---|---|---|
| Industrial | Derrick with suspended cargo | Freight cable | Cargo tugs |
| Station | Dock ring | Pendant lights | Shuttles |
| Jungle | Palm | Vine canopy | Flocks |
| Hills | Windmill | Hanging markers | Flocks |
| Desert | Hoodoo | Hanging markers | Flocks |
| Mountain | Snow-covered Fir | Gondola cable | Flocks |
| Underwater | Reef Tubes | Trailing fronds | Fish schools |
| Caves | Geode fan | Hanging crystal tips | Winged swarms |
| Ruins | Inlaid Obelisk | Pendant chain | Flocks |
| City | Hotel with lit windows | Cable cars | Express shuttles |

### Planet identity

`MissionRoute.Geography` selects two or three regions per planet. `LandscapeSeed` comes from the discovery seed. It controls a hue mixed into the destination theme, landmark spacing, deck dressing, stairs and rail choice by tile index. The run seed can change terrain, encounters and the far skyline on return trips. Individual discoveries share the biome library.

| Destination | Theme tint | Possible itineraries (some end after region two) |
|---|---|---|
| Industrial planet | Steel | City → Industrial → Desert; Industrial → City → Hills |
| Rocky planet | Sand | Hills → Jungle → Ruins; Desert → Ruins → Caves; Jungle → Caves → Underwater; Caves → Mountain → Hills |
| Frozen planet | Ice | Mountain → Caves → Underwater; Mountain → Hills → Jungle |
| Derelict planet | Oxide | Ruins → Jungle → Caves; Underwater → Caves → Ruins |
| Abandoned ship or station | Discovery theme | Station → Industrial or reverse |

## Placement and motion

Units are mission pixels. The camera looks down 13°; positive Z is toward the viewer. Static decoration uses local `MultiMesh` batches with per-piece color. It has no collision. Crossings, transitions and ride events omit tall deck-side pieces, service ledges and standing lamps to protect sightlines. Long rolling descents skip piers, standing lamps and ledges. The foreground fringe stays at the lower screen edge.

| Layer | Z | Placement and motion |
|---|---:|---|
| Foreground fringe | +119 | Dark clusters pass at 132% of horizontal travel |
| Foreground | +89 | Enlarged scatter on dark service ledges below the deck; skips steep grades |
| Foreground ground | +24 | Small edge silhouettes sunk into the front lip |
| Deck | 0 | Collision-backed catwalks, rail mounts, pads, hazards and loot |
| Rear edge | −24 to −29 | Edge/scatter clusters at 54–115 px intervals, occasional light posts |
| Near | −76 | Larger rooted props following ground height; world locked |
| Moving groups | −94 | Independent movement with 29%, 37% and 45% camera travel |
| Ridge | −112 | Nine terraced clusters per tile at 79% of travel |
| Middle | −150 | Landmarks and near forms at 56% of horizontal travel, camera-relative elevation |
| Skyline detail | −182 | Batched tanks, canopies, peaks, terraces, spires and towers move with the middle layer |
| High spans | −198 | Suspended scenery at 38% of travel |
| Far | −220 to −600 | Existing skyline at 22% of travel; stars, freighters, crystal fans, moons and rings |

Atmosphere: 42 small motes wrap behind actors. Snow falls, desert grit blows sideways, underwater particles rise, jungle/hill flecks drift down and other zones have slow rising dust.

### Moving landmarks and vegetation

![Two frames of an industrial hoist, station docking ring and hill turbine, followed by a reef current comparison](art/LandmarkMotion.jpg)

`LandmarkMotion.cs` mounts each moving assembly on the same layer as its stationary support. Hill turbines respond to wind speed, cargo swings from the crane trolley and station rings turn around fixed hubs. The running lights share the skyline material. Foreground silhouettes have no running lights. Only assemblies within 850 mission pixels of the horizontal camera focus update their rotation.

`Enamel.gdshader` bends grass, ferns, palms, kelp and trees from the root using per-instance data in their scenery batches. Kelp follows a slow current. Other plants respond to weather, with less movement in tree trunks. Reduced Motion freezes machinery and disables plant bending. All of these props are collision-free.

The first three comparisons use close-up cameras in `EnvironmentSmoke.gd`. The reef panels use the same paused frame with the current disabled and enabled. Run the windowed test at 16:9 with `--fixed-fps 60`, then `python tools/EnvironmentGallery.py`.

### Planet lighting

![Crew deck planet in normal and test lighting, a cratered moon and a gas giant](art/Planets.jpg)

`PlaceholderModels.Planet` builds the same sky objects for the ship and missions. The globe, atmosphere and ring dust use the scene's sun direction. The cloud bands align with the ring plane. `RingDust.gdshaderinc` defines the gaps visible both in the rings and in their shadow. The planet also shades the dust opposite the sun. Ringless moons use seeded crater rims and rocky terrain. These effects run in the sky materials and cast no shadows onto the track.

The upper right panel uses a low test sun on the planet only. `ShipSmoke.gd` restores normal lighting before visiting stations. For the gallery, run `ShipSmoke.gd` and `EnvironmentSmoke.gd` sequentially in a 16:9 window at `--fixed-fps 60` with `-- --mission-smoke` after the script path, then run `python tools/EnvironmentGallery.py`.

![Industrial, station and city skyline lights off and on, followed by three frames of rising steam](art/Skyline.jpg)

`VistaModels.cs` batches lit windows, stack markers, docking rings, reef tips and crystal seams with their parallax layer. `VistaLights.gdshader` adds a narrow halo around each lens. Cloud and fog lift their brightness, and direct sun lowers it. Reduced Motion or Reduced Flash holds the slow brightness variation steady. The lamps use no additional scene lights.

`EnvironmentDepth.cs` gives industrial cargo tugs suspended containers, station ferries a lit passenger cabin, and city skimmers a swept fin and pink running light. These craft stay behind the playable plane. The windowed `EnvironmentSmoke.gd` captures the lighting comparison and vent sequence for `python tools/EnvironmentGallery.py`.

## Weather and animated props

![Overcast, mist, rain, sun, sandstorm and snow in six regions](art/WeatherGallery.jpg)

`MissionWeather.cs` uses the destination seed to choose the starting point and a 19–26 second interval. The final five seconds of each interval blend into the next condition. A complete cycle takes 76–104 seconds. During a biome transition the two regions sample the same clock and blend according to the rider's position.

| Biome | Repeating sequence |
|---|---|
| Industrial | Rain → overcast → sun → mist |
| Jungle, City | Overcast → rain → mist → sun |
| Hills, Ruins | Mist → sun → overcast → rain |
| Mountain | Overcast → snow → mist → sun |
| Desert | Sun → sandstorm → overcast → sun |
| Station, Caves | Haze → mist → haze → clear interior |
| Underwater | Haze → filtered light → mist → haze |

`Weather.gdshader` draws two layers. The distant layer (Z −48) scrolls at 69% of camera travel and includes clouds and sun shafts. The foreground (Z +164) scrolls at 128%, with larger, sparser rain streaks, snowflakes and windblown sand. Low fog drifts over the platform face. Foreground opacity drops around the rider, and the layer turns off in clear and dry overcast conditions. The HUD stays above both.

![Matched background-only and layered weather captures: rain, snow, sand and mist](art/WeatherDepth.jpg)

`MissionLighting.cs` adjusts sunlight, ambient fill and fixture brightness with the weather. Wind moves the particles and debris without applying forces to the rider. All weather and animated props are visual placeholders with no collision or damage.

| Motion | Placement and behavior |
|---|---|
| Steam vents | Industrial, Station and City; up to 24 translucent puffs expand, drift with wind and fade. `Vapor.gdshader` shapes each puff and lets it catch local light. |
| Fireflies | Jungle, Hills and Ruins; 15 small insects hover in loose groups above the deck. |
| Birds | Existing flocks alternate flapping and gliding. The wing joints pivot around the body. |
| Tumbleweeds | Desert; rolling twig silhouettes follow terrain and speed up in wind. Crossing tiles are skipped. |
| Debris | 14 spinning leaf and scrap shapes become visible in gusts. |

`AmbientProps.cs` creates the vent geometry and reusable moving props. `EnvironmentDepth.cs` handles birds, fish and traffic. For testing, run `tools/WeatherSmoke.gd` with `--fixed-fps 60`. The headless run checks a full 104-second cycle. The windowed run saves six labeled samples for the gallery script.

## Mission lighting

![Active bridge lighting, underwater rays, cave shadows and a wet deck comparison](art/Ambience.jpg)

On the crew deck, each station's lamp and overhead beam brighten gradually as Ren approaches. Reduced Flash limits this change. In missions a cool, shadowless backlight catches the edges of armor against darker scenery. The underwater light bands and cave haze blend across region boundaries behind the playable plane. Reduced Motion stops the underwater drift.

Rain darkens exposed metal and breaks the nearby fixture colors into reflective streaks. `SurfaceArt.gdshader` uses the positions and colors of the eight pooled lights to approximate these highlights. The two bottom panels show the same paused frame with the wet finish off and on. To rebuild the sheet, run `ShipSmoke.gd`, `EnvironmentSmoke.gd` and `WeatherSmoke.gd` sequentially in a 16:9 window, then run `python tools/EnvironmentGallery.py`.

![Industrial streetlamp and cave crystals with local lights disabled and enabled](art/LightingComparison.jpg)

The left column keeps the emissive lenses visible while disabling their light on surrounding surfaces. Both columns use the same planet lighting.

`scripts/world/MissionLighting.cs` sets the sun angle and intensity variation from the destination seed. The planet theme tints the sun: icy blue for Frozen, peach for Derelict, amber for Industrial and warm white for Rocky. The direction stays constant across the route. The sky, ambient color and energy, and sun color and energy blend over transition tiles. Low Visibility retains 65% of ambient energy and 80% of sun energy. Cloud cover and fog raise lamp output by up to 35% and 28% respectively.

| Regions | Lighting direction |
|---|---|
| Industrial, Station, City | Amber work light, muted violet interiors, cool blue streets |
| Jungle, Hills | Green canopy shade and brighter open daylight |
| Desert, Mountain | Strong warm sun and blue-white reflected snow light |
| Underwater, Caves | Dim cyan and violet fill with stronger contrast around local sources |
| Ruins | Warm late sunlight with cooler shadows |

`scripts/world/LightProps.cs` defines six fixtures. Range uses mission pixels. Energy is the base value before pulsing.

| Fixture | Placement | Range | Energy |
|---|---|---:|---:|
| Streetlamp | Braced overhead work lamp, common across biomes | 169 | 8.5 |
| Beacon | Short pulsing marker at the back of the deck | 90 | 4.5 |
| DeckStrip | Front lip; only fixture on crossings, ride events, transitions and long descents | 98 | 4.6 |
| Crystal | Cluster in caves and on mountains | 127 | 5.8 |
| Bloom | Bioluminescent stalks in jungle and underwater | 132 | 6.2 |
| Lantern | Enclosed stone lamp in ruins and desert | 135 | 6.7 |

![Work lamp, beacon, deck strip, luminous bloom, lantern and crystal cluster](art/Fixtures.jpg)

`LightProps.cs` batches cooling fins, braces, cable clips, protective cages and socket caps with the deck. Blooms use clusters of rounded petals and crystals have pointed facets. `LuminousGlass.gdshader` gives curved lenses a bright center and a darker edge. The comparison uses a test camera that looks past foreground obstacles. Run `EnvironmentSmoke.gd` windowed followed by `python tools/EnvironmentGallery.py` to refresh it.

The generator tries four seeded locations per 1,280 px tile and skips gaps and steep grades. Eight reusable `OmniLight3D` nodes light nearby surfaces, fading out 500–680 px horizontally from camera focus. Only the sun casts shadows, so local light can pass through thin structures. Lenses share emissive materials and a mild glow pass. The ship screen keeps its own lighting.

Streetlamps add a tapered translucent beam. Screen-space ambient occlusion darkens contact points around machinery and deck seams. The board's cyan halo and local light brighten with speed and grinding, then fade as the board dissolves. The light reaches 84–108 px depending on speed and illuminates nearby surfaces independently of the eight fixture lights. `EnvironmentSmoke` checks the board's mesh dimensions and animation clock; its ambient comparison disables only the eight fixture lights.

Pickups, breakable salvage, boost and launch pads, grind boosts and respawn beacons have soft, steady halos matching their signal colors. `PlaceholderModels.Halo` uses a shared camera-facing gradient without consuming fixture lights.

### Route signals and patrols

![Raider, scout, trap states, pickups, checkpoint and extraction signals](art/RouteSignals.jpg)

`RouteSignal.cs` reads the mission state through `MissionView3D`. A suppressed trap retracts its three red electrodes and shows a blue bar. Passing a checkpoint raises twin blue beams and reveals a check mark. When `World.CanExtract()` becomes true, the gate shutters disappear and the amber cross changes to three green arrows. A single green light spills onto the surrounding deck. These meshes have no collision.

`PatrolRig.cs` drives the Raider's stride from speed and the gauntlet from its existing attack timer. The scout has counter-rotating propellers. Reduced Motion holds the walking cycle, propellers and pickup rotation still while preserving the melee strike. Scrap has brass gear teeth and a square hub; mineral drops retain their faceted shape and mineral color.

The top row uses a test camera and stationary actors above the route. The remaining rows show the mission checkpoint and gate. Run `RespawnSmoke.gd` windowed at 16:9, then `python -B -c "from tools.CharacterGallery import signal_gallery; signal_gallery()"` to refresh the comparison.

## Ground faces and catwalks

![Catwalk rim, industrial bracing and extractor, jungle rock and cave stairs](art/DeckDetails.jpg)

`scripts/world/DeckFoundations.cs` samples slab boundaries and places the supports and machinery. `DeckRelief.cs` builds shaded triangle meshes for the deck perimeter, rock faces, pipes and fan housings. These details have no hitboxes or rewards. The long downhill runs follow their sampled curve and have solid ground instead of columns.

| Location | Detail inventory |
|---|---|
| Industrial, Station, City | `BayFrames` uprights, socketed braces, lower beams and hooded intakes. `FoundationRelief` round pipes with collars and deep extractor housings with eight fixed blades on larger bays. |
| Jungle, Hills | Faceted rock with green upper ledges |
| Mountain, Underwater, Caves | Fractured stone with projecting faces, irregular joints and deep bevels; mountain courses are tallest |
| Desert | Shallow sandstone courses |
| Ruins | Regular cut blocks with narrow chamfered joints |
| Deck edge | `PlatformLip` wraps the 44 px deck with a raised rear edge, chamfered front overhang extending 11 px beyond the slab, accent stripe, recessed web and lower flange. Each stair tread has its own lip. |
| Deck hardware | `DeckHardware` panel seams, grip grooves, projecting clamps and square fasteners. Gap markers sit forward of the clamps. |
| Support columns | Solid fluted pier, open lattice truss or central pipe. Shared caps follow the slab underside, with knee braces, collar bands and colored fasteners. Short upper-platform legs stop on the lower deck. |

## Shared structures and interactions

| ID or family | Visual and behavior |
|---|---|
| Service ledge | Short shelf and upright for foreground clusters. |
| `Crate` | Paired gold straps, reinforced corners and a diamond latch on a biome-tinted case. |
| `Scrap` | Angled salvage pieces on a gold-striped tray. Decorative `Form.Scrap` lacks the gold stripe. |
| `MineralPatch` | Three cyan crystals on a rock base. |
| `Girder` / `Pipe` | Flanged beam / conduit with repeating collars. |
| `Cable` / `Stone` / `Neon` | Twin strands / jointed parapet / illuminated channel. |
| `Wall` / `Ledge` | Three courses of staggered masonry or a projecting shelf with diagonal brackets. High wall lines use ledges. |
| `IceShelf` | Mountain shelf with hanging icicles. |
| `Rope` / `Vine` | Wrapped strands with weighted tails or trailing leaves. Suspended crossings use vines in Jungle, Hills and Underwater, rope elsewhere. |
| `SteepRampDesc45` | Existing 1,280 px catwalk: 300 px total drop, eased shoulders, central 256 px run and 256.32 px fall (~45°). Eligible outside the opening mission when accumulated elevation is ≤ 0. |
| `SteepRampAsc45` | Mirrored 300 px climb; eligible outside the opening mission when accumulated elevation is ≥ 0. |
| Stair treatment | Roughly one in three eligible steep sections gets 16 visible treads, 16 px each. Continuous collision and rail miters keep the ride smooth. |
| Interaction markers | Green forward chevrons on boost and grind pads, gold upward chevrons on launch pads, capped shock spikes, respawn beacon, extraction gate, transition, event and lockdown markers. |

![Crate, scrap and ore before and after collection, with the three directional pads below](art/Salvage.jpg)

`LootProp` owns breakage, collection and rewards. `SalvageModel` follows the existing fragment positions, spin and fade for six crate slats, eight scrap pieces or five ore chips. Reduced Motion hides the debris. The glowing drops remain collectible. A scrap pile carries the same toothed gear as its drops. A mineral patch shows the primary and secondary colors in its crystal cluster. The comparison uses a test camera above the track; the drops vary with each run.

All ten grind surfaces use `GrindRail` nodes and a gold contact strip. The wall faces and hanging details are scenery; only the marked edge catches the board. `Ravine` and `CableCrossing` use eight linked sloping spans between flat approaches. The rider follows the 88 px or 56 px dip respectively, with the pickup above the low point.

### Grind segments

Each standard mission gets one of the following eight layouts. It uses a spare terrain slot after the regional profile or takes the late traversal slot. The introductory mission keeps its training sequence. Every layout has a continuous lower deck and a mineral on the elevated route.

| Layout | Grind route |
|---|---|
| Wall Run | Four parapets step up over a terraced deck and back down. |
| Ledge Transfer | Four alternating high and low shelves above a shallow basin. |
| Suspension Bridge | Three independent sagging lines with a raised central span. |
| Crumbling Crossing | Three worn platforms, each with its own collapse timer. |
| Frozen Descent | Four ice shelves above a 180 px descent in the mountains. |
| Canopy Run | Two low vines overlap a high central vine in jungle, hills or underwater. |
| Split Path | Three worn upper platforms above a second grind line following the bowl. |
| Collapsed Viaduct | Wall, pipe and girder fragments lead to the far parapet. |

Authored surfaces take priority over the ordinary biome pool. Biome details follow the grindable edge: striped industrial plates, station latches, jungle leaves, meadow flowers, desert wraps, mountain icicles, underwater coral, cave crystals, ruin inlays and city light bars. Suspended spans use vines in the jungle, hills and underwater and wrapped rope elsewhere.

## Dynamic passages

After the opening mission, `MissionRoute.AddPassages` fills up to two ordinary terrain slots per ride. It leaves at least two segments between passages and keeps the long descent, events, crossings and grinding challenges intact. `PassageTile` owns the collision surfaces and rider transfers. `PassageModels` renders them in the mission view.

| Passage | How to ride it |
| --- | --- |
| Falls | Coast off a 360 px cliff, land below the cascade, then ride a steep 210 px descent. Release directional input in the air to avoid spinning. Desert cliffs spill sand and industrial cliffs spill coolant. |
| Freight lift | Roll onto the striped platform. It carries the rider up 260 px and returns after unloading. |
| Gravity inverter | Enter the arrows on the ground. The field flips the rider during a guided ascent and releases them upright with an upward and forward boost. |
| Phase gate | Ride through the lower ring for an immediate one-way transfer to the upper ring. |
| Trapdoor | Jump the striped panel to stay above, or ride onto it to open a lower route with a mineral pickup. Stations and factories hide a depot; other biomes hide a crystal cave. Both routes rejoin before the exit. |

## Verification and replacement

Run from the project root with Godot 4.6.3 .NET. Run smoke scripts sequentially because they share a test save.

```sh
dotnet build
godot --headless --script res://tools/RouteSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --script res://tools/PassageSmoke.gd -- --mission-smoke
godot --windowed --script res://tools/EnvironmentSmoke.gd -- --mission-smoke
godot --headless --fixed-fps 60 --script res://tools/WeatherSmoke.gd -- --mission-smoke
godot --windowed --fixed-fps 60 --script res://tools/WeatherSmoke.gd -- --mission-smoke
python tools/EnvironmentGallery.py
```

`RouteSmoke` checks 1,000 routes, deck seams, rail links and mission scenarios. `EnvironmentSmoke` builds a synthetic 40-tile gallery with flat, shallow, descending and ascending samples per biome. It checks both stair treatments, rider location and continuous floor contact through a descent and climb. The windowed run saves `user://smoke-environment-00-0.png` through `09-3.png`. The gallery script uses Pillow and the Windows Godot save path. Neighboring landmarks can appear at biome boundaries.

`CrossingSmoke` also rides a worn ravine rope through collapse and repair. Outside the guaranteed worn platforms, optional lines have an 18% seeded chance of wear, excluding the start, gap crossings and event tiles. A gold lip over pulsing red stripes marks a worn line. Grinding adds strain across all connected spans and repeat landings. After 1.1 seconds of total contact the line drops, then returns after four seconds with its wear timer reset.

Replace silhouettes in `Scenery.Draw` using the same bottom pivot and nominal 100-unit height. Keep gameplay shapes in `BuildGrindSurface` and `BuildBreakable` aligned with their 2D owners. Far silhouettes and collision-backed deck rendering live in `PlaceholderModels.cs`; `MissionView3D.cs` updates parallax and motion.
