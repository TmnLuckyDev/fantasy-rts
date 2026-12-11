# AI-123 walls and upgrades, Simulation side

Checkpoint 2026-12-11 (Game Coder). Status: Simulation landed; UI is a follow-up Runtime card.

- Wall (Role.Wall, shared kind "Wall"): 360 HP, armor 4, 28 stone, 55 ticks, foundation 72. Wall line = Phaser wallLine chain; one worker builds segments in line order. Shoreline and bridge cells rejected. Repair costs stone only.
- Walls and foundations block hostile units only (per-state, per-team A* view, `FirstMatchTerrain.NextStep(s, team, ...)`; null view with no hostile wall keeps old paths byte-identical).
- Wall and tower levels 1..5 (`MatchState.fort`, versioned, appended last): +100/+85 max HP, +2 armor, tower +5 damage per level; single and bulk (120%) upgrade; jobs survive save/resume; levels clamp to 5.
- API (`FirstMatchWalls`): Preview, TryBuildWallLine/TryBuildWall, StartUpgrade, StartBulkUpgrade, Upgrade, BulkUpgrade, Level, MaxHp. Runtime should call `FirstMatchSimulation.RepairMaxHp(s, unit)` (CommandCard:98, Pointer:104).
- Skipped: coast protection (AI-163), computer walls (computer.ts builds none), fortress multiplier. Wall art is missing; `art_every_playable_kind` skips Wall's sprite check.
- Keys: wall_line_builds_in_order, wall_routes_around, wall_upgrade_once_save, structure_level_cap. Run: 412 keys, pins equal to ai118 run8 except AI137_NAV_BUDGET timing.
