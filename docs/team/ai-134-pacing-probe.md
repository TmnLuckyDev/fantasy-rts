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
