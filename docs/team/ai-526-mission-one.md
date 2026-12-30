# AI-526, first half: mission 1 "The Silent Bell" (2026-12-29)

Branch `c/ai-526-mission-one`. The mission is data in `Simulation/Mission01.cs` and listed in `FirstMatchMissions.All`. It has not been played on screen.

Merged in: AI-521 (b5c4c332), AI-527/528 (58c63d67), AI-537 data format (e3ef3f2b), AI-529 guards (d2c05db1). All enemy groups are `Hold`, so they are AI-529 guards.

Second half (2026-12-30): the map is 80x48 and winding; stone, village (second group comes when the first is hit), bell, pen (now a main goal), valley drovers and lookout, ford with loot raiders, rearguard, outer fires, leader Rukk Sackback (Cleaver, +100 % health). Healing well off the road. Level 2 at the ford (about 57-61 s). New core: `MissionWhen.Hit`, `MissionDo.Heal`, `LevelUp`, `MissionTrigger.Unless`, `MissionDef.easyHealth`. Freeing the pen also heals the village, brings two Footmen and draws a returning patrol. Picture: `.tmp/ai-526-shots/c1-millbrook.png` in the main checkout.

## Measured (dotnet, 100 seeds, play time without talk)

| Player | Level | Won | Time s | Hero health | Men lost (of 4) | Longest pause s | Mean pause s |
|---|---|---|---|---|---|---|---|
| road (no buttons) | Easy / Normal / Hard | 100 / 99 / 91 | 96 / 109 / 113 | 86 / 60 / 43 | 1 / 3 / 3 | 10 | 6-7 |
| skilled (War Cry, charge, pulls back) | Easy / Normal / Hard | 100 / 100 / 99 | 96 / 106 / 112 | 86 / 70 / 53 | 1 / 3 / 3 | 10 | 7 |

The finds and careless players were last measured on an earlier version (finds about 115-134 s, careless Normal and Hard almost always lost).

## Not done

- Mission 1 in `docs/team/ai-520a-human-campaign.md` and `.da.md` still describes the short version (merge `c/ai-534-campaign-style` first).
- Road time is 96-113 s against 110-140; finds are far from 170-200.
- AI-524 must pass `difficulty:` to `FirstMatchCampaign.Start`.
- Nothing seen on screen; other mission fixtures, full fixture, pins, parity and Web build not run.

## Exact next action

Codex: update Mission 1 in both design documents from `Simulation/Mission01.cs`, then measure the finds and careless rows again with the lab in `.tmp/m526lab` (`run.sh 100 finds careless`).

## AI-554 tuning report

**Status.** Offline tuning and story sync checked in. Win-rate gates met. The pace targets and the 12-second gap cap still have exceptions below. Codex owns AI-554. The base is local `codex/gathered` at `72debab6`.

Reproduce with `dotnet run --project unity/Tools/MissionLab -c Release -- --mission-one 100`. Windows, .NET SDK 5.0.401. Seeds 1 through 100 per player and difficulty. Road uses no abilities, finds takes the cart, mill and spring detours with abilities, and careless sends Aldren ahead with delayed support. Times are mean victory seconds of simulation, excluding dialogue stops. Gaps are measured between damage events over all runs, including defeats.

| Player | Difficulty | Wins / 100, before / after | Mean victory time (s), before / after | Max gap (s), before / after | Runs over 12 s, before / after |
|---|---|---:|---:|---:|---:|
| Road | Easy | 100 / 100 | 96.7 / 108.3 | 16.75 / 10.80 | 31 / 0 |
| Road | Normal | 99 / 100 | 109.8 / 130.2 | 18.40 / 9.55 | 37 / 0 |
| Road | Hard | 91 / 90 | 113.9 / 141.3 | 18.45 / 9.60 | 38 / 0 |
| Finds | Easy | 100 / 100 | 125.8 / 146.5 | 26.05 / 20.25 | 97 / 11 |
| Finds | Normal | 100 / 100 | 139.6 / 171.9 | 25.55 / 17.95 | 100 / 1 |
| Finds | Hard | 99 / 98 | 145.6 / 180.6 | 27.65 / 12.70 | 96 / 2 |
| Careless | Easy | 100 / 100 | 128.2 / 144.8 | 22.10 / 23.60 | 79 / 23 |
| Careless | Normal | 70 / 99 | 137.1 / 152.4 | 24.10 / 15.30 | 70 / 14 |
| Careless | Hard | 48 / 99 | 142.7 / 155.6 | 24.10 / 15.30 | 71 / 16 |

The road stays below 12 seconds between damage events in all 300 runs. Easy road averages 108.3 s and Hard road averages 141.3 s against 110 to 140 s. Easy finds averages 146.5 s against 170 to 200 s. Some finds and careless runs still exceed 12 seconds without damage. In the Easy finds trace the longest gaps occurred after the returning patrol, on the way from Millbrook into the valley.

**Mission data.** The 80 by 48 map, unit counts and difficulty roster are preserved. The pen rescue heals the group and the returning patrol arrives after seven seconds. The nearby drover and rearguard posts break up the road between fights. Looters enter when Aldren steps onto the crossing, and the spring has a guard moved from the approach to Rukk's hollow. Clearing the cart, mill and spring provides local healing. Rukk's bonus health changes from 100% to 205%, his Hard-only Spearman gains 220%, and the mission's Easy health bonus changes from 30% to 42%. Other local health bonuses are in `Mission01.cs`.

**Checks.** `MissionLab --mission-one-fixture` passed (`MISSION_OK mission01=1`), including periodic save/reload during the Hard run and the out-of-order endings. No fixture expectations or pins were edited. The mission data revision is now 3 and the trigger list grew from 26 to 30. The campaign's existing save check asks players with revision 2 Mission 1 saves to restart that mission. The campaign page already forwards the chosen difficulty from `FirstMatchFlow.LaunchMission` through `FirstMatchCampaign.Start` to `NewMission`. The English and Danish story sections are UTF-8 and the English section matches all 24 runtime lines.

**Unity gate pending.** Project editor 6000.6.5f1. Editor, target builds and on-device pacing were left for the coordinator.

**Exact next action.** The coordinator runs the Unity Editor fixture verifier on this branch and checks `mission01=1` and `campaign_page=1`.
