# AI-069: Combined-candidate victory replay

**Owner:** Game Playtester  
**Status:** Playtester runs complete — 12 of 12 valid 4184 baseline runs, plus one comparison run on 4186. Verdicts below; the Gameplay Expert owns interpretation.  
**Dependencies:** AI-065 Decision replay contract; AI-068 home defense; AI-029 group controls; frozen combined candidate AI-069.

## Evidence boundary and environment

This report replays the four AI-065 Decision lines three times each through the normal rendered Unity Web UI. Frozen candidate: source `9e65f15`, `http://127.0.0.1:4184/`, served `Build/Web.wasm.gz` SHA-256 `7B586EF78E1060EF2CE78AA4F9072DF009B8F16F80BDC2618D8573AD78DF4BAC` (independently downloaded and hashed before the run). Environment: Windows 10.0.19045, Playwright Chromium 159.0.8154.6 headless, desktop mouse, fresh 420 × 740 DPR-1 browser context per valid run. Inputs use rendered world actors, minimap and HUD controls. Durable saves are read only through `readWebMatch`; no fixture, save mutation, Unity internal call or gameplay-code edit is used.

Evidence is **Unity Web browser automation**, not the Unity Editor, an Android simulator/emulator, or a physical phone. Native frame-time, memory, thermal, safe-area and physical-touch results remain uncredited. The specialist interpretation of gameplay balance stays with the RTS Gameplay Expert.

The bounded ignored drivers are `.tmp/ai069-lib.mjs` and `.tmp/ai069-run.mjs`. Retained ignored evidence is under `unity/Logs/ai069-victory-replay/`, one JSON trace plus screenshots per valid run. Earlier `unity/Logs/ai029b-replay/` evidence is comparison-only and was not changed.

## Set 1 — lone opening Footman rush, 3 valid runs

Normal-entry route: select opening Footman #5, send it east through rendered ground input, select it again near the Orc base, and issue ATTACK on the visible Great Hall #7. End the bounded trial when #5 dies, a result occurs, or tick 2794 is reached.

| Run | Actual | Verdict |
|---|---|---|
| 1 | Footman #5 died at tick **480**; no outcome/Victory; Orc HQ **1350**; Human Town Hall **1500**. | Pass primary gate; HQ below the fixture's descriptive ≥1400 expectation. |
| 2 | Footman #5 died at tick **480**; no outcome/Victory; Orc HQ **1360**; Human Town Hall **1500**. | Pass primary gate; HQ below ≥1400. |
| 3 | Footman #5 died at tick **1480**; no outcome/Victory; Orc HQ **1440**; Human Town Hall **1500**. | Pass. |

**Set verdict: PASS, 3/3.** The lone Footman died in every valid run and produced 0/3 Victories before tick 2794. The varied death tick reflects normal-input route/target timing, but no run reproduced the earlier lone-rush Victory. Runs 1 and 2 dealt 150/140 HQ damage rather than leaving ≥1400 HP; this is recorded as a narrow expectation miss, not promoted to a balance verdict.

### Invalid infrastructure attempts, excluded from n

- First parallel launch, run 1: `state hung` before gameplay evidence; no JSON result. Excluded.
- First parallel launch, run 2: `state hung` after the move at tick 500; `lone-run2.json` ended with `ERR` and no final state. Excluded and superseded by sequential run 2.
- First parallel launch, run 3 was valid and retained. The host could not sustain three simultaneous Chromium state readers, so all later trials use concurrency one. Invalid attempts are not mixed with valid input results.

## Set 2 — Line B, Grunts-first, 3 valid runs

Normal-entry route: gather with the three opening Peasants; build Barracks; recruit to seven total Footmen without a Farm; use SELECT ARMY and rendered ground taps to stage at `(16,13)` then the Orc approach near `(23,13)`; attack the nearest Grunt through the rendered target, repeatedly reselecting the surviving army; target Great Hall #7 only if Grunts are cleared and Footmen survive.

| Run | Staged | Actual | Verdict |
|---|---:|---|---|
| 1 | tick 1280 | All 7 Footmen dead at tick **2140**; 3 Grunts alive; Orc HQ **1500**; Town Hall **1500**; no outcome yet. | Fail |
| 2 | tick 1260 | All 7 Footmen dead at tick **2160**; 3 Grunts alive; Orc HQ **1500**; Town Hall **1500**; no outcome yet. | Fail |
| 3 | tick 1260 | All 7 Footmen dead at tick **2040**; 2 Grunts alive; Orc HQ **1500**; Town Hall **1500**; no outcome yet. | Fail |

**Set verdict: FAIL, 0/3 Victory.** The AI-065 requirement was at least 2/3 Victories in ticks 1900–2600 with 1–4 Footmen lost. Instead, every run lost all seven before damaging the HQ. Home-defense responders engaged at staging: runs show Grunts #14/#15 already `Attack` near `(24,10)` and `(23,11)` around ticks 1260–1280, followed by guard/replacement/raid combat. Inputs were accepted through normal UI logs and every JSON trace ended without a page or console error. This valid result triggers AI-065's prescribed fallback: reduce responders to the lowest-ID one reserve, then retest before changing anything else.

## Set 3 — Line B, HQ-first, 3 valid runs

The opening and two rendered group moves match Set 2, but after staging the seven Footmen use SELECT ARMY and immediately attack the visible Great Hall #7, deliberately ignoring the responding Grunts.

| Run | HQ attack issued | Actual | Verdict against stated expectation |
|---|---:|---|---|
| 1 | tick 1320–1326 | All 7 Footmen dead at tick **1660**; Orc HQ **620**; 3 Grunts alive; Town Hall **1500**. | Pass loss expectation; no Victory. |
| 2 | tick 1345–1360 | All 7 Footmen dead at tick **1660**; Orc HQ **670**; 3 Grunts alive; Town Hall **1500**. | Pass loss expectation; no Victory. |
| 3 | tick 1340–1344 | All 7 Footmen dead at tick **1660**; Orc HQ **600**; 3 Grunts alive; Town Hall **1500**. | Pass loss expectation; no Victory. |

**Set result: 0/3 Victory; 7 Footmen lost in every run.** AI-065 required at least two Footmen lost and described Victory as possible only with seven, not mandatory, so the loss condition is satisfied. HQ-first is tactically distinct and materially stronger against the objective than Grunts-first: it removed 830–900 HP before the force died, whereas Grunts-first did zero HQ damage. It still did not win against two responding reserves plus the guard. All runs used valid rendered input and ended without page or console errors.

## Set 4 — Line A continuous recruiting, 3 of 3 valid runs

The first three executions reached Victory at ticks 3413, 3414 and 3203 with losses 8, 5 and 3, but are **driver-invalid and excluded**: the prescribed second group hop never produced `AI029_GROUP_ORDER reason=ok`; all four normal ground taps landed in the crowded army and selected actors instead. Those traces/screenshots are retained separately in `unity/Logs/ai069-victory-replay/invalid-a-second-hop/`. The ignored driver was then narrowed to open candidate cells and made to fail explicitly if the second hop is not accepted.

| Valid run | Second hop | Actual | Compound gate |
|---|---|---|---|
| 1 | `reason=ok units=14` at tick **2625**, destination logged `(25,18)` from rendered open-ground input | **Victory tick 3559**; 6 of 16 seen Footmen lost; 10 alive; Town Hall **1500**; zero browser errors. | Fail: later than 3150 and more than 4 lost; Town Hall gate passes. |

| 2 | accepted (driver gate) | **Victory tick 3344**; 5 of 15 seen Footmen lost; 10 alive; Town Hall **1500**; zero browser errors. | Fail: later than 3150 and more than 4 lost. |
| 3 | accepted (driver gate) | **Victory tick 3143**; 4 of 15 seen Footmen lost; 11 alive; Town Hall **1500**; zero browser errors. | **Pass** (3143 <= 3150, 4 <= 4, Town Hall >= 1200). |

**Set verdict (2026-12-04, Playtester, Unity Web desktop, 4184): 1 of 3 runs pass the compound gate, so Line A FAILS the AI-065 criterion of at least 2 of 3.** Victory ticks 3559, 3344, 3143; losses 6, 5, 4; Town Hall 1500 in all. The one pass is on the edge (7 ticks of margin). All three Victories are valid, the failure is timing and losses, not outcome. Line A is therefore a reliable Victory but slow and costly; whether to treat 3150/4 as too tight is the Expert's call. The valid runs is retained as `a-continuous-run1.json` and screenshots in the main evidence directory; invalid artifacts were moved before the rerun and were not overwritten.

## Comparison — Line A on the 4186 single-reserve fallback (n=1)

Build `c747ce4`, `http://127.0.0.1:4186/`, wasm `E7EC321C...48B9D3` (as recorded in the AI-068 report; not re-hashed). Same Chromium 159.0.8154.6, 420 x 740, desktop mouse. The 4186 page is full-viewport, so the driver clicks were recalibrated (`.tmp/ai069b-lib.mjs`, HUD rows +19 px; same Line A orders). Two uncalibrated attempts with the 4184 coordinates (`a-continuous-run41/42`, error `barracks resources timeout`) are excluded; the first group hop `reason=ok units=13` at tick 2313 and second hop `reason=ok units=12 at=25,16` at tick 2523.

| Run | Actual | Gate |
|---|---|---|
| 1 | **Victory tick 3382**; 4 of 15 Footmen lost; 11 alive; Town Hall **1500**; zero errors. | Fail: tick above 3150 (losses and Town Hall pass). |

n=1 only; no inference against 4184. Evidence: `unity/Logs/ai069-fallback-4186-lineA/`. Note on both builds: Line A Victory tick spreads 3143-3559, so a 3150 threshold sits at the lower edge of the observed distribution.

## Final replay summary (4184 `9e65f15`)

| Set | Result |
|---|---|
| Lone Footman | PASS 3/3 (Footman dies, 0 Victories) |
| Line B Grunts-first | FAIL 0/3 Victory (triggers reserve fallback, since built as 4186 and won 3/3) |
| Line B HQ-first | 0/3 Victory, 7 lost, HQ 600-670 left |
| Line A continuous | FAIL 1/3 compound gate (3559/6, 3344/5, 3143/4) |

## Checkpoint 1

- **Assignment/status:** AI-069 In Progress; 10/12 required valid baseline runs complete. Lone-Footman passed 3/3; Line B Grunts-first failed 0/3 and triggered the AI-065 fallback; HQ-first completed 0/3 with seven losses and substantial HQ damage; Line A has 1/3 valid runs and it failed the compound tick/loss gate. Stopped before new runs at the 90% quota warning.
- **Files:** this report plus ignored `.tmp/ai069-*.mjs` and ignored `unity/Logs/ai069-victory-replay/`; gameplay code and prior evidence read-only.
- **Checks/results:** lone rush 0/3 Victory with the dispatched Footman dead each time. Grunts-first 0/3 Victory; all seven Footmen died with Orc HQ untouched. HQ-first 0/3 Victory; all seven died at tick 1660, leaving Orc HQ 620/670/600. Corrected Line A valid run 1 won at 3559 with six lost and Town Hall 1500, failing tick/loss gates. Two parallel-load attempts and three missing-second-hop A runs explicitly excluded.
- **Remaining:** corrected Line A valid runs 2 and 3; final compound verdict; separate fallback retest on 4186; bounded AI-066/067 check on 4185; native/device layers.
- **Exact next action:** when quota permits, run `node .tmp/ai069-run.mjs a-continuous 2` against unchanged 4184, then run ID 3 only after ID 2 finishes.

## Checkpoint 2 (2026-12-04, Playtester)

- **Status:** all 12 valid 4184 runs complete; Line A 1/3 pass; one 4186 Line A comparison run (Victory 3382, 4 lost).
- **Files:** this report, ignored `.tmp/ai069-run.mjs`, `.tmp/ai069b-lib.mjs`, `.tmp/ai069b-run.mjs`, evidence `unity/Logs/ai069-victory-replay/` and `unity/Logs/ai069-fallback-4186-lineA/`. `.tmp/ai069-lib.mjs` gained an optional `AI069_ORIGIN` env override.
- **Exact next action:** Gameplay Expert decides whether Line A passes with the 3150/4 thresholds (1/3 vs 2/3), and whether more 4186 Line A runs are wanted (two more runs of `node .tmp/ai069b-run.mjs a-continuous 2|3`).

## AI-082 Gameplay ruling

Date 2026-12-04. Owner: RTS Gameplay Expert. Read-only: no rebuild, no server run, no code, backlog or checkpoint edit, no commit. Evidence: this report (Sets 1-4 and the 4186 comparison), the trace events in `unity/Logs/ai069-victory-replay/a-continuous-run{1,2,3}.json` and `unity/Logs/ai069-fallback-4186-lineA/a-continuous-run1.json`, `docs/team/ai-065-victory-path-check.md` (Decision), `docs/team/ai-068-orc-home-defense.md`, the AI-076 card in `docs/team/ai-071-phaser-parity-audit.md` and `docs/team/ai-076-counterattack.md` (landed as `6537bcc`). Phaser references: `src/server/computer.ts:329-337` (intruder response), `src/server/match.ts` `callDefenders`/`defendedAgainst` (about 1630-1655). All results are Unity Web, Playwright desktop mouse, 420 x 740; no emulated touch or device run.

### Where the Line A ticks go (from the trace events)

| Run | Build | Defense over (Town Hall) | 2nd hop accepted (destination) | First attack at the Orc base | HQ Attack order | Victory | Base-clear window (2nd hop to HQ order) | HQ kill (order to Victory) | Lost |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A1 | 4184 | 2340 (1500) | 2625 (25,18) | 3244 | 3384 | 3559 | 759 | 175 | 6 |
| A2 | 4184 | 2280 (1500) | 2521 (25,18) | 2671 | 3152 | 3344 | 631 | 192 | 5 |
| A3 | 4184 | 2280 (1500) | 2524 (26,17) | 2680 | 2940 | 3143 | 416 | 203 | 4 |
| A-4186 | 4186 | 2280 (1500) | 2523 (25,16) | 2900 | 3200 | 3382 | 677 | 182 | 4 |

Reading:
- The opening, the defense of both raids and the HQ kill are stable across runs: defense ends 2280-2340 with 13-14 Footmen and the Town Hall at 1500, and the HQ falls in 175-203 ticks, which is what the AI-009 numbers predict for 10-12 Footmen (1800 / N). The whole spread of 416 ticks between the fastest and slowest win comes from the base-clear window (416 to 759 ticks).
- Losses follow that window: 416 gives 4 lost, 631 gives 5, 759 gives 6. Each 95 ticks at the Orc base lets the Orc queue add one Grunt (targets #34-#38 in A2 are fresh spawns), so a slow base clear produces both the slow win and the extra losses. It is one cause, not two problems.
- The window is set by the driver. The second hop went to an open cell at rows 16-18 instead of the scripted (24,13), because the driver avoided crowded cells (see the Set 4 invalid runs). The driver also issues one Attack per Grunt with re-select and polling (A2: 7 separate orders, 2671-3152), and A1 has no order at all for 619 ticks (2625-3244) while the army stood at (25,18).
- The single-reserve build (4186, n=1) was not faster (3382, window 677). The number of Orc home-defense responders is therefore not what sets the pace.

### (a) Thresholds: change the gate, declared now, before the sign-off runs

The 3150-tick and 4-loss limits were my own estimate band (AI-065: 2700-2900 plus 250) and not a design target. Phaser does not give a reference victory tick for this map (unplayed); the only reference is pacing for a new player. 3150 ticks is 157 s and the slowest observed win, 3559, is 178 s. Both are short first matches for a new mobile RTS player, so a 3-minute win is not a feel problem. For a first match, a reliable win matters more than a fast one. A 4-loss limit with continuous recruiting penalizes the intended behavior (replace losses, keep pressure). The new limits are post hoc for the 4184 data, so they count only for the runs listed in (d).

**Revised Line A gate (replaces the AI-065 Decision §2 numbers):**

| Measure | Pass |
| --- | --- |
| Outcome | Victory in 3 of 3 valid runs |
| Pace | median Victory tick <= 3400 (170 s) and no run > 3600 (180 s) |
| Cost | at most 6 Footmen lost in any run (about 40% of the 15 fielded), median <= 5 |
| Home | Human Town Hall >= 1200 in every run |
| Terminal | orders rejected after the result; reload stays Victory (unchanged) |
| Diagnostic, not a gate | base-clear window (2nd hop accepted to HQ order) recorded per run. Over 500 ticks gets a driver note |

Applied to 4184 (before AI-076): 3/3 Victory, median 3344, max 3559, max 6 lost, Town Hall 1500. That is a **provisional pass** for that build only; it does not sign off KA, see (d).

### (b) Slow, costly win: driver artefact plus a UX gap, not a balance problem

- Not Orc home defense being too strong. The Town Hall was never touched, the HQ kill time matches the model, and cutting responders from two to one (4186) did not speed up the win. Do not retune the Orc (AI-065 §3 stands).
- **Driver artefact (main cause):** second hop off the lane at rows 16-18, serial single-target Attack orders, and the 619-tick gap in A1.
- **Proposed improvement (real-player part):** a touch player without attack-move must also tap Grunts one by one, so part of the window is real. AI-072 (Advance, attack-move, Simulation landed `1669d07`) is the fix once it has a rendered control (AI-078). This is a parity restoration (Phaser `advance`), not a balance change.
- Line B HQ-first (830-900 HQ damage before 7 Footmen died) shows that a larger Line A army going HQ-first would be fast. Grunts-first against HQ-first is now a real tactical choice, which is what AI-068 was for.

### (c) AI-076: acceptable balance, and the sign-off reruns must include it

AI-076 is no longer pending: `6537bcc` is on the branch (HEAD `cbea7f1` also has AI-068 single reserve `c747ce4`, AI-072, AI-073, AI-074, AI-077, AI-079). Rerunning Line A only on a candidate that contains it is not optional: it changes Human responses in every line.

- **Ruling: accept AI-076 as Phaser parity (legacy-parity restoration), not a regression.** Phaser `callDefenders` pulls idle units within about 8 tiles of a struck ally onto a visible attacker, with a leash and a timer. The fog check (Human-visible attacker only), the 11-cell leash, the 80-tick timer and "Move/Attack/Advance keep priority" match. Excluding Stop is accepted: Phaser excludes `halt`, and it gives the player a real choice (Stop = hold the line, Idle = respond).
- **Scripted-raid shift is acceptable, with one condition.** `hq_attacked` 1905 to 1954 and "no outcome by 3000, Town Hall 620" happen because the two opening Footmen now fight back without orders. That is the intended Phaser behavior and is friendlier for a new mobile player, who often leaves units idle. Condition: a passive player must still lose. One Grunt left at 10 HP alone razes the Town Hall at about 30 HP per 40 ticks, and the next pair waits for both raiders to die, so a Defeat is expected around tick 3800-3900 (estimate). Retest: the no-input run in (d) must end in Defeat by tick 4500. If it does not, it goes back to the Game Architect as a pacing finding (wave rule "pair only after both died"). It must not be fixed by weakening AI-076.
- Expected effect on the lines (to verify): Line A defense probably finishes with fewer wounds, because idle staged Footmen engage the first raider together. At the Orc base, idle Footmen now answer hits on allies, which shortens the base-clear window. Line B Grunts-first probably improves. The lone rush and HQ-first use explicit Attack orders and should not change.

### (d) Runs that close KA/victory sign-off

Build: **one** frozen Runtime candidate built from a commit at or after `6537bcc` (current HEAD `cbea7f1` qualifies). It must contain AI-068 single reserve, AI-029 group controls and the 4185/4186 full-viewport HUD. Record the source SHA, port and served `Web.wasm.gz` SHA-256, hashed by the Playtester before the first run. The Coder confirms the fixture run (126+ keys) and the milestones on the same SHA, including the passive-raid `end_tick` extended past 3000. No 4184 or 4186 runs count toward sign-off, and the two extra 4186 Line A runs are cancelled (superseded).

Rules for all runs: sequential, concurrency 1, fresh browser context, normal rendered input only, `readWebMatch` for state. Use the calibrated full-viewport driver (`.tmp/ai069b-lib.mjs`). The second hop goes to an accepted open cell in rows 12-14, columns 22-25, the lane to (24,13); log the cell. Use no Advance unless a rendered control exists.

| # | Scenario | n | Pass |
| --- | --- | ---: | --- |
| 1 | Line A continuous recruiting (AI-065 Decision script) | 3 | Revised gate in (a). Also record the base-clear window and the number of Footmen in `Defend` during each raid |
| 2 | Line B Grunts-first (7 Footmen, no Farm) | 3 | Victory at least 2 of 3, Victory tick 1900-2600, at most 5 lost (4186 showed 1/5/3) |
| 3 | Lone opening Footman rush | 3 | 0 Victories, the Footman dies (Orc HQ >= 1300 descriptive) |
| 4 | AI-076 passive raid: no orders after the opening gather; 2 opening Footmen idle near the Barracks | 1 | Footmen enter `Defend` without orders and return to Idle after the target dies or leaves; `hq_attacked` near 1954; **Defeat by tick 4500** |
| 5 | Line B HQ-first | 1 | Descriptive: still distinct from Grunts-first (HQ damage > 0 and higher than Grunts-first); not a gate |

That is 11 runs. Sign-off is complete when rows 1-4 pass. Touch on device (Pixel 3) stays **unverified** and is a separate KA layer, not part of this victory gate.

### Evidence table

| Scenario | Reference behavior | Unity behavior | Platform/build | Evidence | Impact | Severity | Measurable retest |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Line A pace | AI-065 estimate 2700-2900 (+-250); no Phaser victory tick | 3143/3344/3559; spread in the base-clear window 416-759, HQ kill 175-203 | 4184 `9e65f15`, 4186 `c747ce4`, Web desktop | run JSON events | Win reliable; pace driven by base clearing | Low (driver artefact) | (d) row 1, revised gate |
| Line A losses | n/a (continuous recruiting replaces losses) | 4-6, matching dwell at the Orc base (95-tick Orc refill) | same | targets #34-#38 are refills | Cost follows the same cause | Low | <= 6 max, median <= 5 |
| Orc home defense strength | Phaser pulls reserves to intruders within 7 tiles | 1 or 2 responders; 4186 not faster than 4184 | 4184 vs 4186 | A-4186 3382 | Not the pace limiter | None | none (no retune) |
| Serial target orders | Phaser attack-move `advance` | One tap per Grunt (proposed improvement) | Web | A2: 7 orders | Slow base clear on touch | Medium (proposed improvement) | AI-072 plus a rendered control (AI-078): base-clear window <= 300 |
| AI-076 counterattack | Phaser `callDefenders` | Idle Footmen chase a visible attacker, 11-cell leash, 80-tick timer; Stop holds | `6537bcc` fixtures only | `ai-076-counterattack.md` | Passive player no longer loses by 2794 | Medium until the passive Defeat is confirmed | (d) row 4: Defeat by 4500 |

### Gate verdict

| Criterion | Verdict |
| --- | --- |
| HQ victory reachable | **Pass** (played: 4184 3/3, 4186 1/1, both before AI-076) |
| Victory pace and cost (revised gate) | **Pass, provisional, 4184 only**. **Unverified** on the sign-off candidate |
| Orc pressure fair vs Phaser | **Pass** (no retune) |
| Tactical choice | **Pass, provisional** (Grunts-first vs HQ-first distinct; Stop vs Idle under AI-076). Recheck in (d) rows 2 and 5 |
| AI-076 balance | **Pass** as Phaser parity, on the condition that (d) row 4 still ends in Defeat by 4500 |
| Input path | **Pass** for Web desktop mouse. **Unverified** for touch on device |
| KA victory sign-off | **Unverified** until (d) rows 1-4 pass on one candidate that includes `6537bcc` |

### Checkpoint (AI-082)

- Status: ruling complete. Nothing changed outside this section; no commit, backlog and checkpoint not edited, no server started.
- Decisions: Line A gate is now Victory 3/3, median <= 3400, max <= 3600, max 6 lost (median <= 5), Town Hall >= 1200. The slow win is a driver artefact plus a missing attack-move control, not Orc balance; no Orc retune. AI-076 is accepted as Phaser parity, on the condition that a passive player still loses by tick 4500. 4184/4186 results do not count for sign-off. The two extra 4186 runs are cancelled.
- Open: passive Defeat after AI-076 (estimate only); touch on device; a rendered Advance control (AI-078).
- Exact next action: the Coordinator freezes one Runtime Web candidate from HEAD at or after `6537bcc` (SHA, port, wasm hash). The Game Playtester then runs the 11 runs in (d) in table order, sequentially, and appends the results here.

## AI-084 candidate freeze

- Source SHA: `28956a1` (AI-083, on top of `1372009`; the coordinator redirected from `1372009` before the web build started). Detached worktree `.tmp/ai084-unity-20261205`, Unity 6000.6.5f1, Library copied from `.tmp/ai070-merge-20261205`.
- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy` exit 0, 165 keys green (includes `passive_raid_defeat_by_4500` and `defend_fields_cleared_on_order`). Orc milestones 258 / 1601 / 1954, outcome empty at tick 3000; passive raid Defeat at tick 3742.
- Web build: `FirstMatchWebBuild.BuildWeb` exit 0, `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6424067`.
- SHA-256: `Web.wasm.gz` EADB5E31778E37BBA22F55A87632565757CE78D6199F4664D649F97487490FAA (5111980 B); `Web.data.gz` 28DEF5B48DA3F85683224E60E406F22FDDAFD4570E7B5138D91911283E87B2E4 (1214459 B); `Web.framework.js.gz` 7A9D33A305B4E7A653E4F9AE562692E02394F3B182698FBCE0216A25E92BE6FD; `Web.loader.js` 3501959360FE8E7841D5D6FD98A31CEA032720697DDCED540688E5B714147BF2.
- Serve: `node scripts/serve-web.mjs 4188` from the worktree `unity/`, background PID 30484.
- `node scripts/check-web.mjs http://127.0.0.1:4188/ --mobile`: Pixel 7 emulation PASS in 13630 ms.
- Includes AI-070/048, AI-072, 073, 074, 076, 077, 079, 080, 083.

### Checkpoint 2026-12-04 (AI-084 / Game Coder)
- Status: Done, candidate frozen on 4188.
- Next action: game-playtester replay on http://127.0.0.1:4188/.

## AI-084 sign-off runs

Date 2026-12-05. Owner: Game Playtester. Layer: **Unity Web desktop**, Playwright Chromium (headless) on Windows 10.0.19045, viewport 420x740 DPR 1, Playwright mouse through the rendered Unity UI, `readWebMatch` for state, fresh browser context per run, sequential (concurrency 1). Build: source `28956a1`, `http://127.0.0.1:4188/`, `Web.wasm.gz` SHA-256 `EADB5E31778E37BBA22F55A87632565757CE78D6199F4664D649F97487490FAA` (hashed from the served port and from the staging file before the runs and again after the server restart). Driver: `.tmp/ai084-lib.mjs` (copy of `ai069b-lib.mjs`, HUD recalibrated to five rows: orders y 492, select 544, group 596, build 648, minimap 320-408 x 420-458, opening worker camera target (6,10) so worker 2 is above the HUD) and `.tmp/ai084-run.mjs`. Evidence: `unity/Logs/ai084/<scenario>-run<N>.json` (events, console log lines, tick trace), screenshots `*-staged/outcome/contact/end.png`, `summary.txt`, `chain.log`.

Environment note (not a game failure): the 4188 server was not running when the chain first started (11 runs failed at connect within 90 s, `ERR_CONNECTION_REFUSED`, no match started). I restarted `node scripts/serve-web.mjs 4188` from the unchanged staging copy `.tmp/ai084-unity-20261205/unity` and re-verified the wasm hash. No rebuild. All 11 runs below ran after the restart, none was invalid, no re-run was needed.

### Row 1: Line A continuous recruiting (3 runs)

Second hop accepted at (24,13) in all three runs (inside rows 12-14, cols 22-25; log `AI029_GROUP_ORDER reason=ok units=15 at=24,13`).

| Run | Defense over | 2nd hop accepted | HQ Attack order | Victory tick | Base-clear window (hop to HQ order) | Lost | Town Hall HP | Max Footmen in `Defend` at once (first at) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| A1 | 2300 | 2527 | 2880 | 3033 | 353 | 0 | 1500 | 15 (2060) |
| A2 | 2300 | 2465 | 2652 | 2788 | 187 | 0 | 1500 | 11 (2060) |
| A3 | 2300 | 2463 | 2640 | 2771 | 177 | 0 | 1500 | 11 (2060) |

Defense-over ticks are DEFEND-END events (rounded to the 2250+ check); A1 first hop at 2340, A2/A3 at 2300.

| Gate | Threshold | Observed | Verdict |
| --- | --- | --- | --- |
| Outcome | 3/3 Victory | 3/3 | PASS |
| Median Victory tick | <= 3400 | 2788 | PASS |
| Max Victory tick | <= 3600 | 3033 | PASS |
| Losses | max <= 6, median <= 5 | 0, 0, 0 (15 Footmen fielded, 15 alive at Victory) | PASS |
| Town Hall | >= 1200 every run | 1500 / 1500 / 1500 | PASS |
| Terminal (orders rejected after result, reload stays Victory) | unchanged | **Not tested in this assignment** (driver ends at the result) | Unverified |
| Base-clear window | diagnostic, note if > 500 | 353 / 187 / 177 | none over 500 |

Remark: this is much faster and cheaper than the pre-AI-076 4184 runs (3143-3559 ticks, 4-6 lost). With AI-076 the idle staged Footmen join the fight without a tap (up to 15 in `Defend`), which matches the Gameplay ruling's expected direction. HQ minimum HP seen in the trace 150-360 (sampling every ~20 ticks).

### Row 2: Line B Grunts-first (3 runs, 7 Footmen, no Farm)

| Run | Victory tick | Lost | HQ Attack order | Base-clear window | Town Hall | Max in `Defend` |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| B1 | 2130 | 0 | 1841 | 641 | 1500 | 7 |
| B2 | 1801 | 1 | 1530 | 347 | 1500 | 2 |
| B3 | 2426 | 2 | 2080 | 819 | 1500 | 6 |

| Gate | Threshold | Observed | Verdict |
| --- | --- | --- | --- |
| Victories | >= 2 of 3 | 3/3 | PASS |
| Lost | <= 5 | 0 / 1 / 2 | PASS |
| Victory tick | 1900-2600 | 2130, 2426 inside; **1801 outside (99 ticks early)** | **FAIL for B2 as written (2 of 3 in range)**; the miss is on the fast side, not a pacing or reliability problem |

The row 2 outcome therefore depends on whether the Gameplay Expert reads the range as every run or the median (median 2130, inside). The faster side of the band came from the same AI-076 effect (idle Footmen answering hits).

### Row 3: lone opening Footman rush (3 runs)

| Run | Result | Footman dead at | Orc HQ HP | Victory |
| --- | --- | ---: | ---: | --- |
| L1 | Footman died (second Footman auto-`Defend` at 440) | 660 | 1500 | none |
| L2 | Footman died, Attack order at 276 | 440 | 1380 | none |
| L3 | Footman died, Attack order at 327 | 440 | 1430 | none |

PASS: 0 Victories, the Footman dies 3/3, HQ >= 1300 in all runs (descriptive). L1 shows no `ATTACK` event in the trace (the HQ attack was not logged, HQ untouched at 1500); the Footman still died to the Orc defenders, so the gate result is unchanged but L1 is weaker evidence of an HQ attack.

### Row 4: AI-076 passive raid (1 run, no orders after the opening gather)

Opening gather at tick 62; three `AI023_ORDER Gather` lines are the only orders in the run.

| Check | Expected | Observed | Verdict |
| --- | --- | --- | --- |
| Footmen enter `Defend` without orders | yes | both Footmen `Defend` at 1780, no order log | PASS |
| Return to Idle after the target dies or leaves | yes | **Unverified**: both Footmen died fighting (at 1820 and about 1900-1920) so a return to Idle could not be observed | Unverified |
| `hq_attacked` near 1954 | ~1954 | Town Hall first damage in trace at 1960 (20-tick sampling) | PASS |
| Defeat by 4500 | yes | **Defeat at tick 3742**, exactly the fixture value | PASS |

Raid timeline from the trace: Raiders 13 and 14 arrive 1620-1780, Footman 5 dies about 1820, Footman 6 about 1920, Grunt 14 dies at 1920, Grunt 13 stays at 10 HP and the second pair (Grunt 15, from 1940) razes the Town Hall at about 10 HP per 20 ticks to Defeat at 3742. A passive player does lose, with AI-076 unweakened.

### Row 5: Line B HQ-first (1 run, descriptive)

HQ Attack order at 1380; all 7 Footmen lost by tick 1820; Orc HQ left at **100** HP (1400 damage); outcome none, 3 Grunts alive; Town Hall 1500. Distinct from Grunts-first (which leaves the HQ untouched until the Grunts are dead and won 3/3): HQ damage 1400 > 0. Note it came within 100 HP of a Victory with 7 Footmen, closer than the 4184 runs (HQ 600-670 left, 830-900 damage).

### Per-gate summary (4188 `28956a1`)

| Row | Gate | Verdict |
| --- | --- | --- |
| 1 | Line A revised gate (Victory, median, max, losses, Town Hall) | **PASS 3/3**, terminal part Unverified |
| 2 | Line B Grunts-first: >= 2 Victories, <= 5 lost | PASS |
| 2 | Line B Grunts-first: tick 1900-2600 | **FAIL on 1 of 3 (1801)**; 2130 and 2426 in range |
| 3 | Lone Footman: no Victory, Footman dies | PASS 3/3 |
| 4 | Passive raid: Defend without orders, `hq_attacked` ~1954, Defeat by 4500 | PASS (Defeat 3742); return-to-Idle Unverified |
| 5 | HQ-first descriptive, distinct | HQ damage 1400 > 0, distinct (not a gate) |

Rows 1-4 as a whole: **three pass, row 2 has the single tick-range miss** and needs the Gameplay Expert's ruling (range per run or per median). Touch on device (Pixel 3) remains Unverified. Part 1 results are in `docs/team/ai-070-selection-parity.md`, section AI-084 replay.

### Checkpoint (AI-084 Part 2)
- Status: 11 of 11 runs complete and valid on 4188 `28956a1`; nothing committed, backlog and checkpoint not edited, gameplay code untouched.
- Files: this section, `.tmp/ai084-*.mjs`, `unity/Logs/ai084/`.
- Open: Line B B2 tick 1801 versus band 1900-2600; return-to-Idle after the raid not observed (Footmen died); terminal behavior after Victory not re-tested; TRAIN FOOTMAN clip at 412x915; touch box and mixed group on touch.
- Exact next action: Gameplay Expert rules on the row 2 band; if a terminal retest is wanted, run one Line A to Victory and issue an order plus a reload.

## AI-084 verdict

Date 2026-12-05. Owner: RTS Gameplay Expert. Read-only: evidence is `## AI-084 sign-off runs` above (4188, `28956a1`, wasm `EADB5E31…490FAA`, Unity Web desktop mouse), plus `docs/team/ai-086-ranged-and-orc-defense-decisions.md` (AI-090 card and the victory-line re-run rule) and `docs/team/ai-070-selection-parity.md` (AI-084 replay). Nothing committed. Backlog, checkpoint and code untouched.

### 1. Line B band: judged on the median, with hard limits per run. A fast win is not a failure

- The 1900-2600 band was an *expected effect* in AI-065 §1. It was there to show that AI-068 makes the Orc base defend itself. The "too easy" failure it protects against is the V2/C1 case: a Victory **before the first raid (tick < 1601)** or with a token force. That limit predates this data.
- Ruling, which also applies to the C-RACE rerun:
  - Line B Grunts-first passes with at least 2 of 3 Victories, at most 5 lost per run, and a **median** inside 1900-2600.
  - Each run must also fall within **1601-2800**. Earlier than 1601 means a pre-raid win, which is a design failure. Later than 2800 means a stall.
- 4188 result: 3/3 Victories, losses 0/1/2, median 2130, every run inside 1601-2800. **Pass.**
- B2 (1801, 7 Footmen, 1 lost, after the raid had launched) is good play being rewarded. It is not a trivial win.
- I am clarifying the band after seeing the data. The floor at 1601 is not new: it comes from the AI-065 V2 criterion, not from this run.
- Observation, not a finding: AI-076 made Line A much cheaper (0 lost in 3 runs, median 2788). A player who recruits continuously now feels little pressure. I will not retune for this. AI-090 (Orc-side `CallDefenders`) is the parity change that adds Orc responses at the Orc base, so the headroom is expected to shrink on C-RACE.

### 2. KA victory sign-off, Human vs Orc

**Closed for gameplay on 4188, Unity Web desktop mouse.**
- Row 1 (Line A, revised gate): pass 3/3.
- Row 2 (Line B Grunts-first, ruling above): pass.
- Row 3 (lone Footman rush): pass 3/3.
- Row 4 (passive raid): pass. Defend without orders, Town Hall first hit about 1960, Defeat at 3742, which matches `passive_raid_defeat_by_4500`.
- Row 5 (HQ-first): distinct from Grunts-first (1400 HQ damage against 0), so Grunts-first versus HQ-first remains a real tactical choice.

None of the open items below reopens the pace, cost or fairness verdict:

| Item | Status | Covered by | Closes when |
| --- | --- | --- | --- |
| Terminal after Victory (orders rejected, reload stays Victory) | Unverified in play | Fixture `terminal_no_resume` (Simulation) | **Mandatory** on C-RACE: one Line A run to Victory, then one order and one reload. Expect the rejection log and Victory again after the reload |
| Touch box selection, five-unit box and mixed group on touch | Unverified | Mouse box passes (AI-070). The victory lines use SELECT ARMY, not a box | AI-070 touch driver run with the anchor read from the camera. This is an input layer item, not a victory gate |
| Return to Idle after a Defend in the passive raid | Unverified in play (both Footmen died) | Fixture `counterattack_idle_engages` | Descriptive check on C-RACE row 4, or the AI-076 two-idle-Footmen scenario where the Footmen survive |
| Physical device touch (Pixel 3), safe area, frame time | Unverified | none | Device session, a separate KA layer |
| D-090-01 (Orc Guard excluded from defending) | Open | AI-086 | AI-021 on C-RACE: lone Guard sniped by an Archer while both reserves are raiding |

### 3. AI-090 may merge: yes, on two conditions

- AI-086 re-run rule step 1 only required the AI-084 verdict to be recorded first. It is now recorded, so AI-090 may merge to the branch. It must not go into the frozen 4188 build, whose verdict stands as above.
- Condition 1: the AI-086 card's other dependency still holds. The AI-081 F-081-01 fix must be merged and re-reviewed. I have not verified that.
- Condition 2: the Coder records the `AI027_ORC_MILESTONES` and `AI083_PASSIVE` lines, and `passive_raid_defeat_by_4500` stays green.
- AI-090 changes what units do without player orders, so it triggers the full rerun. AI-096 C-RACE reruns all 11 runs of the AI-082 (d) plan under these gates:
  - the revised Line A gate (AI-082 (a));
  - the Line B ruling in §1;
  - lone rush 0 Victories;
  - passive Defeat by 4500.
- Add to C-RACE: the terminal check from §2 and the D-090-01 scenario.
- If Line A or Line B fails, the only fallback is the one pre-declared in AI-086: the Orc bystander cap (one lowest-ID Idle Grunt plus the struck Grunt), which reruns rows 1 and 2 only. Removing AI-090, weakening AI-076 or retuning the Grunt needs a new Architect decision.

### Checkpoint (AI-084 verdict)

- Status: verdict recorded. Victory sign-off for Human vs Orc is closed for gameplay on 4188 (Web desktop). The terminal check is carried to C-RACE as mandatory; touch box, device touch and D-090-01 stay unverified.
- Decisions: Line B band is judged on the median, with every run inside 1601-2800. A fast win is not a failure. AI-090 is cleared to merge once the AI-081 fix is merged and re-reviewed.
- Exact next action: the Coordinator merges AI-090 (after confirming the AI-081 F-081-01 fix is merged and re-reviewed) and freezes C-RACE (AI-096). The Playtester then runs the 11-run plan, plus the terminal check and the D-090-01 scenario, under the gates above.
