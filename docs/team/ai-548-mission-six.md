# AI-548 Under the Hill

**Status.** Offline mission and fixture complete at `706f621c` on `codex/ai-548-mission-six`, based on `codex/gathered` at `f812f669`. Owner Codex. Uses the approved campaign story, the existing Hale's Delve map and the AI-522, AI-527/528 and AI-529 mission rules.

Nera leads the descent past Corven's Human guards. Aldren is a named, unarmed worker with extra health and a portrait. Losing him or Nera ends the mission. Hob and the strongroom have separate rescue and discovery triggers. Opening Gorak's cages by approaching their door with Nera after clearing the guards adds Captain Venn's company to the escape. Eight villagers, including Tam, are freed at the rock face. The 5th, 3rd or 2nd villager casualty ends Easy, Normal or Hard respectively. The win requires reaching the exit with Nera, Aldren and at least one of the seven other villagers, clearing the tunnel watch and, if released, clearing the captain's company. The data engine can test for one tagged unit reaching an area. Other living villagers can still be outside the exit when victory fires.

## Measured in .NET

Windows, .NET SDK 5.0.401, offline simulation. Seven command-cadence variants per row. New bunches the convoy and skips finds, average clears the strongroom and covers the convoy, and good takes the cage fight and uses focused commands and more of Nera's kit. Times and end-state averages include victories and defeats. Soldier losses include Nera, the Scout, and any recruited fighters. Villager losses include Tam. No runs stalled.

| Player | Difficulty | Won | Time (s) | Nera HP | Soldiers lost | Villagers lost |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| New | Easy | 7/7 | 77.5 | 100.0% | 1.00 | 1.00 |
| New | Normal | 5/7 | 75.5 | 100.0% | 1.00 | 1.71 |
| New | Hard | 4/7 | 74.5 | 92.4% | 1.43 | 1.43 |
| Average | Easy | 7/7 | 127.2 | 99.9% | 1.00 | 0.00 |
| Average | Normal | 7/7 | 127.5 | 100.0% | 1.00 | 0.00 |
| Average | Hard | 7/7 | 135.8 | 93.0% | 2.29 | 0.00 |
| Good | Easy | 7/7 | 157.3 | 100.0% | 1.14 | 0.00 |
| Good | Normal | 7/7 | 161.4 | 99.1% | 2.29 | 0.00 |
| Good | Hard | 6/7 | 154.2 | 98.1% | 3.43 | 0.57 |

Reproduce with `dotnet run --project unity/Tools/MissionLab -c Release -- --mission-six 7`. The table's 7–9 minute target is for a person. The scripted runs took about 1¼–2¾ minutes and used known waypoints and no reading time. Human pacing is still open.

**Checks.** Release build had zero warnings and errors. `--mission-six-fixture` returned `MISSION_OK mission06=1`. It covers 120 orders of the five rescue and discovery events per difficulty, both escort arrival orders, the skip and open routes, casualty limits including Tam, lethal precedence and matching final hashes after a save during a pursuit. Changes are in `Mission06.cs`, the mission registry, the timed verifier partial and registry, and MissionLab. The two new Unity metas have unique 32-digit hexadecimal GUIDs.

**Exact next action.** The coordinator runs `VerifyMission06` in the Unity 6000.6.5f1 Editor with Android as the target platform.
