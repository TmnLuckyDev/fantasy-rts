# AI-446: mines and quarries are hidden until explored (2026-12-25)

Branch `c/ai-446-hidden-mines`: 30b826c1 (code), 03bcc769 (report), aaa997a0 (merge of c6d2b4e6 plus known start deposits), 75a695af (wider ground patch). User decision: mines must be explored. No map, sight, rule, save or Quantum change. Not merged.

## Coordinator decision: the start deposits are known

Each seat knows one gold mine and one quarry from the first frame: the one nearest its start Hall in the map data (`FirstMatchWorkers.StartDeposit`). Derived, so old saves and online seats have it, also after the Hall has fallen. Needed because the Ashford Classic and Expanded start mine is 7.07 cells from the Hall (sight 6). The cells stay unexplored in the data; only the fog picture gets a small patch of remembered ground under it.

## What the player sees

- The own start mine and quarry are on the land, small map and MAP from the start, can be tapped, and are used by SEND IDLE, GOLD, STONE, SPLIT and rally.
- Every other mine and quarry appears only once explored, and stays (dimmed on land when out of sight).
- A tap on a hidden one behaves like open ground: units walk there, same marker, same text.
- SEND IDLE, GOLD and STONE use only known deposits. A gatherer whose next deposit is unknown is stopped with "No known ... . Explore to find one."
- The Hall's RALLY is refused with "Explore there first." on unexplored ground and its edge, except on a known deposit.
- Other buildings' rally and the army rally on a hidden mine are accepted, at the nearest open cell.
- A remembered mine emptied out of sight keeps its full look until seen again.

## Code

- New: `Runtime/FirstMatchKnownDeposits.cs`, `Editor/FirstMatchFixtureVerifier.HiddenDeposits.cs`.
- Changed: `FirstMatchPointer`, `FirstMatchRuntime` (.cs, .Awareness, .ArmyRally, .HudTidy, .IdleWork, .Quantum), `AshAndIronPresentation`, `FirstMatchEnvArt`, `Simulation/FirstMatchWorkers.cs` (SEND IDLE plan and start-deposit helpers, not called by the stepping rules), `FixtureVerifier.cs` (one call line).
- `.IdleWorkers.cs` is back to its main version.
- The stop is an ordinary Stop order sent by the HUD, recorded like a player's order. The computer is untouched.

## Visible or answering on unexplored land (unchanged)

Forests, rocks, decor and enemy buildings are not drawn. Taps still answer: a tap on or just above an unexplored forest sends workers to gather it (left for the user to decide); unexplored rock or water gives the ember cross for a walk and refuses an army rally.

## Evidence

- `RunOpeningEconomy` (`unity/Logs/ai446-full5.log`): exit 0, AI004_OPENING_FIXTURES_SUCCEEDED with `hidden_deposits=1`, `idle_explored=1`, `hud_answers=1`, `economy_info=1`. The new keys check every map and both seats, offline and online rooms: SEND IDLE at the first frame puts a worker on gold, every other deposit stays hidden. Run before 75a695af, which only widens the drawn patch.
- Pins: 795 = baseline 790 plus the 5 expected from hud_answers (one Stop order, two "Population full" rejects, two AI087_ARM lines).
- `uncalled.py`: only `VerifyAi095UnknownKindFallback`, already so in c6d2b4e6.
- Web build of 75a695af's content: `AI018_WEBGL_BUILD_SUCCEEDED`, 22429247 bytes, wasm sha256 starts 8f13ea1c9b1014c7.
- Headless Chromium with touch, 360x640, Ashford Classic: first frame (land, small map, MAP), worker tapped onto the mine (`AI110_TAP kind=Gather`), SEND IDLE at first frame (`AI304_IDLE_TO_WORK gold=1 wood=1 stone=1`). No page errors.
- Pictures in `c:\projects\Ash and Iron\.tmp\ai-446-shots\`: `known-strip.png` (start, MAP, tap, after SEND IDLE, later), `known-start-crop.png`; from the first round `pairs-360.png`, `pairs-412.png` (hidden mines before/after, made before the start deposits became known).

## Weak or not verified

- Not seen in a browser: refusals and toasts, First Land, an online seat, a real phone, 412x915 with the known start mine.
- The patch shows painted terrain (no props) about 2 cells around the start mine and quarry, and next to a hidden mine it can spill about half a cell.
- The emptied-mine memory is not saved: after a reload a mine seen empty looks full until seen again.
- SPLIT on Ashford can report "1 gold" before that worker is stopped; online the stop arrives a few ticks late.
- A single building's rally flag sits one cell off a hidden mine.
- First Land, online seat 1: the gather tap is now mirrored; checked by fixture only.

## Exact next action

The coordinator merges `c/ai-446-hidden-mines` and asks the user whether a tap on an unexplored forest should still gather.
