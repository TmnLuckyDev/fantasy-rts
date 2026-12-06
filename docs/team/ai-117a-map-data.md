# AI-117a: Ashford Crossing Classic map data and loader

Status: see the checkpoint at the end. Scope: new files only. The match does not read the map (that is AI-117b).

## Files

- `unity/scripts/export-map.mjs`: Node export. Imports `ashfordClassic` (`src/shared/map.ts`, id `ashford-original`, 88 x 40) and `defaultMatchSettings` (`src/shared/match-settings.ts`). Run `node --disable-warning=ExperimentalWarning unity/scripts/export-map.mjs [out]`. Deterministic (two runs are byte-identical, LF, ASCII).
- `unity/Assets/AshAndIron/Maps/ashford-classic.map.txt`: the exported file (checksum `63f5d22d`).
- `unity/Assets/AshAndIron/Simulation/FirstMatchMapData.cs`: pure loader (`FirstMatchMapData.Parse(string) -> MapParseResult{Map, Error}`), namespace `AshAndIron.Game.Rules`. Immutable; no file access, no match state.
- Fixtures in `Editor/FirstMatchFixtureVerifier.cs`: `map_parse`, `map_checksum`, `map_deposits_match_reference`, `map_start_symmetry`, `map_malformed_rejected`.

## Format (version 1, line based, `\n`)

```
ashiron-map 1
id ashford-original
name Ashford Crossing
size 88 40
legend g=grass r=road f=forest w=water k=rock b=bridge m=mine q=quarry   (informational)
row <y> <width glyphs>            one per y, 0..height-1, row-major, y=0 north
base human <x> <y>                tile cell holding the Phaser base point (floor(px/32))
base orc <x> <y>
source <gold|stone|wood> <mine|quarry|forest> perhalf=N stock=S workers=W
deposit <gold|stone> <x> <y>      every mine/quarry tile, sorted by resource then index
checksum fnv1a32 <8 hex>          FNV-1a 32 over UTF-8 of every preceding byte including the final \n
```

`stock` and `workers` of -1 mean unlimited (Phaser `null`). Values come from `defaultMatchSettings('ashford-original')`: gold and stone 3 per half, workers 5, stock unlimited; wood 412 forest tiles per half, unlimited. Deposits are the 6 mines and 6 quarries after mirroring (tile counts: grass 1746, road 516, forest 824, water 64, rock 342, bridge 16, mine 6, quarry 6).

Bridges, coasts and roads are tile types, so no separate list exists. Phaser has no decoration data in `map.ts`; none is exported. Bases: human cell (6, 11), orc (81, 28); they mirror (`hx + ox = width-1`, `hy + oy = height-1`), and the whole tile grid is point symmetric (checked by `map_start_symmetry`).

## Fail-closed rules

`Parse` returns no map and a reason for: empty text, missing final newline, wrong header or version, missing or wrong checksum, bad size (over 512), unknown directive, unknown tile glyph (reported with x,y, not guessed), wrong row length, repeated or missing row, base outside the grid or missing/repeated, bad source values, deposit outside the grid or not on its tile type.

## What AI-117b needs

1. Load at runtime: the file lives under `Assets/AshAndIron/Maps/`. Runtime cannot use `File.ReadAllText` in WebGL, so move or copy it under `Resources/` (or a `TextAsset` field) and feed the text to `Parse`. The checksum is on text content, so line endings are normalised inside `Parse`.
2. Unit scale: Phaser tiles are 32 px; the Unity match uses its own cell grid (first-land 36x26). `NewMatch(setup, settings)` must build its grid from `Width/Height/TileAt` and map `Walkable` (grass, road, bridge) to passable. Rock, forest, water, mine, quarry block.
3. Starting layout: only the Hall cell is exported (`HumanX/Y`, `OrcX/Y`). Worker, unit and starter-site offsets still come from Phaser `match.ts:152-163` (AI-143). Random starts (`startingSites`, `mapForSettings`) are not exported.
4. Pathing: the grid has chokepoints (bridge lanes at y 7-10 and 29-32, x 43/44). AI-137 `Walk` is required; the current straight-line walk will not cross it.
5. Resources: `source` rows give caps; per-deposit stock is not tracked on the map, so AI-105/AI-118 own stock. Wood is terrain-based (forest tile = tree), not a deposit list.
6. First-land must stay byte-identical: keep the map optional (null = first-land).
7. The other five maps need the same export; `export-map.mjs` is hard-wired to Classic, parametrise by map id (`ashfordMap(id)`) and settings per map. Maps built by `createBattlefield` need `mapForSettings(settings, seed)` deposit placement exported for a fixed seed.
