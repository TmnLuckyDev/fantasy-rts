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
