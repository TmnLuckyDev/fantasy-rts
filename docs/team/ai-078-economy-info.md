# AI-078 Economy and resource info

Status implemented. Codex owns AI-078 from `b28bc8fa` on `codex/ai-078-economy-info`. Implementation commit `67a22acf`. The coordinator owns the Unity gate. Dependencies are the existing local-seat view, cumulative delivery counters and repair rules. AI-446 owns deposit interaction.

## Changed files

- `FirstMatchEconomyInfo.cs` contains worker counts, rolling delivery history, repair estimates and panel geometry.
- `FirstMatchRuntime.EconomyInfo.cs`, `FirstMatchRuntime.HudTouch.cs` and `FirstMatchRuntime.cs` wire the HUD, pointer ownership and the optional HUD cache.
- `FirstMatchFixtureVerifier.EconomyInfo.cs` adds the fixture. `FirstMatchFixtureVerifier.cs` calls it on the line immediately after the auto-fight verification line. The three new C# files have Unity metadata.

## Changed expectations

| Before | After |
| --- | --- |
| The four top-bar resources displayed totals. | Every badge opens or closes the same worker, income and population panel. |
| A damaged building used the usual portrait and status layout. | A damaged own completed building uses the selection space for HP, one worker's repair time on site and the remaining repair cost. |
| The opening fixture log had no economy information key. | The fixture appends `economy_info=1`. Existing fixture keys and expected gameplay pins are unchanged in source. |

## Evidence and limits

- The focused .NET 5.0.401 probe printed `economy_info=1`. It ran the new fixture with real oracle simulation, room-seat mapping and managed HUD geometry. The probe used a managed JSON substitute for Unity serialization and a host stub to compile the new runtime partial. See `.tmp/ai078-managed/fixture.log` in this worktree.
- The fixture covers local worker categories for both seats, actual oracle delivery despite spending, expiration at 1,200 ticks, repair estimates against an actual repair and fortified wall rules, and HUD geometry for 360×640 and 412×915 at device pixel ratios 1, 2 and 3. It also checks a mid-window save and cache restore.
- The HUD preference is tied to the current save timestamp, tick and local totals. Old saves and recovery copies without a matching cache show a dash until a full minute is known. Offline sampling observes each simulation tick. Online sampling uses the newest cumulative view totals, so deliveries from skipped view ticks enter the window on the next observed tick.
- `git diff --check` passed. The local quota script returned no data. Unity 6000.6.5f1, WebGL portrait target, full fixture pins, rendered text, real touch routing and live PvP remain for the coordinator's gate.

Next action. On this branch, run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and compare `economy_info=1` and the existing pins against the latest coordinator baseline.
