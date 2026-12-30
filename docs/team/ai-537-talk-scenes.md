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

## Status 2026-12-30: built, one fix not built

On screen: a `Talk` holds the match, the camera glides and stands closer, two bars, portrait in the person's colour, gold mark over the speaker, MENU and SKIP, then the HUD returns; the end page waits for the closing talk. Named people have names over their heads. A scene draws those standing where it looks, once that land is revealed.

Passed: `ONE_TEST_OK mission_talk=1 mission_core=1 mission_hud=1 campaign_save=1 determinism_lint=1`; plain 12000-tick matches on three maps hash as at 2615f379; development Web build; pictures at DSF 2 (320, 360, 412) in `.tmp/ai-537-shots` (`b-*`).

**Not built or seen:** the last commit (a line without `look` keeps the last one, so those shown no longer vanish; portraits no longer cut at the top).

Not verified: reduced motion, reload in the browser mid-talk (needs AI-524's mission save routing; the fixture covers it), a real phone, full fixture run and pins.

Weak: stand-in portraits are unit sprites; the pictures show "Save failed" and a skirmish end page in the dev mission (AI-524's routing). AI-524 must record progress when `outcome` is set, not when the end page shows.

Shared lines touched: `FirstMatchRuntime.cs` (Update, tick loop, DrawGui, RenderUnits, portrait, selection name), `FirstMatchFlow.cs` (`ResultVisible`), `FirstMatchRuntime.Campaign.cs`, `FirstMatchProgression.MaxHp`, `MatchHash`, `CampaignStore.Start`, `FirstMatchEnvArt.Still`. AI-541's `campaign_atlas` files are copied from f894653e.

Next action: one development build, open `?mission537=2` and look at Nera's closing line (the orcs must still be drawn) and Oda's portrait.
