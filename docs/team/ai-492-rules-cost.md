# AI-492 · Rules cost

**In progress** · Codex · base bcffc05c on int/heroes2. The Release harness uses the engine-free Simulation sources, shipped map data and scripted player. Baseline profiles identify target scans and routing as the largest staged-fight costs. Commit 976c8aa7 reduces repeated target and route queries and retains the terrain distance cache's 256-field limit. Prior plain traces agree at 3,950 checkpoints and 72 match-end records. The serial timing and category runs are being repeated with the same harness on both revisions.

Quantum runs separate navigation (WorldNav, SkirmishNav, Nav/Core), targeting (CombatRules, CombatTargets, CombatGrid), fog (FogRules, FogExplore) and command systems (CommandSystem, WorldMove). The online rules have no computer seat. The dotnet OracleRunner links the offline Simulation as its reference. No changed rule code is shared with the Quantum runtime.

**Next action** · Compare the four `*-paired.trace` files under `unity/Tools/RulesCost/obj` after the serial Release runs finish.
