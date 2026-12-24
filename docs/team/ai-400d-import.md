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

## 2026-12-24 checkpoint: follow-up (memory, ship size, dry harbour) - In Progress

Done and committed on c/ai-400d-import:
- 592a93a6: harbours, ships and the Orc siege engine are read on demand (first harbour of the race, one in the save or seen, or the build tile tap; one atlas per frame with LoadAsync, read at once if drawn earlier; AI-407 release kept). The player's harbour build-list picture is baked at match start and the sheet let go again. Ships drawn at .65 (ring 2 x 1.1). A harbour with no water on its camera side is cropped above the water strip, all states, all races.
- f6891926: merge of ai-004-first-unity-match (acf676b9, AI-416 to AI-418 and what it holds); the autoKeys line keeps all calls.
- e3a8b325: fix for the first fixture run of this round (KeyNotFoundException 'harbor' in FirstMatchAtlasArt.Drop, from VerifyHudPolish: the harbour picture was cached, so its sheet was never read).

Not verified: no passing fixture run on this code, no Web build, no new memory numbers (round 1: 74.01 MiB before, 98.92 MiB with all art read ahead; goal at most 80.01), no new screenshots.

Exact next action: run `bash "/c/projects/Ash and Iron/.tmp/unity-run.sh" "c:/projects/Ash and Iron/.tmp/ai-400d/unity" Logs/fix.log -executeMethod FirstMatchFixtureVerifier.RunOpeningEconomy`, check the marker and pins, then Web build, `unity/Logs/ai400d/mem.mjs` (ai-415 build on 4390, new build on 4391) and `shots.mjs` (Orc river harbour, Elf and Undead harbours).

## 2026-12-24: follow-up done (replaces the checkpoint above)

- Commits after the checkpoint: 98f4efd3 (the fixture measures ship width broadside; it had measured the front view, 1.08 cells), 198f9e2c (merge of ai-004-first-unity-match with AI-408; autoKeys keeps all calls).
- Fixture on 98f4efd3 (before the AI-408 merge): AI004_OPENING_FIXTURES_SUCCEEDED with art_ships, art_default, art_by_race, art_release = 1; pins 731, 0 differences against .tmp/pins-current.txt.bak-ai408. Not rerun on the merged tree (coordinator runs it).
- Web build from 198f9e2c: AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=21825932; sha256 Web.wasm.unityweb 971894ce5b028618c2a817468a63ce585581faa5d6d57eca1a4567e8969bb95f, Web.data.unityweb 60a699357370918854a86a7d856ea2dc96b8c0e73040d371b6e8d31614d6ad29.
- Texture memory, Human vs Orc, default map, no harbour (?artstats=1): before 74.01 MiB (ai-415 build), after 77.07 MiB (+3.06; all art read ahead was 98.92). The extra is orc_scout; the harbour sheet is read once for the build-list picture and released.
- Deferred atlases load in 1 to 5 ms each in headless Chromium with a desktop GPU (the AI302B_ATLAS_LOADED ms, which does not include the background LoadAsync read). Not measured on a phone.
- Seen at 412x915 (unity/Logs/ai400d/*.png, not committed): Orc vs Dwarf, Elf vs Undead, Undead vs Human on the Ashford river. Ships lie inside the river, the selection ring is round the hull, no water pool under any harbour (Orc, Dwarf, Elf, Undead, Human), a War Port placed by taps to completion, painted harbour icon in the build list.
