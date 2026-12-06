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
