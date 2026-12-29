# AI-529 Mission enemy

Implemented by Codex on `codex/ai-529-mission-enemy` in commit `1077fc0f`, based on AI-523 at `6e5ef964`. The guards, enemy planner settings and checkpoint data run in the offline simulation.

## Mission authoring

```csharp
// Inside a MissionDef. Second = 20 ticks.
computer = true,
bank1 = new[] { 400, 200, 80 }, // gold, wood, stone on every difficulty
enemyNormal = new MissionEnemy {
    buildings = new[] { "Great Hall", "War Barracks", "Boar Farm" },
    units = new[] { "Grunt" },
    firstWaveTick = 240 * Second, waveSize = 3, waveIntervalTicks = 120 * Second,
    attacks = true, rebuild = false,
},
```

- Set `enemyEasy`, `enemyNormal` and `enemyHard` independently. An omitted row uses that difficulty's skirmish plan. Start with `FirstMatchSimulation.NewMission(id, heroXp, difficulty: MatchSetup.Easy)` or omit difficulty to use `MissionDef.difficulty`. The seat's saved difficulty selects the row on resume.
- `buildings` and `units` take exact kind names. Null allows all and an empty array allows none. List the hall if it may train, upgrade or receive worker repairs. Placed structures keep their inherent effects. `rebuild = false` blocks new construction of any enemy building kind after one of that kind is destroyed. Other allowed kinds and worker repairs can continue.
- `firstWaveTick` is the earliest departure and defaults to `-1` to inherit. Positive `waveSize` sets the exact headcount and uses no extra home reserve. Positive `waveIntervalTicks` sets the minimum interval from the preceding launch. Zero inherits either value. The existing planner may delay for recruitment, a local threat or observed defenses. Its default target is the player's map start. `attacks = false` stops scheduled raids while allowing base defense and scripted attacks.
- `Put(1, "Grunt", 23, 8, "gate")` or `Spawn` with `MissionOrder.Hold` posts a guard, even without a tag. Pursuit is limited to 80 ticks and targets within five cells of the post. Guards can strike in reach, walk back and gain no healing from returning. Scripted enemy units occupy no computer army or housing slots. Use `MissionOrder.Free` for starting computer workers and reserves.
- `On(Time(240 * Second), Release("gate"))` gives the tagged living units to the computer, including their housing cost. `On(Time(240 * Second), SendAttack("gate", "west-bridge"))` gives them a scripted advance to that area's centre. These are alternative orders for the example group.

## Evidence and handoff

`dotnet run --project unity/Tools/MissionLab -c Release` on Windows with .NET SDK 5.0.401 gave `MISSION_OK mission_core=1 mission_enemy=1`. The example wins on Easy and Normal with player commands and loses on Normal with a passive player. Replays and mid-mission save/resume match hashes. The lab runs the production save codec with a .NET substitute for Unity's JSON library. The `--trace` comparison against AI-523 matched all 108,009 samples from First Land, Ashford Crossing and Ironbreak Pass over 12,000 steps per difficulty.

Unity 6000.6.5f1 Editor serialization and the WebGL build remain unverified. The coordinator's next action is to run `VerifyMissionEnemy` in the Unity Editor and confirm `mission_enemy=1`.
