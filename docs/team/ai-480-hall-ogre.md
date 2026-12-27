# AI-480b | Hall defense and Ogre cleave

**Status.** The coordinator decided that every race starts with a 2,000 HP hall. New halls, base repair caps, the info panel, and both simulation tables use that value. Saved halls resume with their stored HP. A hall fires at a visible fighter within three cells once per second with 7 attack power before armor. An Orc Ogre deals 20% of its hit to one adjacent enemy unit.

| 2,000 HP lab result | Previous run | Fresh seeds |
| --- | ---: | ---: |
| Median seconds for exposed hall to fall, normal / rush | 23.3 / 25.0 | 23.3 / 25.0 |
| Halls held with recall, normal / rush (40 each) | 39 / 31 | 39 / 31 |
| Rush wins (40) | 6 | 5 |
| Economy wins (80) | 37 | 37 |
| Tower wins (40) | 37 | 38 |
| Median match minutes | 2.61 | 2.61 |

Seed 48027 varied bot think phases and assault order refresh timing. The rerun covered 160 assaults and 100 Ashford matches across ten race pairs and both seats in under five minutes. All 80 exposed halls fell. Rush met the 5-of-40 floor. Raw CSVs are in `.tmp/ai480-results/`.

**Verification.** Windows .NET SDK 5.0.401 Release passed `hall_hp`, `hall_defense` and `ogre_cleave`, using a JSON shim for the legacy-save test. Both generated table checks passed and all 2,522 exported rules values matched. Oracle passed both mirrored replays and the concealed Elf replay, which first damaged the Elf at tick 24. Hall loss and Peasant death coincided at tick 320 (Victory) and 266 (Draw). The two simultaneous surrender cases also passed. First Land Easy, Normal and Hard passive ends were 11,207, 9,407 and 4,156. Refreshed all 11 Oracle snapshots.

**Parity review.** Both hall implementations check team visibility and Elf concealment before ranking eligible fighters by separation, then unit ID. Both Ogre implementations choose the lowest-ID live enemy unit within one cell on each axis of the primary target. Cleave applies even if the secondary is concealed. The Oracle now uses ID explicitly because unloading a ferry can append an older unit to the list. The fixture exercises that order.

**Pending.** Room version is `ai480-1`. Automatic approval review blocked the incoming local branch merge because the card also says "Do not merge." Unity 6000.6.5f1 fixture and Quantum replay runs remain pending, including `Ai093S2NewMatchGolden`, `StateMoveGolden` and six Quantum replay checksums.

**Next action.** Once the coordinator confirms merge authorization, merge local `ai-004-first-unity-match` into `codex/ai-480-hall-ogre` and resolve the room version to `ai480-1`.
