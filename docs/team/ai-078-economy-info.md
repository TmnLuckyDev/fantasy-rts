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

## Deposit tap (2026-12-25, branch `c/ai-078-deposit-tap`)

Presentation only; no rule, save or Quantum change. User decision of the same day: unexplored land must not reveal a forest (or rock or water).

### What the player sees

- With nothing selected, a tap or left click on a known gold mine, quarry or forest shows name, picture, amount and "N workers gathering", with a ring round the deposit. DESELECT, Escape, a tap elsewhere or selecting anything ends it.
- Amount: "Does not run out" (unlimited stock), "N gold left" in sight, "N left when seen" out of sight, "Amount unknown" if this session never saw it (the memory is not saved), "Nothing left".
- A forest counts the workers of the tapped tree cell and the forest cells touching it.
- A mine or quarry is known as in AI-446; a forest once explored. A worker hidden inside a gold mine no longer takes the tap from the mine.
- A tap on unexplored forest, rock or water answers like open ground: same walk, text and marker, for workers, soldiers, attack-move and the army rally. WOOD, SEND IDLE and SPLIT never use an unexplored forest; a woodcutter whose next tree is unexplored stops with "No known forest. Explore to find one."

### Code

`Runtime/FirstMatchDepositInfo.cs` (new), `FirstMatchKnownDeposits.cs` (`Forest`, `Blank`, wider search for the walk cell), `FirstMatchRuntime.cs`, `.PlaceFinger.cs`, `.ArmyRally.cs`, `AshAndIronPresentation.cs`, `FirstMatchEnvArt.cs`, `Simulation/FirstMatchWorkers.cs` (the SEND IDLE plan also asks for a known forest; not used by the stepping rules). Fixtures: `FirstMatchFixtureVerifier.DepositInfo.cs` (`deposit_info=1`), `.HiddenDeposits.cs` (forest, rock, water, start forest per map and seat), `.HudTidy.cs`.

### Changed expectations

| Before | After |
| --- | --- |
| A tap on or above an unexplored forest sent workers to gather (AI-446 left it open). | It answers like open ground. |
| A walk onto unexplored rock or water showed the blocked cross; an army rally was refused. | Same answer as open ground; the walk goes to the nearest cell the unit reaches. |
| `blocked_spot` expected the cross on the first blocked cell of its arena, which is unexplored. | The fixture marks that cell explored first; explored blocked ground still shows the cross. |

### Evidence

- `RunOpeningEconomy` (`unity/Logs/ai078d-full5.log`): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `deposit_info=1`, `hidden_deposits=1`, `idle_explored=1`, `blocked_spot=1`. Every selectable map has its start forest explored for both seats at the first frame.
- Pins: 795 lines, no difference from `.tmp/pins-current.txt`.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22440577`, `Web.wasm.unityweb` sha256 starts b530dca30e6c671b.
- Headless Chromium with touch, Ashford Classic: mine, quarry, forest and a mine out of sight at 360x640 and 412x915; "600 gold left" and "3 workers gathering" at 360x640. Pictures in `.tmp/ai-078-shots/` of the main checkout (`mine-`, `quarry-`, `forest-`, `mine-remembered-` with the width).

### Not verified, weak

- Not seen in a browser: a tap on unexplored forest, rock or water (fixtures only), an online room, First Land, classic art, a real phone, 320 px width.
- The woodcutter stop for an unknown next tree has no case of its own; it is the existing gold and stone path with wood added. The online fixture does not tap forests.
- A ship ordered to unexplored land still gets the "water only" refusal.
- World parity was not run: the one Simulation edit is in the SEND IDLE plan, which the tick does not call.

### Found, not changed

With workers selected, the gather window (`FirstMatchPointer.DepositCellAt`, loaded maps) searches the tapped cell and two cells north of it. Higher y is up the screen, so a tap on the upper part of a tall mine drawing walks the workers there instead of gathering (seen at 360x640 on Ashford Classic). The information tap uses the window that covers the art. Exact next action: decide whether the gather window should match it.

## Checkpoint at close-down (2026-12-25)

Status: AI-078 deposit tap and silent unexplored land are complete on `c/ai-078-deposit-tap`, not merged. Code commits `cec8d3c8` and `c981ecbd`; nothing is unfinished. Changed files, test results and open issues are in the section above. No Unity run, server or browser of this assignment is left running.

Exact next action: the coordinator merges `c/ai-078-deposit-tap` into main.
