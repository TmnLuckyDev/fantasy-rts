# AI-586 Fallen hero buyback

**Status** Implemented and committed on `codex/ai-586-hero-buy-back` from local `codex/gathered` at `e277f151`, which already contained `int/batch7`. Owner Codex. The coordinator's Unity gate is pending.

Hall level 3 blocked ordinary recruitment even when the player's hero had fallen. Both simulations now record the fallen hero by seat and role, including zero-XP heroes and Transport losses. That hero can be bought back at any Hall level for 460 gold and 80 wood, with the original 480 ticks and one active or queued hero per seat. XP determines the restored level, and the same learned skills and ranks carry over. Learning waits while the hero is fallen. The Hall shows Buy back or the blocking reason, the recruit sheet shows its lock reason, and the loss notice points to the Hall. Old offline saves recover identifiable falls from starting heroes or earned XP. Missions retain their own rule. Room setup advanced from `b7-1` to `b7-2`.

**Measured on Windows with .NET 5.0.401.** Human versus Orc with starting heroes and progression. Each difficulty ran hold, repeated rush, one attack at tick 1600, and a rich start with the bot's hero removed at tick 300. Win rate counts all four trials, including the 24,000-tick cap.

| Bot | Wins before / after | End ticks before and after, in scenario order |
| --- | --- | --- |
| Easy | 3/4 / 3/4 | 9,146 / 9,180 / 9,218 / 24,000 (cap) |
| Normal | 4/4 / 4/4 | 2,844 / 4,317 / 2,541 / 3,427 |
| Hard | 4/4 / 4/4 | 6,288 / 2,765 / 2,334 / 3,637 |

With unrestricted bot purchase timing, the early-loss trial ended at 9,144 ticks on Easy, 3,423 on Normal and 3,600 on Hard. The bot retains its existing autonomous purchase timing and uses the same legal training command as the player.

**Replay and hashes.** The offline replay accepts the march and buyback, rejects the other hero, and ends at tick 831 with `0062ba4d403cec5b`. The rank fixture also passed at Hall 1. Across 23 baseline comparisons, including AI221 and AI222, no replay checkpoint moved. The historical AI221 log pin already differs from the branch baseline. No expected match hashes were edited. Bot trace hashes moved in Easy hold/rush/trade, Normal hold/rush/early-loss and Hard hold/rush/early-loss because the final state retains a fall record. Quantum frame checksums can change while a fall is recorded.

**Unity gate.** `qc.sh` reported missing generated `Seen` and `WKeep` from the base branch. A temporary declaration-only compile passed with zero errors. Unity 6000.6.5f1 still needs to regenerate the real types and show the Hall button, shortage text and restored hero on the host and guest PvP views, with the previous room version refused. The Quantum rank/XP fixture is wired into `WorldKitReplayTest`.

**Next action** Run the coordinator's Unity acceptance gate for AI-586 on the mobile build target with a two-seat Hall 1 buyback.
