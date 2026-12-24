# AI-427 and AI-431: small screens and what the maps show

Branch `c/ai-427-small-screens` (worktree `.tmp/ai-424`). Base e31276fc plus 446b82df (cherry-picked as f8f5d652).

## Scope after the user's playtest
- AI-431 (first): the enemy base is not marked before it is scouted; the maps show explored land in colours.
- AI-427 point 1 (floating minimap at 360x640) and point 4 (units of one kind merging).
- Points 2 (wall text) and 3 (building behind a taller one) went to the build-flow card. Their code is commit **fab3db27**, reverted here by 600ea987. It was not compiled or run in Unity (the compile errors found later in the kept code do not tell whether it builds).

## What changed
- `FirstMatchGoal.EnemyFound`: the seat has explored the enemy headquarters' cell (from its own fog grid, so it is in the save and per seat online; the map start stands in where a session does not list the headquarters).
  - Before that: no red mark on any map, no goal arrow, and the goal line reads "Find and destroy the X" (two lines when long). The headquarters HP bar already needed sight.
  - When it is found the goal line and arrow show once more.
- `FirstMatchMiniMap`: one texture per map, terrain colour in sight, the same at 62 % when explored, slate mist when unexplored. Repainted only when the fog changes. Deposits, own units, seen enemies and the camera frame are drawn on top as before.
- **Decision for the user:** gold mines and quarries are still shown on the mist (map facts for both seats). They hint at where bases tend to be; the enemy's start has a mine beside it like every base.
- While Move or Attack Move is armed, the floating minimap widens to the land's width in the map's aspect (at most 180 layout units high). The goal line, the headquarters bar and the alert arrow move clear of it. It stays 0.8 s after the order so the ping is seen.
- Idle units of one kind on cells above each other are drawn 0.3 cells left and right in turn. Cells, orders and pins of the simulation are untouched; taps read the drawn spot.

## Evidence
- Smaller change in the drawing: a unit that jumps 3 cells or more (load, teleport) drops its drawn offset at once.
- Fixtures: `small_screens=1` (wide map geometry at four sizes, stagger) and `minimap_fog=1` (colours, enemy base hidden/found/saved, online without the headquarters listed, repaint cost). `goal_419` now expects no arrow before the base is found.
- Full fixture on 462403ab (`unity/Logs/ai427c.log`): `AI004_OPENING_FIXTURES_SUCCEEDED`; 758 pin lines, identical to `.tmp/pins-current.txt` (ms masked). `uncalled.py`: only the older `VerifyAi095UnknownKindFallback`.
- `MINIMAP_COST twinmere cells=14080 compose_upload_ms=0.124` (0.259 in the run before). Editor, not web or phone. The texture is repainted only when the fog changes.
- Web build from 462403ab: `.tmp/ai-427/web-after` (wasm SHA-256 49ecfc589fab04d4, data 0358240d7af60429). Before build: the AI-424 build of 11:50, `.tmp/ai-427/web-before` (wasm 81626e121d716b34).

### Screenshots (layer: browser touch emulation, headless Chromium, DPR 2; no physical phone)
All in `.tmp/ai-427/`; `b` = before, `a` = after.

| What | Files |
| --- | --- |
| 360x640, start, armed, large map | `b360-start`, `b360-armed`, `b360-largemap`; `a360-start`, `a360-armed`, `a360-largemap` |
| 360x640, tap on the widened map and its ping | `a360-ping`, `a360-after-order` |
| 360x640, real scouting by an attack move | `a360-scouted-large`, `a360-found-large` (the army died short of the base: still unfound) |
| 412x915, Ashford start, scouted, found | `b412-*` and `a412-start*`, `a412-scouted*`, `a412-found*` |
| 412x915, Twinmere start, scouted, found, armed | `b412-tw-*` and `a412-tw-*`, `a412-armed`, `a412-armed-order` |
| Workers beside the headquarters | `cmp-workers.png`, `a360-tw-mirror` |

- Emulated tap test on the widened map (Ashford, 360x640, ATTACK MOVE armed): taps aimed at cells (30,25), (45,20) logged `AI417_MAP_ORDER` with exactly those cells; the first was blocked ground and said so, the second moved all 6 units toward (45,20). The colour of the mist fleck changed after this test, nothing else.
- The "scouted" and "found" pictures at 412 set fog cells to explored in the stored save and used RESUME. That is a set-up, not played scouting.

## Not verified
- Physical phone: finger accuracy on the widened map, contrast of mist and explored land in daylight, repaint and frame cost.
- Online play (only the fixture's state without the headquarters).
- The two-line goal line (a mirror match is not offered offline).

## Weak
- While an order is armed the widened map covers the top 130 to 180 px of the land; ground under it cannot be tapped until the order is given or cancelled (camera drag still works).
- On the large maps the 48 dp strip tile is mostly deposit marks, and on Twinmere the floating map is crowded by them too.
- The side step for units of one kind is a modest gain; outlines between units were not tried.

## One exact next action
Coordinator: merge `c/ai-427-small-screens` with the build-flow branch (`.tmp/ai-400d`), then ask the user whether gold mines and quarries should stay visible on unexplored land.
