# AI-483: one line per soldier in the recruit list

Branch `c/ai-483-counters` (from a29a5d3e). Words and drawing only: no rule, number, state hash or online change.

## What the player sees
- Recruit list, soldier rows: name, what it does (amber), price. A locked row puts the reason after the price ("90g · Needs Archery Range"), so no row is higher than before. Heroes, workers, scouts and ships are unchanged.
- Selected own soldier: the same line under DMG / ARM, only when it fits at the panel's full text size.

## The lines

| Role | Human | Orc | Dwarf | Elf | Undead |
|---|---|---|---|---|---|
| Blade | Footman: Cheap close fighter | Grunt: Cheap close fighter | Ironbreaker: Cheap close fighter | Bladedancer: Cheap, hides by trees | Skeleton Warrior: Very cheap close fighter |
| Polearm | Pikeman: Tough, good armor | Cleaver: Tough close fighter | Hammerguard: Tough, good armor | Thorn Guard: Tougher than Bladedancer | Ghoul: Fast, hurts workers more |
| Ranged | Archer: Range 4 cells, frail | Spearman: Range 4 cells, frail | Thunderer: Range 3 cells, frail | Sylvan Archer: Range 4, hides by trees | Bone Archer: Range 3 cells, no armor |
| Marksman | Crossbowman: Range 5 cells, hard hits | Axe Thrower: Range 4 cells, hard hits | Runebolt Gunner: Range 4 cells, hard hits | Forest Sentinel: Range 5 cells, hard hits | Grave Marksman: Range 4 cells, hard hits |
| Heavy | Knight: Fast, heavy armor | Ogre: Tough, hits two at once | Stoneguard: Very tough, Shield Wall | Grove Warden: Fast, heavy armor | Abomination: Very tough and slow |
| Siege | Siege Engine: Wrecks far-off buildings | Siege Engine: Wrecks far-off buildings | Siege Cannon: Wrecks far-off buildings | Thorn Ballista: Wrecks far-off buildings | Bone Catapult: Wrecks far-off buildings |
| Support | - | - | - | Druid: Heals allies, no attack | Necromancer: Raises dead, no attack |

"Range N" follows the player's Ranged Reach research. Comparisons are within the race's own soldiers. No line says what a soldier beats (AI-052).

## Files
`Runtime/FirstMatchUnitLines.cs` (new), `Runtime/FirstMatchRuntime.Recruit.cs`, `Runtime/FirstMatchRuntime.cs` (one line), `Editor/FirstMatchFixtureVerifier.UnitLines.cs` (new), `Editor/FirstMatchFixtureVerifier.cs` (registration).

## Evidence
`unit_lines=1` and `recruit_sheet=1 unit_names=1` run alone with quick.sh (not the whole fixture). The fixture proves every phrase against the live tables, fails on a phrase it does not know, and checks row height and 48 dp buttons at three sizes in normal and large text.

One small extra: the Ogre's stats row no longer ends in "Hits one nearby enemy too"; it was cut off mid-word, and the line below now says it.

## Pictures (2026-12-28)
Web builds (two, the limit) on port 4296, saves injected to set race and buildings. `.tmp/ai-483-shots/` (first build) and `.tmp/ai-483-shots/final/` (build of 5cf729be). Looked at: Human, Orc, Undead lists at 320x568, 360x640, 412x915; large text at all three (320 in `final/`; the first 320 "L" set is normal text, my tap missed); Elf list and Dwarf panel at 360; Ogre, Ghoul, Necromancer, Footman panels. All lines are whole. At 320 px with large text the panel line does not fit and is left out.

## Weak or not verified
- Not on a real phone; browser at device scale 2 only (scale 1 is covered by the geometry fixture, not by pictures).
- "Hard hits", "frail", "tough" compare within the race only. Skeleton, Ghoul and others are not compared across races.
- Seen, not changed: with large text the right edge of +5 looks shaved by a pixel or two (layout not touched here). ARMY does not pick up a lone Necromancer (says no Skeleton Warriors).
- The whole fixture was not run (card); `unit_lines` ran before the last commit, which only removes the Ogre words from `StatsLine`.

## Next action
Coordinator: merge `c/ai-483-counters` after AI-107e, then run the full fixture once on the merged tree.

