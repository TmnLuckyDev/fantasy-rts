# AI-589 ? Mission 6 asks for all villagers

**Status.** Headless checks passed. Owner is Codex. The Unity gate is pending with the coordinator. Dependencies are the Mission 6 definition and the existing campaign goal line.

**Change.** Under the Hill now checks Nera, Aldren, living villagers and living Tam together at victory, after the exit watch and any cage pursuit. The goal line counts missing evacuees after rescue. The exit gained one column on each side so a 19-unit move order fits around the same center. Casualty limits remain 5/3/2 on Easy/Normal/Hard, including Tam. Revision stays at 2 because trigger slots, action indices and saved fields remain compatible. A half-played save resumes and the escape check uses current positions.

**MissionLab before ? after.** .NET SDK 5.0.401 on Windows, seven command variants per cell. Each cell gives wins out of seven and mean winning time in simulation seconds.

| Route | Easy | Normal | Hard |
| --- | --- | --- | --- |
| New | 7/7 76.7 ? 7/7 77.6 | 7/7 78.8 ? 7/7 79.0 | 6/7 80.8 ? 6/7 81.0 |
| Average | 7/7 126.2 ? 7/7 126.6 | 7/7 126.9 ? 7/7 127.7 | 7/7 129.9 ? 7/7 130.7 |
| Good | 7/7 154.1 ? 7/7 154.5 | 7/7 157.9 ? 7/7 158.5 | 4/7 165.0 ? 4/7 164.6 |

Both runs ended with 59 wins, four defeats and zero stalls. The 540-second star target still fits. The slowest updated win took 168.75 seconds, and all 18 Good-route wins earned three stars.

**Checks and hashes.** Opening, middle and finale fixtures passed. Mission 6 covers the single-villager regression, watch and arrival order, deaths, re-entry, the full formation and save/reload. All 108,009 skirmish samples matched across three maps and three difficulties. Commit `c0511946` lists all 63 changed Mission 6 final hash pairs. The wider reveal changes explored cells, and the escape changes recorded arrival or result ticks.

**Exact next action.** The coordinator runs the Mission 6 `RunOpeningEconomy` fixture in Unity 6000.6.5f1 targeting Android, then verifies on a portrait build that the goal count stays readable and updates when a villager leaves and re-enters the tunnel.
