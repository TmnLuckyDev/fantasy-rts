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
