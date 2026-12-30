# AI-558 · Mission 7 with real ships

**Status** Implemented and verified offline in `f1a12846` on `codex/ai-558-mission-seven-ships`. Owner Codex. The base `codex/gathered` already contained `int/batch7`, AI-549 and the Gull Narrows map.

**What changed** Mission placement previously looked for land for every unit. Aldren now finds a ready Transport at the fisher landing without building a Harbor. Two Warships patrol the channel on Normal and a third covers the short approach on Hard. Easy has none. Finding Oll launches a Transport carrying Gammer Oll and two Archers. It sails into the cove, unloads with the regular ferry rules and plays Oll's existing line after she lands. Mission data uses water placement, the existing patrol order, cargo spawning and a landing order. The Mission 7 revision increased to 2, so saves made under revision 1 restart the mission.

**Measured** Windows, .NET SDK 5.0.401, production simulation and save codec with the MissionLab JSON stand-in. `mission_seven=1` passed. The fixture checks water-only patrol movement, Oll's loaded departure and landing, and the same hash after resuming both her approach and the army's crossing. It retains the deadline, optional goal and closing checks. Eight of nine scripted routes won. The Hard short-beach run lost ten units and reached the deadline. The Hard outer-beach runs won in 116.0 and 114.5 seconds.

**Hashes** All nine Mission 7 final hashes moved through the revision and roster change, the ready-ferry route and Oll's different arrival. These are measured hashes. The expected match hashes received no edits. All 108,009 skirmish trace rows matched `codex/gathered` across three maps and three difficulties.

| Difficulty | Short beach | Outer beach | Oll and beacon |
| --- | --- | --- | --- |
| Easy | `4ee48199da5ef7ba` → `0b3620baaad3cfc9` | `bd5311eef550762f` → `7bf87b4805c00748` | `0f72bf4d06bae4d6` → `36d761f66740b9f9` |
| Normal | `4abab360532811a0` → `0ad974fe13d9e032` | `d9df8e87cb3c2a0b` → `6784a891514bec15` | `67cc1a580a91c42e` → `ace2ac2d9b0a156a` |
| Hard | `d669dbc116100a41` → `76e1f636d5df6631` | `ac64c0de8cc5c2f7` → `5dbcc1e8228c8be4` | `7f83812cf5b2709f` → `cdb9dba7a7b26b9e` |

**Unity gate** Unity 6000.6.5f1 and portrait development WebGL remain pending. Verify ferry discovery and touch boarding, Warship readability and fog, Oll's approach and landing, and resume through the campaign save UI. Play the Hard short beach and outer approach to judge whether the patrols give the player time to read the danger and change course.

**Exact next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and record the `mission_seven=1` result.
