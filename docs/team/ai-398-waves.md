# AI-398 Computer waves

Status **In Progress**. Owner Codex Coder. Base 8c80bdab, branch codex/ai-398-waves. The backlog lists AI-401's verdict as preferred. Windows, .NET SDK 5.0.401, OracleRunner Release. Project editor Unity 6000.6.5f1. No Unity target built.

## Diagnosis

Normal New, offset 0, on the base commit. Seven fighters set out at tick 1501. The old live-raid branch filled vacancies with one reserve at tick 2121, one at 2161, two at 2201 and two at 2961. The first Hall hit was tick 2389, defeat was tick 3157, and the Hall still recorded one launch. The top-up branch updates departure strength without advancing the counter or the next assault tick. Its `Math.Min(2, free)` admits a single reinforcement as soon as only one slot is free. The first Hall hit can depend on that stream, so preserving the opening order alone does not guarantee its tick.

The worktree has no Quantum computer planner. `World.qtn` declares `WComputerSeat1` as a flag pending AI-247 and `WorldSim` has the Raid movement and combat consumer. The local Quantum driver can set the seat flag, but there is no corresponding think loop, Hall assault timer or wave counter in the Quantum world. The playable offline computer runs through `FirstMatchRuntime` and `FirstMatchSimulation`.

## Checkpoint

The grouped branch and fixture are in place. The OracleRunner Release build passed and the baseline and first candidate matrices are running under .NET. Easy uses its existing launch, retreat and bombard behavior. The skirmish planner keeps the existing serialized Hall fields. Quota data was unavailable.

Next action. Compare the completed baseline and first-candidate match matrices in `.tmp/ai398` to choose the second retune.
