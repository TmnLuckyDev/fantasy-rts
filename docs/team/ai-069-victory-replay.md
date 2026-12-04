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
