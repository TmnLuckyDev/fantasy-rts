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

## AI-554 tuning checkpoint

In progress. Owner: Codex. Base: local `codex/gathered` at `72debab6`. The current campaign page already passes the selected difficulty through `FirstMatchFlow.StartMission`; its fixture checks Hard on both Mission 1 and Mission 2.

MissionLab on Windows, .NET SDK 5.0.401, Release. Seeds 1?100 per player and difficulty. Times are mean victory seconds, excluding dialogue stops. Gap is the longest interval between damage events over all runs, including defeats.

| Player | Difficulty | Before wins / 100 | Before time (s) | Before max gap (s) |
|---|---|---:|---:|---:|
| Road | Easy | 100 | 96.7 | 16.75 |
| Road | Normal | 99 | 109.8 | 18.40 |
| Road | Hard | 91 | 113.9 | 18.45 |
| Finds | Easy | 100 | 125.8 | 26.05 |
| Finds | Normal | 100 | 139.6 | 25.55 |
| Finds | Hard | 99 | 145.6 | 27.65 |
| Careless | Easy | 100 | 128.2 | 22.10 |
| Careless | Normal | 70 | 137.1 | 24.10 |
| Careless | Hard | 48 | 142.7 | 24.10 |

Exact next action: tune Mission01 encounter timing, then run the same 100-seed command on the candidate and record the results here.
