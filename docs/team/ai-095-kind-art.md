# AI-095: art lookup by kind and race (part 1, Human Pikeman, Archer, Archery Range)

Presentation only. No simulation, save or Runtime/HUD file changed. `src/client/art.ts`, `battle.ts` and `export-reference-art.mjs` untouched (AI-043).

## Design

- `Runtime/FirstMatchKindArt.cs` (new): one table keyed by kind string (`Entry`: art stem, frame mode, fixed race, painted flag) and a race column. `RaceOf(MatchUnit)` is the team today (D-093-04, colour follows race). `// AI-093` seam: swap for `FirstMatchRaces.RaceOf` when step 1 lands on this branch (it is on another commit, `fbaeb3b`, not on HEAD).
- `AshAndIronPresentation.SpriteFor` is now public and a table lookup with a `(kind, race, frame)` cache (no per-frame string concatenation). Existing kinds keep their Resources sprites and frame cadence (Footman, Grunt, Scout, Peasant, Peon, halls, Barracks, Farm). The Archery Range no longer reuses the Barracks sprite.
- Unknown kind: one `Debug.LogWarning`, a purple checker "?" tile named `ai095-placeholder`, never the blade.
- Painted procedurally in C# (original pixel art, `Px` painter, 1 px dark outline as AI-042, steel/wood/brass ramps from the form-language palette; cobalt for Human, vermilion for Orc):
  - Pikeman 36x44, pike taller than the Footman by 9 px, steel helm with team plume, team tabard, pennant on the pike. Pivot puts the feet where the Footman's feet stand.
  - Archer 36x35, lighter build, team hood and cape, big bow on the left, quiver with fletching.
  - Archery Range 46x40, team roof with pennant, dark door, bow rack, straw target on a stand that breaks the right edge of the outline.
  - Walk frame for Pikeman and Archer on the blade cadence (cooldown over 7 or movement over 4).
  - Orc-coloured variants exist for the sheet and for AI-093 (Orc has no Pikeman/Archer/Range in the rules).
- `IsStructure` already included the Range in this HEAD (AI-081); it is now public and fixture-locked. HP bars already use `FirstMatchCombatFx.MaxHp`, which calls `FirstMatchTroops.MaxHp/BuildMaxHp`; the fixture locks that. The Pikeman HP bar sits at 2.0 so the pike does not cross it.
- Minimap: `DrawMiniActor` in `FirstMatchRuntime.cs` already draws the Range as a 5 px dot in the team colour. That file belongs to AI-087, so it was not touched.

## Fixtures (`// AI-095` block in `FirstMatchFixtureVerifier.cs`)

`art_kind_distinct_sprites` (silhouette XOR/union at 36 px, feet aligned: units at least 0.30, Range vs Barracks at least 0.25 [measured 0.28], Pikeman at least 8 px taller, walk frame differs, cache hit), `art_team_colour_share` (at least 0.20, both teams, idle and walking), `range_is_structure` (plus HP-bar maxima), `art_lookup_unknown_kind_fallback`.

## Evidence

Contact sheets in `unity/Logs/ai095/` of the build worktree (not committed): `gameplay-420x740.png` (camera ortho 12.8, pitch 68, 420x740), `native36-420x740.png` (36 px at 1:1), `zoom-units.png`, `zoom-structures.png`, `sprites-4x.png` (4x plus silhouettes). Rendered by `Editor/FirstMatchKindArtSheet.cs` (`RenderSheets`, `RenderSprites`) through the real `MakeEntity/UpdateEntity`. No runtime URL flag was added, because it would need `FirstMatchRuntime.cs`.

## Checkpoint 2 (2026-12-06)

- Assignment: AI-095 part 1 (Human Pikeman, Archer, Archery Range). Status: Done in staging, landed on `ai-004-first-unity-match` as `c13b514` (cherry-pick of `0555240`, conflict only in the verifier marker and block, both kept).
- Files: `Runtime/FirstMatchKindArt.cs` (+meta), `Runtime/AshAndIronPresentation.cs`, `Editor/FirstMatchFixtureVerifier.cs`, `Editor/FirstMatchKindArtSheet.cs` (+meta), this report.
- Fixtures: on the rebased tree (`c13b514`), `RunOpeningEconomy` exit 0, 217 `=1` keys, including AI-093 `races_*` and the four AI-095 keys.
- Web: BuildWeb on `0555240` (a09451d plus the AI-095 change, before the AI-093 rebase; both are presentation-disjoint) gave `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6503580`. `Web.wasm.gz` SHA-256 `C8FDBBCCACAEB24C9ECD3B8CBCA924D0EE35013786F728266B61276398E7E334`. Served from `.tmp/ai095-unity-20261205` on port 4193; `check-web --mobile` (Pixel 7 emulation) PASS, exit 0. The artifact is for the playtester; a frozen candidate should be rebuilt from the bundled merge.
- Race seam: `FirstMatchRaces.RaceOf(MatchState, team)` needs a `MatchState`, which `SpriteFor` does not have, and it is team-derived (`team == ComputerTeam`). `FirstMatchKindArt.RaceOf(MatchUnit)` therefore stays the team rule, with the `// AI-093` comment; swap it when AI-093 step 2 gives presentation the state or a seat.
- Open: Range-vs-Barracks silhouette difference is 0.28 (gate 0.25); Pikeman walk frame differs only in the legs; no Orc Pikeman/Archer/Range rules exist, so the red variants are sheet-only; the card's Cleaver, Spearman and Hunting Grounds art and the selection-panel Orc portrait are not in this part. The runtime contact sheet uses an Editor tool, not a URL flag, because the flag would need `FirstMatchRuntime.cs` (AI-087).
- Exact next action: game-playtester replay on port 4193 (build Pikeman and Archer from the Barracks and Range, check 36 px readability and HP bars), then Art Director review of `unity/Logs/ai095/*.png` in the staging copy.
