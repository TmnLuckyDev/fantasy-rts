# AI-162 land maps (Game Coder, 2026-12-11)

Status: landed in Simulation, registry and verifier; no Runtime or Presentation change.

- Export: `node unity/scripts/export-map.mjs <mapId> [out]` (ashford-expanded, pinewatch-vale, ironbreak-pass, twinmere-basin) writes the Phaser fixed-start map (`mapForSettings` with default settings, no seed: bases and mirrored deposits placed) to `Maps/Resources/AshAndIronMaps/<id>.map.txt`. With no id the old call exports Classic with identical content.
- Registry: `FirstMatchMaps.Files` and `Name`, ids in `FirstMatchSettings`, `MapName`. `Validate`, `Resolve` and `NewMatch` accept them through the same two-base start check. Unknown ids (e.g. shattered-isles) are refused and fall back to First Land. Verifier cases that used `ashford-expanded` as the unknown map now use `shattered-isles`.
- Sizes and names: Ashford Crossing Expanded 176x80, Pinewatch Vale 112x64, Ironbreak Pass 144x72, Twinmere Basin 160x88. Bases are mirrored; the passes (Ironbreak road) and crossings (Twinmere bridge) are in the tiles.
- Computer: `BuildSites` and `Deposit` are map-generic; each map gives sites for all three offsets and the computer built 4-5 structures by tick 1800 on every map.
- Keys: `land_maps_load_start`, `land_maps_routes` (20 A* routes, 5 per map). 394 keys, 305 non-marker pinned lines identical to the AI-135 log (`run3.log`).
- Not done (card text beyond the brief): fixed versus seeded random starts (Validate still refuses `randomStarts`), minimap, and the menu selector.
- Runtime hook for the selector: cycle `FirstMatchMaps.Selectable` (First Land first, then the five land maps) instead of the 2-option toggle; show `FirstMatchSettings.MapName(id)`; set `settings.map = id` and start with `SkirmishDefaults()` fields for any id other than `first-land`.
- Log: `.tmp/ai162-unity-20261211/unity/Logs/run2.log`.
