# Rust Grind Galaxy sound effects and dialogue

> **Sound in the 3D campaign.** All speech is captioned, with short electronic phrases for the characters. The [soundtrack guide](MUSIC_PLAN.md) covers Grind Radio and the adaptive score.

### Combat and the ship

[Listen to the comparison](audio/DeckCheck.mp3) with the volume fixed. The first two pairs use the same attacks and station visits before and after the latest changes. The final three takes isolate the effects.

| Time | Listen for |
| --- | --- |
| 0:00 and 0:04.32 | Chain Lightning, Ice Lance and Cinder Mortar. In the second take, follow the mortar from launch at 0:07.16 to the blast on the right at 0:07.42. |
| 0:08.66 and 0:17.90 | Foundry, Augments, Bridge, Systems and Hangar. Listen for hydraulics at 0:24.60 and the pressure release at 0:25.81. |
| 0:27.11 | Crystal on the right, a soft shell on the left, then heavy plating. The plate cracks at 0:29.37, a critical lands at 0:30.14 and parts break away at 0:30.92. |
| 0:32.56 | An upgraded board grinding uphill near the edge of balance. |
| 0:34.58 | The other 15 offensive abilities. Listen for Caustic Wake at 0:38.30 and the splash when it reaches the ground at 0:38.98. |

### Voices, first ride and patrols

[Listen to the opening shots and first Extraction](audio/SoundCheck.mp3). This recording skips the playable mine.

| Time | Listen for |
| --- | --- |
| 0:00 | Ren’s clipped reply, Iva’s rising voice, then a crew radio. |
| 0:03 | The ore rail, the Iron Vow raid and a failing drive. Listen for the two pairs of knocks at 0:28. |
| 0:30 | A probe and launch, charged jump, Kickflip with Ice Lance and rail contact. Compare the shield block at 0:35 with the hull hit and low double pulse at 0:37. |
| 0:39 | The signal and Iva’s warning. The Keeper's latch closes under the alarm at 0:41.79. Listen for the three ticks at 0:45 and the jump just before the press lands. |

[Compare the starter ride before and after balancing](audio/MixComparison.mp3). The new mix starts at **0:08.68**. Keep playback volume fixed. Listen for the launch, the Ice Lance hit and the extraction latch in each take. The end of the ride used to be the loudest moment. In the new take, the hull hit and low-health warning stand out.

[Hear the patrols, five different spaces and a wall moving into the sound path](audio/SpaceCheck.mp3). Headphones help with the first two passes. The quieter sounds here are at their in-game levels.

| Time | Listen for |
| --- | --- |
| 0:00 | Rivet Rotor approaches from the right, passes overhead and fades to the left. |
| 0:05.62 | Echo Bat flutters in the opposite direction. |
| 0:11.23 | Canopy Ox plants heavy feet. At 0:13.49 a Glow Grub skitters in, then winds up for a pounce. |
| 0:15.74 | The same rail snaps in Desert, Station, Mountain, Underwater and Caves, in that order. |
| 0:25.53 | A rotor hovers on the right. A wall blocks it at 0:26.53. The sound clears at 0:28.03. |

### Mountain encounter and individual sounds

[Listen to the mountain comparison](audio/FieldCheck.mp3). The first two takes include the score, motor and weather. Keep the volume fixed. The later sections isolate individual groups of sounds.

| Time | Listen for |
| --- | --- |
| 0:00 | Earlier mix. Land in Mountain, face a Glow Grub and accelerate past a projectile. |
| 0:06.92 | Same encounter with snow under the board. The grub spots Ren at 0:07.48, winds up at 0:08.69 and lunges at 0:09.06. The round slips behind to the left at 0:11.10. |
| 0:13.83 | Six landings: steel, rock, snow, leaves, sand and reef. |
| 0:20.01 | Two clacks on a three-span descent. At 0:21.82 a returning blade passes to the right. |
| 0:23.81 | A damaged Foundry Plow sputters and crumples on the right. A Hail Prism breaks on the left. |
| 0:27.57 | Guardian arrivals: Scrap Keeper, Glass Fang, Spore Engine, Sun Eater, the Hollow and Crown of Rust. |
| 0:34.86 | Station interference, a Jungle rustle at 0:37.94, Underwater sonar at 0:41.02 and cave drops at 0:44.10. |

## What should the game sound like?

Start with a length of steel rail. Drag a bolt along it for the grind, snap a clamp shut for the board catch, then tap the steel with a wrench for Iva's signal. Ren hears the same taps through the mine pipes and on the recorder in the loading yard.

Let the machinery sound old enough to need repairs. Give the board a smooth electric drive underneath the loose fittings. Save the clearest electronic sounds for things the player needs to understand: a shield catching a shot, a weapon about to fire, a familiar voice on the radio.

**In the current build:** [GameAudio](../scripts/game/GameAudio.cs) uses 197 short WAVs and 45 Vorbis tracks for effects and story scenes. [Riding, weather and warnings](../scripts/game/GameAudio.Ride.cs) use 33 loops, [patrols](../scripts/game/GameAudio.Mobs.cs) use four and [ship equipment](../scripts/world/ShipDeck.Audio.cs) uses five. The other three tracks are stereo opening scenes. The [story player](../scripts/game/GameAudio.Story.cs) adds speech and knocks separately. The [adaptive score](../scripts/game/GameAudio.Score.cs) follows speed, tricks and danger. The optional [Grind Radio](MUSIC_PLAN.md#grind-radio) library adds 25 Side Roads songs and 80 Night Service songs.

### Listening presets

Choose a **Listening preset** under **Settings → Sound and accessibility**, then **Apply**. The preset is shared across slots. Switching presets keeps the six saved slider values and respects mutes. Older settings files start on Balanced.

[Compare all five presets](audio/PresetCheck.mp3) in menu order. Listen for a group approaching from the right, then another from the left. Each pass includes a flying enemy, a heavy machine winding up, a rail snap and a breakup. The score and weather continue through the test.

| Starts | Preset | What changes |
| --- | --- | --- |
| 0:00 | Balanced | Default mix. Try this first when comparing a new pair of speakers. |
| 0:07.43 | Immersive | Raises Ambience by 3 dB and reflections by 2 dB. Try the ship, then ride through a hatch. |
| 0:14.85 | Headphones | Widens movement and directional effects. Reduces reflections by 2 dB. Follow the heavy machine on the right at 0:16.04 and on the left at 0:19.60. |
| 0:22.28 | Night mode | Compresses louder sounds on the master bus, with a small lift for quiet sounds and ambience. |
| 0:29.70 | Combat focus | Lowers the score and motor by 3 dB, ambience by 5 dB and reflections by 6 dB. Brings enemy warnings forward by lowering competing effects during windups. |

Under **Settings → Sound and accessibility**, **Hear Ren** previews Ren, Iva and crew in turn. **Dialogue chirps** defaults on. Disable it and choose **Apply** to keep text, steel knocks, opening machinery and warnings without speech. **UI** controls radio speech, knocks, menus and station actions. **SFX** controls riding, combat, pickups and opening machinery. **Ambience** controls ventilation, environmental sound and weather. The **Music** slider controls the adaptive score and [Grind Radio](MUSIC_PLAN.md#grind-radio). During a song, listen for the music to recede as Iva speaks and as the first Keeper warning sounds. The direct flying patrols have a wider stereo image; their echoes still follow the room.

**Motor & grind** starts at 75% and covers drive, Overclock, held charge, rail joints and sustained rail friction. Lower it to keep the brief latch, release and rail failure cues clear on long rides. **Reverb & echo** starts at 70%. It controls environmental reflections and the separate, much quieter room reflection on [Music](MUSIC_PLAN.md#music-mix). At zero, you can still hear the original impacts and the direction of approaching enemies. Muting SFX silences the motor and environmental reflections while music follows its own volume slider.

On a black Umbra rail, listen for a low clamp and a short electrical crackle on attachment. The board coils rise in pitch through the first second of contact and with jump charge. A joint keeps the hum going. A new catch repeats the clamp and controller pulse. Releasing in the mint zone plays the higher Perfect note when the next rail catches the board. Breakaway uses the rail snap as the entrance drops.

On [mineral lines](ENVIRONMENT_INVENTORY.md#mineral-rails), listen for Solar’s rising boost on entry, Cinder’s ignition and Azure’s icy sweep as the board travels. Each Verdant repair plays a soft pop. Lumen chimes once when the prism is ready. Crossing a joint keeps the current charge.

## Talking and cutscenes

Each [caption or transmission](../scripts/game/CampaignStory.cs) appears in full. A speaker gets a phrase of two to four electronic syllables, usually under a second. Iva's “I'm alive” gets an upward scoop, a breath of silence and a softer chirp. Her joke about the oven gets a long, dry falling note. The rest of the reading time stays quiet.

| Speaker | Sound |
| --- | --- |
| Ren | Warm, slightly rough buzz. Quick pickup, clipped falling finish. |
| Iva | Same underlying tone as Ren with a smooth upward bend and a longer, rounded release. The radio noise clears once she joins her brother on the ship. |
| Pa and Ma | The crew chirp without radio static. Listen for their exchanges with Ren as the Hangar unloads after each rescue. |
| Tug and dock crews | Short, uneven bursts through a narrow radio filter, with a little static as the channel opens. |
| Fleet channel and records | Evenly spaced pulses for fleet traffic. A paper feed and a single stop for a yard receipt. |
| The Hollow | On arrival in the decoy fleet, Ren's voice comes back twice with the same piece missing. |

The opening, new sector arrivals, guardian approaches and milestone results play once. Advancing or skipping cuts the phrase. Browsing the Bridge log stays quiet. A guardian approach starts with the knock signal and omits the radio response if a warning is already active.

### The four opening shots

1. **Waking under the lift:** The ore rail grinds under Ren's first phrase. A tug engine passes in the distance.
2. **Raid:** A series of electronic calls precedes the impact as an Iron Vow carrier hits the lift.
3. **First hover:** A damaged drive winds down and a loose cable scrapes metal as Ren salvages his leg coils.
4. **Signal:** Just steel: *tap tap … tap tap*. The sound and [visible trace](../scripts/ui/OpeningSequence.cs) share `GameAudio.KnockIntervals`. Ride music starts in the mine.

The two pairs mean “wait for me.” Listen for them on the high ore line and at the recorder in the loading yard. Each clue plays once per ride, even if Ren turns back. Crossing the green gate plays the reform sound as the tug beams him up. The finale's three taps mean “open up,” followed by the latches releasing in succession.

## Riding and combat

The first listening test is a single jump. Close your eyes and listen for when the board leaves the deck, when Ren catches it and how well the landing went.

| Moment | What to hear |
| --- | --- |
| Coast, charge, ollie | Speed brings up air past the helmet. The motor rises with charge, clicks once at full charge and vents on release. The motor drops 6 dB in the air. |
| Flip, grab, grind | A rotating swish and boot catch for flips, glove slap and release for grabs. A grind has a bite, continuous friction and a release. The 72 techniques share these gestures, timed to the actual move. |
| [Rail contact](ENVIRONMENT_INVENTORY.md#grind-surfaces) | Steel rasp, chain chatter, rope or vine rub and stone grit follow the visible surface. Each change of span adds a small clack, softer on timber, vines and rope. Poor balance makes the contact stutter. A worn line creaks at 61% strain before it snaps. |
| Touchdown and recovery | A harder impact makes the suspension thump louder and lower. A crisp latch marks perfect landings. On a bail, hear the board skitter away, armor slide and the drive catch again on remount. |
| Tricks with sockets | A starter Kickflip ends in the sharp ice fracture of Ice Lance. Nose Grab fires Chain Lightning as the reach begins. Hardlight Shield powers up when the board bites into the rail. |
| Hits and protection | Full block: hollow, elastic ring. Hull damage: short crunch near the helmet. Partial block: ring with a smaller crunch. Enemy armor dents farther away. Loose parts follow heavy breakups and blasts. |
| Low hull and destruction | Crossing 25% hull triggers a descending double pulse just after the impact. Upper harmonics help it carry on small speakers. On destruction the motor cuts out. Cargo rattles away on respawn only if something was lost. |
| Ultimate | One brief ready cue. Overclock adds a motor surge, a low sustained layer and a spin-down when it ends. |

The board strains uphill on the ground or a rail. Permanent Ollie, hull and reactor upgrades add a faint coil tone at speed and lower the motor pitch. Try swapping Boards in Practice at the same speed. A level 21 Board lowers the motor by one more semitone at full speed. Idle pitch and volume stay the same.

Near the edge of balance, listen for an irregular electrical flutter. At 25% hull or less, a loose fitting rattles while moving. A perfect landing with at least two completed air tricks gets a quiet rising chord in place of the single latch. These details follow **Motor & grind**.

[Weapon sounds](../scripts/game/GameAudio.Combat.cs) follow the socket and its actual target. **Cinder** ignites gas, **Solar** arcs, **Umbra** pulls inward, **Azure** cracks ice, **Verdant** fizzes and **Lumen** rings like glass. All 18 offensive sockets have distinct cues. Listen for the launch at the rider and a short sweep toward the target on Ice Lance or Velocity Cannon. Cinder Mortar bursts when its delayed zone resolves. Caustic Wake splashes only when a falling drop meets a surface. A missed targeted cast gets no impact. Prism Beam and Flamethrower sustain a single loop between damage pulses. Other sockets share defense, movement or utility cues with mineral-dependent pitch.

Ordinary metal, heavy plating, crystalline shells and softer bodies have separate impact sounds. Crossing half health on a surviving heavy or guardian adds an armor crunch. This is an audible indication of wear; damage rules stay the same. Direct criticals carry a short rising overtone. Periodic damage stays quieter. A heavy breakup, Bomb Bot explosion or mortar hit can scatter a second layer of falling parts. Shared cooldowns limit impacts and debris in crowds.

The full-charge sustain drops 4 dB over half a second. Rail friction settles by 2 dB over the first second. A flurry of shots, hits, breaks, scrap, minerals or menu focus changes keeps its first attack. Subsequent sounds in the same group drop by up to 4 dB, returning to full level after 350 ms beyond the cooldown.

### Contact feedback

[Listen to the landing, two strikes, block, shield break and hull hit](audio/Contacts.mp3). This recording uses the mission mixer with music, ambient sound and UI muted. Listen for the landing at **0:00.19** and compare the light strike at **0:01.03** with the heavy strike at **0:01.58**. The shield blocks the first shot at **0:02.79**. The second uses exactly the remaining shield points at **0:03.25**. The third hits the hull at **0:03.72**.

- **Hard landing:** The suspension bottoms out, followed by two lighter metal stops. This layer follows **Motor & grind**. Water, snow and sand soften it. The controller’s low motor and the camera kick follow the same touchdown speed.
- **Direct hit:** Criticals and hits dealing at least 25 HP add a short hammer sound on the target’s side and a brief controller tap. Damage over time skips this accent. A marked guardian strike suppresses the hammer and suspension layers to keep the warning audible.
- **Shield depleted:** A falling note and three metallic clicks mark the hit that spends the last shield point. If damage gets through, the hull crunch and low motor follow the fraction that penetrated. Letting a shield expire quietly costs no hull and plays no break sound.

`BuildSounds.py --contacts` synthesizes just these three WAVs. `--check` validates the whole library. The older audio comparisons above predate these layers. To refresh the recording:

```sh
godot --path . --windowed --max-fps 60 --script res://tools/MixSmoke.gd -- --mission-smoke --540p --survey-seed=731 --record-effects --contacts
python tools/BuildSounds.py --contact-preview "<Godot user data folder>"
```

### Speed, surfaces and close calls

The same suspension spring sits under six clean landing sounds. Ship, Industrial, Station and City decks ring with steel. Listen for snow in Mountain, grass and leaves in Hills and Jungle, loose grit in Desert, stone chips in Caves and Ruins, and bubbles over a muffled thump Underwater. Each has three takes. A transition deck changes material halfway across. Impact speed controls the level and pitch.

At speed, the steady wind eases down as a rougher stereo rush comes up. Descents bring out more of that rush. Above 245 px/s, passing a nearby vent, column or tree adds a brief puff of air on **Ambience**. The sound stays at the prop as it falls behind. Rail clacks follow actual joints in either direction, with an 80 ms minimum gap.

[Projectile passes](../scripts/projectiles/BulletProjectile.cs) use the shot's movement relative to the rider. Both positions are sampled at the same physics tick so a faster display doesn't change the pitch. A near miss between 21 and 52 px from the center of the collision box makes a short falling whistle toward the side the shot exits. A [perfect dodge](GAMEPLAY_REVIEW.md#manuals-momentum-and-wall-rides) adds a higher chime. A vertical shot sounds on the side it passes. A returning blade gets one sound, even if it comes close twice. Hits, blocks and wide misses keep their usual feedback. Near misses work with reduced motion enabled. The marked guardian strike suppresses new whistles and joint clacks.

### Hearing enemies approach

The [3D listener](../scripts/game/GameAudio.Mobs.cs) travels with Ren, keeping screen left and right stable when he flips or the camera looks ahead. An enemy can be heard from up to 620 px away. Listen for a quiet, muffled sound at the edge of the screen, a brighter sound as it approaches and a small pitch drop as it passes. Distance includes height. A flyer directly overhead stays centered.

| Movement | What to hear |
| --- | --- |
| Raiders and walkers | Footsteps follow the stride and landing. Heavy machines plant a lower boot. Small runners and pack members skitter. Each foot type rotates through three takes. |
| Treads and Bomb Bots | A rolling motor and loose plates rise with speed. Listen for the separate fuse on a Bomb Bot. |
| Flyers | Rotor blades beat against each other on drones. Wings, moths, rays, bells and serpents have a softer flutter. |
| Fixed sentries | A servo sweeps, stops against a latch and rests. |

One ground enemy and one flyer lead the movement mix. Each can crossfade to a replacement over 120 ms, with the outgoing sound staying on its own side. A slight preference for the current source keeps close pack members from swapping every frame. Radial velocity bends the pitch by up to 10%, easing through the point of closest approach. Movement recedes during attack warnings. Staggered, distracted, sleeping and defeated enemies drop out of the movement mix.

Each selected source checks for terrain between the rider and its aim point every 100 ms. Cover lowers direct movement by up to 8 dB, rolls off highs above 820 Hz and takes 3 dB off the room send. Warnings retain their separate path. Wind past the helmet changes with travel direction. Rain, snow and blowing sand soften distant scenery; sounds coming against the wind lose more detail.

The closest member of a newly alerted group can chirp once within 460 px. A biome enemy or melee raider gives a short electronic growl on attack release. Interrupting a windup cancels that growl. A motor at one-third health or less can misfire in a quiet gap. Small machines chatter at a higher pitch; heavy machines sound lower. On destruction, listen for loose tin on small bodies, cracking glass on crystal, bell and idol shells, and folding plates on heavies and bosses. All four breakup sounds share one cooldown, including the original metal burst.

### Sounds anchored to the landscape

[Scenery sounds](../scripts/game/GameAudio.Scenery.cs) come from the placed 3D vents, tall props and landmarks. One can start within 340 px, normally every 5–10 seconds after the first. The sound stays in place and loses level and brightness with distance. The next event waits through attack warnings and recovery. All of these sounds, including their recorded tails, follow **Ambience**. Choosing sites and clips uses a separate random sequence from enemy behavior and loot.

| Place | Listen for |
| --- | --- |
| Industrial / Station | A pressure release or piston stroke in the yard. Airlock doors or a brief burst of interference at the station. |
| Jungle / Hills | A two-part call or a rustle near the canopy. Higher birdsong or grass moving on an open slope. |
| Desert / Mountain | Blown sand or rattling scrap. Ice cracking or rocks tumbling downhill. |
| Underwater / Caves | A sonar return or a low, bending call. Drips or falling stone with a long tail. |
| Ruins / City | Arcing cables or a seized mechanism. A passing motor or a distant two-tone horn. |

### Biome acoustics

The [reflection mix](../scripts/game/GameAudio.Acoustics.cs) follows the same position on the transition deck as the sky and weather, in either direction. The two ambient loops crossfade at equal power. Impacts, board contacts, weapons and patrols feed a shared SFX bus. It filters out low rumble, adds reflections at 47 and 191 ms, then adds a room tail. The delay times stay fixed while their levels, brightness and the reverb change. Distant patrols lose direct sound faster than reflections.

| Biomes | What to hear on a rail snap |
| --- | --- |
| Industrial, Station, City | A short metallic reflection in the yard, a larger enclosed space on the station and a lighter street reflection in the city. |
| Jungle, Hills, Desert | Foliage softens the high end. Hills sound open. The desert has the faintest return. |
| Mountain, Ruins | A distinct distant echo on the mountainside. Broken walls add a closer reflection in the ruins. |
| Underwater, Caves | A muffled wash underwater. A clear second impact and the longest tail in the caves. |
| Asteroid belt, Basalt wastes, Relay base | Almost no return in orbit. Distant echoes from the basalt and a shorter reflection off bunker walls. |
| Launch bay, Gun deck, Drive core | A broad hangar echo, close metallic slap off the battery housing and a longer tail in the reactor. A booster cue marks loss of gravity and a seal sound marks re-entry. |

The 22 biomes share ten sets of ambient loops and local recordings. Asteroids use Caves, basalt uses Desert, the base and gun deck use Industrial, and the launch bay and drive core use Station. The mineral regions also share the acoustics of their habitats: Caves for Cinder and Umbra, Industrial for Solar, Desert for Lumen, Mountain for Azure and Jungle for Verdant.

Listen for the change in reflections below a trapdoor, down in a waterfall basin, or next to a lift, inverter or portal. On a two-level bridge the lower route gets a short, close reflection. The upper route, gaps and suspended rails sound more open. The environmental bus leaves radio voices, steel knocks, warning ticks, shield and hull feedback, pickup chimes, menus and music alone. Inventory and pause silence the return, including any buffered tail.

### Warnings players can learn

The 146 regular enemy species and 44 rail guards share cues by attack type. Listen for a spring winding tight before a pounce, a descending rush before a dive, and a dragging tread on heavy machines. Larger bodies pitch the windup lower. A Bomb Bot's fuse accelerates as it approaches detonation. The first approach to each avalanche or landslide triggers a crack; a creak warns of thorn roots.

Two [approach messages](../scripts/game/CampaignStory.cs) give audible instructions: “Jump on the last tick” and “Hear that whistle?” Each [marked strike](CAMPAIGN_LOOP.md#sectors-and-progression) keeps its sound when the Crown borrows it.

| Guardian | Warning and response |
| --- | --- |
| Scrap Keeper | Three rising steel ticks at 0%, 31% and 63% of the windup. Start charging on the first, release on the last. At normal speed that leaves 350 ms to clear the deck. The board's usual full-charge click stays out of the way. |
| Glass Fang | A high, airy whistle cuts overhead. Stay low. |
| Spore Engine | Two fibrous creaks squeeze toward one another. Hold the gap. |
| Sun Eater | A transformer strains upward. Leave the marked column. |
| The Hollow | Two detuned motors beat against each other. Follow the safe lane shown on the HUD. |

The [attack's actual progress](../scripts/enemies/CombatDroneEnemy.cs) drives the warning, including slows and cancellations. Marked strikes have priority. Other enemies compete by distance for a single warning, with a slight preference for the current attacker. A drone charges through the muzzle marks. Firing comes from fresh projectiles. All visual cues remain available with audio muted.

At arena entry each guardian has a distinct mechanical sound under the alarm: the Keeper's latch, Glass Fang's glass scrape, the Spore Engine's twisting roots, the Sun Eater's electrical surge, the Hollow's slipping motors and the Crown's stack of steel resonances. Phase two raises the pitch. If the phase changes during a marked strike, the extra sound stays out of the way. The Crown still uses the original attack warnings when borrowing another guardian's strike.

## Ship, routes and rewards

Listen for progressively higher salvage notes from Common through Unique. Legendary and Unique equipment add a crystal accent, with the higher note for Unique. Results replay the accent for the highest qualifying reward. On a successful return the crew can exchange a short radio message during unloading; **Dialogue chirps** controls the voice and leaves the caption visible.

Ride from left to right across the [ship deck](../scripts/world/ShipDeck.Audio.cs). The furnace pump, Augments motor, soft Bridge hum, Systems buzz and Hangar fans stay with their machines. Jump and land to compare the close workbench with the more reflective cargo bay. The Hangar quiets while the mining ship is away. Behind the bulkhead, a ratchet, welder, service robot or occasional hull creak sounds between stretches of quiet.

Select the Hangar on the deck plan from the Bridge. Listen for the click, the passing Systems buzz and a single arrival chime at the gold pad. The chime rises in pitch from Foundry to Hangar. It follows **UI** volume along with button feedback and transaction confirmations.

Entering a station opens a hydraulic door. Returning to the deck releases the seal. Machinery and maintenance stop during station work and inventory. These sounds follow **Ambience**.

| Where | What to hear |
| --- | --- |
| Ship and menus | Low ventilation connects the deck. A Bridge scan sweeps back with a reply, the Foundry vents heat and Augments seats a part with a spring click. Ship transactions sound their confirmation after a successful save. |
| [Ten ambient sets](ENVIRONMENT_INVENTORY.md#biome-packs) | At borders the backgrounds crossfade: conveyors in Industrial, hull flex in Station, insects in Jungle, grass in Hills, blowing grit in Desert, gusts in Mountain, bubbles Underwater, drips in Caves, loose masonry in Ruins and passing traffic in City. Wind and rain follow the weather. |
| Route and mission | Gold pads fire upward; green pads surge forward. Checkpoints play a short rising sweep. Lockdown clamps shut and vents on release. The Escape warning grows louder and rises in pitch as the regional hazard closes in. Races have a three-count and a distinct start tone. The ghost stays silent. |
| [Passages](ENVIRONMENT_INVENTORY.md#dynamic-passages) | Listen for a low hydraulic stroke as the lift starts and a seal as it docks. A quicker stroke opens the hatch. Both machines use **Ambience**. The inverter pairs a low gravity sweep with a boost at release. The gate pairs a higher sweep with a trailing energy tone. Both fields use **SFX**. |
| Rapids and pools | **Ambience** carries a separate pitched-down rain loop beside the chute or waterfall. It fades across the pool, plays lower over lava and falls silent on ice and snow. Listen for the boost cue as the board picks up the current and the reef splash on water landings. Powder Falls keeps the mountain ambience and snow landing sound. |
| Cargo and extraction | Scrap rattles into a bin; minerals ring briefly. A magnet haul groups pickups into a short flurry. A locked gate strains against its bolts. At extraction the bolts slide free and the cargo bay seals. |

## Sources and rebuilding

The [runtime library](../assets/audio/) is ready to play. [BuildSounds.py](../tools/BuildSounds.py) renders the effects offline at 44.1 kHz. It trims, filters, retimes and layers metal, glass, fabric, latches, footsteps, coins and other foley with synthetic resonances, noise, motors, room reflections and radio syllables. The recordings come from Kenney's [Impact Sounds 1.0](https://kenney.nl/assets/impact-sounds) and [RPG Audio](https://kenney.nl/assets/rpg-audio). Both packs include a [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) dedication. The renderer names every source clip. No recordings of actors are used.

1. Download the original ZIPs. Put them in `assets/audio/_staging/` as `impact-sounds.zip` and `rpg-audio.zip`, alongside an empty `.gdignore`. Keep the ZIPs there, outside version control and exports.
2. For an offline rebuild, install Python 3.12 with NumPy, SciPy and SoundFile, and put FFmpeg with `libvorbis` on `PATH`. The first pass used NumPy 2.5.5, SciPy 1.18.1, SoundFile 0.14.0 and FFmpeg 8.0.1. Run `python tools/BuildSounds.py` from the project root. This replaces the rendered files. Run `dotnet build` and `godot --headless --import` before testing.
3. Short cues use mono 16-bit PCM sources. Longer layers use Vorbis. The renderer overlaps the loop ends, moves the cut to a quiet crossing and tapers the codec boundary. Godot enables looping at runtime. Landings, swishes, armor hits, scrap and minerals rotate through three takes each. Breaks have two or three takes per material. Rapid repeats share a cooldown. Nearby threats pan modestly left or right through SFX.

The SFX chain uses a high shelf at 3.2 kHz and gentle compression for overlapping peaks. On an isolated rail snap, the shelf reduced 4 kHz by 1.1 dB and 8 kHz by 1.5 dB, with less than 0.1 dB of change below 1 kHz. Hull damage, enemy warnings, criticals, armor cracks, explosions and Ultimate activations briefly lower competing layers. The master limiter comes last, with its ceiling set to −2.3 dBFS. The recordings below document successive builds. Each preview preserves the relative levels of its original takes.

Run `python tools/BuildSounds.py --check` to check the decoded files without the ZIPs. It verifies sample rates, signal levels, one-shot endpoints, shot lengths and loop seams. It also checks that ambience is stereo, positional sources are mono and each biome has both local events. The same checks run after a rebuild.

## Recording the game mix

Run [AudioSmoke.gd](../tools/AudioSmoke.gd) in a window with Godot 4.6 .NET. Use disposable settings and saves. Run smoke tests one at a time.

The windowed tests play Grind Radio when the local songs are installed and enabled. Keep captures containing these songs local. For the public previews below, record in a clean copy without the optional library.

```sh
godot --path . --windowed --max-fps 60 --script res://tools/AudioSmoke.gd -- --mission-smoke --campaign --540p --survey-seed=731 --record-effects
```

This test records the master bus after the limiter to `user://smoke-sound-{radio,opening,ride,keeper}.wav`. It checks the clips, preview and setting, opening, launch, charged jump, Ice Lance, shield, rail contact, inventory suspension, hull damage, extraction and Keeper timing. The ride uses a dummy target and scripted placement on a real rail. The guardian fixture skips earlier contracts, uses damage immunity and checks that the starter ollie clears the marked height. Require `AUDIO SMOKE PASSED` with no errors.

The fixture allows 200 ms for output and reaction after both the first and last ticks. The starter ollie cleared the strike by 28.8 px in the recorded run. For a faster check, replace `--max-fps 60` with `--fixed-fps 60` and omit `--record-effects`. `--audio-driver Dummy` silences local output while the mixer still runs. The preview joins the four recordings at their original levels, with short fades and gaps between takes. It measures −24.9 LUFS integrated and −6.2 dBTP. Folding to mono changed integrated loudness by 0.1 LU.

The comparison uses two seed-731 runs. Their load times and individual attack timing vary. The loudest 100 ms at extraction fell by 6.0 dB and the launch by 3.8 dB (K-weighted master recordings). At default settings, sustained full-speed grinding is 6.5 dB lower: 2 dB from speed tuning, 2 dB as the contact settles and 2.5 dB from the new fader. The Keeper’s tick gains are unchanged.

To update the MP3, run `python tools/BuildSounds.py --preview "<recordings directory>"` with the folder printed by `AudioSmoke`. This overwrites `docs/audio/SoundCheck.mp3` and reports the start of each section. To rebuild `MixComparison.mp3`, save the earlier ride to a separate folder first, then use `--compare "<earlier folder>" "<new folder>"`. Check timing and levels again after replacing previews.

### Recording patrols and reflections

```sh
godot --path . --windowed --max-fps 60 --script res://tools/AcousticsSmoke.gd -- --mission-smoke --540p --survey-seed=731 --record-effects
python tools/BuildSounds.py --space "<recordings directory>"
```

[AcousticsSmoke](../tools/AcousticsSmoke.gd) uses the full-kit gallery and mutes music, motor, ambience and UI for this test only. It samples the ten profiles, adds a two-way border between Underwater and Caves, tests competing sources and checks pause, inventory and removal. The flyers follow scripted paths. The walkers use their own AI. Recording adds stereo checks, a dry reference snap with the reflections bus muted and a stationary rotor with and without cover. Require `ACOUSTICS SMOKE PASSED` with no errors.

In the recorded passes, the approaching side was 6.2 dB louder for the rotor and 6.6 dB louder for the bat. That reversed to 4.2 and 3.5 dB on the departing side. Each lost less than 1 dB RMS on a mono fold-down. Aligning each snap with the dry recording showed the first difference at about 47 ms. All five snaps peaked at −11.7 dBFS.

In the final take, the test places a terrain wall between the rider and the rotor, then removes it from the terrain layer. The direct path dropped 8.0 dB. Including cave reflections, the recorded sound fell 8.6 dB RMS overall and 13.3 dB in the 2.3–12.5 kHz band. The two unobstructed sections were within 0.2 dB of each other.

### Recording movement, reactions and scenery

```sh
godot --path . --windowed --max-fps 60 --script res://tools/FieldAudioSmoke.gd -- --mission-smoke --540p --survey-seed=731 --record-effects
python tools/BuildSounds.py --field "<earlier folder>" "<new folder>"
```

[FieldAudioSmoke](../tools/FieldAudioSmoke.gd) uses the full-kit gallery. It drops the rider onto the snow, spawns a Glow Grub with its normal AI, then moves the rider at 360 px/s past a 240 px/s round. The whistle's pitch scale was 0.904 at 60, 120 and 144 fps. For comparisons, save `smoke-sound-encounter.wav` before changing the mix. The next run overwrites it.

Both takes in the preview last 6.69 seconds and measure −28.9 LUFS integrated. In the new take, the loudest 100 ms of the landing fell by 1.7 dB and the breakup by 3.3 dB. The pounce warning stayed within 0.4 dB of the earlier take. These measurements use the K-weighted master with the score and weather running. Individual timings vary slightly with the mixer and physics clock.

The remaining takes isolate impacts, a three-span rail, a returning blade with reduced motion enabled, two enemy shells and all six guardian arrivals. The test disables random balance drift for the rail recording. It checks a direct hit and a wide miss for unwanted whistles, fires a shot vertically past the left side and interrupts a pounce. It waits for a sound at a placed prop in each biome and checks distance, pause and extraction. Opening inventory also freezes a 3D sound queued for the next physics tick.

The preview keeps the final 2.85 seconds of four scenery recordings to shorten the wait. The complete preview measures −29.4 LUFS integrated and −10.4 dBTP. Folding it to mono changes loudness by 0.1 LU. The isolated blade was 7.8 dB louder on the right. Require `FIELD AUDIO SMOKE PASSED` with no errors.

### Recording combat, the ship and listening presets

```sh
godot --path . --windowed --max-fps 60 --script res://tools/MixSmoke.gd -- --mission-smoke --540p --survey-seed=731 --record-effects
python tools/BuildSounds.py --mix "<earlier folder>" "<new folder>"
```

[MixSmoke](../tools/MixSmoke.gd) uses the full-kit gallery with scripted sockets at campaign damage scale. The three attacks use the grab input against stationary targets. The ship take visits each station for 80 physics ticks, enters the Hangar and returns. Preserve `smoke-sound-duel.wav` and `smoke-sound-bays.wav` from the earlier build in a separate folder before recording a comparison. The remaining takes isolate weapons, armor and motor sounds. The fixture disables random balance drift, fits a test critical passive and seeds one roll so the same hit always triggers it. Require `MIX SMOKE PASSED` with no errors.

The earlier and later combat takes measured −26.8 and −27.2 LUFS integrated. Over 2.8–6.5 kHz the later take was 1.0 dB quieter in RMS. The mortar burst was 6.0 dB louder on its target side over the first 150 ms. The ship went from −35.6 to −34.2 LUFS. The second build used Godot's 60 fps movie clock for these takes to keep the physics and audio clocks together.

The 48.76-second `DeckCheck.mp3` measures −29.3 LUFS integrated and −8.0 dBTP. Averaging left and right and playing that signal through both channels gives −29.5 LUFS. A 100 Hz–12 kHz stereo filter gives −30.0 LUFS, and a 240 Hz–7.5 kHz mono filter gives −30.9 LUFS. These are rough checks for loss of detail on a TV or small speaker. They cannot measure intelligibility, fatigue or latency on physical devices.

Add `--long-mix` after the `--` separator for a three-minute scripted mission test. This replaces the short checks with ten passes per preset, alternating direction through all biomes at 300 px/s. Four enemies per pass use their own AI. The fixture snaps a rail, delivers grouped hits and counts active players. With recording on, it writes `smoke-sound-preset-0.wav` through `smoke-sound-preset-4.wav` in menu order. Preset changes here apply only to the running test. Require `LONG MIX SMOKE PASSED`. Allow at least 12,000 frames at 60 fps.

Use `python tools/BuildSounds.py --presets "<recordings directory>"` to build `PresetCheck.mp3` from the first two passes of each take. To synchronize sample timing across presets, replace `--max-fps 60` with `--fixed-fps 60 --write-movie "<temporary folder>/mix.avi"` in the Godot command. The preview still uses the master WAVs. The dummy driver alone can record fewer samples than expected during a busy run.

The busiest sample in the three-minute recording had 20 active players. Accelerated runs with the dummy driver reached 28. Each preset used the same pool. The following measurements cover each complete 36-second take. The preview measures −25.4 LUFS integrated and −6.3 dBTP, with a 0.5 LU change in mono.

| Preset | Integrated loudness | True peak | Heavy warning above preceding sound | Louder on the approaching side |
| --- | ---: | ---: | ---: | ---: |
| Balanced | −24.7 LUFS | −7.0 dBTP | 7.6 dB | 5.9 dB |
| Immersive | −24.4 LUFS | −6.4 dBTP | 7.8 dB | 6.0 dB |
| Headphones | −24.6 LUFS | −6.0 dBTP | 8.3 dB | 8.3 dB |
| Night mode | −27.7 LUFS | −12.5 dBTP | 2.9 dB | 6.1 dB |
| Combat focus | −25.9 LUFS | −7.1 dBTP | 9.2 dB | 6.7 dB |

The last two columns are medians over ten Foundry Plow warnings per preset. Align each attack with `Tread.wav`. Compare the loudest 100 ms in the 130 ms before and after onset using K-weighting. For direction, compare left and right RMS in the first 130 ms. The weather, score and enemies continue to play, so the readings include other sounds.

All 50 warnings were louder on the approaching side. With the TV filter and 20% of each channel mixed into its opposite, the smallest difference was 2.8 dB. Averaging the two channels to mono cost at most 1.2 dB RMS on any of these warnings.

Night mode mixes 76% compressed audio with 24% of the original signal so a second warning can cut through an attack. Through the small-speaker filter, the median warning still rose 2.3 dB. In a separate Balanced campaign recording, the Keeper's last tick rose 16.9 dB through that filter, using 150 ms windows.

### Repeated rail contact

Run `MixSmoke` separately with `--long-grind` in place of `--long-mix`. Allow 9,000 frames. The fixture fits an upgraded board, disables random balance drift and catches a downhill rail in each biome four times. It checks for a single friction layer during each grind and for the friction, coils and balance flutter to stop after each ride. With `--record-effects`, the two-minute test saves four takes, `smoke-sound-rail-lap-0.wav` through `smoke-sound-rail-lap-3.wav`. Require `REPEATED GRINDS PASSED`.

The four recorded laps covered steel, stone and fiber. They ranged from −25.7 to −25.4 LUFS integrated, with a highest true peak of −9.8 dBTP. The mix got quieter after all 40 grinds, by a median of 5.7 dB RMS. This compares 0.49–1.31 seconds with 2.24–2.94 seconds in each three-second cycle, including the score and weather. The median change in sustained level from the first lap to the fourth was less than 0.1 dB.

## Remaining listening tests

- Ask a new player to distinguish block, partial block and hull damage, recognize Ren and Iva by sound and jump on Iva's cue. Check real reaction time and audio latency on headphones, a television and small speakers, including mono.
- Approach a mixed pack in each direction with the score on. Listen for an offscreen rotor, the first few footfalls and the transition into a warning. Repeat on a long rail, at a border and with reflections at zero.
- Repeat a grind for several minutes in Practice. Skip each shot, stagger a drone mid-charge, pause mid-attack and respawn during a guardian fight. Listen for fatigue, clicks, lingering loops and warnings that no longer match a threat.
- Compare the effects with music muted, the live score, [Furnace Teeth](music/02b.mp3) and [Low Gravity Dub](music/04d.mp3) at matched levels. The two reference tracks remain outside the game.
