# AI-400d import painted units, ships and harbours (with AI-421)

## Checkpoint 2026-12-24 (Game Coder)

- Status: ready for merge. Branch `c/ai-400d-import` from c5a1b236. Not pushed.
- Presentation only: no rule, simulation or balance change.

## What the player sees

- Orc Scout and Siege Engine, Dwarf Siege Cannon and Tunnel Pathfinder, Transport Ship and warship of all five races, and all five harbours (idle, construction, damage, rubble) are painted. Every unit and building kind of every race now has painted art, so no race shows classic art for a Scout (Human, Orc: the shared id; Dwarf, Elf, Undead have their own kinds).
- Ships lie on their baked ripple shadow instead of the land ellipse, have a ring round the hull (2.7 x 1.45 cells) and leave no ground corpse mark. There is no walking dust in the game, so there was none to remove. Tap areas follow the drawn pixels (AI-411), unchanged.
- A painted harbour shows no flames and no fire puffs; its damage is in the drawing.
- The build list and the STOP BUILDING icon show the painted building in the seat colour. `?art=classic` keeps the classic icons.
- AI-421: a gold worker leaving the mine fades in as the painted worker. It drew the faint classic sprite before.

## Code

- `FirstMatchAtlasArt`: shared unit ids (Scout, Siege Engine, Transport Ship, Warship) are picked by (kind, race). `Portrait`, `UnitIdle`, `BarTop`, `ScaleFor`, `RingScale` take a race (default "human"); `TryDeath`/`PaintDeath` pass an atlas index instead of a kind.
- Merge note for AI-125: call `Portrait(kind, team, race)` with the owner's race. The two-argument form still compiles but draws the Human art for an Orc Scout, Siege Engine or ship.
- `FirstMatchRuntime.cs`: only the two icon draw sites and `PaintedBuildIcon`.
- Memory: the new atlases are preloaded and released with their race (AI-407). Ship atlases are read ahead only on a map with water. Icons use the existing 64 px portrait cache (no per-frame allocation).
- New fixture `art_ships=1`; `art_default` now lists no classic kinds; `art_release` knows the new prefixes. Provenance A2-0410 to A2-0412 and the AI-400c report are copied in.

## Harbour and water

- Water: Ashford Classic (the default) has a two-cell river at x 43-44, Ashford Expanded has a river too, Twinmere Basin has large water. Pinewatch Vale and Ironbreak Pass have none. First Land was not checked.
- A player can build one in a normal match: Town Hall Level 3, explored land with water 1 to 3 cells away in a straight line. On Ashford Classic the river is about 34 cells from the base. In the Web build a War Port was chosen in the build list and placed at (40,12) by taps; it went through construction to complete (Town Hall level and resources were set in the save).
- Water on another side: the dock's own water strip is always at the bottom (south). On Ashford the river is east or west of the port, so the strip reads as a small pool on grass in front of the dock, not joined to the river. A port up to 3 cells from the water also stands visibly apart from it. It only looks right with water to the south and the port next to it. Fixing it needs per-side art or a strip-free harbour (follow-up card).

## Cost

- Web build folder: 18,792,676 bytes (AI-415 build, 9782a452; c5a1b236 differs from it by code only) to 21,553,146 bytes (+2.76 MB, nearly all in `Web.data`).
- Texture memory, Human against Orc on the default map, `?artstats=1`, headless Chromium with GPU: 74.01 to 98.92 MiB (+24.9 MiB: two harbours, four ships, Orc Scout and Siege Engine). A map without water does not preload the four ships.

## Validation

- `FirstMatchFixtureVerifier.RunOpeningEconomy`: `AI004_OPENING_FIXTURES_SUCCEEDED` with `art_ships=1`, `art_default=1`, `art_release=1`, `art_by_race=1`.
- Pins: 689 lines against `.tmp/pins-current.txt` (689), ms masked, sorted: no difference, no new lines.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=21553146`. `Web.wasm.unityweb` SHA-256 1f0b4346528347667627f3a12d3377ce232b95a6e8c63f39453d9da835daf311, `Web.data.unityweb` 9d555ccf6aabd85dc93873e4d5390c65993c7c94bc2bfcd4c1c2593d11d340b8.
- Screenshots (412x915, DPR 2, not committed): `unity/Logs/ai400d/` `orc-match`, `dwarf-match`, `orc-ship-selected`, `orc-build`, `dwarf-build`, `orc-placed`, `orc-building` (.png). Race picked in the real lobby; units, ships and most ports were added to the browser save and resumed.

## What reads badly, and not verified

- Ships are about 2.7 cells wide on a 2-cell river: they cover both banks and crowd each other.
- Build list icons are small; several Orc and Dwarf buildings look alike at 32 dp.
- Elf and Undead ships and harbours, rubble, a sinking ship, `?art=classic` and the fading miner were not looked at in the browser (the fixture covers classic icons, the miner and the loads).
- Not tried on a physical phone.

## Next action

Coordinator: merge `c/ai-400d-import` (check AI-125's `Portrait` calls pass the race); decide on a harbour water-strip art card.
