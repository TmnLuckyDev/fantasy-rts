# AI-017: Independent round review

**Owner:** Game Reviewer  
**Status:** In Progress; monetization evidence and AI-004 opening fixtures reviewed. Full Unity match and lifecycle review remain pending.  
**Dependency:** AI-015 draft; AI-004 validated diff for gameplay review.

## AI-015 monetization review

### Findings

- **No arithmetic errors found.** Recalculated the stated contribution formula and the 4 offer receipt rows. Results round to the draft's values: weak/base/strong contribution of -$3.20/$2.00/$5.72, with 25,002 and 8,738 buyers for the positive-contribution $50,000 break-even cases. The negative case correctly has no break-even.
- **Price-study threshold is too easy to overread.** At the stated minimum of five match completers per cell, 3 of 5 positive responses meets the 60% threshold. That is useful only as an exploratory reject/continue signal, not as evidence to select a launch price. Keep the explicit “not a forecast” qualification and require a larger follow-up sample before price approval. Also count completed sessions per cell, since 15 recruited participants split across three cells leaves no attrition allowance.
- **No fairness issue identified in the proposed models.** The recommended one-time unlock covers the full core game; the draft excludes competitive power, resources, visibility, matchmaking advantages and ad gates. Cosmetics are conditioned on preserving unit readability; optional solo content is not presented as launch scope.
- **Evidence boundaries are stated accurately.** The brief labels price, tax/refund/CAC/ops inputs as assumptions and says no participant, sales, contract, tax or store-console evidence exists. Its “strong” zero tax deduction case explains that tax may be added outside the modeled price rather than disappear. The footage requirements and claim-evidence gate defer Unity, device, save, performance, release and store claims pending proof.

### Source check

Checked the cited primary Apple and Google materials on 2026-12-01. Apple's 30% standard and 15% eligible-program commission statements match its published Developer Program and Small Business pages. Google's service-fee page supports the first-$1M 10% tier and billing-fee qualification; its 2026 rollout and tax pages support the draft's caveat that rates and tax handling vary by region, install status, program and seller arrangement. The brief does not present these as Ash & Iron's actual fees or tax treatment. Sources: [Google Play service fees](https://support.google.com/googleplay/android-developer/answer/112622), [Google Play tax rates](https://support.google.com/googleplay/android-developer/answer/138000), [Apple membership and commissions](https://developer.apple.com/programs/whats-included), [Apple Small Business Program](https://developer.apple.com/app-store/small-business-program/).

### Checks and remaining work

- Recomputed all scenario and price-sensitivity arithmetic from the displayed formula; no code or purchase-flow tests apply to this internal research draft.
- No study, Unity gameplay capture, device test, store-console eligibility check, accounting review or product approval has occurred. The draft correctly marks these as pending.
- Unity visual, save, touch and measured performance review awaits the later playable match integration; no full gameplay acceptance decision is made here.

## AI-004 opening fixture review

Reviewed commit `aa5f25a` against baseline `d2362d4`, AI-009 and AI-014. Scope is appropriately a rules-only opening checkpoint; this does not establish a playable match, end-to-end parity, persistence, touch behavior or device performance.

### Findings

- **High — cancel-last removes the queue head.** [FirstMatchEconomy.cs](../../unity/Assets/AshAndIron/Simulation/FirstMatchEconomy.cs#L181) uses `Queue.Dequeue()` and resets the shared recruitment progress. With two queued units, cancel-last therefore refunds the currently training head and discards its work instead of removing/refunding the newest unspawned unit as AI-009 requires. The current single-unit cancellation fixture cannot detect this. Replace or wrap the queue so its tail can be removed while retaining head progress; add a two-unit fixture, partially advance the head, cancel last, and assert head progress and its reservation remain while only the tail is refunded.
- **Medium — batched tick advancement drops production time.** [FirstMatchEconomy.cs](../../unity/Assets/AshAndIron/Simulation/FirstMatchEconomy.cs#L165) applies at most one completion and discards any `ticks` left after it. If the 20 Hz driver advances multiple simulation ticks in a frame, e.g. 200 ticks with two queued Footmen, only one spawns although the second should complete after the next 95 work ticks. Consume remaining ticks while respecting AI-009's rule that the next item starts on the following tick; add a batched-versus-one-tick-at-a-time equivalence fixture.
- **Medium — recruitment capacity cases are missing.** [FirstMatchFixtureVerifier.cs](../../unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs#L66) checks reservation and a zero-gold rejection, but AI-009 also requires a funded full-population rejection, a completed Farm raising the limit 10→20, and successful retry. `CompleteFarmForFixture` only increments the limit ([FirstMatchEconomy.cs](../../unity/Assets/AshAndIron/Simulation/FirstMatchEconomy.cs#L192)); it does not exercise Farm cost, construction completion or capacity grant. Add those isolated fixtures when implementing the Farm path; the current method is suitable only as test setup, not evidence that Farm rules work.

### Review limits

- Verified source and fixture expectations by inspection. I did not run Unity or edit game files, per task scope.
- Remaining parity work is substantial and already documented: map/placement, worker movement and gathering cadence, fog, combat, AI, headquarters result, save/reopen, normal Unity startup, touch feedback, stylized presentation and Pixel 3 measurements. The AI-004 commit does not claim these are implemented.

## Checkpoint

- **Assignment:** AI-017 / Game Reviewer.
- **Status:** In Progress; monetization and opening fixtures reviewed; broader match review remains pending.
- **Files changed:** `docs/team/ai-017-independent-round-review.md` only.
- **Decision:** AI-015 checks out with an exploratory-sample caution. Current AI-004 WIP covers queue-tail cancel and population/Farm cases; runtime actor validation/cargo and corrupt-save recovery are critical open issues, with the batching regression fixture also outstanding.
- **Exact next action:** Game Coder should address the current runtime blockers and add the batching equivalence fixture, then execute fixtures and startup/recovery checks in Unity.

## AI-004 targeted runtime re-review

Reviewed the current uncommitted rules/runtime changes by inspection only; no Unity run or game-file edits.

- **Queue/capacity correction coverage:** The current fixture now queues two Footmen, advances the head 40 ticks, cancels the tail and checks that the head retains 40 ticks and still needs 55 more to spawn. It also checks full-population rejection, Farm completion raising the cap, and successful retry. The tail-removal loop retains queue order and only clears recruitment progress when the queue had one item. The earlier queue-head and missing-capacity findings are addressed in this working tree, pending Unity fixture execution.
- **Medium — batching fix lacks a regression fixture.** `AdvanceRecruitment` now consumes leftover ticks through subsequent queue items, addressing the previous observed loss by inspection. The verifier has no batched-versus-single-step equivalence case. Add two queued units and assert `AdvanceRecruitment(id, 190)` matches 190 calls of `AdvanceRecruitment(id, 1)` for spawned count, queue length, reservations and remaining progress.
- **High — touch commands bypass actor-kind validation and discard carried cargo.** [FirstMatchRuntime.cs](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L119) sends Attack for any selected unit; [Issue](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L124) accepts any selected Human actor and any order. Thus a Peasant can attack and deal damage through `MoveTick`, and any unit can Gather. Reissuing Gather forcibly sets `cargo=0`, losing a carried load. AI-009 requires wrong-kind commands to reject without state changes and gather reissue to deliver an existing load first. Validate typed intents before mutation, preserve cargo on reissue, and test rejected worker attack/non-worker gather plus carried-load reissue.
- **High — corrupt backup can abort startup and save recovery can erase evidence.** [LoadSave](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L224) catches primary parse/validation failure, then parses `.previous` inside the catch without its own guard or structural validation. A malformed backup therefore escapes `Start` as an exception; when no backup exists it silently calls `NewMatch`, which saves over the invalid current file. Guard and validate both generations independently, retain invalid files for diagnosis, and show explicit recovery state before any new-match overwrite, as AI-009 requires.

### Current exact next action

Game Coder: add the batched-equivalence fixture, guard all input through typed actor/target validation while preserving cargo, and make current/previous save recovery independently validated and non-destructive; then execute the fixtures and startup/recovery checks in Unity.

## Final targeted verification

Current branch inspection confirms:

- **Queue equivalence: partially covered.** The fixture now advances two queued Footmen by 190 ticks and expects two spawns; `AdvanceRecruitment` consumes the remainder across queue items. It does not compare the result with 190 one-tick calls or assert queue, reservation and remaining-progress equivalence. Add that paired-state comparison to close the regression check.
- **Invalid actors and carried cargo: addressed in code.** `Issue` rejects Gather for non-workers and Attack for non-combat units/invalid targets; Gather no longer clears cargo, so the existing load can be delivered before the new resource is collected. No automated runtime-input fixture was added.
- **Current/backup corruption: addressed in code.** Both files go through guarded `TryReadSave` validation; a valid backup is restored while invalid current data is quarantined, and when neither is valid startup stays paused and requires explicit NEW after preserving the files. No corruption-path fixture or device recovery run was provided.

This is source and fixture inspection only. Hands-on touch, startup, save corruption/recovery, and Android behavior remain unverified; no Unity execution or code changes were made in this pass.

**Next action:** Add paired queue-state equivalence and save-recovery fixtures, then run them and the recovery flow in Unity/Android before closing these acceptance checks.

## AI-017 candidate spot-check at `4db36f9`
- **Scope/status:** Wrapped at the 92% quota checkpoint; inspected only `0a7d332..4db36f9` visibility, hidden-target, save integration, and the recorded AI-020/AI-021 candidate evidence.
- **Finding:** No new High blocker observed in this narrow source review: the Human fog mask is serialized, recomputed from current actors, hides non-visible enemies from taps/rendering, and rejects hidden direct attacks.
- **Fixture evidence:** The editor fixture covers the required `0 -> 2 -> 1` transition and hidden-target rejection; this is fixture/source evidence, not a played candidate result or reload assertion for the fog mask.
- **AI-020:** Its **Revise** conclusion is consistent with the supplied candidate-capture record: core Human battlefield identity passes, while HUD hierarchy and enemy/dynamic combat evidence remain incomplete.
- **AI-021:** The report still says the independent revised-build scouting retest is pending; its candidate test is therefore not ready/recorded as acceptance evidence.
- **Open gaps:** No browser or physical-device proof here for hidden-target behavior, save/reopen visibility continuity, touch input, dynamic Orc/combat presentation, or Pixel 3 performance.
- **Exact next action:** Run AI-021's frozen-candidate scouting scenario after a clean start and reload, recording the build SHA and proving hidden-HQ rejection before and after save/reopen.

## AI-013 resumed HUD/meadow source review

Reviewed the uncommitted `4db36f9` HUD/meadow delta by source inspection only. Scope was limited to the new HUD/presentation and its selection, camera, minimap, fog and save coexistence. No Unity or browser run was performed and no game file was edited.

### Findings

- **Medium — minimap taps do not center the requested ground point and can expose well beyond the authored map.** [FirstMatchRuntime.cs](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L405) converts the minimap point directly into the camera transform's `x/z`. The camera remains at `y=28` with a 68-degree tilt ([FirstMatchRuntime.cs](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L76)), so its screen center intersects the ground roughly 11.3 world units ahead of its transform. A tap intended for map `y=13`, for example, places the ground center near `y=24.3`, and a north-edge tap can center outside the 26-cell map. The `2..W/H-2` transform clamp also ignores the current 6–19 orthographic zoom and viewport footprint. This makes the new orientation control misleading and aggravates the already-recorded exposed-background edge. Recenter by solving the camera position whose center ray hits the requested ground point, then clamp the visible ground footprint; add default/min/max-zoom tests for center and four minimap corners.
- **Medium — the new selection/status HUD cannot inspect Barracks or Farm state.** World picking iterates only `state.units`, and `Find(selected)` also searches only that list ([FirstMatchRuntime.cs](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L145), [FirstMatchRuntime.cs](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L278)). Barracks and Farms live in `state.buildings`, although the presentation creates their selection rings and the minimap plots them. Consequently their ring, portrait/status, construction state and health are unreachable through normal input. If building selection is enabled, `MaxHp` currently falls back to 110 while completed Farm/Barracks health is 310/550, so the displayed fraction would also be false ([FirstMatchRuntime.cs](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L395), [FirstMatchRuntime.cs](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L421)). Search both actor collections for picking/selection and map structure maximum health explicitly; cover a building-under-construction and completed-building selection case.

### Verified boundaries and remaining checks

- No new High-severity source blocker was found in this bounded delta. The meadow change is a presentation-only tint. Minimap enemy dots retain the fog rule by drawing Orc actors only at visibility state `2`; no hidden enemy state is exposed by this code path.
- The expanded bottom HUD exclusion (`230 * HudScale`) matches the drawn panel extent, so world taps that begin on the new panel remain suppressed. Existing saves do not serialize camera or selection, and this delta does not alter authoritative match/save fields.
- These are source-observed failures, not played-build results. The temporary compile/build result was not reviewed as runtime evidence. Corrected HUD layout, minimap mouse/touch delivery, safe-area/accessibility behavior, save/reopen visibility continuity, dynamic Orc/combat visibility, and Pixel 3 performance remain evidence gaps. AI-020's HUD/dynamic-scene **Revise** and AI-021's pending revised-build retest therefore remain open; no accepted legacy deviation closes either finding above.

## Checkpoint — resumed HUD/meadow review

- **Assignment:** AI-017 / Game Reviewer.
- **Status:** In Progress; bounded source review complete, runtime/device acceptance pending.
- **Files changed:** `docs/team/ai-017-independent-round-review.md` only.
- **Checks/results:** Inspected the `4db36f9` delta in `AshAndIronPresentation.cs` and `FirstMatchRuntime.cs`, and cross-checked AI-020/AI-021 gates. Found two Medium interaction/status correctness issues and no new High blocker. Did not run Unity, a browser or a device.
- **Release impact:** Do not accept the HUD/minimap quality milestone yet. These issues do not change simulation or save schema and do not by themselves block preserving the Phaser/Render build, but the new mobile HUD claim remains unsupported until corrected and played.
- **Exact next action:** Game Coder should correct tilted-camera minimap centering and building selection/max-health reporting, then hand the rebuilt candidate to AI-020/AI-021 for one normal portrait touch retest covering minimap center/corners, worker/Footman/building selection, fog loss and save/reopen.

## 2026-12-04 — Unity runtime review: KA-02 combat (`aa17430..68635e5`) and AI-022 smooth movement (`68635e5..d264ea7`)

Reviewer: Game Reviewer (Opus). Source-only review of the committed SHAs via `git show`/`git diff`. The working tree, where AI-023 is editing `Runtime/`, was not used as evidence. Line numbers refer to `FirstMatchRuntime.cs` at `d264ea7` unless noted. Unity was not run by this reviewer.

### Findings (severity-ordered)

- **R17-U01 — High, observed by source trace, G-01: ridge fallback in `FirstMatchPath.NextStep` livelocks or teleports units, and the new fixture accepts the livelock.** `Simulation/FirstMatchPath.cs:13-17` replaces a blocked rock step with `(x, clamp(y,11,14))`. A unit at `(16,11)` moving to reachable grass `(20,5)` returns `(16,11)` every step and never arrives. Because `WillWalkContinuously` stays true, it animates in place forever. A unit at `(16,5)` moving to `(20,5)` jumps to `(16,11)`, six cells in one pace step, which AI-022 now renders as a 6-cell slide in 0.45 s. A normal tap on any north-east or south-east Orc-side cell from the Human base, for example Footman #5 to `(25,5)`, walks diagonally into column 16 and then stalls at `(16,11)`. `FirstMatchFixtureVerifier.cs:307` asserts `NextStep(16,11,20,5) == (16,11)` as "blocked ridge step preserves current cell". The logic predates AI-022, but AI-022 moved it into `Simulation/` and covered it with a fixture. Rules §Move requires arrival at a reachable destination, and AI-009 line 77 requires "legal arrival within a cell". Follow-up for the Coder: route through the passage, for example by targeting the nearest passage cell first or using BFS, and keep each step to one cell. Replace fixture line 307 with an arrival assertion for `(16,11)->(20,5)` and `(16,5)->(20,5)`. Retest the normal touch flow with a Footman sent to `(25,5)`.
- **R17-U02 — High, observed by source, G-01: Guard and Raid Grunts strike Footmen from up to 3.1 tiles.** In `CombatTick` (`:256`), `best=3.1f` is both the acquisition radius and the strike distance: `Strike` runs without a range check. AI-009 sets the melee reach at `range + target radius` (Grunt 23 + Footman 9 = 32 units, about 1 tile). Footmen must close to ≤ 1 tile (`MoveTick :250`), so the Orc guard gets about two free strikes on each approach. The behaviour predates KA-02, but KA-02 claims "deterministic melee" and changed this function without fixing it. Follow-up: keep the acquisition radius but require ≤ 1 tile (the same predicate as `MoveTick`) before calling `Strike`. Otherwise walk toward the target. Add a runtime-driven guard-range fixture.
- **R17-U03 — Medium, observed by source, G-01: the attack cooldown freezes while chasing.** `MoveTick :250` calls `AdvanceCooldown` only when the target is in range. Phaser uses an absolute `nextStrike = tick + cooldown` (`src/server/match.ts:1909`), so its cooldown elapses during pursuit. In Unity a Footman that strikes and then chases for 9 ticks still waits its full remaining cooldown after re-closing. The fixed-range duel fixture cannot detect this. Follow-up: decrement the cooldown every tick for every live combat unit, or store an absolute `nextStrikeTick`. Add a strike, step-away, re-close fixture.
- **R17-U04 — Medium, evidence gap: the melee and HQ fixtures test helper arithmetic, not runtime wiring.** `VerifyMeleeCadenceAndCasualty` (`Verifier :259`) re-implements the tick loop in the test, and `VerifyHeadquartersOutcomes` (`:277`) calls `ResolveOutcome(false,false)` directly. None of `Tick`, `MoveTick`, `Strike`, `RemoveAll`, `CheckResult`, the save after a result or the terminal `Issue`/`RESUME` guard runs in a fixture. The "tick 85", "simultaneous draw" and "terminal_reject" markers therefore certify `FirstMatchCombat` only. By inspection the runtime order is correct: intents are applied between ticks, units are processed in list/ID order, dead units are removed, then fog, then the result at the end of the tick, then `paused=true` stops the inner `while`. This remains unexecuted evidence. Follow-up: extract `Tick` into a `Simulation/` stepper, or add a fixture that drives the runtime state for one duel and one same-tick double-HQ loss. This overlaps the known paired queue-equivalence item.
- **R17-U05 — Medium, observed by source, G-01, predates this scope: AI decision cadence is off by one and skips tick 0.** `Tick :187-188` increments the tick before `if(tick%20==0) ThinkOrcs()`. The AI therefore decides inside step 20 using state from tick 19 and never thinks at tick 0. AI-009 §AI says "think on tick 0 and every 20 ticks"; §Tick applies AI intents due at N before step N+1. As a result, Peons #8-#10 stay idle for the first 20 ticks. Follow-up: run AI intents before `tick++` when `tick%20==0`, and add a fixture asserting the Peon gather orders after the first step.
- **R17-U06 — Medium, observed by source, predates this scope: idle units do not auto-strike, Move does not strike in passing, and Attack ignores the target becoming hidden.** `CombatTick` only runs for `Raid`/`Guard`. Idle and Move units never strike (AI-009 §Combat, line 52), and an Attack order keeps tracking a target that fog hides (line 45). Record these as approved deviations or schedule them.
- **R17-U07 — Low, presentation: retargeting causes a visible pop.** `RenderUnits :337` interpolates toward `NextStep(x,y,targetX,targetY)` using the retained `movement` counter. When the target changes mid-pace (a new Move, a moving Attack target, or a Gather leg switch where `targetX/Y` updates one tick after `WillWalkContinuously`), the preview direction changes at the same `progress`, and `FirstMatchMotion.Sample` assigns `rendered = desired` without smoothing. The sprite can jump up to about 0.9 of a cell. Diagonal previews also cut the rock corner at `(17,10)`. This is cosmetic and does not affect logical state.
- **R17-U08 — Low, saves: the outcome value is not validated, and a dead presentation field is persisted.** `MatchSaveStore.IsValid` accepts any `outcome` string. An unknown value freezes the match permanently because `CanAcceptGameplay` is false. It also does not check `outcome==""` against HQ presence. `MatchUnit.selected` (`:14`) is a serialized bool that is never read. Compatibility is otherwise sound: `outcomeReason` defaults to `""` in older JSON, `walking` is `[NonSerialized]`, and `revision` is unchanged. A terminal save keeps its outcome after reload because `Update` checks `outcome.Length==0` and the `RESUME`, `Issue` and HUD build/train/cancel paths are guarded.
- **R17-U09 — Low, carried over from earlier review: `Issue` accepts rock and resource destinations.** `:178` only clamps to `1..34/1..24`. AI-009's explore checkpoint requires rejecting a Move onto `(17,5)`. Combined with U01, this produces a permanent walking state.

### Status of previously open AI-017 findings (at `d264ea7`)

- **Minimap centering: partly resolved.** `CameraGroundForward=11.3` equals `28/tan(68°)`. For an orthographic camera this offset does not depend on zoom, so the tap now centers the requested ground point. Still present: neither `Pan` (`:479`) nor the minimap clamps the view half-extent, so the camera can show far beyond the authored map.
- **Barracks/Farm not selectable: still present.** `TryWorldTap` iterates only `state.units`, and `Find(selected)` searches only `state.units`.
- **`MaxHp` 110 fallback: still present** (`:460-461`). Barracks should be 550 and Farm 310. The bug cannot be reached until buildings become selectable.
- Committed `HEAD` (`26400d6`) leaves `Simulation/` unchanged and still contains `best=3.1f`, so U01, U02, U03 and U05 persist past this scope.

### Verified (source and artifacts)

- KA-02 arithmetic matches AI-009. `AdvanceCooldown` returns ready at cooldown 0, so hits land on ticks 1, 13, …, 85 (interval 12). Damage is `max(1, 15-3) = 12`, giving 94 → 82 after hit 1, 10 after hit 7 and −2 at tick 85. HQ armor 5 makes a Grunt hit 10. `ResolveOutcome` returns a draw for both HQs, victory and defeat otherwise. The outcome is resolved once at the end of the tick with reason `headquarters`. Only units that use population release it.
- AI-022 separation: `FirstMatchMotion` and `AshAndIronPresentation.UpdateEntity` only read `MatchUnit`; no presentation code writes `x/y/targetX/targetY`. The `walking` flag is derived simulation output and is `[NonSerialized]`. Selection by tapping the rendered feet only maps input to an intent, and the issued Attack uses the logical `nearest.x/y` and logical-cell fog. Tracks are cleared on NEW and on load and removed on death. Pause freezes `rendered`. Hidden actors snap and do not trail.
- Accumulator: `:142` `accumulator += min(dt, 0.2)` gives at most 4 ticks per frame at the 50 ms step. This matches `ai-024-measurement-budget.md` lines 26 and 60, and the line references there are still accurate at `d264ea7`. Frames longer than 200 ms lose simulated time, which the 5,940–6,060 per 300 s tick-stability metric is designed to detect. Pause zeroes the accumulator. A result sets `paused` inside the `while`, so no tick runs after the result tick.
- Artifact evidence, not re-run: `.tmp/ka02-unity-20261203/Logs/ka02-fixtures.log` and `unity/Logs/ai022-fixtures-final.log` both contain the full `AI004_OPENING_FIXTURES_SUCCEEDED` marker with all keys and `Exiting batchmode successfully now!`. The AI-022 log was produced in the shared `unity/` project at commit time, not in an isolated copy at `d264ea7`, so the log is not tied to a source hash.
- `git diff --check aa17430..d264ea7` flags trailing whitespace only in two Unity-generated `.meta` files (`FirstMatchMotion.cs.meta`, `FirstMatchPath.cs.meta`). This is harmless.

### Not verified / evidence gaps

- I did not run the Unity fixtures myself. No runtime-level fixture exists for the duel, same-tick draw, terminal reload or path arrival. No played Web or touch build of `68635e5` or `d264ea7` was reviewed. Pixel 3 frame pacing is unverified (AI-011/AI-016). Phaser/Render are untouched in this range, so `npm run check` was not needed.

### Release impact

Do not accept the KA-02/AI-022 slice as G-01 parity yet. U01 can stall a commanded unit in a normal touch match, and U02 skews the core Footman-versus-Grunt exchange. Neither breaks saves, Phaser/Render or purchase boundaries, and AI-022's presentation-only claim holds.

### Exact next action

The Coder fixes U01 (passage routing plus arrival fixture) and U02/U03 (strike-range predicate and cooldown elapsing during chase), with runtime-driven fixtures. The Architect then decides whether U05/U06 are scheduled or recorded as approved deviations in AI-009.

## AI-025 independent review (2026-12-04, Game Reviewer)

Scope: `471a9dd` (telemetry, hooks, D20 fixture, analysis script) and `28a5b47` (capture script, report). `FirstMatchRuntime.cs` reviewed via `git show 471a9dd:`; the `.tmp/ai036-unity-20261204` edit was not touched. Verdict: **Accept with conditions** (instrumentation and analysis are sound; no Blocker or High; four Medium/Low items to fix or record before the first Pixel 3 run).

### 1. Hand fixture recomputation (independent Python script, `chk.py` in scratch, does not reuse `analyze-measurement.mjs`)

Window 1.0 s to 11.0 s holds exactly the 20 intervals of the second `F` line (the 0.9 s frame ends before the window, the 11.53 s frame after it). Sum 760,100 us matches `at_ns`. Sorted: 10 x 33.3, 5 x 33.4, 3 x 36.7, 50.0, 100.0.
- p50 = rank 10 = **33.3** (confirmed). p95 = rank 19 = **50.0** (confirmed). p99 = rank ceil(19.8) = 20 = **100.0** (confirmed). Worst = **100.0** (confirmed).
- dTick 300 - 100 = 200 over T = 10.000 s: **confirmed**, tolerance max(2, 2) = 2.
- Density: 10 count lines in [1 s, 11 s]; the first 8 have visible 25 / engaged 12, the last two 19 / 9: **8/10 confirmed**.
- Also ran: `node --test unity/scripts/analyze-measurement.test.mjs` 6/6 pass; CLI on the fixture exits 1 (FAIL on p95 50 > 36.7), as expected.

### 2. Findings

**M-1 (Medium) `MeasurementTelemetry.cs:193` plus `analyze-measurement.mjs:36-66`: `telemetry.log` is appended across launches and never truncated; the analyzer merges launches.** `mono_ns` restarts at 0 per launch and the analyzer sorts all markers/frames/counts by `mono_ns` and de-duplicates identical lines. Failure scenario: RUN-COLD x3 or RUN-WARM pulled from the same `persistentDataPath` without deleting the file yields interleaved WINDOW_START/END from different launches (the pairing at line 119 then matches the wrong end), repeated `H` lines collapse, and the verdict is wrong or INVALID without a clear reason. The report does not tell operators to delete the file (or `pm clear`) before each run. Follow-up: truncate/rotate the log in `TryCreate`, or have the analyzer split on each `LAUNCH`/`H` line, and add a two-launch test.

**M-2 (Medium) `analyze-measurement.mjs:183,189-191`: the unintended-order gate is silently off unless `--expected-intents` is given.** Omitting it, or passing a non-integer (`Number.isInteger(NaN)` is false), leaves `intents.pass` undefined and the verdict can be PASS for a touch run. Also `Math.max(0, world - expected)` can never flag a lost intended tap, and a lost tap cancels an extra stray order. Failure scenario: a RUN-TOUCH report says PASS with 3 stray world orders. Follow-up: require the flag when `--scene m1` and the run claims touch evidence (exit 2 otherwise), reject non-numeric values, and report `world != expected` as a distinct warning.

**L-1 (Low) `analyze-measurement.mjs:153`: only whole 60 s slices are checked, and the tick-driven D20 window ends at 6,000 ticks, which in the committed real run was 299.945 s, so only 4 slices are checked.** This follows the AI-024 wording ("trailing partial slice is ignored") but a growing lag in the final ~60 s is checked only by the whole-window tolerance (+/-60 ticks). The ticks check is also relative (rate against actual span) rather than the literal 1,188-1,212 range (report decision 3); both are defensible, but record it as an accepted deviation. Follow-up: end the auto window at the later of 6,000 ticks and 300 s wall time, or have the Architect confirm the 4-slice behaviour in AI-024.

**L-2 (Low) `analyze-measurement.mjs:220,216-218` (exit codes).** The usage says exit 2 for unusable input, but a missing file or malformed `--frames` JSON throws and exits **1** (observed: `nonexist.log` gives ENOENT, exit 1), which a wrapper reads as a genuine FAIL. Unknown `--scene` values silently disable the density check (line 93). Follow-up: wrap input in try/catch with exit 2 and reject unknown scenes.

**L-3 (Low) `MeasurementTelemetry.cs:107,177-186`: `PollCommands` runs `File.Exists` once per wall second inside the gated window** (and `File.ReadAllText`/`Delete` when a command arrives). AI-024 counts everything inside the window, so this is a small measured cost on device. It is negligible next to a 33 ms frame but should be stated. Option: poll only when no window is open, plus on `end`.

**L-4 (Low, test gap).** The hand fixture has no frame interval that spans a PAUSE, no BACKGROUND/FOREGROUND pair and no multi-window log, so the spanning-frame exclusion (`:133`) and window pairing (`:119`) are untested. The PAUSE hold (`:103`) is exercised only with equal ticks. Follow-up: add fixture cases.

No finding on: nearest rank (`ceil(k*N/100)` by integer arithmetic, rank clamp OK), threshold equality on 0.1 ms units, tolerance `max(floor(0.2T), 2)` giving 60 at 300 s, 80 % density validity with the right denominator (simulated-second count lines inside the window), device quantization, or invalid-versus-fail separation (windows without end/timestamps/frames all land INVALID).

### 3. Runtime hooks and telemetry (read-only review)

- **No MatchState writes:** confirmed. `Frame`, `AfterTick`, `Strike`, `Intent` only read `state`/`camera`; `lastStrike` is telemetry-owned. `FirstMatchVisibility.At` is used read-only. No `Random`.
- **No per-frame Debug.Log:** confirmed. `Frame` only appends to a list; `Flush` (file IO plus chunked `Debug.Log`) runs at WINDOW_END, PAUSE, BACKGROUND, CYCLE_END, OUTCOME, LOAD_END and quit, not inside a gated window except for the one-per-second `File.Exists` (L-3). The flush at WINDOW_END happens before the present of the closing frame, so its hitch lies outside the window by the "ending present" rule.
- **Off for normal players:** confirmed. `TryCreate` returns null unless `AI025_TELEMETRY` (only set by `BuildAndroidRelease`, package id `.release`), `?telemetry=1`/`?d20=1`, or the `telemetry.on`/`d20.on` files. A Web user typing `?d20=1` gets the fixture, which skips all saves (`Save` guard) so it cannot damage a player save. Disabled cost is one null check.
- **`paused` property:** behaviour-neutral. The field initialiser still sets `pausedState = true`; the setter returns early when unchanged and otherwise only adds a marker. All eight uses (`Update` gate lines 164/167/169, input gates 182/201, `OnApplicationPause`, HUD toggle, `CheckResult`) read or write the same value. The first `paused=false` in `NewMatch`/`StartDensityFixture` emits a RESUME at launch, harmless (before any window). `telemetry` is assigned before the first set.
- Small notes: the intent `detail` for rejects is `reason=<rejectSeq>`, not the reason text (cosmetic). HUD intents that do not go through `Issue`/`Reject` (train, build) are not in the intent log; this does not affect the gated world-order count. `MeasureCommand` is a public method in all builds and a no-op when telemetry is null.

### 4. D20 driver: fixture-only judgment

Judged **fixture-only, acceptable**, with conditions. It runs only when `density` is true (`Tick` branch at the committed `Tick`, `Save` and `NewMatch` guards); it replaces `ThinkOrcs` only in that mode, is deterministic (pure function of state, ties by lowest id, no random), writes through the ordinary unit fields and leaves AI-009 combat, movement and fog untouched. Conditions: (a) label results "D20 stress profile with reinforcement", not "normal match" evidence, in every run report; M1 stays the normal-play proof. (b) The per-second re-target of 40 units and per-second spawns (new views, ids) make the load differ from 20 v 20 held without reinforcement; the reinforcement was unavoidable (melee clears 20 v 20 in about 30 s) and probably pessimistic for path and view churn, so it should not be used to claim a normal-play margin. (c) Raw `alive`/`visible`/`engaged` counts stay in the log, so the 80 % rule cannot be gamed; `engaged >= 10` is nearly guaranteed by constant re-targeting, so `visible` is the more informative gate. (d) Spawn cells (`SpawnHumanX - column`, `SpawnTopY + id % 4`) may stack units on one cell; not verified against occupancy rules. The Architect should confirm decision 1 as the report asks.

### Verified

Independent recomputation (section 1); `node --test unity/scripts/analyze-measurement.test.mjs` 6/6; CLI exit codes on a good and a missing file; source reading of `471a9dd` hooks, telemetry, fixture and build defines. `git diff` was not run for whitespace.

### Not verified / evidence gaps

Unity fixtures (`density_fixture`, `density_drive`, `telemetry_format`) not re-run; I rely on the report's marker. The committed real-run log `unity/Logs/ai025-d20-run1.log` is in an ignored directory and was not re-analysed. Perfetto SQL, `boot_ns`, `telemetry.cmd` on device and the release APK are untested (no device). All performance numbers remain Pending Pixel 3 (AI-011); the SwiftShader run proves nothing about the device.

### Release impact

None on Phaser, Render, saves or purchases. The instrumentation can support the first AI-011 baseline once M-1 and M-2 are handled; until then, do not accept a PASS verdict from a reused `telemetry.log` or from a touch run without `--expected-intents`.

### Exact next action

The Coder fixes M-1 (truncate or split `telemetry.log` per launch, with a two-launch test) and M-2 (make `--expected-intents` mandatory for touch runs, reject NaN) and L-2 (exit 2 on unusable input) in a small follow-up commit; the Architect records the L-1 slice behaviour and the D20 reinforcement labelling in AI-024/AI-025.

## 2026-12-04 — AI-036 review, commit `b101375` (Game Reviewer, Opus)

Scope: `git show b101375`, compared with the AI-009 rules (`ai-009-first-slice-rules.md` lines 32-33, 41-47, 51-52, 59 and 81), AI-035 §4-6, R17-U01..U09 and Phaser `src/server/match.ts` (lines 1014-1035, 1141-1155, 1316-1320, 1528-1571 and 1907-1909) and `src/shared/units.ts`. Line numbers refer to the files at `b101375`. This review is read-only. I re-ran nothing in Unity, because the staging worktree holds the frozen 4181 artifact.

**Verdict: Accept with follow-ups.** The extraction, the tick order and the fixes for U01, U02, U03, U05, U06a/b/c, U09, the hostile-building stop and the spawn offset are sound, and their fixtures would fail without the fixes. The candidate may proceed to the Playtester replay on 4181. AI-064 should fix A36-01, A36-02, A36-05 and A36-06 before rules sign-off, and record A36-04.

### Findings (severity-ordered)

- **R17-A36-01 — Medium, observed by source trace, not executed, G-01/G-04: a melee chaser ends on its target's cell.**
  - Cause: `FirstMatchCombat.InReach` (`FirstMatchCombat.cs:51-56`) gives reach 33 for Footman→Grunt and 32 for Grunt→Footman. Only orthogonal neighbours are in reach, because the diagonal is 45. `AttackTick` (`FirstMatchSimulation.cs:163-167`) and `RaidTick` (`:184`) walk toward `targetX/Y`, which is the target's own cell. `NextStep` (`FirstMatchPath.cs:46-55`) takes the direct diagonal at field distance 0, so the chaser steps *onto* the enemy and strikes at distance 0.
  - Scenario: Footman #5 at (26,11) is ordered to Attack Grunt #11 at (27,12). After its next pace step it stands on (27,12). A raider does the same to a diagonally adjacent Footman.
  - Rules context: AI-009 line 47 makes enemy units passable for routing, so passing through is legal. Stopping *inside* the target is not: Phaser closes to `range + radius - 4` (`match.ts:1577`) and never to the centre.
  - Impact: the two sprites overlap, a tap on that cell picks an ambiguous entity, and readability suffers. A related effect: an Idle Footman and a Guard Grunt that stand diagonally adjacent never fight, because neither is in reach and neither moves.
  - Coverage: `strike_reach`, `chase_cooldown` and `runtime_duel` only use orthogonal approaches.
  - **AI-064 fix:** in Attack and Raid pursuit, route to the nearest free cell from which `InReach` holds. Rank by path distance, then the lower `y`, then the lower `x`. Never route to the target cell itself; for example, pass `blocked = cell == target cell` to `NextStep`. Add a fixture: start diagonally (26,11) versus (27,12), assert the chaser never shares a cell with its target, and assert the first strike lands from an orthogonal cell. Run the same check for a raider.
- **R17-A36-05 — Low, observed by source, G-01 (new): Farm armour is 0 but AI-009 says 1.** `FirstMatchCombat.Armor` (`FirstMatchCombat.cs:70-75`) returns 0 for `Farm`/`Boar Farm`. AI-009 line 33 and `src/shared/units.ts:29` both give armour 1. Before AI-036 no code path could damage a building. Now `AutoTarget` (`FirstMatchSimulation.cs:201`) includes `s.buildings`, so a Footman or Grunt hits a Farm for 15 instead of 14. **AI-064 fix:** return 1 for `Farm` and `Boar Farm`. Add a fixture in which an idle Grunt next to a Ready Farm takes the Farm from 310 to 296 HP on its first strike.
- **R17-A36-06 — Low, observed by source, G-01 (newly reachable): spawning ignores live capacity.** `ProductionTick` (`:103-111`) spawns once the producer has run 95 ticks and a cell is free. AI-009 line 44 requires waiting "until a legal spawn and sufficient live capacity exist", and says "a lost farm can block spawning until capacity is available". Farms can now be destroyed (`:73-75`), so `used` can exceed the limit after a spawn. Scenario: 10 used plus 1 reserved with 20 capacity, the Farm dies, and the queued Footman still spawns, leaving 12/10. **AI-064 fix:**
  - Move `PopulationLimit` (`FirstMatchRuntime.cs:373`) into `FirstMatchSimulation`.
  - In `ProductionTick`, hold at 95 while `used + 1 > limit`.
  - Add a fixture: destroy the Farm with a queued unit at full capacity, then assert no spawn until capacity frees up.
- **R17-A36-02 — Low, observed by source, fog: an Attack reveals that a hidden target has died.**
  - Cause: `AttackTick :160` sets the order to Idle as soon as the target is missing or dead, before any visibility check. `WillWalk :238-239` has the same problem.
  - Scenario: the Footman's target walks into fog and dies there. The Footman stops at once instead of walking to the last seen cell, so the player learns about a death they could not see.
  - Phaser (`match.ts:1537-1548`) treats a missing target like a hidden one and advances to `lastTarget`.
  - **AI-064 fix:** if the target is missing, dead or hidden, walk to `targetX/Y` and become Idle on arrival. Become Idle at once only when the target died while visible. On the first tick of an Attack order the target is visible by construction, so checking the visibility of the last seen cell is enough. Add a fixture branch for "target killed while hidden".
- **R17-A36-04 — Low, observation, needs recording: the D20 density driver moved.** `Step :59` now runs `FirstMatchDensityFixture.Drive` before `tick++`, not at the new tick N+1. This is the same convention as the U05 fix, and the `density_*` keys are still in the green marker. However, the AI-025 recomputation in this file was made under the old order. **AI-064:** note the one-step shift in the AI-025/AI-036 report. If any recorded D20 tick values are quoted outside the fixtures, re-derive them.
- **R17-A36-07 — Low, evidence gap in the fixtures:**
  - `raid_gate` passes vacuously when no raid happens at all (`raidTick < 0`).
  - None of these new behaviours has a fixture: building destruction, reservation release, the builder going Idle and the `War Barracks complete.` notice gate.
  - **AI-064:** require `raidTick >= 1600` (the log shows 1601). Add one fixture: the Human Barracks has 2 queued and is destroyed. Assert `reserved` drops by 2, the bank is unchanged and the builder of a destroyed foundation becomes Idle. Also assert that a Step in which an Orc building completes produces no notice.
- **R17-A36-03 — Closed, no defect: the legacy `"Recruit"` order.** I ran `git log -S'"Recruit"'` over `unity/Assets`. It shows only `9643e21`, where the string appears in the `Tick` dispatch and nowhere as an assignment. No build ever wrote `order="Recruit"`, so no save can contain it, and removing `RecruitTick` is dead-code removal.

### Review points

1. **Purity and determinism: pass.**
   - `Step` keeps rule state in integers.
   - `Separation` uses `Math.Sqrt` of an integer only to rank targets. IEEE sqrt is correctly rounded, and ties fall back to ID order.
   - `Step` has no time or frame input.
   - The runtime only calls `Issue`/`Step` and reads `NextCell`/`WillWalk`. Telemetry and notices are callbacks.
   - The static BFS cache depends only on static terrain.
   - Actors run in list order, which is ascending ID in the runtime. Units killed earlier in the same tick are skipped.
2. **Tick order and save/restore: pass.**
   - Order inside `Step`: think or driver at `tick % 20 == 0` before `tick++`, then actors, unit removal, building removal with reservation release, production, walking flags, fog and the outcome. This matches AI-009 line 81 and the order in R17-U04.
   - Restoring at ticks 0/19/20/21 is sound: the schedule depends only on `tick`, the runtime saves after a Step at `tick % 20 == 0`, and the next Step performs that think.
   - Old saves taken at a think tick get a second think on resume. `ThinkOrcs` is idempotent: it only touches Idle Peons, has a `barr == null` gate, uses `gruntCount + reserved < 3`, and sets Guard and Raid only from Idle. So a one-time repeat is harmless.
   - The cooldown matches Phaser's absolute `nextStrike`: strikes at 1, 13, … with 12 ticks between them.
3. **Fixes and their fixtures: pass.** I read each `Verify*` at `b101375` and traced it against the code before the fix:
   - `ridge_arrival`: before the fix, the unit stalled at (16,11) or jumped six cells, so the one-cell and arrival checks would fail.
   - `strike_reach`: before the fix, a Guard struck from three cells.
   - `chase_cooldown`: before the fix, the second strike would come after tick 13.
   - `orc_think_tick0`: before the fix, the Peons were still Idle after step 1.
   - `idle_strike`, `stop_no_strike` and `move_strike`: before the fix, there were no hits. The tie case puts the higher ID first in the list, so it really tests the ID tie-break.
   - `attack_hidden_last_seen`: before the fix, the unit chased beyond x = 23.
   - `move_reject_blocked`: before the fix, the unit was clamped and accepted.
   - `move_hostile_hq_stop`: before the fix, the unit entered (30,13).
   - `spawn_offset`: before the fix, all three spawned at (10,9).
   - `runtime_duel` drives `Step` and closes the R17-U04 gap for the duel. It does not cover the double-HQ draw.
4. **No hidden-state leak: pass, except A36-02.**
   - The `blocked` predicate is only evaluated on neighbours of the mover. Those are always in fog state 2 (unit sight 5).
   - A Move to the hidden HQ is accepted as a Move, and an Attack on it is rejected.
   - The construction and delivery notices are gated on `team == 0` (`:90` and `:99`).
5. **Save compatibility: pass.**
   - `IsValid` (`MatchSaveStore.cs:118-140`) is unchanged and does not check order strings, so `"Stop"` loads. `revision` stays 1 and no fields were added.
   - Old saves with a Move to rock or a deposit, which earlier builds accepted, now end Idle next to the target: `NextStep` cannot enter an impassable goal, and the Move then becomes Idle. A unit standing on a deposit can step off, because `CanStep` only checks the destination.
   - In old Attack saves, `targetX/Y` holds the tap cell. It is overwritten on the first visible tick.
   - "Recruit": see A36-03.
6. **Side fixes compared with Phaser: pass, with A36-05 and A36-06.**
   - A destroyed `Ready` producer releases `reserved -= queued` with no refund. Phaser derives `reserved` from the queues of live buildings (`match.ts:1141-1155`), and AI-009 line 44 states the same.
   - A builder whose site is gone becomes Idle. In Phaser, `work` → `nextConstruction` → `resetOrders` (`match.ts:1316-1320` and `1024-1035`) has the same effect when no build queue exists.
   - Population cap: the runtime cap is derived from Ready Farms, so a lost Farm lowers it. This is correct, apart from the spawn gate in A36-06.
7. **Changed path assertions (`FirstMatchFixtureVerifier.cs:322-323`): pass.**
   - `(16,10)->(20,13)` now steps to (16,11) instead of (17,11). The old diagonal cut the rock corner at (17,10), which AI-009 line 47 forbids ("radius clearance from terrain").
   - `(16,11)->(20,5)` now steps to (17,11) instead of stalling. This is the BFS-optimal entry into the passage, and the scan order of the tie-break makes it deterministic.
   - The open-ground check `(8,12)->(11,11) = (9,11)` is unchanged.

Spawn search (`:114-125`): it scans `y` then `x` and keeps the first cell at the strictly smallest distance. That matches AI-009 line 44: nearest centre distance, ties by `y` then `x`, occupied cells excluded.

### Verified

- `.tmp/ai036-unity-20261204/unity/Logs/ai036-fixtures.log` (22,881 bytes, 12:06) contains:
  - one complete `AI004_OPENING_FIXTURES_SUCCEEDED` line with 53 tokens: the marker plus 52 keys, ending with the 18 AI-036 keys `ridge_arrival` … `spawn_offset`;
  - `AI036_ORC_MILESTONES war_barracks_ready=258 first_raid=1601 end_tick=2794 outcome=Defeat` (line 363);
  - `Exiting batchmode successfully now!` (line 415);
  - no `Fixture failed` and no `error CS`.
- The staging worktree's `HEAD` is `b101375` with no changes under `Assets/`. Only `ProjectSettings` churn and an untracked `unity/unity/` remain.
- `git log -S'"Recruit"'`.
- The Phaser source reads listed at the top of this section.

### Not verified / evidence gaps

- The log's mtime (12:06) is about two minutes before the commit (12:07:54). I could not prove from artifacts that the run used byte-identical sources. The Coder's Checkpoint 2 says the source was unchanged. I did not re-run the fixtures, so the frozen artifact folder was left untouched.
- A36-01, A36-05 and A36-06 are source traces only and have not been executed.
- The report says "22 new AI-036 keys", but the marker contains 18. The count is cosmetic.
- I did not do a browser or touch replay of the STOP button, and I did not check that button's dp size. AI-033 owns the HUD.
- The Orc AI's `CanTarget` ignores fog for team 1 (`FirstMatchVisibility.cs:31-35`). AI-009 line 51 asks for the same visibility for the AI. This predates AI-036. In practice it is bounded by reach and the three-cell raid acquire, which sit inside Grunt sight. Recorded for AI-064 triage only.

### Release impact

The candidate can continue to the Playtester replay (HQ victory and AI-016 1c) on 4181. Before rules sign-off for KA-02, AI-064 must land A36-01 (readability of contact) and A36-05/06 (discrete parity). The Playtester should note any stacked attackers during the replay as evidence for A36-01.

### Exact next action

AI-064 (Game Coder) fixes A36-01, A36-02, A36-05 and A36-06, tightens `raid_gate` and adds the destruction fixture from A36-07, all as Step-driven fixtures. It records the A36-04 shift, then re-runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in an isolated `.tmp/` worktree and hands the marker log to the Reviewer.

## 2026-12-04 — AI-064 review, `4d80f83` (fix) and `69b76e5` (report) (Game Reviewer, Opus)

Scope: `git show 4d80f83`, covering `Simulation/FirstMatchSimulation.cs`, `FirstMatchCombat.cs` and the AI-064 block in `Editor/FirstMatchFixtureVerifier.cs`, plus `docs/team/ai-064-review-fixes.md`. I compared it with the AI-036 findings above, AI-009 lines 44, 47 and 52, and Phaser `match.ts:1537-1577`. `git diff --check 85847d2 4d80f83` is clean. This was a read-only review and I did not re-run Unity.

**Verdict: KA-02 rules sign-off granted at `4d80f83`** for the first-land rules and fixture layer. A36-01, A36-02, A36-04, A36-05, A36-06 and A36-07 are closed, and A36-03 was already closed. The remaining items below are all Low and do not block. Sign-off does not cover touch or HUD behaviour, a browser or device replay, or performance (G-04/G-05). Those stay with AI-033 and the Playtester.

### Finding closure

- **A36-01 closed.**
  - A pursuer (an Attack with a visible target, or a Raid with a target) routes to `ApproachCell` (`FirstMatchSimulation.cs`, the new `Next`/`ApproachCell`/`Taken`). That is the free in-reach cell nearest by BFS distance, ties by `y` then `x` because the scan is strict `<`, and never the target's own cell.
  - The 5×5 search window is enough, because the largest reach (Footman→Hall 54 units) is under 2 cells.
  - Attack walks and pursuits treat hostile units as blocked. For a Human mover, `HostileUnitAt` and `Taken` only consider hostiles on fog-2 cells, so nothing hidden leaks into the route choice.
  - When every in-reach cell is taken, the pursuer closes on the target and waits. It keeps its order, and `WillWalk` reports false because it now compares `NextCell` with the unit's own cell.
  - Fixtures `diagonal_attack_approach`, `diagonal_raid_approach` and `approach_wait_no_stack` cover the diagonal start I named, the raider case and the saturated ring.
  - Mutation log `ai064-mutation-a3601.log:377` fails with `Fixture failed: diagonal Attack never shares the target's cell` (return code 1).
- **A36-02 closed. I accept the deviation and withdraw my suggested rule.**
  - The Coder is right. My rule was "Idle at once when the last seen cell is visible". It leaks, because a last seen cell can be visible while the target, alive or dead, is hidden elsewhere: in the AI-036 fixture the target is at (30,21) and (23,13) is visible.
  - The implemented rule ends the order at once only when the death itself is observable:
    - the unit's own killing strike;
    - a corpse with `hp <= 0`, still in the list during its death step, on a fog-2 cell.
  - A dead or removed target on a hidden cell follows the hidden-alive path exactly.
  - `attack_dead_hidden_walks` asserts identical per-tick traces (cell, order, walking) for alive, killed and removed in fog. That is the right non-interference test.
  - Mutation log `ai064-mutation-a3602.log:373` fails with `expected=(23, 13); actual=(20, 13)` (return code 1).
  - Residual case: a target killed later in the same step by another unit is gone by the attacker's next turn. The attacker then walks to the last seen cell, which is visible, and idles. This depends on list order but is deterministic, reveals nothing hidden and matches Phaser. The report lists it.
- **A36-05 closed.** `Armor` returns 1 for `Farm`/`Boar Farm`. `farm_armor` asserts 310 → 296. I traced the mutation by source: without the fix the Farm ends at 295.
- **A36-06 closed.**
  - `ProductionTick` holds the head at 95 while `used + 1 > PopulationLimit`, and this check runs before the spawn-cell search. That matches AI-009 line 44.
  - `PopulationLimit` counts only live Ready Farms.
  - `farm_loss_spawn_hold` checks four things: the limit drops from 20 to 10, nothing spawns for 150 ticks, the reservation and queue are held at 95, and the unit spawns and converts once capacity frees up.
- **A36-07 closed.**
  - `raid_gate_required` now requires a raid, and the log has `first_raid=1601`.
  - `building_loss_release` covers both reservations being released and no refund.
  - `builder_site_lost` covers the builder going Idle when its site is destroyed.
  - `orc_build_no_notice` asserts that the only notice is `Barracks complete.` when both completions happen in one step.
- **A36-04 closed (recorded and pinned).**
  - The report explains that D20 effects now appear one step later.
  - `d20_drive_tick` pins drive calls at state ticks 0, 20 and 40, a top-up that is absent at 20 and present at 21, and the repeat drive at tick 0 after `Populate` being a no-op.
  - D20 figures quoted from before AI-036 (AI-025 run 1, "automatic window at tick 240") are correctly marked as not comparable.

### New findings (all Low, none blocking)

- **R17-A64-01 — Low, maintainability/G-01 drift risk: the population limit is duplicated.** `FirstMatchRuntime.cs:373` keeps its own `PopulationLimit` for `TrainHuman` and the HUD, alongside `FirstMatchSimulation.PopulationLimit`. Today they are equivalent: the runtime copy has no `hp > 0` check, but dead buildings are removed inside `Step` before any HUD read. A future change to one will silently desync the "Train" check from the spawn gate. **Follow-up (AI-033, which owns Runtime):** call `FirstMatchSimulation.PopulationLimit(state, 0)` and delete the runtime copy.
- **R17-A64-02 — Low, G-05 evidence gap: the pursuit path is computed every frame and the BFS cache can grow.**
  - `RenderUnits` calls `NextCell` → `Next` → `ApproachCell` for each walking unit every frame. That is up to 24 `Distance` lookups, each of which may build a new BFS field for an unseen goal, plus an O(N) scan in `Taken`.
  - The static `Fields` cache can grow to 936 goals × 936 ints, about 3.5 MB.
  - This is cheap at first-land scale but unmeasured on Pixel 3 and under D20 density.
  - **Follow-up:** this is not a code change now. Add it to the next Pixel 3 or D20 frame-time capture. If it shows up there, cache the approach cell per tick in the simulation instead of recomputing it in presentation.
- **R17-A64-03 — Low, accepted limit: two friendly pursuers can claim the same approach cell on the same pace tick and stack.** `Taken` only sees current occupancy, so once one unit has arrived a later chaser re-picks. A Move can still pass over an enemy unit, which AI-009 line 47 allows. Both are listed in the report. **Follow-up:** address this with group-control and formation work (deferred in AI-009 line 83). No action for KA-02.
- **Carried over, unchanged:** for team 1, `FirstMatchVisibility.CanTarget` ignores fog (`FirstMatchVisibility.cs:31-35`), while AI-009 line 51 says the AI uses the same visibility as the player. This predates AI-036. It is now relevant to the AI-027 Orc AI economy work that was just dispatched, so AI-027 should either decide it or record it as a deviation.

### Verified

- `.tmp/ai064-unity-20261204/unity/Logs/ai064-fixtures-4d80f83.log` (23,115 bytes, 16:23, after the commit at 16:22:20):
  - one `AI004_OPENING_FIXTURES_SUCCEEDED` line with **64 keys**: the 52 earlier keys plus the 12 AI-064 keys `diagonal_attack_approach` … `raid_gate_required`;
  - `AI036_ORC_MILESTONES war_barracks_ready=258 first_raid=1601 end_tick=2794 outcome=Defeat` (line 364);
  - `Exiting batchmode successfully now!` (line 414);
  - no `Fixture failed` and no `error CS`.
- The staging worktree is at `HEAD` `4d80f8309f110951b4dde17811cb294ed215d6fb` and has no changes outside `ProjectSettings`. This closes the AI-036 gap where the log was older than the commit.
- Mutation logs `ai064-mutation-a3601.log` (16:20) and `ai064-mutation-a3602.log` (16:21) each fail on the intended assertion with return code 1.
- I read every AI-064 fixture body. Each asserts the end state and the invariant, not just the absence of an exception.

### Not verified

- I did not re-run Unity myself. I left the staging Library untouched.
- No Web build, browser, touch or Pixel 3 evidence for these rules exists yet. AI-033 builds on top.
- The A36-05, A36-06 and `raid_gate` mutations were traced by source only.

### Release impact

KA-02 rules are signed off at `4d80f83`. AI-033 must rebase onto `4d80f83`, keep both fixture blocks and land A64-01. The next frozen Web candidate built from AI-033 needs the Playtester replay (HQ victory, AI-016 1c, and a diagonal Attack contact with no stacking). Re-record D20 numbers on that candidate.

### Exact next action

AI-033 (Game Coder) rebases onto `4d80f83`, replaces the runtime `PopulationLimit` with `FirstMatchSimulation.PopulationLimit` (A64-01) and re-runs `RunOpeningEconomy`; the 64-key marker plus any AI-033 keys must be green. AI-033 then builds the frozen Web candidate for the Playtester replay.

## 2026-12-04 AI-027 review (Game Reviewer, commit `5747e83`, base `3b24df6`)

Scope: `FirstMatchSimulation.cs`, `FirstMatchVisibility.cs`, the AI-027 block of `FirstMatchFixtureVerifier.cs`, `docs/team/ai-027-orc-ai.md`, against KA-03, AI-024 section 3, AI-009 "Orc opponent" and line 51 (fog). Source read only; I did not re-run Unity.

**Verdict: Accept with conditions (no Blocker, no High).** Rules match AI-009. Conditions: R17-A27-01 and -02 are fixture gaps to close before sign-off, and the in-match raid check stays open.

### Findings

- **R17-A27-01 - Medium (evidence gap): G6 (population cap on Orc queueing) has no fixture.** `FirstMatchSimulation.cs:307` added `used + reserved + 1 <= PopulationLimit(s, 1)`. The 7 new keys and the report table contain no population case. Reverting the clause leaves all 71 keys green. Scenario: Orc `used[1]=10`, no Farm, barracks Ready, bank[3] >= 75 and fewer than 3 Grunts. Expected: nothing is paid or queued. **Follow-up:** add a `Verify*` (and key) driving `Step` with that setup.
- **R17-A27-02 - Medium (weak fixture): `VerifyOrcBuilderReplacement` does not prove who built.** `FirstMatchFixtureVerifier.cs`, last assertion `Equal(8, ...Find(u => ... && u.id == 8).id ...)` is a tautology. It only checks that #8 exists and is in Gather. It passes if #9 built or if #8 never left Gather and the site completed some other way. Also `Find(s,10).hp = 0` is set before `Step`, and the think runs before removal at the step end. The dead #10 is re-ordered to Build at tick 0 and only the next think (tick 20) hands over to #8. Real deaths are resolved at the end of the same step, so this is a test artifact, not a game defect. **Follow-up:** assert that the builder at the first think after removal is #8 (`order=="Build" && work==site.id`) and that #9 stays Gather.
- **R17-A27-03 - Low (fixture strength): `orc_fog_hold` hidden-unit trace case cannot catch a leak.** The hidden Footman at (20,20)/(20,22) is outside the 3-tile acquire radius, so the two traces are identical even with the old `CanTarget` (always true for team 1). The case that kills the old code is the radius-edge `False(CanSee(far))` plus the HQ-hold case. The `Substring(0,6)` check covers tick 1 only. Whole-run hold is guaranteed only by trace equality. **Follow-up:** place the hidden Human unit inside 3 cells but outside Orc sight (needs the viewer removed) or assert the full 80-tick trace stays at (14,13).
- **R17-A27-04 - Low (information use, accepted): `Occupied(s,26,9)` at `FirstMatchSimulation.cs:129,~291` reads hidden Human units.** (26,9) is always inside Great Hall sight (dx=4, dy=4, 32 <= 36), so it is never hidden and there is no leak today. If the site or Hall ever moves, the check must go through `CanSee`. **Follow-up:** note in AI-027 report.
- **R17-A27-05 - Low (inherited, not new): `Recompute`/`RevealFrom` (`FirstMatchVisibility.cs`) and the new `InRadius` count foundations as viewers.** AI-009 line 51 says foundations give no sight. `InRadius` does not check `order=="Building"`. The Orc foundation at (26,9) is inside Hall sight anyway, so no behavioural effect on the Orcs; the Human fog is unchanged from before. **Follow-up:** the Architect decides whether to record it as a legacy deviation or fix in both.
- **R17-A27-06 - Low (cost note for AI-031):** `Sees` takes `IEnumerable<MatchUnit>` and `foreach`es `s.units`/`s.buildings`. Passing `List<T>` boxes the enumerator, so about 2 small allocations per call. `CanSee` is called per enemy per raider per tick in `RaidTarget`, per `StrikeInReach` candidate and per `WillWalk`. Complexity O(raiders x enemies x Orc entities), under about 25 x raiders x enemies integer checks at first-land scale. The `ToArray()` in `Step` already allocates every tick. **Follow-up:** AI-031 measures it. Cheap fix is `List<MatchUnit>` parameters or an index loop. Do not change before measurement.
- **R17-A27-07 - Evidence gap (not a defect): the KA-03 hand-in "raid visible in the normal match" is not met.** Only `Simulation/` ran. Per the report, it needs the next Runtime candidate (AI-033) and the Playtester.
- **R17-A27-08 - Low (log hygiene):** the fixture log was written at 16:28:16 and the commit is at 16:28:35, so the log predates the commit. The staging sources were last modified 16:25:59 and 16:26:48, and a diff (ignoring CRLF) shows all three files identical to `5747e83`, so the log does cover the commit content. Not the strict "after the commit" form used for AI-064. Weak consequence; re-run after rebase anyway.

### Per-gap check

- **G1:** `CanSee` for team 1 is a pure function of `units`/`buildings`. No hidden information flows in, and it is deterministic. Radii (Hall 6, Barracks/Farm 4, else 5, circular `dx^2+dy^2 <= r^2`) are shared with `RevealFrom` through `Radius()` and match AI-009 (Barracks 5 in the sight table, but the code already used 4 for Human fog before this commit; it is the existing value and the same on both sides). Human path unchanged. Effective change is only the raider HQ branch (`RaidTarget`), because unit acquisition at 3 cells is always inside sight 5. The change is real and matches AI-009 "attack the HQ when visible and hold otherwise".
- **G2:** matches KA-03 "next action feasible". Lowest-ID surviving worker; `Find(s,10)` first. Reassigns on every think while no Build-order unit has `work == barr.id`; fine.
- **G3:** a blocked site is not paid and is retried at the next think. Matches AI-009. Fixture drives `Step` (ticks 0 and 20) and fails without the fix (paid at tick 0 with a foundation).
- **G4/G5:** match AI-009 (guard = lowest-ID idle Grunt, two reserves leave together at >= 1600, new wave only after no `Raid` unit lives, one reserve waits). Fixture covers them through `Step`. Mutation (drop the `Raid` exists guard) would fail "no new wave while a raider lives".
- **G6:** correct by reading (reserved counted), no fixture (A27-01).
- **Save claim:** `git diff --stat` shows no change to `MatchState`/save files. Roles live in `order` (`Guard`, `Raid`, `Build`), so nothing new is serialized. The 1599/1600/1601 save/restore to 1720 compares the full `JsonUtility` state with the straight run and goes through `MatchSaveStore.Save/TryLoad`. Sound.
- **Tick order:** `Step` is untouched; think still runs at `tick % 20 == 0` before `tick++`. Log milestones `war_barracks_ready=258 first_raid=1601 end_tick=2794 outcome=Defeat` equal AI-036/AI-064.
- **Mutation on `orc_fog_hold`:** replacing `CanSee` by the old always-true team-1 rule fails `False(CanSee(far))` and the `"14,13;"` hold assertion (the raider would step toward the HQ at tick 1). Removing the `CanSee(hq)` guard in `RaidTarget` fails the hold case. Both would be caught. Mutations traced by source, not executed.

### Verified

- `.tmp/ai027-unity-20261204/unity/Logs/ai027-fixtures.log` (28,034 bytes): one `AI004_OPENING_FIXTURES_SUCCEEDED` line with **71 keys** (64 + `orc_builder_replace`, `orc_site_retry`, `orc_guard_replace`, `orc_wave_pair`, `orc_fog_hold`, `orc_milestones`, `orc_wave_save_restore`), `Exiting batchmode successfully now!`, return code 0, 0 matches for `Fixture failed` and `error CS`. `AI027_ORC_MILESTONES ... first_raid=1601 hq_attacked=1905 end_tick=2794 outcome=Defeat` present. The marker is a literal printed after the calls, so each key proves only that the preceding checks did not throw. I read all 5 new fixture bodies.
- Diff scope: 4 files; no Runtime/, no MatchState.

### Not verified

- I did not run Unity or the mutations. No Web/Pixel 3 evidence. Phaser `computer.ts` has a different structure and no raid-wave logic to compare. AI-009 is the binding spec. `npm run check` not run (shared code untouched).

### Release impact

KA-03 simulation rules are acceptable at `5747e83`. KA-03 is not complete until the raid is seen in a normal Runtime match and A27-01 is closed. No effect on the frozen candidate.

### Exact next action

Game Coder adds a population-cap fixture (A27-01), tightens the builder assertion (A27-02), re-runs `RunOpeningEconomy` after the AI-033 rebase (expect 72+ keys, milestones unchanged). The Playtester then confirms the raid is visible in the next Runtime candidate.

## 2026-12-04 AI-029 review (Game Reviewer): phase 1 group passage, commit `1b9871e`

Scope: `1b9871e` (`Simulation/FirstMatchSimulation.cs`, `Editor/FirstMatchFixtureVerifier.cs`, `docs/team/ai-029-group-passage.md`) against ST-03, AI-024 §3, AI-009 and `src/server/match.ts`. Read-only; I did not run Unity.

### Findings

- **R17-A29-01 - Medium (evidence gap, deadlock claim untested):** `FirstMatchSimulation.cs:246-252` (`Queues`, `PassageHeld`) and fixture `FirstMatchFixtureVerifier.cs:1155-1180`. "Head-on deadlock impossible, last unit always arrives" rests on the 20-tick bound, but only run 1 ever holds (9 held ticks); runs 2 (east to west) and 3 have `queue_holds=0`, and no fixture sends two groups head-on, so the `PassageWaitTicks` release path is never reached. Scenario: two groups crossing opposite ways with both lanes occupied; correctness relies on reasoning only (by reading it is sound: each hold is at most 20 ticks and `Queues` goes false at `Pace+20`). Follow-up: add a head-on fixture (two Move groups, opposite ends) asserting a hold of exactly 20 ticks is reached and both finish.
- **R17-A29-02 - Medium (claim "single-unit Move unchanged" is only true without friendly movers in the passage):** `Queues(u)` applies to every `Move`, including a single Move and Orc Moves. Two single Moves, or one single Move plus a group, through lanes 17..18 x 11..14 now hold up to 20 ticks, unlike AI-009 line 47 (friendly units passable). Orc AI issues no `Move` (grep), so `orc_milestones=2794` is unaffected, and the Human single-Move fixtures have no second mover, so none would catch it. Not a defect if accepted: record it as a deliberate deviation in AI-009/AI-017 and add a fixture (two single Moves through the passage) so the behaviour is pinned.
- **R17-A29-03 - Low (replace semantics partly untested):** `IssueGroup` (`:76-93`) overwrites Gather, Attack, Stop, Build, Raid with Move and sets `work = 0`. The fixtures only replace a `Move` (redirect and retreat). Reading shows it is correct (same as single `Move`: `order/targetX/targetY/work`, cargo kept), but a Build or Gather source order is not asserted. A Peasant with a Build order whose foundation is unpaid or paid is left with an orphan site (same as the single Move; check parity with Phaser `cancel`). Follow-up: one fixture with a Gather, an Attack and a Build unit in the group.
- **R17-A29-04 - Low (stale wait on non-group orders):** `Walk` now lets `movement` exceed `Pace`. `IssueGroup` clears it (`:92`), but a single `Stop`, `Gather` or `Move` given to a held unit leaves `movement` at up to `Pace+19`, so its next stride fires on the next tick instead of after a full `Pace` (never slower, at most one early step). Deterministic and saved in the existing `movement` field, so it is not a save problem. Low: note it or clamp in `Issue`.
- **R17-A29-05 - Low (fixture strength):** `Equal(end, arrived[last], ...)` in `group_last_unit` is nearly tautological (`GroupUntilIdle` returns when all are idle). It does prove the order ends, but not that the last unit is the slowest by path. Mutating slot assignment to "nearest unit takes farthest slot" would still pass; no ordering assertion exists for the slot tie-break rules (path, squared distance, y, x). Follow-up: assert one exact slot list for run 1.
- **R17-A29-06 - Low (design note):** slots allow up to 4 path steps, so a destination at x=16 or x=19 can split the group across the ridge through the passage (distance is path, not Euclidean). Within ST-03 ("<= 4 path steps"), but a Phase 2 playtest tap near the ridge should be watched. Also slots inside lanes 17..18 are legal; arrived Idle units there do not block the queue (`PassageHeld` ignores non-Move).

No Blocker or High findings.

### Checked and found sound

- **Validation:** `IssueGroup` validates every id before any mutation, so every rejection returns with state unchanged (fixture compares JSON). Duplicate is checked before actor; terminal outcome first. `no_room` and `no_headquarters` have no fixture (declared).
- **End cells:** deterministic (total key `d,sq,y,x`; unit order by path then id, comparer is total so the unstable `List.Sort` is safe; key packing is safe for a 36x26 map). Slots <= 4 path steps by construction.
- **Fog:** `SlotFree` (`:112-126`) skips a hostile building or unit only when `team != 0 || visibility == 2`; a hidden hostile changes nothing. The fixture proves it (a hidden Grunt on the destination leaves all six slots identical; a visible Grunt is avoided). Mutation by reasoning: forcing `seen = true` flips the hidden-Grunt slot list and fails `group_fog_slots`. Caveat: no fixture for a hidden hostile structure.
- **Queue:** only friendly walking Moves count, an arrived unit never blocks, `NextStep` returns the same cell when no lane makes progress, hold bounded by `Pace+20`, so no deadlock. `NextCell` previews the own cell; the Runtime progress is `Clamp01` so a held unit renders at full progress on its own cell (no overshoot).
- **Tick order / determinism:** `Step` untouched; the only `Walk` edits move `movement = 0` into each exit, equivalent to before when `Queues` is false. Integer only, no new field or order string, so old saves load unchanged; a held unit round-trips through the existing `movement`. `group_save_restore` covers ticks mid-1, mid, mid+1, mid+5.
- **Fixture to feature:** all 10 drive `Step`. Mutations by reasoning: no slots (all to target) fails distinct/no-stack; no replace fails redirect/retreat; no whole-list rejection fails `group_reject_whole`; queue off is shown failing in `ai029-mutation-queue.log`.
- **Phaser:** `src/server/match.ts` uses `formationSlots`/`fitFormationSlot` for formation orders. Unity group slots are intentionally simpler and ST-03 does not require parity. No shared code changed, so `npm run check` is not required.

### Verified (artifacts, not re-run)

- `.tmp/ai029-unity-20261204/unity/Logs/ai029-fixtures-c2a57fa.log`: one `AI004_OPENING_FIXTURES_SUCCEEDED` line with 82 `=1` keys (including the 10 `group_*` keys), 0 matches for `Fixture failed`/`error CS`, ends `Exiting batchmode successfully now!` with return code 0. `AI027_ORC_MILESTONES` unchanged per the report.
- `ai029-mutation-queue.log`: fails with `Fixture failed: group run 1 no two walking units share passage cell 17,13 at tick 45`, return code 1, as claimed. Only the queue mutation was run; the others are by reasoning.
- `git diff --check 1b9871e~1 1b9871e`: clean.

### Not verified

- I did not run Unity or any mutation. The log is from commit `c2a57fa` (the rebased source of `1b9871e`); I did not diff the two trees. No Runtime, touch, Web or Pixel 3 evidence (phase 2). Phase 2 plan (select group, `IssueGroup` at the ground tap `FirstMatchRuntime.cs:179`, RETREAT HUD button, `Reject(...)` for blocked, log `AI029_GROUP_ORDER`) is sound. Add: the RETREAT and multi-select controls must be >= 48 dp and not colour-only (G-04), a gesture fixture must show pan/pinch create zero group orders, and the played evidence must include the redirect mid-passage.

### Verdict and release impact

Phase 1 simulation is acceptable: ST-03 rules, fog safety, save compatibility and tick order hold. ST-03 is not complete until phase 2 shows six units through the passage three times in the Runtime plus one redirect. No effect on the frozen candidate.

### Exact next action

Game Coder, in phase 2 or a small follow-up: add a head-on passage fixture (A29-01) and a two-single-Move fixture or record the deviation (A29-02), then wire the Runtime hook after AI-033 releases `Runtime/`.

## 2026-12-04 AI-068 review (Game Reviewer)

Scope: commit `ab230e1` against `4303ae7` (`Simulation/FirstMatchSimulation.cs` +35, `Editor/FirstMatchFixtureVerifier.cs` +127, `docs/team/ai-068-orc-home-defense.md`); AI-065 "Decision"; `src/server/computer.ts:329-337`; `5a4e5ef` in `.tmp/ai029b-unity-20261204`. Read-only; I did not rerun Unity. `git diff --check` clean.

### Findings

- A68-01 (Low, observed, hidden information): the leash block in `HomeDefense` (`FirstMatchSimulation.cs:~422-428`) reads the true position of any Attack target (`Find(s, u.work)`, `CellDist2(t, hall)`) without `CanSee`. For a Human unit that is hidden, passing 11 cells makes the Grunt go Idle at once, while a hidden target at <=11 makes it walk to the last seen cell. That is a small behavioural leak of hidden position. Fix: apply the leash only when `CanSee(s, u, t)`, otherwise leave the ordinary hidden rule to end it. The fog fixture does not cover it (it only tests the trigger). Spec text ("more than 11 tiles from the Hall") did not require the fog guard, so this is a spec gap too.
- A68-02 (Low, evidence gap): the mutation log proves only the first fixture. With the call disabled, the run stops at `orc_home_defense_trigger` ("expected=Attack; actual=Idle", log line 374), so `_end`, `_save_restore` and `_lone_footman_rush` were never shown to fail without the feature. Reasoning: `_end` and `_lone_footman_rush` need Attack orders and would fail (the `_end` first assert requires Attack). `_fog` and `_save_restore` are negative or equality tests and pass without the feature by design: fog (hidden equals absent) is a safety fixture, and save_restore is meaningful only because the trigger path is in the trace. For `_lone_footman_rush`, the "Hall >= 1400, Footman dies" assertions are not shown to fail without the feature (AI-065 saw a lone Footman win, but at a different timing and position). Follow-up: add a per-fixture mutation (feature off, run the lone rush alone) or one-line evidence that Hall HP falls under 1400 without it.
- A68-03 (Low, parity/design): Phaser uses `distance < 7 * TILE` (strict, `computer.ts:331`); Unity uses `<= 7` cells (the fixture asserts 7.0 responds). On the integer grid this only differs for intruders at exactly 7.0 cells (e.g. (23,13)). The spec says "within 7 tiles / 7.0 responds", so this follows the approved decision. Record it as an accepted deviation if the Expert agrees; no code change needed. Phaser also picks the first visible intruder, Unity the nearest to the Hall (spec-approved).
- A68-04 (Info): spec says Hall sight 10; the Coder corrected it to 6 (`FirstMatchVisibility.cs:55`). Verified correct. The statement in the spec's "Fog safety" line is therefore wrong and the Coder's note supersedes it.

### Checks against the spec

- Trigger: living Human, not worker (`IsWorker`), not HQ (`IsHeadquarters`), `CanSee(s, hall, e)`, squared cell distance <= 49, nearest then lower ID (`d == best && e.id < intruder.id`; first candidate cannot dereference null because `best` starts at int.MaxValue). Matches.
- Responder: `team 1`, `Grunt`, order exactly `Idle` (Guard, Raid, Build, Gather excluded); skip within 3 cells (`<= 9`, matches Phaser `> 3 * TILE` for the response). Response is the ordinary `Attack` with `work`, `targetX/Y`. No new order string, field or save state. Matches.
- End: dead or hidden ends in `AttackTick` (unchanged); leash 11 added. `Idle` plus `walking=false`. A leashed Grunt is eligible again; no loop because the intruder is >11 from the Hall and the trigger needs <=7. Matches (modulo A68-01).
- Raid precedence: `HomeDefense(s)` sits before the wave rule inside the same think; wave still requires `tick >= RaidStartTick` and no live Raid, and only `Idle` reserves. Responders are not Idle, so the pair waits one think (spec-intended). Consequence worth noting for the Playtester: a Human unit loitering visibly within 7 cells keeps the pair home until it dies (Phaser also `return`s before its attack plan while an intruder exists, so this is parity). The AI-027 milestones in the green log are unchanged (`first_raid=1601 hq_attacked=1905 end_tick=2794` per the report; the log line is on the 77-key marker run).
- Determinism and tick order: runs inside `ThinkOrcs` (tick 0 and every 20, before the tick advance); lists are iterated in list order (IDs ascend by construction), integer maths only, no new scan per tick, no new state. Save: `_save_restore` compares full `JsonUtility` output after save/restore at ticks 0, 1, 19, 20, 21, 60 against a straight run to 200 through `MatchSaveStore`. Note: it does not restore at 1599/1600/1601 as the spec asked; the Orc wave save fixture (`orc_wave_save_restore`) already covers those and is unchanged, so I judge it acceptable.
- Fog fixture: asserts `CanSee` false first, then `HomeTrace` equality over 100 ticks for hidden-vs-absent at 8, 9, 10 cells with viewers and 7.0 cells with no viewer. It drives `Step`. Good. Note the hidden-vs-absent trace includes team 1 only, which is what the spec requires.
- Each fixture drives `Step` with the real think (only `Refog` and `NoThink` helpers where existing fixtures already use them). Trigger and end fixtures are strong (specific orders, nearest, tie, skip, Peasant, Raid/Build/Gather).
- Green log `.tmp/ai068-unity-20261204/unity/Logs/ai068-green.log`: line 439 holds `AI004_OPENING_FIXTURES_SUCCEEDED` and I counted the keys in the committed `Debug.Log` string; it ends with the five new keys after `terminal_no_resume`, the 72 earlier keys kept (77 total); line 466 `Exiting batchmode successfully now!`; no `Fixture failed` and no `error CS` matches in that log. Mutation log `ai068-mutation.log` ends in `InvalidOperationException: Fixture failed: reserve answers an intruder at 7.0 cells; expected=Attack; actual=Idle` (line 374). I did not see an exit-code line in either log (the report states 0 and 1; take as Coder-stated for the exit codes).

### AI-029 phase 2 merge

`5a4e5ef` changes `Issue` (lines ~35-52, `ClearHold`), `IssueGroup` and the Runtime/HUD files; `ab230e1` changes only the `ThinkOrcs` region plus the helper after it and the verifier. Merge base `c819394`. The Simulation hunks do not overlap, so that file merges trivially. The verifier will conflict textually in the call list and, certainly, in the final `Debug.Log` key string (both append keys); the resolution is mechanical: keep both key sets (72 + 8 AI-029 + 5 AI-068) and re-run the marker. Semantic check: Orc responders set `order = "Attack"` directly, not through `Issue`, so they bypass `ClearHold`. `ClearHold` only matters for Human passage holds (`movement >= Pace`); Orc Grunts are never in group passage, so there is no interaction. I could not run `git merge-tree` in this git version (old syntax), so the "trivial" verdict is by hunk inspection; the merged tree must still be rebuilt and run before any candidate.

### Hall radius recommendation

Keep Hall sight at 6 and keep the check through `CanSee`. Reasons: raising it would change Orc fog for the AI-027 trace (hidden-vs-absent fixtures for hold/raid), the Human-facing visuals if the radius is shared, and the unchanged milestones; the gap is only the 6<d<=7 ring, where an intruder is answered only if some other Orc unit (Guard, Peons, a Grunt) sees it, and the Guard and spawns stand near the Hall. That ring is both narrow and arguably fog-correct (the Orc does not see it). Do not answer out to 7 by bypassing `CanSee`. If the Playtester finds that intruders at 6-7 cells routinely go unanswered, change the trigger radius text to "within 6" (Hall sight) rather than the Hall radius, as an Expert decision. Record the deviation from Phaser (which sees all faction-visible entities within 7) as accepted.

### Not verified

Orc/Human play outcomes (lone rush x3, Line B, Line A2) are the Playtester's next action and are not evidenced here. No Unity rerun by me; no exit codes read from logs; per-fixture mutation for `_end`, `_save_restore` and `_lone_footman_rush`; no Pixel 3 or Runtime check (Simulation only).

### Verdict

Accept `ab230e1` for the Simulation rules. No Blocker or High. Open: A68-01 (fix or accept), A68-02 (mutation evidence), A68-03 (record deviation).

### Exact next action

Game Coder: guard the leash with `CanSee` (A68-01) in a small follow-up with a fixture (hidden target past 11 cells walks to last seen, as before), and add per-fixture mutation evidence for `orc_lone_footman_rush`; Expert records the strict/inclusive 7.0 deviation and the Hall-6 decision; then the Playtester runs the four lines on the next Runtime candidate.
