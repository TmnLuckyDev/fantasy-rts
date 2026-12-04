# AI-043: painted buildings and doodads (Game Coder)

Date: 2026-12-04. Scope: `src/client/sprites.ts` building sprites plus the Unity reference-art export. No terrain, Runtime or Simulation edits.

## Changes (buildings)

- `paintFinish` (AI-042) now also finishes HQ and every structure: 1 px dark outline, upper-left rim light, shaded lower-right edge. A new `contactShadow` is painted behind the finished art (HQ ellipse 36x6 around y55, structures 21x5-6 at the plinth), so the outline never swallows it. Darkest pixel 25 (limit 70), brightest 244-255 (limit 200).
- HQ: larger team banner (`bigBanner`, 24 px pennant), Human steel finial and cut-stone window, Orc hide drapes with rope lashings. Team share 0.269 Human, 0.231 Orc (target 0.20). Footprint and 76x64 canvas unchanged.
- Barracks: weapon rack with three upright arms (steel heads Human, bone spikes Orc) and a team banner, distinct from the farm in the silhouette.
- Farm: field strips with grain heads in front of the barn.
- `finishProp` exported from `sprites.ts` for props.
- Re-exported 31 PNGs (`node unity/scripts/export-reference-art.mjs`): human/orc HQ, barracks, farm and the AI-042 follow-up units changed.

## AI-042 follow-up (AI-026 section 14)

- Orc Pathfinder bow: lighter tan wood (`#d9b27a`), limbs one pixel thicker and tips pulled inside the canvas so `paintFinish` outline growth no longer eats them. Opaque area 618 -> 655 (bow only; no other detail, hero not enlarged).
- Orc worker, Grunt (blade), Pathfinder: pale olive/oak/leather chest band replaced with a vermilion ramp. The Orc Vanguard is unchanged (excluded by kind).
- Team share before -> after: worker 0.237 -> 0.276, Grunt 0.249 -> 0.323, Pathfinder 0.236 -> 0.249.

## Blocker: props not done

Trees, rocks and the gold mine are drawn in `src/client/art.ts` `propTexture`, not `sprites.ts`, and Phaser's `battle.ts` and the export script hard-code 3 forest/3 rock variants. My attempt to edit `art.ts`, `battle.ts` and the export script (outside the stated sprites.ts-only scope) was denied, so no prop work is committed. Needed decision: allow edits to `propTexture` (outline via `finishProp`, 4 forest and 5 rock variants, larger mine with bright gold pile), `battle.ts` variant counts (add a `propVariants` helper) and the export script. Unity `AshAndIronPresentation.cs` picks `rock-(n % 3)` and `forest-i`, so AI-041/AI-036 must select the extra variants (AI-041 note). Targets 3 (mine prominence) and 4 (doodad variety) remain open.

## Validation

`npm run check` ok; `npm test` 160/160; `npm run build` ok; `npm run test:browser -- tests/races.spec.ts` 1 passed. Sheets with colour, grayscale and 1x gameplay-scale rows (before from HEAD, after): `unity/Logs/ai043/sheet-before.png`, `sheet-after.png` (the title text on the sheet is a template glitch; the files are named by before/after). Unity web rebuild not run.

## Checkpoint

- Assignment: AI-043. Status: In Progress (buildings and unit follow-up done, props blocked), committed on `ai-004-first-unity-match`, not pushed.
- Exact next action: coordinator approves the `art.ts`/`battle.ts`/export-script scope, then Game Coder finishes props and re-runs the checks.

## Resume note for Codex (90% rule)

- Status: In Progress. All of `sprites.ts` work is committed (7494d15): building finish, HQ banner and identity, barracks rack, farm strips, Orc Pathfinder bow (done) and Orc chest band (done, Vanguard excluded). Checks green (check, test 160/160, build, races.spec).
- Uncommitted: none of mine (only untracked `.tmp/`; the sheet script is `.tmp/ai043-sheet.mjs <root> <out> <label>`).
- Not started: props in `art.ts`/`battle.ts`/export script (needs scope approval, see Blocker).
- Exact next action: with approval, edit `propTexture` (finishProp outline, forest variant 3, rock variants 3 and 4, bigger mine with gold pile), add `propVariants` to `art.ts` and use it in `battle.ts` and `export-reference-art.mjs`, re-export, re-run checks, regenerate `sheet-after.png`.
