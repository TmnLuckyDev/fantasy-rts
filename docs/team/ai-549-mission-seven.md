# AI-549 · The Iron Ships

**Status** Mission data and focused fixture complete in `5aa18ac4`. Integration blocked. Owner Codex. Branch `codex/ai-549-mission-seven` starts from AI-526 at `7d0c7c93` and depends on AI-544 Gull Narrows at `a3c978e2`. Automatic review rejected the requested merge because the card also says “do not merge.” The branch needs the map before Unity can start the mission. The .NET lab read the map from the dependency branch as test input (`a9cbe069`).

Aldren leads the crossing from a staffed shore camp. Players build a Harbor and train a Transport, then choose the guarded short beach or the open outer beach. Gammer Oll and two Archers join from the home-side cove. Exploring Beacon Island reveals the optional goal and lighting the beacon exposes the far shore as explored. Guards hold their posts and the enemy trains nothing. The three ore sheds share a victory condition. The only clock is 15/12/10 minutes on Easy/Normal/Hard. The last shed stops the clock and starts 21 seconds of approved closing lines, then the mission records its win. A last shed lost on the deadline tick is too late.

**Measured** Windows, .NET SDK 5.0.401, offline simulation and production save codec with a .NET JSON stand-in. One deterministic run per cell. New used the short beach and checked orders every five seconds. Average gathered, added a Siege Engine, and took the outer beach with three-second decisions. Good also found Oll, lit the beacon, used hero abilities when in range, and checked every two seconds. Time is to the result and includes the 21-second ending. Hero is Aldren's remaining health at the result. Losses include all player units.

| Difficulty | Player | Won | Time (s) | Hero | Losses |
| --- | --- | --- | ---: | ---: | ---: |
| Easy | New | Yes | 123.7 | 100% | 0 |
| Easy | Average | Yes | 118.5 | 100% | 1 |
| Easy | Good | Yes | 151.1 | 100% | 0 |
| Normal | New | Yes | 134.8 | 100% | 5 |
| Normal | Average | Yes | 124.9 | 100% | 2 |
| Normal | Good | Yes | 145.1 | 100% | 2 |
| Hard | New | Yes | 137.8 | Fallen | 12 |
| Hard | Average | Yes | 141.7 | 99% | 5 |
| Hard | Good | Yes | 142.5 | 100% | 1 |

`mission_seven=1` passed with a clean compile. Coverage includes 96 combinations of shed order and optional visit timing, inactivity, deadline ties, a win earned one tick before timeout, save/resume with passengers mid-crossing, and save/resume during the ending. Easy gave the new player a no-loss crossing. Normal cost the average player two units. Hard was survivable after a costly landing, and the good player's scouting kept losses low. The scripted clears took 98–130 seconds before dialogue, so the 12-minute human pacing target and the pressure of the clock still need a human playtest.

**Core and Unity gates** Mission placement searches land for every kind, so the ready fisher's Transport, the enemy Warships, and Oll's rowing entrance are absent. Oll joins on land and the beacon uses the existing bell prop key. The permanent Beacon Lamp reward needs campaign item support. The current mission HUD supports in-play lines and keeps the battle running through the ending. Unity 6000.6.5f1 import, camera and beacon presentation, difficulty selection through the campaign screen, and mobile play remain unverified. No build target was run.

**Exact next action** Confirm that merging `codex/ai-544-gull-narrows` into `codex/ai-549-mission-seven` is the intended exception to the assignment's no-merge rule.
