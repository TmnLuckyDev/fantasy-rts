# AI-559 ? Ring the Bells ending and defeat

**Status** ? Implementation and offline verification complete in `faddee35` on `codex/ai-559-mission-eight-ending`. Owner ? Codex. Dependency ? AI-550 from `int/batch7` at `d8a8271f`.

Mission 8 could stay active after the player lost the army and the means to replace it, because both halls still stood. The four closing lines used the ordinary dialogue HUD, and the persisted bell state had no sound or camera cue.

Corven's hall falling now queues one Talk with the four approved lines. It frames the bell tower site, including when the optional tower goal failed. After Tam asks to ring the bell, the prop changes to its lit appearance and the existing `Built` chime plays once as Gorak speaks. The camera holds through the result, and a save taken at the closing tick resumes the Talk from Oda. Mission 8 revision 2 restarts older saves for this mission.

The exhaustion check applies only in Mission 8. It preserves surviving workers or combat units and affordable recruits, including recruitment made possible by refunds or dismissing Scouts for population. A shot already heading for the fort can finish. If recovery is exhausted while both halls stand, the mission ends in Defeat. The fort falling takes priority over exhaustion, and a simultaneous hall loss still takes priority over Victory. AI-560 was unavailable in the local refs and team docs, so the gate uses these Mission 8 recovery conditions.

**Measured** ? Windows, .NET SDK 5.0.401, offline simulation at 20 ticks per second. Build passed with zero warnings and errors. `mission_eight=1` covered 120 trigger orders, exhaustion and recovery, hall precedence, the saved closing Talk, and equal hashes after reloading. All nine scripted player/difficulty pairings won, ranging from 12:33.5 to 16:21.7 of simulation time. Average Normal Victory moved from tick 16,339 to 15,740 because the Talk holds the simulation and Victory follows one tick later.

| Observed Mission 8 hash | Batch 7 | AI-559 |
| --- | --- | --- |
| Easy opening | `f49e1a5870dc388b` | `10393b4c8670457a` |
| Normal opening | `dc2a9a4f514e9c4d` | `fbeb29099f62855c` |
| Hard opening | `80c32d132aca1ea4` | `285f9c70e3fdce29` |
| Average Normal Victory | `639d3b31975b4f73` | `9465e1ce3ff8cff5` |

The opening hashes move because the mission revision and trigger array changed. The Victory hash also reflects the new Talk queue, reveal and result tick. Expected hashes remain untouched.

**Unity gate** ? In Unity 6000.6.5f1, verify the portrait framing, the visible dark-to-lit change, one audible chime at the cue, and the result after Aldren or Skip. Check the closing reload, the shot with the optional tower destroyed, and the exhausted Defeat screen. Human pacing remains unverified.

**Next action** ? In Unity 6000.6.5f1, run the Mission 8 acceptance gate and record `mission_eight=1` plus the portrait finale and exhausted Defeat observations.
