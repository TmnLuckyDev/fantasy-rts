# AI-130j: Town Hall upgrade and research UI

Owner: Game Coder. Date 2026-12-11. Staging `.tmp/ai130j-unity-20261211`, branch `ai130j-staging`, rebased on `114bc3d` (AI-118, aafeb7a).

## What the player sees

- **Town Hall card (tiers on).** TRAIN PEASANT, TRAIN SCOUT, **UPGRADE LEVEL n**, CANCEL. The hint and the selection panel read "Level 1/3" and "Level 1/3, upgrading 45%". Hidden with tiers off and at level 3.
- **Upgrade sheet.** Title "TOWN HALL LEVEL 1 > 2", cost in gold/wood/stone, time in seconds, requirements ("Blacksmith (missing)"), what level 2 unlocks, a progress bar while upgrading, **CONFIRM UPGRADE** (one `UpgradeHall` call per tap; disabled with "Cannot start: <Simulation reason>" when blocked; shows "UPGRADING nn%" while running) and CLOSE. Progress continues after save/resume because it is Simulation state.
- **Tap outside the sheet.** The first tap, right click or box drag outside only closes it. No order reaches any unit (`SheetTap` runs after the HUD test, before the world lookup). Escape and a selection change close it too.
- **Blacksmith / War Forge card.** RESEARCH opens a sheet with the six lines (Weapons, Armor, Precision, Vitality, Ranged Reach, Troop Speed): level, current and next bonus, cost, time, lock reason, a START button, and the running queue with percentages in the header.
- **Worker BUILD card.** Adds Blacksmith / War Forge (lower slot 4) and Guard / Watch Tower (upper slot 2). A tower above the hall level reads "TOWER / NEEDS LV 2", is greyed, and a tap toasts "Requires Town Hall Level 2.".
- **Settings screen.** TOWN HALL TIERS is an OFF/ON toggle (`Supported("progression")` true, `Resolve` keeps it). ON while the bank is 45/55/20 sets 300/180/120; OFF while it is 300/180/120 restores 45/55/20; custom banks are untouched. The toggle also applies on skirmish maps. FINITE STOCK and WORKER LIMITS are now steppers ("DEPOSIT STOCK", "DEPOSIT WORKERS", step 500 and 1, long press 5000 and 5, applied to all three resources, 0 = NONE = unlimited, default unchanged; Phaser's skirmish worker limit is 5).
- The selection panel HP maximum includes Vitality for units.

## Files

Runtime: `FirstMatchSheet.cs` (new, pure texts, layout and the two Simulation calls), `FirstMatchCommandCard.cs`, `FirstMatchRuntime.cs`, `FirstMatchSettingsScreen.cs`, `FirstMatchFlow.cs`. Simulation: `FirstMatchSettings.cs` (`Supported`, `Resolve`, `Validate`). Editor: `FirstMatchFixtureVerifier.cs`.

## Fixture edits with reason

Build card slot lists (two new slots), settings Validate/Resolve/Supported rows for tiers, stock and workers, seven then five greyed rows, 21 settings targets, selection-change source guard (now also closes the sheet). New keys: `hall_confirm_once`, `sheet_tap_outside_no_order`, `settings_tiers_bank_roundtrip` (also covers the stock and workers steppers).

## Notes

- Decision for review: the stock and workers steppers set all three resources to one value (the screen has no room for six rows at 360x640). A save with per-resource values shows the gold value.
- No Web build, no captures. The sheet layout is clamped between the HUD bars; the coordinator's milestone capture should check 412x915 and 360x640.
