# AI-303 Training UX

- **Owner** Claude game coder, branch `c/ai-303-training-ux`. Codex checkpoint `6a86c92a` (branch `codex/ai-303-training-hud`) was read and partly ported, not merged.
- **Player** With a producer selected, a strip above the MAP/ZOOM row has a TRAIN x1/x5 toggle and the queue as unit portraits (progress on the head, x on the newest, "+N" for a long queue). The toast and the attack button move up while the strip is shown.
- **Rules** No simulation rule changed. x5 is five ordinary Train orders in one batch, so an affordable prefix is accepted. Heroes stay x1. The toggle resets to x1 on a new or loaded match.
- **Confirm** An x5 tap counts as one purchase: the 300 gold second tap applies to the price of all five (x5 Footman asks, one Footman does not).
- **Texts** "Need 40 gold", "Need 10 wood", "Population full", "3 of 5 Footmen queued: not enough gold". No farm hint. "Resource delivered." no longer reaches the status line. A new or loaded match starts with the start notice, no toast, no old alert.
- **Reused from Codex** Own-seat queue projection in `ViewBuilding` / `QuantumMatchView`, the training rejection reason names, the batch submit, the toast reset, the portrait drawing and the cancel request wording. Left out: the status history panel, the priority notice hold, the action button (Build Farm / Gather; the user declined the farm hint and nothing may send workers) and the relabelled train buttons.
- **Unverified** No phone, browser or live Quantum session check. The session path (queue projection and refusal events) is compiled but not exercised by a fixture.

## Checkpoint 2026-12-23
- **Status** Implemented; needs coordinator merge and a player check.
- **Fixtures** `RunOpeningEconomy` run 1 failed on the AI-087 source assertion that pinned the old single `Sink.Submit` Train call; the assertion now checks the batch path. Run 2 of 3, exit 0, marker with `training_ux=1`. After run 2 nothing changed in code.
- **Pins** 682 of 682 equal to `.tmp/pins-current.txt` (refreshed 11:35); list in `ai-303-pins-new.txt`.
- **Parity** `world-parity.ps1` `WORLD_PARITY_OK scripts=32`. A first run printed `WORLD_PARITY_DIFFERENCES scripts=32` with empty compare lines; comparing the same files by hand gave 32 `PARITY_EQUAL`, and a full rerun passed. Cause not found.
- **Exact next action** Merge `c/ai-303-training-ux`, then check the strip on a 412x839 Web build: select a Barracks, toggle x5, buy with limited gold, cancel with the x.
