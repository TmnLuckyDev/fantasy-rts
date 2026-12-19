# AI-240 Quantum fog and scouting

In progress · Codex Game Coder · `q-x/ai-240-fog` from integration `0bee816`.

- Dependencies are AI-237 world and economy, AI-239 movement and AI-241 combat. AI-246 satisfied the dispatch gate. AI-238 shares the placement and world seams.
- `FogRules.cs` and `World.qtn` store visible and explored terrain per human seat in the deterministic frame. Sight comes from the generated tables, including the 10-cell Woodland Scout. Computer occupancy remains on the oracle's legacy policy, and computer entity targeting uses live sight. Elf concealment uses cardinal forest adjacency, walking and attack state, a 60-tick reveal on firing or taking damage, and seat-wide 36/112-unit detection.
- `FogExplore.cs` uses normal single and group world orders. It picks a reachable unexplored target from public terrain and the Scout's own fog, spreads the group and keeps row-major tie order. Quantum command capabilities expose Explore. Quantum HUD and minimap presentation are tracked by AI-251.
- AI-238's placement already calls `WorldFog.Unexplored` before terrain checks. At integration preserve both schema blocks, both `WorldSummary` writers, construction before fog recompute, physical production occupancy, and both cards' command capabilities. Also have its placement obstruction check use `WorldFog.At` with the oracle's threshold (remembered structures, visible units) and `WorldFog.PassesAmbush`.
- OracleRunner Release compiled with 0 warnings and 0 errors. The Ashford replay accepted 5/5 commands and ended with fog counts `[[2554,637,329],[2982,269,269]]`. First Land rejected the attack while the Elf was concealed and accepted the same attack after the Scout reached three cells. It accepted 3/4 commands overall.
- `git diff --check` and the tracked-file hygiene check passed. The local quota meter returned unavailable. Unity parity is waiting on the coordinator's serial Unity slot.

Next action. Run the explicit SDK bootstrap from this worktree as soon as the coordinator grants the Unity slot.
