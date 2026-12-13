# AI-182 Lobby and build panel art brief (Art Director, 2026-12-13)

Goal: Unity lobby and build panel read like the live TS game (`src/client/style.css`: `.lobby`, `.war-table`, `.faction`, `button.primary`) with fewer elements. Docs and candidate image only; no gameplay code touched. Unverified until a coder build is captured at 412x915 and 360x640 portrait and 1280x720 landscape.

## 1. Lobby

**Background.** Use our own `public/ashford-diorama.webp` (1600x900, project asset). Candidates, converted with Playwright Chromium:
- Full: `.tmp/ai182/ashford-diorama.png` (3.3 MB; coder copies to `unity/Assets/AshAndIron/Resources/AshAndIron/Lobby/ashford-diorama.png`, import: point filter OFF/bilinear, no mipmaps, max size 2048, compression on; asset must stay under about 1.2 MB in build).
- Portrait: `.tmp/ai182/ashford-diorama-portrait.png` (506x900 centre crop = river, bridge, hills). Both castles fall outside a 9:16 crop, so portrait shows the river/bridge only. Accept: the panel covers the lower 60%, and the top 35% shows mountains and trees. Optional later: a second portrait crop at x=0 for the Human castle (not required).
- Draw: scale to cover the screen (aspect fill), landscape anchor centre 42% vertically (as CSS `center 42% / cover`), portrait use the portrait PNG anchored centre. Then overlay `#142523` at alpha 0.04 at top rising to 0.70 at bottom (vertical gradient), plus a vignette of `#142528` alpha 0.58 at corners. Fallback colour `#344B39`.

**Title.** Cinzel (SIL OFL, bundle under `Resources/AshAndIron/Fonts`, record provenance) or Georgia-like bold serif fallback. "Ash" and "Iron" in `#FFF0CC`, the "&" in `#EFBD71` at 75% size. Two lines, as the TS lobby: "Ash &" / "Iron". Drop shadow 0 3 dp `#223133`, then a soft dark glow. Size: portrait 56 dp (40 dp at width 360), landscape 72 dp. Tag above: "FIVE FACTIONS. ONE BATTLEFIELD." must NOT be used (we have two); use "TWO FACTIONS. ONE BATTLEFIELD." 12 dp bold, `#F1CB8C`, letter-spaced 0.17 em, uppercase. Small gold diamond ornament under the title, rules `#D2A963`, 1 dp.

**Panel ("war table").** Width min(100% - 32 dp, 420 dp), centred horizontally. Portrait: bottom-anchored at 24 dp margin, never above the title. Landscape: vertically centred, title above it. Fill vertical gradient `#263237` to `#182326` at alpha 0.97. Border 1 dp `#C69B68`, inner inset line 4 dp inside `#19272B`, then 1 dp `#64543C`. Radius 6 dp (draw with 9-slice, or square if IMGUI). Padding 16 dp. Shadow: 24 dp soft black alpha 0.5. Header "Game lobby" Georgia bold 20 dp `#FFF0CC`; right side status dot + text is dropped (no online mode yet).

**Faction cards.** 2 columns, gap 10 dp, each at least 72 dp tall. Order: Human left, Orc right (matches the existing `SelectPlayer(race)`). Left: 40x40 dp icon (existing reference-art HQ or unit portrait, point filter). Name Georgia bold 17 dp `#FFF0CC`; trait 13 dp `#D4C7AF`, max 2 lines.
- Human: "Valorian Crown", trait "Flexible infantry. Moderate mobility." Fill gradient `#2D547B` to `#232F41`.
- Orc: "Bloodfang Horde", trait "Fast attacks. Shorter ranged reach." Fill gradient `#713C36` to `#362B31`.
- Selected: 2 dp gold `#EFBD71` outline inside the card plus a small gold check mark top-right (not by colour alone). Unselected: 1 dp `#886E4D` border, text at 75% opacity.
- At width 360 or less, keep 2 columns and drop trait to one line (`Flexible infantry`, `Fast attacks`).

**Buttons (top to bottom, 48 dp min height, 10 dp gap).**
1. **Play now** (full width, 56 dp): gradient `#F8D894` to `#CE9452`, border `#E8BD76`, text `#20190F` bold 18 dp. Maps to `Play(now)`; when `HasSave`, the row becomes a 2-up: **Resume** (primary, `Resume(now)`) and **New match** (secondary, `Play(now)` with the existing replace confirm).
2. **Difficulty**: a 3-segment control Easy / Normal / Hard (48 dp), selected segment gold border plus `#2A3A3E` fill, maps to `SelectDifficulty`.
3. **Map** and **Match settings**, side by side (2 columns): map toggle (`ToggleMap`, label "Map: First Land") and settings (`OpenSettings`, `MenuLabel`). On landscape and portrait alike.
4. **Back to match** (only when `CanReturn`), full width, secondary.
Secondary button: gradient `#2A383C` to `#1D282B`, border `#886E4D`, text `#FCF0D3` 16 dp; pressed: border `#EFBD71`. Disabled: text `#8A8470`.
Drop from the TS lobby: Find opponent, Play with a friend, Join, Game wiki. "How to play" is optional; add only if a help sheet exists. Footer line 12 dp `#E0CFB0` with shadow: "Solo vs computer · First Land · Custom match rules". A one-line message area (13 dp, error `#FFA78C`) sits under the buttons.

Contrast: `#FCF0D3` on `#1D282B` is above 12:1; `#D4C7AF` on faction fills above 5:1; `#20190F` on `#CE9452` above 7:1. All text 13 dp or larger (14 dp is preferred for trait; use 14 where the card allows).

**Landscape.** Same panel at 420 dp wide, centred; title above. If height under 560 dp, shrink title to 48 dp and make the card height 64 dp. Background full PNG.

## 2. Build panel

**Position.** Docked bottom-right in landscape (width min(440 dp, 45% screen), as the TS panel). Portrait: full width minus 8 dp margins, bottom edge sitting directly on top of the command bar, height at most 45% of screen height (so about 380 dp at 839 dp, 290 dp at 640 dp). No dim overlay; the map stays visible and tappable.

**Frame.** Fill `#1B272B` alpha 0.96, border 1 dp `#C69B68`, radius 4 dp. Padding 6 dp, tile gap 6 dp. No title bar and no CLOSE bar.

**Grid.** Portrait 2 columns, landscape 3 columns. Tile min height 56 dp (48 dp touch), up to 64 dp. With 6 tiles: portrait 3 rows (about 200 dp), landscape 2 rows. Keep the grid scrollable (vertical) if more roles appear later (Stables, Harbor, Settlement).

**Tile layout.** Left icon 32x32 dp (existing building reference art, point filter, 4 dp inset), centred vertically. Right: line 1 name, bold 15 dp `#FFF0CC`; line 2 cost, 13 dp `#D4C7AF`, in the form "90 wood · 45 stone" (omit a zero cost; use the existing resource names; middle dot separator). Tile fill gradient `#2A383C` to `#1D282B`, border 1 dp `#886E4D`.

**States.**
- Affordable: as above. Pressed: border `#EFBD71`.
- Cannot afford: do NOT show a red badge. Keep the tile at full brightness but tint only the short resource that is missing: `#FFA78C` on that part of the cost line (the text keeps its number, so it is not colour-only). Tile stays tappable and shows a notice toast "Need N more wood" (existing notice path).
- Locked (tier or requirement): grey the tile (icon at 40% saturation, alpha 0.55, name `#A9A28F`, cost `#8A8470`), add line 3 "Requires Town Hall Level 2" 12 dp `#A9A28F` (this wording matches the TS game). Tap shows the same text as a notice. Tile height grows to 64 dp for the third line.

**Order.** Fixed order matching the TS game and `BuildRoles`: Barracks, Farm, Range (Archery Range), Smithy (Blacksmith), Tower (Guard Tower), Wall (Stone Wall). Use the faction's own names via `FirstMatchRaces.Kind`; unlocked first within each row is NOT reordered, locked tiles keep their slot so memory does not shift.

**Close.** The command-bar Build button toggles the panel (highlight it gold `#8B5A2B` while open, as TS). A tap outside the panel on the map closes it with no placement. Picking a tile closes the panel and arms placement (existing). Back/Escape closes it. Drop the CLOSE bar (`l.Close`) from `SheetKind.Build`.

## 3. Style rules
- Keep our look: chunky pixel art (point filter, no smoothing on icons), saturated team colour (Human blue `#2D547B`, Orc red `#713C36`), gold `#EFBD71` / dark `#182326` framing.
- Only our diorama, our reference-art icons and our colours; Cinzel is OFL, fonts need provenance in the asset log. No third-party faction art, logos, or UI layouts. Text names are our own (Valorian Crown, Bloodfang Horde).
- Team identity is never by colour alone: selection = outline + check; lock = text line; shortfall = number plus tint.
- Retest after implementation: grayscale capture, 412x915, 360x640, 1280x720; targets 48 dp; text 13 dp or more at 4.5:1 or better; build panel at most 45% height.
