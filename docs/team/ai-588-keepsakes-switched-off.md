# AI-588 | Keepsakes built, switched off

**Implemented.** Owner Codex. Branch `codex/ai-588-keepsakes-switched-off`, implementation `e31ebb60` from `codex/gathered` at `9a37d3b3`. AI-573 proposed the rewards in `99b48999`. The campaign already saved the optional finds, but those records could neither award persistent items nor show or apply them in later chapters.

**Changes.** `CampaignKeepsakes.Enabled` ships false. A qualifying victory can award Reeve's Buckler (+1 ordinary armour), Marsh Cloak (+30 starting and maximum HP), Fenwick's Whetstone (+3 ordinary attack damage), or Beacon Lamp (+2 cells of fog reveal). The briefing shows carried items and the victory card shows the find. Existing goal bits and legacy two-star records keep earned credit across replays. A later mission saves its active items separately for resume and applies them to the player hero, including a replacement. A save made with active bonuses requests a restart if the switch is subsequently turned off. Skirmish uses no keepsakes. Online uses a separate simulation with no changes in this card.

**Measured.** Windows .NET SDK 5.0.401 Release, MissionLab `--keepsakes <scratch-save-path>` passed with the switch false and temporarily true. It checked the four award sources, victory-only credit, replay, old records, save and resume, buy-back and the four effects. Opening campaign fixtures for 01–03 passed with the switch off. The layout calculation passed 48 portrait cases across 320×568, 360×640 and 412×915, with normal and large text at 1× and 2×. The disabled Normal chapter-start hashes and the skirmish start matched parent `9a37d3b3`.

| Changed start hash | Switch off → on | Cause |
| --- | --- | --- |
| `c1-02` | `aacaeaf46b16d599` → `c2082803e2ca3ec5` | Buckler in active state |
| `c1-03` | `4df58fc2ac6d4830` → `60acfb6800572de4` | Buckler and Cloak in state, extra HP |
| `c1-04` | `624a4ac3a75a013e` → `832b88c8926b71a6` | Buckler and Cloak in state, extra HP |
| `c1-05` | `10b42fd28a8503e0` → `e2656af96323302c` | Buckler, Cloak and Whetstone in state, extra HP |
| `c1-06` | `070fafde7d04dd33` → `9db173b3fb12de5b` | Same three items and extra HP |
| `c1-07` | `52d5a15584407059` → `23386f28c06313a5` | Same three items and extra HP |
| `c1-08` | `b71b8bd4ffc04e47` → `6e062a9e045c9669` | All four items, extra HP and wider fog reveal |

The `c1-01` and skirmish starts matched in both positions. Expected hash pins were untouched. Live Unity and online pins remain for the coordinator's gate.

**Unity pending.** In Editor 6000.6.5f1 and portrait WebGL, show the four awards on their victory cards, carried items on later briefings, resume and buy-back, and enemy bases revealed through scouting. Verify the disabled presentation and the current pins. AI-573 calls for a zero-keepsake Hard clear before enabling rewards.

**Exact next action.** The coordinator runs the Unity Editor gate on `e31ebb60` with `CampaignKeepsakes.Enabled` still false before testing the enabled build.
