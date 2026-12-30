# AI-582 | Finishing touches on Missions 1–3

**Status.** In progress. Codex owns this card on `codex/ai-582-polish-missions-1-3`, from gathered commit `17384a3f`, which already includes Batch 7 and AI-564. The mission data and focused fixture pass are complete.

Millbrook gives the hollow the largest roster, brings rescued companions back into the dialogue and closes at the trail. Reedmarsh gives the Scout a dry flank, leaves the chief's fire in fog until scouted and gives Nera early fights for both skill points. Ashford fills the early build gaps with local voices, brings Bess back at the hall and makes the pens rush the fight. Each opening names its place and purpose. Each win holds a camera over three lines and points to the next mission.

**Evidence.** Windows .NET SDK 5.0.401 Release build and `--opening-fixtures` pass (`mission01=1 mission02=1 mission_three=1`). The live Reedmarsh fixture completes the back-bank Scout route and casts Arrow Storm, Pinning Shot and Spotter’s Flare. The runner records all three profiles at each difficulty across 30 paired policy seeds or timing variants. The paired sweep is running. Expected hashes remain untouched.

**Unity gate.** Portrait cameras, dialogue fit and timing, fog, command flow, props and sounds still need Unity 6000.6.5f1 WebGL verification by the coordinator.

**Exact next action.** Finish the paired sweep and compare the baseline and final MissionLab CSVs in `.tmp/ai-582`.
