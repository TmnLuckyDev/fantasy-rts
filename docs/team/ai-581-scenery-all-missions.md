# AI-581 | Scenery on every campaign map

**Status** Implementation committed at `50c9e920` on `codex/ai-581-scenery-all-missions`. Owner Codex. Uses AI-541's existing art and the approved campaign layouts. The branch started from `codex/gathered` at `227aa399`, which already contained batch 7.

**What changed** Millbrook had the AI-541 scenery, while later maps had only their existing terrain art and scripted finds. The new scenery follows the active mission and its battlefield. Shared skirmish maps never load it. The renderer waits until the cells under the sprite have been explored and uses remembered fog tint when the prop leaves sight. The sprites have no colliders, blocking records or command targets. Playable buildings, wall pieces and scripted finds retain their own behavior.

| Mission | Pieces | Placement |
| --- | ---: | --- |
| 2 | 13 | Fish racks and reeds, the sunken road camp and the eastern fire |
| 3 | 9 | Bess's roadside stores, the toll shed and the raiders' gate camp |
| 4 | 6 | Tents and a watch fire at the crossing, with the wagon on the south bank |
| 5 | 7 | Empty tents in the bed camp and one pot by the fire |
| 6 | 9 | Panels in the prison cells and around the lower cages |
| 7 | 9 | The ferry shed and ore stores beside the three target buildings |
| 8 | 11 | Supplies at Oda's bell, the shrine camp and Corven's toll-fort approach |

**Measured** The Node placement check resolved all 64 atlas pictures and checked 127 distinct placement cells. All were in bounds, on walkable terrain and outside existing map blocks. Map assets, simulation sources and QuantumSim inputs match the branch base byte for byte. Expected match hashes that move for AI-581 are **none**. Hash pins received no edits, and the pinned fixture suite still awaits Unity. The guarded .NET 5 MissionLab passed 12/12 scripted victories per difficulty for missions 1–3, then exited 1 because its runner has no scripted player for mission 5.

**Unity gate** In Unity 6000.6.5f1, the new `mission_scenery=1` fixture must pass. In a portrait development WebGL build, verify the groups read at gameplay zoom, fog hides each prop until scouted, taps and building placement work over scenery, and a return to the same map in skirmish clears the campaign scenery. Mission 4's definition is now in gathered via AI-546. Mission 6 has an approved map and staged placements, and still needs its playable mission definition to verify the cages in campaign.

**Exact next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on the integrated branch and record the `mission_scenery=1` result.
