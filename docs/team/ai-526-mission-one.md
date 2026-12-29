# AI-526, first half: mission 1 "The Silent Bell" (2026-12-29)

Branch `c/ai-526-mission-one`. The mission is data in `Simulation/Mission01.cs` and listed in `FirstMatchMissions.All`. It has not been played on screen.

Merged in: AI-521 (b5c4c332), AI-527/528 (58c63d67), AI-537 data format (e3ef3f2b), AI-529 guards (d2c05db1). All enemy groups are `Hold`, so they are AI-529 guards.

## Measured (dotnet, 100 seeds each, final data)

Times are play time: talk scenes stop the match and are not counted. Hero health is at the end, in percent. Men lost is out of the four Footmen.

| Player | Level | Won | Time s, median (range) | Hero health | Men lost | Stars |
|---|---|---|---|---|---|---|
| road | Easy | 100 | 26 (24-31) | 90 (79-100) | 0 (0-2) | 1 |
| road | Normal | 100 | 30 (26-37) | 77 (60-97) | 1 (0-4) | 1 |
| road | Hard | 100 | 36 (29-40) | 65 (38-88) | 3 (0-4) | 1 |
| new player (no buttons) | Easy / Normal / Hard | 100 / 100 / 100 | 27 / 31 / 37 | 90 / 72 / 58 | 0 / 1 / 3 | 1 |
| careless (hero ahead alone) | Easy / Normal / Hard | 100 / 99 / 55 | 34 / 40 / 44 | 61 / 18 / 8 | 0 | 1 |
| all three finds | Easy / Normal / Hard | 100 / 100 / 100 | 63 / 69 / 74 | 100 / 88 / 81 | 0 / 2 / 3 | 3 |

First fight: 7 s of play time, about 20 s with the four opening lines read.

## Data against the design

- All cells of the design fit the final map: every unit stands on its wanted cell. No corrections.
- Shrine group is Grunt 1/2/2 (design 1/2/3). With the third Grunt the careless player lost 73 of 100 on Hard.
- Easy: the player's units have 30 % extra health (`MissionDef.easyHealth`, new).
- Win is in the closing talk's trigger (no 40 s delay).
- Lines that would be stale are left unsaid (`MissionTrigger.Unless`, new): a dead Hob, a taken cart, a joined Wat, an emptied pen, a cleared camp or stone.
- Props: chest at the cart, cage at the pen. The bell tower is the map's own.

## Behaviour to know

- Killing the camp wins even if the bell was never reached. The bell goal then counts as done.
- Freed villagers and the two men who join may die without loss. Only Aldren (and Nera, who arrives at the end) can lose it.

## Checks

Fixture `VerifyMission01`, key `mission01=1`, registered after `VerifyMissionRules`: the scripted win on three levels (with Shoulder Charge learned), all finds for three stars, six trigger orders with a save before every step, a real game saved every 3 s, a march past everything, hero alone, hero fallen, joining on a taken cell.

## For the second half

- The difficulty must be given to `FirstMatchCampaign.Start(..., difficulty:)` or `NewMission(..., difficulty:)`. Setting `seats.difficulty` afterwards (AI-524 page today) leaves the Normal enemies and no Easy health.
- Merge choice made here: `NewMission(id, heroXp, learned, picks, difficulty)`.

## Weak

- **The 4 to 5 minute target is not met and cannot be with these five groups on a 56x36 map.** A person will probably need 1.5 to 2.5 minutes (estimate). It needs more content, which is a design decision.
- Hard does not beat a player who keeps the party together: it costs men and health, never the mission.
- The scripted player is a model, not a person. Talk, portraits, props and guards have not been seen in this mission on screen.
- Not run: the other mission fixtures in Unity after the merges, the full fixture, pins, world parity, Web build.

## Exact next action

Join AI-524 and the AI-537 screen, pass the difficulty at mission start, build for Web and play mission 1 from the menu on a phone-sized screen.
