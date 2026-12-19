# AI-240 Quantum fog and scouting

In progress · Codex Game Coder · `q-x/ai-240-fog` from integration `0bee816`.

- Dependencies are AI-237 world and economy, AI-239 movement and AI-241 combat. AI-246 satisfied the dispatch gate. AI-238 shares the placement and world seams.
- `FogRules.cs` and `World.qtn` store visible and explored terrain per human seat in the deterministic frame. Sight comes from the generated tables, including the 10-cell Woodland Scout. Computer occupancy remains on the oracle's legacy policy, and computer entity targeting uses live sight. Elf concealment uses cardinal forest adjacency, walking and attack state, a 60-tick reveal on firing or taking damage, and seat-wide 36/112-unit detection.
- `FogExplore.cs` uses normal single and group world orders. It picks a reachable unexplored target from public terrain and the Scout's own fog, spreads the group and keeps row-major tie order. Quantum command capabilities expose Explore. Quantum HUD and minimap presentation are tracked by AI-251.
- Merged AI-238 at `75b6ea1` for combined validation. Construction uses `WorldFog.Unexplored` before checking terrain. Placement redacts hidden obstructions using the oracle thresholds for remembered structures and visible units, including Elf concealment.
- OracleRunner Release compiled with 0 warnings and 0 errors and played all 14 P1 scripts. The Ashford replay exercises Explore in both seats and requests the same foundation first on unknown terrain, then on remembered terrain. First Land rejected the attack while the Elf was concealed and accepted the same attack after the Scout reached three cells. It accepted 3/4 commands overall.
- `git diff --check` and the tracked-file hygiene check passed. The local quota meter returned unavailable. Unity parity is waiting on the coordinator's serial Unity slot.

Next action. Run the explicit SDK bootstrap from this worktree as soon as the coordinator grants the Unity slot.
