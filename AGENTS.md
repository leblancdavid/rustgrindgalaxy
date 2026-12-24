# Rust Grind Galaxy development

## Active game

Develop only the **3D side-scroller on `main`**. Start with [README.md](README.md) and the [playtest guide](docs/GAMEPLAY_REVIEW.md). Use the former 2D game, sprite pipeline and `MovementTest` / `ProcGenTest` sandboxes solely as references. Do not build parallel 2D features, restore their startup paths or require sprite equivalents for new 3D art.

Use Godot 4.6 .NET, C# and Forward Plus. Launch the project through `scenes/ui/GameMenu.tscn`. Verify changes in the ship or a live mission. Preserve existing assets and avoid editing generated Godot caches.

## Runtime boundaries

- `GameState` is the autoload. `GameMenu` selects a slot, `MissionTerminal` hosts `ShipDeck`, `World` runs the mission and `MissionResults` returns to the ship. Keep save validation, campaign settlement and workshop transactions in the corresponding `GameState` partials.
- The 3D game still uses `CharacterBody2D`, `Node2D`, `FloorSegment` and hidden visual transforms for simulation and posing. Keep those dependencies intact. Verify scene and script consumers before moving or deleting anything. For code-created areas with unreliable overlap callbacks, use direct physics shape queries.
- `MissionView3D` converts `(x, y)` pixels to `(x, -y, z)` and follows the rider with a tilted orthographic camera. Preserve board pivots and use `RiderModel` and `PlaceholderModels` for shared ship and mission visuals. `CombatFeedback` projects effects onto the HUD. Test alignment through flips, camera movement and slopes.
- `MissionRoute` plans the ride. `TileLevelGenerator`, `LevelTile`, `GrindRail` and `PassageTile` own gameplay geometry. Build visible surfaces from the same heights, gaps, rail joints and moving anchors. Use `RailChainGeometry` for offset rails; configure spans before adding them to the tree. Keep decorative meshes collision-free. See the [3D environment guide](docs/ENVIRONMENT_INVENTORY.md).
- Use the player partials for movement, recovery, tricks and socket dispatch. Keep catalog IDs stable for saved gear. Distinguish campaign rules from the full-kit test fixture.

## Editing and verification

Search first. Keep changes small, use PascalCase for C# types and files, and follow existing scene/script pairs and partial classes. Prefer exported tuning values to new frameworks. Keep reusable scripts in `tools/` and asset scratch work in ignored `_staging/` folders.

Build with `dotnet build`. Run relevant [smoke tests](docs/GAMEPLAY_REVIEW.md#verification-and-remaining-playtests) sequentially with `--mission-smoke`. Confirm visual changes in a windowed 3D run. Update the matching live guides alongside behavior changes; label proposals and test-only behavior explicitly. Keep [archived 2D notes](docs/LEGACY_2D_NOTES.md) historical.
