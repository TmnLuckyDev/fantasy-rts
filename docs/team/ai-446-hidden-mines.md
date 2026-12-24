# AI-446: mines and quarries are hidden until explored (2026-12-24)

Branch `c/ai-446-hidden-mines` from main 835e8e0d, code commit 30b826c1. User decision: mines must be explored. No change in Quantum, saves or the rules that replays run. Not merged.

## Needs a decision: the start gold mine on both Ashford maps

The start mine is NOT explored from the first frame on `ashford-original` (the default) and `ashford-expanded`, both seats: it is 7.07 cells from the Hall, which sees 6. All other start mines and all start quarries are explored (checked offline and in Quantum rooms for both seats). The map was not changed. As built, on Ashford the player starts with no gold mine on either map, SEND IDLE leaves gold out, and GOLD says "No known gold mine. Explore to find one." until a unit has stepped one cell north.
Options: give the Hall sight 7 or move the mine one cell (rules or map card), or count the own start deposit as known (small change here).

## What the player sees

- A gold mine or quarry is drawn on the land, the small map and the MAP view only once its cell is explored; after that it stays, dimmed on the land when out of sight.
- A tap on a hidden one behaves like open ground: units walk there, same marker, same text.
- SEND IDLE, GOLD and STONE use only explored deposits. A gatherer whose next deposit (worked-out mine, or SPLIT on Ashford) is unexplored is stopped, with the same "No known ..." toast.
- The Hall's RALLY is refused with "Explore there first." unless the spot and the cells around it are explored, or it is an explored deposit. This is the same for every unexplored spot (workers rallied near a hidden mine would otherwise walk to it).
- Other buildings' rally and the army rally on a hidden mine are accepted; the unit's cell is the nearest open one.
- A remembered mine emptied out of sight keeps its full look until seen again.

## Code

- New: `Runtime/FirstMatchKnownDeposits.cs`, `Editor/FirstMatchFixtureVerifier.HiddenDeposits.cs`.
- Changed: `FirstMatchPointer`, `FirstMatchRuntime` (.cs, .Awareness, .ArmyRally, .HudTidy, .IdleWork, .Quantum), `FirstMatchEnvArt`, `Simulation/FirstMatchWorkers.cs` (SEND IDLE plan only: a HUD helper the stepping rules do not call), `FixtureVerifier.cs` (one line), `.IdleWorkers.cs` (its arena explores the start deposits, since it runs on Ashford).
- The stop is an ordinary Stop order sent by the HUD, so it is recorded like a player's order. The computer is untouched.

## Visible on unexplored land today (unchanged)

Nothing is drawn there but mist: forests, rocks, decor and enemy buildings are hidden. Taps still answer: a tap on or just above an unexplored forest sends workers to gather it; unexplored rock or water gives the ember cross for a walk and refuses an army rally.

## Evidence

- `RunOpeningEconomy`: AI004_OPENING_FIXTURES_SUCCEEDED with `hidden_deposits=1` and `idle_explored=1`. Pins: 790 lines, no difference from `.tmp/pins-current.txt`.
- One Web build (`AI018_WEBGL_BUILD_SUCCEEDED`, 22420688 bytes), wasm sha256 starts ad0244d53d7a36a8.
- Headless Chromium with touch, 360x640 and 412x915, Ashford Classic: start, a worker beside the start mine, worker gone again; small map and MAP. The staged worker was placed by editing the save.
- Pictures: `c:\projects\Ash and Iron\.tmp\ai-446-shots\` (`pairs-360.png`, `pairs-412.png`: before left, after right). "Before" is the last build that lay in this worktree, older than AI-443, so its HUD differs.

## Weak or not verified

- Not seen in a browser: taps, refusals and toasts, First Land, an online seat, a real phone.
- The emptied-mine memory is not saved: after a reload a mine seen empty looks full until seen again.
- The dirt patch under a mine or quarry is baked into the ground and can show about half a cell into explored land next to a hidden one.
- SPLIT on Ashford still reports "1 gold" before that worker is stopped.
- Online, the stop arrives a few ticks late, so a worker may take a step first.
- A single building's rally flag sits one cell off a hidden mine.

## Exact next action

The coordinator decides the Ashford start mine (options above) before merging.
