# Rust Grind Galaxy sound effects and dialogue

> **Playable sound pass for the 3D campaign.** The [soundtrack plan](MUSIC_PLAN.md) covers music. All speech is captioned, with short electronic phrases for the characters. [Listen to the game mix](audio/SoundCheck.mp3): Ren, Iva and the crew, the opening, a starter ride and the Scrap Keeper.

| Time | Listen for |
| --- | --- |
| 0:00 | Ren’s clipped reply, Iva’s rising voice, then a crew radio. |
| 0:03 | The ore rail, the convoy raid and a failing drive. Listen for the two pairs of knocks at 0:28. |
| 0:30 | A probe and launch, charged jump, Kickflip with Ice Lance and rail contact. Compare the shield block at 0:35 with the hull hit and low double pulse at 0:37. |
| 0:39 | The signal and Iva’s warning. At 0:45 the Keeper ticks three times. Listen for the jump just before the press lands. |

## What should the game sound like?

Start with a length of steel rail. Drag a bolt along it for the grind, snap a clamp shut for the board catch, then tap the steel with a wrench for Iva's signal. The first time Ren hears those taps through the hull, the player should recognize the material from the opening ride.

Let the machinery sound old enough to need repairs. Give the board a smooth electric drive underneath the loose fittings. Save the clearest electronic sounds for things the player needs to understand: a shield catching a shot, a weapon about to fire, a familiar voice on the radio.

**In the current build:** [GameAudio](../scripts/game/GameAudio.cs) plays 83 short WAVs and 31 Vorbis tracks. [Riding and warnings](../scripts/game/GameAudio.Ride.cs) use 28 loops. The other three tracks are stereo opening scenes. The [story player](../scripts/game/GameAudio.Story.cs) adds speech and knocks separately. The [score](../scripts/game/GameAudio.Score.cs) still follows speed, tricks and danger.

Under **Settings → Sound and accessibility**, **Hear Ren** previews Ren, Iva and crew in turn. **Dialogue chirps** defaults on. Disable it and choose **Apply** to keep text, steel knocks, opening machinery and warnings without speech. **UI** controls the radio, knocks, menus and station actions. **SFX** controls riding, combat, pickups and opening machinery. **Ambience** controls ventilation, environmental sound and weather. The **Music** slider controls the three score layers.

## Talking and cutscenes

Each [caption or transmission](../scripts/game/CampaignStory.cs) appears in full. A speaker gets a phrase of two to four electronic syllables, usually under a second. Iva's “I'm alive” gets an upward scoop, a breath of silence and a softer chirp. Her joke about the oven gets a long, dry falling note. The rest of the reading time stays quiet.

| Speaker | Sound |
| --- | --- |
| Ren | Warm, slightly rough buzz. Quick pickup, clipped falling finish. |
| Iva | Same underlying tone as Ren with a smooth upward bend and a longer, rounded release. The radio noise clears when the sisters reunite. |
| Tug and dock crews | Short, uneven bursts through a narrow radio filter, with a little static as the channel opens. |
| Fleet channel and records | Evenly spaced pulses for fleet traffic. A paper feed and a single stop for a yard receipt. |
| The Hollow | On arrival in the decoy fleet, Ren's voice comes back twice with the same piece missing. |

The opening, new sector arrivals, guardian approaches and milestone results play once. Advancing or skipping cuts the phrase. Browsing the Bridge log stays quiet. A guardian approach starts with the knock signal and omits the radio response if a warning is already active.

### The four opening shots

1. **Ore rail:** Hear the clamp bite and the grind settle under Ren's first phrase. A tug engine passes in the distance.
2. **Raid:** The seal gets a reassuring confirmation sound. The same sound spreads through the convoy as the carrier arrives. Then the hull buckles.
3. **Stripped ship:** The drive winds down unevenly. A loose cable brushes the hull. Leave the last beat empty.
4. **Signal:** Just steel: *tap tap … tap tap*. The sound and [visible trace](../scripts/ui/OpeningSequence.cs) share `GameAudio.KnockIntervals`. The score returns on the ship.

Reserve that rhythm for “wait for me.” Keep the finale's three taps for “open the line,” then let distant dock latches release in succession. Avoid either knock pattern in ordinary menu and reward sounds.

## Riding and combat

The first listening test is a single jump. Close your eyes and listen for when the board leaves the deck, when Ren catches it and how well the landing went.

| Moment | What to hear |
| --- | --- |
| Coast, charge, ollie | Speed brings up air past the helmet. The motor rises with charge, clicks once at full charge and vents on release. The motor drops 6 dB in the air. |
| Flip, grab, grind | A rotating swish and boot catch for flips, glove slap and release for grabs. A grind has a bite, continuous friction and a release. The 72 techniques share these gestures, timed to the actual move. |
| [Rail contact](ENVIRONMENT_INVENTORY.md#grind-surfaces) | Steel rasp, chain chatter, rope or vine rub and stone grit follow the visible surface through connected spans. Poor balance makes the contact stutter. A worn line creaks at 61% strain before it snaps. |
| Touchdown and recovery | A harder impact makes the suspension thump louder and lower. A crisp latch marks perfect landings. On a bail, hear the board skitter away, armor slide and the drive catch again on remount. |
| Tricks with sockets | A starter Kickflip ends in the sharp ice fracture of Ice Lance. Nose Grab fires Chain Lightning as the reach begins. Hardlight Shield powers up when the board bites into the rail. |
| Hits and protection | Full block: hollow, elastic ring. Hull damage: short crunch near the helmet. Partial block: ring with a smaller crunch. Enemy armor dents farther away. Reserve a loose shower of parts for a kill. |
| Low hull and destruction | Crossing 25% hull triggers a descending double pulse just after the impact. Upper harmonics help it carry on small speakers. On destruction the motor cuts out. Cargo rattles away on respawn only if something was lost. |
| Ultimate | One brief ready cue. Overclock adds a motor surge, a low sustained layer and a spin-down when it ends. |

Attacks combine a gesture, an elemental sound and a result. **Cinder** ignites gas, **Solar** arcs, **Umbra** pulls inward, **Azure** cracks ice, **Verdant** fizzes and **Lumen** rings like glass. A missed cast gets no impact. Prism Beam and Flamethrower sustain a single loop between damage pulses. Rapid hits share a cooldown so hitting a crowd keeps the volume under control.

### Warnings players can learn

The 86 enemy species share cues by attack type. Listen for a spring winding tight before a pounce, a descending rush before a dive, and a dragging tread on heavy machines. Larger bodies pitch the windup lower. A Bomb Bot's fuse accelerates as it approaches detonation.

Two [approach messages](../scripts/game/CampaignStory.cs) give audible instructions: “Jump on the last tick” and “Hear that whistle?” Each [marked strike](CAMPAIGN_LOOP.md#sectors-and-progression) keeps its sound when the Crown borrows it.

| Guardian | Warning and response |
| --- | --- |
| Scrap Keeper | Three rising steel ticks at 0%, 31% and 63% of the windup. Start charging on the first, release on the last. At normal speed that leaves 350 ms to clear the deck. The board's usual full-charge click stays out of the way. |
| Glass Fang | A high, airy whistle cuts overhead. Stay low. |
| Spore Engine | Two fibrous creaks squeeze toward one another. Hold the gap. |
| Sun Eater | A transformer strains upward. Leave the marked column. |
| The Hollow | Two detuned motors beat against each other. Follow the safe lane shown on the HUD. |

The [attack's actual progress](../scripts/enemies/CombatDroneEnemy.cs) drives the warning, including slows and cancellations. Marked strikes have priority. Other enemies compete by distance for a single warning, with a slight preference for the current attacker. A drone charges through the muzzle marks. Firing comes from fresh projectiles. All visual cues remain available with audio muted.

## Ship, routes and rewards

| Where | What to hear |
| --- | --- |
| Ship and menus | Low ventilation connects the deck. A Bridge scan sweeps back with a reply, the Foundry vents heat and Augments seats a part with a spring click. Ship transactions sound their confirmation after a successful save. |
| [Ten biomes](ENVIRONMENT_INVENTORY.md#biome-packs) | At borders the backgrounds crossfade: conveyors in Industrial, hull flex in Station, insects in Jungle, grass in Hills, blowing grit in Desert, gusts in Mountain, bubbles Underwater, drips in Caves, loose masonry in Ruins and passing traffic in City. Wind and rain follow the weather. |
| Route and mission | Gold pads fire upward; green pads surge forward. Checkpoints play a short rising sweep. Lockdown clamps shut and vents on release. The Escape shockwave grows as it closes in. Races have a three-count and a distinct start tone. The ghost stays silent. |
| Cargo and extraction | Scrap rattles into a bin; minerals ring briefly. A magnet haul groups pickups into a short flurry. A locked gate strains against its bolts. At extraction the bolts slide free and the cargo bay seals. |

## Sources and rebuilding

The [runtime library](../assets/audio/) is ready to play. [BuildSounds.py](../tools/BuildSounds.py) renders the effects offline at 44.1 kHz. It trims, filters, retimes and layers metal, glass, fabric, latches, footsteps, coins and other foley with synthetic resonances, noise, motors, room reflections and radio syllables. The recordings come from Kenney's [Impact Sounds 1.0](https://kenney.nl/assets/impact-sounds) and [RPG Audio](https://kenney.nl/assets/rpg-audio). Both packs include a [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) dedication. The renderer names every source clip. No recordings of actors are used.

1. Download the original ZIPs. Put them in `assets/audio/_staging/` as `impact-sounds.zip` and `rpg-audio.zip`, alongside an empty `.gdignore`. Keep the ZIPs there, outside version control and exports.
2. For an offline rebuild, install Python 3.12 with NumPy, SciPy and SoundFile, and put FFmpeg with `libvorbis` on `PATH`. The first pass used NumPy 2.5.5, SciPy 1.18.1, SoundFile 0.14.0 and FFmpeg 8.0.1. Run `python tools/BuildSounds.py` from the project root. This replaces the rendered files. Run `dotnet build` and `godot --headless --import` before testing.
3. Short cues use mono 16-bit PCM sources. Longer layers use Vorbis. The renderer overlaps the loop ends, moves the cut to a quiet crossing and tapers the codec boundary. Godot enables looping at runtime. Landings, swishes, armor hits, breaks, scrap and minerals rotate through three takes each. Rapid repeats share a cooldown. Nearby threats pan modestly left or right through SFX. Damage and marked strikes lower competing layers; a master limiter caps peaks at −1.2 dBFS.

Run `python tools/BuildSounds.py --check` to check the decoded files without the ZIPs. This checks sample rates, signal levels, one-shot endpoints, shot lengths and loop seams. The same checks run after a rebuild.

## Recording the game mix

Run [AudioSmoke.gd](../tools/AudioSmoke.gd) in a window with Godot 4.6 .NET. Use disposable settings and saves. Run smoke tests one at a time.

```sh
godot --path . --windowed --max-fps 60 --script res://tools/AudioSmoke.gd -- --mission-smoke --campaign --540p --survey-seed=731 --record-effects
```

This test records the master bus after the limiter to `user://smoke-sound-{radio,opening,ride,keeper}.wav`. It checks the clips, preview and setting, opening, launch, charged jump, Ice Lance, shield, rail contact, inventory suspension, hull damage, extraction and Keeper timing. The ride uses a dummy target and scripted placement on a real rail. The guardian fixture skips earlier contracts, uses damage immunity and checks that the starter ollie clears the marked height. Require `AUDIO SMOKE PASSED` with no errors.

The fixture allows 200 ms for output and reaction after both the first and last ticks. For a faster check, replace `--max-fps 60` with `--fixed-fps 60` and omit `--record-effects`. `--audio-driver Dummy` silences local output while the mixer still runs. The preview joins the four recordings at their original levels, with short fades and gaps between takes. It measures −23.7 LUFS integrated and −4.5 dBTP.

To update the MP3, run `python tools/BuildSounds.py --preview "<recordings directory>"` with the folder printed by `AudioSmoke`. This overwrites `docs/audio/SoundCheck.mp3` and reports the start of each section. Check timing and levels again after replacing it.

## Remaining listening tests

- Ask a new player to distinguish block, partial block and hull damage, recognize the sisters by sound and jump on Iva's cue. Check real reaction time and audio latency on headphones, small speakers and mono.
- Repeat a grind for several minutes in Practice. Skip each shot, stagger a drone mid-charge, pause mid-attack and respawn during a guardian fight. Listen for fatigue, clicks, lingering loops and warnings that no longer match a threat.
- Compare the effects with music muted, the live score, [Furnace Teeth](music/02b.mp3) and [Low Gravity Dub](music/04d.mp3) at matched levels. The two reference tracks remain outside the game.
