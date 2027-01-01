# Mission environment inventory

This is the active art and level guide for the [3D game](../README.md). The mission view and crew deck share the articulated rider and energy board. The [2D prop catalog](PROP_CATALOG.md) is historical reference.

## Building for the ride camera

Use `MissionView3D.Point`'s mapping `(x, y) → (x, -y, z)` when matching meshes to simulation coordinates. Preserve the ride surface and board pivot through slope changes. Place decoration at its world depth and keep the route, warning cues and rewards readable through the tilted perspective camera. Verify ship and mission poses with the shared `RiderModel`.

`MissionRoute` chooses segment types. `TileLevelGenerator` places the gameplay surfaces. Pair `PassageTile` transfers with `PassageModels` visuals, and use the same samples for `DownhillRun` collision and deck relief. Check that moving platforms, broken lines and their replacements appear at the positions where the rider can actually interact. For role-specific trick cues, see the [combat playtest](GAMEPLAY_REVIEW.md#trick-combat-and-loot).

![3D rider, energy board, biome lighting and crew deck](art/RidePreview.jpg)

[Compare Ren, the inventory and passing ships](art/EquipmentReview.jpg). Look for the sunset between the ridges in Ren’s visor, the inset parcel on the chest and the two vents on the pack. The ship and mission rows show how much of each fitting you can still see at play distance. [Compare minerals and quality](art/EquipmentFinishes.jpg) or [watch a full rotation](art/EquipmentTurntable.webp).

[Before and after the 3D art pass](art/ArtReview.jpg). Follow the skyline reflection across Ren’s visor, then check the enemy lenses, guardian drives, cargo fasteners, route signals, regional plants and wildlife. The last three pairs show the crew deck, hillside and Verdant rail at the gameplay camera angle. Both columns use the same crops.

[Compare the scenery and ship with `91fd634`](art/WorldComparison.jpg). The first five rows show the same close-up views in the original ten regions. Below them are the three passing ships, four pier designs, the Hills skyline, two descents, breakable salvage and the crew deck. Check the warning lights and the amber grind line at riding distance.

[Earlier comparison with `000da79`](art/BeforeAfter.jpg). Look below the flat hill track for the continuous rock face and behind the snowy descent for the base of the peaks.

### Title and opening shots

![The title, Ren waking under the ore lift, the Iron Vow attack, the hoverboard repair and Iva’s knock signal](art/Opening.jpg)

`OverdriveMenu` frames Ren against a striped sunset on the title screen. The cyan streamers taper away from the hover rings. Pause keeps the right side of the ship or mission in view. `MenuArt.Sunset` also backs Ren in settings and inventory. `GameUi.PortraitView` uses its own camera and lights. Title art renders once. The visible inventory portrait turns at up to 24 frames per second, with a still pose under Reduced Motion. In **3D view**, the twelve marks around the nebula match the 30° controls. The stand stays fixed while the viewport redraws the turning item.

The [Overdrive interface](art/Overdrive.jpg) uses a 960×540 logical canvas. `GameUi` shares the fonts, palette, focus styles, angular frames and segmented meters across stations, equipment, results and the HUD. `EquipmentArt` supplies the mineral colors, module symbols and quality markers. `GameUi.FollowInput` updates open screens when the player changes devices or remaps a control. Standard buttons still handle navigation and activation, including those with custom faces.

`OpeningSequence` shows Shaft Nine before and after the raid. The Hangar mining ship passes behind Ren as an Iron Vow warship and a Storm Carrier enter from the right. Keep the carrier’s raised wingtip and drop tubes inside its portrait. `LiftBeam` draws the striped hoist and its two pivots in the flashback and wreck. Match its bent piston and diagonal beam to the scenery behind the start of the ride in `MineYard.LiftFrame`. The two amber leg coils beside the rock drill reappear under Ren’s skateboard and turn cyan as the board powers up.

`RiderModel.MinePortrait` renders Ren and the skateboard separately. `FirstHover` positions the rings between the hip jets and the approaching board. In the final shot, the trace follows the four intervals in `GameAudio.KnockIntervals`, even with sound muted. **Steady camera and reduce motion** shows the complete trace from the start. **Reduce impact flashes** removes the expanding signal rings.

To refresh the image, run `MenuSmoke.gd` windowed at 60 fixed FPS with `-- --mission-smoke --menu-preview --1080p`, then `python -B -c "from tools.CharacterGallery import opening_gallery; opening_gallery()"`. The test restores the requested window size after applying display settings. Use `--540p` to check the same shots in the smallest window.

The [playable mine](GAMEPLAY_REVIEW.md#shaft-nine) uses eight stretches in `MissionRoute.Mine()`. An ore line crosses a shallow bowl in Caves. The **LOADING YARD** sign marks the change to Industrial, with a rideable wall, a hidden sky rail, rising ledges, a checkpoint and two pads. `MineYard` anchors the lift wheels, shaft sign, empty charging bays, recorder and berth to the deck heights. These props have no collisions. The green gate reuses the checkpoint beam at Ren’s crossing height and transfers him directly to the ship. Reduced Motion makes the transfer immediate.

[View the ride from Shaft Nine to the Bridge](art/ShaftNine.jpg). To refresh the gallery, run `PrologueSmoke.gd` windowed at 60 fixed FPS with `-- --mission-smoke --campaign --540p`, then `python -B -c "from tools.CharacterGallery import mine_gallery; mine_gallery()"`.

### Crew deck equipment

![The Bridge and a ride to the Hangar, all five bays, upgrade meters and mining ship states](art/ShipStations.jpg)

[Watch the ride from Foundry to Hangar](art/DeckTour.webp). The deck spans 1,280 simulation units. Bulkheads divide it into five 256-unit bays. A tilted perspective camera tracks the rider, with the planet, yard, stars and passing tug moving at different rates beyond the windows. The overhead practice rail and floor share the mission rider and board pivots.

[Compare the five stations](art/DeckReview.jpg) or [watch the machinery up close](art/DeckMachinery.webp). `ShipDeck.Bays.cs` builds the moving tools on the left of each stop. `ShipDeck.Equipment.cs` builds the displays on the right. Both are collision-free.

| Station | Working mechanism | Display |
| --- | --- | --- |
| Foundry | The tap feeds a copper crucible. Its pressure needle follows the first tank. | Three sight glasses share `FoundryGlass.gdshader`. The liquid rises from the bottom fitting, with a curved highlight, bubbles and fixed brass scales. |
| Augments | Welding heads spark at the corners of a chip held in a vise. | A toothed gear turns between two clamps. Unlocking the workshop brings it to full size. |
| Bridge | A two-tone pointer rocks over a graduated radar dial. | `StarChart.gdshader` draws land, coastlines, grid and atmosphere. A little satellite follows the tilted orbit. |
| Systems | Two banks of coils arc across a rotating Umbra crystal. | A scanner crosses the hub. The five-step meters show hull on the left and ollie on the right. The first three armor and reactor levels each add a fitting outside their respective meters. |
| Hangar | A sling lifts a courier case between two rows of lights. | The mining ship grows with upgrades. Three arrows replace it on expedition. Three canisters appear below the ship on return and clear on collection. The prompt shows the actual yield. |

`StationSignal.gdshader` projects the effects onto the working faces as the camera passes. Each bay shares one material between its effect and floor pad. A separate strip draws the route to the selected station. The floor uses four repeating meshes. Only the grates receive the board’s contact shadow. The sign, console title and [deck plan](GAMEPLAY_REVIEW.md#crew-deck) share an icon from `EquipmentArt.Stations.cs`.

The mechanics’ lenses, aerials and hinged arms turn with the housing. The torch swings on the `Tool` pivot. The three cases that unload after a mission share one mesh with latches and a courier badge.

[Watch the mining ship turn](art/Drillship.webp) or [compare the fleet before and after](art/FleetReview.jpg). `ShipModels` caches the intact hull, wreck and auger. The Hangar, expedition preview and opening raid share the intact hull. Look for the **09** stencil on both service covers, a divided windscreen and two recessed engine bells. `ArmorDetails.Turned` sweeps a profile around the X axis. Advancing and tapering the profile produces the three turns of the auger. Only the cutter turns inside the collar in the Hangar. The orbital and story wrecks have exposed pipes, a bent shaft and scorched paint.

Reduced Motion holds the machinery and tug still, widens the view and removes vertical camera travel. Reduced Flash dims station lighting and holds the animated light patterns and tank bubbles still. Either option skips the arrival sweep.

#### Crew deck captures

Run the scripts sequentially with `--windowed --fixed-fps 60 --script res://tools/<name>.gd -- --mission-smoke --survey-seed=731 --1080p`. The default is the full-kit test fixture.

- Run `ShipSmoke` and `DeckStudy` with `--motion` to record the ride and five close-ups. Then run `python -B -c "from tools.CharacterGallery import ship_playback, bench_playback; ship_playback(); bench_playback()"`. Both clips play at normal speed, 30 frames per second. Only `DeckStudy` uses a close-up camera.
- For matching deck stills, run `ShipSmoke` and `DeckStudy` **without** `--motion` on each build. Use the same `DeckStudy` lens for both and each build’s own `ShipSmoke` checks. Save the first set of `user://smoke-*.png` files in `_staging/before/` before the second run. Run `python -B -c "from tools.CharacterGallery import deck_review; deck_review('_staging/before')"`.
- For the last row of the station gallery, run `DeckStudy` twice more. `--campaign` loads the staged exploration save with hull and mining ship at level three and ollie at zero. `--refit` uses an in-memory test fixture with full meters and returned cargo at maximum ship size. After the close-ups, it checks the ship and cargo with the riding camera at 1080p, then resizes the window to 540p and repeats. Each check samples five swings to cover the full cycle of vertical and sideways motion. Run `python -B -c "from tools.CharacterGallery import ship_gallery; ship_gallery(upgrades=True)"`. Calling `ship_gallery()` alone uses only `ShipSmoke` captures. Use [the separate timing run](GAMEPLAY_REVIEW.md#crew-deck-at-1080p) for performance.

For the [fleet comparison](art/FleetReview.jpg), keep each build’s `FleetStudy`, `ShipSmoke`, `CampaignSmoke --campaign`, `MenuSmoke --menu-preview` and `EnvironmentSmoke` stills. Save the earlier set under `_staging/before/`, then run `python -B -c "from tools.CharacterGallery import fleet_review; fleet_review('_staging/before')"`.

`FleetStudy --motion` renders eight inspection views and 144 frames of the turning ship. The inspection stand and faster cutter speed are for the gallery. Run `python -B -c "from tools.CharacterGallery import fleet_playback; fleet_playback()"` for the [six-second loop](art/Drillship.webp).

#### Returning crew and destination previews

`GuardianSequence` stages each sector’s final transmission in a separate viewport over the settled results. The six shots use the freight hold, two damaged tugs, Iva’s tow cable, Pa’s workbench, the lift plans and the family charging table. Reduced Motion holds a composed still. [View the six scenes, results and crew deck (ending spoilers)](art/Homecoming.jpg).

`MinerModel` supplies the same miners on both sides of the return trip. The survey antenna and magnifier identify Iva at the Bridge. The welding mask belongs to Pa at the Foundry, and Ma wears a lift lamp at the Hangar. `ShipDeck.Crew` derives the occupied consoles from completed guardians, including the one just defeated. The mechanics pass behind the newly staffed consoles. These models have no collision or interaction areas.

![Bridge previews of a frozen planet, rocky planet, abandoned ship and abandoned station](art/Destinations.jpg)

`OrbitPreview` reuses two planet views, a damaged mining ship, a station docking ring, an asteroid cluster and a warship for each fleet. The orbital map and both Hangar views use the same `ChartSeed` and mineral palette. The main mineral tints the highlands, the secondary tints the coasts and a third deposit, when present, colors the summits. Barren planets keep their cratered surface. Rocky, barren and derelict planets have a small companion. The Hangar previews follow independent selections. Their orbit markers identify the expedition’s main mineral and the drill’s secondary mineral.

The points and labels are selectable together. Ship and station charts place the four landing labels at the corners to keep the hull visible. Filled points mark visits, segmented rims track saved stages and mint checks mark cleared areas. The guardian signal appears at the center of the sector's first discovery after 20 area clears. The scanner, planet outside the ship, rings, atmosphere and reflected light change color with sector travel.

`CampaignSmoke.gd` ends with four test sites in memory. It checks preview reuse on the Bridge, independent Hangar selections and that browsing leaves the saved campaign unchanged. To refresh the previews, run it windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --1080p`, then `python -B -c "from tools.CharacterGallery import destination_gallery; destination_gallery()"`.

### Rider and track visuals

[Before and after](art/VisualComparison.jpg) · [Rail debris, mineral drives, arrival, extraction and guardian camera views](art/VisualDetails.jpg)

To refresh these sheets, run `TechniqueSmoke`, `RidingSmoke`, `PassageSmoke`, `CrossingSmoke`, `GearSmoke` and `SectorSmoke` sequentially in a window at `--fixed-fps 60` with `-- --mission-smoke --1080p`. Add `--campaign` to Gear and Sector. Run Sector after any Route test because they share a few filenames. The comparison pairs the same actions and phases; scenery can vary between runs. Add `--survey-seed=731` to both runs for a repeatable discovery sequence.

```sh
python -B -c "from tools.CharacterGallery import visual_details, gear_gallery, guardian_gallery; visual_details(); gear_gallery(); guardian_gallery()"
```

For a comparison across builds, save the earlier `user://smoke-*.png` captures in `_staging/visual-before/` before repeating the runs. Include the earlier `assets/materials/Surfaces.png` in the same folder to compare the four unlit texture samples. Then run `python -B -c "from tools.CharacterGallery import visual_comparison; visual_comparison('_staging/visual-before')"` with Pillow installed.

For the README preview, also capture `ShipSmoke` and `EnvironmentSmoke`, then run `python -B -c "from tools.CharacterGallery import ride_preview; ride_preview()"`. The preview shows the equipped inventory from Gear, Glass Fang from Sector, the industrial descent and the crew deck.

During an [orbital landing](art/OrbitalArrival.webp), streaks descend from beyond the top of the frame. `MissionView3D.Transfer.cs` anchors the beam to the starting tile and tilts the landing ring to match the deck. Ren can ride away immediately. The shaft closes by 1.07 seconds and the last light on the deck fades by 1.35 seconds. On a [first visit](art/Reveals.webp), the view starts at 498 px high and settles to the usual 400 px. A second light sweeps ahead in the main mineral’s color. Retries and exits use a smaller 45 px change in view height.

At [extraction](art/OrbitalTransfer.webp), the beam, deck ring and central light run backwards. The ring sits on the deck below the crossing point, even if Ren jumps through the gate. The arch sits on the far lip so the beam stays visible across the header. The controller stops at the crossing point. In the last 0.38 seconds, `RiderModel.LiftOff` raises Ren and the board together. The mission has already settled and you can go straight to results. Shaft Nine, Practice and races skip these orbital transfers.

Reduced Flash dims the beam and removes its moving pulse and temporary light. Reduced Motion hides both transfers and skips the zoom and guardian introduction pan. The standard camera briefly frames both combatants on entering a guardian arena. Both views leave room for the Crown’s raised diadem.

For the [second comparison](art/LandingReview.jpg), capture `GearSmoke --campaign`, `RidingSmoke`, `RespawnSmoke` and `SalvageSmoke --campaign` on both builds, using the settings above. Keep `smoke-salvage-ride.png` from the campaign for the moving gantry. For the mineral row, run `SalvageSmoke` with the full test kit and keep its `smoke-mineral-ride.png`. The two salvage runs reuse filenames, so save the gantry shot separately and restore it after the second run.

For the [two arrivals side by side](art/ArrivalComparison.webp), record `GearSmoke --campaign --arrival` with the same input timing on both builds. The rider starts moving at 0.5 seconds. Save the earlier build’s `user://smoke-*.png` files in `_staging/landing-before/`. After capturing the current build, run `python -B -c "from tools.CharacterGallery import landing_review, arrival_playback; landing_review('_staging/landing-before'); arrival_playback('_staging/landing-before')"`.

For the [extraction comparison](art/ExtractionComparison.webp) and [third art pass](art/ExtractionReview.jpg), run `SectorSmoke --campaign --extraction` and `EnvironmentSmoke --cables` sequentially at `--fixed-fps 60` with `-- --mission-smoke --1080p --survey-seed=731`. Keep the original captures in `_staging/third-pass/before/`. [Orbital Transfer](art/OrbitalTransfer.webp) pairs the first gate crossing with the following landing. The test leaves the controls alone and hides the HUD during that landing. The cable camera keeps the riding pitch and frames both supports of each line.

```sh
python -B -c "from tools.CharacterGallery import extraction_review, extraction_playback, playback; old='_staging/third-pass/before'; extraction_review(old); extraction_playback(old); playback('cable','CableLines',['Industrial   /   Freight','Mountain   /   Gondolas','City   /   Sky trams'],[54,54,54])"
```

In missions Ren looks toward enemies within 300 px ahead, favoring those winding up attacks. The glance eases out during flips, grabs and recovery. It only changes the helmet pose and is captured in race replays. Watch the Siege Walker’s feet alternate as it walks and spread as the mortar charges.

Grass, ferns and kelp at the track edge bend in the direction of the passing board or the moving enemy nearest the camera center. Speed controls the bend, and heavier enemies disturb a wider patch. Roots stay fixed. Reduced Motion disables this effect and the rider’s glances.

`RiderModel.cs` follows the controller's body and board transforms. Ren’s chest turns about 22° toward the camera at rest, while the helmet faces down the route. The arms share a shoulder line and bend equally at rest. The riding pose supplies the forward reach, counterbalance and tuck. Keep the shoulder mounts mirrored in torso space so a turn never exposes a staggered joint. Both arms share one bearing mesh. Check the guard from above and behind: the cap should sit under the guard, the **09** should remain visible from the front and the mineral plates should fit over the bearing.

**Changing direction:** [Watch both turns at quarter speed](art/Turning.webp) or [compare five frames](art/Turning.jpg). On the ship and in missions Ren turns through the front view in 0.20 seconds. The helmet leads, the torso dips and the arms counterbalance. Stopping preserves the last stance. Reversing again midway retraces the same arc. Reduced Motion applies the destination pose immediately.

`FacingTurn` tracks the requested direction and the rendered angle separately. Build the turn around the rider’s local upright so slopes and airborne rotations carry the entire pose. Steering, collision and attack timing stay on the simulation clock. The board keeps its own pivot. During a held grab the fingers stay on the original contact points even if Ren turns around. Recovery uses the impact direction for the hand plant. The race ghost replays the recorded pose directly.

`RiderModel.PoseRide` compresses the torso under charge, stretches it on release and tucks the arms at speed. A marginal landing uses the signed fraction of the landing tolerance for a recovery swing. A perfect landing gets a short snap and two gold strokes along the floor tangent. On the ship Ren checks the board and glove and surveys the bay. During a grind, larger balance errors draw wider, faster corrections.

`EnergyBoard.gdshader` runs on a curved mesh with extra cross-sections at the nose and tail. `RiderModel.BuildDeck` caches the mesh and grind clearance samples together. `GripPoint` follows the same profile. The stock board has cool white glass with a narrow seam around each tip. Look for the two conductors forking around the seal on the underside and the equipped mineral color in the graphite inserts. Three thin hover rings follow the nozzle and board. Check the dark lower edge against a glowing rail.

`PlaceholderModels.FreightCase` supplies the ship cargo and the smaller Courier case mounted on Ren’s pack. Check the five cyan lenses from both sides during turns. `World` updates them on hull hits, including the one that destroys the rider. Respawning preserves the remaining tip.

`ForkSign` stands behind the deck before the first suspended span of a cache fork. The upper arrow pairs the secondary mineral with scrap; the lower arrow shows the primary mineral. The symbols and arrows turn off when either cache is taken. Check the sign just beyond a Relay finish with riding lessons disabled.

The rim on painted armor broadens in shadow and narrows against bright skies. On a luminous grind, look for the dark lower edge of the board and a short contact shadow across the inlay. `RailCap.gdshader` samples the board span and grind height in world space so the shadow can straddle a joint. The light, shadow and board runner leave the grind pivot and rail height unchanged.

**[Rider gear](RIDER_GEAR.md):** Ren starts in gray armor with a black visor and a white board and hover beam. `RiderModel.Gear.cs` fits a brow, chest frame, shoulder plates and jet housings by mineral and quality. The board changes curvature, conductor pattern, glow, exhaust and wake. Keep paint and sky reflections local to each rider. The inventory preview, live rider and ghost share geometry. Preserve bare metal, ivory accents and status lamps. Some older gallery images show Ren's earlier colors. [Compare the current rider and drop models](art/RiderGear.jpg).

`PlaceholderModels.GearDrop` builds three collision-free silhouettes. A board drop uses the same mesh and energy pattern as its inventory preview. Ejected boards keep the profile and paint they had at separation. The first eligible defeat reveals the rolled bonus cargo. `PickupModel.Reveal` holds it above the moving pack, then draws it into the pack. `CombatFeedback.Drops` projects a separate label for each trick, rider piece and loose part, including its minerals and [level diamond](GAMEPLAY_REVIEW.md#reading-item-icons). Labels move beside Ren at extraction or when a jump leaves too little room overhead. The campaign handles settlement even with no visible pickup.

`RiderModel.Gear` caches fittings by mount, mineral and trim. Worn gear and detached pieces share the fin angles, edging, lens mesh and glass shader. `ArmorDetails.TrimmedPlate` tapers the sides of a plate and adds the metal edge and seal to the same mesh. The visor’s double glint follows the head. Only one side of the curved lens catches the sun, and the disc fades at a distance.

`PlaceholderModels.ModuleCase` places a cut mineral in each occupied socket. Read **Start → During → Complete** from either face. A loose part sits inside a brass bezel. Count the pins along the top or bottom edge, from one for Common to six for Unique. Keep the case rails, socket housings and minerals directly under `PickupModel` so one collection scan reaches every part.

Once a reward finishes turning, `PickupModel.Absorb` measures its meshes along the camera’s vertical axis, excluding the halo. The 0.22-second scan covers that range plus three pixels at either end for the uneven dissolve edge. Check the tips of the fins and the underside of the board. Ore and scrap keep their original scan range.

`FloatDeck` uses damped springs for travel, pitch and roll. Acceleration slides the deck and turns the nose slightly. Takeoff, vertical speed, gravity and steering change the angle in flight. The floor probe eases the board back to its pivot before touchdown. Grabs and flips reset the springs and blend out the last offset over 95 ms or until the grip closes. Grinds, recovery, death and Reduced Motion clear the offset immediately. Collision and landing checks use the controller.

The [half-speed movement clips](art/MovementPlayback.webp) show a free jump, two hits on a raider, a Briar Hare pounce and a Pursuit Dart dive. Run `MotionSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --1080p --motion`, then `python -B -c "from tools.CharacterGallery import flight_playback, turn_gallery; flight_playback(); turn_gallery()"`. The turn comparison records every frame with a close-up camera. The test moves the rider across each enemy to trigger a change of facing.

When Ren spins head-first toward a floor, `PoseClearance` checks the last 54 pixels beneath the controller. The rider and board meshes move up together to keep the helmet visible until recovery. Ghost recordings, the shield and the board trail use that pose. Collision, damage and landing checks still use the controller. `PassageSmoke` checks the inverted descent into the trapdoor chamber.

`VistaModels.cs` batches the middle-distance scenery by mesh shape. `SurfaceArt.gdshader` projects pigment, relief and fine grayscale grain onto the deck and foundation faces in world coordinates. `RailCap.gdshader` uses local distance so the highlights follow the rails through inclines. The moving glints, projected light cones and board light have no collision geometry.

The cliff material mixes two rotated scales of stone grain. Hills and jungle have moss, desert rocks have warm sediment bands and ice has narrow bright seams. Frost softens the glare on sunlit ice facets. Tall trackside props sit behind the player. The front row uses short grass and low debris to keep the helmet and attack cues visible.

### Surface textures

The bake cuts directional scores through paint, raises overlapping welds along seams and adds rust, oil streaks and weathered carving edges. The same positions feed pigment, roughness and relief. Machine bays alternate numbered cabinets, paired pipes, doors, manifolds and fans. `LostFreight` reserves space behind eligible decks for a stranded courier shuttle. Later wrecks sit farther into the rubble, with snow or plant growth in suitable regions.

The [pigment sheet](../assets/materials/Surfaces.png) and [relief sheet](../assets/materials/Relief.png) each contain 40 tiles at 256×256. `SurfaceMaps.cs` converts each sheet to RGBA8 once and splits it into repeating layers before building mipmaps, so distant samples stay inside their own material. The two arrays together hold about 26.7 MiB of texels with mipmaps.

Run `python tools/SurfaceTextures.py` with Python, Pillow and NumPy to regenerate both sheets and the [nebula panorama](../assets/materials/Nebula.png) from fixed seeds. The bake samples the height field at three distances, shading recesses and polishing raised edges. It wraps these samples across each tile boundary. Reimport the PNGs in Godot after baking. The game does not require Python.

| Row | Left | Center left | Center right | Right |
| --- | --- | --- | --- | --- |
| 1 | Brushed alloy | Enamel | Access panels | Deck grating |
| 2 | Rail | Carbon weave | Oxidized copper | Basalt |
| 3 | Sandstone | Cut stone | Glacial ice | Moss |
| 4 | Reef | Leaf | Bark | Crystal |
| 5 | Scales | Woven canvas | Stamped armor | Metal inlay |
| 6 | Overlapping leaves | Lichen | Knotted timber | Braided fiber |
| 7 | Lacquered chitin | Veined membrane | Spotted mushroom cap | Banded nacre |
| 8 | Cargo bulkhead | Radiator | Solar cells | Carved sun frieze |
| 9 | Rock fissures | Folded frond | Quartz growth bands | Coral cups |
| 10 | Hull cladding | Exhaust heat shield | Diamond plate | Quilted insulation |

Keep the layer order aligned with `FinishMap`. `SurfaceMaps.gdshaderinc` reads normal X and Y from red and green, and roughness from blue. The pigment sheet modulates the existing palette. Cliff textures follow world coordinates; armor and grind surfaces use local coordinates. Opaque scenery packs the layer index into the low six bits of instance color alpha. Bit 6 lights details such as furnace slots and mushroom gills; bit 7 paints hazard stripes. Instance custom data remains available for plant motion. `ArmorDetails` uses vertex alpha so the fittings on one joint can combine alloy, carbon, copper and paint in a single draw. Glass, board energy, warnings and effects keep their own shaders.

The combat shaders share a repeating 256×256 [effect texture](../assets/materials/EffectFlow.png). Red stores cloud density, green stores turbulence and blue stores fracture seams and facet values. A second 256×256 [damage texture](../assets/materials/ImpactWear.png) stores soot, cracks and exposed metal in the same channel order. Clamp this texture at the edges. `SurfaceMaps` generates mipmaps for both once and treats their channels as data. Regenerate both with `python tools/EffectTextures.py` using the same dependencies as the surface sheets.

### Materials and markings

`Enamel.gdshader` anchors grain, painted bands, vents and large panel seams to each moving part. Use `Hull` for chamfered machinery, `Cowl` for rounded housings and `Plating` for robot shells. `Scenery.tres` switches the same shader to per-instance color and cooler lower faces on batched scenery. Keep these meshes centered with unit dimensions before scaling. Natural trails and cliffs share `SurfaceArt` in world coordinates; ice has a smoother finish. Keep the paired ivory slashes on the deck shoulder, away from the amber grind edge and red hazard lip.

`VistaModels.cs` shares rounded castings, collars and vessels across machinery, piers, rails and the crew deck. `UV2 = (2, 0)` marks the castings; `(2, 1)` marks cylindrical parts with short end caps. The vertex shader limits the bevel length after scaling, so a long beam keeps its full span. `fitted_panel` fits whole repeats of a door, grille, solar array or carving to the part. Leave deck samples, rail miters, moving anchors and collision shapes independent of these finishes.

[Compare the armor and board before and after](art/ArmorComparison.jpg) or see the [earlier rider cleanup](art/RiderComparison.jpg). Ren’s helmet curves back from a low brow over a convex visor. The chest tapers into the waist and the shoulder caps curve around the arm hinges. Keep the ivory stripes, winged parcel, cyan lamps and dark glass readable at riding distance. The visor picks up a double glint and the local skyline as Ren turns.

`Sweep` in `ArmorMesh.cs` builds closed shells from rings of height, radius and horizontal offset. A power of 2 makes a circular section; higher values give the sides a flatter center. The section gradient and profile tangent give each curved wall a continuous normal. Flat caps and recessed muzzle floors keep their own normals. `Enamel.gdshader` blends three local projections of the grain and relief across rounded armor. Look for a continuous reflection around the brow and shoulder as the model turns. Keep the mounting points fixed. The wrist cuff and finger pads travel with their respective joints so the fingers can close around the board.

The [armor markings](../assets/materials/ArmorPrints.png) are 36 masks at 256×256 each. Regenerate them with `python tools/ArmorPrints.py` and Pillow, keeping the order in `PanelPrint`. Reimport the sheet in Godot after baking. Red shades recesses and their rims (128 is neutral), green adds ivory and blue adds brass. `SurfaceMaps` splits and mipmaps the masks once. `PrintPanel` selects a design for each pair of sides, the ends and the top in local coordinates.

The fourth row supplies Ren’s cheek vents, patrol fairings, the guardian drive marking and stitching for the dispatch pouch and field packs. The fifth adds the **09** shoulder number, inset winged parcel, copper traces and socket contacts. Rows six and seven hold the six guardian emblems in campaign order, the gills on the Spore Engine’s caps and the pressure scale. Rows eight and nine carry the moth eyespot, ray fin, petal veins, bell ribs, spotted carapace, barrel sleeve, turbine and sunstone. The hardware shader uses the same sheet for cheek guards, hinges, sensor bezels, Bridge medals, dials and the sunstones on masks and idols. Apply markings over the gear color, then add grain, wear and battle damage.

### 3D model prompts and review

Include this direction in art prompts for riders, mobs, guardians, equipment, pickups, vehicles, wildlife and props:

> Show the same model from both sides, the front, the back, above and below. Give it a clear silhouette at riding distance. Build closed volumes with believable thickness and gently beveled edges. Align matching joints at rest, then turn the body and pose the limbs to show movement. Seat lenses, hinges, handles and moving parts in their housings. Carry the materials around corners. Paint insignia, stripes and fine grille slots directly on the surface. Keep the finish subtle, with no floating strips, loose polygon highlights or piles of tiny plates. Leave status lights and attack warnings easy to read.

`ArmorDetails` combines convex plates, braces and hinges on a rigid joint. For two matching faces, use `paired:true` and supply the positive Z face and its depth. A profile reaching the centerline becomes one solid. For separate Z-symmetric fittings, `PairAcrossHull` keeps both in one mesh with the origin on the positive Z fitting. Use it before posing, with local Z parallel to the joint's Z axis. `MobShell.Muzzle` chooses the port facing the camera. Give independently moving parts, such as the raider’s two gauntlets, separate pivots.

`ArmorDetails.Panel` maps a design onto the face, leaving the bevel and walls clear. Keep `Mark` in sync with `Hardware.gdshader`. Use `Enamel.gdshader` instance parameters for markings that wrap around curved surfaces. Inspect each pose for gaps, flickering paint, exposed seams and parts cutting through a neighboring joint.

[Model turntable: six views of each sample](art/ModelTurntable.jpg). The test freezes the mission rigs, hides screen-facing effects and captures eight headings plus views from above and below. The four sets cover all 19 mob bodies; Ren, patrols and six guardians; breakable cargo, drops and a shock trap; and the gate, checkpoint, illuminated prop and three pad types. Compare each model within its row; the close-ups use different scales. Run the following after `dotnet build`, then check a moving pose in a windowed mission:

```sh
godot --windowed --fixed-fps 60 --script res://tools/ModelTurntable.gd -- --mission-smoke --1080p
python -B -c "from tools.CharacterGallery import turntable_gallery; turntable_gallery()"
```

For the [close-up comparison](art/ArmorComparison.jpg), run `GearSmoke.gd` with `--campaign` and `ModelTurntable.gd` with `--closeup`, both windowed with `--fixed-fps 60` and `-- --mission-smoke --1080p`. Save the first build’s `user://smoke-gear-title.png` and `user://smoke-turn-{armor,guns,shells}-*.png` under `_staging/before/`. Repeat both runs on the new build, then run `python -B -c "from tools.CharacterGallery import armor_comparison; armor_comparison('_staging/before')"`. The side-by-side views use the same poses, angles and lights in both columns.

For the [equipment comparison](art/EquipmentReview.jpg), run the following fixtures sequentially in a window. Use `--fixed-fps 60 --script res://tools/<name>.gd -- --mission-smoke --1080p --survey-seed=731` and append the listed options. Use each build’s own fixtures and save the first build’s `user://smoke-*.png` files under `_staging/gear-before/` before repeating the runs. Both builds need the `--equipment` fixture.

| Fixture | Extra options |
|---|---|
| `GearSmoke` | `--campaign` |
| `ModelTurntable` | `--closeup`, then a separate run with `--equipment` |
| `ArcadeSmoke` | `--campaign --sprint-date=2026-12-28` |
| `EnvironmentSmoke` | None |

On the current build also run `ModelTurntable` with `--equipment --grades` and `--equipment --motion` separately. These test-only samples leave the campaign inventory alone. The [rotation](art/EquipmentTurntable.webp) uses 120 angles at 30 frames per second. The upper row shows Azure gear; the lower row shows a starter case, a three-chip case and a loose Cinder part.

```sh
python -B -c "from tools.CharacterGallery import equipment_review, equipment_gallery, equipment_playback, gear_gallery; equipment_review('_staging/gear-before'); equipment_gallery(); equipment_playback(); gear_gallery()"
python -B tools/EnvironmentGallery.py --traffic-only
```

For the [full art comparison](art/ArtReview.jpg), run `GearSmoke --campaign`, `ModelTurntable --closeup`, `ModelTurntable`, `EnvironmentSmoke --props`, `WildlifeSmoke`, `ShipSmoke` and `MineralRailSmoke --campaign`. Run the tests sequentially with the same window and frame settings and `--survey-seed=731`. Copy the first set of `user://smoke-*.png` files to `_staging/before/` before running the second build. Then run `python -B -c "from tools.CharacterGallery import art_review; art_review('_staging/before')"`. The two model galleries use orthographic cameras to keep the outer samples at the same scale as the center.

### Enemy armor and movement

`MobShapes` selects a mesh and paint slot for each part across 19 body types. Sentries have a vertical scanner, gunners have round rangefinders and hunting machines have low brows and exposed jaws. The red optic tracks the rider or the locked attack line and heats during windup. Its aperture varies with the attack: slit, vertical pupil, coil, crosshair or triple emitter. Heavies carry a reinforced diamond, runners have slashes and swarms have a second lens.

[Compare the 19 patrol bodies and a formation in Sky City](art/PatrolReview.jpg). The moth’s broad forewings carry eyespots above smaller hindwings. The ray has swept fins and a forked tail. The lower wing and fin turn about their long axes so both prints run from hinge to tip. The bloom’s five petals move with its crown while the two leaves stay on the stem. Look for spots on the beetle and crab shells, a raised spine on the beetle, fluted fungus caps and faceted tips on the bell’s tentacles. The Beast’s crest tapers between two metal guards. Check the gap end-on in the turntable.

Assign hull parts and matching hardware in `MobArmor` to the same `MobJoint`. `MobShell` rotates each group around its hinge in the original model coordinates. Walking rigs advance their stride with distance traveled, compensating for the rise and fall of the body. [Watch six rigs at half speed](art/PatrolMotion.webp). Moths and rays cup their wings on the downstroke. Carrier fans spin inside tilting pods, crab claws open during windup and close on release, and the ends of serpent tails and jellyfish tentacles follow a second hinge. The sniper’s flash follows the lip of the barrel on the moving sensor.

On a tracked chassis, `Hardware.gdshader` wraps 18 paired links around the outer axles. Each link’s index is stored in `UV2.y` as `-1-index` in the frame’s `Fittings` mesh. One wheel revolution advances eight links. The phase follows signed ground travel, so blocking a patrol stops both wheels and links. Reduced Motion holds the tracks, fans and wing beats still.

The chassis eases into a lunge and settles after the attack. The optic and targeting marks follow the attack timer directly so an interruption clears the warning immediately. `WardenRig` moves guardian equipment with burst and press warnings. Decorative parts have no hitboxes.

At close range `RiderModel.TracePose` projects 15 points from the current pose, including the deck center and both ends. `RiderEdge.gdshader` draws a simplified outline on obstructing armor using the depth of the nearest span. Check the press, raised arms and landing at both resolutions. The outline should stay steady with reduced flashes and disappear in photo mode.

**[Six guardians and their Bridge trophies](art/GuardianModels.jpg).** The left cover carries a sector emblem, the right cover an axle marking. [Both detach in world space](art/GuardianPhases.webp) at half health. Each pair of drives shares one wheel mesh and turns in opposite directions. `ShipDeck.Crew` uses the same emblem on the medal above each earned miniature. The trophy’s pods stay retracted and its warning lights stay off.

| Guardian | Detail to check in a moving shot |
| --- | --- |
| Scrap Keeper | The needle follows the press stroke. The matching dial on salvage stays still. |
| Glass Fang | Highlights move across the quartz in the shears as the blades spread. |
| Spore Engine | The gills expand behind three green sight glasses on each side. |
| Sun Eater | The furnace shields revolve around the bright inner coil. The outboard vents move with the gun arms. |
| The Hollow | Violet shards turn past gaps in the two inner arcs. Keep the red sight visible in the middle. |
| Crown of Rust | The inner feathers fan apart as the outer wings lift. Below one third health, check the raised diadem against the health bar. |

`GuardianArmor` and `MobArmor` build the fittings in the local space of each moving part. `ArmorDetails.Jewel` reflects the six faces across the chassis and reverses their winding on the far side. Reduced Motion exposes the drives immediately, holds the needle still and stops the decorative rotation.

Raiders pivot in 0.17 seconds, most enemies in 0.19 and heavies and guardians in 0.24. A raider lifts one boot and leads with its wraparound visor. A committed punch takes priority: the gauntlet stays on the hitbox side until the swing finishes. Scouts, gunners, guardians and rollers swivel through a smaller arc to keep their lights visible. Burst markings follow both sides of a mob’s sensor. Area warnings and contact shadows stay aligned with the playfield throughout the turn.

![Corkscrew, Crail with Prism Beam, 50-50 balance corrections, steering jets and a ship flip](art/TrickMotion.jpg)

`TrickModule.Forms.cs` stores the [72 riding techniques](TRICK_SUBMODULES.md#trick-identity-timing-and-power) in save order. `RiderModel.Tricks.cs` reads the same clocks as the socket triggers and landing checks. Compare the [flips](art/FlipLibrary.jpg) for differences in shoulder sweep, wrist timing, tuck and catch. The beam bends and pulses between the nozzle and board. Steering in the air tilts the torso and angles the vanes. Two short jets fire from the swinging backpack. Resolve both ports after `SwingPack` and draw at their actual depth so the rider occludes the flames during a reversal. The tips trail the rotation by a few pixels. In zero gravity they point against the thrust vector.

Ren leans into acceleration and braces as the floor comes into reach. A harder landing compresses the suspension farther before it rebounds. The helmet and antenna trail the shoulders at different rates. The dispatch pouch swings from its upper pin and carries the power socket with it. During a grind, the arms start a balance correction before the shoulders catch up. A cast opens the free hand slightly. Solve the grip after the cast and any flinch so the fingertips close on the deck. The ghost records the pack angle and each hand’s finger pose.

Watch the visor as Ren [charges a jump](art/RideDetails.jpg). It dips with the shoulders, then comes up at full charge. On a sloping rail Ren shifts weight as the grade changes. A nearby explosion pushes the shoulders away from the blast and raises a free arm to protect the visor. The pose settles in 0.34 seconds. These motions leave the board pivot, contact points and jump timing alone. Reduced Motion skips all three.

For [grabs](art/GrabLibrary.jpg), rotate and lift the deck first. Solve the elbows and telescoping forearms after the cast and any flinch, using the grip coordinates on the curved board. A one-handed grab leaves the other hand free to cast. With both hands occupied, a directed shot can leave the visor or pack. Race ghosts record the final elbow rotations, reach and board transform together.

For [grinds and slides](art/GrindLibrary.jpg), the shoulders and arms follow the balance correction. The deck follows the rail. Sample the underside of the rotating mesh across the 9 px cap at Z = −5, including during entry, and emit sparks at the lowest contact. A low nose can hang beside the rail. Entry progress carries through joints, worn spans shake the deck and rail together during contact, and an ollie eases the deck back toward its free pose.

Run `TechniqueSmoke.gd` and `ShipSmoke.gd` sequentially in a 16:9 window with `--fixed-fps 60` and `-- --mission-smoke --1080p`. Run `SectorSmoke.gd` with `-- --mission-smoke --campaign --1080p` for the [Practice library](art/PracticeLibrary.jpg). Then run `python -B -c "from tools.CharacterGallery import technique_gallery; technique_gallery()"`. The close-ups use a test camera, staged rail slopes and temporary equipment.

The [full-speed replay](art/AirFlips.webp) shows the wake shortening during a front flip, then a backflip that reverses travel. Watch the two exhaust ports as the backpack swings out of view. The [half-speed replay](art/TrickPlayback.webp) shows Corkscrew, Crail with Prism Beam, Flip to 50-50 and Kickflip with Ice Lance. The test slows gravity and holds the target in place so you can see the recoil. In the last clip Ice Lance occupies all three sockets. The campaign starter fires it only on completion. To rebuild both replays, capture every other frame and use Pillow to play them at 30 and 15 fps respectively:

```sh
godot --windowed --fixed-fps 60 --script res://tools/TechniqueSmoke.gd -- --mission-smoke --1080p --motion
python -B -c "from tools.CharacterGallery import motion_gallery, air_flip_playback; motion_gallery(); air_flip_playback()"
```

The ship and missions use the same 3D board effects. Both keep the hidden board pivot and skip the old sprite glow and particle pool. `CombatFeedback.Trail.cs` samples both board edges. As [momentum](art/Momentum.jpg) builds, the wake brightens and lengthens from 0.15 to 0.23 seconds. It narrows and contracts to 0.055 seconds during a spin. Each ribbon tapers along its own path, with a continuous texture through turns and rolls. The board's own exhaust runs on surfaces.

On a steel grind, speed lengthens the glow at the contact point and throws filings farther back. The filaments cool and shorten as they fall. Landing spray follows the floor normal and scales with descent speed. Rain produces droplets, snow and sand tint the dust, and wind carries it sideways. Each particle keeps the finish at emission: filings, ice chips, splinters, leaves, rock, geode shards or arcs. Reduced Motion removes the wake and thins the spray; Reduced Flash steadies the contact glow and dims the wake and sparks.

**[Biome trails at riding speed](art/BiomeTrails.webp).** In missions, `CombatFeedback.Biomes.cs` uses the same region blend as the scenery. Underwater, the backpack and the underside of the board release bubbles at independent intervals, even at rest. On land, the board samples the ground every 7–12 pixels. Leaves turn at different speeds, embers cool to soot and gusts carry sand sideways. Look for occasional rock chips in the Desert and glints of crystal in the Lumen dunes. Hard landings scatter a low spray beneath the higher arcs. Rails and flowing surfaces keep their own contact effects.

Up to 64 loose particles share the attack mesh. They fade near Ren’s visor, torso and board, following the pose through flips. Clouds vary in size, rise and lifetime and use the existing smoke pool behind the rider. Reduced Motion or disabling `UseDustFx` stops the biome trails. Reduced Flash dims them.

[Compare all 22 biomes](art/BiomeTrails.jpg). Each pair shows riding on the left and a hard landing on the right. To rebuild the comparison and the four clips on the flat test route:

```sh
godot --windowed --fixed-fps 60 --script res://tools/BiomeTrailSmoke.gd -- --mission-smoke --1080p --survey-seed=731 --motion
python -B -c "from tools.CharacterGallery import biome_trails; biome_trails(motion=True)"
```

`RiderModel` banks the board into a wall and pitches it along the rider's path. The shoulders and hands use the installed grind's reach. On the deck, [landing poses](art/Landings.jpg) use the signed angle at contact to follow the first edge down. Reduced Motion skips the extra sway and rebound.

The violet wall markings brighten near the live board. A kick leaves a pulse, and the revealed sky rail gets a row of downward chevrons along its actual span. Iva’s signal rings have numbered move labels, an icon per move and two paired lights on the next ring. Ordinary parkour rings stay cyan. A successful pass pulses at the ring center. Reduced Motion holds the markers still.

The resting shield shows broken arcs and narrow seams around a clear center. Activation and impact use the full panels. A ready Static Discharge traces three short arcs outside the rim.

![Takeoff, landing, grind, hit protection, board ejection and leftward remount](art/RidingEffects.jpg)

`MissionView3D` sets the rendered rider and board positions before `CombatFeedback` builds the shield and wake for that frame. `MissionSmoke` isolates the shield on a jump to check its alignment. `RecoverySmoke` checks that the rider remounts upright after a crash in either direction.

`PlaceholderModels.Contact` projects soft contact shadows onto layer 19 of the 3D track. Keep layer 1 on these receivers for the normal camera and lights. Deck lips, stairs, rail caps, natural trails, ship floor panels, passage tracks, lifts and hatches receive the projection. It fades with height. The rider's projector follows the contact patch during grinds. Enemy projectors stay upright at the simulation position through recoil and facing changes. Rain adds a broken cyan reflection to metal decks, scaled by board height, projected width and power.

![Contact shadows, moving lift and wet board reflection](art/TrackLighting.jpg)

Run `RidingSmoke.gd`, `MissionSmoke.gd`, `RecoverySmoke.gd`, `PassageSmoke.gd` and `WeatherSmoke.gd` sequentially in a window with `--fixed-fps 60` and `-- --mission-smoke --1080p`, then run `python -B -c "from tools.CharacterGallery import riding_gallery; riding_gallery()"`. The jump and wet landing pairs toggle only the indicated effect on a paused frame.

![Nineteen enemy body types at equal scale](art/MobGallery.jpg)

![Test poses sampled at 0.1 second intervals, with a fixed movement speed](art/MobMotion.jpg)

For a test-only comparison, run `godot --windowed --fixed-fps 60 --script res://tools/MobGallery.gd -- --mission-smoke --1080p`. The fixture pauses a mission and places one shell of each body type at equal scale for `user://smoke-mob-gallery.png`. Use `MobSmoke.gd` for real pack sizes and attack checks.

The gallery also saves three poses at 80 units per second with a fixed target and six rows of paint samples. It checks wing orientation, print assignments, track travel, joint pivots and Reduced Motion. Run `python -B -c "from tools.CharacterGallery import mob_gallery; mob_gallery()"` to rebuild these sheets. In a separate run, add `--motion` to record 120 poses of six rigs, then use `python -B -c "from tools.CharacterGallery import patrol_playback; patrol_playback()"`.

For the before-and-after comparison, run `MobGallery`, `ModelTurntable --closeup` and `MobSmoke` sequentially on each build with the window and frame settings above and `--survey-seed=731`. Save the first build’s `user://smoke-*.png` captures in `_staging/before/`. After the second run use `python -B -c "from tools.CharacterGallery import patrol_review; patrol_review('_staging/before')"`.

#### Guardian captures

![Six sector guardians before and after armor release in live missions](art/GuardianGallery.jpg)

Run these windowed checks one at a time. The test-only `--guardians` turntable captures ten views of each pair under the same light. `--guardian-motion` hides the HUD and follows the chassis with a crop of the live mission. It records 66 frames per guardian at 30 fps for [half-speed playback](art/GuardianPhases.webp). Run the regular sector check last to include the Keeper’s Reduced Motion test and the standard timing for the [strike pairs](art/GuardianStrikes.jpg).

```sh
godot --windowed --fixed-fps 60 --script res://tools/ModelTurntable.gd -- --mission-smoke --1080p --survey-seed=731 --guardians
godot --windowed --fixed-fps 60 --script res://tools/SectorSmoke.gd -- --mission-smoke --campaign --1080p --survey-seed=731 --guardian-motion
godot --windowed --fixed-fps 60 --script res://tools/SectorSmoke.gd -- --mission-smoke --campaign --1080p --survey-seed=731
python -B -c "from tools.CharacterGallery import guardian_models, guardian_playback, guardian_gallery, strike_gallery; guardian_models(); guardian_playback(); guardian_gallery(); strike_gallery()"
```

For the [25 before-and-after pairs](art/GuardianReview.jpg), save the earlier build’s turntable and regular sector captures under `_staging/guardians-before/` before repeating the runs. Both builds need the paired turntable and the `guardian-trophies` capture between radio messages. Run `python -B -c "from tools.CharacterGallery import guardian_review; guardian_review('_staging/guardians-before')"`.

### Robot paint templates

![Seven robot bodies in each of the six mineral palettes, in a test scene](art/RobotPaint.jpg)

`RobotPaint` holds primary, secondary, trim and accent colors. `MobCoat` keeps seals, thrusters and attack lenses separate. A custom paint color can match a warning lamp exactly without turning the whole panel into a light. `MobArmor` caches the fittings for each species and palette together. Worn and detached plates retain the paint.

Set `MissionRunData.RobotColors` before the mission view is built to give the initial patrols and later reinforcements a common palette. An explicit `EnemyBase.RobotColors` set before spawning takes precedence. Without either override the robots keep their original colors. The comparison above uses `RobotPaint.FromMineral` for six **test swatches**.

`Faction.Owner` resolves a [faction](CAMPAIGN_LOOP.md#planetary-control) from the saved destination and landing index. The Bridge displays the faction's paint, slash count and mineral. Iron Vow and Tidebreak also hold the asteroid fields and warships, with one slash on Iron Vow hulls and two on Tidebreak hulls. Bunkers, hulls and patrols share the four paint slots. A planet's terrain drops follow the region; robot drops follow the selected area's faction throughout the ride.

### Combat at ride distance

[Compare effects before and after](art/EffectReview.jpg). Start with the volley at riding distance. Follow a round through the smoke, then look for the armor behind each mineral hit, the hot folds in the flame and the edge of the board at touchdown. The two columns use the same test cameras and ticks. Loose fragments and drops can vary.

![Ice Lance, Velocity Cannon, lightning, Prism Beam, flame, landing and Ultimate effects](art/TrickEffects.jpg)

`CombatFeedback` builds three dynamic meshes on the ship and in missions. `AttackGeometry` batches Ren's casts, shield and board wake. `ImpactGeometry` batches enemy attacks, projectile trails, cast debris and impact particles. `CombatPaint.gdshader` reads UVs along each curved stroke and uses UV2 for the brush and pattern offset. Keep its brush numbers in sync with `CombatFeedback.Strokes.cs`. Project the final hand, visor, power pack, vane or deck position along its sightline onto Z = 16. This keeps the cast attached through turns, camera movement and changes of grip. The tail follows the glove as the shot leaves. A launched projectile keeps its trajectory; a sustained beam follows the moving joint and target.

`SmokeGeometry` holds up to 96 plumes in a single lit surface at Z = −15. Move the smoke along the sightline through its source so each puff starts behind the armor. Clouds detach as the source moves, lose momentum, rise and drift with the wind. `Plume.gdshader` uses each puff’s tangent and normal to keep the side nearest a lamp illuminated as the puff turns. Landing dust spreads flat along the original slope before lifting into the wind. Rain shifts the mix toward spray. Damaged enemies at or below 28% health vent smoke between attack warnings.

On rain-soaked decks, Cinder hits, explosions and low Flamethrower jets can release three small steam plumes. The spray starts at the sampled deck height, follows the slope and shares the smoke budget. Gaps, open channels and natural ground skip this response. When the budget is nearly full, combat smoke takes priority.

Ren shifts his shoulders back while charging, raises his visor near full charge and leans with changes of rail slope. A nearby blast makes him duck away for up to 0.34 seconds. These gestures run before the grip solver. The controller still determines takeoff, rail contact and landings. Reduced motion turns the extra gestures off.

`ShipDeck.Navigation.cs` projects each visible station’s sign, machinery and pad onto the 960×540 canvas for mouse input. The deck plan tracks the board between stations. During missions, the route meter marks the current segment in amber, earlier segments in cyan and the last wreck with a red cross. Lessons and wall or fork instructions sit above the trick bar, with temporary notices above the guide. The HUD projects damage numbers above health and status labels. Cast names sit below the live timers. A guardian's phase and HP stay at the top center of the screen. The approach gantry distinguishes Sentinels from sector guardians, dims its warning during combat and points to extraction when the gate unlocks.

The [mission HUD and menus](art/RideFeedback.jpg) use a shared dark fade behind the instruments, an arc for momentum and a lit strip for active tricks. On extraction, the preview uses the actual gear or module case selected from the haul. `MissionResults` preserves bag order, scroll position during review and the Power comparison on each card.

`CombatFeedback.Strikes` builds the [guardian attacks](art/GuardianStrikes.jpg) on the hit plane. The projected lower edge carries two timing lights. They meet when the warning expires. A pair of upper marks shows the height limit; **Highlight rails and strike edges** adds dashed side guides. Use the frozen `StrikeZones` and `StrikePattern` through release, including the Crown’s borrowed attacks. Check that Glass Fang leaves room below its blades and that the gap between Spore Engine’s roots stays clear.

To refresh these three sheets, run `MenuSmoke`, `CampaignSmoke`, `SectorSmoke`, `MomentumSmoke`, `MineralRailSmoke` and `MasterySmoke` sequentially in a window at `--fixed-fps 60` with `-- --mission-smoke --1080p`. Add `--menu-preview` to Menu and `--campaign --survey-seed=731` to the others. Run `python -B -c "from tools.CharacterGallery import feedback_gallery; feedback_gallery()"`.

The tip of Ice Lance travels with its light and sheds cold mist along the release line. Prism Beam splits into two colored rays, and Flamethrower's center jet reaches the target as the outer flames curl upward. Blast Furnace and Frost Nova leave the center of the shockwave clear around Ren. Reduced Motion fixes the rim at the attack radius and stops the blades orbiting. Reduced Flash dims the effects. The bottom pair shows successive moments in the same Ultimate with both options switched on for the right frame.

[Watch the release and follow-through](art/CastPlayback.webp). Sparks from the board, armor seams and electrical arcs share the 160-piece impact pool with ice chips and armor fragments. Casts leave the last 24 places available for impacts. `Crossed` fires once when the visual clock passes a cue such as mortar touchdown. `EmitAt` spaces repeated particles over time. Both respect Reduced Motion.

Cinder Mortar traces the predicted arc for 0.25 s before the blast lights the impact point. Each thrown Halo Blade heads toward its own target; the held version orbits Ren. Caustic Wake uses the [live drops and floor samples](../scripts/player/PlayerController.CausticWake.cs) for the falling streaks and the bubbling green strips. Run `OffenseSmoke.gd` windowed with `--fixed-fps 60 -- --mission-smoke --campaign --540p` and check `user://smoke-offense-wake.png` for contact with the deck. The test also moves a sloping collision surface to check that the coating follows.

Compare the 18 effects in each role: [Offense](art/OffenseEffects.jpg), [Defense](art/DefenseEffects.jpg), [Movement](art/MovementEffects.jpg) and [Utility](art/UtilityEffects.jpg). Instant damage resolves on release. A faint path connects the endpoints immediately and a bright crest travels along the curve. Look for Heat Screen breaking a round, the Smelter tag on a raider and Cryo Lock around a suppressed hazard.

Run `SocketSmoke.gd` with `-- --mission-smoke --all-effects --1080p` and `RidingSmoke.gd` with `-- --mission-smoke --1080p` sequentially in a 16:9 window at `--fixed-fps 60`. Allow 9,000 frames for the socket test. Run `python -B -c "from tools.CharacterGallery import ability_gallery, attack_gallery; ability_gallery(); attack_gallery()"`. These tests use the full kit and staged targets. `TutorialSmoke.gd` with `-- --mission-smoke --campaign` captures the campaign's starting attack in `user://smoke-lesson-lance.png`.

![Bomb Bot fuse, combat drone windup, blast radius, dive and ram warnings with and without highlighted edges](art/EnemyWarnings.jpg)

`OrdnanceRig` rolls the Bomb Bot tread with distance traveled. The bot accelerates as its fuse runs down and the five lamps extinguish from gold to red. `AttackWarning.gdshader` lights both sides of the red circle from bottom to top. Its outside edge stays on the blast radius. Snipers, divers, rams and rushing shooters show the full attack path from the start. Three fixed arrowheads light in order toward the endpoint. The warning follows the attack timer through slows and pauses. Reduced Flash limits the highlights. **Highlight rails and strike edges** adds a heavier outline and brighter ticks. Compare `smoke-ram-warning.png` with `smoke-ram-contrast.png` from a windowed `MobSmoke` run.

[Watch the burst warnings](art/BurstPlayback.webp). Combat drones and guardians extend their pods as three slanted vents light up toward each muzzle. `BurstLens.gdshader` follows the attack timer: 0.55 seconds for guardians and training drones, about 0.42–0.50 seconds for ranked patrols before player effects. A glint forms once, then holds between rounds. The Keeper's marked press takes over when its ground warning appears. Arc Welder, Shard Maw, Pollen Weevil and Skyline Interceptor carry the same marks on the moving visor, using each species' own windup.

When an ordinary drone staggers or retreats, the vents go dark. Its next attack gets the full warning. If it fired any rounds before the interruption, it waits for the usual cooldown first. Reduced Motion limits pod travel and stops tread rotation. Reduced Flash dims the glint and holds the optic at its usual brightness. Both settings preserve the vent count and fuse lamps.

`MissionSmoke.gd` uses a shortened 0.4 second fuse and a paused close-up camera for the comparison. It checks wheel motion, the countdown, pod deployment and the projectile burst. Normal missions use the enemy's configured timers. `MotionSmoke.gd` checks charging at half speed, pausing, rearming after a stagger or retreat, and holding the cue between shots. Its `--motion` run and `flight_playback()` also produce the burst clips.

`BattleWear.gdshaderinc` darkens cuts in painted panels and exposes glowing metal at low health. `PlaceholderModels.Worn` caches six damage levels per finish. Keep the original material available for undamaged actors and shared scenery. The red optic, burst lenses and area warnings stay clear of the wear effect.

![Cinder hit on Ren and a raider, from hot fractures through cooling and fading](art/BattleWear.jpg)

`CombatFeedback.ArmorStruck` passes the direction, mineral and strength of a hit to `MissionView3D`. `ImpactWear.cs` projects the damage texture across the posed armor, storing the axes in each mesh's local coordinates. A mark stays on its plate as joints rotate. Two robots can share paint and have different marks. Each plate retains its most recent hit. Shield blocks, Heat Screen interceptions, lethal hits and suppressed repeats leave no new mark.

Cinder leaves a light layer of soot with narrow glowing cracks. Plain impacts expose scraped metal. Both use a 10 px base radius and at most 62% opacity. Verdant etches a wet green rim, Azure coats the surface in fractured ice, and Solar, Lumen and Umbra light the gouges in their own colors. These use a 12 px base radius and at most 82% opacity. Heat disappears within 1.8 seconds. Coverage starts fading at 1.6 seconds and clears by 5.8 seconds of play. Reduced Flash suppresses residual heat. Ren starts clean after respawn. Enemy health wear remains independent of the temporary texture.

The Forward Plus global shader variable buffer is set to 131,072 entries in `project.godot`. The armor shaders share this buffer with rail caps, lenses and other meshes using instance uniforms. Keep the windowed `MobGallery.gd` check when adding parts: it holds the 40-segment test route, all 19 body families and six rows of paint samples in one scene.

`ProjectileModel` reads the configured projectile on its first render tick. A muzzle flash and recoil mark the firing joint. The red center follows the collision box until the nose reaches a ready shield. `MeetShield` checks the path against the rider and projectile bounds. On a collision course, it holds the visible nose at the rim through the last frames of approach. A near miss passes uninterrupted. The hit still resolves against the original rider hitbox.

`ProjectileModel` keeps a live nose and nine past positions spaced 1/60 s apart. It interpolates across render frames for a 0.15 s tail at full length and restarts after a long stall. Mortars have steel bands, recall blades spin, seekers have swept fins and helix pairs leave forked tails. The trail draws last in `ImpactGeometry`. `Tracer.gdshader` puts a dark rim around the leading light and draws it above the trail. Reduced Motion clears the history while keeping the head visible. Melee swipes follow the fist, lunges follow travel and area attacks erupt at their warned positions.

![Six elemental hits on raiders: recoil, return, falling debris and the marks left on the armor](art/ElementalHits.jpg)

The columns alternate impact direction. Read downward to see the armor give way and settle, then look for the mark under the departing particles. In `CombatFeedback.Impact.cs`, Cinder flames peel off the entry side, Verdant bubbles swell and pop, Azure splinters show a shaded blue face, Solar arcs fork and Lumen throws narrow rays. Umbra spirals inward around a dark center. Hot metal filings spray back toward the entry side.

[Compare a full block, a reflection and two partial hits](art/DefensePlayback.webp). `DrawGuard` lights the honeycomb on the struck side and passes the pulse to adjacent panels. The pulse follows the posed rider for 0.38 seconds. A hit that spends the last shield point [separates the panels](art/RideDetails.jpg) and fades the cells underneath them. The shield timer clears as the HP readout reaches zero. The sparks leave the shield in world space. Heat Screen keeps its orange crescent and smoke at the interception point. Reduced Motion holds the lit panels still and skips the sparks. Reduced Flash dims the pulse and suppresses the local light.

For this comparison, run `DefenseSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --1080p --motion`, then `python -B -c "from tools.CharacterGallery import defense_playback; defense_playback()"`. Each clip uses one start socket on a held Nose Grab, base campaign power and a stationary drone.

The physical impulse follows the strike direction, damage relative to maximum health and knockback resistance. Ground units brake against the floor, airborne walkers fall under gravity and flyers bleed speed in flight. A hard sideways hit can topple a grounded raider or a lightweight crab, beetle or beast. Closing speed counts toward the threshold. Periodic hits cannot start a fall. `MissionView3D.Enemies` checks the posed armor against the floor during the fall and keeps the contact shadow upright. Recovery fits within the original 0.4-second stagger, even under repeated hits.

Repeated hits from the same direction use less recoil, smaller flashes and fewer particles so the target stays visible through sustained fire. Critical and lethal hits still get the full burst. Up to 32 impacts and 160 loose particles can coexist. Chips fall under gravity, drift with wind and can bounce once on the sampled terrain. They have no collision bodies.

`BreakupModel` copies up to six panels when an enemy explodes. A pressure ring runs ahead of the fireball. Embers arc out and three panels leave trails as they tumble. The panels have no collision and fade over 0.55 seconds. Soot can linger for nearly a second from ignition. Emit the first puff on the first render update, once the owner has positioned `ExplosionEffect`. Reduced Motion clears drifting smoke, shortens panel travel and limits enemy debris to two panels. Reduced Flash dims the blast, sparks and glowing smoke. `MissionView3D` hides the source sprite before it loads any animation frames. `ExplosionEffect` still owns the position, damage area and lifetime.

![Carrier hull damage, hostile shot shapes, blast and debris with standard and reduced effects](art/CombatArt.jpg)

![Two paused explosions. Top: combat lights off and on. Bottom: wet deck reflection off and on.](art/CombatLighting.jpg)

`CombatLighting.cs` reuses six shadowless lights for casts, blasts, muzzle flashes, hostile rounds, hits, ricochets, steering jets, grinds and Ultimate flares. A projectile's brightest point carries a light along the curve. Long beams, flames and lightning also light the space between their endpoints. Cast lights take the attack's mineral color. Each detonation starts in its own plasma color and cools to orange as the panels emerge through the ash. Each source moves toward the camera along its own sightline so it can illuminate front faces while staying centered on the visible effect.

Overlapping sources share a light within 38% of the smaller radius, up to 48 px. Effects near Ren take priority. Combined energy is capped at 32. Reduced Flash disables the extra lights and dims the effects. Reduced Motion independently removes loose chips, recoil and long trails. In the bottom pair the explosion light stays on. Look for the orange streak directly below the blast.

Test-only comparison: run `godot --windowed --fixed-fps 60 --script res://tools/CombatArtSmoke.gd -- --mission-smoke --1080p`. The fixture stages three stationary carriers, five moving shots and six elemental hits above a live mission. The rightmost carrier uses both reduced settings at destruction. With the same options, run `MissionSmoke.gd` for the fuse and gunner, `MobSmoke.gd` for the ram, `MotionSmoke.gd` with `--motion` for the dive and `WeatherSmoke.gd` for reflections. Run them sequentially, then use `python -B -c "from tools.CharacterGallery import combat_gallery; combat_gallery()"`.

Append `--motion` to the windowed `CombatArtSmoke.gd` command above to record every other frame at 60 Hz. The [cast clip](art/CastPlayback.webp) uses a single Start chip on a Nose grab. The test checks for sparks before Cinder Mortar lands and fires Kiln Plating without a target to check each accessibility setting separately. The [impact clip](art/ImpactPlayback.webp) shows Flamethrower, Acid Spit and Ice Lance in all three slots of a test flip, followed by a carrier breaking apart. To refresh both clips, run `python -B -c "from tools.CharacterGallery import cast_playback, impact_gallery; cast_playback(); impact_gallery()"`.

For `EffectReview.jpg` and the [half-speed comparison](art/EffectReview.webp), run `EffectBenchmark`, `CombatArtSmoke`, `LightingSmoke`, `DefenseSmoke`, `RidingSmoke`, `SocketSmoke`, `WeatherSmoke` and `SalvageSmoke` sequentially on each build. Use `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p --survey-seed=731`. Append `--motion` for CombatArt, Lighting and Defense, and `--all-effects` for Socket. Save the first build’s `user://smoke-*.png` files separately before the second run. Pass that directory to `tools.CharacterGallery.effect_review` with `motion=True`. The published baseline is `b35c11a`.

### Windowed slope study

![Ten biome samples: flat deck, shallow descent, steep descent and steep ascent](art/EnvironmentGallery.jpg)

Run `EnvironmentSmoke.gd` in a window with `--fixed-fps 60` and `-- --mission-smoke --1080p --survey-seed=731`, then `python tools/EnvironmentGallery.py --biomes-only` to refresh just this sheet. Use `--biomes-and-ridges` to include the [groves](art/Groves.jpg) and [structures](art/Structures.jpg). The fixture checks that each of the 40 segments has a landmark from the correct biome.

## Biome packs

The first four asset columns are the `Form` IDs in `scripts/world/EnvironmentModels.cs`. The 22 regions draw from 58 silhouettes, including the regional props below. Each region has its own lighting. A pack defines the available pool; individual screens show a selection.

| Biome | Deck edge | Foreground scatter | Near | Middle landmark | Far skyline | Grind surfaces |
|---|---|---|---|---|---|---|
| Industrial | Vent | Scrap | Tank | Stack | Factory blocks, chimneys | Pipe / Girder / Truss / Ledge / Wall |
| Station | Pipes | Scrap | Antenna | Dish | Docking platforms | Cable / Pipe / Induction / Ledge / Truss |
| Jungle | Fern | Grass | Broadleaf | Mushroom | Layered canopy | Vine / Timber / Wall / Stone |
| Hills | Grass | Rubble | Broadleaf | Cairn | Rounded ridges | Timber / Girder / Vine / Wall |
| Desert | Rubble | Grass | Cactus | Spire | Dunes, mesas | Pipe / Stone / Spine / Wall |
| Mountain | Shards | Rubble | Pine | Spire | Snowcaps | Cable / IceShelf / Truss / Geode |
| Underwater | Coral | Shards | Kelp | Coral | Reef fans | Spine / Pipe / Neon / Vine |
| Caves | Shards | Rubble | Mushroom | Spire | Hanging rock, crystal teeth | Geode / Stone / Neon / Spine |
| Ruins | Rubble | Fern | Pillar | Arch | Capped columns | Wall / Stone / Vine / Geode |
| City | Vent | Pipes | Billboard | Tower | Windowed high-rises | Neon / Ledge / Induction / Wall |
| Asteroid belt | Rubble | Shards | Cairn | Geode | Fractured rocks in orbit | Cable / Stone / Geode |
| Basalt wastes | Rubble | Cairn | Spire | Hoodoo | Layered escarpments | Stone / Spine / Wall |
| Relay base | Pipes | Scrap | Dish | Tank | Bunkers and radio dish | Pipe / Girder / Cable |
| Launch bay | Stanchion | Scrap | Dock | Derrick | Interceptor on a launch cradle | Induction / Ledge / Truss |
| Gun deck | Pipes | Drum | Stanchion | Antenna | Paired broadside guns | Girder / Pipe / Wall |
| Drive core | Vent | Pipes | Tank | Stack | Reactor coils | Neon / Pipe / Induction |
| Cinder vents | Shards | Rubble | Spire | Geode | Volcanoes and lava channels | Spine / Stone / Pipe |
| Solar storm | Pipes | Scrap | Antenna | Dish | Magnetic poles and arcs | Induction / Neon / Cable |
| Lumen dunes | Rubble | Shards | Cactus | Spire | Amber quartz in sandstone fins | Geode / Stone / Wall |
| Umbra depths | Shards | Rubble | Geode | Spire | Crystal ceiling and violet rings | Geode / Neon / Cable |
| Azure fjord | Shards | Snowbank | Spire | Fir | Ice walls and icicles | IceShelf / Geode / Cable |
| Verdant grove | Fern | Grass | Mushroom | Broadleaf | Hanging pods under a broad canopy | Vine / Timber / Geode |

![Mineral terrain, asteroid belt, basalt wastes, relay base, warship decks, faction markers and zero-gravity flight](art/Frontier.jpg)

`FrontierModels` builds cratered asteroids, Bridge warships, observation ports, gravity markers and pockets of crystal in the cliff. Iron Vow carries three gun mounts over a blunt armored bow. Tidebreak has swept fins and a forked bow. The launch bay has suspended loading clamps, the gun deck has armored shutters and the drive core has coolant risers. The windows frame the cradled interceptor, cannons and reactor. The interceptor and badges carry the occupying fleet’s colors and slash count.

`DeckRelief` passes the deposit color and heat to `SurfaceArt` on each cliff. Mineral veins follow the rock in world coordinates, including the lower surface beneath split platforms. The small crystal clusters stay inside the continuous cliff intervals from `BuildRockBed`. Both are decorative. `TileLevelIndustrial` places collectible minerals above the terrain and shock hazards in Solar regions. The fluted cliffs in `VistaModels` use `UV2 = (1, 0)` for snow, basalt bands and lava that follows the slope of a cone.

`CloudBank` blends stepped city roofs, wooded ridges, dunes, mesas and snowcaps at biome changes. Cinder vents, Lumen dunes and Umbra depths keep their characteristic exposure at any hour. The cloud bank hides the moons underground. Asteroid and boarding routes use the orbital sky throughout.

`TraversalTile.RegionalLines` supplies a local approach three tiles from the end. Rock routes use Crater Sling, Shale Steps or Dish Array. Boarding routes get Launch Sled, Recoil Track or Coil Bypass. Mineral regions get Lava Tubes, Flux Switch, Sun Crest, Shadow Drop, Ice Floes or Root Vault. Each has a continuous lower deck. The route also carries a separate grind challenge with the upper and lower caches.

### Regional features and moving scenery

`RegionalProps.cs` places each region's distinctive prop on the rear shoulder and, where there are terraces, on the ridge. These sites reserve space before ordinary scatter and avoid sharp changes of grade. A wreck can replace one site on an eligible stretch every seven tiles in the original ten biomes. The position in that cycle depends on the landscape seed. Ship decks use equipment, drums and scrap along the lip.

![The 22 regional props under the same hillside lighting](art/RegionalProps.jpg)

The close-ups use a test camera and the region's base colors. On a ride the landscape seed varies the color, size and facing, and the occupying fleet supplies trim on the relay base and boarding decks.

The machines share cast feet, a vent and brass fixings. The relay radome and the mountain observatory use the same triangular panels with recessed edges. On plants, tapered branches, curled blades, seeds and hanging buds share the stem’s wind phase. The sea fan bends with the current. Short broken columns and smaller ice shards interrupt the bases of the rock clusters. These details stay in the scenery batches and have no collision.

| Region | Trackside detail | Region | Trackside detail |
|---|---|---|---|
| Industrial | Jacketed kiln | Station | Angled solar collector |
| Jungle | Heliconias | Hills | Sunflowers |
| Desert | Flowering yucca | Mountain | Striped windsock |
| Underwater | Branching sea fan | Caves | Turquoise shelf fungi |
| Ruins | Vine-covered sun shrine | City | Neon planet marquee |
| Asteroid belt | Core drill | Basalt wastes | Columnar basalt |
| Relay base | Radome | Launch bay | Articulated loader |
| Gun deck | Side-loading ammunition rack | Drive core | Coolant pump |
| Cinder vents | Fumaroles | Solar storm | Copper Tesla coil |
| Lumen dunes | Blue-green aloe with orange blooms | Umbra depths | Violet lantern mushrooms |
| Azure fjord | Fractured ice pinnacles | Verdant grove | Hanging pitcher flowers |

The gun deck uses the same rack beside the track and on the bunker. A strap holds two or three blue steel rounds horizontally, with a brass band behind each silver tip. The larger rideable ammunition hoist has blue steel drawers, striped latches and a loader on top.

See the [trackside scenery guide](SCENERY_REVIEW.md) for a visual key to the poles, fixtures, route signs, rideable walls and gates. The [trackside comparisons](art/TracksideKey.jpg) show the recessed bollard reflectors, forked steel rail supports, caged deck lamps, service racks and loaded and empty carriers on the Industrial freight cable.

![Cargo tug, ferry, flock, reef fish, bats and city skimmer](art/Traffic.jpg)

`EnvironmentDepth.cs` places signature props on ridges, beside the track and in the foreground. High spans sag between two anchors. In the jungle and reef, each end grows out of a fork in a tapering trunk. In caves, clusters of quartz rise to meet the span.

On [mechanical spans](art/CableLines.webp), five trolleys sit on the straight links of each cable. Industrial hooks alternate with strapped cases and a stack of beams. Mountain gondolas carry skis outside warm cabins. Sky trams have a longer window band and a pink stripe. The tower and trolley stay fixed. `CableLoad` gives every part of a suspended load the same pivot, phase and swing amplitude. `Enamel.gdshader` rotates the parts together in the existing scenery batch. Reduced Motion stops the swing.

Three lanes at different heights, speeds and depths let moving groups pass one another behind the rider. The nearest carries vehicles, flocks of five birds or bats, or schools of nine reef fish. The other two carry smaller groups of [regional wildlife](#regional-wildlife) in opposite directions. Individuals share meshes and have their own scale, bank and timing. Birds glide between flaps. Bats beat their pointed wings continuously. Fish turn and beat their forked tails. Reduced Motion freezes the groups and their joints. These actors are decorative and have no hitboxes.

Birds and bats turn toward their direction of travel. `FlightWing` sweeps a closed cross-section from the shoulder to the wingtip. Two samples around each bend soften the primary feathers and scalloped membranes while keeping the notches visible through a flap. `ArmorDetails.Solid` blends the lighter belly into the rounded body using vertex colors. `Wildlife.gdshader` softens the relief on fur and feathers and cools the shadow side of the body.

| Biome | Signature `Form` | Overhead span | Near lane |
|---|---|---|---|
| Industrial | Derrick with suspended cargo | Freight cable | Cargo tugs |
| Station | Dock ring | Pendant lights | Shuttles |
| Jungle | Palm | Vine canopy | Flocks |
| Hills | Windmill | Split cloth markers | Flocks |
| Desert | Hoodoo | Split cloth markers | Flocks |
| Mountain | Snow-covered Fir | Gondolas with ski racks | Flocks |
| Underwater | Reef Tubes | Trailing fronds | Fish schools |
| Caves | Geode fan | Hanging crystal tips | Winged swarms |
| Ruins | Inlaid Obelisk | Pendant chain | Flocks |
| City | Hotel with lit windows | Sky trams | Express shuttles |

### Regional wildlife

[View the 22 regional pairs](art/Wildlife.jpg) · [See them at riding distance](art/WildlifeRide.jpg) · [Watch four critters wander at normal speed](art/WildlifeWalk.webp) · [Watch six animals at half speed](art/Wildlife.webp) · [Watch a cottontail and red panda escape](art/WildlifeEscape.webp)

`RegionalWildlife.cs` pairs a flying, swimming or drifting animal with a ground animal for every biome. Each pair retains its colors under different factions. The two passing groups share a mesh for each moving part. Look for a blue morpho folding its wings in the jungle, eagle rays banking over the reef, and a medusa pulsing its bell over the Umbra depths. The group lifts and spreads when Ren jumps close to its height on screen. Riding along the flat ground below leaves it undisturbed.

`GroundWildlife.cs` reserves a short stretch on the rear shoulder before placing loose scatter. Each eligible tile can host one animal. Crowded stretches, crossings, split decks, transitions, events, passages and the extraction tile stay clear. A run on a constructed deck fits one gentle span, with room to turn before either edge. The shortest runs fit between two uprights, using the same post positions as the rail model. On a rolling trail, the feet follow the same eight-pixel samples as the raised shoulder. Only animals near the camera advance their poses.

Each animal uses its own tile seed to choose a destination, pace and pause length. After a short pause it may continue in the same direction or turn back. Pause lengths range from about a third of a second to 1.3 seconds. A mouse may dip its nose to the ground, a tortoise stretch its neck, or a shore crab lift a claw. The feet follow distance traveled, and hares fit whole hops between stops.

`AnimalModels.cs` builds shared meshes for the body, head, tail, two sets of feet and blinking eyes. Mammals use two copies of a seventh mesh so their ears can flick independently. Crabs use the head and tail joints for their claws and pivot their eyestalks together. At riding distance the ground animals use 69–80% of their model size. The portraits use full size to show markings.

Ground animals leave room to sprint at both ends of their stretch. On a slow approach they bolt at 148 px and leap at 68 px, provided Ren is within 74 px vertically. If Ren stops, they settle and wander again on the far side. They can leap a little earlier when cornered, or anticipate up to 94 px of travel when the board is moving toward them. This lets the rider see the landing at cruising speed. Hares, cats and ibex spring higher than crabs, tortoises and penguins. The arc recedes along the camera axis and finishes below the far lip, including on slopes. The animal returns once its stretch is well off screen. Reduced Motion freezes the pose even in midair.

[Compare the models before and after](art/WildlifeDetails.jpg). Look for short fur around the cottontail’s muzzle, longer strands following the red panda’s tail and growth rings on the painted tortoise’s shell. The axolotl has soft, mottled skin and branching gills. The iguana has small raised scales. The snowy owl’s feathers overlap in rows, and fine veins cross the blue morpho’s wings.

`Wildlife.gdshader` samples eight materials from [Wildlife.png](../assets/materials/Wildlife.png): short fur, long fur, feathers, scales, shell plates, chitin, wet skin and wing membrane. The nearby flocks and fish share the same texture array. Each joint carries its own texture coordinates. Curved tails unwrap along their length, so the fur follows the bend. `ArmorDetails` stores extra texture density and a smoothing weight in UV2 for the muzzle, ears, horns and other small features. Ground animals cast shadows on the trail. Distant groups stay out of the shadow map.

Run `python tools/WildlifeTextures.py` with NumPy and Pillow to rebuild the sheet, then reimport it in Godot. Each 256 × 256 tile stores the two normal components in red and green, light and dark markings in blue and roughness in alpha. `SurfaceMaps.Layers` splits the tiles before generating mipmaps so the patterns soften independently at riding distance.

### Planet identity

`MissionRoute.Geography` selects two or three regions per pass. Each planet has a primary mineral and one or both neighbors on the wheel. Areas 01 and 02 cross the main and secondary deposits in opposite directions. Areas 03 and 04 add the other neighbor if present, or a different habitat of the main mineral. Rich variants supply extra reachable crystals and exposed seams. `LandscapeSeed` combines the discovery seed and area index. It controls a hue mixed into the destination theme, landmark spacing, deck dressing, stairs and rail choice. The run seed can change terrain, encounters and the far skyline on return trips.

[Approach stages](CAMPAIGN_LOOP.md#multi-stage-missions) start on the paired route (01 with 03, 02 with 04) and continue onto the selected one. Both passes share a patrol. The join connects two flat decks, marking a transition only if the biome changes. Both passes have a crossing, a grind line and two events. The first grind line holds the cache choice. There is one extraction gate, at the end of the second pass.

| Mineral in wheel order | Ordinary habitats | Rich variant |
|---|---|---|
| Cinder | Industrial | Cinder vents |
| Solar | Sky city | Solar storm |
| Umbra | Caves | Umbra depths |
| Azure | Snow peaks, Underwater | Azure fjord |
| Verdant | Jungle, Rolling hills | Verdant grove |
| Lumen | Desert, Ancient ruins | Lumen dunes |

Barren planets expose the main mineral in the Basalt wastes and the secondary at the Relay base. Asteroids connect the belt and a Relay base. Abandoned ships and stations alternate Station and Industrial. Rival warships connect the Launch bay or Gun deck with the Drive core.

## Placement and motion

Units are mission pixels. Positive Z is toward the viewer. Static decoration uses local `MultiMesh` batches with per-piece color. It has no collision. Crossings, transitions and ride events omit tall deck-side pieces, service ledges and standing lamps to protect sightlines. Long rolling descents skip piers, standing lamps and ledges. Fall channels stay clear of foreground silhouettes all the way to the landing.

![Hills at rest, after a horizontal pan, after a rise and back at the start](art/Parallax.jpg)

The mission camera looks down 13° from 1,200 units away. The normal vertical field of view is 18.9°, framing 400 units at the focus. `MissionView3D.FrameHeight` changes the field of view for arena, waterfall and photo framing. `AtDepth` follows the sightline from the lens through a model point so muzzle flashes, pickup scans and grind lights stay on their sockets.

`MissionView3D` eases speed-based look-ahead and downhill aim over a quarter-second time constant. A boost increases the view ahead gradually. Camera translation gives the stationary scenery both horizontal and vertical parallax. Reduced Motion disables look-ahead and shake, hides the foreground fringe and stops independent traffic, wind and machinery. The landscape stays in the same world positions under both settings.

`EnvironmentDepth.Layer` places each group once. A group at twice the viewing distance uses twice the model scale to preserve apparent size. Divide a route X by the group scale for the local X. `LandscapeY` interpolates between the deck ends, with a reference 20 units above the deck. Ridge shelves, distant peaks and flight paths sample this profile. Foreground clusters use actual ground samples and skip gaps and passages.

The table gives local anchor depths before each group’s scale and offset. The scale values in the third column are multiples of the riding distance. Individual objects within a group can sit closer or farther away.

| Layer | Local Z | Placement and motion |
|---|---:|---|
| Foreground fringe | +119 | 0.91×. Dark clusters sit in front of the fixed ledges. |
| Foreground | +89 | Braced service ledges below manufactured decks; skips steep grades and natural cliffs |
| Foreground ground | +24 | Small edge silhouettes sunk into the front lip |
| Deck | 0 | Collision-backed catwalks, rail mounts, pads, hazards and loot |
| Rear edge | −16 to −42 | Lamps, vents and clusters, with loose scatter where space permits |
| Ground wildlife | −20 or −22 | Rear lip of a deck or outer bank of a natural trail. An escape leap carries the animal 132 px away along the viewing axis. |
| Near | −94, −106 | Larger rooted props and regional details following ground height; world locked |
| Ridge | −112 | 1.47×. Nine clusters per tile, rooted in overlapping rock shelves or terraces. |
| Moving groups | −94 | 1.8×. Three flight lanes spaced 23 local units apart. Groups fly independently and recycle beyond the visible area. |
| Regional landmarks | −62, −143, −162, −201 or −217 | 2.22×. The solar gate sits in front of the ruined towers. The reef boulders clear passing rays and the arch and observatory clear the nearer trees. Large asteroids sit farthest back to clear passing shuttles, with mining camps on platforms on the near face. |
| Middle | −68, −172 or −258 | 2.22×. Cacti stand in front of the arch footings. Tall spires sit behind the entire near ridge. |
| Skyline detail | −182 to −285 | 2.22×. Factory roofs and docking aprons sit behind dishes and towers. |
| Relief convoy | 0 | 3.3×. A cargo tug and two escorts. |
| High spans | −198 | 3.5×. Suspended scenery. |
| Far | −220 to −545 | 4.6×. Freighters, crystal fans and peaks. |
| Cloud bank | 0 | 9×. Wind moves the clouds across two fixed ridgelines. |
| Orbit | 0 | 20×. Moons and ringed planets. |
| Horizon | 0 | 26×. Stars and nebula. The sun sits over the Lumen stretch of the route, on the same side as the directional light. |

`ScenerySpacing.cs` reserves space by row, including asymmetric roofs, tilted scatter and the swing of cranes, docking rings and turbines. A constructed prop needs 6 px of clearance. Natural groups can overlap crowns and rocks while keeping their roots at least 10 px apart. Reservations carry over tile boundaries. Sector gantries keep tall trees clear of the beam and hoist, leaving room between the posts for smaller props. Event posts and the extraction gate reserve both deck edges. Ridge landmarks and deck fixtures get first choice, followed by clusters and smaller scatter. Objects on separate depth layers can still pass in front of one another.

Atmosphere: 42 small motes wrap behind actors. Snow falls, desert grit blows sideways, underwater bubbles and volcanic embers rise. Verdant leaves and petals drift among fireflies. `AshPlume` keeps each plume at the same depth as its furnace or vent. Reduced Motion freezes the plumes, foliage and particles.

`RegionalSkylines.cs` places a batched landmark in each route segment. The discovery seed varies its position, facing and size independently of route generation. Look for conveyor towers in foundries, station solar arrays, elevated jungle huts, hillside villages, sandstone arches, mountaintop observatories, reef fans, hanging cave crystals, ruined solar gates and rooftop restaurants. Their illuminated parts share `VistaLights`. The foreground uses braced columns under metal platforms and layered rock faces under vegetation.

The peaks and sandstone stacks dip near observatories and arches so their silhouettes stay visible. The base of each peak flares into a foothill. Rock shelves support the fans of coral and quartz. The hanging quartz grows from rock above the camera. The rock and crystal tips rise together near both cave entrances. `CaveDepth` measures the taper separately for the far skyline and middle distance.

### Moving landmarks and vegetation

![Foundry crane, station docking rings, ruined solar gate and city roofs viewed from the ridge](art/Structures.jpg)

The terraces carry braced service decks, inspection doors and equipment. Look for the ladders and sight glasses on the pressure vessels, changing patterns of lit windows, rooftop aerials and projecting balconies. On the ruined terraces, small pillars have carved caps and trailing vines. The older towers behind them carry copper seals where both uprights survive.

![Two frames of an industrial hoist, station docking ring and hill turbine, followed by a reef current comparison](art/LandmarkMotion.jpg)

`LandmarkMotion.cs` mounts each moving assembly on the same layer as its stationary support. Hill turbines carry three or four swept blades and respond to wind speed. Cargo swings from the crane trolley clear of the operator’s cab. Station rings turn around fixed hubs. Keep the rotating parts seated on the axle and the running lights attached to both faces of the moving assembly. The lights share the skyline material. Foreground silhouettes have no running lights. Only assemblies within 1,100 mission pixels of the horizontal camera focus update their rotation.

![Ridge close-ups in the jungle, hills, desert, mountains, reef and caves](art/Groves.jpg)

`Scenery.Draw` uses the local planting position and model type to seed each plant separately. Changing the number of branches on one tree leaves neighboring plants in place. Broadleaves split into tapered limbs with lobed crowns, individual leaf sprays and occasional fruit. Palm fronds grow from the end of a curved trunk. Each side of a conifer grows four to six boughs at independent heights. Wind shapes the lengths of the branches and the pockets of snow on firs. Each sprig has four staggered pairs of needle clusters that bend together. The desert mixes flowering prickly pears with branching saguaros.

`TrailPlants` in `AmbientProps.cs` places small groups of wildflowers in the hills, red blooms in the jungle and blue-green rosettes in the desert. They grow on the rear shoulder of rolling trails. Each stem and its petals move together in the wind. Overhead, successive forks support drooping vines, reef growth and irregular clusters of hanging crystals. These distant spans have no grind markings.

The ribs on the saguaro arms soften toward the rounded tip. Pairs of spines grow from pads along the outer ribs. `Scenery.Taper` aligns a bough’s local Y axis from the thick root to the narrow tip. The trees on the ridge, branching coral and the roots that break through the trail use this shape.

On the reef, nearby and distant sponges share a mesh with a flared, uneven rim and a recessed interior. Each colony has a dominant tube and smaller offshoots. Branching coral fans alternate with stands of plate coral. The plates grow in overlapping shelves with pale edges. Kelp has long, rippled blades and small amber air bladders at some leaf joints. The whole frond bends with the current.

Ferns carry pairs of short leaves along the curved stem. Under the jungle canopy and among the cave crystals, mushrooms have smaller neighbors, a wavy cap rim and pleated gills.

`WeatheredRock` is an asymmetric mesh shared by rubble, cairns, hoodoos and rock shelves. Lichen grows on some uphill faces and ledges. Sandstone stacks vary in neck height, cap width, bed thickness and tilt. Crystal clusters grow shorter twins around an off-center prism. Wide outcrops sink into the downhill side of the slope. The large rocks that back the near ridge have limited depth and rotation to keep distant spires from showing through. Batches separate leaves, crowns, branches, shards and boulders so the pieces of each shape can share a draw call.

`Enamel.gdshader` projects a vein pattern from the base to the tip of each folded leaf. Fine secondary facets catch light along the edges of the quartz. Larger stones and crowns use a slanted projection so the grain wraps across the shoulder. The shader bends grass, ferns, palms, kelp and trees from the root using per-instance data. Kelp follows a slow current. Other plants respond to weather, with less movement in tree trunks. Reduced Motion freezes machinery and disables plant bending. All of these props are collision-free.

The comparisons use close-up cameras in `EnvironmentSmoke.gd`. The reef panels show the same paused view with the current disabled and with a wave sampled at 3.6 seconds. Run the windowed test at 16:9 with `--fixed-fps 60`, then `python tools/EnvironmentGallery.py`.

### Planet lighting

![Four clear Hills routes at dawn, day, sunset and night](art/PlanetLight.jpg)

These routes use the same Hills track and weather with four landscape seeds. The seed sets the starting hour. Every 24 seconds of active riding, the light reaches the next phase: dawn, day, sunset, night, then dawn again. The sky, shadows, reflected light, stars and skyline lamps change continuously. Caves and Cinder vents retain their local lighting, and the reef and interior decks receive a smaller change in direct light. The ship's windows keep their own lighting.

`WeatherSmoke` follows a full 96-second day alongside the independent 104-second weather pattern in the test gallery. It checks the pause, the moving sun and the starting light on a repeat visit. To refresh the sheet, run the test windowed at `--fixed-fps 60` with `-- --mission-smoke --1080p --survey-seed=731`, then run `python -B -c "from tools.CharacterGallery import daylight_gallery; daylight_gallery()"`.

`Horizon.gdshader` draws filaments in the dust band and antialiased stars behind the planets. `CloudBank.gdshader` places wisps and two ridgelines in front of them. The gullies and highlights move with their own ridge and fade into haze toward its base. Wind moves only the clouds. The ridges can hide the bottom of a moon; caves and underwater sections veil the whole sky. Depth fog begins behind the rider at 1,336 units from the camera, reaching full strength at 5,750 units. The fog color and density respond to the region, sand and cloud cover.

The cloud panorama spans the whole route. For transparent surfaces, draw the planetary halos and rings first (priority −2), then the cloud bank (−1), then local traffic lights and exhaust (0). A windowed `EnvironmentSmoke` compares the middle of each engine plume with the same view after turning off the craft’s lamps.

The nebula panorama wraps horizontally behind the cloud banks and ship windows. `Sunlight.gdshaderinc` aligns shafts of light with bright patches on the trail in world coordinates. Overcast weather cools the key light, while the opposing rim light blends between regional colors at transitions. The peaks have a polar aurora. Underwater, shafts break into ripples and rising bubbles, with refracted light on the rock. In caves, violet dust and mineral seams catch the light.

![Crew deck planet in normal and test lighting, a cratered moon and a gas giant](art/Planets.jpg)

`PlaceholderModels.Planet` builds the same sky objects for the ship and missions. The globe, atmosphere and ring dust use the scene's sun direction. Cloud bands align with the ring plane and curl around a storm eye. `RingDust.gdshaderinc` defines the gaps visible both in the rings and in their shadow. The planet also shades the dust opposite the sun. Ringless moons use seeded crater rims, rocky terrain and small central peaks in larger craters. These effects run in the sky materials and cast no shadows onto the track.

The upper right panel uses a low test sun on the planet only. `ShipSmoke.gd` restores normal lighting before visiting stations. For the gallery, run `ShipSmoke.gd` and `EnvironmentSmoke.gd` sequentially in a 16:9 window at `--fixed-fps 60` with `-- --mission-smoke` after the script path, then run `python tools/EnvironmentGallery.py`.

![Industrial, station and city skyline lights off and on, followed by three frames of rising steam](art/Skyline.jpg)

`VistaModels.cs` batches lit windows, stack markers, docking rings, reef tips and crystal seams with their parallax layer. `VistaLights.gdshader` adds a narrow halo around each lens. Cloud and fog lift their brightness, and direct sun lowers it. Reduced Motion or Reduced Flash holds the slow brightness variation steady. The lamps use no additional scene lights.

`EnvironmentDepth.cs` gives cargo tugs a lifting truss and three strapped containers, station ferries an observation deck and boarding hatch, and city skimmers a low nose and pink running light. Each vehicle has three batches: the frame, the tapered fairings attached to it, and the lights. `VistaLights` reads instance alpha to select a lamp, reflected horizon in a window or expanding jet behind the nozzle. Gaskets, heat shields and cargo straps use the frame batch. The same tug passes the crew deck windows. The windowed `EnvironmentSmoke.gd` captures the lighting comparison and vent sequence for `python tools/EnvironmentGallery.py`.

## Weather and animated props

![Overcast, mist, rain, sun, sandstorm and snow in six regions](art/WeatherGallery.jpg)

Rain, snow and airborne sand build up on surfaces and linger as a front passes. Sun dries metal and melts snow faster; rain clears dust. Deposits last within the ride and do not affect traction. High passes near birds or fish scatter the group. A three-ship relief convoy flies by every 91 seconds on exposed routes. A fast rider can keep the escorts in view longer. Reduced Motion holds wildlife steady and suppresses the flyover.

Look for tapered rain streaks, drifting clusters of snow and fine grains between sand gusts. On exposed wet metal, expanding rings break up the reflections of the board, lamps and blasts. The rings stay anchored to the deck as the camera passes. Both reduced settings hold the rings still.

At a region change, a low sign names the destination. Paired landmarks and the bands around the bollards show the colors of the outgoing and incoming regions. `RouteMarkers.cs` places the sign halfway along the stretch and leaves the deck clear. The cyan checkered posts and paired deck strips mark `RideEvents.GateX` on event stretches outside Lockdown. On longer routes, look for the gold arrows leading up to an **overlook**. Jump to the high rail to reveal a concealed pickup worth three secondary minerals. The magnet cannot pull it down to the lower path. Solo races keep the rail and omit the pickup. [See the overlook, convoy and cache](art/ArcadeRide.jpg).

### Escape hazards

[All 22 regional hazards](art/Escape.jpg) · [Watch the sandstorm, riptide, lava surge and arc storm at riding speed](art/EscapePlayback.webp)

In Escape, the first flecks blow in from the left while the hazard is still offscreen. As it gains on Ren, large curls roll over smaller eddies and shed loose material. Sand streaks ahead, bubbles rise through the current and embers lift off the molten crust. The run seed varies the timing of the gusts. The spray is harmless.

`World.WaveX` sets the catch point and selects the region for both the HUD and `EscapeFront`. The old and new effects blend over the first 128 px of the incoming region. The shader keeps the crest at the catch point at board height, including on jumps and descents. The effect uses one collision-free surface on the riding plane and the mission countdown drives its motion. Pausing freezes it. Reduced Motion holds the folds steady and removes the spray while the pursuit continues. Reduced Flash dims the crest and disables its local light.

The test route has a straight in each biome followed by a descent. To refresh both previews:

```sh
godot --windowed --fixed-fps 60 --script res://tools/EscapeSmoke.gd -- --mission-smoke --survey-seed=731 --540p --motion
python -B tools/EnvironmentGallery.py --escape-only --motion
```

### Rideable scenery

[Rideable scenery in all 22 regions](art/RideWalls.jpg) · [Practice and sky rail controls](GAMEPLAY_REVIEW.md#manuals-momentum-and-wall-rides)

The last Practice straight and each region change after the opening ride have a climbable feature behind the deck. Each incoming region has two designs. For example, the jungle has a buttressed tree and a palm-covered ledge, the launch bay has stacked freight and loading shutters, and the drive core has heat exchangers and coolant tanks. The landscape seed and stretch select a design and its details. Returning to the same spot on the same route preserves both.

`RideWallModel.cs` uses the regional scenery meshes, finishes, plants and machinery. `Enamel.gdshader` projects three staggered columns of violet arrows across each face. Dark outlines cut through both paint and emitted light. The arrows rise at 14 px/s on the scenery clock and hold still under Reduced Motion. `RideWall` defines the same surface for the shader and controller: 156–472 px from the left of the tile and 8–216 px above the deck. The rider can enter from either side while rising or falling. Decorative meshes have no blocking collider. A high trick after a wall jump adds the configured `SkyRail` at 190 px above the deck. Its hanging coils leave the overlook, surface rail and cargo visible below.

The gallery uses a test route through both variants of every biome with the HUD hidden. Run `RideWallSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --540p`, then `python -B tools/EnvironmentGallery.py --walls-only`.

### Weather cycles

`MissionWeather.cs` uses the destination seed to choose the starting point and a 19–26 second interval. The final five seconds of each interval blend into the next condition. A complete cycle takes 76–104 seconds. During a biome transition the two regions sample the same clock and blend according to the rider's position.

| Biome | Repeating sequence |
|---|---|
| Industrial | Rain → overcast → sun → mist |
| Jungle, City, Verdant grove | Overcast → rain → mist → sun |
| Hills, Ruins | Mist → sun → overcast → rain |
| Mountain, Azure fjord | Overcast → snow → mist → sun |
| Desert, Basalt wastes and planetary relay bases | Sun → sandstorm → overcast → sun |
| Station, Caves | Haze → mist → haze → clear interior |
| Underwater | Haze → filtered light → mist → haze |
| Asteroid fields, orbital relay bases and warships | Orbital sky with no precipitation |
| Cinder vents, Solar storm | Persistent volcanic haze or strong wind and auroras |
| Lumen dunes, Umbra depths | Constant sunshine or faint cavern haze |

`Weather.gdshader` samples world coordinates on two surfaces. The distant surface (Z −48) includes haze and sun shafts. The foreground (Z +310, in front of the ledges) has larger, sparser rain streaks, snowflakes and windblown sand. Depth determines how fast each passes the camera. Wind drives the particles independently. Low fog drifts over the platform face. Foreground opacity drops around the rider, and the layer turns off in clear and dry overcast conditions. The HUD stays above both.

![Matched background-only and layered weather captures: rain, snow, sand and mist](art/WeatherDepth.jpg)

`MissionLighting.cs` adjusts sunlight, ambient fill and fixture brightness with the weather. Ambient wind moves the particles and debris. Only a [marked sandstorm passage](#dynamic-passages) changes the rider's speed. Weather and animated props have no collision or damage.

| Motion | Placement and behavior |
|---|---|
| Steam vents | Industrial, Station, City and Drive core; up to 24 translucent puffs expand, drift with wind and fade. `Vapor.gdshader` shapes each puff and lets it catch local light. |
| Fireflies | Jungle, Hills, Ruins and Verdant grove; 15 small insects hover in loose groups above the deck. |
| Birds | Existing flocks alternate flapping and gliding. The wing joints pivot around the body. |
| Tumbleweeds | Desert and Lumen dunes; three interlocking sprays of twigs roll along the terrain and speed up in wind. Crossing tiles are skipped. |
| Debris | Gusts carry 14 spinning pieces. Mountain and Azure fjord use ice flakes. Verdant grove mixes pink petals with leaves. The volcanic and barren regions have glowing cinders and dry grit. Metal offcuts blow across industrial districts, relay bases and Solar storm. |

`AmbientProps.cs` creates the vent geometry and reusable moving props. `EnvironmentDepth.cs` handles passing traffic, including the two [regional wildlife](#regional-wildlife) groups. Run `tools/WeatherSmoke.gd` with `--fixed-fps 60`. Allow 8,000 frames headless for the full 104-second cycle and the [daylight checks](#planet-lighting). The windowed run captures six weather conditions, wet reflections and the four daylight presets.

## Mission lighting

![Paused comparisons of Flamethrower, rail illumination, bloom, impact lights and shadows](art/LightAndShadow.jpg)

The first pair above shows Flamethrower. Look at the decking halfway between Ren and the target, beyond the reach of both the muzzle and the hit. The second pair toggles the light at the board's contact point. Look under the rail and at Ren's gauntlet. The third toggles bloom alone. In the fourth, the impact lights reach both armor and deck.

The ship and missions use the same additive HDR bloom. Most of its strength goes into the two narrowest levels. `CombatPaint.gdshader` gives grind and attack sparks a tapered core, a hot tip and a softer colored edge.

The last pair isolates the sun shadows of Ren, a crate and a raider. A single orthogonal shadow map covers the narrow playable corridor. The key light moves along the track at 33–63° elevation over the day. Solid armor, fixtures, nearby props, supports and rail hardware cast shadows. Distant scenery, passing traffic, halos, the energy board and combat trails stay out of the shadow map. `SurfaceArt` projects soft moving shadows from the three traffic lanes. The rider’s armor reflects the regional sky color. In Industrial, work lights cast wide amber pools and the smaller caged lamps light the back edge of the deck. Low fog banks drift behind the playfield.

Run `LightingSmoke.gd` windowed with `--fixed-fps 60` and `-- --mission-smoke --1080p`, then `python -B -c "from tools.CharacterGallery import lighting_gallery; lighting_gallery()"` to refresh both this sheet and [BattleWear](art/BattleWear.jpg). Each pair holds the camera, pose and simulation time fixed.

The [half-speed close-ups](art/LightingPlayback.webp) follow a landing beside a walking raider, cooling Cinder damage, a Kickflip with Flamethrower and an uphill grind. The test moves the raider at a fixed speed for the first shot. It holds jump for 19 ticks before the flip and steers against the live balance drift on the rail. To refresh the clip, append `--motion` to the windowed test and run `python -B -c "from tools.CharacterGallery import lighting_playback; lighting_playback()"`.

![Active bridge lighting, underwater rays, cave shadows and a wet deck comparison](art/Ambience.jpg)

On the crew deck, each station's lamp and overhead beam brighten gradually as Ren approaches. Reduced Flash limits this change. In missions a shadowless backlight catches the edges of armor against darker scenery. The underwater light bands and cave haze blend across region boundaries behind the playable plane. Reduced Motion holds precipitation, bubbles and passing traffic still while weather fronts and lighting continue to change. Either reduced setting steadies rail glints, lamp beams and the board's light patterns. Cracks remain visible on worn rails.

Rain darkens exposed metal and breaks nearby light into reflective streaks. `SurfaceArt.gdshader` samples up to eight fixture or salvage lights and six active combat lights. `MissionLighting.ReflectLights` submits the positions, ranges, linear colors and capped energy after the combat lights have been chosen for that frame. Reduced Flash removes the combat highlights. `WeatherSmoke` checks the live shader parameters during a blast. The two bottom panels show the same paused frame with the wet finish off and on. To rebuild the sheet, run `ShipSmoke.gd`, `EnvironmentSmoke.gd` and `WeatherSmoke.gd` sequentially in a 16:9 window, then run `python tools/EnvironmentGallery.py`.

![Industrial streetlamp and cave crystals with local lights disabled and enabled](art/LightingComparison.jpg)

The left column keeps the emissive lenses visible while disabling their light on surrounding surfaces. Both columns use the same planet lighting.

`scripts/world/MissionLighting.cs` uses one moving light direction for the shadows, planet surfaces, rings, cloud highlights and shafts. The planet theme tints the sun: icy blue for Frozen, peach for Derelict, amber for Industrial and warm white for Rocky. The sky, ambient color and energy, and sun color and energy blend over transition tiles. Low Visibility retains 65% of ambient energy and 80% of sun energy. Cloud cover and fog raise lamp output by up to 35% and 28% respectively.

| Regions | Lighting direction |
|---|---|
| Industrial, Station, City | Amber work light, muted violet interiors, cool blue streets |
| Jungle, Hills | Green canopy shade and brighter open daylight |
| Desert, Mountain | Strong warm sun and blue-white reflected snow light |
| Underwater, Caves | Dim cyan and violet fill with stronger contrast around local sources |
| Ruins | Warm late sunlight with cooler shadows |
| Asteroid belt, Basalt wastes, Relay base | Cold starlight, dusty amber sunlight and warmer work lights |
| Launch bay, Gun deck, Drive core | Blue-white hangar lighting, warm gun housings and a cyan reactor glow |
| Cinder vents, Solar storm | Orange volcanic glow and yellow arcs against a blue sky |
| Lumen dunes, Umbra depths | Bright gold sunlight and deep violet shade |
| Azure fjord, Verdant grove | Ice-blue reflections and green light filtering through leaves |

`scripts/world/LightProps.cs` defines six fixtures. Range uses mission pixels. The lighting rig multiplies the listed energy by 1.18 before pulse, weather and distance adjustments.

The [fixture comparison](art/ExtractionReview.jpg) shows the reflector cells in the work lamp and deck strip, a coil inside the caged beacon and a diamond inside the stone lantern. The bloom has ribbed seed pods. Unequal crystal faces meet along a bright spine. `LuminousGlass.gdshader` shades all six from the local coordinates of the glass. These details use the existing fixture lights.

| Fixture | Placement | Range | Energy |
|---|---|---:|---:|
| Streetlamp | Braced overhead work lamp; a tighter amber pool in Industrial | 169 (Industrial 149) | 8.5 (Industrial 10.4) |
| Beacon | Hooded cage lamp at the back of the deck; a small pool of light in the region’s accent color | 57 | 6.0 |
| DeckStrip | Front lip; only fixture on crossings, ride events, transitions and long descents | 98 | 4.6 |
| Crystal | Cluster in caves and on mountains | 127 | 5.8 |
| Bloom | Bioluminescent stalks in jungle and underwater | 132 | 6.2 |
| Lantern | Enclosed stone lamp in ruins and desert | 135 | 6.7 |

![Work lamp, caged deck lamp, deck strip, luminous bloom, lantern and crystal cluster](art/Fixtures.jpg)

`LightProps.cs` batches cooling fins, braces, cable clips, protective cages and socket caps with the deck. Each bloom grows on bent stems with veined outer petals. Crystal clusters vary in height, tilt and brightness. A separate seed at each site keeps these variations independent of fixture placement. `LuminousGlass.gdshader` gives curved lenses a bright center and a darker edge. The comparison uses a test camera that looks past foreground obstacles. Run `EnvironmentSmoke.gd` windowed followed by `python tools/EnvironmentGallery.py` to refresh it.

The generator tries four seeded locations per 1,280 px tile and skips gaps and steep grades. Eight reusable `OmniLight3D` nodes light nearby surfaces, fading out 500–680 px horizontally from camera focus. Nearby salvage uses spare lights. Pieces in a pile within 26 px share one light. The sun casts shadows; local light can pass through thin structures.

Streetlamps add a tapered translucent beam. Screen-space ambient occlusion darkens contact points around machinery and deck seams. The board's cyan light reaches 66–88 px depending on speed and fades as the board dissolves. During a grind the cyan light eases back to make room for the sparks' reflected color. `EnvironmentSmoke` checks the board's mesh dimensions and animation clock; its ambient comparison disables only the eight pooled lights.

The extraction gate, active checkpoints, live traps, pads and light strips on props illuminate nearby surfaces with short-range lights. `PlaceholderModels.Halo` backs the emissive geometry with a faint camera-facing gradient. The lens and its bloom define the visible shape.

### Route signals and patrols

![Raider, scout, trap states, pickups, checkpoint and extraction signals](art/RouteSignals.jpg)

Crossing a checkpoint lights the check mark immediately. The reflectors swing out and a cyan beam shoots straight up beyond the frame. `BeaconBeam.gdshader` accelerates the leading edge and then carries chevrons up a narrower column. Its base stays on the tilted post’s lens and its long axis follows the camera’s up vector. [Compare the original nine descents](art/BeaconViews.jpg). Reduced Motion shows the full beam with stationary chevrons. Reduced Flash dims the column and removes the bright leading edge.

On inclines, `EnemyBase.GroundContact` projects the collider center onto the floor using the uphill corner of a box or the radius of a wheel. The standing pose, knockdown, contact shadow and Caustic Wake share that point. Ground props, light fixtures and traps follow the local grade at their base. Rotate attached lights and machine pivots with their supports.

`TileLevelIndustrial` rolls for an optional local flyer on downhill runs, biome boundaries, passages, crossings and traversal events. A separate seeded roll preserves the ordinary patrol, hazard and pickup sequences. Gravity passages have a higher chance; the opening ride has a lower chance. Powered rail courses, Lockdown, Intercept and Damage Rush keep their authored encounters. Scouts never count as marked mission targets.

The [campaign gantries](art/GateStudy.jpg) show **START** under the sector sign and **EXTRACTION** on the final approach. At a guardian arena, the last board reads **GUARDIAN** with amber warning stripes. `MissionView3D.Sector.cs` keeps the starting board clear of the moving winch and places the arena warning ahead of the fight.

`RouteSignal.cs` reads the mission state through `MissionView3D`. Suppressing a trap turns off the red tips and lights the blue safety bar while the insulating sleeves retract. When `World.CanExtract()` becomes true, the amber cross above the rider switches to three green arrows and three pairs of bolts slide into their guides, top pair first. The mechanisms settle within 0.3 seconds. Reduced Motion sets the hardware directly to its final position. The arrows dim on mission completion so the [rising orbital beam](art/GateMotion.webp) stays visible. Race gates carry a vertical checkered stripe above the arch. The meshes have no collision.

The gate’s foot lights sit in recessed housings. Keep the bolt heads above the lights and the inner guides clear for the sliding locks. On the [three pads](art/Salvage.jpg), the brass grates mark a launch. Dark grooved treads mark a boost and silver ones mark a grind boost. The raised details sit behind the arrows and share the pad’s hardware batch.

`EnemyBase.Motion.cs` seeds movement from the mission and spawn position. Each patrol can advance, check its speed, withdraw or rush. Walkers accelerate toward a chosen pace and probe the floor ahead. Jumpers choose a landing before windup. Flyers ease into different heights and firing distances. A diving attack keeps its original aim. Guardians hold still during a marked strike. `CombatFeedback` projects all four corners of each rectangle that `CombatDroneEnemy` tests at release. A phase change during the warning preserves the marked area. The ride camera skips joint updates for sleeping patrols beyond the edge of the view and its shadow margin.

`GroundStride` measures actual travel. A blocked patrol settles into its stance and tread wheels stop even if the controller retains knockback velocity. Airborne legs tuck on ascent and reach down on descent. Landing speed drives the compression. Scout rotors counter-rotate on telescoping spindles and speed up on climbs. Reduced Motion holds the walking cycle, wheels, propellers and pickup rotation still while preserving the melee strike.

`PatrolRig` groups each raider’s armor by joint. The visor, hinge and grille turn with the head. The planted sole stays flat while the returning boot rolls at the ankle. As the raider pivots, the nearer gauntlet takes over the punch and the other arm draws back to guard. The swipe follows the light on the striking knuckles through straight punches and uppercuts, even if Ren crosses behind the raider.

The top row uses a test camera and stationary actors above the route. Scrap has brass gear teeth and a square hub; mineral drops retain their faceted shape and mineral color. The remaining rows show the mission checkpoint and gate.

For the [half-speed playback](art/SignalPlayback.webp), `DownhillSmoke.gd` moves one checkpoint onto the grade for the test. Run it and `RespawnSmoke.gd` sequentially in a window with `--fixed-fps 60` and `-- --mission-smoke --1080p --motion`, then run `python -B -c "from tools.CharacterGallery import signal_gallery, signal_playback; signal_gallery(); signal_playback()"`.

### Route events

The [Lockdown dome](art/RouteEvents.jpg) spans 640 px between two deck emitters. `RideEvents` builds a 48-segment collision arc from the same 320 px radius and 280 px height as the 3D shell. The camera frames both emitters and leaves room above the roof for the objective. `Lockdown.gdshader` draws a bright rim, a band at deck level and a hexagonal grid on the near face. Reduced Motion holds the sweep still. Reduced Flash dims the field and suppresses the two local lights.

Parkour uses three rings above shallow dips. `MissionView3D.Events` places each ring at the point used to check the rider’s path between frames. Passing through it removes the marker. The other [bonus events](GAMEPLAY_REVIEW.md#route-events) use the standard rails, pads, pickups and enemy models. A cyan post marks the end of each course.

For the gallery, run `EventSmoke.gd` in a window with `--fixed-fps 60` and `-- --mission-smoke --campaign --1080p`, then run `python -B -c "from tools.CharacterGallery import event_gallery; event_gallery()"`.

## Ground faces and catwalks

![Catwalk rim, industrial bracing and extractor, jungle rock and cave stairs](art/DeckDetails.jpg)

![Four rolling trails, the ravine at track level and during a fall, carved piers and an elevated bridge](art/Terrain.jpg)

`RockBed.cs` follows connected `FloorSegment` profiles across 14 regions and on every rolling trail. The visible rock extends 1,440 px below the track, past the camera during a fall. The top follows the ride samples, including the 8 px intervals on curved trails. Fractures lean across several stones and change direction with depth. Adjoining beds overlap below the shoulder. The foundation has no collision.

[Compare all 12 descents](art/Trails.jpg), including Basalt wastes, Lumen dunes and Azure fjord. In Industrial and City, the grated road runs over exposed basalt and masonry respectively. `RockFinish` also supplies the matching stone for the shelves and boulders below the road. Where the trail meets a deck, `TrailShoulder` carries loose stone across both edges and leaves the center clear. The windowed downhill test captures these joins in `user://smoke-runout-<biome>.png`.

`DeckRelief.WornFace` rounds the exposed shoulders of the upper courses. Each stone has a separate smoothing group, leaving a crease at the joint. `DeckRelief.Shelf` builds ledges into the same mesh, with a rolled lip and a sloped face that disappears into the rock below. Rock fissures continue across tile boundaries. Moss favors upward surfaces and trails over the lip in patches. Roots branch beneath planted trees. `RockJoin` mixes stone from both regions across a biome boundary and `CliffFoot` spreads boulders under adjoining piers.

Keep the rock faces separate on either side of a real jump. A translucent gradient behind the rider darkens the distant scenery below the lip. At a vertical step the upper face meets the lower floor. On a split platform the rock and deck hardware follow the lower route across the full width. The upper span has a recessed rim, narrow slab and short rear supports to keep the rider's helmet clear at the 13° camera angle.

![Close views of the open truss, hydraulic ram, plated pier and carved stone pier](art/Piers.jpg)

`DeckFoundations.cs` samples the undersides of manufactured decks to place supports and machinery. The four close-ups use a test camera below the track at the same pitch as the ride camera. Look for the pinned diagonals on the truss, seals on the hydraulic cylinder, vents and painted access hatch on the plated pier, and copper sun on the carved stone. `DeckRelief.cs` builds the deck perimeter, cut masonry, pipes and fan housings. The moving winch in `MissionView3D.Sector.cs` carries its own pulleys, cables and claw. Each arm and grip meet at a shared pin throughout the swing.

| Location | Detail inventory |
|---|---|
| Industrial, Station, City | `BayFrames` uprights, socketed braces, lower beams and hooded intakes. `FoundationRelief` round pipes with collars and deep extractor housings with eight fixed blades on larger bays. |
| Jungle, Hills | Basalt shows through uneven moss. Ledges carry clusters of trailing vines of different lengths. |
| Mountain, Underwater, Caves | Snow shelves and icicles, patterned reef rock, or basalt with embedded quartz. Mountain courses are tallest. |
| Desert | Shallow sandstone beds, rippled sediment and loose stones |
| Ruins | Cut blocks, fluted piers, copper medallions, broken columns and trailing ivy. Capped towers carry suspended seals. A recessed cross braces the two rings of the solar gate. |
| Deck edge | `PlatformLip` wraps the 44 px deck with a raised rear edge, chamfered front overhang extending 11 px beyond the slab, accent stripe, recessed web and lower flange. Each stair tread has its own lip. |
| Deck hardware | `DeckHardware` panel seams, grip grooves, projecting clamps and square fasteners. Gap markers sit forward of the clamps. |
| Support columns | Plated pier with louvers, open truss or hydraulic ram. Stepped caps and braced sockets use the same castings as the deck clamps. The hydraulic cylinder and its collars share a separate batch. Rail posts use separate saddles and foot plates. |

## Shared structures and interactions

| ID or family | Visual and behavior |
|---|---|
| Service ledge | Short shelf and upright for foreground clusters. |
| `Crate` | Cargo case, canvas pack or pressure canister with gold straps and a diamond latch. |
| `Scrap` | Loose parts, motor windings or cooling fins on a gold-striped tray. Decorative `Form.Scrap` lacks the gold stripe. |
| `MineralPatch` | Upright, leaning or fan-shaped clusters in the destination's two mineral colors. |
| `Girder` / `Pipe` | Flanged beam / conduit with repeating collars. |
| `Cable` / `Stone` / `Neon` | Twin strands / jointed parapet / illuminated channel. |
| `Wall` / `Ledge` | Three courses of staggered masonry or a projecting shelf with diagonal brackets. High wall lines use ledges. |
| `IceShelf` | Mountain shelf with hanging icicles. |
| `Rope` / `Vine` | Wrapped strands with weighted tails or trailing leaves. |
| `Truss` / `Timber` | Open triangular bays with pinned gussets / a lashed log with bark, branches and leaves. |
| `Geode` / `Spine` | Hanging crystal facets / a row of interlocking vertebrae with tapered spines. |
| `Chain` / `Induction` | Alternating forged links / copper coils around a luminous conduit. |
| `SteepRampDesc45` | Existing 1,280 px catwalk: 300 px total drop, eased shoulders, central 256 px run and 256.32 px fall (~45°). Eligible outside the opening mission when accumulated elevation is ≤ 0. |
| `SteepRampAsc45` | Mirrored 300 px climb; eligible outside the opening mission when accumulated elevation is ≥ 0. |
| Stair treatment | Roughly one in three eligible steep sections gets 16 visible treads, 16 px each. Continuous collision and rail miters keep the ride smooth. |
| Interaction markers | Green forward chevrons on boost and grind pads, gold upward chevrons on launch pads, rising violet arrows on rideable scenery, capped shock spikes, respawn beacon, extraction gate, transition, event and lockdown markers. |

### Salvage and pickups

![Crate, scrap and ore before and after collection, the three directional pads and nine salvage variants](art/Salvage.jpg)

The reinforced case, canvas field pack and pressure tank all carry a gold diamond seal. Check the end grips and vent slots on the carbon case, the stitching on the pack flap and the diamond fasteners on the tank bands. Scrap comes in a tray of parts, a motor with exposed windings or a radiator with a bent feed pipe. The same beveled gear appears in the tray, debris and spinning pickup. Ore grows in tall, leaning or split clusters with smaller crystals emerging between the front rocks. The two colors show the primary and secondary minerals.

`LootProp` owns breakage and reward rolls. The tile seed and site position select each design independently of the loot roll. `SalvageModel` seats the larger shells against the deck, including on slopes. The shell compresses on impact and throws out six crate pieces, eight scrap parts or five ore chips. The straps keep their woven texture and the ore chips retain the cut and finish of the intact crystals. They tumble, bounce and fade while the collectible drops fan out above them.

[View at riding distance](art/SalvageRide.jpg) · [Watch the pull, transfer and three break animations at half speed](art/SalvagePlayback.webp)

[Compare the original diamonds, new cuts and finished surfaces](art/MineralFinishes.jpg) or [watch all six cuts turn](art/MineralCuts.webp). Read across each row of the clip: Cinder, Verdant and Azure above Solar, Lumen and Umbra. The samples use the actual pickup meshes and show the same range of angles as the ride.

| Mineral | Shape and finish |
|---|---|
| Cinder | A chipped red cluster with hot seams around a gold core. |
| Verdant | Two uneven green cubes. Bands follow the faces of each crystal. |
| Azure | Three blue points with fine fractures under a reflective surface. |
| Solar | A gold bolt with fine parallel lines and a rolling metallic highlight. |
| Lumen | A four-pointed star with soft, pearly bands that change color as it turns. |
| Umbra | A violet hexagon with a dark inset, a bright center and narrow reflections. |

`CutGem` in `ArmorMesh.cs` builds one mesh per mineral in `PlaceholderModels`. Route pickups and loose drops reuse the same cut. `MineralCut.gdshader` samples the existing pigment and relief sheets and tints the reflections with the regional sky. The tall ore crystals, smaller growths and five fragments share this material. Each ore batch stores the mineral number plus one in the instance color’s alpha byte. The nearby glow and single glint also mark scrap gears, which have a hub on each side.

`CombatFeedback.Salvage.cs` projects both ends of the tractor beam behind the suit so the helmet hides the stream during a turn. One quad per pickup carries the taper and the moving bands. The glint on the dissolving item uses the same scan range as `Transport.gdshader`, including the fitted range on larger rewards.

Ordinary `MineralPickup` crystals lock onto the rider within 96 px of the suit before bonuses. They keep following through a fast pass or flip. Special caches and keys require contact. `MineralPickup` and `LootPickup` credit cargo once, on contact or arrival. Only the collision-free `PickupModel` stays behind to finish the pull. Keep the glow first and each mesh directly under the model so `Transport.gdshader` can dissolve the whole pickup from the bottom up over 0.22 seconds. Expired drops and the unclaimed cache disappear without a transfer.

Reduced Motion keeps the pickups still and skips the beam, dissolve and debris. Reduced Flash dims the reflections, glow, beam and scan. Both settings steady the glint. To refresh both clips, run `SalvageSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --1080p --motion`, then run `python -B -c "from tools.CharacterGallery import salvage_playback; salvage_playback()"`. The test uses a close-up camera in a live mission. Drops vary with each run.

For the three-stage comparison, keep `smoke-mineral-cuts.png` from the original and intermediate builds in separate directories. After capturing the current build, pass those directories in that order to `tools.CharacterGallery.mineral_finishes`. The test arranges six route pickups facing forward and six loose drops at an angle. The comparison uses the first row.

The pad tops provide a second cue alongside the glowing arrows. Boost pads have dark treads, launch pads have brass pistons and grind boosts have silver rails between green strips. `TileLevelGenerator` removes launch pads within one tile of a crossing’s first lip so the rider can touch down and charge. It keeps the original random draws for later props. To refresh the stills, run `RespawnSmoke.gd` and `SalvageSmoke.gd` sequentially in a window at `--fixed-fps 60` with `-- --mission-smoke --1080p`, then run `python -B -c "from tools.CharacterGallery import salvage_gallery; salvage_gallery()"`.

### Grind surfaces

![Sixteen grind profiles at the same scale and two live examples showing board contact and a worn crossing](art/GrindSurfaces.jpg)

Look for a brushed gray metal strip and paired marks at exposed ends. **Highlight rails and strike edges** outlines ordinary rails in silver, worn rails in orange-red and mineral rails in their effect color. Black rails use a cool silver rim. The ship practice rail uses the same rendering path. Wall faces, braces, crystal tips and hanging details are decorative.

Small branching cracks cross the lip of worn lines. Grinding adds strain across connected spans and repeat landings. Only the line under the board shakes, by up to 0.55 px. Jumping off stops the motion and preserves the strain. After 1.1 seconds of total contact the line drops. Outside the guaranteed worn platforms, optional steel lines have an 18% seeded chance of wear, excluding the start, gap crossings and event tiles.

A grind boost follows the span beneath its center. On collapse it stops granting speed, falls and turns with the broken piece, then fades with that debris. Once the line is grindable again, the boost returns to its original position and angle.

Four seconds after collapse, the debris fades and the rail reforms over 1.5 seconds. Cyan traces travel from the ends toward the middle as the supports fill in. All spans regain their amber edge and become grindable together with strain reset. `RailModel` follows the line’s physics timer, so opening Inventory pauses the repair. Reduced Motion stops shaking. Either Reduced Motion or Reduced Flash keeps the fade and skips the traveling light.

All sixteen profiles share `RunningStrip` in `GrindSurfaces.cs`. Its flat, 9 px wide top follows `GrindRail` exactly. Only the lower corners roll inward. `RailCap.gdshader` cuts each end along the miter through bends and uses distance along the connected line for the glint and cracks. Two grooves border the polished center; the end collars and paired marks appear only at exposed catches and releases. Supports stand upright on the sampled floor. Their tops sit lower on steeper slopes so the downhill corner stays below the board. `Ravine` and `CableCrossing` use eight linked sloping spans between flat approaches. The rider follows the 88 px or 56 px dip respectively, with the pickup above the low point.

`GrindSurfaces.cs` fits whole pairs of forged links to a chain span. Rope and vine share a three-strand twist, with matching cross sections at each repeat. Wrapped ends, inset stone diamonds and metal collars distinguish the materials. Pipe drains, truss plates and cable saddles sit below the contact line. Biome fittings follow the distance along the crossing and skip bends that would cut through the plate. Leaves, coral forks and crystal clusters grow at irregular intervals within those clearances.

Center each collar on its beam. The wall and ledge sit farther back than the grind cap. On intact industrial and neon lines, `Scenery.Part` with `striped:true` paints three slashes on both faces of a fitting. Omit this paint on worn lines. `RailCap.gdshader` draws the contact strip and the cracks independently of the fittings.

### Mineral rails

![Live grinds on six mineral rails and plain steel, plus the optional Umbra catches between Parkour rings](art/MineralRails.jpg)

After the opening ride, one in three eligible lines rolls a mineral. Most match the region. On the tile immediately before or after a biome change, one in four mineral rolls borrows the neighboring region’s mineral if available. Basalt wastes and planetary relay bases use the primary and secondary deposits respectively. A region with no local or neighboring mineral keeps its steel rails.

| Strip and marking | What the grind does | Home regions |
|---|---|---|
| **Cinder** · red-orange vents | After 1.8 m, then every 4 m, throw sparks that hit enemies within 5 m, including flyers. | Industrial, Cinder vents |
| **Verdant** · green crosses | Repair 2% of maximum hull per 3 m while damaged. Five squares below the balance meter show remaining repairs. Full hull preserves charges. | Jungle, Rolling hills, Verdant grove |
| **Azure** · ice-blue snowflakes | After 1.8 m, then every 7.5 m, a frost wave travels 10 m ahead. Chill slows enemies by 40% for two seconds and sets up [Shatter](TRICK_SUBMODULES.md). | Snow peaks, Underwater, Azure fjord |
| **Solar** · yellow chevrons | Accelerate toward 120% of the usual rail speed limit. Carry the speed into an ollie or off the end. | Sky city, Solar storm |
| **Lumen** · pearl-white diamonds | After 3 m, **PRISM READY** means the next projectile will be blocked. Leaving starts a one-second countdown under the cargo display. Contact and hazards bypass the prism. | Desert, Ancient ruins, Lumen dunes |
| **Umbra** · black with silver edges and paired clamps | Sticky traction holds the board uphill and keeps balance centered. Arcs link the board to the rail. Look for the infinity symbol. | Caves, Umbra depths |

The whole connected line shares one effect and its remaining charges. Passing a joint, turning back, remounting or returning from a checkpoint never refills a spent line. Mineral lines cannot wear out. The random roll skips the starting tile, events, crossings, hidden rails and authored worn lines. Campaign and solo trials use the same placement sequence; solo trials skip random wear. In Caves and Umbra depths, the Parkour event adds two black rails between the three rings. The deck route remains open.

### Grind segments

![The five new powered courses, a charged takeoff and three simultaneous transfer bonuses](art/PoweredCrossings.jpg)

Gaps in Caves and Umbra depths always get a powered crossing on new routes. Elsewhere the chance is one in three. `RailCourse` supplies eight layouts in each of 22 biomes. The powered lines use black Umbra traction and a motor tuned for each jump. Hold grind to mount the entry from the deck. The lines boost on capture. A checkpoint precedes the 39.2 m gap (43.7 m on Cascade). The white needle tracks distance to takeoff; the upper bar shows jump charge. At a quarter charge or more, release over the last 3.4 m marked in gold. The launch accounts for gravity, speed and the next landing. Keep holding grind through the gap. Steering and tricks still use the normal controls.

| Powered crossing | What to watch for |
|---|---|
| High Step | Climb to a higher landing, then follow the local bank. |
| Switchback | A dip or rise leads to a higher final step. |
| Long Jump | A faster motor carries the board over two wider gaps. |
| Helix | Two blue ribbons spiral behind the bank. Only the black rails catch the board. |
| Breakaway | The worn entry shakes and drops as you leave it. Catch the sticky rail beyond it. |
| High Road | At 90% charge the blue landing arrows switch to gold above the upper rail. Catch it for two extra minerals. Both paths rejoin at the last jump. |
| Steam Lift | Geysers erupt through both gaps as the rider approaches. The gold strip sets the arc; the spray adds no second impulse. |
| Cascade | Four lines descend from a high crest. Charge again on each landing for three jumps. |

`MobRoster.RailPatrol` pairs a board rider on the second line with a flying interceptor over the last transfer. The rival follows the actual joints, crouches to attack and can jump to the next rail alongside the player. Chill slows the rival through bends and jumps. Stagger stops it on a rail; a midair hit lets it finish the arc to its landing. A committed warning keeps its position through release. Twin exhaust trails follow the interceptor's banking pods. The defeated rival and board tumble separately after combat settles. Each region has its own pair, paint, equipment and attack combination. Solo races omit both enemies.

Each standard pass gets one of the following [eight layouts, shown at ride distance](art/GrindLines.jpg). It uses a spare terrain slot after the regional profile or takes the late traversal slot. The introductory mission keeps its training sequence. Every layout has a continuous lower deck and a mineral on the elevated route.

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

Authored surfaces take priority over the ordinary biome pool. Biome details include striped industrial plates, station latches, jungle leaves, meadow flowers, desert wraps, mountain icicles, underwater coral, cave crystals, ruin inlays and city light bars. Suspended lines default to vines in Jungle, Hills and Underwater, chain in Industrial, Station and City, and wrapped rope elsewhere.

## Dynamic passages

After the opening mission, `MissionRoute.AddPassages` fills up to two ordinary terrain slots per pass. It leaves at least two segments between passages and keeps the long descent, events, crossings and grinding challenges intact. Rival warships reserve the first pick for a gravity outage. `PassageTile` owns the collision surfaces and rider transfers. `PassageModels` renders them in the mission view.

Regional passages avoid the tiles immediately before events and on either side of a crossing. Asteroids prioritize a Gravity Pocket. Other eligible slots have a 75% chance of their regional passage. Each of the seven effects has three layouts. A first clear records `TrialBiomePassages`, `TrialExpandedRoute`, `TrialNewCrossings` and, if the course includes the asteroid drop, `TrialGravityDrop`. Earlier trials retain the corresponding generation rules. A same-day sprint record also keeps its course version.

The first snow and shale slide from the back of the slope on the warning clock. Soil splits before thorn roots rise. Reef fish beat their forked tails and scatter, bubbles part and floating salvage lifts away as the board approaches. Branching lava seams brighten near a vent. The sandstorm blends the two currents after sampling each at its own speed so their boundary stays smooth on long rides. Paired windsocks still point in opposite directions with Reduced Motion enabled. These reactions add no collision shapes.

| Passage | Cue and effect |
| --- | --- |
| Gravity Pocket | Rocks, drums and crates tumble slowly and bounce at the rims. The lower shelf sits 18, 24 or 27.8 m below the lip. Gravity falls to 38%, easing back to normal between 7.5 and 12.25 m above the lip. Beyond the ledge, descent tops out at 9 m/s until the field ends. |
| Reef Jets | Two closely spaced vents, two widely spaced vents or three in sequence. Bubbles rise past the top of the view. Each jet lifts the board about 7 m. Jump more than 4.3 m above the mouth to clear the trigger. |
| Lava Geyser | One, two or three eruptions throw molten drops into smoke. Pass within 7.5 m above a vent for a launch to about 12 m. Both kinds of vent rearm when the rider leaves the mouth. |
| Sandstorm | One long gust, two gusts or three shorter gusts with calm stretches. Paired windsocks mark each change. Forward speed drops to 66% in the low dust. Above the split (2.3–4.25 m), the current pushes a moving rider toward 155% speed. |
| Avalanche | Snow peaks and Azure fjords. Snow breaks away from the rear bank and rolls across the track in a broad front. |
| Landslide | Basalt wastes, caves, ancient ruins and Umbra depths. The rock shelf sheds a shorter, faster wave of boulders. |
| Thorn roots | Jungle, rolling hills and Verdant groves. Watch for shoots and loose soil before the thorns grow to 3.4 m. |

`TerrainHazard` places a single central hazard, two spaced hazards or three in succession. The rider triggers a crack or creak within 12.8 m. The initial approach sets the timing, so braking lets a wave pass. Each site can inflict one hazard hit per approach. A jump over the active height clears it. The rendered front uses the same physics position and growth as the contact test. Reduced Motion keeps the warning and active front while suppressing decorative shaking.

![Four regional passages and four starting hours on the Hills test course](art/RegionalPassages.jpg)

[Watch the launches at riding speed](art/RegionalPlayback.webp) and [the crossing and three dodges](art/TransferPlayback.webp). `BiomeField.gdshader` draws the currents behind the board. `VentMouth.gdshader` displaces a subdivided surface across the deck, with a churning center, ripples, broken crust or foam and a wave on contact. `VentSpray.gdshader` animates one batch per vent, including a splash where the board hit the jet. Reduced Motion freezes the currents, vent mouths, spray, cargo and windsocks. Both accessibility options suppress the extra burst. The launch, drop and wind physics stay active.

To refresh these samples, run `BiomeSmoke.gd` and `WeatherSmoke.gd` in sequence with `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p --survey-seed=731`. Add `--motion` to the Biome run, then run `python -B -c "from tools.CharacterGallery import regional_gallery; regional_gallery(motion=True)"`. The first four panels use a test route. The last row shows the starting hours on the Hills course.

Run `TransferSmoke.gd` with the same options for [rail and hazard stills](art/RailTransfers.jpg), then with `--motion` for playback and `--polish --survey-seed=731` for the five newer courses. Run `python -B -c "from tools.CharacterGallery import transfer_gallery, powered_gallery; transfer_gallery(motion=True); powered_gallery()"` to refresh the samples. The clips use the full-kit fixture with damage disabled on the crossing. `--polish` injects a hull hit on Steam Lift to check the clean retry. The test runner repeats this pass with `--campaign` for starter gear, normal damage and rival defeats on later attempts.

For the mineral comparison, run `MineralRailSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --1080p`, then run `python -B -c "from tools.CharacterGallery import mineral_gallery; mineral_gallery()"`. Its test route places the six local lines side by side, followed by steel, a borrowed mineral and two Parkour events.

![Lifts, gates, cascade, inverter, Crystal Hollow, river rapids, lava, frozen lake and Powder Falls](art/Passages.jpg)

The passage walls use the same machine bays or stone relief as the approach. `Cascade.gdshader` stretches the flow between the cliff edge and basin. `PhaseGate.gdshader` shares one field material between the entry and exit coils. Both pulse on transfer. `CombatFeedback.Passages.cs` draws sparks at the lift guides, energy gathering at the inlet and spreading from the outlet, arcs around the inverted rider and streaks during a drop.

`PassageChannel` builds the chute from the same 8 px samples as `DownhillRun.AddSurface`. The far bank widens around the runout while the board lane follows the floor. `Channel.gdshader` blends fast streaks into slower ripples, molten crust or stationary ice plates. Powder Falls has a wind-sculpted snowfield and a widening cloud of snow falling from the lip. The rear bank and its rocks, plants and crystals have no collision.

`CombatFeedback.Spray.cs` draws [the board's wake and landing effects](art/PassagePlayback.webp). Spray follows the floor normal and grows with speed. Droplets, ice shards and hot sparks detach in world space, and hard landings throw material to both sides. Snowy stretches and Powder Falls retain two compressed grooves for up to 3.2 seconds. Samples sit nine pixels apart in world space, with a shared limit of 160 segments across surface types. Lifting off breaks the trail. A gate transfer clears it.

Flexible plants bend in the board’s wake, then swing back as the rider passes. `AmbientProps.StirPlants` tracks a second, slower wake that pulls the tips in the opposite direction. The strength decays when Ren stops. Long jumps between locations reset the wake. Reduced motion freezes the foliage and removes the grooves and spray.

The downhill push runs from x=144 to x=784 while moving right on the chute. It stops accelerating at 2.15× ground speed and preserves the rider’s existing boost timers and faster arrivals. Frozen pools use 15% of normal coasting friction. On the three high falls and the asteroid drop, the camera looks down toward the landing and widens the view with descent speed. Steady camera keeps the normal zoom.

Reduced Motion holds the flow, gate and arrows still, replaces the moving arcs with fixed ones and removes the spray, sparks and streaks. The lift and hatch continue to follow their collision surfaces. Reduced Flash dims the effects, holds the chute and pool textures still and disables the extra combat lights.

The lift, hatch and lockdown markers use `SignalMark.Caution`. `Enamel.gdshader` paints the warning stripes on both sides in local coordinates so they turn with the hatch. The hinge pins and roller hubs move with their panels. The phase gate's copper bands, cyan coils and four amber locks all rotate around the same center.

Place each tile before adding it to the scene tree. Godot registers the lift's `AnimatableBody2D` at that world position. The car mesh follows `LiftTop` on the physics body, including the first moving frame. The amber guide on the right ends flush with the upper deck. The one-way platform can descend past a rider waiting below.

In Crystal Hollow, quartz hangs from the chamber roof behind the board. The broken rim of the cave wall slopes down into the exit ramp. To refresh just the passage gallery, run `PassageSmoke.gd` windowed as shown below, then `python -B tools/EnvironmentGallery.py --passages-only`. Append `--motion` to both commands to refresh the half-speed playback too.

| Passage | How to ride it |
| --- | --- |
| Falls | Coast off a 360 px cliff, land below the cascade, then ride a steep 210 px descent. Release directional input in the air to avoid spinning. Desert cliffs spill sand, industrial cliffs spill coolant and Cinder cliffs spill lava. |
| River rapids / Lava run / Frozen lake | Ride a 464 px descent to a pool in Jungle, Rolling hills, Caves or Verdant grove. Skim a 528 px lava flow in Cinder vents or a 576 px ice chute in Snow peaks or Azure fjord. All three reward surface contact with extra speed. |
| High falls lift | Take the 388 px lift to a short ledge above a 688 px waterfall. The edge turns green at the top. Keep holding right as you roll off to stay level, or ollie for a trick. |
| Plunge gate | Drop 624 px into the basin and ride through the lower ring to climb 384 px to the exit. The portal carries your velocity and jump charge. It clears manual links and the momentum meter. |
| Powder falls | In Snow peaks or Azure fjord, hold right off the snowy ledge for a 560 px drop. Land in powder and coast across the snowfield with normal friction. |
| Freight lift | Roll aboard, steer, charge a jump or do tricks during the 260 px ascent. The edge turns green at the upper dock. The lift waits through a jump above it and returns once you clear the platform. |
| Gravity inverter | Enter the arrows on the ground. The field flips the rider during a guided ascent and releases them upright with an upward and forward boost. |
| Gravity outage | Cross either cyan boundary on a rival ship. Boosters engage between x=128 and x=1152. Thrust with the arrows or left stick, release to drift and hold grind to brake. Aim for the high mineral. Flight is bounded 16–174 px above the floor. Gravity resumes on exit. |
| Phase gate | Ride or ollie through the lower ring. At both Phase Gate and Plunge Gate, the camera pans to the upper ring over 0.30 s. A cyan pulse represents Ren until it reaches the exit. Reduced Motion cuts to the exit. Speed, jump charge and height above the floor carry across. If you clear the ring, landing on the lower floor beyond it also triggers the transfer. |
| Trapdoor | Jump the striped panel to stay above, or ride onto it to open a lower route with a mineral pickup. Stations, factories, relay bases and rival ships hide a depot; other biomes hide a crystal cave. Both routes rejoin before the exit. |

## Verification and replacement

Run from the project root with Godot 4.6.3 .NET. Run smoke scripts sequentially because they share a test save. `--1080p` sets the window size after the test preferences load.

```sh
dotnet build
godot --headless --script res://tools/RouteSmoke.gd -- --mission-smoke
godot --windowed --fixed-fps 60 --script res://tools/FrontierSmoke.gd -- --mission-smoke --campaign --survey-seed=731 --1080p
python tools/EnvironmentGallery.py --frontier-only
godot --windowed --fixed-fps 60 --script res://tools/PassageSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/CrossingSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/RidingSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/DownhillSmoke.gd -- --mission-smoke --1080p --all-biomes --survey-seed=736
godot --windowed --fixed-fps 60 --script res://tools/ShipSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/EnvironmentSmoke.gd -- --mission-smoke --1080p --survey-seed=731 --props
python tools/EnvironmentGallery.py --props-only
godot --windowed --fixed-fps 60 --script res://tools/WildlifeSmoke.gd -- --mission-smoke --1080p --survey-seed=731 --motion
python tools/EnvironmentGallery.py --wildlife-only --motion
godot --headless --fixed-fps 60 --script res://tools/WeatherSmoke.gd -- --mission-smoke
godot --windowed --fixed-fps 60 --script res://tools/WeatherSmoke.gd -- --mission-smoke --1080p
python tools/EnvironmentGallery.py
```

`RouteSmoke` checks 2,500 standard routes and 2,500 approach plans, deck seams, rail links and mission scenarios. `StagesSmoke` checks both passes of three live approaches. `FrontierSmoke` launches the 12 new biomes from a test campaign and checks that the landmarks match the route. It checks for one parked interceptor per launch bay and one shared mesh across the route. A windowed run also checks the depth of each scenery layer, the orbital sky on asteroid and boarding routes, and the mineral settings on individual cliff meshes. Add `--ride` to ride every regional approach.

`EnvironmentSmoke` builds a synthetic 40-tile gallery with flat, shallow, descending and ascending samples for the original ten regions. It checks both texture arrays, the moving landmarks, the weather and lighting controls, both stair treatments and continuous floor contact through a descent and climb. The windowed run saves `user://smoke-environment-00-0.png` through `09-3.png`. Add `--props` for two sheets of regional models from all 22 regions. The gallery script uses Pillow and the Windows Godot save path. Neighboring landmarks can appear at biome boundaries.

The windowed environment check reads back rock transforms, column materials and terrain joins. It checks that the main ceiling crystals start inside the bounds of individual roof stones and that cactus stems clear the sandstone arches. `SceneryFixtures` samples 16 placements per constructed model and 96 per natural model against their reserved widths. It checks full rotor sweeps, hoist swing limits and a tile seam. The test also checks the depth order and projects foreground bounds at the riding camera's pitch. The four pier designs use `user://smoke-pier-{00,01,08,09}.png`. A second camera looks past the deck and weather for the corresponding structures (`smoke-works-*.png`) and six natural ridges (`smoke-grove-02.png` through `07`).

`EnvironmentSmoke` also checks the depth of each traffic lane, the hull, fairing and lamp batches on each ship, shared wing and tail meshes, and the finishes on the plants, crystals and regional landmarks. It toggles Reduced Motion to check that each flock or school holds its pose and then resumes moving.

`WildlifeSmoke` uses a Practice route with one flat sample per biome, a rolling descent and a gap. It keeps the pads, rails and loot props while removing patrols and random mineral drops. It checks the 22 pairs, shared meshes and materials, tail UVs and tangents, foot placement, pauses, turns, idle gestures, escape arcs, offscreen returns and Reduced Motion. A windowed run checks the depth between passing groups and records one ride view and one isolated pose per biome. `--motion` records six close-ups, four six-second walks and two passes with Ren riding in opposite directions. Omit it from both commands to regenerate only the still galleries. `FrontierSmoke` checks ground animal placement in live campaign layouts.

To compare two builds, copy the earlier `user://smoke-wildlife-??.png` portraits to `_staging/wildlife-before/`. Repeat the windowed run with the same seed, 1080p resolution and motion setting to match the poses. Run `python tools/EnvironmentGallery.py --wildlife-before _staging/wildlife-before` to rebuild the comparison.

To refresh [the scenery and ship comparison](art/WorldComparison.jpg), run `EnvironmentSmoke.gd`, `RespawnSmoke.gd` and `ShipSmoke.gd` sequentially on the earlier build with `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p`. Copy the matching `user://smoke-*.png` captures into `_staging/polish_world/before/`. Run the same tests on the new build, then `python -B tools/EnvironmentGallery.py --world-before _staging/polish_world/before`. The script crops both sides from the same camera coordinates. Moving actors and rewards can differ between runs.

For the final parallax comparison, the test clears enemies and shots, then moves Ren 155 px right, 100 px up and back to the starting point. Under both motion settings it checks that the scenery stays fixed in world space and that nearer points travel farther on screen. Compare the treetops and tower roofs between the second and third frames, then check that the scenery returns to its starting position in the fourth frame. Wildlife and wind keep moving during the standard capture. A separate step to 450 px/s checks the initial camera response, peak pan speed and sight distance after 36 ticks.

`EnvironmentSmoke`, `PassageSmoke` and `DownhillSmoke` measure projected layer heights on both 45° ramps, the freight lift and long descents. Vertical travel should decrease with distance. `DownhillSmoke` follows the same grove through the last grade to catch a loss of movement at low elevations. `EnvironmentSmoke` checks the maximum reach of a rotated mountain against a planet with the largest rings, even when the seed produces smaller features. `RidingSmoke` compares the ridge and skyline through a moving flip. `PassageSmoke` and `ArcadeSmoke` check sky and weather coverage at all four screen corners during a waterfall plunge and at both tilt limits in photo mode.

The survey seed reproduces the 12 downhill captures. Omit it to sample a fresh set of missions. Use `python tools/EnvironmentGallery.py --trails-only` to refresh just this sheet. If the window loses focus and clears held actions, `DownhillSmoke` logs the tick and presses right again. Every descent must still cover the full test distance with zero airborne frames.

`PassageSmoke` checks projected helmet clearance beneath the bridge, stages a fall and rides across the jungle–ruins boundary. `DownhillSmoke` checks four trail profiles by default. Add [`--all-biomes`](GAMEPLAY_REVIEW.md#verification-and-remaining-playtests) to cover all 12 downhill starts. The terrain sheet uses captures from all three scripts. To refresh the historical comparison after capturing the [character gallery](#rider-and-track-visuals), run `python -B tools/CharacterGallery.py` followed by `python -B tools/EnvironmentGallery.py --compare`. This reads the older artwork from Git revision `000da79`.

The windowed tests project the cliff triangles at the riding camera's tilt, then sample every 16 px across intact ground to check for openings down to 1,400 px below the track. At exposed edges, `PassageSmoke` and `CrossingSmoke` check both outlines, their depth and that no rock triangle bridges a gap. The crossing fixtures include a double jump, a long cable and landings at different heights.

`CrossingSmoke` checks the 16 profiles, including the end marks, chain distance and joints on live rails. In a windowed run it applies the shader's bevel correction before checking the fittings and supports for vertices above the contact line, including on slopes. It captures the first grind and rides the lower route in the original ten biomes. It measures shake across a connected worn line, checks collapse and repair, and verifies that jumping off stops the motion while preserving wear.

Replace silhouettes in `Scenery.Draw` using the same bottom pivot and nominal 100-unit height. Keep gameplay shapes in `BuildGrindSurface` and `BuildBreakable` aligned with their 2D owners. Far silhouettes and collision-backed deck rendering live in `PlaceholderModels.cs`; `MissionView3D.cs` controls camera motion and framing.
