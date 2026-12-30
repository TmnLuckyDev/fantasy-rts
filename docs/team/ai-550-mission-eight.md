# AI-550 · Ring the Bells

**Status** · Mission data and scripted win committed on `codex/ai-550-mission-eight`. The presentation and terminal-state gaps below remain open. Owner · Codex. Base · `c/ai-526-mission-one` at `7d0c7c93`. Dependencies · AI-522, AI-527/528, AI-529 and the AI-534 story.

Aldren crosses the unchanged Ironbreak Pass. A toll picket, guarded shrine and road post break up the advance on Corven's Human fort. Corven's computer player recruits and defends from a fixed housing supply, with a second wall line on Hard. The shrine opens the side approach early or heals the party when found later. Gorak reveals the approach at 6:00 if it is still undiscovered. Falling halls settle the battle, with defeat taking precedence in a tie. The closing lines run before victory, and the bell state persists in saves.

| Player | Difficulty | Won | Time | Aldren at finish | Friendly units lost |
| --- | --- | --- | --- | --- | ---: |
| New | Easy | Yes | 13:40.4 | 100% | 2 |
| Average | Easy | Yes | 13:35.0 | 100% | 3 |
| Good | Easy | Yes | 13:31.5 | 100% | 6 |
| New | Normal | Yes | 13:59.4 | 20% | 21 |
| Average | Normal | Yes | 13:37.0 | 42% | 10 |
| Good | Normal | Yes | 13:08.1 | 100% | 12 |
| New | Hard | Yes | 16:51.6 | 100% | 46 |
| Average | Hard | Yes | 12:59.3 | 52% | 13 |
| Good | Hard | Yes | 13:10.5 | 55% | 12 |

One deterministic run per pairing on Windows with .NET SDK 5.0.401, at 20 simulation ticks per second. Times include the closing dialogue. The new player uses slower orders and no hero skills, the average player uses War Cry and a reserve, and the good player also uses Charge, retreat and a higher Hall tier. The drivers use scheduled preparation and staging, so their times establish script pacing only. Reproduce in this worktree with `dotnet run --project .tmp-ai-550/Lab.csproj -c Release`. A 13–15 minute human run still needs playtesting.

`mission_eight=1` passed with the production save codec and a .NET substitute for Unity JSON. The fixture checks 120 event orders, simultaneous hall losses, level-one hero buy-back, and final hash equality after reloading mid-match and during the closing. Unity 6000.6.5f1 Editor, WebGL/mobile presentation, and human difficulty remain unverified.

The completed Archery Range stands in for the Hall level-two trigger. The branch can persist a rung bell but has no mission action for lighting, sound or a camera cut. The two hall triggers cover the scripted ending and loss. A force or economy that can no longer recover while both halls stand has no mission-data loss condition.

**Next action** · Run `VerifyMission08` in Unity 6000.6.5f1 and record `mission_eight=1`.
