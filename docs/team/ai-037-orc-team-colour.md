# AI-037 Orc team colour and worker tool

## Checkpoint 2026-12-04 (Game Coder)

Status: implemented, validated, committed on `ai-004-first-unity-match` (not pushed). Phaser art only; Human art unchanged.

Changes in `src/client/sprites.ts` (Orc branches):
- Pathfinder: hood is now vermilion (`team[1]`, dark brow line) plus a 2-row vermilion shoulder band.
- Vanguard: slab stripe is `team[1]` (`#cc5340`); vermilion cloth hangs below the belt on the right; slab trimmed 2 rows and 1 column with a notched top.
- Worker: mattock head is now a 2-cell-tall bar with a hooked blade pointing down-forward (was a 3-cell flat block).
- Unity textures re-exported with `node unity/scripts/export-reference-art.mjs` (orc-worker, orc-vanguard, orc-pathfinder, frames 0 and 1; metas unchanged).

Measured (36x35 textures, vermilion share of opaque px): worker 0.190, Grunt 0.210, Vanguard 0.207 (was 0.136), Pathfinder 0.274 (was ~0.14-0.17; target 0.20 met). Vanguard/Grunt opaque area 663/391 = 1.70x (unchanged; the slab trim did not move it because horns and pauldrons dominate; the 1.5-1.6x trim is optional and not met). Worker share 0.19 is just under 0.20 but its tunic patch is >6x5 px. 6x5 vermilion at 420x740 is by construction of the 36 px sprite (tunic, band, cloth, stripe each exceed it); not verified in a running build.

Sheet: `unity/Logs/ai026/form-sheet-recognition-after-ai037.png` (gitignored dir; includes 36x35 colour row and grayscale row at the bottom). Generator: `.tmp/ai026-sheet-37.mjs` (untracked).

Validation: `npm run check` ok; `npm test` 160/160; `npm run build` ok; `npm run test:browser -- tests/races.spec.ts` 1 passed. Unity not run.

Next action: Art Director visual recheck of the sheet (G1 worker vs Grunt, team-colour share), then the crowded fight check in the running build (AI-020).
