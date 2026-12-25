# AI-398 Computer waves

Status **Blocked**. Owner Codex Coder. Base 8c80bdab, branch codex/ai-398-waves. The backlog lists AI-401's verdict as preferred. Windows, .NET SDK 5.0.401, OracleRunner Release. Project editor Unity 6000.6.5f1. No Unity target built. Simulation and fixtures committed at `1e18a286`.

## Diagnosis

Normal New, offset 0, on the base commit. Seven fighters set out at tick 1501. The old live-raid branch filled vacancies with one reserve at tick 2121, one at 2161, two at 2201 and two at 2961. The first Hall hit was tick 2389, defeat was tick 3157, and the Hall still recorded one launch. The top-up branch updates departure strength without advancing the counter or the next assault tick. Its `Math.Min(2, free)` admits a single reinforcement as soon as only one slot is free. The first Hall hit can depend on that stream, so preserving the opening order alone does not guarantee its tick.

The worktree has no Quantum computer planner. `World.qtn` declares `WComputerSeat1` as a flag pending AI-247 and `WorldSim` has the Raid movement and combat consumer. The local Quantum driver can set the seat flag, but there is no corresponding think loop, Hall assault timer or wave counter in the Quantum world. The playable offline computer runs through `FirstMatchRuntime` and `FirstMatchSimulation`.

## Implementation and retunes

Normal and Hard stage reserves near the Hall, dispatch one cohort per eligible think and increment the Hall counter once. Home defense takes priority. A wave still on the field blocks the next departure until it ends or is recalled at the next wave's hold deadline. At that deadline (due + 2,400 ticks on Normal or 1,800 on Hard) two ready fighters above the home guard can launch together even when strength or tower gates would otherwise hold them. A home intrusion still suspends departure, and recruits or returning fighters must supply the pair. An optional scout leaves only if the home count still permits a pair. Seat visibility and aged scouting memory remain the sources of enemy information.

1. Attempt 1 kept the opening caps, escalation targets and cadence, removed live top-ups, staged at home and allowed the overdue pair. Four Normal outcomes got harder and 28 of 60 first-hit comparisons missed the tolerance.
2. Attempt 2 put more fighters in the opening, lowering its guard to two and allowing Normal to send eight. It added 360 ticks between Normal launches and 240 on Hard, with later size caps of 6/7/8 and 8/10/12 respectively, before tower allowances. It also kept scouts from taking the last pair. A larger opening could not reproduce when staggered replacements used to reach the Hall. The slower later waves recovered Normal Passive survivals. Hard Average offset 0 lost at 5,976 instead of 10,744, with the first Hall hit moving from 10,508 to 5,643. Normal New offset 0 moved in the opposite direction, with its first hit moving from 2,389 to 4,583. The two attempts did not find a shared tuning that preserved both the opening and subsequent pressure.

No alert code, resource grants, hidden enemy reads or save fields were added.

## Checks and expected pins

- Focused extracted fixture bodies ran under .NET with Unity logging and JSON shims. The new `computer_waves=1` check covers vacancy, home defense, the pair's deadline, one count per departure, and matching departure IDs after JSON round-trip and reversed unit order. Think ticks for opening and fallback were Normal 1500/4820 and Hard 1160/3680, both 8 then 2. Scripted matches below report post-step ticks.
- An old Normal state written at tick 2201 had wave count 1, assault tick 2060 and departure strength 15518. The patched simulation loaded those fields and launched wave 2 at tick 3381 when the harness removed old raiders at the player's doorstep. The extracted determinism fixture also matched uninterrupted and resumed hashes.
- Pin changes observed or expected on Normal/Hard AI traces. `AI117B_RAID` first Hall hits for Human Normal/Hard 2389/2213 to 3539/2020, Orc Normal/Hard 2321/2066 to 2300/1981. Also `AI135_SKIRMISH_PASSIVE`, `AI187_COMPUTER_PASSIVE`, `AI161F_MATRIX`, `AI350_WAVE_STRENGTH`, `AI352_WAVE_RETREAT`, `AI353F_CURVE`, `AI353F_DETERMINISM`, `AI353G_NATURAL_SCOUT`, `AI373_BEFORE` and `AI373_ESCALATION`. The full Unity fixture should establish any further AI-dependent pins. Easy retained its extracted pins.
- All 38 `p1-*.replay` Oracle summaries were byte-identical with computer thinking off and stats on. Four First Land counterparts were byte-identical with legacy thinking enabled. One Easy computer-on replay with a summary at every tick was byte-identical across 5,500 ticks. On this evidence no changes are expected to `world-parity.ps1`, `build-parity.ps1`, the P1 replay expectations, or the six `skirmish-{combat,movement}-*.golden` files. Rule exports still use the existing nominal plan fields. Quantum replay execution, Skirmish goldens, the no-warning UI assertion and the full Unity batch fixture await the coordinator.

## Bot matrix and wave traces

All three matrices ran the existing FirstMatchEasyBot orders on Ashford Classic, tiers off, with New, Average, Good and Passive at offsets 0, 47, 93, 141 and 187. End limit 24,000 ticks. The .NET driver recorded the first decrease in player Hall HP, departures when the serialized Hall count advanced and the terminal state hash. Logs and runner are under `.tmp/ai398` in the worktree.

Each cell lists offsets in that order. V = player victory, D = defeat, H = held at the limit. None means the Hall was never hit.

| Difficulty / bot | Outcomes at offsets, base / attempt 1 / attempt 2 | First Hall hits, base | Attempt 1 | Attempt 2 | End tick range, base / attempt 2 |
| --- | --- | --- | --- | --- | --- |
| easy / New | HHHHH / HHHHH / HHHHH | 6957, none, none, none, none | 6957, none, none, none, none | 6957, none, none, none, none | 24000 / 24000 |
| easy / Average | VVVVV / VVVVV / VVVVV | none, none, none, none, none | none, none, none, none, none | none, none, none, none, none | 6944-7111 / 6944-7111 |
| easy / Good | VVVVV / VVVVV / VVVVV | none, none, none, none, none | none, none, none, none, none | none, none, none, none, none | 3796-3986 / 3796-3986 |
| easy / Passive | HHHHH / HHHHH / HHHHH | none, none, none, none, none | none, none, none, none, none | none, none, none, none, none | 24000 / 24000 |
| normal / New | DDDDD / DDDDD / DDDDD | 2389, 2389, 2389, 2389, 2389 | 2956, 2916, 2923, 2916, 2916 | 4583, 4583, 4587, 3620, 3623 | 3128-3157 / 5021-6245 |
| normal / Average | DVDDV / DDDDD / VHDDD | 6605, 7100, 6958, 6892, none | 7036, 7774, 6839, 6719, 7543 | none, none, 10802, 8347, 20491 | 7134-9852 / 7137-24000 |
| normal / Good | VVVVV / VVVVV / VVVVV | none, none, none, none, none | none, none, none, none, none | none, none, none, none, none | 3845-4236 / 3804-3998 |
| normal / Passive | DHDHD / DDDDD / HHHHH | 14978, none, 12623, none, 20493 | 7036, 7774, 6839, 6719, 7626 | none, none, none, none, none | 12921-24000 / 24000 |
| hard / New | DDDDD / DDDDD / DDDDD | 2049, 2049, 1999, 2049, 2049 | 2624, 2686, 2602, 2602, 2689 | 1985, 1935, 1942, 2037, 1935 | 2544-2679 / 2330-2438 |
| hard / Average | DDDDD / DDDDD / DDDDD | 10508, 6921, 5830, 5786, 6737 | 5558, 4627, 4631, 4883, 5563 | 5643, 6610, 6342, 5475, 6308 | 6086-10744 / 5794-6884 |
| hard / Good | VVVVV / VVVVV / VVVVV | none, none, none, none, none | none, none, none, none, none | none, none, none, none, none | 3818-3988 / 3820-4014 |
| hard / Passive | DDDDD / DDDDD / DDDDD | 10508, 6921, 5830, 5786, 6737 | 5558, 4627, 4631, 4883, 5563 | 5643, 6610, 6342, 5475, 6308 | 6086-10744 / 5794-6884 |

Attempt 2 changed 6 outcomes and missed the first-hit tolerance in 23 of 60 matches. 37 met both conditions. All 20 Easy end hashes matched.

Outcome changes by difficulty, bot and offset.

- normal Average 0 Defeat to Victory
- normal Average 47 Victory to Hold
- normal Average 187 Victory to Defeat
- normal Passive 0 Defeat to Hold
- normal Passive 93 Defeat to Hold
- normal Passive 187 Defeat to Hold

Counted departures below are tick:size at offset zero. The base still topped up some live attacks. In the retained candidate, every newly observed raid entry coincided with a counted departure. The bot sometimes labels that as reinforcements when the previous tick still had raiders. Those old units left the raid in the same think the new cohort departed.

| Difficulty / bot | Base | Retained candidate |
| --- | --- | --- |
| easy / New | 2121:5, 4121:5, 6121:5, 8121:5, 10121:5, 12121:5, 14121:5, 16121:5, 18121:5, 20121:5, 22121:5 | 2121:5, 4121:5, 6121:5, 8121:5, 10121:5, 12121:5, 14121:5, 16121:5, 18121:5, 20121:5, 22121:5 |
| easy / Average | 2121:5, 4121:5, 6121:5 | 2121:5, 4121:5, 6121:5 |
| easy / Good | 2121:5 | 2121:5 |
| easy / Passive | 2121:5, 4121:5, 6121:5, 8121:5, 10121:5, 12121:5, 14121:5, 16121:5, 18121:5, 20121:5, 22121:5 | 2121:5, 4121:5, 6121:5, 8121:5, 10121:5, 12121:5, 14121:5, 16121:5, 18121:5, 20121:5, 22121:5 |
| normal / New | 1501:7 | 1501:8, 2881:4, 3801:6, 4881:8 |
| normal / Average | 1501:7, 2801:4, 4501:9, 5841:9, 7501:10 | 1501:8, 4721:6, 6381:7 |
| normal / Good | 1501:7 | 1501:8 |
| normal / Passive | 1501:7, 2801:4, 4501:9, 5841:9, 7001:10, 8481:9, 10001:10, 11241:9, 12521:10, 14061:9, 14881:10 | 1501:8, 4721:6, 6381:7, 7761:8, 9901:8, 12021:8, 13741:8, 15561:8, 17341:8, 19361:8, 21641:8, 23741:8 |
| hard / New | 1161:7 | 1161:9 |
| hard / Average | 1161:7, 3441:7, 5241:11, 6641:12, 7981:12, 9541:12 | 1161:9, 2521:4, 4101:10, 4821:12 |
| hard / Good | 1161:7, 3441:7 | 1161:9 |
| hard / Passive | 1161:7, 3441:7, 5241:11, 6641:12, 7981:12, 9541:12 | 1161:9, 2521:4, 4101:10, 4821:12 |

## Next action

Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `codex/ai-398-waves` and check for `computer_waves=1` before deciding whether to retune again.
