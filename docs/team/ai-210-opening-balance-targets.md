# AI-210 First-minutes balance targets (RTS Gameplay Expert)

Date 2026-12-15. Not committed. Inputs: `ai-206-playtest-vs-ts-m16.md` (critique 2, 3, card 2), deviation register D-188-01 and D-205-01. No code changed. Timelines below are a **model** from AI-206 rates (about 5.9 gold/s per gold worker, 140-tick Barracks, 95-tick Footman, 20 Hz), not a played run: Unverified until the playtester repeats them.

## 1. Facts, verified in code

| Claim | TS (read only) | Unity |
|---|---|---|
| Start bank | `src/shared/economy.ts:9` 300/180/120, both seats (`match.ts:152`) | **First Land** (default map): `unity/.../FirstMatchState.cs:26` and `FirstMatchSettings.cs:18` give 45/55/20; computer 75/55/20 (+30 gold head start, `FirstMatchSettings.cs:142-149`, first-land only). **Skirmish maps** (every other map): `FirstMatchSettings.cs:44` 300/180/120, both equal |
| Start units | `match.ts:156-168`: Hall, 3 blades, 2 ranged, 1 polearm, 3 workers = pop 9 | First Land: Hall, 3 peasants, 2 footmen (computer 3 workers + 1 grunt), pop 5/4 (`FirstMatchState.cs:27`). Skirmish: the TS roster, pop 9 (`FirstMatchSimulation.cs:79-100`) |
| Gather | `economy.ts:10-14` 30/28, 35/24, 25/32 (load/ticks) | `FirstMatchSimulation.cs:583` loads 25/25/25, ticks 42/48/60 |
| Computer first wave | `computer.ts:12-15` first 105/75/58 s, wave 5/7/10, guard 3/3/4; also needs reserve >= guard+4 (`computer.ts:343`) | **First Land** uses the AI-009 script: `FirstMatchDifficulty.cs:16` first wave tick 2240/1600/1240 (1:52, 1:20, 1:02), wave 2/2/3; raid gate `FirstMatchSimulation.cs:1195-1198`. **Skirmish** uses a TS port: `FirstMatchComputer.cs:26` 2100/1500/1160 ticks, wave 5/7/10, reserve >= guard+4 (`:323`) |

**Key finding.** The AI-206 "Unity vs TS" gap is mostly a **ruleset** gap, not a tuning gap. The default map First Land is the AI-009 pinned fixture map (lean bank, scripted 2-grunt raid at 1:20). Every skirmish map already starts with the TS bank and roster and the TS computer plan. AI-206 compared First Land against TS Ashford Expanded.

Pure work-time ratio Unity/TS per worker: gold (25/42)/(30/28) = **0.56**; stone (25/60)/(25/32) = **0.53**; wood (25/48)/(35/24) = **0.36**. So by the rules wood is cut the most, not gold; AI-206's "wood and stone about 0.9x" is a cross-run reading and travel time dilutes the real figure (Unverified). Gold is not cut harder than the others. The measured 0.57x for gold matches the formula; wood and stone were not measured on one map.

## 2. Recommendation

1. **Keep the gathering slowdown. Compensate in the bank, not the rates.** Scale the First Land start to about 0.6 of TS (the same factor as the slower income): **180 gold / 110 wood / 60 stone**, same bank for both seats (drop the +30 computer head start, which D-133-04 already drops on skirmish). Reasoning: Barracks (90w/45s) is affordable at t=0, two Footmen (150g) are affordable at once, a Farm (70w/20s) needs one wood trip. Gold is kept at 60% (not cut less than wood) because gold only pays units and the bank must cover the first 2 soldiers; do not raise gold rate separately.
2. **Starting units: unchanged on First Land** (3 peasants, 2 footmen). Adding units shifts ids and nextId (12) and breaks the pinned roster. Skirmish keeps the 9-unit TS roster.
3. **First Land computer first wave** (size unchanged, so only the time moves): Easy **5400 ticks (4:30)**, Normal **3600 (3:00)**, Hard **2400 (2:00)**; wave size 2 / 2 / 3. No raid before 2:00 on any difficulty; Normal gives the player 3 minutes. Second wave: at least 90 s after the first wave dies on Easy and Normal.
4. **Skirmish maps: do not change the plan tables.** The reserve >= guard+4 gate (7 or more soldiers on Normal) plus the slower computer economy already puts the first wave late (TS Normal: none in 5.8 min, n=1). Acceptance is a playtest: first skirmish raid on Normal not before 3:00 and at least 3 raiders; if earlier, add a 2700-tick floor for Normal.
5. **Readability extras** (inside the slice): a 10 s "Raiders approaching" banner when the wave leaves (card 1 alert); a hint at pop 8/10 "Build a Farm"; new peasants auto-gather the last used deposit (card 3). A phone view shows about 1/6 of the map, so the raid tell is part of fairness.
6. Alternative if the pinned First Land must stay byte for byte: make a skirmish map the default new-match map and leave First Land as the "AI-009 classic" opening. Cheapest in fixtures (zero First Land lines change), but the default player experience changes and AI-209-style map choice must be shown in the lobby.

## 3. Expected timeline (First Land, Normal, 1 worker each on gold, wood, stone)

| Event | Before (model, plus AI-206 observed) | After (model) |
|---|---|---|
| Barracks placed | 0:20 observed (needs +35 wood, +25 stone) | 0:08 (walk only) |
| Barracks complete | about 0:30 (140 ticks) | about 0:16 |
| First Footman out | about 0:35 | about 0:21 |
| First 5 trained soldiers (375g) | about 1:30 with one gold worker (about 56 s of gold after the 45 start) | about 0:55 (180 start, 33 s of gold; needs a Farm at pop 10) |
| Farm needed | at pop 10, about 1:30 | about 0:50 |
| First computer raid leaves | 1:20 (arrives about 1:25, observed) | 3:00 (arrives about 3:05) |
| Army when raid arrives | 2 footmen + 0 to 3 trained | 5 to 9 soldiers |

## 4. Pinned fixture lines that would change (First Land path)

- `FirstMatchState.cs:26` bank and `FirstMatchSettings.cs:18`, `:147` head start; fixture `FirstMatchFixtureVerifier.cs:5664` ("AI-009 seat banks", `45,55,20,75,55,20`) and the keys `settings_default_state_identical`, `setup_default_equals_legacy`, `settings_start_bank`, `settings_tiers_bank_roundtrip`, `map_first_land_unchanged`, `skirmish_first_land_unchanged`, `computer_first_land_unchanged`.
- Raid time: `FirstMatchDifficulty.cs:16`, `FirstMatchSimulation.cs:11` `RaidStartTick`; fixture lines `:1050`, `:1394`, `:1396`, `:1487`, `:6951` (Normal first wave = RaidStartTick), keys `raid_gate`, `raid_gate_required`, `difficulty_first_raid`, `difficulty_knob_first_wave`, `difficulty_passive`.
- Defeat windows: `passive_raid_defeat_by_4500` and `orc_player_passive_defeat_by_4500` (a raid leaving at 3600 cannot end the match by 4500; the Hall took about 100 s to lose 730 HP in AI-206, so the window moves to about 9000).
- Opening-script fixtures that buy at 90w/45s (`:2975`, `:3111`, `:4828`, `:5326`) keep working, but any tick-exact value after the Barracks purchase moves.
- AI-009 doc `ai-009-first-slice-rules.md` line 59 (tick 1600) and line 69 (final bank `75 / 90 / 45`); deviation register: new D- entry, amends D-105-01 and D-133-04.
- Skirmish path (recommendation 4): no fixture change.

## 5. Gate and retest

Verdict: **revise** for First Land opening (lean bank plus 1:20 raid); gold-vs-wood cut: **pass, no change** (formula shows wood cut most). Retest for the playtester, same build, 412x915 touch, passive and active runs: Barracks complete <= 0:20 game time; 5 trained soldiers <= 1:00 with one gold worker; no enemy unit within 10 cells of the Hall before 3:00 on Normal, 2:00 on Hard, 4:30 on Easy; first raid size 2 (Hard 3); skirmish Normal first raid >= 3:00 with >= 3 raiders. Classification: proposed improvement (First Land ruleset revision), deliberate mobile adaptation for the banner.

## Exact next action

Game-architect: choose option in section 2.6 (revise First Land or change the default map) and record the D- entry; game-coder then changes the four constants and re-pins the lines in section 4; game-playtester repeats the section 5 run.

## AI-211 checkpoint (Game Coder, 2026-12-15)

Status: Done (fixtures), playtest pending. Implemented section 2.1-2.3 as decided by the user ("Ret First Land"); the "Raiders approaching" banner and the other helpers were dropped (PvP direction). First Land starts both seats on 180/110/60 with no computer head start (`FirstMatchSettings.cs`); the scripted raid leaves at ticks 5400/3600/2400 (Easy/Normal/Hard, sizes 2/2/3) and on Easy and Normal the next wave waits 1800 ticks after the last raider died, kept in the computer Hall's `work` (`FirstMatchDifficulty.cs`, `FirstMatchSimulation.cs`; no save-format change). Skirmish and gathering unchanged. Deviation D-211-01; AI-009 doc lines 15, 59 and 69 updated. Fixtures: new key `first_land_opening=1`, every existing key green; re-pinned lines are the bank, raid-time, passive-defeat (window 9000, keys keep their `_by_4500` names) and trace hashes. Next action: game-playtester repeats the section 5 run on a build of this commit.
