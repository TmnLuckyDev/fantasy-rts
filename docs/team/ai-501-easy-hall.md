# AI-501 Ãƒâ€šÃ‚Â· Easy hall pressure

Implemented. Dotnet checks passed. Passive-loss exceptions and Unity handoff remain below. Owner is the AI-501 coder. User approval 2026-12-29. Base `53ad4210` on local `int/batch4`. Implementation and fixture `c658b232` on `codex/ai-501-easy-hall`. The playtest logged an Easy defeat at 4:36 and a win at 6:18. [Overall review](review-20261229-overall.md)

**Decision.** Use 8,400 ticks (7:00 at 20 Hz) for both Easy styles. The waves fight along their approach. Until the cutoff, raiders within four cells of the hall turn home and return without stopping to shoot. The existing scheduler still sets the departure times and sizes. The change adds no attack notice.

**Before and after.** .NET SDK 5.0.401 OpeningsLab on Windows, Ashford Crossing Classic, Human player, both seats with their first starting hero, Balanced Easy. Passive issues zero orders. Beginner is `FirstMatchEasyBot.Skill.New`, offset 0, with one Barracks and at most one new soldier per 20 seconds. The hit column records the first loss of hall HP. A dash means no hit or fall by the cutoff (45:00 passive, 10:00 beginner).

| Computer | Player | Wave departure time ÃƒÆ’Ã¢â‚¬â€ size, before and after | Hall hit / falls before | Hall hit / falls after |
|---|---|---|---|---|
| Human | Passive | 1:46, then every 1:40 ÃƒÆ’Ã¢â‚¬â€ 5 until defeat | 15:39 / 16:07 | 15:39 / 16:07 |
| Orc | Passive | 1:46, 3:26, 5:06, 6:46 ÃƒÆ’Ã¢â‚¬â€ 5 | 7:30 / 7:54 | 7:30 / 7:54 |
| Dwarf | Passive | 1:46, 3:26, 5:06, 6:46 ÃƒÆ’Ã¢â‚¬â€ 5 | 7:26 / 7:52 | 7:26 / 7:52 |
| Elf | Passive | 1:50 and 3:30 ÃƒÆ’Ã¢â‚¬â€ 5, 5:10 and 6:50 ÃƒÆ’Ã¢â‚¬â€ 4, then 8:50 and 10:50 ÃƒÆ’Ã¢â‚¬â€ 5 and every 4:40 thereafter | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â |
| Undead | Passive | Groups of 5, 7, 7 and 2 waves starting at 1:46, 13:06, 27:46 and 42:26. Waves are 1:40 apart in each group and have 5 raiders each. | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â |
| Human, Orc, Dwarf, Undead | Beginner | 1:46, 3:26, 5:06, 6:46, 8:26 ÃƒÆ’Ã¢â‚¬â€ 5 | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â in all four | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â in all four |
| Elf | Beginner | 1:50, 3:30, 6:34, 9:04 ÃƒÆ’Ã¢â‚¬â€ 5 | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â | ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â / ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â |

Wave members struck frontline fighters and, where reachable, ranged fighters and the hero. Dwarf and Elf waves in the beginner runs struck melee fighters and the hero. Only passive Human, Orc and Dwarf waves hit the hall in this matrix. The beginner trained 19ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“20 soldiers by 10:00 across the five races. With no starting heroes the passive first hits moved from 4:02ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“7:20 to 7:20ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“7:29. Human fell at 7:55, Orc at 7:58, Dwarf at 7:57 and Elf at 9:27. Undead hit the hall at 7:22 and had not destroyed it at 45:00. With both second heroes, the passive Human and Orc first hits moved from 5:45ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“5:46 to 7:28ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“7:29. Passive Dwarf with second heroes fell at 6:08 before and held at 45:00 after. The passive-loss goal remains unmet in the cases that held through the lab cutoff.

**Checks.** The engine-free verifier returned `easy_hall_grace=1 easy_curve=1 easy_army_cap=1`. All 1,349 scheduled MatchHash samples matched byte for byte across 75 before/after matches. The set covered 25 Normal and 25 Hard matches across the five styles, 15 First Land, five practice and five Easy Defensive. Samples were taken every 500 ticks through match end or tick 12,000. Initial and terminal hashes also matched. The lab rows and comparison script are in `.tmp/ai501-lab/`. Unity 6000.6.5f1 Editor and WebGL gates are pending with the coordinator.

**Next action.** Coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and checks for `easy_hall_grace=1`.
