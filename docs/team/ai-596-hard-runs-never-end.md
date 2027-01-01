# AI-596 · Hard runs in Missions 5 and 8

**Offline complete.** MissionLab's Hard new player now pauses infantry purchases after Aldren has been absent for 90 seconds while workers gather gold for his return. No mission fault reproduced. The change is confined to MissionLab, so no mission fixture, balance change or Unity asset change was needed.

Replayed the AI-585 profile, seeds, retry cadence and carried campaign record on `bd64382b`, stopping each route at its target chapter. The original cases were as follows.

| Mission and seed | Current base | Diagnosis |
| --- | --- | --- |
| 5, seed 4 | Victory at 10,053 | Historical timeout did not recur. Aldren reached the chest and the arrest resolved. |
| 8, seed 1 | Victory at 12,983 | Historical timeout did not recur. The army reached and destroyed the Town Hall. |
| 8, seed 5 | First two attempts timed out at 30,000 | Script fault. On its first attempt the player lost 226 observed allies and never queued Aldren after his fall. It kept spending the incoming gold on infantry. With gold reserved, the first attempt won at 10,181. |

Eight additional mission/seed cases covered Mission 5 seeds 6–10 and Mission 8 seeds 6–8. Mission 5 seed 6 fell into the same spending loop. Its troops eventually destroyed the Great Hall at tick 27,029, but Aldren was still en route to the chest at the cap. After the fix, all 11 cases ended on their first attempt. Ten won. Mission 8 seed 8 lost at 12,969 and won the retry at 9,657.

Every changed measured terminal hash below follows from earlier hero recruitment and the resulting orders and combat.

| Mission / seed / attempt | Before → after |
| --- | --- |
| 5 / 6 / 1 | `423ff14563fd742f` → `a6737456d52c04c1` |
| 8 / 1 / 1 | `0301db6ee4fe4a26` → `f8fdba712a19328b` |
| 8 / 5 / 1 | `5954ffa818e9357d` → `acceace9f72e2b38` |
| 8 / 6 / 1 | `728d7799b41663ce` → `6ff70c3f21471033` |
| 8 / 7 / 1 | `7d28c0c5937d67bd` → `ecbacae130eb2238` |
| 8 / 8 / 1 | `dff70a8bddfaf54e` → `71a6d2432f929ac9` |
| 8 / 8 / 2 | `dcb86de0fb7b16e5` → `bd93f9bd1b0e2783` |

Six retry outputs disappeared because the first attempt won. Mission 5 seed 6 had `70d7f3a38e31492b`, Mission 8 seed 5 had `728d7799b41663ce` and `17cc02a0f8ffd1a3`, Mission 8 seed 6 had `17cc02a0f8ffd1a3`, and Mission 8 seed 7 had `711f41b05ae1812a` and `aa261ba7676e84b0`.

Windows .NET SDK 5.0.401 Release built cleanly. All 3,609 sampled skirmish hashes matched across three maps and difficulties through tick 400. The source literal check against `bd64382b` passed, and the 40 `FirstMatchRuntime` declarations had zero duplicate named member signatures. Replay Mission 8 seed 5 with `dotnet run --project unity/Tools/MissionLab -c Release -- --hard-run 8 5 5`.

**Next action.** The coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in the Windows Unity 6000.6.5f1 Editor to verify the existing Mission 5 chest and Mission 8 closing triggers.
