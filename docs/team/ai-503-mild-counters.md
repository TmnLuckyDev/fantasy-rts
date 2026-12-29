# AI-503 · Mild soldier counters

**Built for branch review. Balance gate failed.** Owner Codex. Based on local `int/batch4`. Depends on AI-483’s soldier lines and uses AI-052’s 25–60% experiments as prior evidence. The 15% table is a review candidate.

**Arena sweep.** Windows .NET SDK 5.0.401 Release, 7,200 fights across 0%, 10%, 15% and 20%. All 25 ordered race pairings including mirrors, both seats, with 5, 10 or 20 troops on the answering side. The opposing army bought to the nearest whole troop using gold plus wood. Equal-cost comparisons below use budgets within 5%. A difference of less than five points in remaining army value scores half for each side.

- At 15%, the matching mixed army scored 73.3%, 58.8% and 67.8% for 5, 10 and 20 troops. That is +2.2, +1.8 and +3.4 points over the same fights at 0%. Pure-group gains were 0.0, +6.1 and +8.4 points. At 10% the mixed gains were +1.1, +1.1 and +3.2 points, and at 20% they were +2.2, +2.9 and +4.0 points.
- With roughly 25% more to spend, the opposing army still won 100, 100 and 101 of 200 fights at 15%, for 5, 10 and 20 troops respectively. The sweep used open ground and identical orders, and did not test a micro advantage.
- Every race can buy an answer to all four groups. In 302 cost-matched comparisons using the branch implementation, a tailored mix scored 46.7%, 58.5% and 66.3% at 5, 10 and 20 troops. A balanced blade, guard and shooter mix scored 73.3%, 71.7% and 64.2% against the same opponents. The tailored mix did not win clearly more often.

**Whole matches.** The 0% control ran all ten race pairs, both seats and six scripted openings per pair, with draws counting half. The early 10% results already exceed the five-point limit. Human–Orc rose 12.5 points and Human–Undead rose 16.7 points for Human. The match sweep is still running.

**Evidence.** Raw exploratory CSVs and the analysis script are under `unity/QuantumSim/Tools/CounterLab`. The exploratory sweep scales ordinary hits at the legacy hit calculation. The implementation uses the same group matchups and scales direct hits without carrying the bonus into Ogre splash. Both simulations read one integer table. Its fingerprint is in PvP room setup and parity summaries. .NET verified 32 soldier lines, 529 attacker/target role pairs, the room fingerprint check and the 200-tick oracle replay. Unity 6000.6.5f1, the mobile build, the editor fixture and Quantum parity await the coordinator. No live build was made.

**Next action.** Record the complete 15% bot results against the 0% control and flag every race pair that moves more than five points.

| Soldier | Good against | Weak against | How much |
| --- | --- | --- | --- |
| Footman, Grunt, Ironbreaker, Bladedancer, Skeleton Warrior | Shooters, siege and support | Guards | Deals and takes 15% extra in those matchups |
| Knight, Ogre, Stoneguard, Grove Warden, Abomination | Shooters, siege and support | Guards | Deals and takes 15% extra in those matchups |
| Pikeman, Cleaver, Hammerguard, Thorn Guard, Ghoul | Close troops in the first two rows | Shooters | Deals and takes 15% extra in those matchups |
| Archer, Spearman, Thunderer, Sylvan Archer, Bone Archer | Guards | Close troops | Deals and takes 15% extra in those matchups |
| Crossbowman, Axe Thrower, Runebolt Gunner, Forest Sentinel, Grave Marksman | Guards | Close troops | Deals and takes 15% extra in those matchups |
| Siege Engine (Human and Orc), Siege Cannon, Thorn Ballista, Bone Catapult | Buildings, as before | Close troops | Takes 15% extra from close troops |
| Druid, Necromancer | Heal allies or raise soldiers, respectively | Close troops | Takes 15% extra from close troops |
