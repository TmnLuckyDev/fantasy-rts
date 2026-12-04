# AI-034 Distinct Orc silhouettes

## Checkpoint 2026-12-04 (Game Coder)

Status: implemented, validated, committed on `ai-004-first-unity-match` (not pushed).

Decision: user chose on 2026-12-04 to change the Phaser art too; item 2 of section 10 in `ai-026-form-language.md`.

Changes in `src/client/sprites.ts` (original shapes, Orc branches only; Human art is pixel-identical):
- Orc worker: wider jaw block and two upturned bone tusks; mattock (short thick haft, blunt hammer face, downturned adze) replaces the pick arc.
- Orc Vanguard: bone/horn crest (two horns and a centre spike) replaces the brass crown and team plume; spiked pauldrons; tall notched iron slab shield with a team stripe replaces the round shield.
- Orc Pathfinder: low flat hood with bone clasp (no tall crown or plume); recurved horn bow with drawn string replaces the shared brass crescent.
- `art.ts` and `portraits.ts` untouched (not needed for consistency).

Unity reference art: `unity/scripts/export-reference-art.mjs` now also exports `{human,orc}-{vanguard,pathfinder}-{0,1}` (31 textures). New PNGs and `.png.meta` files added in `unity/Assets/AshAndIron/Resources/AshAndIron/ReferenceArt/` (metas cloned from `orc-blade-1.png.meta`, new GUIDs, same import settings); `orc-worker-{0,1}.png` re-exported. Unity was not run; metas should import cleanly but are unverified in the editor. Runtime/Simulation/Editor C# not touched; Runtime does not yet use the new hero textures.

Recognition sheet (AI-026 G1-G3; unity/Logs is gitignored so the PNGs are local only): before `unity/Logs/ai026/form-sheet-recognition-before-ai034.png` (copy of the original), after `unity/Logs/ai026/form-sheet-recognition-after-ai034.png`. Orc silhouettes (rows 6) now differ from Human in worker (mattock head, tusks), Vanguard (horns, slab shield) and Pathfinder (low hood, recurved bow). Measured opaque px: Orc worker 431 (was ~349 shared), Vanguard 677, Pathfinder 492; Orc team share 0.14-0.17 (Vanguard 0.136, below Human 0.55 - team colour is now carried by the shield stripe, tunic and plume-less crest; recheck G3 team-readability with the gameplay expert). Vanguard is about 1.7x Grunt area against the 1.4x target; consider trimming if the gameplay expert objects.

Validation: `npm run check` ok; `npm test` 160/160 pass; `npm run build` ok; `npm run test:browser -- tests/races.spec.ts` 1 passed.
