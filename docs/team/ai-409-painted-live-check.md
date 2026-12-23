# AI-409 Live check of the painted default

Status: Done (2026-12-23). One painted-only bug found (B1), one memory baseline for AI-407.

## Build and environment

- Live build https://ash-and-iron-unity.onrender.com/ (release of main 72bc89ba, web-build 8476c3af, as given by the coordinator; the wasm hash was not taken).
- Layer: Unity Web emulated mobile. Windows 10.0.19045, Playwright Chromium (headless), 412x915, DPR 2 (DPR 1 for the fight capture), hasTouch, emulated touch, normal input only.
- Gameplay ran on Intel UHD 630 (ANGLE D3D11). Timing ran on SwiftShader (software).
- Driver and screenshots: `.tmp/ai-409/` in the main checkout, not committed. Screenshot names below are in that folder.

## Verdicts

| # | Point | Verdict |
|---|---|---|
| 1 | Five races at match start | PASS |
| 2 | Barracks-type building per race | FAIL: the builder is hidden behind the painted site (B1) |
| 3 | Wait after PLAY | Measured: painted is 0.3 to 0.4 s slower |
| 4 | Memory | Measured: textures grow to 284 MiB and are not released (AI-407) |
| 5 | Classic leftovers | Ranked below; ships, harbors, Stables and two Dwarf units not reached |

## 1. Match start, five races

- Each race was started from the menu on the default map (Ashford Classic, Normal). Opponent: Orc for Human, Human for the other four.
- Hall, 3 workers and 6 soldiers are painted in the seat colour (Human blue, Orc red, Dwarf yellow, Elf teal, Undead purple). All nine are visible; none is behind the Hall (`starts.png`, `workers.png`).
- No classic art in any captured rendered frame after PLAY (`human-burst.png` with 60 frames; `orc-`, `dwarf-`, `elf-`, `undead-burst.png` with 40).
- After PLAY the HUD shows first and the world stays dark for a few frames, then appears already painted. Classic does the same.
- Subjective: the Dwarf units are hard to read. Head-down bodies and large hammers merge into yellow shapes.

## 2. Building (Barracks, War Barracks, Iron Barracks, Blade Circle, Crypt)

| Step | Human | Orc | Dwarf | Elf | Undead |
|---|---|---|---|---|---|
| Place from the Build menu | pass | pass | pass | pass | pass |
| Progress bar | pass | pass | pass | pass | pass |
| Construction stages and finished building | pass | pass | pass | pass | pass |
| Worker seen hammering | FAIL | FAIL | FAIL | FAIL | FAIL |

One placement per race at the same spot. Screenshots: `b-grid.png` (Human), `borc-grid.png`, `bdw-grid.png`, `belf-grid.png`, `bun-grid.png`; classic Human control `bhc-grid.png`.

### B1 (medium): the builder is drawn behind the painted construction site

- Steps: plain link, PLAY, Workers (3), Build, Barracks, place to the right of and above the Hall.
- Expected: the worker is seen hammering.
- Actual: the worker is behind the site and the finished building. Only a thin seat-colour outline and the selection ring show (`b-zoom.png`).
- 5 of 5 races. With `?art=classic` the same builder is drawn in front of the site (Human, 1 of 1).
- Likely cause (not verified): the worker stands beside the footprint in the same row, and the wider painted sprite sorts over it. Other approach sides were not tried.

## 3. Wait from PLAY to the first frame that shows the world

SwiftShader, DPR 2, 3 runs each, painted and classic alternated. Software rendering: the numbers are relative, not phone numbers. They were taken about 14:00 while another agent was playing in browsers, so load was not controlled. Frames were captured during the runs in both modes.

| Player race | Painted, ms | Painted median | Classic, ms | Classic median | Difference |
|---|---|---|---|---|---|
| Human (vs Orc) | 1957, 2149, 2211 | 2149 | 1855, 1794, 2000 | 1855 | +294 ms |
| Undead (vs Human) | 2163, 2028, 2404 | 2163 | 1774, 1675, 1943 | 1774 | +389 ms |

The HUD appears after about 1.2 to 1.4 s in both modes.

## 4. Memory, baseline for AI-407

One page, `?artstats=1`, six further matches started through MENU, NEW, race card, NEW MATCH, REPLACE. "Unity" is `Texture.currentTextureMemory` from the game's own log. "GL" is an estimate from hooked WebGL texture calls.

| Match | Unity MiB | GL MiB | Wasm heap MiB | JS heap MiB |
|---|---|---|---|---|
| Menu before any match | n/a | 21.5 | 96.7 | 50.9 |
| 1 Human vs Orc | 93.6 | 111.3 | 96.7 | 51.0 |
| 2 Elf vs Human | 157.9 | 175.6 | 96.7 | 52.4 |
| 3 Undead vs Human | 219.3 | 237.0 | 96.7 | 52.8 |
| 4 Dwarf vs Human | 266.5 | 284.2 | 96.7 | 53.9 |
| 5 Human vs Orc | 266.5 | 284.2 | 96.7 | 55.0 |
| 6 Orc vs Human | 266.5 | 284.2 | 96.7 | 54.7 |
| 7 Elf vs Human | 266.5 | 284.2 | 96.7 | 55.4 |

- Going back to the menu releases nothing.
- Growth stops once all five races have been loaded. The wasm heap does not grow.
- A classic match uses 21.6 MiB GL.
- AI-402 calculated up to about 263 MiB. Unity reports 266.5 MiB in total, of which the atlases are a part.
- Each match ran for about 12 s, so long-match growth was not measured.

## 5. Classic art beside painted art, by how much it disturbs

1. Orc Scout: a tiny thin figure with no outline, about half the size of the painted units. It appeared in front of the Great Hall's edge (`o-scout.png`). Seen as soon as an Orc player trains one.
2. Dwarf Runestone Wall: flat dark tiles with teal gems, a different style from the painted stone (`w-dwarf.png`).
3. Human Wall: flat pixel blocks; the colours fit better (`w-built.png`). Elf and Undead walls were not built.
4. Settlement: a small pixel house, brighter and thinner-lined than the painted buildings beside it (`s-human.png`, Human only).
5. Build-menu icons: small pixel pictures that do not look like the painted buildings they place (`menus.png`, `bdw-menu.png`).
6. Projectiles: thin lines, barely visible in a melee; they disturb little (`pj-zoom.png`, Human vs Orc).

Not reached in play (source and backlog only): Human Stables, harbors, ships, Dwarf Siege Cannon and Tunnel Pathfinder, carried tools and effects.

## Other observations (not painted-art items)

- The construction progress bar is a thick black bar across the middle of the building, in classic too.
- A refused placement shows "Explore that ground first." twice, once near the top and once near the bottom (`b-p1` step; same family as AI-405).
- Console: one 404 (file not identified, not reproduced on reload) and the expected `screen.orientation.lock` error.

## Pending and unverified

Physical phone, Android, real touch, performance on phone hardware, texture memory on a phone GPU, Easy and Hard, other maps, online.

## Next action

Coordinator: make a follow-up card for B1 (draw the builder in front of the painted site, or make it stand on the near side).
