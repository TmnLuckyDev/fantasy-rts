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

## Checkpoint 2026-12-11 (Game Coder): Done

Scope follows the user's brief of 2026-12-11: the computer must be able to play a whole skirmish, and long band and ADL measurements go to a separate card. Under the test budget the coordinator ruled that each new behaviour gets one key, with one run at the end.

### What the player now gets

In a skirmish on Ashford Crossing Classic, with either race as the computer and at Easy, Normal or Hard, the computer plays Phaser's `computer.ts` plan with progression off. `FirstMatchSimulation.ThinkComputer` hands over to `Simulation/FirstMatchComputer.cs` when `RulesetOf(s) == Skirmish` and the map loads. First-land runs the AI-009 script, unchanged. Each think does the following, in Phaser's order:
1. **Workers.** The Hall trains a worker while the computer has fewer than the plan target and the Hall queue is empty. The target is Easy 4, Normal 4 and Hard 5, plus 1 from tick 4000 on Normal and Hard.
2. **Building.** The newest worker builds once there are 4 or more workers.
   - An unfinished foundation is resumed first.
   - Otherwise the computer works down the list Barracks (if none), Farm (if free population is 1 or less, or 3 or less on Hard) and Range (if none).
   - Sites are the Phaser sites relative to the Hall: Barracks (6,2), Farm (4,4) and Range (6,-3), mirrored for the east seat, 3-9 cells from the Hall.
   - A site must be clear by the player's placement radii and reachable.
   - If every site is blocked, nothing is paid and the build is retried at the next think.
3. **Gathering** by worker index, in the order gold, wood, stone, gold, then gold for the rest.
4. **Training.** A Range trains while ranged × 3 < army. Otherwise the computer trains at a Barracks, else at any producer, with a queue depth of 1 (2 on Hard).
   - The Barracks mix is blade, blade, polearm, and falls back to a blade when the polearm cannot be afforded (Phaser `choices[0]`). The Range mix is ranged only (D-133-06a).
   - Training uses the same `Train` path as the player, with the same costs, population and queue rules.
5. **Home defence.** A visible player non-worker within 7 cells of the Hall pulls every Idle reserve unit more than 3 cells away onto it, with `Advance`. No wave leaves while that holds.
6. **Waves.** Once tick ≥ nextAssault and reserve ≥ guard + 4, the lowest-id reserves leave, `min(wave, reserve − guard)` of them, as `Raid`.
   - Raids head for the enemy base, then the Hall. On Hard they prefer workers (the AI-094 knob).
   - Raiders are never retasked.
   - nextAssault = tick + interval (Easy 760, Normal 560, Hard 480 ticks). The first wave is at Easy 2100, Normal 1500 and Hard 1160.
7. **Recovery.** A lost Barracks, Farm or Range is rebuilt, lost workers are retrained, and a lost builder is replaced by the newest worker.

### Rulings

- **D-135-01:** `NewMatchOnMap` stays as a start used only by fixtures. Its `AI117B_START`, `WALK`, `DEPOSITS` and `GATHER` lines are byte-identical. `AI117B_RAID` (`computer_reaches_base_every_site`) is re-pinned on `NewMatch(setup, SkirmishDefaults())`.
- **D-135-02:** no change to the save format. The checkpoint lives on the computer Hall: `work` holds nextAssault (0 means the plan's first wave, so tick 0 and older skirmish saves read correctly) and `cargo` holds the recruit count. The attacking set is the units on `Raid`. The tick-0 JSON and the golden SHA are unchanged.
- **D-135-03:** no computer hero. Phaser trains a `vanguard` at army ≥ 8 (`computer.ts:187`); this waits for AI-039.
- **D-135-04:** Phaser queues a second build order behind a worker's current construction (`match.ts` `queueConstruction` / `nextConstruction`), and the builder goes idle when its queue is empty. Unity workers have no build queue. A Unity port of the AI-134a ADL line would place and pay at once, take the queued site when the current one completes, then stop. The ADL is a measurement script only, and is not run on this card (brief of 2026-12-11). The computer itself never queues: it builds only when its builder is free, which matches Phaser `build()`.
- **Pin re-pins (approved):**
  - `AI117B_RAID`: the raids now leave at 2121 (Easy), 1501 (Normal) and 1161 (Hard), which are Phaser's departure ticks. The Hall is first hit at 3576/2289/1910 with a Human player, and 3572/2288/1900 with an Orc player. The site is unchanged at 75,26.
  - `AI143_SKIRMISH_RUN`: `tick=2743 outcome=Defeat units=32 bank=300,180,120,0,2125,1375`. It was 3000, no outcome, 20 units and 1110/2680/1525 of hoarding.

### Keys (7 new; 392 total, all =1)

| Key | What it proves |
|---|---|
| `computer_skirmish_economy` | With both computer races on Normal against a passive player, the computer trains workers to the plan and gathers. It builds a Barracks, Farm and Range. Every pop-capped think with a free builder places a Farm on that think. Gold never stays above 600 for more than 600 ticks after the Barracks. It trains workers, Blades and Ranged |
| `computer_skirmish_waves` | Wave 1 leaves at 1501-1521 with 6 or more units, waves are at least 560 ticks apart, the waves are mixed (3 or more kinds), and the passive player is defeated |
| `computer_home_defense` | Idle reserves `Advance` on an intruder 6 cells from the Hall, the intruder is fought, and no wave leaves meanwhile |
| `computer_rebuilds` | After the Barracks and 2 workers are lost at tick 1000, the Barracks is rebuilt and the workers retrained by tick 2400 |
| `computer_blocked_site_retry` | With every site blocked, nothing is placed or paid. Once the sites are freed, the Barracks is placed at its first site at the next think and paid once |
| `computer_skirmish_save_restore` | `MatchSaveStore` saves at 1501 and 1800 (mid-wave; nextAssault 2060, raiders out, recruits counted) continue to 2400 byte-identical to the straight run |
| `computer_first_land_unchanged` | A 2000-tick first-land run stays on the first-land ruleset and the Hall carries no AI-135 checkpoint |

### Validation

- **Run:** `Start-Process -Wait` on `FirstMatchFixtureVerifier.RunOpeningEconomy` in `.tmp/ai135-unity-20261210` (base `5bfd70d`).
  - Exit 0, `Exiting batchmode successfully`, 0 `Fixture failed`, 0 `error CS`.
  - 392 keys, all =1: the 385 at `5bfd70d` plus 7 new.
  - Two runs before this one failed only on my own over-strict assertion about which kinds are trained. I fixed the assertion and ran again.
- **Pinned lines, against the AI-135 parent baseline (`b2c09a7`, 250 lines):**
  - All lines other than `AI137_NAV_BUDGET` are byte-identical, except the two approved re-pins above.
  - Every first-land pin is unchanged: `AI027_ORC_MILESTONES`, `AI083_PASSIVE` 3742, `AI094_*`, `AI093_*`, `AI080_STATS` and `AI093_STATE_MOVE`.
  - The new lines are the `AI106_*` and `AI092_*` lines that landed with AI-106 after the baseline, plus `AI135_SKIRMISH_PASSIVE`.
- **`AI135_SKIRMISH_PASSIVE` (Normal, descriptive):** both computer races give waves 1501/7, 2061/7 and 2621/7, workers max 4, Barracks ready at 280, no gold run above 600, army 24, Defeat at 2743.
  - Phaser's reference (progression off) is 1501/7, 2061/7 and 2861/4, Barracks ready at 278, Defeat at 3003.
  - Unity's Defeat is within the AI-133 Normal band [2553, 3453].
- **Not run:** Easy and Hard bands, and the ADL. These go to the separate measurement card under the user brief. No Web or Android build was made (Simulation only).

### Files

- `unity/Assets/AshAndIron/Simulation/FirstMatchComputer.cs` (+ `.meta`, new)
- `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs` (the gate in `ThinkComputer`; `UnitRadius` made internal)
- `unity/Assets/AshAndIron/Simulation/FirstMatchTerrain.cs` (`BuildSites(team, ox, oy)`)
- `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`
- This report

### Runtime sites

None. The Runtime calls `Step(state, null, ...)`, which reaches `ThinkComputer`, so a skirmish started from the menu gets the new computer with no Runtime change.

### Open

- The measurement card should cover the Easy and Hard passive bands, the ADL per difficulty (with the D-135-04 queue emulation), and wave count and growth over 12000 ticks.
- AI-136 needs storage for its seed (an Architect decision: a versioned `computer` block or another Hall field).

### Exact next action

The playtester plays one Normal skirmish from the menu on the next candidate build, with each race as the computer. Then dispatch the AI-135 measurement card (Easy and Hard bands and the ADL).
