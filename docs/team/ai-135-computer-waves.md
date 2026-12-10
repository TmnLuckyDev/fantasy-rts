# AI-135: computer economy, production and growing waves (Simulation, skirmish only)

Owner: Game Coder (Opus). Staging: `.tmp/ai135-unity-20261210`, branch `ai135-staging`, base `b2c09a7` (= `cd86346` + a docs commit). Parent run worktree: `.tmp/ai135-parent-20261210` (detached `b2c09a7`).

## Checkpoint 2026-12-10 (usage stop, Game Coder)

- **Status:** In Progress. Stopped at a safe step because the coordinator hit its 95% usage limit. **No code has changed yet.** This report is the only file in the staging commit.
- **Changed files:** this report only.

### Work completed

1. **Parent run:** `Start-Process -Wait` on `FirstMatchFixtureVerifier.RunOpeningEconomy` in `.tmp/ai135-parent-20261210/unity`.
   - Exit 0, 0 `Fixture failed`, 373 keys, all `=1`.
   - 250 non-marker `AI*` lines were saved to `.tmp/ai135-parent-20261210/unity/Logs/parent.lines`. They are the baseline for the pinned-line diff.
2. **Phaser references re-run** (headless, `progression: false`, Classic, fixed start, balanced). The script is `C:/Users/KD8/AppData/Local/Temp/claude/s/316853372226/scratchpad/ph/passive.ts`, a copy of the AI-134a harness wave mode. The end ticks reproduce AI-134a A2.
   - **Gate 3 reference, now recorded:** each difficulty sends 3 waves before the end tick.

   | Difficulty | Waves (tick/size) | Barracks ready | First Farm | Workers max | Gold peak after Barracks | End |
   |---|---|---|---|---|---|---|
   | Easy | 2121/5 2881/5 3641/5 | 298 | 321 | 4 | 360 | 4388 Defeat |
   | Normal | 1501/7 2061/7 2861/4 | 278 | 281 | 4 | 360 | 3003 Defeat |
   | Hard | 1161/9 1641/5 2121/6 | 278 | 281 | 5 | 360 | 2446 Defeat |

3. **Phaser ADL player trace** (Normal, first 1800 ticks; `scratchpad/ph/adldbg.ts`). It shows what the A4 line actually does, which the Unity ADL must copy:
   - At tick 0 the Barracks (cell 4,9) and the Farm (cell 6,9) are both placed by worker 15 (`ws[0]`). The Farm order replaces the Barracks order on the same tick.
   - The Barracks is still Ready at 152, so Phaser construction does not need a builder to stay on site. **Open question below.**
   - The Farm is Ready at 259. Trained workers go to wood at 95 and to stone at 355. A second Farm is placed at 665 by the wood worker and is Ready at 765.
4. **Design worked out against `computer.ts`.** It is not yet implemented.
   - **Gate:** at the top of `ThinkComputer`, `RulesetOf(s) == Skirmish` hands off to a new `FirstMatchComputer.Think`, and first-land returns to the AI-009 script untouched. The cadence already matches Phaser (`ThinkTicks` 40/20/20).
   - **Plan table** (`computer.ts:12-16`):

     | | Easy | Normal | Hard |
     |---|---|---|---|
     | Workers | 4 | 4 | 5 |
     | First wave (tick) | 2100 | 1500 | 1160 |
     | Interval (ticks) | 760 | 560 | 480 |
     | Guard | 3 | 3 | 4 |
     | Wave | 5 | 7 | 10 |

     Normal and Hard get +1 worker from tick 4000, because progression is off and the hall counts as tier 3.
   - **Think order, as in Phaser:**
     1. Train a worker if `workers < target` and the Hall queue is empty.
     2. Build, using the last worker as the builder once there are 4 or more workers:
        - Skip if the builder is already building.
        - If there is an unfinished foundation, the builder resumes it.
        - Otherwise go through the list Barracks, Farm, Range:
          - Barracks if there is none.
          - Farm if free population is 1 or less (3 or less on Hard) and the limit is below the cap.
          - Range if there is none.
        - Sites are passable cells 3-9 cells from the Hall, nearest first to the Hall + offset × dir. The offsets are Barracks (6,2), Farm (4,4) and Range (6,-3), from `computer.ts:21-28`. This generalises `MapTerrain.BuildSites`.
        - Placement uses the `PlacementError` radius rules with fog ignored, plus a reachability check.
        - If every site is blocked, nothing is charged and the build is retried at the next think.
     3. Gather by worker index, in the order gold, wood, stone, gold, then gold for the rest. Builders are skipped.
     4. Train the army. Producers are Ready buildings with `queued < (Hard ? 2 : 1)`:
        - The Range trains if `ranged × 3 < army`. Otherwise the first available Barracks trains, else the first available producer.
        - The Barracks cycle is blade, blade, polearm. The Range cycle is ranged, ranged, ranged (D-133-06a).
        - The recruit counter goes up on each success.
     5. Maneuver:
        - The reserve is every army unit whose order is not `Raid`, in id order.
        - If the computer sees an intruder within 7 cells (`d² < 49`, not a worker, lowest id), each `Idle` reserve unit more than 3 cells from it gets `Issue(..., "Advance", intruder cell)`. The think then returns.
        - Otherwise a wave departs if `tick ≥ nextAssault` and `reserve ≥ guard + 4`. It takes the first `min(wave, reserve − guard)` reserve units and gives them `order = "Raid"`, `work = 0`. Then `nextAssault = tick + interval`.
        - Raid already heads for the enemy base and prefers workers on Hard (AI-094 knob). Raid units are never retasked.
   - **Save (proposed D-135-02): no save-format change.** The checkpoint lives on the computer Hall's unused fields:
     - `hall.work` holds `nextAssault`, with 0 meaning the plan's first wave;
     - `hall.cargo` holds `recruits`;
     - the attacking set is the units whose order is `Raid`.
     - I checked that nothing in Rules, Runtime or `MatchSaveStore.IsValid` reads or writes a Hall's `work` or `cargo`.
     - The tick-0 JSON and old saves stay byte-identical, and the golden SHA and `AI143_SKIRMISH_START` are untouched.
     - This follows the existing pattern: Defend uses `cargo` and `queued`, Repair uses `cooldown`, and AI-081 uses the bits in `resource`.
     - AI-136 will need somewhere to store its seed. That should go to the Architect: a versioned `computer` block, or another Hall field.
   - **D-143-01 (proposed D-135-01):**
     - Keep `NewMatchOnMap` as a fixture-only start. `AI117B_START`, `WALK`, `DEPOSITS` and `GATHER` are expected to stay identical. This still has to be checked in a run.
     - Re-pin `AI117B_RAID` (`computer_reaches_base_every_site`) onto `NewMatch(setup, SkirmishDefaults())`, because the new brain also runs on `NewMatchOnMap` matches.

### Open issues

1. **`AI143_SKIRMISH_RUN` must change.**
   - It prints the 3000-tick skirmish bank `1110,2680,1525`, which is the hoarding AI-135 removes.
   - It is skirmish-only but not an `AI117B_*` line, so under the brief it needs an explicit coordinator or Architect OK to re-pin.
   - The alternative is to keep it byte-identical by running it with the AI-009 think. I do not recommend that, because that path is unreachable in play.
2. **Phaser ADL quirk.** Worker `ws[0]` places the Barracks and then the Farm on the same tick, yet the Barracks still finishes at 152.
   - Before porting the ADL I need to confirm Phaser's construction rule: does a foundation progress with no builder, or do several foundations build together?
   - Unity's `BuildTick` needs an adjacent builder, so a literal port would leave the Unity Barracks unbuilt.
   - The answer decides whether the Unity ADL resumes the Barracks build. Any difference from A4 is a review failure, so this should go to the Architect if the rules differ.
3. **No hero.** Phaser trains a hero (`vanguard`) at army ≥ 8 with progression off (`computer.ts:187`). Unity has no hero until AI-039. This is a new deviation to register (D-135-03).
4. Not started: the code, the fixtures (`computer_skirmish_spends`, `computer_skirmish_waves`, `computer_pop_capped_builds_farm`, the blocked-site reject, save/restore mid-wave, both races × 3 difficulties, first-land unchanged), the `AI135_SKIRMISH_PASSIVE` and `AI135_SKIRMISH_ACTIVE` lines, and the candidate run.

### Last verifier result

- Parent `b2c09a7`: exit 0, 373 keys, all `=1`, 250 pinned lines.
- Candidate: not run, because there is no code yet.

### Exact next action

Resume AI-135 in `.tmp/ai135-unity-20261210` on branch `ai135-staging`:
1. Answer open issue 2 by reading the `src/server/match.ts` construction step.
2. Implement `Simulation/FirstMatchComputer.cs` and the ruleset gate in `ThinkComputer`, following the design above.
3. Add the fixtures and the `AI135_*` lines.
4. Run the verifier with `Start-Process -Wait` and diff against `parent.lines`.
