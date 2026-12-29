# AI-503 · Mild soldier counters

**Built for branch review. Balance gate failed.** Owner Codex. Branch `codex/ai-503-mild-counters` from local `int/batch4`. Depends on AI-483’s recruit lines and AI-052’s 25–60% experiments. The branch carries the 15% candidate for review.

**Equal-cost fights.** The 0%, 10%, 15% and 20% sweep covered 7,200 fights across all 25 ordered race pairings including mirrors, both seats, and 5, 10 or 20 troops on the answering side. We bought opponents to the nearest whole troop using gold plus wood and compared equal-cost results within 5%. Differences under five points of surviving army value scored half. Separate runs of the branch rules covered 1,800 fights and 1,200 army-choice fights.

- At 15%, the matching mixed army scored **73.3%, 58.8% and 67.8%** at 5, 10 and 20 troops, gains of **2.2, 1.8 and 3.4 points** over 0%. Pure-group gains were 0.0, 6.1 and 8.4 points. The 10% and 20% sweeps improved the mixed-army score by at most 3.2 and 4.0 points respectively.
- Against the same opposing mixes, a tailored army scored **46.7%, 58.5% and 66.3%**. The balanced blade, guard and shooter mix scored **73.3%, 71.7% and 64.2%** in the 30, 106 and 166 cost-matched comparisons. The tailored mix did not win clearly more often.
- With roughly 25% extra to spend, the opposing army clearly won 100, 100 and 101 of 200 fights at the three sizes. The arena used open ground and identical orders. Better-led armies were untested.
- All five races can buy a soldier with a bonus against each group. In practice, no race’s pure shooters beat guards reliably at equal cost. Against close troops, Elf and Undead guards scored 38% and 4% in their 12 cost-matched pure fights each.

**Whole bot matches.** Each bonus ran 120 games, with all ten distinct race pairs, both seats and six scripted openings. Draws count half. The branch’s 120 matches reproduced the exploratory 15% scores. Changes beyond five percentage points, from the first race’s perspective, were:

- **10%** — Human–Orc +12.5, Human–Dwarf +12.5, Human–Undead +16.7, Orc–Dwarf +16.7, Orc–Elf +12.5, Orc–Undead +8.3, Dwarf–Elf −8.3 and Dwarf–Undead −8.3.
- **15%** — Human–Orc +16.7, Human–Dwarf +12.5, Human–Undead +16.7, Orc–Dwarf +16.7, Orc–Undead +8.3 and Dwarf–Undead −8.3.
- **20%** — Human–Orc −12.5, Human–Undead +16.7, Orc–Dwarf +20.8, Orc–Elf +8.3 and Orc–Undead +8.3.

**Implementation and checks.** Both simulations use the same integer table for direct soldier hits. Its fingerprint `bdc7d753` is part of room setup and parity summaries. Ogre splash, hero numbers, unit prices, hit points and base damage keep their existing values. Windows .NET SDK 5.0.401 Release verified the oracle replay, 32 recruit lines, 529 attacker/target role pairs and fingerprint rejection. Unity 6000.6.5f1, the editor fixture, Quantum parity and mobile builds await the coordinator. No live build was made.

Raw CSVs and `summarize.mjs` are in `unity/QuantumSim/Tools/CounterLab`. Commit `711e6daa` reproduces the exploratory sweep. The branch’s `run.ps1` reproduces the direct-hit checks.

**Next action.** Test the +10% guards-against-close bonus by itself on the same 120-match bot matrix.

The recruit line names the soldier’s group. “Backline” includes shooters, siege and support. The percentages below apply to direct damage after armor, rounded per hit.

| Soldier | Good against | Weak against | How much |
| --- | --- | --- | --- |
| Footman, Grunt, Ironbreaker, Bladedancer, Skeleton Warrior | Shooters, siege and support | Guards | 15% extra dealt or taken |
| Knight, Ogre, Stoneguard, Grove Warden, Abomination | Shooters, siege and support | Guards | 15% extra dealt or taken |
| Pikeman, Cleaver, Hammerguard, Thorn Guard, Ghoul | Close troops in the first two rows | Shooters | 15% extra dealt or taken |
| Archer, Spearman, Thunderer, Sylvan Archer, Bone Archer | Guards | Close troops | 15% extra dealt or taken |
| Crossbowman, Axe Thrower, Runebolt Gunner, Forest Sentinel, Grave Marksman | Guards | Close troops | 15% extra dealt or taken |
| Siege Engine (Human and Orc), Siege Cannon, Thorn Ballista, Bone Catapult | Buildings | Close troops | Takes 15% extra from close troops |
| Druid, Necromancer | Heal allies or raise soldiers, respectively | Close troops | Takes 15% extra from close troops |
