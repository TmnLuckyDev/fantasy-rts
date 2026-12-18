# AI-267 and AI-268: PvP ruleset defaults and economy tempo (RTS Gameplay Expert, 2026-12-18)

> Coordinator note (2026-12-18): AI-278 is already taken by the nav ruleset decision in AI-230. The follow-up cards in this file are renumbered when they are dispatched: AI-278 (rulesets export) becomes AI-282, AI-279 becomes AI-283, AI-281 becomes AI-284 and AI-280 becomes AI-285.

Docs only. No code changed, nothing built, played, committed. Not edited: checkpoint.md, backlog.md, codex-*.md. The live site was not opened. Paths: Unity oracle `unity/Assets/AshAndIron/Simulation` (U:), TS reference `src/` (TS:, read-only).

Evidence is source reading plus one hand-written analytic model (`C:\Users\KD8\AppData\Local\Temp\claude\s\316853372226\scratchpad\tempo.mjs`, scratch only, not a deliverable). Timelines are a model: **unverified** until the scripted bot in section 3 runs.

## Correction to the AI-266 card text

AI-266 card AI-267 says "tiers on (max level 5 per TS, not Unity 3)". That is wrong. TS Hall max level is **3**: `TS:src/shared/economy.ts:177-180` defines `hallUpgrades` for levels 2 and 3 only, and `TS:src/server/match.ts:1059` refuses at `level >= 3`. The number 5 is `MAX_UPGRADE_LEVEL` (`economy.ts:66`), which caps Blacksmith research lines and wall/tower levels (`match.ts:1070`, `:1094`). Unity already matches TS: `U:FirstMatchProgression.cs:53` `MaxHallLevel = 3, MaxResearchLevel = 5`, and `:64-66` carry the TS Hall requirements and costs. No Unity-vs-TS difference exists in the tier tables; the only difference is the default of the flag.

---

## Ruling AI-267: PvP and skirmish ruleset defaults

**Question.** Which features are on by default in the new PvP ruleset and the Quantum skirmish ruleset; what stays for First Land.

**Evidence.**
- TS:src/server/match.ts:176-179 `Match.start`: the only default it forces is `progression: settings.progression ?? true`. The random start seed is skipped only when `randomStarts === false` (:177).
- TS:src/shared/match-settings.ts:47-61 `defaultMatchSettings`: start bank `STARTING_RESOURCES` 300/180/120 (economy.ts:9); gold and stone sources `workers: 5` per deposit, wood `workers: null`; `stock: null` (unlimited) for all three; `randomStarts: true`; `minutes: null`; `populationCap: 500` (:17, :59).
- TS pop rule: `BASE_POPULATION 10`, `FARM_POPULATION 10` (economy.ts:16-17), limit `min(limit, populationCap)` (match.ts:1150-1154). Unity: same, `U:FirstMatchSimulation.cs:815-821` (10 plus 10 per Ready Farm, cap by settings).
- TS tier effects with `progression` on: `hallLevel` is the real Hall level (match.ts:869-872; off returns 3); Hall upgrade needs `required` buildings and cost (:1056-1067); research tier gate `researchTier(level)` (economy.ts:187: research level 1 needs Hall 1, levels 2-3 Hall 2, levels 4-5 Hall 3) and message "Requires Town Hall Level N" (match.ts:1109-1110); research time `researchTicks` scales by `1 + (level-1) * 0.35` only when progression is on (match.ts:1115, economy.ts:188-189); building tier `buildingTier` (economy.ts:182-184: Range and Tower need Hall 2, Elite and Port need Hall 3); heroes `unitTier` 3 (economy.ts:186, match.ts:1176 "Upgrade your Town Hall to level 3 to recruit a hero"); one active or queued hero (match.ts:1177-1179).
- Unity already implements all of the above behind `settings.progression`: `U:FirstMatchProgression.cs:7-11, :142` (flag off = Hall counts as level 3), `U:FirstMatchTroops.cs:164` (hero rejected below Hall 3, reason `TrainTier`), `U:FirstMatchSheet.cs:55` (lock text). The computer already plays tiers: `U:FirstMatchComputer.cs:61`.
- Unity defaults: `U:FirstMatchSettings.cs:23` `progression` false; `:45` `SkirmishDefaults()` = Ashford Classic, 300/180/120, cap 500, tiers off, `workers {0,0,0}` (unlimited per deposit, `:22`), `stock {0,0,0}` (unlimited). `RulesetOf` is derived from `map` only (`:135-141`, D-133-01 "no stored field").

**Ruling (exact values) for the new ruleset profile `pvp1v1`:**

| Row | Value | Source / reason |
|---|---|---|
| progression (Hall tiers) | **on** | match.ts:178 |
| Hall levels | 1 to **3** (not 5) | economy.ts:177-180, match.ts:1059 |
| Hall 2 | requires finished Barracks + Smithy; 240g/150w/70s; 480 ticks | economy.ts:178; U:FirstMatchProgression.cs:64-66 |
| Hall 3 | requires finished Range + Tower; 480g/280w/150s; 880 ticks | economy.ts:179 |
| Building tiers | Barracks, Farm, Smithy, Wall, Settlement tier 1; Range, Tower tier 2; Elite, Port tier 3 | economy.ts:182-184 (verify the exact Unity role table in AI-233 export, see follow-ups) |
| Blacksmith research | on in both modes; levels 1-5; level 1 needs Hall 1, levels 2-3 Hall 2, levels 4-5 Hall 3; cost `ceil(base/2) * 3^(level-1)`; time `ceil(base * (1 + 0.35*(level-1)))` | economy.ts:66-78, :187-189, match.ts:1109-1115 |
| Hero | trainable only at Hall level 3; one active or queued per seat; 460g/80w, 480 ticks, pop 1 | economy.ts:97-98, :186; match.ts:1176-1179 |
| Start bank | 300 / 180 / 120, both seats equal | economy.ts:9 |
| Start roster | Hall, 3 Footmen, 2 Archers, 1 Spearman, 3 workers (pop 9, cap 10) | match.ts:158-171; U:FirstMatchSimulation.cs:79-100 |
| Population | base 10, +10 per finished Farm, cap **500** (TS default; the hard limit for phones is the AI-254 gate, lowering the cap is the first lever if it fails) | match-settings.ts:17; match.ts:1154 |
| Workers per deposit | gold **5**, stone **5**, wood **unlimited** | match-settings.ts:53-55 |
| Deposit stock | unlimited | match-settings.ts:53-55 |
| Starts | fixed seats of the file map (no random start); seat swap belongs to rematch (AI-272) | Unity has no random-start map generation; `FirstMatchSettings.cs:70` rejects it |
| Objective | classic (destroy the Hall); no time limit | match-settings.ts:58 |
| Computer seat | off by default (`computerSeat1 = false`, AI-230 section 4 rule 4); when on, the same profile applies | AI-230 |

Notes: (1) the TS gold and stone worker cap of 5 per deposit is a rule the Unity skirmish default silently drops (`workers {0,0,0}` is unlimited). It matters for tempo: 5 workers per mine bounds income per mine, which is what makes a second mine a real expansion choice. (2) Tier time is short: with one builder and no army the earliest hero is Barracks/Smithy 290 ticks, Hall 2 done at 770, Hall 3 done at 1650 (Range and Tower fit inside the 480-tick upgrade), hero out at 2130 ticks = **1:46** (floor, fully funded). Realistic play is later; this keeps TS timing and I do not propose a change.

**Which default applies where.**
- **Offline first-land campaign (oracle `Ruleset.FirstLand`)**: unchanged. `progression` false (Hall counts as 3, heroes allowed at once, no tier locks), bank 180/110/60 (D-211-01), gathering 42/48/60 work ticks and load 25 (D-188-01, D-205-01), workers unlimited per deposit. Every AI-009, AI-211 and L1-journey pin stays.
- **Existing oracle skirmish (`Ruleset.Skirmish` via `SkirmishDefaults()`)**: unchanged for now. Its pins (AI-161f matrix, computer fixtures) keep tiers off and oracle gathering. It stays the legacy proving ground until AI-257 retires the oracle.
- **Quantum skirmish ruleset (AI-248) and PvP 1v1**: use `pvp1v1` as their single default profile. Offline Quantum skirmish against the computer uses the same profile with `computerSeat1 = true`; there is no second skirmish profile. Classification: **legacy regression** (tiers, hero gate, worker caps are TS behaviour missing from the Unity default), **deliberate adaptation** for fixed starts.
- Profile selection is a stored field (`profile`, empty string = legacy), not derived from the map. That deviates from D-133-01 ("no stored field") and needs a new D- entry; a save without the field loads as legacy, so no migration.

**Follow-up cards (placeholders for the coordinator).**
1. **AI-278 (X, Codex): ruleset profile table in `rules-export.json`** (AI-233 style). New section `rulesets` with one row per profile id: `0 first-land`, `1 skirmish-legacy`, `2 pvp1v1`. Columns: `progression`, `maxHallLevel`, `startGold/Wood/Stone`, `popBase`, `popFarm`, `popCap`, `workersGold/Wood/Stone` (0 = unlimited), `stockGold/Wood/Stone` (0 = unlimited), `randomStarts`, `heroHallLevel`, `gatherTicksGold/Wood/Stone`, `gatherLoadGold/Wood/Stone` (see AI-268). Rows 0 and 1 are the exact current oracle values (so the legacy slice is provably unchanged). `Tools/import-rules.mjs` generates `Rulesets.g.cs`; `--check` clean. Also confirm in the export that the tier table per building and the research tier gate equal economy.ts (I did not read the Unity building tier table line by line: **unverified**).
2. **AI-279 (Codex, oracle, additive): `MatchSettings.profile`** (string, default empty) plus `FirstMatchSettings` reading the profile row for bank, workers, progression, gather arrays. Existing ids unchanged. Pins: **none move**; one new fixture line `AI267_PVP_RULESET` (tier gates, hero rejected below Hall 3 with `TrainTier`, hero accepted at 3, bank 300/180/120, a 6th gold worker waits beside the mine, Hall 2 needs Barracks + Smithy, research level 2 rejected at Hall 1). One declared exception: the settings save block gains a field; `settings_*` roundtrip lines get the new key (existing values equal).
3. **AI-280 (C, Claude lane): Quantum ruleset rows** in AI-243 (progression, research, Hall upgrades) and AI-248 (skirmish ruleset reads the `pvp1v1` row; no literal constants).
4. **Parity scripts:** P0 table equality including `Rulesets.g.cs` (the `table_export` count/sha pin changes **once**, declared; add a `table_export_legacy` hash over the pre-existing sections to prove they are untouched). P1 `research/hall script` (AI-243) run on profile 2 for both seats, oracle vs Quantum at tolerance 0, including a rejected hero at Hall 2. P1 `AI267_PVP_RULESET` mirrored on Quantum. AI-021 gate re-run on the frozen candidate: hero not offered before Hall 3 in the UI (lock text visible on the HQ card at 412x915).

---

## Ruling AI-268: PvP economy tempo

### 1. Verification (source, both sides)

| Quantity | TS | Unity oracle |
|---|---|---|
| Tick rate | 20 Hz: `TS:src/shared/match-settings.ts:7`, `match.ts:27` | 20 Hz: `U:FirstMatchAbilities.cs:27` (D-161-04, "Unity and Phaser both step at 20 Hz"), `U:FirstMatchSimulation.cs:6` |
| Gold per load, work ticks | 30 per 28 ticks: `TS:src/shared/economy.ts:11` | 25 per 42: `U:FirstMatchSimulation.cs:605` `GatherWorkTicks {42,48,60}`, `GatherAmount {25,25,25}`; applied at `:625-626` through `LoadAmount` (`FirstMatchRaces.Dwarf.cs:51-53`, race modifiers only) |
| Wood | 35 per 24: economy.ts:12 | 25 per 48 |
| Stone | 25 per 32: economy.ts:13 | 25 per 60 |
| Worker speed | 86 px/s = 4.3 px/tick = 7.4 ticks per 32 px cell: `TS:src/shared/units.ts:25`, `match.ts:1699` (`speed / TICK_HZ`), `TILE = 32` (`map.ts:4`) | Pace 8 ticks per cell: `U:FirstMatchRaces.cs:89-91` (7 percent slower; AI-161p normalises Footman 9) |
| Harvest reach / drop-off | worker works within 49 px of the deposit centre, drops within 26 px + Hall radius (30) of the Hall: match.ts:1352, :1412 | worker stands on a cell next to the deposit, drops within 2 cells of the Hall: FirstMatchSimulation.cs:616-617, :629 (CellDistance2 <= 4) |
| Walk between | continuous pixels, A* waypoints | one cell per Pace |
| Worker cap per deposit | gold 5, stone 5, wood none (match-settings.ts:53-55) | unlimited by default (FirstMatchSettings.cs:22) |
| Production times | Worker 60g/95 ticks, Footman 75g/95, Barracks 140, Farm 100 (economy.ts:21-26, :91-93) | identical: `U:FirstMatchEconomy.cs:62, :66, :69`, 95-tick Footman (FirstMatchEconomy.cs:66) |

Confirmed: income is cut, production, build and research times and costs equal TS.

**Pure work-time ratio Unity/TS per worker** (load / work ticks): gold (25/42)/(30/28) = **0.556**; wood (25/48)/(35/24) = **0.357**; stone (25/60)/(25/32) = **0.533**. These are the AI-210 numbers and they are exact for the source constants.

### 2. Cause

Decomposition of the factors:

| Resource | Work-time factor (D-188-01: TS ticks x1.5, 1.5, 1.875) | Load factor (D-205-01: loads 25) | Product |
|---|---|---|---|
| Gold | 28/42 = 0.667 | 25/30 = 0.833 | 0.556 |
| Wood | 24/48 = 0.500 | 25/35 = 0.714 | 0.357 |
| Stone | 32/60 = 0.533 | 25/25 = 1.000 | 0.533 |

- **Not the tick rate.** Both are 20 Hz.
- **Not map scale or walk speed.** The cell is 32 px on both sides; the worker pace differs by 7 percent (8 vs 7.4 ticks per cell); the drop-off and harvest reach are within about one cell of each other.
- **It is a pair of deliberate balance decisions** made for the First Land opening against the computer: D-188-01 (user playtest, "slower gathering", `docs/team/ai-180-worker-tools-and-timing.md:21`) and D-205-01 (load 25 for all, `docs/team/ai-205-return-cargo-mine-exit-load.md:15`). The constants are global statics (`FirstMatchSimulation.cs:605`), so they were applied to every ruleset including the TS-roster skirmish, which AI-210 left alone ("keep, compensate in the bank") for First Land only.
- **Effective ratio with trips is higher than the pure ratio.** Model: one round trip T = 50 ticks on TS (about 25 ticks each way at 4.3 px/tick for a mine about 214 px from the Hall, minus 49 and 56 px reach) and T = 56 on Unity (8-tick cells). Per worker per second: TS gold 7.7, wood 9.5, stone 6.1; Unity gold 5.1, wood 4.8, stone 4.3. Effective ratios 0.66 / 0.51 / 0.71. The AI-206 gold reading of 0.57 sits between the pure and the modelled value (First Land trips differ). **Unverified:** one measured run on Ashford Classic would pin the real trip length.

**Why it matters for PvP.** TS balance (units, upgrades, `scripts/balance-*.mjs`, `ai-league`) is tuned at the TS income. Training and tech times are TS, so cutting only income changes the ratio of resources to time for everything: tech competes with army, and a third Barracks is not sustainable. It is also not a rule a second human player will accept as "Ash & Iron". For a symmetric 1v1 it does not break fairness, but it breaks the reference.

### 3. Target tempo ruling

**Ruling.** The `pvp1v1` profile uses the **TS gathering table exactly**: gold 30 per 28 ticks, wood 35 per 24, stone 25 per 32, with the race modifiers unchanged (`rules.gathering`, Dwarf stone x1.15, Undead x0.9). Production, build and research times stay TS (already equal). Worker pace stays Pace 8 (7 percent slower walk is accepted: deliberate adaptation to the cell grid, AI-161p). The slowdown D-188/D-205 stays **only** for the first-land profile (campaign, pins) and the legacy skirmish profile.

The gather arrays become table data (`gatherTicks[3]`, `gatherLoad[3]` per ruleset row), not code constants, so the generated Quantum tables carry both sets. No scalar knob: if the user later wants a "slower phone tempo", the single lever is these six numbers in the row.

**Benchmark (model, hand-computed; lower bound for a scripted bot).** Definition: *army supply* counts **trained** Footmen (pop 1, 75g, 95 ticks, Barracks) beyond the starting roster. Reference build, same on both profiles: first Barracks at tick 0; workers trained continuously to 8 (one 95-tick queue at the Hall); assignment order gold, gold, wood, stone, gold, gold, gold, wood (5 gold, 2 wood, 1 stone); Farm whenever free pop is 3 or less; a second Barracks once 2 Footmen are trained and 5 workers exist; a builder is off the mine while building; mine trip T as above. Not modelled: spawn-to-mine walk, human reaction time, Archer/Spearman mix (Range needs Hall 2 in this ruleset), losses.

| Case | A6 | A12 | A24 |
|---|---|---|---|
| **File map (Ashford Crossing Classic), 300/180/120, TS table (PvP target)** | **0:31** | **0:45** | **1:14** |
| File map, oracle table (what the profile would play with unchanged) | 0:36 | 0:53 | 1:30 |
| First Land, 180/110/60, oracle table (campaign, unchanged, informational) | 0:40 | 0:59 | 1:35 |
| First Land, 180/110/60, TS table (not shipped, reference only) | 0:33 | 0:47 | 1:16 |

Reading: with the TS table the Footman line is **production-bound** (two Barracks cap near 31 g/s of spend; five gold workers deliver about 38 g/s). With the oracle table it is **income-bound** (about 25 g/s) and the gap grows with every extra Barracks, upgrade or Hall tier. The difference is only 15 to 20 percent at A24 for this lean two-Barracks build, but it is a ceiling difference: the oracle table cannot sustain a third production building on five gold workers (1.27 g/tick vs 0.79 g/tick per Barracks), the TS table can (1.92 g/tick). Tier chain resources (880g, 680w, 335s beyond the bank for Hall 3 plus hero): under the TS table one wood and one stone worker cover it by tick 1650; under the oracle table wood (about 790 by then) and stone (about 360) barely cover it and leave nothing for farms, so the tier path starves the army.

**Pass band for the benchmark.** A scripted bot on `pvp1v1` must reach A6 / A12 / A24 within **+15 percent** of the model values (the model omits spawn walking; a bot is never faster than the model by more than rounding, so the lower side is a check on the model: investigate any run more than 5 percent faster). Oracle and Quantum must match each other at tolerance 0 on the same script.

### 4. Where the fix belongs

**Only in the flagged ruleset rows, not in the oracle defaults.** Reasoning:
- The oracle arrays at `FirstMatchSimulation.cs:605` feed every gathering pin: AI-009 first match final bank, AI-211 `first_land_opening`, AI-161f matrix, trace hashes, L1 journey, income lines. Changing them moves most pins and re-opens decisions the user made (D-188, D-205).
- The user explicitly decided "keep First Land" (AI-211 "Ret First Land"); the offline campaign is a different product from PvP.
- Quantum parity needs the **oracle to be able to run the PvP table** (P1 parity compares both at tolerance 0), so the oracle change is **additive**: read `gatherTicks`/`gatherLoad` from the active profile row (profiles 0 and 1 carry 42/48/60 and 25/25/25, profile 2 carries 28/24/32 and 30/35/25). Existing ids behave byte for byte as before.

**Follow-up cards.**
1. **AI-281 (Codex, oracle, additive):** replace the two static arrays by profile-row lookups (`FirstMatchSimulation.cs:605, :625-626`; `GatherAmount` caller in `FirstMatchRaces.LoadAmount` keeps the base amount argument). **Pin consequence: none for profiles 0 and 1** (gate: every existing fixture key green, `table_export_legacy` equal). New lines: `AI268_PVP_GATHER` (one worker per resource on Ashford Classic: first load tick and deposit tick equal the TS formula `work ticks + walk`), `AI268_PVP_TEMPO` (scripted bot: A6/A12/A24 ticks pinned as a count line). Needs the AI-279 profile field first (same card chain).
2. **Table rows (AI-278, shared with AI-267):** `gatherTicksGold/Wood/Stone`, `gatherLoadGold/Wood/Stone` per ruleset row; profile 2 = 28/24/32 and 30/35/25.
3. **Quantum:** AI-237 (economy: gather three resources) reads the row; run the economy parity script on profile 2 (first-land profile 0 stays as the existing pin) at tolerance 0: both seats, Ashford Classic plus one more file map (Twinmere Basin is the largest 160x88). AI-248 declares `pvp1v1` as its default.
4. **Parity scripts:** `p1_economy_pvp` (profile 2, oracle vs Quantum, equal bank and delivered totals every 200 ticks for 6000 ticks); `p1_tempo_bot` (the A6/A12/A24 script above); `p3` closed-form income check (workers x rate x time) at 200 and 1,000 units for profile 2 (AI-230 P3 invariant "economy totals equal the closed form").
5. **Playtest (game-playtester):** on the frozen candidate, normal touch input, 412x915: one worker per resource on Ashford Classic, measure gold delivered per minute with 1 and 5 gold workers (target model: 0.385 g/tick per worker, plus or minus 10 percent), and the 6th gold worker waits at the mine.

---

## One-line rulings

1. **AI-267:** new ruleset profile `pvp1v1` (default for Quantum skirmish and PvP): progression on, Hall levels 1-3 (not 5), hero only at Hall 3 and one at a time, bank 300/180/120, TS roster, pop 10+10 per Farm cap 500, gold/stone 5 workers per deposit, fixed starts; first-land and legacy skirmish defaults unchanged so no pin moves.
2. **AI-268:** `pvp1v1` uses the TS gathering table exactly (30/28, 35/24, 25/32) with TS production times; the oracle slowdown (D-188/D-205, pure ratios 0.56/0.36/0.53) stays only for first-land and legacy skirmish; the fix is data in the flagged ruleset rows plus an additive oracle lookup, no existing pin changes.
3. **Targets (model, TS table, Ashford Classic):** A6 0:31, A12 0:45, A24 1:14 trained Footmen; hero floor 1:46.

## User decisions needed

1. **Confirm that PvP follows TS gathering exactly**, i.e. D-188-01 and D-205-01 ("slower gathering", user playtest) apply to the offline First Land and legacy skirmish only. My recommendation is yes (TS is the gameplay target, balance tools are tuned for it, slowdown without slower production breaks ratios). If the user wants a slower macro for phone play, the correct lever is a uniform slowdown of the 6 gather numbers and nothing else in the row; I do not recommend it before a played PvP run.
2. **Confirm that the offline Quantum skirmish adopts `pvp1v1` (tiers on) too**, rather than keeping tiers off. Recommended yes: one profile, TS-true, and the computer already plays tiers (`FirstMatchComputer.cs:61`).

## Gate verdicts (this deliverable)

| Criterion | Verdict |
|---|---|
| Ruleset defaults vs TS (source) | **pass** for the ruling, current Unity default **revise** (tiers off, workers cap missing) |
| Economy tempo vs TS (source) | **revise** (income 0.36-0.56 of TS pure, about 0.5-0.7 effective, times at TS) |
| Time-to-army benchmark | **unverified** (model only; no scripted or played run) |
| Played behaviour, touch, device | **unverified** (docs-only assignment, no build used) |

## Handoffs

- **game-architect:** record both rulings in AI-230 (sections 4 and 5, rows AI-233, AI-243, AI-248); add the D- entry for the stored `profile` field (departure from D-133-01); AI-278 table schema. Correct the AI-266 text (Hall max 3).
- **game-coder / Codex:** AI-278, AI-279, AI-281 in that order; one fixture pass listing any moved line (expected: none, plus the declared settings-roundtrip key and the single `table_export` pin).
- **game-playtester:** scenarios in AI-268 follow-up 5 and the AI-267 tier-lock check after the candidate exists.
- **game-art-director:** none.

## Exact next action

Coordinator: record the two user decisions above (or accept the defaults) and dispatch AI-278 (table schema with the profile rows) to the Codex lane, with AI-279 and AI-281 behind it and AI-280 for the Quantum rows in the Claude lane.

## User decisions (2026-12-18)

- **D-268-02, PvP gathering tempo: a middle ground.** The user wants PvP somewhat slower than the TS game, between TS and First Land. For each resource, the `pvp1v1` income per worker-tick is the arithmetic mean of the TS rate and the First Land (oracle) rate, so about 0.78 of TS for gold, 0.68 for wood and 0.77 for stone by the pure ratios above. The exact work ticks and loads are chosen in the rulesets card (AI-282) so they hit those means in integers, and they are listed there. The target tempo becomes the midpoint of the two model rows on Ashford Crossing Classic, about A6 0:34, A12 0:49 and A24 1:22 (model, to be verified by the tempo bot within +15%). First Land and legacy skirmish keep their current rates, so no existing pin moves.
- **D-267-02, offline skirmish uses `pvp1v1`.** The user accepted the recommendation: offline Quantum or lockstep skirmish against the computer uses the `pvp1v1` profile with tiers on. Offline First Land stays unchanged.

## User decision (2026-12-18, later): D-268-03 supersedes D-268-02

After playing milestone 22, the user found gathering too fast and chose **half of the current gathering rate in every mode** (First Land, skirmish, PvP `pvp1v1` and the computer). D-268-02 (PvP at the mean of TS and First Land) no longer applies. Implemented by card AI-289 (Codex): work ticks doubled where possible, pins re-pinned as declared, and the Quantum tables and parity expectations regenerated. The `pvp1v1` gather rows in AI-282 become half of the current `skirmish-legacy` rows. The tempo targets in this file are void until AI-289 reports the new times to 6, 12 and 24 army.
