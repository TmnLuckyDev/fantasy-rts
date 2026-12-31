# AI-585 · Human campaign release acceptance

**Full release blocked.** Missions 1–4 can ship after the coordinator’s Unity gate. Keep 5–8 marked **Coming later**. The Iron Ships passed its offline checks and follows two held missions. Codex owns this card.

`codex/gathered` at `d72af91c` includes the finished campaign sources from `queue24.done`, including the resumed AI-552 merge (`9330416b`). `int/batch7`, the latest AI-526 base and AI-568 were already present. The AI-552 merge preserved gathered gameplay values. On `codex/ai-585-campaign-acceptance`, `3e01a966` corrected the page fixture’s obsolete assumptions about Mission 4. `83b44d99` queues Bess’s existing wagon lines only while she lives. The wagon still appears and can be rescued.

| Mission | Offline verdict and evidence |
| --- | --- |
| 1 · The Silent Bell | **PASS** · Three stars earned. Camp-first victory waits for the bell. Hard good 5/5 first attempts. |
| 2 · Eyes in the Reeds | **PASS** · Three stars earned. Hard good 5/5 first attempts. |
| 3 · Smoke at Ashford | **PASS** · Three stars earned. Hard good 5/5, average 3/5 within three attempts. |
| 4 · The Long Night | **PASS** · Three stars earned and wagon dialogue regression passes. Hard good 5/5, average 1/5 within three attempts. |
| 5 · The Empty Camp | **FAIL** · Three stars earned and Hard good 5/5. Hard new seed 4 reached 25 minutes without an outcome. |
| 6 · Under the Hill | **FAIL** · Three stars earned. The fixture wins with Aldren and one villager at the exit while other rescued villagers remain behind. Hard good 3/5 first attempts, 5/5 after retries. |
| 7 · The Iron Ships | **PASS** · Three stars earned, one clock per difficulty, ferry save hashes match. Hard good 5/5. Release follows 5–6. |
| 8 · Ring the Bells | **FAIL** · Three stars earned and Hard good 5/5. Hard new seeds 1 and 5 reached 25 minutes without an outcome. |

| Acceptance rule | Result and proof |
| --- | --- |
| Launch from campaign page | **FAIL · Unity pending.** All eight IDs resolve in page order. Corrected page fixture compiles and asserts lock and launch wiring. |
| Correct briefing | **PASS offline** · AI-565 checked all eight opening goal lists. `BriefLines` and `BriefGoals` read the opening triggers. |
| Complete every goal | **FAIL** · `CheckDelveOrder` reproduces the partial evacuation in Mission 6. The other chapters reached victory with all their optional goals. |
| Earn every star | **PASS** · Every mission produced a three-star result. The scoring fixture checks the one- and two-star paths. |
| Easy and Normal wins | **PASS** · Easy new/average/good 120/120. Normal average/good 80/80 within three tries, 79/80 first try. |
| Hard is beatable | **PASS for good** · 38/40 first tries, 40/40 with retries. Average 33/40 with retries, with Missions 3–4 the steepest. |
| Save at an arbitrary tick | **PASS offline** · AI-568 checked 4,034 seeded reloads across all eight missions. AI-563 covered dialogue, construction and loaded ferries. The final campaign-row run also passed. |
| Defeat and restart | **PASS offline** · `campaign_row=1` covers defeat, save, retry and unchanged progression on loss. Unity retry button pending. |
| Closing talk and progress | **PASS offline** · Campaign row finishes all 24 mission/difficulty pairs. Talk cursor and closing saves passed AI-563. |
| Unlock the next mission | **PASS offline** · One record per difficulty advanced 1→8. Mission 8 had no successor. |
| Read the texts | **FAIL · Unity pending.** AI-565 reviewed 344 strings. Portrait wrapping and glyphs still need a device check. |
| No stall | **FAIL** · 398/401 profile attempts resolved. Three Hard runs timed out at tick 30,000 in 5 and 8, with gathering workers and advancing troops still alive. |
| Tick cost | **FAIL at peak** · 168,459 measured steps, 0.13–1.06 ms mission p95. Missions 5 and 8 peaked at 78.4 and 123.5 ms against a 50 ms tick interval. Profile in Unity WebGL. |

The campaign checks kept the shared decisions. Ordered gathering and hidden enemy structures passed Mission 7’s opening assertions. Build information/BUILD/STOP BUILDING and wall placement on finger lift have fixture coverage pending Unity execution. `WorkersPass` covers owner workers crossing foundations. AI-565 found no farm-building prompts or advance attack warnings. The campaign launches offline, with online PvP, monetization rules and original asset requirements outside this card’s changes.

Windows .NET SDK 5.0.401 Release with Unity 6000.6.5f1 assembly references. Full MissionLab passed 11 keys, the final middle fixtures passed, determinism lint passed 62 files, and Quantum compiled. All 97 final replay outputs matched the paired gather run. The gather already differed from 11 archives (`ai-221`, `ai-222`, and `p1-{combat,economy,movement}-{ashford,first-land,pinewatch}`). All 24 final campaign-row hashes matched. The dead-Bess wagon probe at tick 3,601 moved `c42586ed2cfaa6a8` → `2b148de9f706ae55` because two dialogue entries were skipped. The living-Bess hash stayed `7b4fad4e8ea76a4f`. Expected hashes were untouched. Evidence is under `.tmp/ai585`.

Unity still needs to show portrait page entry, briefing and touch controls, closing and retry UI, save/resume after backgrounding, render legibility and device tick cost. **Exact next action.** The coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `codex/ai-585-campaign-acceptance` with the regenerated Quantum schema.
