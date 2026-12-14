# AI-190 Bottom HUD polish (Mobile UI Expert, 2026-12-14, Phase 1: design only)

Status: proposal. No Unity code touched. Phase 2 (implementation in a staging worktree) starts only after AI-189 lands, because AI-189 edits `FirstMatchRuntime.cs` (`DrawSelection`) and `FirstMatchCommandCard.cs` (`PanelLine2`, `HeroLine`).

Evidence layer: browser emulation (Playwright Chromium, mouse input, desktop pointer, not touch, not a phone), frozen Web build on port 4220 (milestone 9; SHA not read from the build, record it in Phase 2). Captures in `.tmp/ai190/`: `workers-412.png`, `hall-412.png`, `footman-412.png`, `workers-360.png`, plus the earlier `.tmp/buildpanel-unity-20261213/panel-412x915.png`. Script: `.tmp/ai190/shoot.mjs`. Mockup: `.tmp/ai190/mockup.png` (source `.tmp/ai190/mock.html`). The mockup is an HTML approximation, not Unity output.

## 1. What looks clunky (measured on the captures)

1. **Everything has the same weight.** All 8 buttons are the same flat teal slab with the same 14 pt bold caps. GOLD/WOOD/STONE (the main verbs) read the same as MOVE and SELECT.
2. **Destructive buttons are the loudest thing on screen.** STOP and DISMISS are large saturated brick-red slabs side by side, and the deselect X is the same brick red. The X is the most frequently tapped control and is not destructive. DISMISS sits next to SELECT in the same row (mis-tap risk, mitigated only by the two-step confirm).
3. **Frames fight the content.** `DrawFrame` draws a 3 px orange-brass border plus an inset around the whole block, the Idle chip, the selection panel and the minimap. That is four heavy brass boxes, unlike the 1 px gold-on-dark panel of the lobby and build panel (AI-182).
4. **The selection panel is text only.** A portrait is drawn only when `textR - textL - 48 - 6 >= 7.6 * font` (`FirstMatchHud.Compute`). At 412 wide the text area is about 166 dp and the test misses by a few dp, so no portrait shows at 412 or 360. A group (3 Peasants) never gets one. Line 2 for a worker group reads "Right-click: move" (desktop wording in the emulation; verify the phone wording in Phase 2).
5. **Two-line all-caps labels.** "ATTACK MOVE", "TRAIN PEASANT", "HERO ALDREN" wrap onto two lines of caps. The TS bottom bar uses title case, one line.
6. **MAP label eats 20 of 62 dp** of the minimap height for a word the player does not need.
7. **Tight spacing.** 4 dp button gaps and 3 px borders make the grid look dense; the TS and AI-182 use 6 dp.
8. **Dead gaps.** Footman card leaves two empty slots between RETREAT and SELECT (slot ids are pinned; see section 7).

Not clunky and kept: block height (20.1% of height at 412x915, 27.1% at 360x640, 29.1% at 320x568), 48 dp targets, safe-area inset math, ControlH scaling (`48 / scale`).

## 2. Visual hierarchy

Three tiers plus a destructive tier. Slot to tier is decided in `SlotStyle(id)` (`FirstMatchRuntime.cs`), nothing else changes.

| Tier | Slots | Look |
|---|---|---|
| P1 primary | GOLD, WOOD, STONE, BUILD, all TRAIN / HERO, ATTACK, UPGRADE, RESUME, CONFIRM (placing) | gradient `#2A383C` to `#1D282B`, border `#886E4D`, text `#FFF0CC`, 15 pt bold |
| P2 secondary | MOVE, SELECT, RALLY, ATTACK MOVE, tabs (ARMY>, WORKERS>), QUEUE, EXPLORE, hint text slot | gradient `#222F33` to `#192326`, border `#5C4A33`, text `#E6D8B8`, 14 pt bold |
| Armed or on | armed one-shot (MOVE, ATTACK, REPAIR, RALLY), BUILD while its sheet is open, SELECT ON, QUEUE ON | gradient `#A06A32` to `#7A4A1F`, 2 dp border `#EFBD71`, text white. Replaces `modeOnStyle` and `armedStyle` plus the four 3 px `armTexture` bars |
| Destructive rest | STOP, RETREAT, CANCEL, DISMISS, TEAR DOWN (DEMOLISH) | calm: fill `#241F21`, border `#7A4036`, text `#F0B3A3`, 14 pt bold. No red fill |
| Destructive confirm | CONFIRM DISMISS, CONFIRM DEMOLISH only | the one place for strong red: gradient `#7A2E27` to `#5A211C`, border `#D9705F`, text white. A tap here destroys something, so it is the loudest control while it is armed |
| Disabled or cannot afford | unaffordable BUILD, locked slots, `systemButtonStyle` uses | fill `#182326`, border `#3B3326`, text `#8A8470` (same as AI-182 disabled) |

STOP is used often in a fight, so it keeps a tinted border and warm text (findable by shape and text, not by colour alone) but does not shout.

## 3. Button style (IMGUI)

- **Rounded 9-slice textures, generated at runtime** like `Solid()`: `Tile(top, bottom, border, radius)` makes a 16x16 `Texture2D` (point filter, clamp): 1 px border, vertical gradient between two fills, corner pixels at radius 2 made transparent, plus a 1 px lighter top highlight (`#34464B`) for the raised look. Assign to `GUIStyle.normal.background` with `border = new RectOffset(4,4,4,4)`. Hover, `active` (pressed) variants: border `#EFBD71`, fill 8% lighter. One texture per tier, built once in `EnsureHudStyles`. Visual corner radius is about 3 dp, which matches the build panel's 4 dp.
- **Font:** keep `FirstMatchHud.FontUnits` as the floor (14 at scale >= 1, `ceil(14/scale)` below, so 14 dp effective). P1 15 pt, P2 14 pt, always bold. Never below 14 dp on a button.
- **Labels:** title case on screen, one line where it fits. Do the transform only at draw time in `DrawCard` (`Pretty(label)`: lowercase everything after the first letter of each word, keep digits and parentheses; `\n` between words becomes a space when the single line fits `style.CalcSize(...).x <= rect.width - 8`, else stay two lines). `FirstMatchCommandCard.Label` and the `AI087_CARD` log stay upper-case, so fixtures and pins do not change. Examples: "Attack move" (one line at 98 dp wide), "Train peasant" stays two lines on 4 columns.
- **Cost line on train and hero buttons (P1):** second line shows the price ("50g", "460g 80w") in regular 14 pt `#D4C7AF`. Cost comes from `FirstMatchTroops.GoldCost / UnitWood`. A missing resource is tinted `#FFA78C` (number kept), as in AI-182. The button stays tappable and toasts the shortfall (existing path).
- **Icons:** none on the 4 column grid in Phase 2 (a 24 dp icon leaves about 60 dp for text at 98 dp wide, too tight at 360). Optional later: a 20 dp KindArt icon on TRAIN buttons when the card is 3 or 1 columns wide.
- **Pressed state:** `active` style border gold, text white; `GUI.Button` already provides it. Armed state is persistent, pressed is momentary.

## 4. Selection panel

Strip height stays `StripH = max(62, ControlH)`. Layout units (420 wide at scale 1):

```
[ Idle chip 72 ] 6 [ Selection panel (flex) ] 6 [ Minimap 88 ]
```

- **Idle chip:** two stacked texts, "Idle" 14 pt `#D4C7AF` and the count 22 pt bold `#EFBD71`; count 0 renders `#8A8470` and uses the disabled tier. Same tap (`SelectIdleWorker`). Width 76 -> 72.
- **Selection panel:** frame 1 dp `#C69B68` (gold, matches the build panel), fill gradient `#263237` to `#182326`, radius 3, padding 5.
- **Portrait plate (always shown):** 48x48 at 412 (44x44 at width <= 360 so the text keeps room): fill `#142226`, 1 dp border `#886E4D`, the sprite from `presentation.Portrait(unit)` (already called today; fall back to `FirstMatchKindArt.Build(FirstMatchSheet.ArtKind(race, kind), palette, 0)` with the same `ScaleToFit`, point filter as the build panel), a 4 dp team strip along the bottom (Human `#2D547B`, Orc `#713C36`). Remove the `7.6 * font` condition in `FirstMatchHud.Compute`; the text column shrinks instead and `FitLabel` handles it. A group shows the kind with the most members and a gold "x3" badge (14 pt bold `#EFBD71`, black 1 px shadow) at the lower right.
- **Name line:** 16 pt bold `#FFF0CC`, title case, no "#id" (the id is dropped first today under `NoId`; show it only when it is the only text that fits). A group reads "3 Peasants" (existing `FirstMatchSelection.Counts`).
- **Stat line:** 14 pt `#D4C7AF`, "HP 96 · DMG 12 · ARM 2" (middle dot). Use the line AI-189 ships (`PanelLine2`); this proposal only changes colour, size and position, not the text. `FitLabel` shrinks to the 9 pt `MinFit` floor today; set the floor for this line to 12 and fall back to the AI-146 `shorter` string ("HP 96") when it would go lower. For a group, line 2 is the total HP "HP 240/300 · Idle" or the status ("Gathering", "Moving"); replace the desktop hint "Right-click: move" with `FirstMatchHud.EmptySelection`-style `Say()` wording, which already switches Tap/Click.
- **HP bar:** 5 dp tall under the stat line, full text-column width, 1 dp `#64543C` border, `#0C1214` back. Fill by ratio: > 50% `#58B05A`, 25 to 50% `#E0B040`, < 25% `#D9705F` (the HP numbers are also shown, so no colour-only signal).
- **Deselect:** drop the brick-red 48 dp block. Draw a 20 pt "x" (`#A9A28F`, hover `#FFF0CC`) at the panel's top right, 30x26 visible. The **hit rect stays 48x48** (`l.Deselect`, unchanged), anchored to the same top-right corner and extending down and left over the panel padding. Only the pressed state turns it red-tinted (`#F0B3A3`). Net: the most-tapped control is calm and the touch target does not shrink.
- **Hero and building extras:** `HeroLine` (Lv, XP) and `HallStatus` append to line 2 as today. At 412 they can exceed one line; if `CalcSize` > width, drop to `shorter`. Do not add a third text line (strip height is fixed).
- **Minimap:** 88 wide (was 96), no "MAP" caption; thumbnail fills the frame inset 3 dp, 1 dp `#C69B68` border, camera dot unchanged. Keeps the tap-to-pan hit rect (`MinimapMap`) at the whole 88 x StripH panel (at least 48 dp both ways).

## 5. Spacing and frame

- **Bottom block frame:** replace the all-round brass frame with fill `#182326` at 0.97 alpha and a single 2 dp top rule `#C69B68`, plus a 1 dp `#64543C` line under it (the other three sides touch the screen edge or the safe area). The top bar keeps its current `DrawFrame` until a later restyle (out of scope; note the mismatch).
- **Margins:** outer `Margin` 8 (unchanged), `BottomMargin` 12 -> 10, `Gap` 4 -> 6 (4 on screens shorter than 600 dp so 320x568 stays under 30%). Strip-to-grid gap 6, row gap 6, column gap 6.
- **Pieces:** strip items and card slots each get their own 1 dp border (no double borders). The panel has 5 dp inner padding.
- **Height budget** (`margin 8 + strip + gap + 2 x ControlH + gap + bottom 10`, computed from `HudLayout.Compute` rules):

| Screen | Now | Proposed | Limit |
|---|---|---|---|
| 320x568 | 29.1% | 28.8% (gap 4) | 30% |
| 360x640 | 27.1% | 27.3% | 30% |
| 390x844 | 21.3% | 21.5% | 30% |
| 412x915 | 20.1% | 20.4% | 30% |
| 420x740 | 25.1% | 25.4% | 30% |

  320x480 and other very short screens already exceed 30% today (35%); not made worse.
- **Safe area:** `InsetB` is added to `Bottom.height` as today; the block fill extends under the inset, buttons sit above it. Left and right insets shift `cx` and `cw` as today. No change.

## 6. Constraints checklist (acceptance targets)

- Bottom block <= 30% of height at 320x568, 360x640, 412x915 (table above; verify with `AI087_CARD` log which prints `BottomPixels`).
- Every tappable rect >= 48 dp (`ControlH`, minimap, Idle chip, Deselect hit rect).
- No clipped text at 320, 360, 412 wide for: "3 Peasants", "TOWN HALL", "Footman" with "HP 96 · DMG 12 · ARM 2", hero with Lv/XP, "Confirm demolish", "Attack move", "Upgrade level 2", locked tile text. Check by reading `FitLabel`/`FitSize` results (no label at `MinFit` 9 unless `shorter` was used).
- Text >= 14 dp on buttons; >= 12 dp on the shrunken stat line only after the `shorter` fallback fails.
- Contrast: `#FFF0CC` on `#2A383C` > 9:1, `#F0B3A3` on `#241F21` > 8:1, `#8A8470` on `#182326` about 4.6:1 (disabled, allowed lower), `#D4C7AF` on `#263237` > 7:1.
- Landscape (1280x720): same layout rules; the block is 100% wide, so cards get wide. Cap card width at 140 dp and centre the grid? Not needed: keep current full-width behaviour; only restyle. Verify no overlap with the build panel (docked right).

## 7. Out of scope or needs a decision

- **No slot reorder.** DISMISS stays next to SELECT because slot ids and positions are pinned by `AI087_CARD` and fixtures. The calmer rest state removes most of the mis-tap harm. If the player still hits it by accident (Playtester scenario below), a follow-up could swap DISMISS and SELECT; that is a fixture re-pin.
- The empty gaps on the Footman card stay (pinned).
- Top bar restyle, hero card (AI-189), build panel and sheet frames are not part of this card.
- A real font (Cinzel for names) is optional and depends on the AI-182 font provenance work.

## 8. Before and after

Before (`.tmp/ai190/workers-412.png`): thick orange frames round four boxes; 8 identical teal slabs in caps; red STOP, DISMISS and X dominate; no portrait; "Right-click: move".

After (`.tmp/ai190/mockup.png`, four scenarios, 412 and 360): one gold top rule; dark rounded tiles with thin warm borders in three weights; Build glows gold only when armed or open; Stop and Dismiss have dim red borders and text; X is a small grey cross with a 48 dp hit rect; portrait plate with team strip and "x3"; name, "HP · DMG · ARM" line and a coloured HP bar; title-case labels; costs under the TRAIN names; bigger Idle count, no MAP caption; 6 dp gaps.

## 9. Implementation plan for Phase 2 (after AI-189 lands)

Files: `FirstMatchHud.cs` (margins, gap, minimap 88, idle 72, portrait rule, `Deselect` unchanged), `FirstMatchRuntime.cs` (`EnsureHudStyles`: tier textures and styles; `DrawFrame` bottom variant `DrawBottomFrame`; `DrawSelection`; `DrawMinimap` caption removal; `DrawCard` + `SlotStyle` + `Pretty`; Idle chip), `FirstMatchCommandCard.cs` (cost line for train buttons only if the card label can carry it; otherwise a draw-time suffix in `DrawCard`). Labels, slot ids and `AI087_CARD` output do not change. Layout tests: update `HudLayout` geometry mirrors in `unity/scripts/menu-geometry.mjs` only for the lobby (unaffected); any HUD geometry script needs the new `Gap`, `BottomMargin`.

## Acceptance scenario for the Playtester

Profile: frozen Web build, 412x915 and 360x640, portrait, zoom 1, normal entry (PLAY, no save). State which layer (emulation or phone).
1. Select 3 Peasants by the WORKERS group button. Measure: block height / screen height <= 30%; every button >= 48 dp tall and wide; panel shows portrait, "3 Peasants", HP line, bar; no truncation with ellipsis or hard clip.
2. Tap X (deselect) 10 times in a row from a select/deselect loop using the bottom-right corner of the panel and 4 dp beyond its visible glyph: 10 of 10 deselect.
3. With 3 Peasants selected, tap SELECT 10 times at its centre: 0 DISMISS or STOP activations. Tap DISMISS once: label changes to "Confirm dismiss" in strong red; wait 3 s: it reverts; confirm only on a second tap.
4. Select the Footman: line 2 shows HP, DMG, ARM (AI-189 text) un-clipped at 360; HP bar colour matches the ratio.
5. Select the Town Hall: TRAIN buttons show names plus costs; with gold below a cost, the number is tinted and the tap toasts the shortfall.
6. Arm MOVE: button shows gold border and fill; arming BUILD opens the panel and BUILD stays gold while open.
7. Repeat 1 and 5 at 320x568 and at 1280x720 landscape (emulated). Grayscale capture: tiers and armed state still distinguishable.
8. Touch-to-feedback latency is not affected by this change (style only); if sampled, use the AI-024 budget and the same profile before and after.

## Exact next action

Wait for the coordinator's message that AI-189 has landed, then create a staging worktree from that commit and implement section 9, then capture the same four screens at 412x915 and 360x640 with `.tmp/ai190/shoot.mjs` and compare to this doc.
