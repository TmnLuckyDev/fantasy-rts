# AI-411 A tap on any drawn part of a soldier or building hits it

Branch `c/ai-411-tap-area`. Presentation and input only; no simulation file changed.

## Claim from AI-410: true for soldiers and for ATTACK on buildings, harmless for selecting buildings

The `Renderer.bounds` rect was 46 to 59 percent of the drawn opaque height (not a third): 0.52 painted and 0.59 classic for units, 0.46 and 0.58 for buildings.

- Soldiers: heads missed. Painted head taps 63 to 67 percent (worst kind Thorn Ballista), classic 84 to 88 percent. Feet 100 percent (the foot radius).
- Selecting a building was already 100 percent (footprint plus the AI-392 opaque-pixel cover pick).
- ATTACK armed skips the cover pick: enemy building taps 1337 of 1749 painted, 1554 of 1628 classic.
- A second fault: `BodyPixel` returned "opaque" for every unreadable texture, which is every texture, so no unit pixel test ever ran.

## Change

- `FirstMatchTapPick.DrawnRect` is the one helper for the drawn screen rect (`FirstMatchBuilderView.ScreenRect` is gone); `BoundsRect` is the old rect.
- Unit hit = old body rect (unchanged finger target) or an opaque pixel of the drawn sprite. An opaque hit beats a rect-only hit (front-most, as drawn); with none, the nearest body centre.
- The 8 dp margin pass (AI-389) still grows the old rect. A lifted builder keeps its whole drawing (AI-410). Covered units stay excluded (AI-392). The Hall is not hit by pixel in the unit pick; it goes through the building pick, which snaps the order to it.
- Building hit = footprint, old rect, or an opaque pixel of the drawn sprite. Wall order is unchanged (AI-400b).
- ATTACK armed and the mouse right click take the enemy soldier drawn under the pointer.

## Measurements (editor, 824x1678 staged camera, real `WorldTapAt` path; all five races, zoom in, normal, out)

| | painted before | after | classic before | after |
|---|---|---|---|---|
| soldier drawn-pixel taps that hit (normal zoom) | 0.922 | 1.000 | 0.968 | 1.000 |
| soldier head taps (normal zoom) | 0.644 | 1.000 | 0.878 | 1.000 |
| dense group (12, one cell apart): tap on a visible soldier pixel gives another or none | 290 / 1321 | 0 / 1321 | 98 / 849 | 0 / 849 |
| dense group: bare-ground tap selects a soldier | 1321 / 3048 | 1321 / 3048 | 1545 / 2631 | 1545 / 2631 |
| ATTACK: enemy soldier pixel taps | 1399 / 1403 | 1403 / 1403 | 1393 / 1393 | 1393 / 1393 |
| ATTACK: enemy building pixel taps | 1337 / 1749 | 1749 / 1749 | 1554 / 1628 | 1628 / 1628 |

The ground-tap figure is high before and after because of the existing 1.6 cell foot radius (most of those taps are outside every sprite frame). This card does not change it.
For two soldiers of one row the draw order is Unity's choice; either counts as right.

## Fixtures

New key `tap_area=1` (`FirstMatchFixtureVerifier.TapArea.cs`; `RunTapArea`, `RunTapAreaMeasure` prints the numbers without requiring them). It prints `ART411` lines.
`touch_flow` changed one condition: "ground beside the unit gives the building" now skips a spot where the unit's own feet are drawn (that spot is the unit).
`RunOpeningEconomy` exit 0 with `tap_area`, `touch_flow`, `hud_polish`, `start_layout`, `art_by_race`, `builder_visible` all 1. Pins: 689 lines, equal to `.tmp/pins-current.txt` (ms masked).

## For the AI-407 merge

The pixel test is `OpaqueAt` -> `TexelAt` + `FirstMatchSpriteAlpha.Opaque` (AI-392, unchanged). It needs: `sprite.texture` still a GPU texture that `Graphics.Blit` can sample (Read/Write may be off, any format), and
`sprite.rect` giving the frame's place in that texture. Under `-nographics` the fixtures decode the source file by `AssetDatabase.GetAssetPath`. Masks are cached per `Sprite`. If atlases are unloaded and reloaded, old entries only waste memory.
If the read fails the whole frame counts as opaque.

## Merged with AI-407

origin/main 96899dcc merged (06b7b5e7; one conflict, the `RunOpeningEconomy` call line). AI-407 already calls `FirstMatchSpriteAlpha.Forget()` when it releases atlases, so the note above is satisfied.
`RunOpeningEconomy` on the merged tree: exit 0, 663 keys including `tap_area`, `touch_flow`, `hud_polish`, `start_layout`, `art_by_race`, `builder_visible`, `art_release`, `art_default`; pins equal to `.tmp/pins-current.txt`. The Web build below is from before this merge.

## Web check

Unity Web build of the branch at 5a594773: `AI018_WEBGL_BUILD_SUCCEEDED bytes=19078817`; `Web.wasm.unityweb` SHA-256 504fdc216004d294cd870ac1e2960c23733010c9e6b9dd099551cb8d5e572093,
`Web.data.unityweb` acae50ac8e0740f976b04b4e13497f3e498b979a5be1fe7873da9ebb4ac16e8c. Emulated phone (Chromium, 412x915, DPR 2, real touch events), painted art, Human start, default zoom.
"Before" is the AI-410 build (same runtime code as origin/main), port 4265; "after" is this build, port 4266. Script and screenshots: `.tmp/ai-411/shots.mjs`, `.tmp/ai-411/shots/` (not committed). Escape between taps; nothing selected.

| tap (CSS px) | before | after |
|---|---|---|
| Archer head (310,379) | nothing | Archer |
| Archer chest, feet | Archer | Archer |
| Footman head (367,393), chest | Footman | Footman |
| Footman feet (367,428) | Footman | Pikeman (see below) |
| Peasant head, chest, feet | Peasant | Peasant |
| Town Hall tower top, roof, base | Town Hall | Town Hall |
| ground left of Archer, right of Footman, below and left of Peasant, beside Hall | a unit (foot radius) | the same unit |
| ground above Archer (310,362) | nothing | nothing |

The Footman-feet spot is where the Pikeman in front draws its pennant over the Footman's legs: the pixel under the finger is the Pikeman's outline, so the rule picks it. A thin weapon or flag of a front soldier therefore takes taps on the soldier behind.

## Not verified

- A physical phone. Other races, classic art, zoom in and out, and ATTACK taps in the browser (fixture only).
- The cost of the first alpha read-back of a frame in WebGL (one full-atlas blit per new frame sprite that a tap lands on; up to a few per tap in a crowd). No hitch was measured.
- The double-tap on-screen count in the new fixture (batch mode does not tie `Screen` to the staged camera); it checks that a head double-tap takes the same-kind path.
- Online match.

## Next action

Coordinator: merge `c/ai-411-tap-area` (AI-407 is already merged into it).
