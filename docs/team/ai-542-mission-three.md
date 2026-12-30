# AI-542: campaign mission 3, "Smoke at Ashford"

Branch `c/ai-542-mission-three` (with AI-537 data format and AI-529). Data: `Simulation/Mission03.cs`. Scripted player and checks: `Editor/FirstMatchFixtureVerifier.Mission03.cs`. 2026-12-30.

## Measured (dotnet, scripted player, 9 timing variants per row)

| Player | Difficulty | Won | Farm | First soldier | March | Time | Hero falls (max) | Soldiers lost | Gold/wood/stone left |
|---|---|---|---|---|---|---|---|---|---|
| new | Easy | 9/9 | 0:50 | 1:52 | 4:04 | 9:44 | 0 | 6 | 835/4185/1685 |
| new | Normal | 9/9 | 0:50 | 1:52 | 4:04 | 9:53 | 0 | 14 | 685/4235/1710 |
| new | Hard | 7/9 | 0:50 | 1:52 | 4:04 | 10:08 | 2 | 42 | 625/4500/1800 |
| average | Easy | 9/9 | 0:24 | 0:52 | 3:01 | 6:15 | 0 | 4 | 245/2740/1090 |
| average | Normal | 9/9 | 0:24 | 0:52 | 3:01 | 6:25 | 0 | 15 | 370/2860/1135 |
| average | Hard | 3/9 | 0:24 | 0:52 | 3:01 | 7:36 | 2 | 52 | 570/3500/1380 |
| good | Easy | 9/9 | 0:13 | 0:35 | 2:30 | 4:19 | 0 | 2 | 45/1700/720 |
| good | Normal | 9/9 | 0:13 | 0:35 | 2:30 | 4:26 | 0 | 10 | 25/1750/745 |
| good | Hard | 9/9 | 0:13 | 0:35 | 2:30 | 4:41 | 1 | 39 | 35/1920/815 |

First raid: fought at 3:00 to 3:45 (Hard) and 4:00 to 4:45. Straight at the yard at once: wins on Easy (2:26), Normal (6:00), loses on Hard. Hero killed three extra times: wins on all three (6:42, 7:03, 8:52). Idle player: defeat.

## Changes from the AI-520a text (texts word for word)

- Counts Easy/Normal/Hard: cart 3/6/10; toll Grunt 2/4/7, Spearman 1/2/4; gate Grunt 4/10/18, Spearman 2/5/9; pens 6/14/24; guard Grunt 6/14/20, Cleaver 1/5/12.
- Raids 2/4/6 Grunts, growing by one to +3, every 2 minutes to 120:00 (more growth after 18:00). Hard has one extra at 3:00.
- Barracks opens with the first Farm. Pikeman training opens when the first raid is beaten (latest 6:00).
- Cart and toll rewards wait for the hero to reach the place, so his line comes before the reward.
- The closing talk and Win are in one trigger (no 30 s delay).
- Aldren starts at level 2, limit 3. Oda has double health. Cart and toll show a chest.
- Cells: unchanged; all fit `ashford-original`.

## Verification

Unity `quick.sh` once: `ONE_TEST_OK mission_three=1 mission_core=1 mission_enemy=1 campaign_save=1 mission_rules=1 mission_hud=1`, exit 0. No full fixture run, no pin comparison, no Web build, nothing seen on screen.

## Weak

- A good player needs under 5 minutes, below the 8 to 10 aimed at.
- Wood and stone pile up: nothing to spend them on.
- Hard camps reach 32 units; crowding on a phone is unchecked.
- "new" winning Hard more often than "average" is an effect of the script (it waits and masses).
- The build-only player was not measured to the end.

## Checkpoint

Status: done, not played by a person. Next action (Codex): merge `c/ai-526-mission-one` with this branch, keeping `FirstMatchMissions.All` in the order Mission01, 02, 03, then run the full fixture and compare pins.
