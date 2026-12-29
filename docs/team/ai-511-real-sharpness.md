# AI-511: every page as a real phone shows it

Cause: the HUD's scale counts device pixels, so on a phone with 2 or 3 pixels per CSS px it is 2 or 3 times as large. Text size,
button floors and several thresholds were chosen from it. They now use `HudLayout.CssScale` (`Scale / PxPerCss`).

Layer: browser emulation (Playwright, touch), candidate `cand-batch5b`, port 4294. No physical phone. Pictures (not in git):
`.tmp/ai-511-shots/before`. A sharpness 1 picture of the old build is what every sharpness shows now, except at 390 to 412 wide
(see the last row), because the layout in units is the same.

| What differed at sharpness 2 and 3 (against 1) | Fixed |
|---|---|
| All text built from the font rule: 12 CSS px at 360 wide, 10.7 at 320 (menu, lists, pages, HUD) | At least 13.7 CSS px at every sharpness |
| At 320 wide the buttons were 56 units, about 43 CSS px (EDIT CODE, CANCEL, menu rows, HUD orders) | 48 CSS px |
| Menu thresholds (short phone, narrow card, title size) read device pixels, so title and card blurbs came and went with sharpness | Same at all sharpnesses |
| Big minimap, resource tile width and order-button gaps were smaller or different | Same |
| `48f / h.Scale` on medals and result pages (half size floor) | `48f * h.UnitsPerCss` |
| Pop "10/14" split into three lines (any sharpness: the tile is cut to the exact width and rounding decided) | 0.5 unit tolerance |
| Large text at 320 wide: resource words ran into the HQ bar (seen only once the check used the real font) | HQ bar and top bar move down under both lines |
| Large text at 320 wide: COMFORT on the match settings page was 3 units wider than its button | The button is 8 units wider with large text |
| Font rule went to 15 units at 412 wide, which would have cost that menu its title and race blurbs | 14 units from scale .98 (13.7 px) |

What players will notice on a real phone: larger text; at 360 wide the box-select button reads SEL, not SELECT; on the first
visit at 360x640 and 320x568 the menu has no "Ash & Iron" title above the panel (PRACTICE row and larger rows take the room).

Fixture check: `VerifyRealSharpness` (in `RunOpeningEconomy`) compares every layout at sharpness 1, 2, 2.625 and 3, at six
screen sizes with safe-area insets, normal and large text, and reads the Runtime sources for sizes taken from `Scale`.
`unity/scripts/menu-geometry.mjs` follows the .98 font rule; its 320 wide taps are right again because the buttons now have the
size it assumed.

Older checks changed, because they now measure the text a real phone draws: they read `CssScale` (equal at sharpness 1); the
14 px floor is 13.7; HUD share limit at 360x640 is .415 (was .41, taller text lines); the result verdict is 1 unit higher; ability
names need their 6 unit side margin only where the font is 15 units or less (STONEHEART is 94 of 95 at 360 wide: not cut, tight).

Not changed, equal at all sharpnesses but small: fixed 14 and 15 unit text on the build list tiles (12 to 13 CSS px at 360).

Not verified: no Web build of the fix; no physical phone; result screen, group creation and the COMFORT page were not
photographed (layouts are covered by the check).

Test result (int/batch6 at 238a4cc8 merged in): all `Verify*` fixtures run one by one, 613 passed and 9 failed. Two of the 9
(comfort, ability icons) were mine; after the fix they and `VerifyRealSharpness` pass in one run
(`ONE_TEST_OK comfort=1 hud_icons=1 real_sharpness=26`). The other 7 passed in the same sweep on this branch before int/batch6
was merged, and this branch changes no simulation or art file, so they come from int/batch6 and will stop `RunOpeningEconomy`:

- `VerifyDeterminismLint`: FirstMatchSimulation.cs(1704) CS0234, `QuantumData` not found in `AshAndIron`
- `VerifyRacesOrcRows`: an Idle Cleaver strikes a Footman, expected 80, actual 78
- `VerifyRacesDefaultIdentity`: D-268-03 script hash differs
- `VerifyComputerReachesBaseEverySite`: pinned Classic raid ticks differ
- `VerifyEasyArmyCap`: attack at 20 minutes wins from 2 of 5 start times
- `VerifyHudPolish`: "the Grunt stands behind the Hall" (new Hall art is a likely cause)
- `VerifyMeleePileup`: no twitch, human-orc hall

The full `RunOpeningEconomy` marker was therefore not reached, and pins were not compared.

Next action: settle the 7 int/batch6 failures, run the full fixture, then build the Web candidate with this branch and take the menu and match pictures at 360x640 and 412x915, sharpness 2.
