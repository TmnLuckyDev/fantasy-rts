# AI-522: mission data, mission state and evaluator

Missions are C# data run by the offline simulation only. No menu or HUD yet; no player can reach one. `FirstMatchMissions.All` is empty.

## Writing a mission

Add a `MissionDef` in its own `Simulation/Mission01.cs` and one entry in `FirstMatchMissions.All`. All test missions, using every condition and action, are in `Editor/FirstMatchFixtureVerifier.MissionCore.cs`.

```csharp
using static AshAndIron.Game.Rules.MissionScript;

public static readonly MissionDef Def = new MissionDef {
    id = "c1-01", map = "c1-millbrook", heroLevel = new[] { 1, 1 }, heroLimit = new[] { 2, 0 },
    place = new[] { Put(0, "Aldren the Warden", 3, 16), Put(0, "Footman", 3, 14), Put(1, "Grunt", 12, 16, "shrine") },
    areas = new[] { Area("bell", 22, 14, 5, 5), Area("pen", 24, 4, 4, 4) },
    goals = new[] { Goal("Reach the bell"), Optional("Free the villagers") },
    triggers = new[] {
        On(Time(0), Say("Oda", "Take four men, Warden. Find out why."), Show(0), Show(1)),
        On(Reach("pen", Hero), Spawn(0, "freed", 25, 5, MissionOrder.Hold, null, "Peasant", "Peasant"), Done(1)),
        On(Reach("bell", Hero), Done(0), Spawn(1, "last", 44, 16, MissionOrder.Hold, null, "Grunt", "Grunt", "Grunt")),
        On(Dead("last"), Win()),
    } };
```

- Triggers run in list order and fire once. Nothing runs after `Win` or `Lose`, so write lose triggers first. `After(n, ...)` waits for trigger n, and its `Time` counts from then.
- `Dead(tag)` is all of a tag; `Lost(tag, n)` is at least n. Both cover units, buildings and walls, but only those the mission placed or spawned.
- Orders: `Hold` (stays, fights what comes near), `Patrol` (to the area and back), `Attack` (attack-move to the area; it hits units and a hall there, not other buildings).
- A fallen player hero loses the mission unless `heroMayReturn` (then the normal rule: buy it back at the hall, full price, hall level 3 when tiers are on).
- Hero level: `heroLevel` is the floor, `heroLimit` the cap (0 = none); equal values fix the level. Carried XP goes in `NewMission(id, xp)`.
- `buildings`, `units`, `research`, `skills` (skill keys such as `rallying-horn`): null allows all; `Open(id)` adds one. **Not enforced yet (AI-527).**
- A goal with `clock: n` counts down the `Time` trigger n. `FirstMatchMissions.Check(def)` finds bad names and indexes; it does not check cells.
- Raise `revision` when changing a released mission: older saves then restart.

## State and rules

`MatchState.mission` (version 0 = none) is written beside the save and hashed only when present. `Step` runs it in place of the headquarters rule. A normal match gives the same hashes as before (compared with `int/batch6` on three maps over 12000 ticks).

## Two heroes on one side (missions 6 and 8): not built

XP is already per hero kind. Shared per side today: classic cooldown, War Cry and healing pause (`MatchHeroes.ready/cry/recover`), the whole kit (`MatchKits`, one hero per side), "the side's hero" lookups and the one-hero training limit. It would take `FirstMatchHeroes.cs`, `FirstMatchKits.cs`, `FirstMatchComputerKit.cs`, `FirstMatchTroops.cs`, `MatchHash.cs`, `MatchSaveStore.cs`, the skill buttons (`FirstMatchSkills.cs`, `FirstMatchRuntime.Skills.cs`, kit effects) and a new save version for both blocks, keeping the old array lengths outside missions so hashes stay. Size: L.

With one hero: the other is a named ordinary unit (`Put(0, "Archer", x, y, "nera")`, `Lost("nera")` then `Lose()`) without skills. Placing two hero units works as data today, but they share one cooldown.

## Not done, weak

- With `computer = true`, today's computer takes placed guards into its army (AI-529).
- No screen, own save slot (AI-523; a mission must not use the skirmish slot), stars or progress. New `c1-` map ids load only after AI-521.
- The "tagged unit was hit" condition from the plan is left out.
- The screen (AI-524) must start missions with `FirstMatchSimulation.NewMission`, also with `?backend=quantum`.

## Verification

Unity: `quick.sh ai-400d VerifyMissionCore` gave `ONE_TEST_OK mission_core=1` (real save round trip). The full fixture run and pin comparison were not done; `mission_core=1` is a new key in the marker. Without Unity: `.tmp/coordinator/missionlab` (`-p:T=1` runs the fixture with a System.Text.Json stand-in for the save). Determinism lint passed, 52 files. No Web build, nothing played on screen.
