# AI-091 + AI-091p review (Game Reviewer, 2026-12-10)

Scope: `0627301..4df791a` on `ai-004-first-unity-match` (on top of `287327f`). Files read: `Simulation/FirstMatchMissiles.cs`, `FirstMatchSimulation.cs`, `FirstMatchCombat.cs`, `FirstMatchState.cs`, `Runtime/FirstMatchCombatFx.cs`, the verifier hunks, the AI-091r rulings, D-133-05, Phaser `src/server/match.ts` 1467-1472, 1639, 1911-1914, 1935+. Reviewed files are read-only.

## Verdict: Pass with nits

No blocker and no must-fix before the next milestone. Rules match Phaser on every discrete outcome I could check. The four AI-091r values are asserted exactly as ruled. Two Medium items are worth a follow-up card (M-1, M-2).

## Findings

### Medium

**M-1. The `troops` golden condition cannot be audited any more** (`FirstMatchFixtureVerifier.cs` `races_default_identity`, `troops=4500:none:135292aa83d66873`; `docs/team/ai-091-missiles.md`, "Approved values applied").
- AI-091r made the new golden conditional on mutant (a) printing `f268f28632ed7be8`.
- The report says the hash was never printed. It is inferred from the old golden passing in that verifier, with no soft-fail line.
- The log `muta-soft.log` and the worktree `.tmp/ai091-parent-20261207` are no longer under `.tmp/`. I searched for `muta-soft*` and found nothing.
- Failure scenario: if mutant (a) differed from the parent in some other way, the inference is still sound (a passing equality is equal). The gap is audit only: nobody can re-check the ruling's condition from artifacts.
- Follow-up: re-run the diagnostic once in a fresh `.tmp/review-*` copy and record the printed hash, or accept the inference in writing. Not a code defect.

**M-2. An arrow with flight above 7 ticks is silently deleted** (`FirstMatchMissiles.cs:36` `Valid`: `arrives > tick + MaxFlightTicks`).
- Today the longest reach is Archer 127 plus a Hall radius of 30, so d2 <= 24 and flight <= 7. That is safe.
- `missile_flight_table` asserts only `FlightTicks(25) == 7`. Nothing asserts that no ranged kind times any target radius exceeds d2 25.
- Failure scenario: a later card adds a range upgrade, a longer-ranged kind (AI-117b) or a new building radius. Launch at d2 28 gives flight 8. The next `Step` calls `Ensure`, which drops the entry as "damaged", so the shot does no damage with no error and no stat. The same drop is silent for a real save.
- Follow-up: add a verifier loop over every `IsRanged` kind and every target kind asserting `FlightTicks(max reach d2) <= MaxFlightTicks`. Alternatively, `Ensure` could derive the bound from launch data instead of a constant.

### Low

**L-1. A landing and a new launch on the same target on the same tick suppress the landing pose** (`FirstMatchCombatFx.cs` `Land`, `Launch`).
- `Land` runs first and sets `t.hitAt = now`. `Launch` then runs for another Archer and sets `best.hitAt = now + delay`.
- `Pose` sees a negative `hit` age, so the body flash and push on the first arrow's impact are lost. The flash sprite and spark from `SpawnHit` still play.
- Reproduction: two Archers on one target with different cooldown phases, one landing on the tick the other fires. It is cosmetic and not covered by a fixture.
- Follow-up: in `Launch`, do not overwrite `hitAt` if `best.landTick == lastTick`, or keep a separate predicted-hit field.

**L-2. A false flash when an arrow is wasted on a target that was hit by something else that tick** (`FirstMatchCombatFx.cs` `Land`, condition `t.dhp <= 0`).
- `Land` infers landing from "target lost HP this tick". A melee hit on the same tick makes a wasted arrow look like a landing.
- Example: the first arrow kills, the second is wasted, and melee also hits. This is rare and cosmetic.
- It contradicts the claim "a wasted arrow shows nothing" only in that edge case.
- Follow-up: none needed unless Playtester notices it.

**L-3. No fixture for an Archer under `?fxhold`/`FxTick`** (`FirstMatchCombatFx.cs` `Launch`, the `FxTick > 0` branch, and the `Land` early return).
- The existing `FxTick` assertions at `FirstMatchFixtureVerifier.cs:6268-6278` use the melee `FxDuel` only.
- The path is kept in code, matching the report, but it is unasserted. A mutation that drops `if (FxTick > 0) SpawnHit(best, now + delay)` passes strict.
- Follow-up: one held-capture Archer assertion (flash held at launch + FxTick) in the next presentation window.

**L-4. Landing order against unit actions is not pinned.**
- Mutation: move `FirstMatchMissiles.Land` to after the unit loop in `Step`. Every new key checks HP only after the whole `Step`, so all stay green. A melee unit striking a target on the same tick the arrow lands would see a different HP, but no fixture sets that up.
- Mutation `Land` before `tick++` is caught, because the landing tick moves.
- Follow-up: one case where an arrow kills a target on tick 7 while a Footman is about to strike it on tick 7. Expected: the Footman's strike is wasted or redirected, with no double `Destroyed`.

**L-5. Not covered by a fixture**
- An in-flight missile at a terminal outcome. The report says `Step` returns early; `Ensure` placement relative to that early return is not asserted.
- An arrow that kills a building (`buildingsRazed` or `Destroyed` with the building flag). Only HP is asserted on the War Barracks.
- `Hit` using the launch `kind` rather than a live lookup. Only the team credit after the Archer's death is asserted.

## Check results

1. **Simulation correctness: OK.**
   - `Land` runs right after `s.tick++` and before units act (`FirstMatchSimulation.cs:358-360`). That matches Phaser order, with the land call in the step before the unit loop.
   - Flight is the smallest n >= 2 with 9n² >= 16·d2 on `long`. The oracle loop covers d2 0..25 against `max(2, ceil(32·sqrt(d2)/24))`. Phaser uses the pixel distance with a 32 px cell, so d2 is exact.
   - Homing, waste on a missing or `hp <= 0` target, and the launch `team` and `kind` for damage and credit are all implemented.
   - `callDefenders` runs only while the shooter is alive (`a != null && a.hp > 0`). Phaser `units.has(attacker)` is equivalent, because Phaser deletes dead units at once.
   - Determinism: `Land` collects due entries into a separate list first and removes them with an index walk, so there is no removal during `foreach`. Landing order is insertion order, like Phaser. Overflow is not reachable (`long` in `FlightTicks`, small ints elsewhere).
   - Launch no longer applies damage or defenders. The defender call moved to landing, as ruled.
2. **Save integrity: OK.**
   - `missiles` is last in `MatchState` and optional. `revision` and `MatchSaveStore` are unchanged.
   - Old saves with the key stripped load as version 1, empty, and continue byte-identically (a duel and a 200-tick `NewMatch`).
   - A damaged block drops 8 of 10 entries in order and never throws, deterministically over 2 passes. `Ensure` is idempotent.
   - Restore at ticks 1, 2, 6, 7, 18, 19 and 24 each equals the straight run.
3. **AI-091r compliance: OK.**
   - `archer_blocked_by_hidden_target`: 94 on the launch step, `land == launch + 6`, 94 on each step before `land`, 84 exactly on `land`, and `s.tick == land`. Exact, not ranged.
   - `orc_defenders_archer_harass`: 550 and `Idle` (#51, #52) after step 1, 540 on tick 7, `Equal(7, s.tick)`, one shot. The 530 / 5 shots / Idle-after-kill values are unchanged in the diff.
   - `melee_swing_timing` Archer: HP unchanged, count 1, and attacker, target, team, kind and `arrives` each asserted exactly, plus `arrives == 7`.
   - `archer_strikes_at_range` 154 to 160 asserted both as `154 + FlightTicks(16)` and as the literal 160.
   - No relaxed or skipped key in the diff. `attack_anim_timed_to_strike` is untouched, as ruled. The golden is documented, but see M-1.
4. **AI-091p presentation: OK, with L-1 to L-3.**
   - No per-frame allocation: `flights` is preallocated at 64 and cleared, and `Land` and `Snapshot` are indexed loops that run once per tick, not per frame. A list past 64 entries would grow once, which is acceptable.
   - The flash spawns on the landing tick (`missile_fx_hit_on_landing`: 0 flashes at launch and in flight, 1 on tick 7).
   - A wasted arrow shows nothing: the two-arrow case flashes once, and `Land` skips a track with no HP drop or a missing track.
   - The `fxhold` path is kept in code (see L-3 for the missing assertion).
   - The AI-129c merge is correct. `Add` resets `bigAt = -99` and `landTick = -1` together. The `bigAt` white core and the lead spark go through the same `SpawnHit`.
5. **Tests.** Strong on tick timing, waste, homing, kill credit and saves. Weak on landing order (L-4), the flight bound (M-2) and the hold path (L-3).

## Verified

- Read the full diff and Phaser source. `git diff --check` is clean.
- Strict log `.tmp/ai091-unity-20261207/unity/Logs/strict7.log`: 0 "Fixture failed", the marker holds 355 `=1` keys, and the 8 new keys are present. The log is the author's, and I did not re-run it.
- Did not run `RunOpeningEconomy` myself, and did not run Web or browser visuals.

## Not verified

- The mutant (a) `troops` diagnostic (M-1).
- Any Archer duel on a Web build at 1x or with `?fxhold=1` (the Playtester pass is still open).
- Pixel 3 performance.

## Release impact

None. No legacy line changed and no purchase or presentation path writes rules state. D-086-01 is closed and the D-093-02 trigger is recorded.

## Exact next action

The coordinator queues one small card covering M-2 (reach-versus-flight invariant fixture), L-3 and L-4 (two assertions), and M-1 (re-run the mutant diagnostic once and record the hash). L-1 goes to the next presentation lock window.
