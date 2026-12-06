# AI-089 Combat animations and hit feedback (Unity, presentation only)

Owner: Game Coder. Scope: the combat part of AI-045. Simulation untouched; nothing is written to `MatchState`.

## Design

`Runtime/FirstMatchCombatFx.cs` (new) holds all effects. `AshAndIronPresentation` owns one instance, applies a per-entity `CombatPose` to the painted sprite only (never the selection ring) and draws HP bars.

- **Derived events.** The sim strike callback carries only the attacker id, so `Observe(state, now)` runs once per tick after `Step` (one hook line in `FirstMatchRuntime.Tick`). A strike is a unit whose `cooldown` equals its kind's full `CooldownTicks` while the tracked previous cooldown differs (the sim sets it only on the strike tick). The victim is the in-reach enemy whose HP dropped (lowest separation, then lower id); a tracked entity that left the lists is a death. A fixture proves derived strikes equal the sim callbacks.
- **Parity with Phaser (battle.ts `paintEffects`).** Hit spark burst 230 ms with a ~100 ms white flash; death: the unit sprite rotates to 1.4 rad over 180 ms and fades linearly over 950 ms (a per-id death ghost, because `RenderUnits` destroys the view the same frame); no corpse for Human and Orc (Undead only: `FirstMatchCombatFx.UndeadCorpses`, 34 s, covered by a fixture); buildings have no damaged art, show fire under 50% HP and fire plus an ash scorch when destroyed; HP bars (new in Unity, shown only on damaged completed actors).
- **Arrows** (AI-086 D-086-01). Start on the strike tick, fly `max(2, ceil(dist/24))` ticks (`ArrowTicks`, smallest n >= 2 with 9n^2 >= 16 d2), arc, and the spark and hit flash play on arrival. The sim HP drops on the strike tick (accepted lead until AI-091). Ready for `FirstMatchTroops.IsRanged`; Pikeman and Archer still use the blade sprite (AI-095).
- **Improvements, not parity** (Phaser has none): a short lunge toward the target with light squash and stretch, timed so it starts on the strike tick and reaches contact one tick later, then recovers by 240 ms (Archers recoil slightly); a knockback jiggle on the victim; building hit shake. Damage numbers are not added (Phaser has none).
- **Budget.** Pools: 128 effect items and 48 ground items, created lazily, recycled oldest first. Steady state allocates 0 bytes (fixture-measured around `Observe` plus `Update`). `ReducedMotion` (static, no UI setting yet) drops lunge, jiggle, shake, fall and fire.
- Effects sit above units but are small and brief; flashes are tints plus a 0.1 s spark blob, so team colour and selection rings stay readable.

## Fixtures (keys appended to `AI004_OPENING_FIXTURES_SUCCEEDED`)

`combat_fx_pool_no_alloc`, `attack_anim_timed_to_strike`, `death_fx_then_corpse`, `fx_sim_state_unchanged` (sim JSON identical with and without FX, every tick for 300 ticks).

## Checkpoint 2026-12-05

- Status: Done pending playtest. Commit on top of `66d67f1`: see report. 197 keys green after rebase onto HEAD (AI-075, AI-099 included).
- Web build `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6483860`; `Web.wasm.gz` sha256 `e03a47906ad1f7f03c357e3654ef676618f6adbeeb86bb01cace2b177973a58a`, `Web.data.gz` `48833f82f0b77f12fdd2297ac51e58070f20dc8f97952004a68be94612e68941`. Served on 4190, `check-web --mobile` PASS.
- Captures: `unity/Logs/ai089/d20-00..59.png` in the staging worktree (D20 20v20 fight via `?d20=1`, 420x740 at 1x, clip x60 y290 200x110; headless Chromium, mouse not used). Headless screenshots take ~0.5 s each, so frames show sparks, flashes, HP bars and fallen Grunts but are not pinned to single ticks; exact timing is proven by the fixtures.
- Open: no real-device check; no reduced-motion UI; Archer visual untested in a normal match (no Archer button yet).
- Stutter note: views interpolate by `FirstMatchMotion` (position advances only while a unit walks; `advanceMotion` is false when paused). FX use `Time.unscaledTime`, so they animate smoothly between 50 ms ticks. Observed: a Footman lunge offset is added on the art child only, so it does not affect `TryGetRenderedPosition`.

## AI-089 Art review

Reviewer: Art Director, 2026-12-06. Frozen build source `5c5b097`, `Web.wasm.gz` sha256 `e03a4790...a58a` verified. Port 4190 (restarted once after it went down during the run). Playwright Chromium headless, 420x740 and 412x915, dsf 2 and 3. Captures in `unity/Logs/ai089-review/`: `d20-*-full-*.png`, `d20clip-*` and `montage-d20-412x915.png` (20v20, HP bars), `montage-d20-selected.png` (rings), `wave-412x915-00..25.png` and `montage-th-damage*.png` (normal match, Grunt vs Town Hall, tick 2140-3742). Drivers: `.tmp/ai089-review-*.mjs`, `.tmp/ai089-wave.mjs`.

### Capture limits (unverified items)

- Screenshots take 0.3-0.5 s, so 50 ms strike events and 100 ms flashes are caught only by chance. No lunge, spark burst, white flash or death ghost (rotate then fade) was seen in any frame. Those criteria are **unverified**; fixtures cover timing, not look.
- The normal-match 1v1 Footman vs Grunt was not obtained: the starting Footman had died before my first state sample (tick 2140), and TRAIN FOOTMAN did not yield a unit (gold 45). I saw only a Grunt against the Town Hall.
- On 420x740 the opening camera puts the 20v20 front and the HQ foot at or under the HUD edge; the wave capture was only usable at 412x915.

### Verdict per criterion

| Criterion | Verdict | Evidence |
|---|---|---|
| Team colour under tint/flash/sparks | Unverified for flashes; pass at rest | No flash frame caught. Resting blue and vermilion are clear in the 3x clips. |
| Selection rings visible | Revise | `montage-d20-selected.png`: the yellow ellipse shows only as a sliver under the front Footman row; units in front and the neighbouring rows hide it. Thin, low contrast against the meadow. |
| Lunge reads without jitter | Unverified | No lunge frame caught. |
| Death ghost rotate then fade | Unverified | No death caught on camera (Footman died off-sample). |
| HP bars placement, 20v20 clutter | Revise | Bars sit on the head/face line of every unit (`d20clip-412x915-*`): a 3-px black frame plus fill across the face and cap, wider than the body. In a 4x4 block the bars form a continuous black stripe across the faction cue (Footman cap, Grunt brow) on every unit, which breaks G6 for heads. Colours do read: green, amber, red. |
| Building fire readable | Revise (blocker for the criterion) | Town Hall at about 25% to under 5% HP (red bar, frames 09-16): no fire visible at all, only a few 1-2 px orange specks on the door in one frame. At mobile zoom fire is not readable. The building HP bar (over the roof band) is readable and well placed, but it is also the only damage cue. |
| Originality vs Warcraft III | Pass | Blue/white-sail castle, white-cap Footman, green-brow Grunt, thin 1-px-outline pixel style, no WC3 ring, bar or spark shapes. HP bar is generic. |

### AI-040 feedback pillar

Before: 1/5 (no selection, no hit flash, flat order disc). After: 3/5. Gained: HP bars on damaged actors, building bar, derived strikes and fixtures. Held back by: unconfirmed look of flash, lunge and death; ring weak in a crowd; fire unreadable; bars covering faces. A 4/5 needs the five fixes below and one footage pass.

### Top fixes (max 5)

1. **Move unit HP bars off the face (blocker).** `FirstMatchCombatFx.cs` / `AshAndIronPresentation.cs` bar draw: raise the bar to the top of the sprite plus 2 px, thin the frame to 1 px, width at most 80% of body width, with a 2-px gap so rows do not touch. Check: in the 412x915 `?d20=1` 3x clip, no bar pixel overlaps the cap or brow rows (zero overlap of bar rect with the head rect), bar height at most 3 px at 1x.
2. **Make building fire visible (blocker).** Same files: below 50% draw at least two flame sprites of at least 8x10 px (1x) in orange `#FF8A1F` with a yellow core, bobbing 2 px at about 4 Hz, on the roof and the door side, plus a dark smoke pip. Check: wave capture of a Town Hall at 25% HP shows at least 60 saturated orange pixels (R>230, 100<G<170, B<60) within the building box in 8 of 10 consecutive frames at 420x740, and fire is distinct in the grayscale capture.
3. **Strengthen the selection ring in a crowd.** Presentation selection ring: widen to the unit foot width plus 3 px, 2-px gold stroke with a dark outer stroke (AI-026 double stroke), sorted above neighbouring unit shadows (below sprite is fine, but not hidden by the unit in front). Check: `SELECT ARMY` in `?d20=1`, at least 70% of the ring perimeter visible on each front-row unit, ring luminance at least 40 above meadow in the grayscale capture (G5).
4. **Cap overlay effects on faction cues.** Hit flash tint at most 60% white and the spark blob confined to the lower 2/3 of the sprite (chest/arms), so cap, brow and tunic mass stay readable. Check: freeze a flash frame (set time scale to 0.05 or a debug hold) and count that team-colour pixels remain at least 15% of the sprite; flash lasts at most 0.1 s.
5. **Obtain verifying footage with a deterministic hook.** Add a debug URL flag (for example `?fxhold=1`) that slows presentation to 0.1x for FX only (`FirstMatchCombatFx.cs` `Time.unscaledTime` scale), so a 0.5 s screenshot spans a whole lunge, flash and death ghost. Check: three consecutive captures show lunge offset, spark and a rotated, partly transparent death ghost.

Polish blockers: 1 and 2. Optional: 3, 4 (should be done before sign-off of G5/G6), 5 (tooling).

### Checkpoint 2026-12-06 (Art Director)

- Status: review done with partial evidence; lunge, flash and death ghost unverified.
- Changed files: this section and `unity/Logs/ai089-review/` only. No code, backlog or checkpoint edits, no commit.
- Open: fixes 1-5; retest 1v1 Footman vs Grunt after fix 5.
- Next action: game-coder implements fixes 1 and 2 (and 5 if cheap), then Art Director reruns `.tmp/ai089-review-clip.mjs` and `.tmp/ai089-wave.mjs` on the new frozen build.

## Footman and Grunt weapon swings (Codex 964ab23, integrated by AI-127, 2026-12-06)

- **What landed.** Codex's sword and axe pass from `playtest/desktop-controls-20261205` (964ab23) is now on top of the landed AI-089 FX. The diff applied cleanly, because the Codex base and the landed `FirstMatchCombatFx.cs` were byte-identical. A Footman strike shows an original steel-and-brass sword and a Grunt strike an iron-headed axe. Both are drawn as pooled transient sprites at the wielder's rendered position. The weapon pivots at the grip, crosses the target direction at contact, follows through and fades. The swinger stays planted: the body lunge is dropped for Footman and Grunt only. Pikeman keeps the lunge and Archer keeps the recoil.
- **Timing.** This is unchanged from AI-089. The swing starts on the sim strike tick. The blade angle offset is 0 at `ContactSeconds` (one tick later), the same instant as the victim flash. The swing retires at `StrikeSeconds` (240 ms). Archer damage still lands on the strike tick (D-086-01), and the arrow flight is presentation only.
- **Lifecycle.** A swing retires early when the wielder is no longer tracked or visible, on `Reset`, or when `ReducedMotion` is set. The two weapon textures are made once per FX instance and destroyed in `Dispose`.
- **Fixtures.** `attack_anim_timed_to_strike` now asserts the planted Footman instead of the 0.38 lunge. The new key `melee_swing_timing` checks:
  - no swing before a strike, and one on the strike tick;
  - the blade crossing at contact together with the flash;
  - the sword back in the pool after the follow-through;
  - the Grunt axe, and that reset clears it;
  - no swing under reduced motion;
  - no swing for an Archer, whose damage still lands on the strike tick.
- **Still open.** These are carried by AI-129 and AI-046:
  - the opposite-side approach has not been captured;
  - no art review of the swing at gameplay zoom yet.
