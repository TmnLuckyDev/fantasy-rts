# AI-567 · A thousand random matches

**Status** In progress. **Owner** Codex. **Base** `codex/gathered` at `5417af39`, with `int/batch7` already included. The editor gate depends on current Quantum generated code for `World.qtn`.

The offline simulation could found a wall under a friendly worker. At seed 1 on Ashford Original, seat 1 orders worker 10 to gather at tick 0 and drags a wall from (83,22) to (82,21) at tick 56. The base revision leaves worker 10 inside the wall at tick 57. Both simulations now skip occupied wall cells and keep walls closed in ordinary worker routing and forced exits. Workers can still cross their own ordinary buildings. The reduced placement and movement scripts are in RandomMatchLab and Quantum's `WorldMoveTest`. The existing `wall_routes_around` fixture now checks the owner's worker too.

Run `dotnet run --project unity/Tools/RandomMatchLab -c Release`. Two seeded players cover all six selectable maps, five races and both starting hero choices on each seat, with and without progression. The lab checks bank and deposit accounting, cargo, queue costs and population, hero uniqueness, legal positions and live strike sources. It records accepted orders and compares the match hash after each replayed tick. Runs are 225–256 ticks.

The initial Windows x64 .NET 5.0.10 sweep passed 1,200 matches and 288,572 ticks per pass. The aggregate hash was `0e222f9b1a771096`, with 3,609 trained units, 130 kills and 117,626 resources delivered. The reduced placement and movement tests pass. The stronger resource ledger sweep is running. All 97 existing offline oracle final hashes and all checkpoints in the four offline replay pins (`ai-221`, `ai-222`, `ai-224`, `ai-586-hero-buy-back`) matched the base. Expected hashes were untouched.

**Unity gate** The requested `qc.sh codex-ai-428` reported nine errors because its fallback generated code lacks `WorldUnit.Seen` and `_globals_.WKeep`. Unity 6000.6.5f1 still needs to regenerate the schema and run the offline opening fixture, Quantum `WorldMoveTest` and replay checksums. No editor or player build ran on this card.

**Next action** Collect the completed RandomMatchLab run with the stronger resource ledger in this worktree.
