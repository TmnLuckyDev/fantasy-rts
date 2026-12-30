# AI-537: talk scenes, named people, three difficulties, find props

## What a mission writer uses

`using static AshAndIron.Game.Rules.MissionScript;`

```csharp
areas = new[] { Area("cart", 23, 27, 4, 4).Shows("chest"), Area("bell", 33, 16, 7, 6).Shows("bell") },
place = new[] {
    Put(0, "Peasant", 5, 11).Named("Oda", health: 50),   // name over the head, own portrait, +50 % health
    Put(1, "Grunt", 26, 18, "shrine"),                    // every difficulty
    Put(1, "Grunt", 27, 18, "shrine").From(MatchSetup.Normal), // Normal and Hard
    Put(1, "Spearman", 28, 18, "shrine").From(MatchSetup.Hard) },
triggers = new[] {
    On(Time(0), Show(0), Talk(                            // opening talk
        Tell("Oda", "Millbrook's bell never rang this morning.", "bell"), // look: area, tag or Hero
        Tell("Aldren", "Then somebody stopped it.", Hero),
        Tell("Hob", "Before breakfast, too."))),          // no look: the camera stays
    On(Dead("cart"), Done(3), SetProp("cart", MissionPropState.Open),
        Spawn(0, "jory", 22, 27, MissionOrder.Hold, null, "Footman").Named("Jory")),
    On(Dead("camp"), Done(1), Reveal("trail"), Talk(Tell("Nera", "...", "trail")), Win()), // closing talk: the end page waits, no delay needed
}
```

- `Talk(...)` is a talk scene anywhere: opening, middle or closing. `Say` stays a short line that does not stop the match.
- A scene never reveals land. `Reveal(area)` first when it looks somewhere unexplored. A tagged enemy out of sight is not drawn.
- In one trigger put `Talk` before `Win`/`Lose` (nothing runs after them; `Check` says so).
- `.From(...)` works on `Put` and `Spawn`. Counts "1/2/3" = one unit, one `.From(Normal)`, one `.From(Hard)`. `Dead(tag)` counts only what was placed; a tag that is empty on Easy never fires.
- Props: `chest`, `cart`, `shrine`, `cage` (pen gate), `bell` (belfry); `SetProp(area, Closed | Open | Lit)`. Pictures from AI-541. They do not block and give nothing by themselves (healing is not built).
- `NewMission(id, xp, difficulty)` and `FirstMatchCampaign.Start(record, id, null, difficulty)`: null keeps the mission's own.
- Lines: at most 60 characters fit two rows at 320 px; longer ones take a second tap.
- Portraits: by speaker name (table in `Runtime/FirstMatchPortraits.cs`); `portrait:` in `Named` picks another key. A PNG at `Resources/portraits/<key>.png` replaces the stand-in.
