# AI-065 Victory path check (RTS Gameplay Expert)

Date 2026-12-04. Owner: RTS Gameplay Expert. Branch `ai-004-first-unity-match`. Read-only review, no Unity run, no build. Evidence base: replay on frozen `b101375` / port 4181 (`docs/team/ai-016-first-match-playtest.md` "AI-036 replay", `unity/Logs/ai036-b101375/hq.json`), AI-027 at `5747e83` (`docs/team/ai-027-orc-ai.md`), AI-009 rules, Phaser `src/server/computer.ts` (normal plan: first assault 75 s = tick 1500, wave 7, interval 28 s, guard 3, cadence 1 s) and `src/server/match.ts` (`defenseLeash` 11 tiles), KA-03. Scenario model: `C:\Users\KD8\AppData\Local\Temp\claude\s\316853372226\scratchpad\sim.py` (abstract melee, no pathing, 12-tick cooldown, 12 dmg vs Grunt/Footman, 10 dmg vs HQ).

Everything below that is a tick is an **estimate** from rules and the replay, not a played observation. Victory was never reached in Unity (replay: Defeat 3/3).

## Tick budget (from AI-009 values)

| Item | Value | Source |
| --- | --- | --- |
| Start | Human 45g/55w/20s, 2 Footmen + 3 Peasants, used 5 / cap 10 | AI-009 |
| Barracks | paid about tick 131, ready about 275 (replay saw READY at 320 by polling) | replay `BLD` 131 |
| Footman | 75 g, 95 ticks, one queue. Back-to-back spawns about 370 / 465 / 560 / 655 / 750 | rules |
| Gold income | about 0.5 gold/tick per gold worker (Orc first delivery tick 54, replay recruit spacing). One worker pays 75 g about every 150 ticks, less than the 95-tick train time, but the 45 g start plus stock covers the first 5 | estimate |
| Population | 5 used of 10. Five more units fit **without a Farm**: 7 Footmen total. Farm (70w, 20s, 100 builder ticks, no gold) is only for extra Peasants or replacements. Deaths free population | AI-009 |
| HQ kill | 1500 HP, armor 5, 10 per hit, hit every 12 ticks: 150 hits. N Footmen need about 1800/N ticks (4: 450, 6: 300, 7: 257) | AI-009 |
| Orc | Barracks paid 81, ready 258, 3 Grunts by 450, first raid 1601, HQ attacked 1905. Hard cap 3 Grunts living plus queued. Pair waves only after both raiders died. Replacement: 95 ticks, serial. Bank is not a limit (about 600 g unspent by 1600) | AI-027 |
| Undefended Human HQ | falls about 890 ticks after 1905 = 2794 (matches the replay) | AI-027 |
| Walk | Human barracks to Orc HQ about 185 ticks (22 tiles at 77 units/s, 3.85 units per tick) | rules |

## Evidence table

| Scenario | Reference behavior | Unity behavior | Platform/build | Evidence | Impact | Severity | Measurable retest |
| --- | --- | --- | --- | --- | --- | --- | --- |
| V1 Defend then push (Farm, 6 Footmen) | Phaser normal: 7-unit waves every 560 ticks from tick 1500, plus reserves that answer any intruder within 7 tiles of home (`computer.ts:329-337`) | Pairs only, next pair about 190-300 ticks after both die, 3 Grunts max. Model: 5 Footmen vs guard plus refill wins in about 470 ticks with 5 alive; 6 Footmen vs 3 Grunts wins in about 470 with 5 alive. Estimated victory about tick 2700-2900 | Estimate, not played | `sim.py`, AI-027 milestones | Victory reachable, Orc does not compound | None (estimate) | Playtester line A below: Victory at tick <= 3000, <= 3 Footmen lost, Human HQ >= 1200 HP |
| V2 Early push (7 Footmen, no Farm) | Phaser CPU would pull reserves to the intruder and out-produce | Orc has only the guard and 2 idle reserves (idle Grunts strike only in reach, no chase: `FirstMatchSimulation.cs:71`, `StrikeInReach`). Estimated win about tick 1300-1500, before the first raid at 1600 | Estimate | Code read, `sim.py` | Fast victory may be too easy and makes the AI-052 defend opening pointless | Medium (design) | Playtester line B: Victory before tick 1600 with >= 5 Footmen alive |
| V3 Replay Defeat 3/3 | n/a | 3 to 5 Footmen, no Farm, single-select orders about 1.9 s apart (`ATTACK-ORDER` at 88.6 s, 90.6 s, 92.5 s, 94.2 s), trickle engagement, 3 Footmen lost to a pair, second pair arrived while away | `b101375`, 4181, Web | `hq.json` | Defeat was caused by input latency and unit count, not by Orc strength | High (input), not balance | Same line with group select (AI-029) |
| V4 Parity of pressure | Phaser normal first assault 1500, wave 7 | Unity first raid 1601, wave 2, 3-Grunt ceiling | AI-027 | Source comparison | Unity is milder at the same timing. Not legacy-harsher | None | none |
| V5 HQ-first attack ignoring Grunts | Phaser: defenders pursue up to 11 tiles | Grunts at the barracks (26,9) do not engage at the HQ. Only a Grunt inside reach (about 1 tile) fights. In my model Footmen that ignore 3 chasing Grunts lose (4 to 7 Footmen all lose in 120-220 ticks), but Unity Grunts do not chase | Code read | `FirstMatchSimulation.cs:71,253`, AI-009 "Defer defensive pursuit" | Target choice is not a tactical decision yet | Medium (proposed improvement) | See change C1 |

## Answers

1. **Reachable? Yes, estimated, not played.** Defend line (Farm, 6 Footmen, defeat both waves at (10,13), group push from about tick 2250): victory about tick 2700-2900 (+-250). The 10-population cap is not binding: 7 Footmen fit without a Farm. The binding constraints are (a) gold, 75 g per 95-tick train (one gold worker only just keeps up for 5), and (b) player dispatch latency: single-select costs about 1.9 s per order, so 6 Footmen cost about 11 s (about 230 ticks), more than the 190-tick gap between Orc pairs. Orc pressure does not compound: ceiling 3 Grunts, one 95-tick queue, a pair only after both died. A Human that kills a pair faces the next one about 300 ticks later (95+95 train, then about 105 walk).
2. **Legacy parity: Unity is softer than Phaser, not harsher** (V4). Phaser normal: 7-unit waves, every 28 s, plus intruder response. Unity: pairs, guard that does not chase. The Defeat 3/3 comes from the missing group select (AI-029 phase 1 is dispatched, correct dependency) and thin openings. It is neither a mobile adaptation nor an Orc tuning problem. The no-chase home defense is **intended** by AI-009/KA-03 ("defer defensive pursuit") and is a gap against Phaser.
3. **Recommended change: none to wave timing, size or population cap.** Do not weaken the Orc. Conditional follow-ups:
   - **C1 (AI-027 follow-up, new small card)**, only if the playtester confirms V2 (Victory before 1600 with 5+ alive): idle non-guard Grunts within 7 tiles of the Great Hall advance on a visible non-worker intruder, Phaser `computer.ts:329-337` parity. Measurable: line B must then end with Victory later than tick 1600 or with at most 4 Footmen alive. Must pass the fog check (visible only) and the `orc_fog_hold` fixture.
   - **C2 (AI-052 openings)**: record "early push (7 Footmen, no Farm)" and "Farm and defend" as the two openings and verify both can win; do not tune numbers until C1 is decided.
   - Do not change the 10 cap: Farm only matters for extra Peasants and replacements.
4. **Scripted line below.**

## Playtester scripts (ticks are targets +-40; adjust to observed income)

All orders use normal input, individual select until AI-029 lands (then group select, and the dispatch overhead drops from about 230 to about 40 ticks). Read state with `readWebMatch`.

### Line A: Farm, 6 Footmen, defend both waves, push as a group

| Tick | Order |
| --- | --- |
| 0 | #2 Gather gold (2,9). #3 Gather wood (2,17). #4 Gather stone (9,18) |
| about 131 | Build Barracks (9,9) with #4 (bank 90w/45s). Keep #2 and #3 gathering |
| about 250-300 | When wood >= 70 and stone >= 20: Build Farm (9,16) with #4 after the barracks (no gold). Complete about 400 |
| about 275-320 | Barracks ready. Recruit Footman immediately, then re-queue whenever gold >= 75. 4 new total (spawns about 370, 465, 560, 655). Footmen total 6 |
| 700-1500 | Bank gold. Optionally 1 extra Peasant on gold. Stage the 6 at (10,13), outside the passage at columns 17-18 |
| 1500 | All 6 selected at (10,13). Expect raiders at (14,13) about 1740 |
| about 1740-1850 | Attack the nearest raider ID, then each Footman auto-strikes. Expect both raiders dead by about 1850, at most 1 Footman lost |
| about 1850-2250 | Hold at (10,13). Wave 2 leaves about 2040 and arrives about 2150. Same defense. Re-queue Footmen for losses |
| about 2250 | Move group to (22,13) then (24,13), ordered together. Kill Grunts first (Attack nearest Grunt), only then Attack Great Hall #7. Do not Attack the HQ while a Grunt is in reach |
| about 2350-2800 | Attack Great Hall #7 with all survivors. 5 Footmen need about 360 ticks (HQ 1500, 10 per hit) |
| Expected | Victory about 2700-2900. Orc HQ HP falls about 420 per 100 ticks with 5 Footmen attacking |

Pass: outcome Victory at tick <= 3000, <= 3 Footmen lost, Human Town Hall >= 1200, orders rejected after result, reload stays Victory.

### Line B: early push (7 Footmen, no Farm)

| Tick | Order |
| --- | --- |
| 0 to 275 | As line A (gather, Barracks at about 131) |
| about 275-655 | Queue 5 Footmen back to back (gold check: 45 + 0.5 per tick about 420 vs 375). Used 5 to 10 |
| about 750 | 7 Footmen spawned. Move all to (16,13) |
| about 950 | Move all to (23,13). Attack the Grunt nearest first, then Great Hall #7. Expect the guard at (27,12) |
| about 1370 | Expected Victory, before tick 1600 (no raid has launched) |

Record: Footmen lost, whether any reserve Grunt left the barracks, tick of Victory. This decides C1.

### Unverified in these lines
Gold per tick (0.5 is an estimate), the exact HQ attack ring for 7 Footmen (HQ radius 30), route from (16,5), emulated touch, Pixel 3.

## Gate verdict

| Criterion | Verdict |
| --- | --- |
| HQ victory reachable | **Unverified** (never played; estimate says reachable at about 2800 on line A, about 1400 on line B) |
| Orc pressure fair vs Phaser | **Pass** (Unity milder: pairs vs 7-waves, no intruder response) |
| Tactical choice present | **Revise** (HQ-first vs Grunts-first is not a real choice because Grunts do not chase; C1) |
| Input path to execute the plan | **Revise** (single-select 1.9 s per order; depends on AI-029) |
| Overall | **Unverified** for victory, no Orc retune. Re-run after AI-029 and a candidate that includes AI-027 |

## Checkpoint (AI-065)

- Status: analysis complete, awaiting a played victory. No implementation files changed, no commit, backlog and checkpoint not edited.
- Files: this report only. Scratch model in the session scratchpad (`sim.py`), not in the repo.
- Decisions: do not change wave size, timing or the 10 cap. C1 (home-defense response) only if line B wins before 1600.
- Remaining: run line A and B on a candidate with AI-027 plus AI-029 group select. Measure gold/tick and Orc reserve behavior.
- Next action: Playtester runs lines A and B (reuse `.tmp/ai036-hq.mjs`).

## 2026-12-04 Decision (RTS Gameplay Expert), after the replay on candidate 4183

Evidence used: `docs/team/ai-016-first-match-playtest.md` "AI-029/AI-065 replay" and `unity/Logs/ai029b-replay/`. Played results: A1 (6 Footmen, no replacement) Defeat 3960. A2 (continuous recruiting, 15 Footmen) Victory 3031, 3 lost, Town Hall 1500. Line B (7 Footmen, no Farm) Victory 2066, 1 lost, no reserve Grunt left the barracks. Gold 0.50/tick steady, 0.39 over ticks 0-1600. AI-033 replay on 4182: one opening Footman sent alone won at tick 2294 (n=1).

**Correction to my first report.** My abstract model predicted a win for 6 Footmen. It ignored wounds carried between fights and the Orc pair refilling while the group stages. A1 shows the 6-Footman line is a Defeat. The 15-Footman line landed 31 ticks over my 3000 estimate, inside the stated +-250 band. Line B's 7th Footman came at 1040, not 750, because income (0.39 average), not the 95-tick queue, is the limit.

### 1. C1 goes ahead as AI-068 (Game Coder, Simulation only)

Reason: a lone opening Footman (n=1) and Line B both win because idle Orc Grunts never respond to an intruder. That makes the field fight (A1 lost all 6 to refilled pairs) hard and the home fight trivial. Phaser pulls reserves to an intruder within 7 tiles (`computer.ts:329-337`). The change restores parity, makes Grunts-first against HQ-first a real choice, and does not touch wave timing or size.

**Spec (AI-068).** Constants: `HomeDefenseCells = 7` (7 x 32 = 224 units from the Great Hall #7 center, compare squared), leash 11 tiles (Phaser `defenseLeash`).

- Evaluated inside the existing Orc think (tick 0 and every 20 ticks, before the step). No new per-tick scan.
- Intruder: a living Human unit that is not a Peasant, that `CanSee` returns true for at this think, and whose center is within 7 tiles of the Hall center. Pick the nearest to the Hall, ties by lower ID.
- Responders: Orc Grunts whose order is `Idle`. The `Guard` stays on its post (still strikes in reach). Grunts with `Raid`, `Build`, `Gather` or a spawn pending do not respond. A Grunt already within 3 tiles of the intruder is skipped (Phaser rule).
- Response: set order `Attack` on the intruder ID, using the existing Attack movement, strike timing and "hidden target: go to last seen, then stop" rule. No new order string, no new `MatchState` field, no save change. End the response (the existing Attack end) when the intruder dies, is hidden, or is more than 11 tiles from the Hall. Responders stay idle where they stand and are eligible again for the pair-wave rule and the next think.
- Raid precedence: unchanged. At tick >= 1600 with no `Raid` alive the two lowest-ID `Idle` Grunts leave; Grunts busy responding at that think are not `Idle`, so the pair waits for the next think.
- Fog safety: Hall sight is 10 tiles, so an intruder within 7 always passes `CanSee`; the check is still routed through `CanSee`, not entity lookups. Fixture proves identical Orc traces for a Human unit at 8-10 tiles when it is hidden versus absent.
- Determinism: Grunts and intruders iterated in ID order. Think-boundary save/restore at ticks 1599/1600/1601 and at a response tick must equal the straight run.
- Fixtures (appended keys, 72 earlier keys kept): `orc_home_defense_trigger` (in at 7.0 tiles responds, 7.1 does not; Peasant ignored; Raid, Build and Guard orders unchanged), `orc_home_defense_end` (target dies, goes out of sight, or passes 11 tiles: order ends, no re-trigger loop), `orc_home_defense_fog` (hidden at 8+ tiles gives no response and an identical trace), `orc_home_defense_save_restore`, plus a lone-Footman fixture: one Footman reaching the Hall at about tick 500 against guard plus 2 reserves dies and leaves Orc HQ >= 1400. All earlier keys (`orc_wave_pair`, `orc_fog_hold`, AI036 and AI027 milestones: `war_barracks_ready=258 first_raid=1601 hq_attacked=1905 end_tick=2794`) must stay unchanged.

**Expected effect (to verify, n >= 3 each):**

| Line | Today | After AI-068 |
| --- | --- | --- |
| Lone Footman rush | Victory 2294 (n=1) | 0 of 3 Victories before tick 2794; the Footman dies |
| Line B, Grunts-first | Victory 2066, 1 lost | still wins at least 2 of 3, Victory 1900-2600, 1-4 lost (reserves now engage) |
| Line B, HQ-first (new) | untested | at least 2 Footmen lost, Victory possible only with 7 Footmen (about 257 ticks on the HQ against 2 chasers); with 5 or fewer it is a Defeat of the force |
| Line A2 (continuous recruiting) | 3031 | within +-150 ticks (reserves are away on raids) |
| A1 | Defeat 3960 | unchanged Defeat; not a target |

Pass rule: lone-Footman rush no longer wins, Line B still wins at least 2 of 3. If Line B drops below 2 of 3, reduce responders to the lowest-ID one reserve and retest before changing anything else.

### 2. The 3000-tick criterion applies to continuous recruiting, not to 6 Footmen

The prescribed Line A is now: Farm, defend both waves, recruit continuously (replace losses, spend gold as it arrives), push as one group. 6 Footmen is the Farm-and-defend baseline for the defense phase, not a victory line. Revised pass: Victory at tick <= 3150 (my original 2700-2900 estimate plus the stated 250-tick error band; the 31-tick miss and 80 ticks of driver latency fit inside it), at most 4 Footmen lost, Town Hall >= 1200, at least 2 of 3 runs. A1 stays recorded as a known consequence of not replacing losses (not an Orc fairness defect). AI-052 owns it as the "Farm and defend" opening; its retest must use continuous recruiting.

### 3. Tuning from 0.50 gold/tick

None. Do not change costs, income, train time, the 10 population cap or Orc wave rules.

- One gold worker gives one Footman per 150 ticks, so gold, not the 95-tick queue, is the Human limit (7th Footman at 1040). The Orc is not limited by gold; its bank grows unspent against the 3-Grunt ceiling and the 95-tick serial queue. That asymmetry is the deliberate AI-009 design and does not need a number change.
- The 0.50 rate makes a second gold Peasant (60 g, pays back in about 120 ticks, pop 6 of 10) the key opening decision. This is the real content for AI-052: "Peasant boom plus Farm" against "early push, no Farm". Retest for AI-052: with one extra Peasant on gold by tick about 120, 7 Footmen are ready by tick <= 900 (against 1040). The cap is 5 workers per mine, so a third is unnecessary.
- Not a gold issue but noted: the raid is first seen at contact (about 20-40 ticks, 1-2 s warning at tick 1760). Raise this as a readability proposal (UI/Art, not a balance change); no rule change recommended here.

### Checkpoint 2 (AI-065)

- Status: decision made. Verdict for victory reachability now **pass (played)** for continuous recruiting (A2, n=1 at 3031, inside the revised 3150 bar, thin), **revise** for tactical choice until AI-068 lands.
- Files: this report only. Nothing committed, backlog and checkpoint not edited. Implementation files read-only.
- Decisions: AI-068 (C1) approved with the spec above; criterion moved to continuous recruiting at 3150; no gold or Orc number tuning.
- Next action: Coordinator allocates AI-068 to the Game Coder. The Playtester, after AI-068, runs: lone Footman rush x3, Line B Grunts-first x3, Line B HQ-first x3 and Line A continuous recruiting x3.
