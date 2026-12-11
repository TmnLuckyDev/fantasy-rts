# AI-130 Simulation: Town Hall levels, research, towers, computer (plus AI-147)

Owner: Game Coder (Opus). Date 2026-12-11. Staging `.tmp/ai130-unity-20261211`, branch `ai130-staging`, rebased on `4cc7929` (AI-135 + AI-144).

## What the player gets (Simulation only; the UI is AI-130j)

- **AI-147.** A direct Attack on a visible enemy worker or Scout is accepted, as in Phaser (`match.ts:484-487`). Own targets and fogged targets keep their rejections.
- **Town Hall levels 1-3** when `settings.progression` is on: L1→2 needs a completed Barracks and Blacksmith (240/150/70, 480 ticks); L2→3 a completed Range and tower (480/280/150, 880 ticks). Paid only when accepted, one job, no cancel, the hall keeps training. Range and tower need hall 2 (`TryBuild` answers "Requires Town Hall Level 2.").
- **New buildings** for both races: Blacksmith / War Forge and Guard Tower / Watch Tower (Phaser `units.ts`, `economy.ts`). They are buildable with tiers off too (D-130-03). The tower is a static attacker: 20 damage, range 205, cooldown 20, arrows, units only, nearest by edge separation then lower id.
- **Research**, six lines at the Blacksmith, five levels each: Weapons +2 dmg, Armor +1, Precision +2 (Ranged), Vitality +12 HP (not workers or Scouts), Ranged Reach +12 (Ranged units and towers), Troop Speed +5%. Cost `ceil(base/2) × 3^(L-1)`, time `ceil(base × (100 + 35(L-1)) / 100)` with tiers on, flat base with tiers off. Hall gate 1/2/2/3/3. One job per Blacksmith, one running job per line per team. Damage floor 1.
- **Computer (AI-130i)**, skirmish with tiers on only: Barracks, Blacksmith, Farm, Range, tower (tier-gated); orders the hall upgrade as soon as the next level's buildings stand and saves for it (no army, no research) until paid (Phaser `savingForTier`); then Weapons L1 and Armor L1. With tiers off the AI-135 path is unchanged.

## Save

`MatchState.progression` (D-130-04 layout): `version`, `hall[2]`, `hallLeft[2]`, `hallTotal[2]`, `research[12]`, `jobs` (`building`, `kind`, `left`, `total`). A missing block (any pre-AI-130 save) loads as version 0 and `Ensure` makes it version 1 with tiers forced off. Damaged fields are reset or clamped; a job whose Blacksmith is gone, unfinished or duplicated is dropped without refund. Hall and research jobs survive save/resume (fixture `progression_save_resume`).

## Query API for AI-130j (`FirstMatchProgression`, all pure)

| Function | Answers |
| --- | --- |
| `Enabled(s)` | tiers flag (`settings.progression`) |
| `HallLevel(s, team)`, `NextHallLevel(s, team)`, `MaxHallLevel`, `HallLabel(s, team)` | current level (3 when off), next (0 = none), "Level N/3" or "" when off |
| `HallUpgrade(s, team)` → `HallUpgradeInfo` | Level, Next, Gold/Wood/Stone, Ticks, Left/Total/Percent, Upgrading, Requirements[] (Kind, Ready), Unlocks[], CanStart, Reason (exact rejection text) |
| `Unlocks(s, team, level)` | buildings, units and research levels that level opens ("Weapons 2/3") |
| `Research(s, team, line, buildingId = 0)` → `ResearchInfo` | Name, Level, Next, Max, Bonus, NextBonus, Gold/Wood/Stone, Ticks, HallNeeded, Running (Building, Left, Total), CanStart, Reason |
| `ResearchQueue(s, team)` | running jobs (copies) |
| `Level(s, team, line)`, `ResearchCost`, `ResearchTicks`, `ResearchTier`, `BuildingTier`, `ResearchName`, `Short`, `LineIds` | tables |
| `MaxHp(s, unit)` | HP-bar maximum including Vitality |
| `BuildError(s, team, kind)`, `TierNotice(kind)` | build tier gate |
| Orders: `UpgradeHall(s, team, out reason)`, `StartResearch(s, team, buildingId, line, out reason)` | "" or the notice; a rejection changes nothing |

## Deviations and decisions

- **D-130-09 (levels 1-5).** The brief asked for hall levels 1-5 "as in TypeScript". The TypeScript reference has **three** hall levels: `hallUpgrades` defines only 2 and 3 (`economy.ts:177-180`) and `startStructureUpgrade` refuses at level 3 (`match.ts:1059`); "5" is `MAX_UPGRADE_LEVEL`, the research/wall/tower cap. Following TypeScript, Unity ships hall L1-3 and research L1-5. The hall table is data-driven (`HallRequires`, `HallCost`, `MaxHallLevel`), so L4-5 is a table change once someone defines their costs and unlocks. **Needs a product/Architect decision** if the user really wants hall L4-5 (no reference values exist).
- **D-130-10.** `NewMatch` honours `settings.progression` through `FirstMatchSettings.ResolveForStart`; `Resolve`, `Validate` and `Supported` still keep the menu row LATER until AI-130j.
- **D-130-05b superseded.** Troop Speed is implemented: a walker earns one extra movement tick on each state tick where `floor(tick × 5L / 100)` advances (average pace × (1 + 0.05 L)). Integer, no new state; Speed 0 is byte-identical.
- **D-130-11.** Tower sight 7 cells (Phaser 9, scaled like the other structures), Blacksmith 4. Missile flight cap 12 ticks for towers and for teams with Ranged Reach (7 otherwise, unchanged).
- Completion phase as D-130-05a (after `tick++`, before arrows land). Towers fire after the unit loop.

## Runtime follow-ups (AI-130j, not done here)

- Presentation draws the four new kinds with fallback art; `AshAndIronPresentation.IsStructure` and `FirstMatchCombatFx.IsStructure` list kinds by name and miss Blacksmith/War Forge/Guard Tower/Watch Tower.
- Build buttons for Blacksmith and tower, hall sheet, research buttons, HP bar via `MaxHp(s, u)`, and turning the tiers row into a toggle (`Validate`/`Supported`/`Resolve`).

## Checkpoint

### AI-147 + AI-130b/c/d/e/f/i / Game Coder (2026-12-11)
- Status: Done (Simulation). Landed on `ai-004-first-unity-match` by cherry-pick; not pushed.
- Commits: AI-147 fix; AI-130 hall levels, research, towers, save block; AI-130i computer (see `git log`).
- Validation: one landing run `RunOpeningEconomy` on the rebased tree, exit 0, **401 keys** all 1 (394 + `attack_order_enemy_worker`, `progression_off_unchanged`, `progression_hall_upgrade_once`, `progression_save_resume`, `research_bonus_applied`, `tower_fires`, `computer_progression_baseline`). Log `.tmp/ai130-unity-20261211/unity/Logs/ai130-land.log`. Pins diffed against `.tmp/ai144-unity-20261211/unity/Logs/run2.log`: identical apart from `AI137_NAV_BUDGET` ms, the new `AI130_PROGRESSION_BASELINE diff=normal smithy=454 hall2=940 hall3=-1 weapons=720 armor=980 first_raid=1501 outcome=Defeat tick=2614` (Phaser headless: L2 about 47 s = 940 ticks), and four `AI138_NOT_PORTED` lines gone (smithy and tower are now ported and guarded).
- Fixture edits with reason: role count 9 -> 11, kind count 17 -> 21, reach table covers the pre-AI-130 kinds, cross-race build accepts Blacksmith and tower, default JSON ends with the progression block (`StripMissiles` strips it first), `NewMatch` stores `ResolveForStart`, flight cap split (7 unchanged, 12 for towers and Reach).
- Open: D-130-09 (hall L4-5 has no TypeScript values), Runtime follow-ups above, hall L3 not reached by the Normal computer before the passive player falls (2614).
- Exact next action: AI-130j (Runtime) builds the hall sheet, Blacksmith/tower build buttons and research buttons on the query API, and fixes `IsStructure` for the four new kinds.
