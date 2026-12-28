# Rust Grind Galaxy

**Develop the 3D side-scroller on `main`.** The playable game uses 3D models, lighting and cameras for the ship and missions. The rider and enemies move on a plane. Godot's 2D physics, pose transforms and screen-space UI remain part of this build. The previous 2D presentation and its sandboxes are reference only.

![Rider and ship in the 3D build](docs/art/RidePreview.jpg)

[Armor and board before and after](docs/art/ArmorComparison.jpg) · [Scenery and ship before and after](docs/art/WorldComparison.jpg) · [Models from six angles](docs/art/ModelTurntable.jpg) · [Watch Ren and enemies turn at quarter speed](docs/art/Turning.webp) · [Compare turn poses](docs/art/Turning.jpg)

[Opening](docs/art/Opening.jpg) · [Overdrive menus and HUD](docs/art/Overdrive.jpg) · [Destinations](docs/art/Destinations.jpg) · [Ten biomes](docs/art/EnvironmentGallery.jpg) · [Plants and rocks](docs/art/Groves.jpg) · [Terrain and bridges](docs/art/Terrain.jpg) · [Piers](docs/art/Piers.jpg) · [Passages](docs/art/Passages.jpg) · [Trick effects](docs/art/TrickEffects.jpg) · [Guardians](docs/art/GuardianGallery.jpg)

[Parallax](docs/art/Parallax.jpg) · [Buildings and machinery](docs/art/Structures.jpg) · [Moving landmarks](docs/art/LandmarkMotion.jpg) · [Grind surfaces](docs/art/GrindSurfaces.jpg) · [Grind routes](docs/art/GrindLines.jpg) · [Enemy silhouettes](docs/art/MobGallery.jpg) · [Robot paint tests](docs/art/RobotPaint.jpg)

[Rider poses](docs/art/RidingEffects.jpg) · [Watch four tricks at half speed](docs/art/TrickPlayback.webp) · [Pose sequences](docs/art/TrickMotion.jpg) · [Practice library](docs/art/PracticeLibrary.jpg) · [Enemy movement](docs/art/MobMotion.jpg) · [Salvage and pads](docs/art/Salvage.jpg) · [Wildlife and vehicles](docs/art/Traffic.jpg)

[24 flips](docs/art/FlipLibrary.jpg) · [24 grabs](docs/art/GrabLibrary.jpg) · [24 grinds and slides](docs/art/GrindLibrary.jpg) · [Offense](docs/art/OffenseEffects.jpg) · [Defense](docs/art/DefenseEffects.jpg) · [Movement](docs/art/MovementEffects.jpg) · [Utility](docs/art/UtilityEffects.jpg) · [Elemental hits](docs/art/ElementalHits.jpg) · [Watch impacts and smoke](docs/art/ImpactPlayback.webp)

[Watch a landing, cooling armor, Flamethrower and grind sparks](docs/art/LightingPlayback.webp) · [Lighting and shadow comparisons](docs/art/LightAndShadow.jpg) · [Scorched armor as it cools](docs/art/BattleWear.jpg) · [Wet deck reflections](docs/art/CombatLighting.jpg)

[Board travel, knockdown, pounce and dive](docs/art/MovementPlayback.webp) · [Shield blocks, reflection and partial hits](docs/art/DefensePlayback.webp) · [Burst warnings](docs/art/BurstPlayback.webp) · [Checkpoint beam, shock trap and extraction gate](docs/art/SignalPlayback.webp)

## Run the game

Use Godot 4.6 .NET with Forward Plus and the .NET SDK. From this directory:

```sh
dotnet build
godot --headless --path . --import
godot --path .
```

Run the import step on a fresh checkout or when assets change. Alternatively, open `project.godot` in the .NET editor and press **F5**. The project starts at `scenes/ui/GameMenu.tscn`. Choose **New game**, pick a slot, ride to the **Bridge** and press **E** or **D-pad down**. Launch your free first probe. Basic gives the easiest start.

**Menu controls:** Move the amber highlight with the D-pad, left stick or arrow keys. **A / Enter** selects and **B / Esc** goes back. Switch tabs with **LB/RB** or **Q/E** and switch sides with **LT / Tab**. On fields with arrows, press **Left/Right** to change the value in place. The shortcut strip shows when the shoulder buttons turn inventory pages or switch comparison tabs.

Move left or right to preview one of the four **Unknown** areas. Press **Enter** or **A** on the amber card to [land and discover its mission](docs/art/MissionDiscovery.jpg). With a mouse, click a card and then the launch button. Your first landing teaches Extraction. Other landings can uncover a chase, a trick challenge, a vault or another [objective](docs/GAMEPLAY_REVIEW.md#mission-discovery). The Bridge remembers each one, even after a failed ride. Revisits are free. Further probes cost **3 / 6 / 9 scrap** for Basic, Survey and Deep. Clear 20 different areas in a sector to locate its guardian signal.

Short on scrap? **Bridge → Discovery** points you to a free landing, even in an earlier sector. After extraction, sort your inventory by [Power gain](docs/art/PowerGain.jpg) to compare spares. Try the **Ranged** filter for flying enemies. Check when the attack fires and how far it reaches before choosing a trick.

From the first extraction results, press **I** or **View** to open Inventory. Select **Nose grab**, then select an open trick slot with **A**, **Enter** or a click. Only compatible slots stay active. Tap the assigned button in the air to fire Chain Lightning. The **Hold attacks** filter finds grabs that attack while you hold the board. [Try both inputs in Practice](docs/art/PracticeTricks.jpg) to see which attacks fired and how much damage they dealt.

**LT / Tab** jumps between the bag and the rider. To unequip, select a worn item and place it on a **+** in the bag. To scrap a spare aboard ship, press **Y / Delete** or right-click it. Review the payout and any parts that will be destroyed. **X / F** confirms and **B / Esc** cancels.

The next three extractions award a **Visor**, **Hull** and **Board** in order. [Preview the mineral colors](docs/art/RiderGear.jpg) in **Inventory → Rider gear**. Each piece adds passive bonuses. Removing it restores the black visor, gray armor or white board and hover beam for that slot.

You can also open **Inventory** mid-ride. Look for the colored mineral icon and numbered quality bolt beside each drop’s name. New cargo has a mint underline in the bag. Equip a trick or piece of rider gear immediately with **F**, **X** or drag-and-drop. Extract to keep your finds and changes. Install loose submodules at Augments aboard ship.

Play as Ren, a rail courier whose seal let raiders board the mining fleet. Follow a signal from Ren’s missing sister Iva through six sectors. **Bridge → Log** keeps the transmissions you’ve uncovered.

To try all 72 riding techniques, choose **Inventory → Practice** aboard ship. Press **I → Trick library**, pick a flip, grab or grind and equip it. These copies have empty sockets and disappear when you leave Practice. Switch to **My gear** to test your own abilities against stationary and moving targets.

Open **Inventory → Race** aboard ship to take turns racing a friend’s ghost. **Manage** stores five loadouts and protects favorite items. See the [playtest guide](docs/GAMEPLAY_REVIEW.md) for controls and accessibility options.

[Weapons and ship machinery, before and after](docs/audio/DeckCheck.mp3) · [Compare the five presets](docs/audio/PresetCheck.mp3) · [Patrols, five biomes and cover](docs/audio/SpaceCheck.mp3) · [Mountain encounter, surfaces and guardians](docs/audio/FieldCheck.mp3) · [Opening and first ride](docs/audio/SoundCheck.mp3) · [Starter ride comparison](docs/audio/MixComparison.mp3).

In **Settings → Sound and accessibility**, choose a [listening preset](docs/SFX_PLAN.md#listening-presets): **Balanced**, **Immersive**, **Headphones**, **Night mode** or **Combat focus**. Changing presets preserves your six volume sliders, including **Motor & grind** and **Reverb & echo**. **Hear Ren** cycles through the radio voices. Turning off **Dialogue chirps** keeps the captions, steel knocks and combat warnings.

## Verify the game

Run `pwsh -File tools/RunTests.ps1` with PowerShell 7 for the build, rider logic tests, sequential Godot checks and seeded balance simulation. Use `-Godot "path/to/godot"` to select a Godot 4.6 .NET executable. See [verification](docs/GAMEPLAY_REVIEW.md#verification-and-remaining-playtests) for individual runs.

For a debug mission with an F3 overlay, run `godot --path . -- --ride-debug`. See [ride diagnostics](docs/GAMEPLAY_REVIEW.md#ride-diagnostics) for optional local logging, seed replay and performance benchmarks.

## Package for Windows x64

On Windows, install the matching **Godot 4.6.3 .NET** export templates and use PowerShell 7. Choose a new output directory outside the project:

```powershell
.\tools\ExportWindows.ps1 -Godot 'C:\Godot\Godot_v4.6.3-stable_mono_win64_console.exe' -Destination '..\RustGrindGalaxy-Windows'
```

Use `-Templates 'C:\path\to\4.6.3.stable.mono'` for a custom template directory containing `version.txt` and the Windows x64 executables. The script imports a temporary copy, exports a release and [tests the packaged campaign](docs/GAMEPLAY_REVIEW.md#windows-release-check). Distribute the whole verified directory together, including the `.pck`, .NET data directory and license notices. Start `RustGrindGalaxy.exe` to play.

## Current documentation

| Guide | What it covers |
| --- | --- |
| [Vision](docs/GAME_VISION.md) · [Development priorities](docs/FEATURE_ROADMAP.md) | Product scope, implementation status and open playtests |
| [Gameplay and verification](docs/GAMEPLAY_REVIEW.md) | Controls, saves, objectives, encounters, recovery and smoke tests |
| [Campaign and ship](docs/CAMPAIGN_LOOP.md#current-build) | Stations, discoveries, cargo, six sectors, guardians and prestige |
| [Tricks and equipment](docs/TRICK_SUBMODULES.md) | Loadout, sockets, combat, workshop and effect catalogs |
| [Rider gear](docs/RIDER_GEAR.md) | Visor, Hull and Board colors, drop rates, levels and the shared passive catalog |
| [Combo synergies and the mineral wheel](docs/COMBO_SYNERGIES.md) | Trick synergies, rider Attunement, matching sockets, plasma recipes and Chromatic progression |
| [3D environment](docs/ENVIRONMENT_INVENTORY.md) | Rider, terrain, biome art, weather, lighting, grind lines and passages |
| [Balance simulations](docs/SIMULATION.md) | Offensive abilities by [encounter](docs/OFFENSE_BALANCE.md), [positioning](docs/OFFENSE_POSITIONING.md) and [jump timing](docs/OFFENSE_EXECUTION.md), Power benchmarks and campaign forecasts |
| [Soundtrack](docs/MUSIC_PLAN.md) · [Sound effects and dialogue](docs/SFX_PLAN.md) | Adaptive score, effects, radio voices, recording sources and listening tests |
| [Contributor guide](AGENTS.md) | Runtime ownership, editing conventions and checks |

## Reference material

The [game plan](docs/GAME_PLAN.md), [original slice](docs/VERTICAL_SLICE.md), [discovery](docs/LEVEL_DISCOVERY_PLAN.md), [ship](docs/SHIP_SYSTEM.md), [progression](docs/PROGRESSION_SYSTEM.md) and [module design](docs/MODULE_SYSTEM.md) preserve proposals. Check the guides above before treating any proposal as implemented. The [property pools](docs/MODULE_PROPERTY_POOLS.md) also describe effects still used by Ollie and older gear.

For historical context only: [2D implementation notes](docs/LEGACY_2D_NOTES.md), [tile design](docs/TILE_DESIGN.md), [level references](docs/LEVEL_DESIGN_REFERENCES.md), [props](docs/PROP_CATALOG.md), [palettes](docs/COLOR_PALETTE_SYSTEM.md), [glow](docs/GLOW_SYSTEM.md), [sprite style](docs/art/ART_STYLE.md), [PixelLab guide](docs/art/PIXELLAB_MCP_GUIDE.md) and [prompts](docs/art/PIXELLAB_PROMPT_RULES.md).
