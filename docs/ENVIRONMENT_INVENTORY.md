# Mission environment inventory

This is the active art and level guide for the [3D game](../README.md). The mission view and crew deck share the articulated rider and energy board. The [2D prop catalog](PROP_CATALOG.md) is historical reference.

## Building for the ride camera

Use `MissionView3D.Point`'s mapping `(x, y) → (x, -y, z)` when matching meshes to simulation coordinates. Preserve the ride surface and board pivot through slope changes. Author decoration in depth layers; keep the route, warning cues and rewards readable through the tilted orthographic camera. Verify ship and mission poses with the shared `RiderModel`.

`MissionRoute` chooses segment types. `TileLevelGenerator` places the gameplay surfaces. Pair `PassageTile` transfers with `PassageModels` visuals, and use the same samples for `DownhillRun` collision and deck relief. Check that moving platforms, broken lines and their replacements appear at the positions where the rider can actually interact. For role-specific trick cues, see the [combat playtest](GAMEPLAY_REVIEW.md#trick-combat-and-loot).

![3D rider, energy board, biome lighting and crew deck](art/RidePreview.jpg)

[Compare the scenery and ship with `91fd634`](art/WorldComparison.jpg). The first five rows show the same close-up views in all ten regions. Below them are the three passing ships, four pier designs, the Hills skyline, two descents, breakable salvage and the crew deck. Check the warning lights and the amber grind line at riding distance.

[Earlier comparison with `000da79`](art/BeforeAfter.jpg). Look below the flat hill track for the continuous rock face and behind the snowy descent for the base of the peaks.

### Title and opening shots

![The title, Ren on the ore rail, the fleet, the stripped ship and Iva's signal](art/Opening.jpg)

`OverdriveMenu` frames Ren against a striped sunset on the title screen. Pause keeps the right side of the ship or mission in view. `MenuArt.Sunset` also backs Ren in settings and inventory. `GameUi.PortraitView` renders the models once per view with their own camera and lights. Inventory and the cover use two poses of `RiderModel`.

The [Overdrive interface](art/Overdrive.jpg) uses a 960×540 logical canvas. `GameUi` shares the fonts, palette, focus styles, angular frames and segmented meters across stations, equipment, results and the HUD. `EquipmentArt` supplies the mineral colors, module symbols and quality markers. `GameUi.FollowInput` updates open screens when the player changes devices or remaps a control. Standard buttons still handle navigation and activation, including those with custom faces.

`OpeningSequence` reuses the cover pose, Hangar mining ship and Storm Carrier. The stripped ship shares the convoy's hull mesh, with the damage shader applied and the drive lights removed. In the final shot, the trace follows the four intervals in `GameAudio.KnockIntervals`, even with sound muted. **Steady camera and reduce motion** shows the complete trace from the start. **Reduce impact flashes** removes the expanding rings. Run `MenuSmoke.gd` windowed followed by `python -B -c "from tools.CharacterGallery import opening_gallery; opening_gallery()"` to refresh this image.

### Crew deck equipment

![Five station displays, hangar expedition states and the active bridge](art/CrewDeck.jpg)

`ShipDeck.Equipment.cs` builds the five displays. The Foundry vessels cycle independently. A rotating gear sits between the Augments tools. `StarChart.gdshader` draws the Bridge globe beneath its orbital marker. These three displays are decorative. The Systems scanner passes over a power core with two five-step meters: hull on the left, ollie on the right. The lower strip highlights the station in reach. A static nebula behind the ship windows uses the orbital setting of `Horizon.gdshader`.

Follow the colored pipe couplings above the machinery to identify the bays. The Hangar shows the mining ship while docked, three directional arrows during an expedition and cargo crates on return. The crates signal availability; the Hangar menu gives the exact yield. Collecting clears the crates. Ship size follows mining ship level. Reduced Motion freezes the equipment and the passing cargo tug while the meters and expedition status continue to update.

Run `ShipSmoke.gd` windowed at 16:9 with `--fixed-fps 60` and `-- --mission-smoke`, then `python -B -c "from tools.CharacterGallery import ship_gallery; ship_gallery()"` to refresh the gallery.

![Bridge previews of a frozen planet, rocky planet, abandoned ship and abandoned station](art/Destinations.jpg)

`OrbitPreview` reuses four renders as you browse: a ringed planet, a cratered planet, the opening's stripped mining ship and the station biome's docking ring. Rocky and derelict planets have a small companion whose position follows the site's seed. The Bridge shows site totals and plots the four landing areas. A ring marks the selection, filled points mark visits and green marks cleared areas. The guardian signal appears at the center of the sector's first discovery after 20 area clears. The scanner, planet outside the ship, rings, atmosphere and reflected light change color with sector travel. In the Hangar, the expedition and drill previews follow their own selections and use the primary and secondary mineral colors respectively.

`CampaignSmoke.gd` ends with four test sites in memory. It checks preview reuse on the Bridge, independent Hangar selections and that browsing leaves the saved campaign unchanged. To refresh the previews, run it windowed at `--fixed-fps 60` with `-- --mission-smoke --campaign --1080p`, then `python -B -c "from tools.CharacterGallery import destination_gallery; destination_gallery()"`.

### Rider and track visuals

In missions Ren looks toward enemies within 300 px ahead, favoring those winding up attacks. The glance eases out during flips, grabs and recovery. It only changes the helmet pose and is captured in race replays. Watch the Siege Walker’s feet alternate as it walks and spread as the mortar charges.

Grass, ferns and kelp at the track edge bend in the direction of the passing board or the moving enemy nearest the camera center. Speed controls the bend, and heavier enemies disturb a wider patch. Roots stay fixed. Reduced Motion disables this effect and the rider’s glances.

`RiderModel.cs` follows the controller's body and board transforms. Ren’s chest turns about 22° toward the camera at rest, while the helmet faces down the route. The arms share a shoulder line and bend equally at rest. The riding pose supplies the forward reach, counterbalance and tuck. Keep the shoulder mounts mirrored in torso space so a turn never exposes a staggered joint.

**Changing direction:** [Watch both turns at quarter speed](art/Turning.webp) or [compare five frames](art/Turning.jpg). On the ship and in missions Ren turns through the front view in 0.20 seconds. The helmet leads, the torso dips and the arms counterbalance. Stopping preserves the last stance. Reversing again midway retraces the same arc. Reduced Motion applies the destination pose immediately.

`FacingTurn` tracks the requested direction and the rendered angle separately. Build the turn around the rider’s local upright so slopes and airborne rotations carry the entire pose. Steering, collision and attack timing stay on the simulation clock. The board keeps its own pivot. During a held grab the fingers stay on the original contact points even if Ren turns around. Recovery uses the impact direction for the hand plant. The race ghost replays the recorded pose directly.

`EnergyBoard.gdshader` runs on a curved mesh with extra cross-sections at the nose and tail. `RiderModel.BoardSurface` supplies the same vertices to the mesh and the grind clearance check. The conductors fork around the seal on the underside, and the graphite inserts carry the equipped mineral color through flips. The hover rings and light follow the board and nozzle.

**[Rider gear](RIDER_GEAR.md):** Ren starts in gray armor with a black visor and a white board and hover beam. The Visor mineral tints the glass, the Hull repaints the armor, and the Board colors the deck, hover rings, light, reflections, jets and wake. Keep the paint on the rider's own mesh instances: the inventory preview, live rider and ghost can share geometry. Preserve bare metal, ivory accents and status lamps. Some older gallery images show Ren's earlier colors. [Compare the current rider and drop models](art/RiderGear.jpg).

`PlaceholderModels.GearDrop` builds three collision-free silhouettes. The first eligible defeat reveals the rolled bonus cargo. `PickupModel.Reveal` holds it above the moving pack, then draws it into the pack. `CombatFeedback.Drops` projects a separate label for each trick, rider piece and loose part, including its minerals and quality bolt. Labels move beside Ren when a jump leaves too little room overhead. The campaign handles settlement even with no visible pickup.

`FloatDeck` uses damped springs for travel, pitch and roll. Acceleration slides the deck and turns the nose slightly. Takeoff, vertical speed, gravity and steering change the angle in flight. The floor probe eases the board back to its pivot before touchdown. Grabs and flips reset the springs and blend out the last offset over 95 ms or until the grip closes. Grinds, recovery, death and Reduced Motion clear the offset immediately. Collision and landing checks use the controller.

The [half-speed movement clips](art/MovementPlayback.webp) show a free jump, two hits on a raider, a Briar Hare pounce and a Pursuit Dart dive. Run `MotionSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --1080p --motion`, then `python -B -c "from tools.CharacterGallery import flight_playback, turn_gallery; flight_playback(); turn_gallery()"`. The turn comparison records every frame with a close-up camera. The test moves the rider across each enemy to trigger a change of facing.

When Ren spins head-first toward a floor, `PoseClearance` checks the last 54 pixels beneath the controller. The rider and board meshes move up together to keep the helmet visible until recovery. Ghost recordings, the shield and the board trail use that pose. Collision, damage and landing checks still use the controller. `PassageSmoke` checks the inverted descent into the trapdoor chamber.

`VistaModels.cs` batches the middle-distance scenery by mesh shape. `SurfaceArt.gdshader` projects pigment, relief and fine grayscale grain onto the deck and foundation faces in world coordinates. `RailCap.gdshader` uses local distance so the highlights follow the rails through inclines. The moving glints, projected light cones and board light have no collision geometry.

The cliff material mixes two rotated scales of stone grain. Hills and jungle have moss, desert rocks have warm sediment bands and ice has narrow bright seams. Frost softens the glare on sunlit ice facets. Tall trackside props sit behind the player. The front row uses short grass and low debris to keep the helmet and attack cues visible.

### Surface textures

The [pigment sheet](../assets/materials/Surfaces.png) and [relief sheet](../assets/materials/Relief.png) each contain 36 tiles at 256×256. `SurfaceMaps.cs` converts each sheet to RGBA8 once and splits it into repeating layers before building mipmaps, so distant samples stay inside their own material. The two arrays together hold about 24 MiB of texels with mipmaps, including 5.3 MiB for the last two rows.

Run `python tools/SurfaceTextures.py` with Python, Pillow and NumPy to regenerate both sheets and the [nebula panorama](../assets/materials/Nebula.png) from fixed seeds. The environment finishes reuse the existing grain and have a separate seed for geology so the earlier textures and sky stay unchanged. Reimport the PNGs in Godot after baking. The game does not require Python.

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

Keep the layer order aligned with `FinishMap`. `SurfaceMaps.gdshaderinc` reads normal X and Y from red and green, and roughness from blue. The pigment sheet modulates the existing palette. Cliff textures follow world coordinates; armor and grind surfaces use local coordinates. Opaque scenery stores the layer index in instance color alpha, leaving the plant bending data intact. `ArmorDetails` uses vertex alpha so the fittings on one joint can combine alloy, carbon, copper and paint in a single draw. Glass, board energy, warnings and effects keep their own shaders.

The combat shaders share a repeating 256×256 [effect texture](../assets/materials/EffectFlow.png). Red stores cloud density, green stores turbulence and blue stores fracture seams and facet values. A second 256×256 [damage texture](../assets/materials/ImpactWear.png) stores soot, cracks and exposed metal in the same channel order. Clamp this texture at the edges. `SurfaceMaps` generates mipmaps for both once and treats their channels as data. Regenerate both with `python tools/EffectTextures.py` using the same dependencies as the surface sheets.

### Materials and markings

`Enamel.gdshader` anchors grain, painted bands, vents and large panel seams to each moving part. Use `Hull` for chamfered machinery, `Cowl` for rounded housings and `Plating` for robot shells. `Scenery.tres` switches the same shader to per-instance color and cooler lower faces on batched scenery. Keep these meshes centered with unit dimensions before scaling. Natural trails and cliffs share `SurfaceArt` in world coordinates; ice has a smoother finish. Keep the paired ivory slashes on the deck shoulder, away from the amber grind edge and red hazard lip.

`VistaModels.cs` shares rounded castings, collars and vessels across machinery, piers, rails and the crew deck. `UV2 = (2, 0)` marks the castings; `(2, 1)` marks cylindrical parts with short end caps. The vertex shader limits the bevel length after scaling, so a long beam keeps its full span. `fitted_panel` fits whole repeats of a door, grille, solar array or carving to the part. Leave deck samples, rail miters, moving anchors and collision shapes independent of these finishes.

[Compare the armor and board before and after](art/ArmorComparison.jpg) or see the [earlier rider cleanup](art/RiderComparison.jpg). Ren’s helmet curves back from a low brow over a convex visor. The chest tapers into the waist and the shoulder caps curve around the arm hinges. Keep the ivory stripes, winged parcel, cyan lamps and dark glass readable at riding distance. The visor picks up a double glint and the local skyline as Ren turns.

`Sweep` in `ArmorMesh.cs` builds closed shells from rings of height, radius and horizontal offset. A power of 2 makes a circular section; higher values give the sides a flatter center. Use the cached profiles for matching rider, equipment and patrol parts. Keep the mounting points fixed. The wrist cuff and finger pads travel with their respective joints so the fingers can close around the board.

The [armor markings](../assets/materials/ArmorPrints.png) are twelve 256×256 masks. Regenerate them with `python tools/ArmorPrints.py` and Pillow, keeping the order in `PanelPrint`. Red shades recesses and their rims (128 is neutral), green adds ivory and blue adds brass. `SurfaceMaps` splits and mipmaps the masks once. `PrintPanel` selects a design for each pair of sides, the ends and the top in local coordinates. The hardware shader uses the same sheet for hinge bolts and sensor bezels. Apply markings over the gear color, then add grain, wear and battle damage.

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

### Enemy armor and movement

`MobShapes` selects a mesh and paint slot for each part across 19 body types. Sentries have a vertical scanner, gunners have round rangefinders and hunting machines have low brows and exposed jaws. The red optic tracks the rider or the locked attack line and heats during windup. Its aperture varies with the attack: slit, vertical pupil, coil, crosshair or triple emitter. Heavies carry a reinforced diamond, runners have slashes and swarms have a second lens.

Beetles and crabs have glossy wing cases and shells. Moths and blooms share veined wing and petal surfaces. Fungus caps carry pale spots; bells and rays have pearly bands. Serpents keep their overlapping scales. Each guardian has its own paint, crest and weapon fittings, from the Keeper’s striped press heads to the Crown’s gilded spines.

Assign hull parts and matching hardware in `MobArmor` to the same `MobJoint`. `MobShell` rotates each group around its hinge in the original model coordinates. Walking rigs advance their stride with distance traveled, compensating for the rise and fall of the body. Flying rigs bank into motion. Moths make a quick downstroke and glide. Carrier fans spin inside tilting pods, crab claws open during windup and close on release, and the ends of serpent tails and jellyfish tentacles follow a second hinge. Reduced Motion pauses the carrier fans and idle movement of these joints.

The chassis eases into a lunge and settles after the attack. The optic and targeting marks follow the attack timer directly so an interruption clears the warning immediately. `WardenRig` moves guardian equipment with burst and press warnings. Decorative parts have no hitboxes.

Raiders pivot in 0.17 seconds, most enemies in 0.19 and heavies and guardians in 0.24. A raider lifts one boot and leads with its wraparound visor. A committed punch takes priority: the gauntlet stays on the hitbox side until the swing finishes. Scouts, gunners, guardians and rollers swivel through a smaller arc to keep their lights visible. Burst markings follow both sides of a mob’s sensor. Area warnings and contact shadows stay aligned with the playfield throughout the turn.

![Corkscrew, Crail with Prism Beam, 50-50 balance corrections, steering jets and a ship flip](art/TrickMotion.jpg)

`TrickModule.Forms.cs` stores the [72 riding techniques](TRICK_SUBMODULES.md#trick-identity-timing-and-power) in save order. `RiderModel.Tricks.cs` reads the same clocks as the socket triggers and landing checks. Compare the [flips](art/FlipLibrary.jpg) for differences in shoulder sweep, wrist timing, tuck and catch. The beam bends and pulses between the nozzle and board. Steering in the air tilts the torso and angles the vanes; the raised side fires a short jet.

Ren leans into acceleration and braces as the floor comes into reach. A harder landing compresses the suspension farther before it rebounds. The helmet and antenna trail the shoulders at different rates. The dispatch pouch swings from its upper pin and carries the power socket with it. During a grind, the arms start a balance correction before the shoulders catch up. A cast opens the free hand slightly. Solve the grip after the cast and any flinch so the fingertips close on the deck. The ghost records the pack angle and each hand’s finger pose.

For [grabs](art/GrabLibrary.jpg), rotate and lift the deck first. Solve the elbows and telescoping forearms after the cast and any flinch, using the grip coordinates on the curved board. A one-handed grab leaves the other hand free to cast. With both hands occupied, a directed shot can leave the visor or pack. Race ghosts record the final elbow rotations, reach and board transform together.

For [grinds and slides](art/GrindLibrary.jpg), the shoulders and arms follow the balance correction. The deck follows the rail. Sample the underside of the rotating mesh across the 9 px cap at Z = −5, including during entry, and emit sparks at the lowest contact. A low nose can hang beside the rail. Entry progress carries through joints, worn spans shake the deck and rail together, and an ollie eases the deck back toward its free pose.

Run `TechniqueSmoke.gd` and `ShipSmoke.gd` sequentially in a 16:9 window with `--fixed-fps 60` and `-- --mission-smoke --1080p`. Run `SectorSmoke.gd` with `-- --mission-smoke --campaign --1080p` for the [Practice library](art/PracticeLibrary.jpg). Then run `python -B -c "from tools.CharacterGallery import technique_gallery; technique_gallery()"`. The close-ups use a test camera, staged rail slopes and temporary equipment.

The [half-speed replay](art/TrickPlayback.webp) shows Corkscrew, Crail with Prism Beam, Flip to 50-50 and Kickflip with Ice Lance. The test slows gravity and holds the target in place so you can see the recoil. In the last clip Ice Lance occupies all three sockets. The campaign starter fires it only on completion. To rebuild the eight-second animation, capture every other frame and play them at 15 fps with Pillow:

```sh
godot --windowed --fixed-fps 60 --script res://tools/TechniqueSmoke.gd -- --mission-smoke --1080p --motion
python -B -c "from tools.CharacterGallery import motion_gallery; motion_gallery()"
```

The ship and missions use the same 3D board effects. Both keep the hidden board pivot and skip the old sprite glow and particle pool. `CombatFeedback.Trail.cs` keeps 0.19 seconds of positions from both board edges. Each ribbon tapers along its own path, with a continuous texture through turns and rolls. Landing spray follows the floor normal and scales with descent speed. Rain produces droplets, snow and sand tint the dust, and wind carries it sideways. Sparks cool toward the rail's rendered finish. Reduced Motion removes the wake and thins the spray; Reduced Flash steadies the contact glow and dims sparks.

![Takeoff, landing, grind, hit protection, board ejection and leftward remount](art/RidingEffects.jpg)

`MissionView3D` sets the rendered rider and board positions before `CombatFeedback` builds the shield and wake for that frame. `MissionSmoke` isolates the shield on a jump to check its alignment. `RecoverySmoke` checks that the rider remounts upright after a crash in either direction.

`PlaceholderModels.Contact` projects soft contact shadows onto layer 19 of the 3D track. Keep layer 1 on these receivers for the normal camera and lights. Deck lips, stairs, rail caps, natural trails, ship floor panels, passage tracks, lifts and hatches receive the projection. It fades with height. The rider's projector follows the contact patch during grinds. Enemy projectors stay upright at the simulation position through recoil and facing changes. Rain adds a broken cyan reflection to metal decks, scaled by board height, projected width and power.

![Contact shadows, moving lift and wet board reflection](art/TrackLighting.jpg)

Run `RidingSmoke.gd`, `MissionSmoke.gd`, `RecoverySmoke.gd`, `PassageSmoke.gd` and `WeatherSmoke.gd` sequentially in a window with `--fixed-fps 60` and `-- --mission-smoke --1080p`, then run `python -B -c "from tools.CharacterGallery import riding_gallery; riding_gallery()"`. The jump and wet landing pairs toggle only the indicated effect on a paused frame.

![Nineteen enemy body types at equal scale](art/MobGallery.jpg)

![Test poses sampled at 0.1 second intervals, with a fixed movement speed](art/MobMotion.jpg)

![Six sector guardians in live missions](art/GuardianGallery.jpg)

For a test-only comparison, run `godot --windowed --fixed-fps 60 --script res://tools/MobGallery.gd -- --mission-smoke --1080p`. The fixture pauses a mission and places one shell of each body type at equal scale for `user://smoke-mob-gallery.png`. Use `MobSmoke.gd` for real pack sizes and attack checks. For guardians use `SectorSmoke.gd` with `-- --mission-smoke --campaign --1080p`.

The gallery also saves three poses at 80 units per second with a fixed target and six rows of paint samples. It checks that wheels, fans, claws and tail joints pivot in place and hold their idle poses under Reduced Motion. Run `python -B -c "from tools.CharacterGallery import mob_gallery, guardian_gallery; mob_gallery(); guardian_gallery()"` after the windowed captures to rebuild the comparison sheets.

### Robot paint templates

![Seven robot bodies in each of the six mineral palettes, in a test scene](art/RobotPaint.jpg)

`RobotPaint` holds primary, secondary, trim and accent colors. `MobCoat` keeps seals, thrusters and attack lenses separate. A custom paint color can match a warning lamp exactly without turning the whole panel into a light. `MobArmor` caches the fittings for each species and palette together. Worn and detached plates retain the paint.

Set `MissionRunData.RobotColors` before the mission view is built to give the initial patrols and later reinforcements a common palette. An explicit `EnemyBase.RobotColors` set before spawning takes precedence. Without either override the robots keep their original colors. The comparison uses `RobotPaint.FromMineral` for Cinder, Verdant, Azure, Solar, Lumen and Umbra. **These are test swatches.** Planet ownership, faction assignment and faction-weighted mineral drops are future campaign features.

### Combat at ride distance

![Ice Lance, Velocity Cannon, lightning, Prism Beam, flame, landing and Ultimate effects](art/TrickEffects.jpg)

`CombatFeedback` builds three dynamic meshes on the ship and in missions. `AttackGeometry` batches Ren's casts, shield and board wake. `ImpactGeometry` batches enemy attacks, projectile trails and impact particles. `CombatPaint.gdshader` reads UVs along each curved stroke and uses UV2 for the brush and pattern offset. Keep its brush numbers in sync with `CombatFeedback.Strokes.cs`. Project the final hand, visor, power pack, vane or deck position along the scene camera's view axis onto Z = 16. This keeps the cast attached through turns, camera movement and changes of grip. The tail follows the glove as the shot leaves. A launched projectile keeps its trajectory; a sustained beam follows the moving joint and target.

`SmokeGeometry` holds up to 96 plumes in a single lit surface at Z = −15. Move the smoke along the camera axis so each puff starts at its source, behind the armor. Clouds detach as the source moves, lose momentum, rise and drift with the wind. The shader uses the age of each puff to roll the edges and break up the center. Landings throw dust along the slope, and rain shifts the mix toward spray. Damaged enemies at or below 28% health vent smoke between attack warnings.

The ship projects station markers from the 640×360 deck and draws the prompts directly on the 960×540 canvas. During missions, the route meter marks the current segment in amber and earlier segments in cyan. Lessons sit above the trick bar, with temporary notices above the lesson. The HUD projects damage numbers above health and status labels. Cast names sit below the live timers. A guardian's phase and HP stay at the top center of the screen. Its arena gantry stands on the approach to keep the first volley visible.

Ice Lance has a faceted blue tip. Prism Beam splits into two colored rays, and Flamethrower's center jet reaches the target as the outer flames curl upward. Blast Furnace and Frost Nova leave the center of the shockwave clear around Ren. Reduced Motion fixes the rim at the attack radius and stops the blades orbiting. Reduced Flash dims the effects. The bottom pair shows successive moments in the same Ultimate with both options switched on for the right frame.

Cinder Mortar traces the predicted arc for 0.25 s before the blast lights the impact point. Each thrown Halo Blade heads toward its own target; the held version orbits Ren. Caustic Wake uses the [live drops and floor samples](../scripts/player/PlayerController.CausticWake.cs) for the falling streaks and the bubbling green strips. Run `OffenseSmoke.gd` windowed with `--fixed-fps 60 -- --mission-smoke --campaign --540p` and check `user://smoke-offense-wake.png` for contact with the deck. The test also moves a sloping collision surface to check that the coating follows.

Compare the 18 effects in each role: [Offense](art/OffenseEffects.jpg), [Defense](art/DefenseEffects.jpg), [Movement](art/MovementEffects.jpg) and [Utility](art/UtilityEffects.jpg). Instant damage resolves on release. A faint path connects the endpoints immediately and a bright crest travels along the curve. Look for Heat Screen breaking a round, the Smelter tag on a raider and Cryo Lock around a suppressed hazard.

Run `SocketSmoke.gd` with `-- --mission-smoke --all-effects --1080p` and `RidingSmoke.gd` with `-- --mission-smoke --1080p` sequentially in a 16:9 window at `--fixed-fps 60`. Allow 9,000 frames for the socket test. Run `python -B -c "from tools.CharacterGallery import ability_gallery, attack_gallery; ability_gallery(); attack_gallery()"`. These tests use the full kit and staged targets. `TutorialSmoke.gd` with `-- --mission-smoke --campaign` captures the campaign's starting attack in `user://smoke-lesson-lance.png`.

![Bomb Bot fuse countdown and combat drone tracking, charging and ready to fire](art/EnemyWarnings.jpg)

`OrdnanceRig` rolls the Bomb Bot tread with distance traveled. The bot accelerates as its fuse runs down and the five lamps extinguish from gold to red. The blast radius stays visible throughout the chase while the fuse is active.

[Watch the burst warnings](art/BurstPlayback.webp). Combat drones and guardians extend their pods as three slanted vents light up toward each muzzle. `BurstLens.gdshader` reads the last 0.55 seconds of the attack timer. A glint forms once, then holds between rounds. The Keeper's marked press takes over when its ground warning appears. Arc Welder, Shard Maw, Pollen Weevil and Skyline Interceptor carry the same marks on the moving visor, using each species' own windup.

When an ordinary drone staggers or retreats, the vents go dark. Its next attack gets the full warning. If it fired any rounds before the interruption, it waits for the usual cooldown first. Reduced Motion limits pod travel and stops tread rotation. Reduced Flash dims the glint and holds the optic at its usual brightness. Both settings preserve the vent count and fuse lamps.

`MissionSmoke.gd` uses a shortened 0.4 second fuse and a paused close-up camera for the comparison. It checks wheel motion, the countdown, pod deployment and the projectile burst. Normal missions use the enemy's configured timers. `MotionSmoke.gd` checks charging at half speed, pausing, rearming after a stagger or retreat, and holding the cue between shots. Its `--motion` run and `flight_playback()` also produce the burst clips.

`BattleWear.gdshaderinc` darkens cuts in painted panels and exposes glowing metal at low health. `PlaceholderModels.Worn` caches six damage levels per finish. Keep the original material available for undamaged actors and shared scenery. The red optic, burst lenses and area warnings stay clear of the wear effect.

![Cinder hit on Ren and a raider, from hot fractures through cooling and fading](art/BattleWear.jpg)

`CombatFeedback.ArmorStruck` passes the direction, mineral and strength of a hit to `MissionView3D`. `ImpactWear.cs` projects the damage texture across the posed armor, storing the axes in each mesh's local coordinates. A mark stays on its plate as joints rotate. Two robots can share paint and have different marks. Each plate retains its most recent hit. Shield blocks, Heat Screen interceptions, lethal hits and suppressed repeats leave no new mark.

Cinder leaves a light layer of soot with narrow glowing cracks. Plain impacts expose scraped metal. Both use a 10 px base radius and at most 62% opacity. Verdant etches a wet green rim, Azure coats the surface in fractured ice, and Solar, Lumen and Umbra light the gouges in their own colors. These use a 12 px base radius and at most 82% opacity. Heat disappears within 1.8 seconds. Coverage starts fading at 1.6 seconds and clears by 5.8 seconds of play. Reduced Flash suppresses residual heat. Ren starts clean after respawn. Enemy health wear remains independent of the temporary texture.

The Forward Plus global shader variable buffer is set to 131,072 entries in `project.godot`. The armor shaders share this buffer with rail caps, lenses and other meshes using instance uniforms. Keep the windowed `MobGallery.gd` check when adding parts: it holds the 40-segment test route, all 19 body families and six rows of paint samples in one scene.

`ProjectileModel` reads the configured projectile on its first render tick. A muzzle flash and recoil mark the firing joint. The red center follows the collision box until the nose reaches a ready shield. `MeetShield` checks the path against the rider and projectile bounds. On a collision course, it holds the visible nose at the rim through the last frames of approach. A near miss passes uninterrupted. The hit still resolves against the original rider hitbox.

The taper uses the last ten sampled positions through turns and reversals. Its tip stays on the projectile between samples. Mortars have steel bands, recall blades spin, seekers have swept fins and helix pairs leave forked tails. Melee swipes follow the fist, lunges follow travel and area attacks erupt at their warned positions.

![Six elemental hits on raiders: recoil, return, falling debris and the marks left on the armor](art/ElementalHits.jpg)

The columns alternate impact direction. Read downward to see the armor give way and settle, then look for the mark under the departing particles. `CombatFeedback.Impact.cs` combines the struck material with the attacking mineral: flame and smoke, corrosive bubbles, ice shards, electric arcs, light or curling void trails. Hot metal filings spray back toward the entry side. The narrower Cinder flames lift away over 0.65 seconds.

[Compare a full block, a reflection and two partial hits](art/DefensePlayback.webp). `DrawGuard` lights the shield panels at the entry point, then the neighboring panels. The pulse lasts 0.38 seconds. It follows the posed rider even if the last point of shield HP was spent. The sparks leave the shield in world space. Heat Screen keeps its orange crescent and smoke at the interception point. Reduced Motion holds the lit panels still and skips the sparks. Reduced Flash dims the pulse and suppresses the local light.

For this comparison, run `DefenseSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --1080p --motion`, then `python -B -c "from tools.CharacterGallery import defense_playback; defense_playback()"`. Each clip uses one start socket on a held Nose Grab, base campaign power and a stationary drone.

The physical impulse follows the strike direction, damage relative to maximum health and knockback resistance. Ground units brake against the floor, airborne walkers fall under gravity and flyers bleed speed in flight. A hard sideways hit can topple a grounded raider or a lightweight crab, beetle or beast. Closing speed counts toward the threshold. Periodic hits cannot start a fall. `MissionView3D.Enemies` checks the posed armor against the floor during the fall and keeps the contact shadow upright. Recovery fits within the original 0.4-second stagger, even under repeated hits.

Repeated hits from the same direction use less recoil, smaller flashes and fewer particles so the target stays visible through sustained fire. Critical and lethal hits still get the full burst. Up to 32 impacts and 160 loose particles can coexist. Chips fall under gravity, drift with wind and can bounce once on the sampled terrain. They have no collision bodies.

`BreakupModel` copies up to six panels when an enemy explodes. A pressure ring runs ahead of the fireball. Embers arc out and three panels leave trails as they tumble. The panels have no collision and fade over 0.55 seconds. Soot can linger for nearly a second from ignition. Emit the first puff on the first render update, once the owner has positioned `ExplosionEffect`. Reduced Motion clears drifting smoke, shortens panel travel and limits enemy debris to two panels. Reduced Flash dims the blast, sparks and glowing smoke. `MissionView3D` hides the source sprite before it loads any animation frames. `ExplosionEffect` still owns the position, damage area and lifetime.

![Carrier hull damage, hostile shot shapes, blast and debris with standard and reduced effects](art/CombatArt.jpg)

![Two paused explosions. Top: combat lights off and on. Bottom: wet deck reflection off and on.](art/CombatLighting.jpg)

`CombatLighting.cs` reuses six shadowless lights for casts, blasts, muzzle flashes, hostile rounds, hits, ricochets, steering jets, grinds and Ultimate flares. A projectile's brightest point carries a light along the curve. Long beams, flames and lightning also light the space between their endpoints. Cast lights take the attack's mineral color. Explosion light cools from gold to ember. Each source moves toward the camera along its view axis so it can illuminate front faces while staying centered on the visible effect.

Overlapping sources share a light within 38% of the smaller radius, up to 48 px. Effects near Ren take priority. Combined energy is capped at 32. Reduced Flash disables the extra lights and dims the effects. Reduced Motion independently removes loose chips, recoil and long trails. In the bottom pair the explosion light stays on. Look for the orange streak directly below the blast.

Test-only comparison: run `godot --windowed --fixed-fps 60 --script res://tools/CombatArtSmoke.gd -- --mission-smoke --1080p`. The fixture stages three stationary carriers, five moving shots and six elemental hits above a live mission. The rightmost carrier uses both reduced settings at destruction. Run `MissionSmoke.gd` for warnings and `WeatherSmoke.gd` for reflections, sequentially with the same options. Then run `python -B -c "from tools.CharacterGallery import combat_gallery; combat_gallery()"`.

[Watch Flamethrower, Acid Spit, Ice Lance and a carrier breaking apart at half speed](art/ImpactPlayback.webp). To refresh the clip, append `--motion` to the windowed `CombatArtSmoke.gd` command above, then run `python -B -c "from tools.CharacterGallery import impact_gallery; impact_gallery()"`. The fixture equips the same active in all three slots of a test flip and records every other frame at 60 Hz.

### Windowed slope study

![Ten biome samples: flat deck, shallow descent, steep descent and steep ascent](art/EnvironmentGallery.jpg)

Run `EnvironmentSmoke.gd` in a window with `--fixed-fps 60` and `-- --mission-smoke --1080p`, then `python tools/EnvironmentGallery.py --biomes-only` to refresh just this sheet. The fixture checks that each of the 40 segments has a landmark from the correct biome.

## Biome packs

The first four asset columns are the exact `Form` IDs in `scripts/world/EnvironmentModels.cs`. The packs and ten regional features below use **33 silhouettes**. `AmbientProps` also places drums, snowbanks and stanchions along the route. Each region has its own lighting and uses the three breakables below. A pack defines the available pool; individual screens show a selection.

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

### Regional features and moving scenery

![Cargo tug, ferry, flock, reef fish, bats and city skimmer](art/Traffic.jpg)

`EnvironmentDepth.cs` places signature props on ridges, beside the track and in the foreground. High spans sag between two anchors. In the jungle and reef, each end grows out of a fork in a tapering trunk. In caves, clusters of quartz rise to meet the span.

Moving groups travel in both directions behind the rider. Three lanes at different heights, speeds and depths let craft pass each other cleanly. Each flock of five shares wing and body meshes, with individual scale, bank and wing timing. Birds glide between flaps. Bats beat their pointed wings continuously. Schools of nine fish turn and beat their forked tails. Reduced Motion freezes the groups and their joints. These actors are decorative and have no hitboxes.

Birds and bats turn toward their direction of travel. `FlightWing` sweeps a closed cross-section from the shoulder to the wingtip. Shape the feather tips and scalloped membranes along the trailing edge so the wing stays in one piece through a flap. `ArmorDetails.Solid` blends the lighter belly into the rounded body using vertex colors.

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

Units are mission pixels. The camera looks down 13°; positive Z is toward the viewer. Static decoration uses local `MultiMesh` batches with per-piece color. It has no collision. Crossings, transitions and ride events omit tall deck-side pieces, service ledges and standing lamps to protect sightlines. Long rolling descents skip piers, standing lamps and ledges. When the camera lags behind a fast fall, foreground silhouettes drop with the rider to stay below the board.

![Hills at rest, after a horizontal pan, after a rise and back at the start](art/Parallax.jpg)

The ridge, traffic, middle distance, high spans and far skyline sit 180, 318, 425, 785 and 1,090 px along the viewing direction. The three traffic lanes are spaced 23 px apart. The cloud bank, planets and horizon sit 1,700, 1,940 and 2,120 px back. The largest planetary rings fit between the widest rotated foothills and the horizon. Moving along the viewing direction preserves the projected height. The table gives local anchor depths before the offsets.

Horizontal travel follows the camera position, so backing up retraces the same scenery. The near ridge, traffic lanes, middle distance and high spans hold their screen height through jumps, ramps and lifts. The deck and trackside props stay rooted in the world. A lift’s guide rails and the two landings show how far the rider has climbed.

Only the far skyline, cloud bank, planets and horizon pan vertically. `UpdateLandscape` uses the camera’s absolute height, so looking ahead on a flat approach cannot start a vertical pan. The far skyline shifts by at most 1.1 px per 100 px of camera travel and stays within 11 px of its authored height. More distant layers move less. Reduced Motion disables this vertical pan, hides the foreground fringe and stops independent traffic, wind and machinery.

| Layer | Local Z | Placement and motion |
|---|---:|---|
| Foreground fringe | +119 | Dark clusters pass at 116% of horizontal travel. An extra 104 px toward the camera keeps them clear of the fixed ledges. |
| Foreground | +89 | Braced service ledges below manufactured decks; skips steep grades and natural cliffs |
| Foreground ground | +24 | Small edge silhouettes sunk into the front lip |
| Deck | 0 | Collision-backed catwalks, rail mounts, pads, hazards and loot |
| Rear edge | −16 to −42 | Lamps, vents and clusters, with loose scatter where space permits |
| Near | −94 | Larger rooted props following ground height; world locked |
| Moving groups | −94 | Traffic moves at 67% of horizontal travel plus each group's flight speed |
| Ridge | −112 | Nine clusters per tile, rooted in overlapping rock shelves or terraces at 79% of horizontal travel |
| Regional landmarks | −62, −143 or −201 | Structures share the middle layer’s 56% parallax. The solar gate sits in front of the ruined towers. The arch and observatory sit farther back to clear the nearer trees. |
| Middle | −68, −172 or −258 | Props at 56% of horizontal travel. Cacti stand in front of the arch footings. Tall spires sit behind the entire near ridge. |
| Skyline detail | −182 to −285 | Batched tanks, canopies, terraces, spires and towers move with the middle layer. Factory roofs and docking aprons sit behind dishes and towers. |
| High spans | −198 | Suspended scenery at 38% of horizontal travel |
| Far | −220 to −545 | Skyline at 22% of travel; freighters, crystal fans and peaks |
| Cloud bank | 0 | Two ridgelines at 16% and 11.5%, cloud layers at 9.5% and 7.5% plus wind |
| Orbit | 0 | Moons and ringed planets at 4.7% |
| Horizon | 0 | Stars and nebula at 1.1% |

`ScenerySpacing.cs` reserves space by row, including asymmetric roofs, tilted scatter and the swing of cranes, docking rings and turbines. A constructed prop needs 6 px of clearance. Natural groups can overlap crowns and rocks while keeping their roots at least 10 px apart. Reservations carry over tile boundaries. Sector gantries keep tall trees clear of the beam and hoist, leaving room between the posts for smaller props. Event posts and the extraction gate reserve both deck edges. Ridge landmarks and deck fixtures get first choice, followed by clusters and smaller scatter. Objects on separate depth layers can still pass in front of one another.

Atmosphere: 42 small motes wrap behind actors. Snow falls, desert grit blows sideways, underwater particles rise, jungle/hill flecks drift down and other zones have slow rising dust.

`RegionalSkylines.cs` places a batched landmark in each route segment. The discovery seed varies its position, facing and size independently of route generation. Look for conveyor towers in foundries, station solar arrays, elevated jungle huts, hillside villages, sandstone arches, mountaintop observatories, reef fans, hanging cave crystals, ruined solar gates and rooftop restaurants. Their illuminated parts share `VistaLights`. The foreground uses braced columns under metal platforms and layered rock faces under vegetation.

The peaks and sandstone stacks dip near observatories and arches so their silhouettes stay visible. The base of each peak flares into a foothill. Rock shelves support the fans of coral and quartz. The hanging quartz grows from rock above the camera. The rock and crystal tips rise together near both cave entrances. `CaveDepth` measures the taper separately for the 22% and 56% parallax layers.

### Moving landmarks and vegetation

![Foundry crane, station docking rings, ruined solar gate and city roofs viewed from the ridge](art/Structures.jpg)

The terraces carry braced service decks, inspection doors and equipment. Look for the ladders and sight glasses on the pressure vessels, changing patterns of lit windows, rooftop aerials and projecting balconies. On the ruined terraces, small pillars have carved caps and trailing vines. The older towers behind them carry copper seals where both uprights survive.

![Two frames of an industrial hoist, station docking ring and hill turbine, followed by a reef current comparison](art/LandmarkMotion.jpg)

`LandmarkMotion.cs` mounts each moving assembly on the same layer as its stationary support. Hill turbines carry three or four swept blades and respond to wind speed. Cargo swings from the crane trolley clear of the operator’s cab. Station rings turn around fixed hubs. Keep the rotating parts seated on the axle and the running lights attached to both faces of the moving assembly. The lights share the skyline material. Foreground silhouettes have no running lights. Only assemblies within 850 mission pixels of the horizontal camera focus update their rotation.

![Ridge close-ups in the jungle, hills, desert, mountains, reef and caves](art/Groves.jpg)

`Scenery.Draw` uses the local planting position and model type to seed each plant separately. Changing the number of branches on one tree leaves neighboring plants in place. Broadleaves split into tapered limbs with lobed crowns, individual leaf sprays and occasional fruit. Palm fronds grow from the end of a curved trunk. Each side of a conifer grows four to six boughs at independent heights. Wind shapes the lengths of the branches and the pockets of snow on firs. Each sprig has four staggered pairs of needle clusters that bend together. The desert mixes flowering prickly pears with branching saguaros.

`TrailPlants` in `AmbientProps.cs` places small groups of wildflowers in the hills, red blooms in the jungle and blue-green rosettes in the desert. They grow on the rear shoulder of rolling trails. Each stem and its petals move together in the wind. Overhead, successive forks support drooping vines, reef growth and irregular clusters of hanging crystals. These distant spans have no grind markings.

On the reef, nearby and distant sponges share a mesh with a flared, uneven rim and a recessed interior. Each colony has a dominant tube and smaller offshoots. Branching coral fans alternate with stands of plate coral. The plates grow in overlapping shelves with pale edges. Kelp has long, rippled blades and small amber air bladders at some leaf joints. The whole frond bends with the current.

Ferns carry pairs of short leaves along the curved stem. Under the jungle canopy and among the cave crystals, mushrooms have smaller neighbors, a wavy cap rim and pleated gills.

`WeatheredRock` is an asymmetric mesh shared by rubble, cairns, hoodoos and rock shelves. Lichen grows on some uphill faces and ledges. Sandstone stacks vary in neck height, cap width, bed thickness and tilt. Crystal clusters grow shorter twins around an off-center prism. Wide outcrops sink into the downhill side of the slope. The large rocks that back the near ridge have limited depth and rotation to keep distant spires from showing through. Batches separate leaves, crowns, branches, shards and boulders so the pieces of each shape can share a draw call.

`Enamel.gdshader` projects a vein pattern from the base to the tip of each folded leaf. Fine secondary facets catch light along the edges of the quartz. Larger stones and crowns use a slanted projection so the grain wraps across the shoulder. The shader bends grass, ferns, palms, kelp and trees from the root using per-instance data. Kelp follows a slow current. Other plants respond to weather, with less movement in tree trunks. Reduced Motion freezes machinery and disables plant bending. All of these props are collision-free.

The comparisons use close-up cameras in `EnvironmentSmoke.gd`. The reef panels show the same paused view with the current disabled and with a wave sampled at 3.6 seconds. Run the windowed test at 16:9 with `--fixed-fps 60`, then `python tools/EnvironmentGallery.py`.

### Planet lighting

`Horizon.gdshader` draws filaments in the dust band and antialiased stars behind the planets. `CloudBank.gdshader` places wisps and two ridgelines in front of them. The gullies and highlights move with their own ridge and fade into haze toward its base. Wind moves only the clouds. The ridges can hide the bottom of a moon; caves and underwater sections veil the whole sky. Depth fog begins behind the rider at 836 px from the camera, reaching full strength at 2,130 px. The fog color and density respond to the region, sand and cloud cover.

The nebula panorama wraps horizontally behind the cloud banks and ship windows. `Sunlight.gdshaderinc` aligns shafts of light with bright patches on the trail in world coordinates. Overcast weather cools the key light, while the opposing rim light blends between regional colors at transitions. The peaks have a polar aurora. Underwater, shafts break into ripples and rising bubbles, with refracted light on the rock. In caves, violet dust and mineral seams catch the light.

![Crew deck planet in normal and test lighting, a cratered moon and a gas giant](art/Planets.jpg)

`PlaceholderModels.Planet` builds the same sky objects for the ship and missions. The globe, atmosphere and ring dust use the scene's sun direction. The cloud bands align with the ring plane. `RingDust.gdshaderinc` defines the gaps visible both in the rings and in their shadow. The planet also shades the dust opposite the sun. Ringless moons use seeded crater rims and rocky terrain. These effects run in the sky materials and cast no shadows onto the track.

The upper right panel uses a low test sun on the planet only. `ShipSmoke.gd` restores normal lighting before visiting stations. For the gallery, run `ShipSmoke.gd` and `EnvironmentSmoke.gd` sequentially in a 16:9 window at `--fixed-fps 60` with `-- --mission-smoke` after the script path, then run `python tools/EnvironmentGallery.py`.

![Industrial, station and city skyline lights off and on, followed by three frames of rising steam](art/Skyline.jpg)

`VistaModels.cs` batches lit windows, stack markers, docking rings, reef tips and crystal seams with their parallax layer. `VistaLights.gdshader` adds a narrow halo around each lens. Cloud and fog lift their brightness, and direct sun lowers it. Reduced Motion or Reduced Flash holds the slow brightness variation steady. The lamps use no additional scene lights.

`EnvironmentDepth.cs` gives cargo tugs three suspended containers and a split cab window, station ferries a raised observation deck and boarding hatch, and city skimmers swept fins and a pink running light. Each vehicle has three batches: the frame, the tapered fairings attached to it, and the running lights. The same tug passes the crew deck windows. The Hangar mining ship uses the same curved fairing for its nose, canopy and engine. The windowed `EnvironmentSmoke.gd` captures the lighting comparison and vent sequence for `python tools/EnvironmentGallery.py`.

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

`Weather.gdshader` draws two layers. The distant layer (Z −48) scrolls at 69% of camera travel and includes haze and sun shafts. The foreground (Z +310, in front of the passing ledges) scrolls at 116%, with larger, sparser rain streaks, snowflakes and windblown sand. Low fog drifts over the platform face. Foreground opacity drops around the rider, and the layer turns off in clear and dry overcast conditions. The HUD stays above both.

![Matched background-only and layered weather captures: rain, snow, sand and mist](art/WeatherDepth.jpg)

`MissionLighting.cs` adjusts sunlight, ambient fill and fixture brightness with the weather. Wind moves the particles and debris without applying forces to the rider. Weather and animated props have no collision or damage.

| Motion | Placement and behavior |
|---|---|
| Steam vents | Industrial, Station and City; up to 24 translucent puffs expand, drift with wind and fade. `Vapor.gdshader` shapes each puff and lets it catch local light. |
| Fireflies | Jungle, Hills and Ruins; 15 small insects hover in loose groups above the deck. |
| Birds | Existing flocks alternate flapping and gliding. The wing joints pivot around the body. |
| Tumbleweeds | Desert; three interlocking sprays of twigs roll along the terrain and speed up in wind. Crossing tiles are skipped. |
| Debris | Gusts carry 14 spinning pieces. Mountain uses ice flakes, Desert uses dry leaves and the forest regions use green and brown leaves. Metal offcuts mix with leaves in Industrial, Station and City. |

`AmbientProps.cs` creates the vent geometry and reusable moving props. `EnvironmentDepth.cs` handles birds, fish and traffic. For testing, run `tools/WeatherSmoke.gd` with `--fixed-fps 60`. The headless run checks a full 104-second cycle. The windowed run saves six labeled samples for the gallery script.

## Mission lighting

![Paused comparisons of Flamethrower, rail illumination, bloom, impact lights and shadows](art/LightAndShadow.jpg)

The first pair above shows Flamethrower. Look at the decking halfway between Ren and the target, beyond the reach of both the muzzle and the hit. The second pair toggles the light at the board's contact point. Look under the rail and at Ren's gauntlet. The third toggles bloom alone. In the fourth, the impact lights reach both armor and deck.

The ship and missions use the same additive HDR bloom. Most of its strength goes into the two narrowest levels. `CombatPaint.gdshader` gives grind and attack sparks a tapered core, a hot tip and a softer colored edge.

The last pair isolates the sun shadows of Ren, a crate and a raider. A single orthogonal shadow map covers the narrow playable corridor. The mission sun shines along the track at 43–54° elevation so shadows land on the catwalk. Solid armor, fixtures, nearby props, supports and rail hardware cast shadows. Distant scenery, passing traffic, halos, the energy board and combat trails stay out of the shadow map.

Run `LightingSmoke.gd` windowed with `--fixed-fps 60` and `-- --mission-smoke --1080p`, then `python -B -c "from tools.CharacterGallery import lighting_gallery; lighting_gallery()"` to refresh both this sheet and [BattleWear](art/BattleWear.jpg). Each pair holds the camera, pose and simulation time fixed.

The [half-speed close-ups](art/LightingPlayback.webp) follow a landing beside a walking raider, cooling Cinder damage, a Kickflip with Flamethrower and an uphill grind. The test moves the raider at a fixed speed for the first shot. It holds jump for 19 ticks before the flip and steers against the live balance drift on the rail. To refresh the clip, append `--motion` to the windowed test and run `python -B -c "from tools.CharacterGallery import lighting_playback; lighting_playback()"`.

![Active bridge lighting, underwater rays, cave shadows and a wet deck comparison](art/Ambience.jpg)

On the crew deck, each station's lamp and overhead beam brighten gradually as Ren approaches. Reduced Flash limits this change. In missions a shadowless backlight catches the edges of armor against darker scenery. The underwater light bands and cave haze blend across region boundaries behind the playable plane. Reduced Motion holds precipitation, bubbles and passing traffic still while weather fronts and lighting continue to change. Either reduced setting steadies rail glints, lamp beams and the board's light patterns. Red hazard stripes remain visible on worn rails.

Rain darkens exposed metal and breaks nearby light into reflective streaks. `SurfaceArt.gdshader` samples up to eight fixture or salvage lights and six active combat lights. `MissionLighting.ReflectLights` submits the positions, ranges, linear colors and capped energy after the combat lights have been chosen for that frame. Reduced Flash removes the combat highlights. `WeatherSmoke` checks the live shader parameters during a blast. The two bottom panels show the same paused frame with the wet finish off and on. To rebuild the sheet, run `ShipSmoke.gd`, `EnvironmentSmoke.gd` and `WeatherSmoke.gd` sequentially in a 16:9 window, then run `python tools/EnvironmentGallery.py`.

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

`scripts/world/LightProps.cs` defines six fixtures. Range uses mission pixels. The lighting rig multiplies the listed energy by 1.18 before pulse, weather and distance adjustments.

| Fixture | Placement | Range | Energy |
|---|---|---:|---:|
| Streetlamp | Braced overhead work lamp, common across biomes | 169 | 8.5 |
| Beacon | Short pulsing marker at the back of the deck | 90 | 4.5 |
| DeckStrip | Front lip; only fixture on crossings, ride events, transitions and long descents | 98 | 4.6 |
| Crystal | Cluster in caves and on mountains | 127 | 5.8 |
| Bloom | Bioluminescent stalks in jungle and underwater | 132 | 6.2 |
| Lantern | Enclosed stone lamp in ruins and desert | 135 | 6.7 |

![Work lamp, beacon, deck strip, luminous bloom, lantern and crystal cluster](art/Fixtures.jpg)

`LightProps.cs` batches cooling fins, braces, cable clips, protective cages and socket caps with the deck. Each bloom grows on bent stems with veined outer petals. Crystal clusters vary in height, tilt and brightness. A separate seed at each site keeps these variations independent of fixture placement. `LuminousGlass.gdshader` gives curved lenses a bright center and a darker edge. The comparison uses a test camera that looks past foreground obstacles. Run `EnvironmentSmoke.gd` windowed followed by `python tools/EnvironmentGallery.py` to refresh it.

The generator tries four seeded locations per 1,280 px tile and skips gaps and steep grades. Eight reusable `OmniLight3D` nodes light nearby surfaces, fading out 500–680 px horizontally from camera focus. Nearby salvage uses spare lights. Pieces in a pile within 26 px share one light. The sun casts shadows; local light can pass through thin structures.

Streetlamps add a tapered translucent beam. Screen-space ambient occlusion darkens contact points around machinery and deck seams. The board's cyan light reaches 66–88 px depending on speed and fades as the board dissolves. During a grind the cyan light eases back to make room for the sparks' reflected color. `EnvironmentSmoke` checks the board's mesh dimensions and animation clock; its ambient comparison disables only the eight pooled lights.

The extraction gate, active checkpoints, live traps, pads and light strips on props illuminate nearby surfaces with short-range lights. `PlaceholderModels.Halo` backs the emissive geometry with a faint camera-facing gradient. The lens and its bloom define the visible shape.

### Route signals and patrols

![Raider, scout, trap states, pickups, checkpoint and extraction signals](art/RouteSignals.jpg)

Crossing a checkpoint lights the check mark immediately. The reflectors swing out and a cyan beam shoots straight up beyond the frame. `BeaconBeam.gdshader` accelerates the leading edge and then carries chevrons up a narrower column. Its base stays on the lens and its long axis follows the camera’s up vector on [all nine planetary descents](art/BeaconViews.jpg). Reduced Motion shows the full beam with stationary chevrons. Reduced Flash dims the column and removes the bright leading edge.

`RouteSignal.cs` reads the mission state through `MissionView3D`. Suppressing a trap turns off the red tips and lights the blue safety bar while the insulating sleeves retract. When `World.CanExtract()` becomes true, the amber cross switches to three green arrows and three pairs of bolts slide into their guides, top pair first. The mechanisms settle within 0.3 seconds. Reduced Motion sets the hardware directly to its final position. The meshes have no collision.

`EnemyBase.Motion.cs` seeds movement from the mission and spawn position. Each patrol can advance, check its speed, withdraw or rush. Walkers accelerate toward a chosen pace and probe the floor ahead. Jumpers choose a landing before windup. Flyers ease into different heights and firing distances. A diving attack keeps its original aim. Guardians hold still during a marked strike. `CombatFeedback` projects the same rectangles that `CombatDroneEnemy` tests at release. A phase change during the warning preserves the marked area. The ride camera skips joint updates for sleeping patrols beyond the edge of the view and its shadow margin.

`GroundStride` measures actual travel. A blocked patrol settles into its stance and tread wheels stop even if the controller retains knockback velocity. Airborne legs tuck on ascent and reach down on descent. Landing speed drives the compression. Scout rotors counter-rotate on telescoping spindles and speed up on climbs. Reduced Motion holds the walking cycle, wheels, propellers and pickup rotation still while preserving the melee strike.

`PatrolRig` groups each raider’s armor by joint. The visor, hinge and grille turn with the head. The planted sole stays flat while the returning boot rolls at the ankle. As the raider pivots, the nearer gauntlet takes over the punch and the other arm draws back to guard. The swipe follows the light on the striking knuckles through straight punches and uppercuts, even if Ren crosses behind the raider.

The top row uses a test camera and stationary actors above the route. Scrap has brass gear teeth and a square hub; mineral drops retain their faceted shape and mineral color. The remaining rows show the mission checkpoint and gate.

For the [half-speed playback](art/SignalPlayback.webp), `DownhillSmoke.gd` moves one checkpoint onto the grade for the test. Run it and `RespawnSmoke.gd` sequentially in a window with `--fixed-fps 60` and `-- --mission-smoke --1080p --motion`, then run `python -B -c "from tools.CharacterGallery import signal_gallery, signal_playback; signal_gallery(); signal_playback()"`.

### Route events

The [Lockdown dome](art/RouteEvents.jpg) spans 540 px between two deck emitters. `RideEvents` builds a 48-segment collision arc from the same 270 px radius and 240 px height as the 3D shell. The camera frames both emitters throughout the fight. `Lockdown.gdshader` draws a bright rim, a band at deck level and a hexagonal grid on the near face. Reduced Motion holds the sweep still. Reduced Flash dims the field and suppresses the two local lights.

Parkour uses three rings above shallow dips. `MissionView3D.Events` places each ring at the point used to check the rider’s path between frames. Passing through it removes the marker. The other [bonus events](GAMEPLAY_REVIEW.md#route-events) use the standard rails, pads, pickups and enemy models. A cyan post marks the end of each course.

For the gallery, run `EventSmoke.gd` in a window with `--fixed-fps 60` and `-- --mission-smoke --campaign --1080p`, then run `python -B -c "from tools.CharacterGallery import event_gallery; event_gallery()"`.

## Ground faces and catwalks

![Catwalk rim, industrial bracing and extractor, jungle rock and cave stairs](art/DeckDetails.jpg)

![Four rolling trails, the ravine at track level and during a fall, carved piers and an elevated bridge](art/Terrain.jpg)

`RockBed.cs` follows connected `FloorSegment` profiles across the six natural regions and on every rolling trail. The visible rock extends 1,440 px below the track, past the camera during a fall. The top follows the ride samples, including the 8 px intervals on curved trails. Fractures lean across several stones and change direction with depth. Adjoining beds overlap below the shoulder. The foundation has no collision.

[Compare all nine planetary descents](art/Trails.jpg). In Industrial and City, the grated road runs over exposed basalt and masonry respectively. `RockFinish` also supplies the matching stone for the shelves and boulders below the road. Where the trail meets a deck, `TrailShoulder` carries loose stone across both edges and leaves the center clear. The windowed downhill test captures these joins in `user://smoke-runout-<biome>.png`.

`DeckRelief.WornFace` rounds the exposed shoulders of the upper courses. Each stone has a separate smoothing group, leaving a crease at the joint. `DeckRelief.Shelf` builds ledges into the same mesh, with a rolled lip and a sloped face that disappears into the rock below. Rock fissures continue across tile boundaries. Moss favors upward surfaces and trails over the lip in patches. Roots branch beneath planted trees. `RockJoin` mixes stone from both regions across a biome boundary and `CliffFoot` spreads boulders under adjoining piers.

Keep the rock faces separate on either side of a real jump. A translucent gradient behind the rider darkens the distant scenery below the lip. At a vertical step the upper face meets the lower floor. On a split platform the rock and deck hardware follow the lower route across the full width. The upper span has a recessed rim, narrow slab and short rear supports to keep the rider's helmet clear at the 13° camera angle.

![Close views of the open truss, hydraulic ram, plated pier and carved stone pier](art/Piers.jpg)

`DeckFoundations.cs` samples the undersides of manufactured decks to place supports and machinery. The four close-ups use a test camera below the track at the same pitch as the ride camera. Look for the pinned diagonals on the truss, seals on the hydraulic cylinder, vents and painted access hatch on the plated pier, and copper sun on the carved stone. `DeckRelief.cs` builds the deck perimeter, cut masonry, pipes and fan housings. The stationary gantry and moving winch in `MissionView3D.Sector.cs` have separate fittings so the hooks and pulleys travel together.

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
| Interaction markers | Green forward chevrons on boost and grind pads, gold upward chevrons on launch pads, capped shock spikes, respawn beacon, extraction gate, transition, event and lockdown markers. |

### Salvage and pickups

![Crate, scrap and ore before and after collection, the three directional pads and nine salvage variants](art/Salvage.jpg)

The reinforced case, canvas field pack and pressure tank all carry a gold diamond seal. Scrap comes in a tray of parts, a motor with exposed windings or a radiator with a bent feed pipe. Look for the same toothed gear on scrap drops. Ore grows in tall, leaning or split clusters with smaller crystals at the base. The two colors show the primary and secondary minerals.

`LootProp` owns breakage and reward rolls. The tile seed and site position select each design independently of the loot roll. `SalvageModel` seats the larger shells against the deck, including on slopes. The shell compresses on impact and throws out six crate pieces, eight scrap parts or five ore chips. The straps keep their woven texture and the ore chips use the same cut and growth bands as the intact crystals. They tumble, bounce and fade while the collectible drops fan out above them.

[View at riding distance](art/SalvageRide.jpg) · [Watch the pull, transfer and three break animations at half speed](art/SalvagePlayback.webp)

Crystals and gears have a soft, tinted glow and a single glint. The spinning mineral is a closed, double-ended stone. Staggered facets catch the light as it turns. The scrap gear has a hub on each side. `CombatFeedback` draws a tapered beam with bands moving toward Ren’s pack. `MineralPickup` and `LootPickup` credit cargo on contact. Only the collision-free `PickupModel` stays behind to finish the pull. Keep the glow first and each mesh directly under the model so `Transport.gdshader` can dissolve the whole pickup from the bottom up over 0.22 seconds. Expired drops and the unclaimed cache disappear without a transfer.

Reduced Motion skips the beam, dissolve and debris. Reduced Flash dims the glow, beam and scan. Both settings steady the glint. To refresh the clip, run `SalvageSmoke.gd` windowed at `--fixed-fps 60` with `-- --mission-smoke --1080p --motion`, then run `python -B -c "from tools.CharacterGallery import salvage_playback; salvage_playback()"`. The test uses a close-up camera in a live mission. Drops vary with each run.

The pad tops provide a second cue alongside the glowing arrows. Boost pads have dark treads, launch pads have brass pistons and grind boosts have silver rails between green strips. To refresh the stills, run `RespawnSmoke.gd` and `SalvageSmoke.gd` sequentially in a window at `--fixed-fps 60` with `-- --mission-smoke --1080p`, then run `python -B -c "from tools.CharacterGallery import salvage_gallery; salvage_gallery()"`.

### Grind surfaces

![Sixteen grind profiles at the same scale and two live examples showing board contact and a worn crossing](art/GrindSurfaces.jpg)

Look for a thin amber glint along the top and paired marks at exposed ends. **Highlight rails** adds a high-contrast yellow or orange-red outline during missions. The ship practice rail uses the same rendering path. Wall faces, braces, crystal tips and hanging details are decorative.

Red stripes mark worn lines. Grinding adds strain across connected spans and repeat landings. After 1.1 seconds of total contact the line drops, then returns after four seconds with its wear timer reset. Reduced Motion stops shaking; either Reduced Motion or Reduced Flash steadies the glow. Outside the guaranteed worn platforms, optional lines have an 18% seeded chance of wear, excluding the start, gap crossings and event tiles.

`RailCap.gdshader` uses distance along the connected line for the glint and warning stripes. The lower corners meet at a miter through bends; the upper edge follows `GrindRail` exactly. Supports stand upright on the sampled floor. Their tops sit lower on steeper slopes so the downhill corner stays below the board. `Ravine` and `CableCrossing` use eight linked sloping spans between flat approaches. The rider follows the 88 px or 56 px dip respectively, with the pickup above the low point.

`GrindSurfaces.cs` fits whole pairs of forged links to a chain span. Rope and vine share a three-strand twist, with matching cross sections at each repeat. Wrapped ends, inset stone diamonds and metal collars distinguish the materials. Pipe drains, truss plates and cable saddles sit below the contact line. Biome fittings follow the distance along the crossing and skip bends that would cut through the plate. Leaves, coral forks and crystal clusters grow at irregular intervals within those clearances.

Center each collar on its beam. The wall and ledge sit farther back than the grind cap. Use `Scenery.Part` with `striped:true` to paint three slashes on both faces. This reserves the high bit of instance color alpha for `Enamel.gdshader`. The other seven bits still select the finish. Keep the amber contact line and red wear warning on `RailCap.gdshader` independent of this paint.

### Grind segments

Each standard mission gets one of the following [eight layouts, shown at ride distance](art/GrindLines.jpg). It uses a spare terrain slot after the regional profile or takes the late traversal slot. The introductory mission keeps its training sequence. Every layout has a continuous lower deck and a mineral on the elevated route.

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

After the opening mission, `MissionRoute.AddPassages` fills up to two ordinary terrain slots per ride. It leaves at least two segments between passages and keeps the long descent, events, crossings and grinding challenges intact. `PassageTile` owns the collision surfaces and rider transfers. `PassageModels` renders them in the mission view.

![Cascade, lift, inverter, phase gate, trapdoor chamber and the climb out of Crystal Hollow](art/Passages.jpg)

The passage walls use the same machine bays or stone relief as the approach. `Cascade.gdshader` stretches the flow between the cliff edge and basin. `PhaseGate.gdshader` shares one field material between the entry and exit coils. The effects sit behind the rider. Reduced Motion holds the flow, gate and arrow animations still; the lift rollers and hatch hinge continue to follow the moving floor.

The lift, hatch and lockdown markers use `SignalMark.Caution`. `Enamel.gdshader` paints the warning stripes on both sides in local coordinates so they turn with the hatch. The hinge pins and roller hubs move with their panels. The phase gate's copper bands, cyan coils and four amber locks all rotate around the same center.

In Crystal Hollow, quartz hangs from the chamber roof behind the board. The broken rim of the cave wall slopes down into the exit ramp. Run `PassageSmoke.gd` windowed before rebuilding the gallery. It captures the drop into the chamber and the ride out through the mouth of the cave.

| Passage | How to ride it |
| --- | --- |
| Falls | Coast off a 360 px cliff, land below the cascade, then ride a steep 210 px descent. Release directional input in the air to avoid spinning. Desert cliffs spill sand and industrial cliffs spill coolant. |
| Freight lift | Roll onto the striped platform. It carries the rider up 260 px and returns after unloading. |
| Gravity inverter | Enter the arrows on the ground. The field flips the rider during a guided ascent and releases them upright with an upward and forward boost. |
| Phase gate | Ride through the lower ring for an immediate one-way transfer to the upper ring. |
| Trapdoor | Jump the striped panel to stay above, or ride onto it to open a lower route with a mineral pickup. Stations and factories hide a depot; other biomes hide a crystal cave. Both routes rejoin before the exit. |

## Verification and replacement

Run from the project root with Godot 4.6.3 .NET. Run smoke scripts sequentially because they share a test save. `--1080p` sets the window size after the test preferences load.

```sh
dotnet build
godot --headless --script res://tools/RouteSmoke.gd -- --mission-smoke
godot --windowed --fixed-fps 60 --script res://tools/PassageSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/CrossingSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/RidingSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/DownhillSmoke.gd -- --mission-smoke --1080p --all-biomes --survey-seed=736
godot --windowed --fixed-fps 60 --script res://tools/ShipSmoke.gd -- --mission-smoke --1080p
godot --windowed --fixed-fps 60 --script res://tools/EnvironmentSmoke.gd -- --mission-smoke --1080p
godot --headless --fixed-fps 60 --script res://tools/WeatherSmoke.gd -- --mission-smoke
godot --windowed --fixed-fps 60 --script res://tools/WeatherSmoke.gd -- --mission-smoke --1080p
python tools/EnvironmentGallery.py
```

`RouteSmoke` checks 1,000 routes, deck seams, rail links and mission scenarios. `EnvironmentSmoke` builds a synthetic 40-tile gallery with flat, shallow, descending and ascending samples per biome. It checks both texture arrays, the moving landmarks, the weather and lighting controls, both stair treatments and continuous floor contact through a descent and climb. The windowed run saves `user://smoke-environment-00-0.png` through `09-3.png`. The gallery script uses Pillow and the Windows Godot save path. Neighboring landmarks can appear at biome boundaries.

The windowed environment check reads back rock transforms, column materials and terrain joins. It checks that the main ceiling crystals start inside the bounds of individual roof stones and that cactus stems clear the sandstone arches. `SceneryFixtures` samples 16 placements per constructed model and 96 per natural model against their reserved widths. It checks full rotor sweeps, hoist swing limits and a tile seam. The test also checks the depth order and projects foreground bounds at the riding camera's pitch. The four pier designs use `user://smoke-pier-{00,01,08,09}.png`. A second camera looks past the deck and weather for the corresponding structures (`smoke-works-*.png`) and six natural ridges (`smoke-grove-02.png` through `07`).

`EnvironmentSmoke` also checks the depth of each traffic lane, the hull, fairing and lamp batches on each ship, shared wing and tail meshes, and the finishes on the plants, crystals and regional landmarks. It toggles Reduced Motion to check that each flock or school holds its pose and then resumes moving.

To refresh [the scenery and ship comparison](art/WorldComparison.jpg), run `EnvironmentSmoke.gd`, `RespawnSmoke.gd` and `ShipSmoke.gd` sequentially on the earlier build with `--windowed --fixed-fps 60` and `-- --mission-smoke --1080p`. Copy the matching `user://smoke-*.png` captures into `_staging/polish_world/before/`. Run the same tests on the new build, then `python -B tools/EnvironmentGallery.py --world-before _staging/polish_world/before`. The script crops both sides from the same camera coordinates. Moving actors and rewards can differ between runs.

For the final parallax comparison, the test clears enemies and shots, then moves Ren 155 px right, 100 px up and back to the starting point. It checks the ride camera and layer positions with both motion settings. Compare the tower roofs between the second and third frames, then check that the scenery returns to its starting position in the fourth frame. Wildlife and wind keep moving during the standard capture.

`EnvironmentSmoke`, `PassageSmoke` and `DownhillSmoke` measure projected layer heights on both 45° ramps, the freight lift and long descents. The near layers must hold steady and the skyline should move only as the camera rises or falls. `EnvironmentSmoke` checks the maximum reach of a rotated mountain against a planet with the largest rings, even when the seed produces smaller features. `RidingSmoke` checks the near layers through a moving flip.

The survey seed reproduces the nine downhill captures. Omit it to sample a fresh set of missions. If the window loses focus and clears held actions, `DownhillSmoke` logs the tick and presses right again. Every descent must still cover the full test distance with zero airborne frames.

`PassageSmoke` checks projected helmet clearance beneath the bridge, stages a fall and rides across the jungle–ruins boundary. `DownhillSmoke` checks all four trail profiles. Add [`--all-biomes`](GAMEPLAY_REVIEW.md#verification-and-remaining-playtests) to include every planetary starting region. The terrain sheet uses captures from all three scripts. To refresh the historical comparison after capturing the [character gallery](#rider-and-track-visuals), run `python -B tools/CharacterGallery.py` followed by `python -B tools/EnvironmentGallery.py --compare`. This reads the older artwork from Git revision `000da79`.

The windowed tests project the cliff triangles at the riding camera's tilt, then sample every 16 px across intact ground to check for openings down to 1,400 px below the track. At exposed edges, `PassageSmoke` and `CrossingSmoke` check both outlines, their depth and that no rock triangle bridges a gap. The crossing fixtures include a double jump, a long cable and landings at different heights.

`CrossingSmoke` checks the 16 profiles, including the end marks, chain distance and joints on live rails. In a windowed run it applies the shader's bevel correction before checking the fittings and supports for vertices above the contact line, including on slopes. It captures the first grind and rides the lower route in all ten biomes. It also rides a worn line through collapse and repair and verifies the fragments have no grind markings.

Replace silhouettes in `Scenery.Draw` using the same bottom pivot and nominal 100-unit height. Keep gameplay shapes in `BuildGrindSurface` and `BuildBreakable` aligned with their 2D owners. Far silhouettes and collision-backed deck rendering live in `PlaceholderModels.cs`; `MissionView3D.cs` updates parallax and motion.
