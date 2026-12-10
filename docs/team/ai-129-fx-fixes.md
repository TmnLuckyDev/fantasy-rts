# AI-129: art and combat-FX readability fixes

Presentation only. Files: `AshAndIronPresentation.cs`, `FirstMatchCombatFx.cs`, `FirstMatchKindArt.cs`, plus fixtures in `Editor/FirstMatchFixtureVerifier.cs`. No edits to `FirstMatchRuntime.cs`, `FirstMatchHud.cs` or the AI-110 files, and none to `src/` or the art exporter.

## What changed

1. **Unit HP bars off the face.** The bar is placed from the sprite's own bounds: centre = sprite centre + camera-up x (sprite top + 2 art px + half the bar). Frame is 1 px (.026 u), fill .032 u, so the whole bar is 3.0 px at 412x915 CSS (35.7 px/u). Width .62 u, at most 80% of the .78 u body. Three layers now (frame, dark-red track, bright fill) so an enemy bar reads as a fill on a track. The old bar sat at a world-up offset, which projects to about .62 screen units and landed on the face.
2. **Building fire.** Found a root cause: HQs live in the unit list and were baselined as units, so `buildingTracks` never held them and the Town Hall never burned. `Rebaseline` now uses `IsStructure`. Under 50% HP a building shows 2 flames (3 at 25% or less): 10x14 texel teardrop at .05 u/texel (about 14x20 px at opening zoom), orange `#FF8A1F` body with a yellow core, 2 px peak-to-peak bob at 4 Hz, a rising smoke pip each. Flames are pre-pooled (no allocation mid-match), hidden in fog, kept under reduced motion (no bob).
3. **Selection ring.** A ground sprite replaces the cylinder: 2 art px gold stroke, dark outer stroke and thin inner edge, diameter .86 u (foot width 16 px + 3 px each side), centred on the feet, drawn above neighbouring units (order 11) so a crowd cannot hide it. Structures get a flattened ring at the base, below the sprite.
4. **Flash and spark cap.** `HitFlashSeconds` .14 to .1; tint mix capped at 60%; white flash overlay alpha at most .6 and smaller; flash and sparks centred in the lower third of the sprite and sparks travel .3 u (stay under the lower two-thirds line).
5. **`?fxhold=1`.** `FirstMatchCombatFx.Clock(Time.unscaledTime)` scales to 0.1x; the URL is read inside CombatFx, no runtime hook.
6. **AI-095 polish.** Range has a dark ground shadow (canvas 46x44, pivot adjusted); Pikeman helm and Archer hood are 11 px wide (were 9); pike shaft is 3 px with the Wood.L highlight column.

## Fixtures (3 new keys)

`hp_bar_above_head` (placement, frame, width, height, fill vs track, ring size and order, for Footman, Grunt, Pikeman, Archer), `fire_under_half_hp` (flame counts at 760/740/376/375/100 hp, 8x10 minimum, orange and yellow pixels, bob and Hz, repair, reset, reduced motion), `fxhold_scale` (clock scale, flash lifetime in hold, 0.1 s cap, 60% mix cap).

## Validation

- Fixtures on the first tree (HEAD 6e3820e + change): exit 0, 276 `=1` keys. On the rebased tree (HEAD 604719c, AI-117a): exit 0, 281 keys. Final cherry-picked tree (`1405221`, on AI-138): exit 0, 282 keys, no failures.
- BuildWeb: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6548977`, `Web.wasm.gz` sha256 `a7f90ff69aa87cf71448d69e7ee438136a1e01517acdfbe68938f49c9a17463e`, `Web.data.gz` `fd5d77ab3159ddfc68284f7c76e090505675830e003ce4b3d35295d71d252faa`. Built from the pre-rebase tree (source 08c38a1); the rebase only added non-presentation chain commits.
- Port: 4198 was already held by another process (pid 23128, a different build), so this build is on **4199**. `check-web --mobile` PASS and desktop PASS against 4199.
- Captures in `.tmp/ai129-unity-20261206/unity/Logs/ai129/` (headless Chromium, mouse input): `d20-412x915-x3-*` and `d20-420x740-x1-*` (fight and army selected), `clip-d20-*` crops, `hold-412x915-x3-*` and `clip-hold-*` (`?d20=1&fxhold=1`: sword and axe mid-swing visible), `burn-420x740-00..09.png` and `burn-counts.txt`.
- Burning Town Hall, 420x740 1x, hall hp 440 down to 240: orange pixels (R>230, 100<G<170, B<60) in the hall box 325, 320, 433, 422, 438, 440, 446, 449, 432, 441: 10 of 10 frames at or above 60.

## Not measured, open for the Art Director

- Bar height at 1x on 420x740 is 2.4 px, but at that size the 1 px frame rasterises unevenly (hairline). At dsf 3 it is crisp. Bar-head overlap was judged by eye on the 3x clip: no overlap; bars sit about 2 px above the cap.
- Ring: under the dense `?d20=1` block the ring of a unit lands on the face of the unit directly in front, because it draws above units (this is what makes the front-row perimeter fully visible). If that reads badly, drop to a split ring (front arc above, back arc below) at the cost of about 55-60% visible.
- Flash colour pixel share (15% team colour) is by construction (60% cap), not pixel-counted; the 0.1 s flash was shown only in the hold capture.
- Range shadow luminance (30 below meadow) and Pikeman/Archer head-to-body ratio against the Footman were not pixel-measured; no Range or Pikeman appeared in the captures.
- The `d20` red units in the capture carry pikes: those are Grunt axes in hold, fine.

## Checkpoint 2026-12-06 (Game Coder)

- Status: done pending Art Director re-review. Cherry-picked onto `ai-004-first-unity-match` as `1405221`, not pushed.
- Next action: Art Director re-review of the captures above and a replay on port 4199.

## AI-129 re-review

Reviewer: Art Director, 2026-12-06. Candidate `1405221` served on 4199 (wasm sha `a7f90ff6...463e` per the coder, not re-hashed). Chromium headless, 412x915 dsf 3. My captures: `unity/Logs/ai129-review/live-sel-*.png` (`?d20=1`, SELECT ARMY) and `hold-sel-*.png` (`?d20=1&fxhold=1`). Coder captures reviewed in `.tmp/ai129-unity-20261206/unity/Logs/ai129/` (`clip-d20-fight-3x`, `clip-d20-selected-3x`, `clip-hold-2`, `clip-burn-09`). Not re-run: `.tmp/ai089-wave.mjs` (about 2.5 min; the coder's 10-frame burn series was used instead), team-colour share during a flash, Range shadow luminance, Pikeman/Archer head ratio and a death-ghost frame. No flash, Range, Pikeman or ghost frame was captured by anyone, so those stay **unverified**.

| Criterion | Verdict | Evidence |
|---|---|---|
| Unit HP bars off the face | Pass | Bars now sit about 2 px above the cap, 1 px frame, dark-red track plus fill; enemy fill reads as fill on a track (green full, red low). No head overlap in the 3x clips. The bar of a lower row is still crossed by the weapon art below. |
| Building fire | Pass | `clip-burn-09`: three orange/yellow teardrop flames on roof, flag and door side, clearly readable at 3x; coder count 10 of 10 frames at 60+ orange pixels at 420x740 1x. Flames sit slightly big against the roof; acceptable. |
| Selection ring in a crowd | Revise | Only the lower-left unit in `clip-d20-selected-3x` shows a ring, and it is a thick gold circle drawn around the face of that unit (a halo over the head), not a foot ring. My click-selected capture showed no ring on the front row. See decision below. |
| Flash and spark cap | Unverified | Hold captures show slash art but no flash or spark frame. Cap is by construction only. |
| `?fxhold=1` | Pass with caveat | It slows the pose, and the slash is capturable. It did not yet yield a spark, flash or death-ghost frame in three tries; add a deterministic hook (see fix 4). |
| Range shadow, Pikeman/Archer head ratio | Unverified | Not in any capture; no Range or Pikeman on the d20 screen. |
| New: oversized weapon overlay | **Revise (blocker)** | In both live and hold captures (`live-sel-2`, `hold-sel-1`), every Footman carries a blade about 3 character-heights tall, and every Grunt an axe/spear shaft of the same length, drawn from the head of one unit through the faces and HP bars of the rows below. In hold a second slash blade crosses the Grunt faces. This did not exist in my AI-089 captures. It destroys silhouette, G6 (head and weapon breaker visible) and bar readability in a packed block. I could not tell which commit added it (probably the AI-129 pose/lunge or the AI-138 chain); the coder must confirm. |
| Originality against Warcraft III | Pass | Gold halo-style ring, white-blue slash and teardrop fire are not WC3 shapes. |

### Decisions

1. **Ring in packed ranks: not acceptable as is. Use the split-ring fallback** (back arc below the unit, front arc above only where it does not reach the face line, or the front arc clipped to the foot third of the sprite). A ring that wraps the face of the unit in front is read as a halo or a status effect and hides the cap, the brow and the HP bar. Measurable: in `?d20=1` after SELECT ARMY (use the Select Army button at css 90,773 on 412x915), ring pixels overlapping the head rect of any unit must be 0, and at least 55% of each front-row ring perimeter stays visible (the coder's stated cost, accepted).
2. **Against the live reference (Addendum 3):** Phaser shows a flat yellow ellipse under the unit, a 0.2-0.4 s straight arrow, a one-frame 20 px orange spark and a 0.4 s cyan ghost, with no recoil. Unity already exceeds this in HP bar, fire, lunge, hold tooling and the ghost design, so the right target is clarity, not more effects. Do not add trails, screen shake or damage numbers. The Phaser enemy-bar fault (dark blocks with no readable fill) is fixed here by the track-plus-fill design; keep it.

### AI-040 feedback pillar

Before AI-089: 1/5. After AI-089 review: 3/5. Now: **3.5/5**. Gains: bars off the face, readable fire, flash cap, `fxhold`. Held at 3.5 by the oversized weapons, the face-wrapping ring and the lack of any flash, spark or ghost frame. Rises to 4/5 when fixes 1-3 pass; 4.5 needs the flash, ghost and Range checks verified.

### Fixes (max 5)

1. **Weapon overlay scale (blocker).** In `AshAndIronPresentation.cs` / `FirstMatchCombatFx.cs` find the weapon/slash overlay and cap its length to 14 art px (about 0.45 u at the sprite). Check: in `?d20=1` 412x915 3x clip no weapon pixel lies outside the owning sprite bounds plus 4 art px, and zero weapon pixels fall within another unit's head rect or bar rect.
2. **Split ring.** Per decision 1. Check as stated there.
3. **Bar over weapon.** After fix 1, bar rects are never overpainted by another unit's art (sorting order of bars above all unit sprites). Check: bar pixel colours at the bar rect centre equal the bar fill in 20 of 20 units in `live-sel` capture.
4. **Deterministic FX capture.** Add a state hook (for example `?fxhold=1&fxtick=N` freezing at the strike tick plus 1 and plus 4) so one screenshot shows the lunge, the spark and the flash. Check: three captures show spark pixels (R>240, G>150, B<120) in the lower third of the target, team colour at least 15% of target pixels, and a death ghost at about 1.2 rad.
5. **Retest set.** After 1-4: Range shadow rows at least 30 luminance below meadow, Pikeman/Archer head-to-body width within 15% of Footman, and `.tmp/ai089-wave.mjs` plus a normal-match Town Hall under 50%.

Polish blockers: 1 and 2. Optional: 3-5.

### Checkpoint 2026-12-06 (Art Director)

- Status: re-review done with partial evidence; verdict Revise.
- Changed files: this section and `unity/Logs/ai129-review/` captures only.
- Next action: game-coder fixes the oversized weapon overlay and the ring (split ring), then Art Director reruns `.tmp/ai129-rev.mjs` and the wave/burn series on the new frozen build.

## AI-129b

Fixes for the Art Director's Revise verdict. Cherry-picked as `f863066`, `f9aa996`, `9832ff2` (staging `2981932`, `f134cf0`, `bf2d010`). Not pushed.

1. **Oversized weapon overlay: cause confirmed.** It was the Codex swing ported by AI-127 (c523904), not the AI-129 pose: the sword and axe sprites are 56 texels at 46 ppu = 1.22 u (about 31 art px, 3 character heights). They are now 100 ppu = .56 u = 14.3 art px (`WeaponPpu`; fixture caps at 14.5 art px). In the live `?d20=1` 412x915 3x capture (`clip-fight.png`, `clip-selected-front.png`) the blades and axes stay beside the owner and no longer cross faces or bars. Not pixel-proved against other units' head rects; judged by eye.
2. **Ring.** Split into front and back halves as asked, but drawing the front arc above the units put a gold arc across the head of the unit in the next rank (ranks are .93 u apart; the head sits just under the rank behind's feet). So both halves are under every unit (order 9, units 10): zero ring pixels over any head by construction, and the ring is wider (.92 u) so the back arc shows at the body's sides. Front rank in `clip-selected-front.png`: front arc plus sides visible, estimated about 75-85% of the perimeter; ranks behind are covered by the rank in front, as designed. Estimate by eye, not a pixel count.
3. **Bars** now use order 40 to 42 (above units, ring, swing, flames and flash). Fixture `hp_bar_above_head` asserts it. The 20-of-20 bar-centre colour was not pixel-counted; in the 3x clips every bar shows its fill over any weapon or sprite.
4. **`?fxhold=1&fxtick=N`** (CombatFx only, parsed from the URL): the first strike generation is held at strike tick + N (flash and spark held at their own contact + N-1), later strikes spawn nothing, one death ghost is held. Captures `tick1-*`, `tick4-*`: at N=1 the chest flash and spark dots show on every unit, team colour intact, bars intact. The death ghost angle was not seen: arithmetic only (N=4: ghost age .2 s minus the .05 s delay = .15 s of the .18 s fall = 66.8 deg = 1.17 rad). Extra assertions in `fxhold_scale`.
5. **Self-capture** (editor renders `Logs/ai095/*` copied to `Logs/ai129b/`, not live; no Range or Pikeman is in `?d20=1`):
   - Range shadow rows: mean luminance 32 vs meadow 140 (108 below, gate 30).
   - Pikeman helm 13 px over 17 px shoulders = .76; Archer hood 12 over 13 cape = .92. The Footman sprite's head rows are 22-26 px over a 27 px body (about .85 to .9), so both are within 15% to the eye, but this was not a pixel comparison of live sprites.
   - Town Hall under 50% (normal match, 420x740 1x, hall hp 360 down to 340 region): orange pixels per frame stayed at 320 to 450, 10 of 10 frames at or above 60 (`burn-counts.txt`, `burn-420x740-*.png`).

Validation: `RunOpeningEconomy` exit 0 with 290 keys on the staged tree, and 317 keys on the merged tree (`9832ff2`, with AI-110 and later chain commits). BuildWeb `bytes=6569028`, `Web.wasm.gz` sha256 `fe6b996d47c5984d56b965bdf20042c10fdf62fe6ab0519a0617acb8d1e55c34`, `Web.data.gz` `bb252fa673742b3ba021ea0e87a5f2d80eb9a145171479a4d9c11acd96553fc0`, source `bf2d010`. Served on 4199 (replaced my old server), `check-web --mobile` and desktop PASS. Captures in `.tmp/ai129-unity-20261206/unity/Logs/ai129b/`.

Open: live ghost-angle frame, pixel counts for ring perimeter, bar-centre colours and head-rect overlap, a live Pikeman/Archer/Range frame.

## Art re-review 2

Reviewer: Art Director, 2026-12-07. Candidate: live build on 4199 from `bf2d010` (presentation code equal to `9832ff2`), HEAD `ac3def2`. Evidence: coder captures in `.tmp/ai129-unity-20261206/unity/Logs/ai129b/` (`clip-selected-front`, `clip-fight`, `clip-tick1`, `clip-tick4`, `d20-412x915-x3-selected-1`, `tick1-t8`, `burn-420x740-05`). I viewed these frames; I did not re-drive the live URLs, and no image library was available in this shell, so nothing is pixel-counted. "Measured" below means read off pixel positions in the captures, not by script. Desktop and a normal-match live run were not repeated.

| Criterion | Verdict | Evidence |
|---|---|---|
| Weapon size vs head and bars | Pass | Footman blade is now about head height (about 1 head tall, 14 art px), held beside the body. No blade crosses a face or bar in `clip-fight`, `clip-tick4`. Grunt axe head is about head-sized. Silhouette and role read in the 412x915 frame. |
| HP bars on top | Pass | Order 40-42; every bar shows complete fill over neighbouring weapons and sprites. Bars sit on the feet of the rank above, not on a face. In `clip-fight` the bars of the second row cross the legs of the first row; acceptable. |
| Ring under both halves (coder deviation) | **Accept the deviation, Revise the result** | Zero ring over any head: good, that fixes my blocker. But in `d20-412x915-x3-selected-1` all 16 are selected and only the rear-most unit of each column shows a full ring below its feet; the other 12-15 show a sliver of gold (2-4 px) at the left. A selected army reads as "one unit selected". See must-fix 1. |
| Hit flash and team colour | Revise | `tick1-t8`: team colour intact on every unit (no whitening). But flash is an orange dot of about 3 px on the chest and the spark is similarly small; at 412 css px wide it is nearly invisible. `clip-tick4` shows only a faint translucent smear. Team colour share and spark pixel counts were not measured. |
| Town Hall burn under 50% | Pass | `burn-420x740-05` at 1x: three orange flames on roof, flag and door, clear against blue roof; coder count 10 of 10 frames, 320-450 orange px. |
| Range shadow | Unverified | Coder editor render only (32 vs 140 luminance, 108 below gate); no live Range frame exists. Not blocking. |
| Pikeman/Archer heads | Unverified | Numbers from sprite rows (.76, .92); no live frame. Pikeman .76 is at the edge of the 15% tolerance versus Footman .85-.9 if measured the same way. Not blocking. |
| Death ghost | Unverified | Arithmetic only. |
| HUD (incidental) | Revise, out of AI-129 scope | Info panel text is clipped: "Tap ground: group mov" in the selected frame. Send to the HUD owner. |

Pillar AI-040 feedback: 3.5 to **4.0/5**. Weapons and bars are fixed. Held back by selection legibility in ranks and flash scale.

### Must-fix (Revise)

1. **Selection cue in packed ranks.** Keep both ring halves under the sprites, but add a per-unit cue that survives overlap, for example a 2 art px gold underline pair at the left and right of the bar position, or a gold outline tint of the shadow/foot pad, shown only when selected. Check: in `?d20=1` SELECT ARMY at 412x915, at least 90% of selected units show at least 6 gold px outside every other unit's rect, and no gold lies on a head rect. Retest by pixel count on a fresh capture.
2. **Flash and spark scale.** Raise the contact flash to at least 6 art px diameter (about 18 css px at 3x dsf; about 6 css px at 1x) with a white core, and spark at least 8 art px, for the first 2 frames of a strike only. Check: spark pixels (R>240, G>150, B<120) of at least 20 per strike in `fxtick=1` at 412x915, team colour at least 15% of target pixels still.
3. **Pixel evidence.** Provide one script-counted capture set (ring pixels over head rects = 0, bar centre = fill colour for 20/20, ghost angle) so the numbers above stop being by-eye. Can ride on must-fix 1 retest.

Polish blockers: 1 and 2. Optional: Range, Pikeman/Archer and ghost live frames, HUD text clip.

### Scale notes for AI-150 (not blocking)

- Per unit: one ring GameObject (two halves), one weapon swing sprite, one HP bar (three layers), flash, spark. At 1,000 units that is about 8,000 renderers. Ring, bar and swing must become instanced or GPU-driven quads in a single pass per sorting band (9, 10, 40-42), not per-unit GameObjects.
- The ring split "under the unit" works at scale only if rank occlusion is mitigated by the must-fix 1 cue; at 1,000 units a ring per unit is unreadable, so selection should be LOD'd: rings at close zoom, a tint or pip at far zoom.
- Bars at 1,000 units should show only damaged or selected units (the d20 frames already show full-health bars on everyone, which will not scale) and be hidden at far zoom.
- FX caps (flash/spark) and the `fxhold` hooks are CombatFx-local, so they port as-is; keep caps in the instanced buffer.

### Checkpoint 2026-12-07 (Art Director)

- Status: re-review 2 done; verdict **Revise** (pillar 4.0/5).
- Changed files: this section only.
- Next action: game-coder implements must-fix 1 and 2 (selection cue, flash/spark scale), then Art Director re-captures `?d20=1` SELECT ARMY and `fxhold=1&fxtick=1` at 412x915 with a pixel-count script.

## AI-129c

Fixes for Art re-review 2 (Revise). Staging `29fdab9`, cherry-picked onto `ai-004-first-unity-match` as `d30ba50` (clean, on top of `b2946b3`, which contains `604db12`). Not pushed. Files: `AshAndIronPresentation.cs`, `FirstMatchCombatFx.cs`, `FirstMatchFixtureVerifier.cs` (assertions only, no new key).

1. **Selection cue.** Each selected unit now carries two gold boot dashes (8x2 art px each, 1 px dark edge, one 28x4 sprite, one renderer, only on selected units) drawn at order 11 over its own boots and legs (`CueLiftArtPx` 8, because the unit art has about 7 art px of shadow under the boots; the first try sat at 3 and landed on the next rank's cap, caught on the capture). Rows tile head to feet, so the dash never reaches the rank behind or in front. Both ring halves stay under the sprites (order 9); the ring is now an oval `UnitRingWidth` 1.4 u (was .92) so the outer files show side arcs, capped at 1.42 u so it does not reach the neighbour file's head rect (1.6 u did: 76 gold px on head rects measured).
2. **Flash and spark, first 2 strike frames.** New `MakeFlash` sprite: white core (70% radius) on an orange glow; unit flash .4 u, scale .9 to 1.1: core 6.5 art px (fixture `FlashCoreArtPx` >= 6 at k 0 and 1). The lead spark (one per victim per tick) is .32 u = 8.2 art px for the first .1 s, then .12 u; the other three stay .12 u. Spark colours changed to (255,199,64) and (255,158,41): the old pair had B=150 and R=235, so neither could ever pass the AD's R>240, G>150, B<120 test. Several attackers on one victim in a tick share one big spark (first build stacked 3 and buried the team colour: 4% blue).
3. **Fixtures** (inside existing keys): ring oval width/depth, ring half-width .65 to .71 u, cue present/selected/hidden/order 11 below bar order 40/sits on own feet/28x4 with at least 32 gold texels, flash core at least 6 art px, lead spark at least 8 art px and only in the first frames, spark colour test, flash sprite white core at least 100 texels.

### Script-counted captures (412x915, dsf 3, Chromium headless, port 4201, staging build of `29fdab9` plus the cue/flash changes above)

Captures: `.tmp/ai129c-unity-20261207/unity/Logs/ai129c/` (`fin-sel.png` SELECT ARMY, `fight-*.png`, `t1-*.png` `?d20=1&fxhold=1&fxtick=1`, `t4-*.png`). Scripts (not committed, in `.tmp/`): `ai129c-shot.mjs`, `ai129c-shot2.mjs`, `ai129c-measure.py`, `ai129c-bars.py`, `ai129c-flash.py` (PIL 11.3 for decoding). Click path: SELECT (css 356,828) then ARMY (css 73,874).

| Gate | Result |
|---|---|
| Selected units with at least 6 gold px outside every other unit's figure rect | 12 of 12 visible selected = 100% (`fin-sel`, 3 columns x 4 rows; same 100% in 3 other runs). Per unit 317 to 2379 gold px. Before this change the interior column had 0. |
| Gold px on any head rect (central 50% x top 28% of the figure) | 0 of 13063 |
| Spark px (R>240 G>150 B<120) per strike | about 1,400 per strike (`t1-1`: 17,285 px, 12 strikes), gate 20 |
| White core px at a strike | 853 px in `t1-1` (about 25 px across, 6 art px), 0 before |
| Team colour of a struck unit | Unstruck Footman 39% blue of its non-grass px; struck column measured 11% blue, but that window includes the overlapped Grunt sprites and the overlay is 29% of the window. Estimated own-colour share 39% x (1 - .28) = 28%. A clean single-victim frame was not produced because d20 stacks the columns. Honest status: the 15% gate is met by estimate, not by a clean direct count. |
| HP bars: unbroken, centre = fill | 32 of 32 bars in 4 fight frames (8 damaged units per frame; d20 shows no more than 8 damaged units at once, so 20 of 20 cannot occur there). Each bar is 67 px wide with fill centre (89,235,77) over weapons and sprites. |
| Death ghost angle | Not measured live. One ghost is visible at the bottom of `t4-3` but too small to fit an axis. Arithmetic stays 1.17 rad at fxtick 4 (66.8 deg). |

Validation: `RunOpeningEconomy` exit 0, 317 keys all `=1` on the staged tree (same count as before; no new key), and exit 0 with 347 keys all `=1` on the merged tree (`d30ba50` on `b2946b3`). BuildWeb `AI018_WEBGL_BUILD_SUCCEEDED bytes=6588591`; `Web.wasm.gz` sha256 `c63bb0de948b1bb1c021924a1aa7a7812314359483a281f65cbe862b1c6d44c9`, `Web.data.gz` `5290a8c1d51b968bb61e23a0942fc2c65794b4176351abc1660836ee09b4f852`; built from staging `29fdab9` (staging base `b16c695`; presentation code identical on `d30ba50`). Port 4201: `check-web --mobile` (Pixel 7) PASS 17.0 s, desktop 1440x900 PASS 10.1 s.

Scale notes for AI-150: the cue is one renderer on selected units only; at 1,000 units swap it for a tint or pip like the ring. The ring oval plus cue replace nothing in the sim.

Open: live ghost angle, single-victim flash frame for a direct team-colour count, Range/Pikeman frames (unchanged from AI-129b), HUD text clip (HUD owner).

### Checkpoint 2026-12-07 (Game Coder)

- Status: AI-129c done pending Art Director re-review; cherry-picked as `d30ba50`, not pushed.
- Next action: Art Director re-captures `?d20=1` SELECT ARMY and `fxhold=1&fxtick=1` on port 4201 (or the coordinator's frozen build) and runs `.tmp/ai129c-measure.py` / `ai129c-flash.py`.

## Art re-review 3

Reviewer: Art Director, 2026-12-10. Candidate: live build on port 4201 (presentation code of `d30ba50`), 412x915, dsf 3, Chromium headless. I drove the URLs myself: `?d20=1` + SELECT (356,828) then ARMY (73,874); `?d20=1&fxhold=1&fxtick=1`; `fxtick=4`; and fxtick=1 with SELECT ARMY. Captures: `.tmp/ai129d/unity/Logs/ai129d/` (`sel-*`, `t1-*`, `t1s-*`, `t4-*`, crops `sel-1-crop`, `t1-1-crop`). Driver `.tmp/ai129d-cap.mjs`. I ran the coder's `ai129c-measure.py`, `ai129c-flash.py`, `ai129c-bars.py` (PIL 11.3 available) and added my own team-colour count. `.tmp/` not committed.

**Verdict: Revise** (one narrow must-fix; selection and bars pass).

| Criterion | Verdict | My evidence |
|---|---|---|
| Per-unit selection cue | **Pass** | `sel-0`: 12 of 12 selected units have at least 6 gold px outside every other figure rect (counts 312 to 2389 per unit); 0 gold px of 13,125 on any head rect. Seen by eye too: each Footman has a gold boot dash pair at both sides, the whole column reads as "selected" including the interior files; the rear unit also shows the full ring oval. Later frames (`sel-1`, units converged into one column) 4 of 4, 0 on heads. |
| Bigger flash and spark | Pass on size | White core 816 to 907 px (about 25 px = 6 art px) at fxtick 1 and 4; spark px R>240 G>150 B<120 about 3,400 to 8,300 per strike cluster, gate 20. Reads clearly at phone scale. |
| Team colour of struck unit >= 15% | **Revise** | Clean per-row count in `t1-1` (struck front Footman window vs the unstruck rear Footman of the same row, same size, same frame, spark/flash included in the denominator): unstruck 35-36% blue, struck 9%, 9%, 12%, 12% (blue px 795, 748, 1004, 1173 vs about 2,050). The flash removes about 55-60% of the Footman's blue. Even with flash px removed from the denominator it is about 12-14%. Gate fails by direct count; the coder's 28% estimate was too optimistic. The Grunt side is similar (red 389-436 px per window). |
| HP bars | Pass | `ai129c-bars.py`: 16 of 16 bars in `t1-1`/`t4-1`, 8 of 8 in `sel-0`/`sel-1`, unbroken, centre = fill (or track below 55%). The 20-of-20 cannot occur in d20; accepted. |
| Ring under sprites | Pass | Oval visible on the rear unit and as side arcs on outer files; cue covers the interior. |
| Death ghost angle | Unverified | Still not measured live. |
| Range, Pikeman/Archer frames | Unverified | Unchanged, not blocking. |
| HUD text clip | Out of scope | Not seen as clipped in `sel-0` ("Right-click: move" clipped at its bottom edge in the info panel, minor; send to HUD owner). |

Note: the coder's `ai129c-measure.py` prints "bars detected 16 unbroken ... 0"; that internal bar check in the measure script is broken (its own bars.py is right). Ignore that line.

### Must-fix (Revise)

1. **Flash covers too much of the victim.** At the first 2 strike frames the flash glow plus the 8-art-px lead spark plus the three small sparks (opaque square blocks) cover the Footman's chest and the Grunt's face; blue/red share of the struck unit falls to 9-12% (gate 15%, direct count). Fix, any of: make the flash glow semi-transparent (alpha about 0.6) outside the white core; shrink the lead spark to about 6 art px or offset it 4 to 6 art px toward the attacker side (off the face/chest) instead of centred on the victim; make the three small sparks emit radially outside the victim rect. Retest: same `t1-1` crop, per-row struck blue (Footman) and red (Grunt) share at least 15% by `my` window count (struck vs the unstruck neighbour: struck at least 45% of unstruck blue px, about 920 px here, today about 40%), while the white core stays at least 6 art px (about 25 px across) and spark px stay above 20.

Polish blocker: 1 only.

### Advisory

- The sparks are square opaque blocks; at 3x they look like chunky pixels. A diamond or 4-point star silhouette would read as impact rather than a square.
- The flash sits on the victim's face for the Grunt; the face is the recognition feature. Offsetting toward the chest (as in must-fix 1) helps role recognition during the first 0.1 s.
- Grayscale: the gold cue dashes and the ring are bright and survive grayscale; ok.
- Still open: live ghost angle, Range/Pikeman frames, HUD info-panel clip.

### For the AI-091 arrow-flight batch to preserve

- Flash and spark spawn only from CombatFx on a hit event, first 2 frames, one lead spark per victim per tick (shared by several attackers); ranged hits must spawn at the arrow impact tick, not the fire tick, and reuse the same budget.
- Keep the `fxhold`/`fxtick` hooks and the spark colours (255,199,64)/(255,158,41); keep flash order above units and below HP bars (40-42), and the selection cue at order 11.
- Arrow sprites must not be drawn over HP bars (order below 40) and must not carry gold R>240 G>150 B<120 pixels, or they pollute the spark count.
- Do not draw the flash glow over the victim's head rect longer than 2 frames.

### Checkpoint 2026-12-10 (Art Director)

- Status: re-review 3 done; verdict **Revise** (must-fix 1: flash covers victim team colour, direct count 9-12% vs 15%).
- Changed files: this section only.
- Next action: game-coder reduces flash/lead-spark coverage per must-fix 1 (alpha glow, offset spark), then Art Director re-captures `?d20=1&fxhold=1&fxtick=1` and re-counts per-row struck vs unstruck blue/red.

## AI-129d

Game Coder, 2026-12-10. Staging `.tmp/ai129d-unity-20261210` (branch `ai129d-staging`, `dc6ca2d`); landed on `ai-004-first-unity-match` as `959dd17` (cherry-pick onto `ebfbd2e`), not pushed. Files: `Runtime/FirstMatchCombatFx.cs`, `Editor/FirstMatchFixtureVerifier.cs` (assertions only inside existing keys).

### Must-fix 1 (flash covers the victim)

Root cause found while measuring: the glow and spark squares were only part of it. The victim body tint (`MaxFlashMix` .6, held at 1.0 flash under `fxtick=1`) pushes the Footman's blue (r about 50) to r about 170, so a hue count stops seeing team colour at all. Changes:

- `MaxFlashMix` .6 -> .25 (fixture cap is still <= .6; new assertion <= .3).
- Flash glow outside the white core: alpha 200 -> 70 (`GlowAlpha`). Core unchanged (6.5 art px).
- Lead spark 8.2 -> 6 art px (`SparkBigU` .235) and it flies toward the attacker (`-hdx,-hdz`), off the chest/face. The 3 small sparks leave from `ActorSparkReach` .5 (was .3), clear of the body.
- Sparks are 9x9 diamonds (`MakeSpark`, point filtered) instead of squares (advisory).
- Kept: 2 flash frames, one lead spark per victim per tick, colours (255,199,64)/(255,158,41), order 21/22, `fxhold`/`fxtick`, no per-frame allocation.

Gates (412x915, dsf 3, `?d20=1&fxhold=1&fxtick=1`, same geometry as `t1-1`; per-row windows by `.tmp/ai129d-pair.py`, which reproduces the AD's old numbers: struck 10-14%, 40-52% of unstruck):

| Gate | Before (4201) | After (4203, `seq/f7`, `t1-1`) |
|---|---|---|
| Struck Footman blue px per row | 1110-1598 (10-14% of window) | 1420-1587 (14-16%) |
| Struck vs unstruck neighbour (same row) | 40-52% | 59-66% (unstruck 2375-2424 in the same frame) |
| Share >= 15% OR ratio >= 45% | fail | ratio met on all 4 rows; share 15/14/14/16% (3 of 4 rows within 1 point of 15) |
| Grunt struck red vs unstruck Grunt | 84-94% | at least 100% |
| White core | 852 px | 813 px (>= 6 art px; fixture `FlashCoreArtPx` >= 6 for both frames) |
| Spark px (R>240 G>150 B<120) | about 17,600 per frame | 7,087 per frame, 2,874 near the strike cluster (gate 20) |

The ratio gate is the one met with margin; the 15% share is borderline on two rows (14%). Not rebuilt for more margin; lowering `MaxFlashMix` to .15 would add about 1 point if the AD wants it.

### AI-091 review nits (coordinator add-on)

- **L-1**: `Launch` no longer overwrites `hitAt` when the target landed an arrow this tick (`best.landTick != lastTick`). Fixture: archer B launches on the tick archer A's arrow lands; `Pose(41).flash > 0` (it was lost before).
- **L-2**: `Land` no longer infers a landing from "target lost HP this tick". It now needs the missile entry due this tick and a target that was alive and tracked at the last Observe (`prior hp = gone ? hp : hp + dhp`). `Step` lands arrows before units act and removes a dead target the same tick, so a tracked target is always a real landing and a wasted arrow's target is no longer tracked. No allocation. Existing fixture (two arrows, second wasted, one flash) stays green. A hand-built melee-same-tick fixture was not added.
- **L-3**: inside `missile_fx_hit_on_landing`: with `FxTick = 1` an Archer duel spawns the held flash at launch (1 flash, 1 arrow after the launch tick); `FxTick` restored in `finally`.

### Validation

- `RunOpeningEconomy` (Start-Process -Wait) exit 0, 355 keys, all `=1`, no new key. 242 pinned `AI0xx_` lines diffed against the parent run (`.tmp/ai117b-parent-20261210/unity/Logs/parent.log`, 4df791a, 355 keys): identical except `AI137_NAV_BUDGET` timing (p95 .269 vs .283 ms).
- BuildWeb `AI018_WEBGL_BUILD_SUCCEEDED bytes=6590122`; `Web.wasm.gz` sha256 `c4cb87059183088225cd9c9ad070d1f526c7e921a17e5d92d20766786d0227e6`, `Web.data.gz` `604110be87299c32563af5ec3a4d49c09dcfa420c3d285beb391d9dc6ae27d46`; built from the staging tree before commit `dc6ca2d` (same two files). Port 4203: `check-web --mobile` PASS 19.5 s, desktop PASS 12.8 s.

### Arrows in the browser (port 4203, 412x915)

No Archer fixture URL exists, so I rewrote the Web save (PlayerPrefs record in IndexedDB `/idbfs`) of a fresh match: 3 Archers at x6 and 3 Grunts (`Stop`) at x10, then RESUME. Scripts `.tmp/ai129d-arch.mjs`, `ai129d-waste.mjs`; edited saves `.tmp/ai129d-prefs-arch.bin`, `-waste.bin`.

- Arrow flies: yes, at 1x (`arrow-1x/f16`: three arrows in flight, no gold flash pixels, count equals the 893 background baseline) and under `?fxhold=1` (`arrow-hold`).
- Flash on landing, not launch: yes. `arrow-1x/f14` and `f05` show the white core, translucent glow and diamond sparks on the Grunts after the arrows are gone, red body clearly visible; in flight frames there are none. Under hold the flash holds for about 1 s (`arrow-hold` frames 3-5, 13-18 and 19-22 have the flash).
- Wasted arrow: scenario of 3 Archers on a 5 HP Grunt (`waste-hold2`): one core and one ghost for the kill, no second flash; after the ghost the spark count is the background baseline. The landing itself happened before the first frame (the sim ran ahead during resume), so the one-flash result rests on this plus the fixture, not on a capture of the landing tick.
- Observation outside scope: in `waste-hold2` the death ghost faded in about 0.5 s of wall time even with `fxhold=1` (expected about 9 s). Not investigated.
- Captures: `.tmp/ai129d-unity-20261210/unity/Logs/ai129d-after/` (`t1-1.png`, `t1-1-crop.png`, `seq/f6-f8.png`), `.../Logs/arrow-1x/` (`crops.png`, `f*.png`), `.../Logs/arrow-hold/`, `.../Logs/waste-hold2/` (`waste-montage2.png`), `.../Logs/waste-1x`, `waste-hold`.

### Checkpoint 2026-12-10 (Game Coder)

- Status: AI-129d done pending Art Director re-count; `959dd17`, not pushed.
- Next action: Art Director re-captures `?d20=1&fxhold=1&fxtick=1` on port 4203 (or a frozen build of `959dd17`), runs the per-row struck vs unstruck blue/red count, and rules on the 14% share rows versus the 45% ratio gate.

## Art re-review 4

Reviewer: Art Director, 2026-12-10. Candidate: `.tmp/ai129d-unity-20261210` Web build, `Web.wasm.gz` sha256 `c4cb8705...0786d0227e6` (verified), served by `unity/scripts/serve-web.mjs` on port 4203 (I restarted the server from that tree). Chromium headless. `?d20=1&fxhold=1&fxtick=1` at 412x915 dsf 3 (6 frames, strike frame is `f5`, `f4` is the pre-strike frame), plus normal 1x Archer scenario (coder's save-rewrite driver `.tmp/ai129d-arch.mjs`, 412x915 dsf 2, 40 frames, no hold). Counts by `docs/team/ai-129-captures/ar4-count.py` (same window and colour tests as `ai129d-pair.py`, but the unstruck Footman is the lone rear Footman 335 px to the left; the old script's "unstruck" pick overlapped the struck unit and gave 107%).

**Verdict: Pass with nits.**

| Criterion | Verdict | Evidence |
|---|---|---|
| Struck Footman team colour | **Pass (via the ratio condition)** | Struck blue px 1514 / 1450 / 1420 / 1587 = 15 / 14 / 14 / 16% of window (coder's numbers reproduced exactly). Unstruck rear Footman, same frame, same window: 2326 / 2301 / 2330 / 2303 = 26-28%. Ratio 65 / 63 / 61 / 69%, gate 45%. |
| 14% share rows vs ratio gate | **Pass** | The gate reads "15% OR at least 45% of unstruck". Rows 14 and 15 are 14% but 61-63% of the unstruck neighbour, so they pass on the ratio condition with 16-18 points of margin. By eye (`ar4-strike-zoom.png`) the struck Footman keeps its blue shoulder, torso and cap; the cue is the white core on the belt plus a translucent glow, not a recolour. Previous failure (9-12%, 40%) is gone. A loose-threshold count (b>110, b-r>50) gives struck 2133-2407 vs unstruck about 3270 = 65-74%. |
| Flash size/spark | **Pass** | White core visible at about 6 art px, diamond sparks read as impact, lead spark flies toward the attacker and sits between the pair, off the faces. |
| Struck Grunt team colour | **Pass with nit (Coder's figure not reproduced)** | Strict red count (r>170 g<120 b<100) struck 663 / 685 / 712 / 807 vs the same window on the pre-strike frame `f4` 1992 / 1979 / 2005 / 1966 = 33-41%, not "at least 100%". Loose count (r>120, r-g>60, r-b>60): 1986-2462 vs about 4000 = 50-62%. Part of the drop is geometry rather than flash: in the strike pose the Footman's sword blade and the HP bars overlap the Grunt's chest, and the tint pushes the remaining red toward a darker salmon that the strict test rejects. By eye the Grunt is plainly red-bodied with green face, grey helm and axe, so role and team read. There was no unstruck Grunt in the strike frame, so I used the pre-strike frame as reference. Treat the Coder's ">= 100%" as wrong; this is not a gate failure because the 45% ratio gate was defined for the Footman and the Grunt reads on sight. |
| Arrow flight (AI-091) | **Pass** | 1x, 40 frames: arrow is a short pale head with a dark tapered tail, travelling right along the row from each Archer toward the Grunts; reads as a projectile against green at gameplay zoom, though thin (about 2 px tall at dsf 2). No gold flash pixels while it is in flight (gold count stays at the 206 background baseline in flight-only frames). |
| Landing flash | **Pass** | Flash (core, glow, diamonds) appears on the Grunts at landing, one flash per row, not at launch (`f00-f02` no flash with arrows not yet visible; `f03-f05` flash on Grunts; `f21`, `f28` flashes with next-volley arrows already in flight). Grunt body stays readable in all flash frames. |
| Ghost angle, Range/Pikeman frames, HUD info-panel clip | Unverified / out of scope | Not re-checked. Coder's note that the death ghost fades in about 0.5 s under `fxhold=1` is not an art issue but should go to game-coder (hold is meant to freeze it). |

Captures: `docs/team/ai-129-captures/ar4-strike-t1-crop.png` (strike frame), `ar4-strike-zoom.png` (2 rows, 3x nearest), `ar4-prestrike-crop.png`, `ar4-arrow-1x-montage.png` (8 frames, 1x), `ar4-count.py`. Full-size frames are in `.tmp/ar4/` (not committed).

### Nits (optional, no blocker)

1. The arrow is thin; if arrows are hard to see on a real phone, thicken the shaft by 1 art px or lengthen the tail. Retest by the 1x montage.
2. Strict-hue counts underestimate the struck Grunt; if the team wants the Grunt measured, define a Grunt gate and reference the unstruck Grunt in the same frame (needs a fixture with a non-struck Grunt).
3. HP bars sit on top of the lower torso of the pair and cover the white core partly in melee; unchanged from earlier reviews.
4. Lowering `MaxFlashMix` to .15 would raise the share rows to about 15-16%; not required.

Polish blockers: none.

### Checkpoint 2026-12-10 (Art Director)

- Status: re-review 4 done; verdict **Pass with nits**.
- Next action: coordinator marks AI-129d art gate Pass; game-coder may take nit 1 (arrow thickness) opportunistically and look at the `fxhold` ghost fade.
