# AI-492 · Rules cost

**In progress** · Codex · base bcffc05c on int/heroes2. The Release harness is committed in 21e04900. It uses the engine-free Simulation sources, shipped map data and scripted player. Preliminary profiles identify target scans and routing as the largest costs in staged fights. The candidate reduces repeated target and route queries and retains the terrain distance cache's 256-field limit. Full timing and hash comparisons are running.

Quantum runs separate navigation (WorldNav, SkirmishNav, Nav/Core), targeting (CombatRules, CombatTargets, CombatGrid), fog (FogRules, FogExplore) and command systems (CommandSystem, WorldMove). The online rules have no computer seat. The dotnet OracleRunner links the offline Simulation as its reference. No changed rule code is shared with the Quantum runtime.

**Next action** · Compare the four *-final.trace files under unity/Tools/RulesCost/obj after the serial Release runs finish.
