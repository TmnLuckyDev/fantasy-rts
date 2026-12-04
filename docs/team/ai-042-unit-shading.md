# AI-042: unit and hero painted shading (Game Coder)

Date: 2026-12-04. Scope: `src/client/sprites.ts` unit sprites (`troop`) plus the Unity reference-art export. No buildings, terrain, Runtime or Simulation edits.

## Changes

- `paintFinish()` post-pass on humanoid units: 1 px dark outline (`#1c1722`), +52 rim light on pixels with an empty up/left neighbour (upper-left light), x0.72 shade on pixels with an empty down/right neighbour.
- Chunky weapon hand (4x4 skin block) on every humanoid unit.
- Team-colour shoulder plate (all non-hero units) and a team-colour tabard below the belt (all units). Orc Vanguard gets a larger hanging cloth and vermilion shoulder strips.
- Human Vanguard pauldrons 10x11 with brass trim and a brass belt plate (hero ornament); hero crest/crown unchanged. Orc keeps bone horns, no brass.
- Silhouettes (square-keep Human, spiky-timber Orc, tool shapes) unchanged; Footman/Grunt designs unchanged.
- Re-exported 31 PNGs with `node unity/scripts/export-reference-art.mjs` (only unit PNGs changed).

## Measurements (36x35, `.tmp/ai042-sheet.mjs`; team share counts the outline as body, so it is conservative)

| Unit | Team share before | after | Lum steps before/after | Rim px (mean+40) before/after | Area before/after |
| --- | --- | --- | --- | --- | --- |
| Human worker | 0.232 | 0.272 | 14 / 18 | 41 / 74 | 349 / 470 |
| Human Footman | 0.402 | 0.353 | 18 / 20 | 110 / 202 | 403 / 521 |
| Human Vanguard | 0.552 | 0.397 | 17 / 20 | 159 / 334 | 562 / 736 |
| Human Pathfinder | 0.341 | 0.291 | 17 / 20 | 195 / 227 | 602 / 738 |
| Orc worker | 0.190 | 0.237 | 16 / 20 | 42 / 123 | 373 / 497 |
| Orc Grunt | 0.210 | 0.249 | 14 / 18 | 83 / 118 | 391 / 514 |
| Orc Vanguard | 0.207 | 0.223 | 18 / 20 | 117 / 179 | 663 / 824 |
| Orc Pathfinder | 0.274 | 0.236 | 18 / 19 | 122 / 189 | 492 / 618 |

Hero/soldier area ratio: Human 1.39 -> 1.41, Orc 1.70 -> 1.60 (guide 1.4).
Every unit is at least 0.22 team share. Targets met: 3-step ramp with rim (at least 5 luminance steps, rim pixels well above body mean), dark outline, hero >=1.4x, team share >=0.22.

## Not done

- Weapon enlargement beyond the hands and the 1 px outline growth (blade/bow geometry untouched, to protect G1/G2).
- "No brass above belt on common units" already held for the troop generator; not changed.
- Blind G1/G2 test not re-run; by eye on the sheet, the silhouette row keeps all 8 distinct (worker tool, Footman blade, shield/horns, bow vs recurved bow). Crowded-fight capture in a running build still owed (AI-046).

## Validation

`npm run check` ok; `npm test` 160/160; `npm run build` ok; `npm run test:browser -- tests/races.spec.ts` 1 passed. Sheets: `unity/Logs/ai042/sheet-before.png`, `sheet-after.png` (colour, gray, silhouette, 36x35 colour and gray rows).

## Checkpoint

- Assignment: AI-042. Status: Done (static art), committed on `ai-004-first-unity-match`, not pushed.
- Remaining: Unity web rebuild to see it in game (not run here); AI-043 builds on `paintFinish` and may reuse the idea for buildings.
- Exact next action: coordinator records AI-042; Art Director gate recheck on `sheet-after.png`; AI-043 reuses the ramp helper.
