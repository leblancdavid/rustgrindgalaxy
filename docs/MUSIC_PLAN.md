# Rust Grind Galaxy soundtrack

> **3D campaign production notes.** The game supports a local mission playlist and an adaptive score. Reference clips and proposed arrangements follow the playback notes. See the [mission and event guide](GAMEPLAY_REVIEW.md#route-events) for gameplay context.

## Music mix

[Grind Radio and the adaptive score](../scripts/game/GameAudio.Score.cs) share the **Music** bus, including the quiet score aboard ship. To suggest a radio playing a few steps away, the mixer narrows the direct sound to 42% stereo width, softens the bass with a 180 Hz shelf and rolls off the treble with a 3.4 kHz low-pass filter. A short stereo reverb fills the gaps between notes. The original recordings stay intact.

**Music** controls the whole signal. **Reverb & echo** adjusts the reflection along with the environmental effects. On Balanced at the default 70%, the reverb uses 94% dry and 17.5% wet. At zero the music keeps its speaker tone. Pausing silences the tail; opening Inventory during a ride keeps the music playing. The music never goes through the biome echoes or the SFX volume control.

## Grind Radio

With the library installed, rides default to **Grind Radio**. The full local playlist runs **5:16:52**: 25 Side Roads instrumentals (56:42) plus 80 Night Service tracks (4:20:10). The player shuffles without repeats, loads the next song in the background and lets the current ending play out. Songs keep their recorded pitch and tempo, including during combat. Practice and solo runs share the playlist. The ship uses its own quiet synth mix. The opening, title and results keep their existing sound cues.

**Night Service** adds 22 skate and pop punk tracks, 18 heavy rock and metal tracks, 16 ska and ska punk tracks, 12 reggae and dub tracks and 12 G-funk tracks. The opening tempos range from 71 to 211 BPM. Listen for the accelerating drum fill on **Loose Bearings**, the drop to electric piano and rim clicks in **Night Shift** and the drone and toms in **Cold Start**. Ten separate story cues are available for local audition only. They stay out of the ride shuffle.

Night Service varies the drum layers, guitar amps, lead effects and room sound for each song. Mix 3 gives each song a separate bass performance. Compare four skate punk tracks: **Wrong Way Freight** uses fingerstyle electric, **Last One In** uses round flatwounds, **Night Crew** alternates thumb and popped notes, and **Sparks on Glass** uses fretless slides. Only **Conveyor Teeth**, **Gravel Choir**, **Boxcar Derby**, **Rust Never Sleeps** and **Thermal Runaway** use bass overdrive. The game still applies the same speaker treatment to the playlist and the adaptive score.

Pause a campaign ride with **Esc / Start** to see the current title. Press **F / X** or click **Next track** to change the selection. Resume to hear it. The song position and shuffle order carry across launches in the same game session. To switch modes, choose **Settings → Sound and accessibility → Mission music → Adaptive score** and **Apply**. The mode is saved with the sound settings. If the library is absent the game uses the adaptive score and hides the selector.

The [player](../scripts/game/GameAudio.Radio.cs) sends one stereo recording at a time to **Music** at −4.5 dB before the volume slider and preset. During mission dialogue the voice gains 3 dB. The song dips by 2 dB immediately, then eases toward a 5 dB drop with a 22 ms attack and 160 ms release. The first press warning immediately lowers the music by 12 dB, easing toward a 7 dB drop over the next two ticks. The tick levels stay the same.

During a flyby the song dips by 1 dB unless a stronger combat cue already lowers it. Direct airborne patrols go through **RadioPatrol** to **SFX** with +6 dB and 1.5× stereo width. Ground sources and reflections keep their original routing.

### Local install and verification

The recordings are for local playtesting. The [installer](../tools/music/InstallRadio.py) verifies both Side Roads inventories and the source hashes. It uses Mix 15 for **Hot Bearing**, **Signal Hill**, **Exact Change** and **Fare Evasion**, the approved **Wire** master for **Redline Relay** and Mix 14 for the other 20 tracks.

For Night Service, the installer chooses the newest available `Installation.json` in `docs/music/`: `PressureLockBassMix` (Mix 3), `PressureLockNightMix` (Mix 2), then `PressureLockLongplay` (Mix 1). It verifies the selected inventory and all 80 masters. Use `--longplay-only` to change only Night Service. Add `--second-mix` or `--first-mix` to restore an earlier edition. The filenames and song lengths match across mixes, so the shuffle contains each title once. Run the Godot import after changing editions.

Open `docs/music/PressureLockBassMix/index.html` in the local listening edition. Choose **Compare bass** for a one-minute sampler or filter the songs by style and bass sound. Press **A** for Mix 2, **B** for Mix 3, or **S** to isolate the bass at the current song position. Missions play the full mixes.

With the local libraries under `docs/music/`, Python 3.12 and FFmpeg with `libvorbis`, run from the project root:

```sh
python tools/music/InstallRadio.py
dotnet build
godot --headless --path . --import
godot --windowed --max-fps 60 --script res://tools/RadioSmoke.gd -- --mission-smoke --campaign --540p --survey-seed=731
```

The 48 kHz Vorbis copies live in `assets/music/GrindRadio/`. Git and [the Windows packaging script](../tools/ExportWindows.ps1) exclude that directory. Keep the recordings out of manual exports until distribution rights and attribution are cleared. The project builds and plays without the local libraries.

Require `RADIO SMOKE PASSED`. Append `--longplay` to the Godot test command to require the full 105-song library. The test checks the music effects across pause, mode changes and a second launch, plus muting, Combat focus, slow motion and all three skip controls. It seeks near song endings to check automatic progression, crosses the shuffle boundary and tries two skips before resuming. In a clean copy without the recordings, append `--no-radio` to the last command and require `FALLBACK SMOKE PASSED`. Run tests sequentially. Use the [recording tests](SFX_PLAN.md#recording-the-game-mix) for the actual mix.

## Adaptive score

During a trick chain the synchronized lead rises by 2 dB per completed air trick, up to four steps. A perfect landing adds a step within that limit. Passing 300 pixels in a grind also brings up the lead. Listen for the melody to recede after the phrase ends while the beat continues.

With **Adaptive score**, the [momentum meter](GAMEPLAY_REVIEW.md#manuals-momentum-and-wall-rides) raises the cruising drums continuously by up to 4 dB. Each quarter of the meter sustains another lead step. A manual keeps the phrase going between jumps. Danger and boss mixes still control percussion during encounters.

See [sound effects and dialogue](SFX_PLAN.md) for the board, combat, 22 biomes, radio voices, opening and finale. `GameAudio` plays an offline library of recorded foley and synthesized sounds. UI carries the electronic speech, steel knocks and menu sounds. SFX carries the board, patrols, impacts, weapons, warnings and opening soundscapes. Ambience carries the ship, regions and weather. Attack warnings, hull damage, critical hits, armor cracks, explosions and Ultimate activations briefly lower the score and competing sounds.

The original score layers a 16-bar synth sequence, an answering lead and a four-bar percussion loop. Each sector changes the key, melodic offset and tempo (104–124 BPM). The ship lowers the melody and fades the other layers down. During a ride, speed brings up the drums. A moving grind or clean trick landing brings in the lead; longer combos and perfect landings keep it in the mix longer. Lockdown and the last 20 seconds of timed rides accelerate the music by 6%. Sentinel and guardian encounters take priority at +12.5%. The faster tempo persists through a respawn at the arena entrance or a brief retreat across the attack boundary. All three layers change speed together.

Under **Sound and accessibility**, adjust Music, SFX, Ambience, UI, Motor & grind and Reverb & echo. The [listening presets](SFX_PLAN.md#listening-presets) preserve these settings. [Compare the five mixes](audio/PresetCheck.mp3) with the score playing. Combat focus lowers the score by 3 dB. Night mode compresses the combined mix. Headless tests skip playback. Check transitions, the guardian approach signal and rapid hits on speakers and headphones.

## Approved templates

Play the 30-second clips below to hear the target sound. Each JSON contains the original Eleven Music prompt, settings and source song ID. BPM values are prompt targets. These references live outside Godot's import pipeline; the local `_staging` folder is optional.

| Listen | Prompt | BPM | What to keep |
| --- | --- | ---: | --- |
| [01B · Railburn](music/01b.mp3) | [Skate punk](music/01b.json) | 196 | Racing pick bass, thick palm-muted guitars, an alien synth trading two-bar hooks with the band. |
| [02B · Furnace Teeth](music/02b.mp3) | [Heavy rock](music/02b.json) | 156 | Drop-tuned syncopation, pounding live drums and a raspy synth that cuts through the riff. |
| [03B · Offbeat Orbit](music/03b.mp3) | [Ska punk](music/03b.json) | 168 | Walking bass and clipped upstrokes. Gritty minor-key synth stabs take the horn section's role. |
| [04D · Low Gravity Dub](music/04d.mp3) | [Reggae backing](music/04.json) | 84 | Dry guitar strums lead the rhythm. Sparse synth replies sit behind them, with room for the echoes. |
| [05B · Chrome Coast](music/05b.mp3) | [G-funk](music/05b.json) | 92 | Elastic bass hook, late clap, swung hats, Rhodes and muted wah. Use a thick sliding midrange lead; avoid whistling. |
| [06 · Last Transmission](music/06.mp3) | [Solemn score](music/06.json) | Free | Slowly beating drone, isolated glass notes and long pauses. |
| [07 · Hull Warning](music/07.mp3) | [Urgent score](music/07.json) | 144 | Sustained low drone, sixteenth-note pulse and distant distress call. |

**04D mix recipe:** The [source backing](music/04.mp3) precedes the synth overdub. [dub.py](music/dub.py) adds the lead and stereo echoes, attenuates them 9 dB relative to mix B and boosts the backing around 390 Hz–4.1 kHz by up to 4.5 dB on offbeats. With Python, NumPy and FFmpeg installed, run `python docs/music/dub.py` from the repo root. It writes `04d-rebuilt.mp3` in the current directory. The notes and timing fit this recording only.

## Original arrangement briefs

These are the writing prompts. The local versions take liberties with the arrangements: for example, **Cold Start** opens at 152 BPM and **Tidal Relay** keeps an 84 BPM tempo map through its double-time sections.

Use the first reference for the groove and borrow one element from the second. Write a fresh melody and bass line for each track. Keep every song instrumental: no speech, chanting, vocal samples or singing.

| Working title | References | Arrangement |
| --- | --- | --- |
| Pressure Lock | 01B + 02B | Start at 192 BPM with a descending punk riff. Cut to eight bars of half-time metal with wide gaps between chords. Let the synth finish the riff alone, then bring back the full band in double time. |
| Tidal Relay | 04D + 03B | Open with an 84 BPM one-drop groove. Keep the bass phrase intact as the drummer switches to 168 BPM ska. Alternate guitar and synth stabs, then let the last stab echo into a quiet dub outro. |
| Night Shift | 05B + 02B | Hold a 92 BPM swing. Introduce a two-note guitar answer to the bass, drop to Rhodes and rim clicks for the bridge, then double the bass riff with distorted guitar for the last chorus. |
| Loose Bearings | 03B + 01B | Start with a lean minor-key ska trio at 160 BPM. Accelerate over a four-bar drum fill to 184 BPM for the punk finale. Leave a steady eight-bar exit for the next song. |
| Cold Start | 02B + 06 | Play the metal hook immediately at 148 BPM. After the second chorus, let the amps decay into a distant drone. Rebuild from a quiet tom pulse to the loudest riff, then stop together. |

For each arrangement, identify the quietest section and the loudest return. Give them different instrumentation, playing intensity and volume. Preserve drum attacks and the quieter passages when matching overall song loudness. Keep effects and warning sounds audible during the peak. Vary the shape across later batches: try a gradual build, alternating short bursts and rests, or a song that gets quieter as it ends.

## First audition — proposed

Try one **55-second Pressure Lock** sketch. At 192 BPM in 4/4, play 16 bars of punk (0:00), eight bars of half-time metal (0:20), four bars of solo synth (0:30) and 16 bars with the full band back in double time (0:35). Check the actual transition times by ear.

Match the sketch to the live score’s loudness and ride the same section with each. Put the Keeper’s last tick under the full-band return. Check that you can time the jump, tell which side a patrol is on and follow a radio reply without changing the volume. If a cue gets lost, thin the arrangement before turning up the effects.

## Proposed production workflow for a longer score

1. **Sketch the transition first.** Check the shared quota and [music terms](https://elevenlabs.io/music-terms) for game eligibility, soundtrack streaming and downloadable releases separately. Start with a 45–60 second excerpt covering both sides of the biggest change. Adapt the reference prompt, replacing its tempo and arrangement. For [Eleven Music](https://elevenlabs.io/docs/api-reference/music/compose), send `prompt`, `model_id: "music_v2_5"`, `music_length_ms` and `force_instrumental: true` to `POST /v1/music`. The archived prompts record `music_v1`, [scheduled for removal on January 31, 2027](https://elevenlabs.io/docs/overview/capabilities/music). Keep `title` and `song_id` as local metadata. Keep credentials out of Git.
2. **Build full songs in batches of five.** Target 40 mission tracks averaging 3:15: 11 punk, 9 rock/metal, 8 ska, 6 dub and 6 G-funk. Count hybrids once by their main groove. Measure a full shuffle after trims and overlaps; exceed two hours without repeats. The template clips and loop repetitions do not count.
3. **Score story scenes separately.** Target ten cues averaging two minutes: three solemn, three escalating pairs and a homecoming. Try a shared D–A–F call over a low drone, stretching the notes for quiet scenes and adding a pulse for danger. Prepare an intro, a sustainable middle and an exit for variable reading times.
4. **Review and archive.** Save candidates under `assets/music/_staging/` with `.gdignore`. Audition on a route with gameplay sounds. Record prompts, source IDs, edits, measured tempo and key, first downbeat, transitions and loop points for keepers. Check each loop over three wraps and test early exits. Preserve source quality through editing and export approved game assets separately.
5. **Try transitions.** The current player lets each track finish. To audition overlaps, try a second player and align compatible phrases by ear: four 4/4 bars at 84 BPM match eight at 168. Try a short radio sweep between incompatible grooves. Fade the playlist under story cues and resume afterward.
