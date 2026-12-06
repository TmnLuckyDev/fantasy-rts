# AI-134 Pacing and match-length probe, Phaser vs Unity

Date 2026-12-06. Owner: Game Playtester (Sonnet). Playtest-only: no gameplay or test code changed. Drivers and raw traces are throwaway (`.tmp/ai134*.mjs`, `.tmp/ai134/phaser.ts`, `unity/Logs/ai134-pacing/`, not committed). Captures: `docs/team/ai-134-captures/` (JPEG).

## 0. Builds, environment, method

| Item | Value |
|---|---|
| Unity build (layer: **Unity Web desktop**) | http://127.0.0.1:4196/, AI-127 staging `.tmp/ai127-unity-20261206/unity/Builds/Web`, `Web.wasm.gz` sha256 `d8fda9f3a3fc5062cf7d035c4bac8d228f4ec411c5c625457aa4d20df3366331` (verified by hash, not rebuilt). Server already up (HTTP 200). I did not trace the listening process to the folder, as in AI-132 |
| Unity input | Playwright Chromium 159.0.8154.6 headless, 1440x900, DPR 1, mouse through the rendered UI (cards, right click). State read with `readWebMatch`. Windows 10.0.19045. Menu → PLAY (Human vs Orc, Normal, first-land) |
| Phaser build (layer: **Phaser reference, headless**) | Source `src/` read-only, repo HEAD `5e2021d`, no `src/` changes. Real `Match` and `ComputerOpponent` classes in Node 24.18.1 (the AI-130 section 2.6 method), `ashford-original` (Classic 88x40), fixed starts (no seed) unless stated, strategy balanced, progression on. Passive human: 3 Peasants on the nearest gold, army idle |
| Not used | Live game, `npm run dev`, any login or online play. No physical device, no emulator. Nothing here is a Pixel 3 result |
| n | Unity: n = 3 per row unless stated. Phaser: n = 3 per row, but the headless run is deterministic (3 identical runs), so n = 3 proves repeatability, not variance. Unity sim is deterministic too; the spread in row 3 comes from my UI driver latency |
| Evidence class | Unity rows: actual-played (scripted normal mouse input). Phaser rows: headless run of real classes (not observed play). Walk distances in Unity: inferred (see row 2) |

Event codes used (AI-016): LCH, ORD, BLD, REC, SPN. No ERR codes from the game; 3 driver false negatives were found and fixed (stale snapshot after placement), the affected runs were discarded and rerun.

## 1. Pacing table (rows 1-6)

### Rows 1-2 income per Peasant (3 Peasants on one site, ticks 400-1600 window)

| Resource | Unity per worker per s (n=3) | Unity ticks per trip | Phaser per worker per s, nearest site (n=3) | Phaser ticks per trip, 1 worker | Phaser one-way walk (tiles) |
|---|---|---|---|---|---|
| Gold | **9.15-9.32** (0.46 per tick) | 64.4-65.6 | 6.55 (3 workers), 6.37 (1 worker) | 94.2 | 3.9 |
| Wood | **11.67** (all 3 runs) | 60.0 | 15.4 (3), 15.2 (1) | 46.0 | 0.8 |
| Stone | **6.22-6.36** | 78.7-80.5 | 8.49 (3), 8.37 (1) | 59.8 | 1.5 |

Work ticks per load are identical by source (28/24/32, loads 30/35/25). Rows 1 and 2 differ in geometry: Unity's sites are fixed cells (gold 2,9, wood 2,17, stone 9,18, Hall 5,13); Phaser's nearest sites sit at other distances.

**Row 2 at the same walk distance.** Trip time = work + walking. Measured walking cost: Phaser 8.4-9.2 ticks per tile one-way-doubled (wood sweep, single worker: one-way walk 2.02 tiles gives 58 ticks, 2.96 gives 75, 3.76 gives 89, 5.6 gives 137; gold 3.9 gives 94; stone 1.5 gives 60). Unity: Pace 8 ticks per cell for workers (source, `FirstMatchSimulation.cs:545`). The Unity one-way walk is about 2.2-3.0 cells (observed standing cells and delivery cells; trip minus work ticks divided by 16 ticks per round-trip cell agrees).

| Resource | Unity trip | Phaser trip at the same one-way walk (interpolated) | Unity income vs Phaser |
|---|---|---|---|
| Gold, about 2.3 cells | 64.7 | about 66.6 | **+3%** |
| Wood, about 2.25 cells | 60.0 | about 63 | **+5%** |
| Stone, about 3.0 cells | 79.5 | about 82 | **+3%** |

**Verdict by the pre-declared rule: income is NOT "too fast".** The largest gap at the same distance is about +5%, below the 10% line. The headline difference (Unity wood 11.7/s against Phaser's 15.4/s, gold 9.2/s against 6.5/s) is geometry. Unity's walks are 2.2-3 cells, Phaser's gold is 3.9 and its wood 0.8. This agrees with AI-097 and AI-132. Caveats: Unity's walk distance is inferred from the 1 Hz-ish samples (about 0.5 cell uncertainty, about 10% of trip time), so the +3-5% is indicative, not exact. **Pinned distances 3 and 8 cells in Unity: Unverified.** Normal input cannot put a Peasant on a chosen site: the Gather order goes to one fixed cell per resource. Phaser at pinned distance (center-to-center, wood, 1 worker): 8 tiles gives 3.6 wood/s (194 ticks per trip), 10 tiles gives 4.3/s. Interior trees at 5 and 6 tiles were unreachable (0 deliveries).

Wood vs the AI-132 note (Unity 1.76/tick for 3): this run gives 0.5833 per tick per worker = 1.75 per tick for 3. Parity with AI-127's figure.

### Row 3 time to Barracks + 5 new Footmen (policy: Peasant 2 gold, 3 wood, 4 stone; the wood Peasant builds; the stone Peasant goes to gold after the Barracks is paid; train Footmen as gold allows; 6 workers = 3 extra Peasants queued first; a Farm only where the pop cap needs it)

| Runtime and start | Workers | Barracks placed | Barracks ready | 5th Footman spawned (ticks from the gather order) | n |
|---|---|---|---|---|---|
| Unity first-land (45/55/20, pop 5/10) | 3 | 465-500 | 660-740 | **1260, 1280, 1320** (63-66 s) | 3 |
| Unity first-land | 6 (+Farm) | 420-500 | 740-1020 | **1620, 1620, 1840** (81-92 s) | 3 |
| Phaser native start (300/180/120, pop 9/10, Farm needed) | 3 | 0 | 158 | **633** (31.7 s) | 3, identical |
| Phaser native start | 6 | 0 | 158 | 633 (production-limited, 95 ticks per blade) | 3, identical |
| Phaser rules, Unity-like start (45/55/20, 2 blades only; a reference-side experiment, labelled) | 3 | 68 | 211 | **686** (34.3 s) | 3, identical |
| Phaser rules, Unity-like start | 6 (+Farm) | 68 | 211 | **951** (47.6 s) | 3, identical |

Unity time includes my driver's click latency (about 300 ms polling plus card taps, 5-15 game ticks per action) and the first 200 ticks of UI set-up are excluded by counting from the gather order. Treat Unity numbers as an upper bound of about 5-10%. Even so, Unity needs about 1.9x the Phaser time on the same Unity-like start (1280 against 686 ticks). Likely causes (not isolated): Unity costs are equal (Barracks 90 wood/45 stone, Footman 75 gold/95 ticks, Peasant 60 gold, same in `economy.ts` and `FirstMatchEconomy.cs`), so the gap comes from the Barracks ready time (660-740 against 211: the Unity worker stops to place, and the Barracks wait for 90 wood and 45 stone with 1 wood and 1 stone worker, and Phaser's builder does not walk first). **The cause is Unverified**; it needs a source-level trace and is not an economy-rate finding. Rate-wise the two runtimes are at parity (rows 1-2).

### Row 4 bank float, passive (human: 3 Peasants on gold, army idle; computer plays)

| | Unity first-land Normal (n=3, tick 3620 = 181 s) | Phaser Classic Normal fixed (n=3, 180 s) | Phaser Easy (180 s) | Phaser Hard |
|---|---|---|---|---|
| Human bank gold / wood / stone, army | 4845-4875 / 55 / 20, army 0 (both Footmen dead at tick 1920-2020) | 3720 / 180 / 120, army 0 | 3720 / 180 / 120, army 0 | Defeat at 161 s, so no 180 s sample (3360 gold at 161 s) |
| Computer bank, army | 1650 / 2205 / 1025, **3 Grunts** | 240 / 1867 / 1015, **11 units** | 80 / 1797 / 995, 11 units | 195 / 1517 / 820, 18 units at 161 s |
| 600 s | **Unverified** | **Unobservable** | **Unobservable** | **Unobservable** |

600 s cannot be read in a passive run on either runtime, because the Hall falls first (Unity 187 s, Phaser 161-195 s). Phaser's computer spends its gold (it keeps 5-240 gold) and fields 11-24 units; Unity's computer banks 1650 gold with 3 Grunts. The float gap (Unity computer unspent resources, no growth) confirms AI-132 and feeds AI-135.

### Row 5 first wave (Phaser Classic fixed start, strategy balanced, n = 3 identical; plus seed 15851 rush)

| Difficulty | Phaser departure (s) / size | Phaser first hit on player (s) | Phaser rush seed 15851: departure / size / first hit | Unity (Normal only) |
|---|---|---|---|---|
| Easy | 106 / 5 | 140.2 | 90 / 5 / 124.2 | **Unverified** (difficulty not exercised; setup log shows `difficulty=normal`) |
| Normal | **75 s (tick 1501) / 7** | 106.5 | 60 / 7 / 91.6 | Raid departs about tick 1601 (80 s) with **2 Grunts** (source `RaidStartTick=1600` and AI-132, not independently sampled); first Footman damaged at tick 1780 (89 s); first Footman lost tick 1820 (91 s); Hall first damage tick 1960-1980 (98-99 s) |
| Hard | 58 / 6 | 92.2 | 43 / 4 / 77.2 | **Unverified** |

D-133-12 target 1: prediction tick 1500 and size min(7, reserve - 3): **observed 1501 and 7, confirmed** for Normal. Hard sends 6 and not the plan's 10, because the reserve limits it.

### Row 6 passive Defeat tick

| Difficulty | Phaser fixed balanced (n=3) | Phaser rush seed 15851 (n=3) | Unity (n=3) |
|---|---|---|---|
| Easy | 194.6 s (tick 3891) | 182.8 s | **Unverified** |
| Normal | **188.3 s (tick 3765)** | 123.7 s | **187.1 s (tick 3742), identical in 3 runs** |
| Hard | 161.0 s (tick 3220) | 119.3 s | **Unverified** |

**CANCEL CASE TRIGGERED (D-133-12): Phaser headless Normal passive Defeat is 188.3 s on fixed-start Classic, strategy balanced, n = 3. That is outside 240-600 s (52 s early), so the AI-133 decision reopens before AI-135 starts.** Scope: this is the Classic fixed-start passive case, human army idle (it dies by about 120 s; Phaser army 0 at 180 s). The same Classic starts are close together, so the result is a property of the map, not of Unity. Unity first-land Normal lands at 187.1 s, within 1.2 s of Phaser, so the first-land fixture and Phaser Classic agree. The AI-130 Expanded fixed start gave a first hit at 153.8 s; the Defeat tick there was not recorded.

## 2. Scenarios S1-S4

| # | Scenario | Expected (AI-132) | Actual | n | Class |
|---|---|---|---|---|---|
| S1 | Menu → PLAY → WORKERS → right click on the gold mine, no further input, sample to Defeat | About 1.37 gold/tick, Defeat 3742 | 1.39 gold/tick (3 Peasants, window 400-1600: 1530/1620/1650 gold), bank 5055 gold at the end in all 3 runs, **Defeat at tick 3742 in 3 of 3**; order accepted at tick 104/117/101 (`AI087_ORDER order=Gather units=3 accepted=3`) | 3/3 | actual-played |
| S2 | Wood at a pinned distance | per-trip ticks at 8 cells | Unity wood trip 60 ticks at its fixed site (n=3). Pinned 8 cells **Unverified** (no input path). Stone also run: 78.7-80.5 | 3/3 fixed site; 0 pinned | actual-played / unverified |
| S3 | Raid 2v2, no input after the gather order, sampled about every 20-40 ticks from tick 1400 | Both Footmen dead by 1980, Grunt 13 at 10 HP, Hall 0 at 3742 | See below | 3 plain + 1 pre-moved | actual-played |
| S4 | After AI-127a: right click the War Barracks | Attack accepted | **Pending**: AI-127a is not in build 4196 (the AI-127 contract rejects building targets). Not run | 0 | unverified |

**S3 detail (plain, n = 3).** Footman 5 (at 8,12) engages first in 3 of 3 (HP 84 or 36 at tick 1780-1800, dead at 1820-1860). Footman 6 fights alone and dies at 1940, 1940 and 2020. Of the 2 raiding Grunts, 1 dies (Grunt 14, at tick 1820) and **the survivor Grunt 13 has 10, 6 and 10 HP** at the end of the 2v2. Hall first damaged at tick 1980, 2020 and 1980 (sampling resolution up to 40 ticks), then razed by 3742 (`hq` 1500 to Defeat). A replacement Grunt (id 15) is trained and stays Idle at home. The home Grunt (11) stays on Guard.

**S3 pre-moved (n = 1, indicative).** Footmen moved to (10,13) by SELECT ARMY and a right click (`AI127_RIGHT kind=Move`, accepted=2, tick 162). Footman 5 still dies first (tick 1820). **Footman 6 kills the second raider and survives with 24 HP**, Hall untouched at 1500 until tick 2200. Then a **second raid of 2 Grunts (ids 15 and 16) leaves at about tick 2040**, kills Footman 6 at 2200 and damages the Hall from 2240 (1180 at tick 2420). In the 3 plain runs only Grunt 15 was trained and stayed home, so the second raid is conditional on the earlier outcome or on bank state. This is a new observation against AI-132 ("keeps it at home"): reproducibility 1/1. **Unverified** whether the pre-moved result repeats.

## 3. Findings (up to 3)

1. **F-134-01 (High, scope, reproducible 3/3 Unity, 3/3 Phaser). Passive Defeat lands at about 188 s on both runtimes; the Phaser Normal Classic number is outside the 240-600 s window.** Cancel case of D-133-12 is triggered. The AI-133 decision reopens before AI-135 starts. AI-091, AI-117b and AI-143 are not affected, per D-133-12. Unity and Phaser agree to 1.2 s, so first-land fixtures are not the cause. Repro: Section 1 rows 5-6.
2. **F-134-02 (Medium, 3/3). Income is not too fast.** Same-distance gap +3% to +5%, under the 10% rule (row 2). The felt abundance is a sink problem: the human banks about 4850 gold at 181 s and the Unity computer 1650 gold, 2205 wood, 1025 stone with 3 Grunts. Phaser's computer spends down to 5-240 gold. This feeds AI-135 and the AI-140 rule: no change to gather rates is supported.
3. **F-134-03 (Medium, 3/3 for the gap, cause Unverified). Time to Barracks + 5 Footmen is about 1.9x Phaser on a like start** (1260-1320 against 686 ticks; Barracks ready at 660-740 against 211) and 1.7x with 6 workers (1620-1840 against 951). Rates are at parity, so the cause is in opening order or construction time, not income. Needs a source-level or instrumented follow-up. Driver latency adds at most about 5-10% to the Unity numbers.

Subjective note (not a defect): the 2v2 at 90 s with idle Footmen decides the match; pre-moving the Footmen changes the result (S3 pre-moved), so a player who reacts wins the first fight and then meets a second raid at about 102 s.

## 4. Pending and unverified

- Unity Easy and Hard rows 5-6: not exercised (no difficulty selector driven; `difficulty=normal` in the setup log).
- Unity 600 s bank float (the match ends at 187 s) and the Phaser 600 s float (Hall falls first).
- Unity pinned walk distances 3 and 8 (no input path); Unity walk distance is inferred from samples.
- Unity raid departure tick is taken from source and AI-132, not sampled.
- Cause of F-134-03 gap.
- S4 (needs AI-127a). S3 pre-moved repeat (n = 1).
- Phaser live game and `npm run dev` were not used (not needed: the headless route worked without any `src/` change). No Phaser visual capture was made.
- Pixel 3, emulator, touch: not tested, not in scope. Pending, not passed.
- Frame time and memory: not measured in this assignment.

## 5. Captures (`docs/team/ai-134-captures/`)

- `ai134-s1-gold-run1-t1500.jpg`: S1 at tick 1500 (about to raid).
- `ai134-s1-gold-run1-end.jpg`: Defeat screen, Human gold gathered 5010, Orc 1860 gold, 2310 wood, 1100 stone.
- `ai134-s3-plain-run1-t1850.jpg`: S3 plain at tick 1850.
- `ai134-s3-premove-run1-t1850.jpg`: S3 pre-moved at tick 1850.
- `ai134-r3-W6-run1-end.jpg`: row 3 with 6 workers at 7 Footmen.

## Checkpoint

### AI-134 / Game Playtester
- **Status:** Done, with the cancel case of D-133-12 triggered and several rows Unverified (listed above).
- **Files:** `docs/team/ai-134-pacing-probe.md`, `docs/team/ai-134-captures/*.jpg` (5). Throwaway: `.tmp/ai134*.mjs`, `.tmp/ai134/`, `unity/Logs/ai134-pacing/`.
- **Exact next action:** the coordinator and the Game Architect reopen AI-133 on the D-133-12 cancel case (Phaser Normal passive Defeat 188.3 s, outside 240-600 s) before AI-135 starts. A Unity difficulty-selector run (Easy, Hard) and an instrumented trace of the Barracks-ready gap (F-134-03) are proposed as AI-134a.

---

# AI-134a Opening-order trace, progression-off references, ADL reference, Unity Easy and Hard

Date 2026-12-06. Owner: Game Playtester (Sonnet, medium). Scope: D-133-15 (docs/team/ai-132-next-wave-proposal.md, commit 83c4458). Gameplay code read-only.

## A0. Builds and method

| Item | Value |
|---|---|
| Unity layer: **Editor/batch** (Simulation driven directly, no UI, no latency) | Staging worktree `.tmp/ai134a-unity-20261206` at `b906e79` (detached; includes AI-094). Unity 6000.6.5f1 `-batchmode -nographics -executeMethod Ai134aProbe.Run`. The probe is an **uncommitted** Editor script in that worktree only (`Assets/AshAndIron/Editor/Ai134aProbe.cs`), not in `unity/Assets` of the main tree. Log `Logs/ai134a-batch.log`, traces `Logs/ai134a-f134-*.csv`, `Logs/ai134a-diff.txt` (all uncommitted). It calls `FirstMatchSimulation.NewMatch / Issue / TryBuild / Step` and `FirstMatchTroops.Train` with the default computer think |
| Cross-check to the Web build | The batch Normal run reproduces the AI-134 Web numbers exactly: Defeat tick 3742, bank 5565 at the end (Web 5055 at 3742 depended on the sample tick), raid departs 1601 with 2 Grunts, Hall first damage tick 1954 (Web samples: 1960-1980). So batch and Web agree on the Simulation |
| Phaser layer: **headless** | Same harness as AI-134 (`.tmp/ai134/phaser.ts`), `src/` unchanged, HEAD `b906e79`. `progression: false` is passed explicitly in `Match.configured` for the new references (`PROG=off`). Classic, fixed starts, balanced (plus seed 15851 rush), passive human with 3 Peasants on the nearest gold, army idle |
| n | Phaser: n = 3 per row, deterministic (3 identical runs). Unity batch: single run per row (the Simulation is deterministic and matches the 3 Web runs for Normal); n = 1 for Easy and Hard, so those are **indicative** per the AI-134 rule (n < 3), although determinism makes repeats identical |
| Evidence class | Unity: Editor/batch, actual Simulation run (not Web play). Phaser: headless run of the real classes |

## A1. F-134-03 trace: Barracks + 5 Footmen (Unity batch vs Phaser, 3 workers, 45/55/20 start, 2 blades)

Policy: gather orders for Peasants 2/3/4 on gold/wood/stone at tick 0; the wood Peasant (3) builds the Barracks as soon as wood >= 90 and stone >= 45; the stone Peasant goes to gold after the foundation is placed; train Footmen as gold allows (queued, not serialized); done when 7 Footmen exist. Same policy in Phaser (`row3 3 unity`, wood Peasant builds). Per-tick logs: builder position and order, bank, foundation work and HP.

| Step (tick from start; gather orders at tick 0) | Unity batch, site adjacent to the builder (3,16) | Phaser, site 3 tiles from the builder | Delta |
|---|---|---|---|
| Wood >= 90 and stone >= 45 (first affordable) | 72 (wood 90 at 70, stone 45 at 71) | 67 | +5 |
| Foundation placed and paid (bank wood 0, stone 0 on the same tick) | 72 | 68 | +4 |
| First construction progress | 73 (builder already adjacent) | 72 | +1 |
| Ready (140 ticks of progress) | 212 | 211 | +1 |
| 5th new Footman spawned | **687** | **686** | **+1** |

Rules checked by trace, both runtimes: payment and foundation placement happen on the command tick; the builder then walks; construction progresses only while the builder is within reach (Unity adjacent cell, Phaser radius + 27 px); progress is exactly 1 tick per tick for 140 ticks. **The two Simulations diverge by at most 5 ticks, at the first affordability tick** (Unity's first wood and stone deliveries land 5 ticks later: different standing cells and Pace 8 against Phaser's 86 px/s). The 5 ticks are the AI-097 walk-pace difference (D-133-02c), not a rule.

Site geometry, the same policy:
- Unity site (9,13), the cell my Web driver used (the builder at (3,17) walks 5-6 cells): progress starts at 113 (+41 ticks walk, 8 ticks per cell), ready 252, 5th Footman 727.
- Phaser site 6 tiles from the builder: progress starts at 102 (+34), ready 241, 5th blade 716.
- So a far site costs about 35-40 ticks in both runtimes; it is a placement choice, not a rule.

**Where the Web run's extra ticks come from (AI-134 Unity Web, 3 workers, n = 3: 1260, 1280, 1320 ticks from the gather order; the batch equivalent at the same site is 727):**

| Segment | Web (3 runs) | Batch (site 9,13) | Gap | Cause |
|---|---|---|---|---|
| Gather order to Barracks placed | 185, 205-240, 220 | 72 | +113 to +168 | UI latency: select the Peasant (with retries), BUILD, BARRACKS, tap the site, CONFIRM, then my driver re-polled a stale snapshot |
| Placed to Ready | 180, 195-260 | 180 | 0 to +80 | Web run 1 equals the batch exactly (180); the rest is driver polling |
| Ready to 5th Footman | 860, 880, 860 | 475 (5 x 95 ticks, queued back to back) | **+385 to +405** | My AI-134 driver trained one Footman at a time (condition `reserved == 0`) with 300 ms polling, so each Footman waited about 70 ticks idle |

**Classification: driver latency only.** No Runtime or input-flow defect and no Simulation rule difference is isolated: with zero latency the Unity Simulation reproduces Phaser within 1 tick at Ready and at the 5th Footman. **F-134-03 closes as "no defect".** The AI-134 sentence "about 1.9x Phaser on a like start" was a measurement artifact of the Web driver and is withdrawn. Not tested: the 6-worker variant in batch (not needed for the classification), and a human player's real latency (a player is also at 5-10 s per tap, which is real but is play speed, not a rule).

## A2. Phaser passive references with `progression: false` (replace the provisional R of D-133-13)

| Difficulty | Phaser fixed balanced, progression off (n = 3, identical) | Progression on (AI-134) | Wave 1 departure / size | First hit on player | Computer bank and army at 180 s |
|---|---|---|---|---|---|
| Easy | **Defeat 219.4 s (tick 4388)** | 194.6 s | 106 s / 5 | 140.3 s | 110 / 2355 / 1310, 20 units; human 3720 gold, army 2 |
| Normal | **Defeat 150.2 s (tick 3003)** | 188.3 s | 75 s (tick 1501) / 7 | 106.5 s | not reached (Defeat first); at 150.2 s: 35 / 1772 / 965, 14 units |
| Hard | **Defeat 122.3 s (tick 2446)** | 161.0 s | 58 s / **9** (on: 6) | 89.5 s | not reached; at 122.3 s: 110 / 1282 / 725, 20 units |
| Normal, rush seed 15851 (n = 3 for balanced only; n = 1 here) | Defeat 134.7 s | 123.7 s | 60 s / 7 | 91.6 s | n/a |
| Easy, seed 15851 (n = 1) | Defeat 204.3 s | 182.8 s | 90 s / 5 | 124.2 s | 140 / 2250 / 1465, 33 units |
| Hard, seed 15851 (n = 1) | Defeat 120.7 s | 119.3 s | 43 s / 8 | 74.6 s | n/a |

Progression off changes the result: Normal is 38 s faster, Hard 39 s faster, Easy 25 s slower than the progression-on provisional values. The computer fields more units when it does not save for tiers (Normal 14 at 150 s, Hard 20).

**Recomputed D-133-13 bands (0.85 R to 1.15 R, R = progression-off end tick)** and the current Unity first-land value:

| Difficulty | R (tick) | Gate band | Unity first-land (batch, current) | In band |
|---|---|---|---|---|
| Easy | 4388 | [3730, 5046] | 4382 (219.1 s) | **yes** (-0.1%) |
| Normal | 3003 | [2553, 3453] | 3742 (187.1 s) | **no (+24.6%)** |
| Hard | 2446 | [2079, 2813] | 2401 (120.1 s) | **yes** (-1.8%) |

Normal is outside the band on the current first-land script, so it is the one difficulty where AI-135 has a gap to close (the progression-on provisional R of 3765 had hidden this). Hard and Easy already match R. The Hard-lower-than-Normal ordering holds in both (Unity 2401 < 3742; Phaser 2446 < 3003). Gate 2 (wave 1) currently fails on first-land for all three: Unity departs later and smaller (next table). That is expected before AI-135 and is recorded, not a defect of AI-134a.

## A3. Unity first-land Easy, Normal and Hard rows 5-6 (Editor/batch, `seats.difficulty` set through `MatchSetup`)

Passive human: 3 Peasants on gold, 2 Footmen idle. n = 1 per difficulty (deterministic; Normal equals the three Web runs).

| Difficulty | Wave 1 departs (tick, s) / size | First hit on a player soldier | Hall first damaged | Defeat (tick, s) | Bank at tick 3600 (human / computer), computer army | Phaser R (prog off): departure / size / end |
|---|---|---|---|---|---|---|
| Easy | 2241 (112 s) / **2** | 2415 | 2594 | **4382 (219.1 s)** | 5385/55/20 ; 1650/2205/1025, 3 Grunts | 2121 (106 s) / 5 / 4388 |
| Normal | 1601 (80 s) / **2** | 1775 | 1954 | **3742 (187.1 s)** | 5385/55/20 ; 1650/2205/1025, 3 Grunts | 1501 (75 s) / 7 / 3003 |
| Hard | 1241 (62 s) / **3** | 1415 | 1513 | **2401 (120.1 s)** | Defeat before 3600 ; 975/1470/650 at the end, 4 units | 1161 (58 s) / 9 / 2446 |

Findings from the table: no difficulty has a second wave before Defeat (waves = one list entry each); the computer economy is identical at every difficulty at tick 3600 (Easy and Normal show the same bank 1650/2205/1025, so difficulty changes only the wave tick, wave size and cadence knobs, consistent with AI-094's "no bank bonus"); all three departures are 80-120 ticks later than Phaser's and 2-6 units smaller. The match end tick agrees with Phaser for Easy and Hard because the wave arrives with Grunts that outlast two idle Footmen, not because the waves are equal.

## A4. Phaser ADL reference (D-133-14, progression off, Classic, fixed start, balanced, n = 3 per difficulty, all 3 identical)

The line as implemented: 3 starting Peasants on the nearest gold; the Hall trains 2 more (first to wood, second to stone); one Barracks as soon as wood >= 90 and stone >= 45; one Farm at a time when free population <= 1; Footmen (blades) queued continuously (up to 3 deep) as gold allows; every 20 ticks a soldier farther than 4 tiles from the Hall with no enemy within 6 tiles is sent back (Move); soldiers otherwise use Phaser's own idle auto-engage (Phaser has no separate Defend order); never attacks. A "wave" is a computer think cycle that moves `nextAssault`; its size is the count of new unit ids added to the attacking set.

| Difficulty | Waves departed by tick 12000 | Wave sizes (in order) | First three departures (ticks) | Computer army at 6000 / 12000 | Human army at 6000 / 12000 | Outcome by 12000 |
|---|---|---|---|---|---|---|
| Easy | 13 | 5 x 13 | 2121, 2881, 3641 | 24 / 38 | 52 / 65 | **Survives** (no result) |
| Normal | **19** | 7,7,4,4,4,4,6,6,5,7,7,4,7,7,4,6,6,5,6 | 1501, 2061, 2861 | **12 / 30** | 31 / 52 | **Survives** |
| Hard | 22 | 9,5,6,4,5,6,4,7,7,6,8,7,6,8,7,5,6,7,8,8,7,8 | 1161, 1641, 2121 | 23 / 50 | 52 / 65 | **Survives** |

Computer banks at tick 12000 (Normal): gold 60, wood 8562, stone 4695, so the computer spends its gold (60 left) while wood and stone float, as D-133-13 gate 4 expects. Evidence class: headless run of real classes, with a scripted player. The human army grows to 31 and 52 and never loses the Hall, so the line is stable and not a close call; whether a looser line would die is Unverified. Unity's ADL version belongs to AI-135.

## A5. Unverified and pending (AI-134a)

- Unity rows were run in the Editor batch, not as Web play; the Web build `d8fda9f3` (AI-127) predates AI-094, so Easy and Hard on the Web are not covered (the menu difficulty row is disabled).
- Unity Easy and Hard: n = 1 (indicative); deterministic by construction but not repeated.
- The batch F-134-03 trace used the 3-worker policy only. 6 workers and the Phaser native-start variant were not re-traced.
- ADL is a Phaser-only result in this card; its scripted-player behavior is my reading of D-133-14, and gate numbers for AI-135 should be set from the table above.
- Physical device, frame time and touch: out of scope and not tested.

## A6. Findings (AI-134a)

1. **F-134a-01 (closes F-134-03). No defect.** Driver latency only. Unity batch reproduces Phaser to within 1 tick at Barracks Ready and at the 5th Footman (687 against 686).
2. **F-134a-02 (High for AI-135 gating, 1/1 batch, 3/3 Phaser). Normal first-land passive Defeat (3742) is 24.6% later than the progression-off Phaser reference (3003)**, outside the recomputed [2553, 3453] band. Easy (4382 against 4388) and Hard (2401 against 2446) are within 2%. The first wave is 100 ticks late and 5 units smaller on Normal.
3. **F-134a-03 (Medium). The Phaser ADL reference exists and is stable**: Normal 19 waves, computer army 12 at 6000 and 30 at 12000, human survives to 12000 in all three difficulties. It is the target for AI-135's `AI135_SKIRMISH_ACTIVE`.

## Checkpoint (AI-134a)

### AI-134a / Game Playtester
- **Status:** Done. F-134-03 closed as driver latency only. R values finalised (progression off). Unity Easy/Hard measured in batch.
- **Files:** `docs/team/ai-134-pacing-probe.md` only (this section). Uncommitted: `.tmp/ai134a-unity-20261206/unity/Assets/AshAndIron/Editor/Ai134aProbe.cs`, `.tmp/ai134/phaser.ts`, traces in `.tmp/ai134/` and `.tmp/ai134a-unity-20261206/unity/Logs/`.
- **Exact next action:** the Architect replaces the provisional R in D-133-13 with the A2 values and notes that Normal first-land is +24.6% against R; then AI-135 can start with the ADL numbers in A4 as `AI135_SKIRMISH_ACTIVE` targets.
