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
