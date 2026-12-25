# AI-450 A gather tap covers the whole mine

Branch `c/ai-450-mine-top-tap` from `b3951787`, code commit `cf3e7dd7`. Input and presentation only: no rule, save or Quantum change.

## Cause

On loaded maps `FirstMatchPointer.DepositCellAt` searched the tapped cell and two cells north of it. Higher y is up the screen, so a tap on the upper part of a mine walked the workers there, and a tap one or two cells in front of the mine gathered. First Land already had the right window.

## Change

- `FirstMatchDepositInfo.Covers` is the one hit test for mines and quarries, used by the gather tap and by the nothing-selected info tap.
  - Painted art: one cell to each side, from one cell in front to two cells behind.
  - Classic art (`?art=classic`): two cells to each side and two cells each way, because those drawings are about four cells wide.
- Forests keep their old windows in both taps.
- The wide classic window does not count when an own unit is under the finger.
- A tap on a building's own cell (the runtime puts a tap on its drawing there) means the building, not the deposit beside it.
- Info tap: a forest below the tapped cell, which a gather tap never takes, now yields to a mine or quarry under the finger.
- Unexplored deposits are skipped as before.

## Changed behaviour

| Before | After |
| --- | --- |
| Loaded maps: the upper part of a mine or quarry walked. | It gathers. |
| Loaded maps: two cells in front of a mine or quarry gathered. | It walks (painted art); classic art still gathers there, on the drawing. |
| Classic art: the outer edges of a mine or quarry walked. | They gather and show the info. |
| Info tap at a mine's upper corner could show a forest beside the mine. | It shows the mine. |

## Evidence

- `RunOpeningEconomy` (`unity/Logs/ai450-full5.log`): exit 0, marker with `deposit_info=1`, `hidden_deposits=1`, `idle_explored=1`; 801 pins, no difference from `.tmp/pins-current.txt`. The new cases are in `deposit_info` (top, middle, bottom, sides, just outside, unexplored, unit, building, painted and classic).
- Earlier runs: `ai450-full.log` and `ai450-full2.log` failed on real findings (a worker beside the classic mine; a wrong new assertion), `ai450-full3.log` on `nav an allocation counter is available` (neither memory counter responded; passed unchanged in the other runs), `ai450-full4.log` on the info tap and gather tap disagreeing.
- Web build (`unity/Logs/ai450-web.log`): `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22449239`, `Web.wasm.unityweb` sha256 `649035248808440c73d132a6edba863efec6dd3ca8d842b721aad18996d1beac`.
- Headless Chromium with touch, 360x640, Ashford Classic, port 4292, all three workers selected:
  - painted, tap near the top of the mine (137,114): `AI110_TAP kind=Gather`, all three on gold, 300 to 375 gold;
  - `?art=classic`, tap near the top of the mine (132,120): `AI110_TAP kind=Gather`, all three on gold;
  - painted, open ground above the mine (137,85): `AI110_TAP kind=Move`.
- Pictures: `.tmp/ai-450-shots/` in the main checkout (`painted-`, `classic-`, `painted-above-`; `-1-selected`, `-2-tapped`, `-3-later`).

Status: complete on the branch, not merged, not released. Exact next action: the coordinator merges `c/ai-450-mine-top-tap` into main.

## Not verified, weak

- Online room: not played. The tap goes through the same resolver, with fixtures for the second seat only on First Land start deposits.
- In the browser only the gold mine top was tapped, not the quarry or the classic outer edges (fixtures cover them). No real phone.
- The windows are whole cells, not drawn pixels: a tap just beside a drawing, within one cell, gathers, and a tap two cells behind a low quarry gathers.
- A forest cell behind a mine still gathers wood when that exact cell is tapped, even where the mine drawing overlaps it.

## Found, not changed

A Town Hall rally set on the upper part of a mine still reads the tapped cell through the rules (`FirstMatchWorkers.ResourceAt`); it was not tried.
