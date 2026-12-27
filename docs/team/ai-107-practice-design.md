| Step | One line on screen | One thing marked at a time | What moves the lesson on |
| --- | --- | --- | --- |
| 1 | Send a worker to the mine. | A worker, then the mine. Clear the mark while a worker is gathering gold. | The first gold delivery raises seat 0's gold in `stats.gathered` above its starting value. |
| 2 | Build a Barracks. | A worker, BUILD menu, Barracks row, its BUILD button, a clear spot to press and lift, then STOP BUILDING. | An owned Barracks has HP and `order == "Ready"`. Mark STOP BUILDING after the foundation is accepted. Wait for placement to exit before showing the next step. |
| 3 | Train five Footmen. | RECRUIT, then the Footman row. Clear the mark once the fielded and queued Footmen add up to five. | Five live player Footmen are on the field. Practice starts with zero. If a canceled hire leaves a gap, restore the mark. |
| 4 | Use your hero's War Cry. | The Vanguard, then WAR CRY on its command card. | A new seat-0 `heroes.cry` expiry confirms an applied cast. Remember the cast even after its effect wears off. |
| 5 | Find and destroy the camp. | The army button, then a stretch of visible ground toward the camp. Once the army sees the camp, mark the camp itself. | The designated enemy headquarters has zero HP or has been removed. Track its ID from setup and credit an early kill. |

## AI-107 · Practice match

**Entry and finish.** Offer **PRACTICE (3–5 MIN)** beside HOW TO PLAY on a fresh install. PLAY stays available. All five lobby races enter the same offline Human lesson. Human uses familiar names, and the Vanguard casts War Cry in one tap without a target. At completion, freeze play and show **Practice complete**, **PLAY EASY** and **MENU**. PLAY EASY launches a fresh solo match with the lobby race and map, normal save handling and a one-match Easy override. It keeps the saved difficulty preference. Stay on the completion screen if launch fails or save replacement is canceled.

**Returning players.** Persist dismissal through `ISetupStore` after successful practice entry, Skip, or successful real play (solo launch, resume or online entry). On first lobby entry, suppress the offer if any solo save generation (including terminal or corrupt) or legacy setup, map or settings preference exists. Check before lobby edits. Erased local history looks like a fresh install. Per D-102-01, practice lives in memory. Backgrounding pauses it and LEAVE PRACTICE returns to the lobby. Practice leaves both solo save generations untouched.

**On the field.** Start three idle workers near a mine and a clear build site. Budget resources and housing for one Barracks and five Footmen. Put the passive Orc headquarters beyond starting sight, on a walkable approach. Use the local simulation and `FirstMatchTwoSeats` to skip AI thinking. Seat 1 gets only the headquarters. Defer ordinary outcome resolution during practice, so an early kill never stops the other lessons. Budget 30/50/50/25/60 seconds for the five steps, without a countdown. Omit farm prompts, raid banners and advance warnings.

**When players improvise.** Remember milestones and show the earliest unfinished one. Allow side actions and use ordinary feedback for rejections. Mark the next usable control, a camera or minimap control for an offscreen target, or Close if a sheet covers it. Use existing construction and training progress. The guide passes touches through. Offer RESTART PRACTICE from MENU if spending or building blocks progress.

## Implementation cards

Proposed owners are Game Coder for implementation and Game Playtester for the portrait check. AI-107 follows AI-050 and the AI-102 save decision. Each card is at most one day, in order.

| Card | Files and scope | Acceptance and named test |
| --- | --- | --- |
| AI-107a | Add a practice `.map.txt` in `Maps/Resources/AshAndIronMaps`. Register it in `Simulation/FirstMatchTerrain.cs` (`FirstMatchMaps`) outside `Selectable`. Use existing `FirstMatchMapData.cs` format and `Runtime/FirstMatchMapSource.cs` loader. Add a dedicated start in `FirstMatchSetup.cs` and scenario roster/outcome wiring in `FirstMatchSimulation.cs`. `Editor/FirstMatchSceneSetup.cs` already creates the runtime entry, so reuse the scene. | `PracticeScenarioHasNoWavesOrLoss` verifies idle workers, legal build and troop routes, housing, fog, and a passive enemy through five minutes. Normal matches still resolve on HQ loss. |
| AI-107b | Put milestone detection in `FirstMatchGoal.cs`. Read state after the local tick. `FirstMatchOrderWatch` sees submissions before validation. Draw the line and outline in `FirstMatchRuntime.Goal.cs` and wire the build/recruit HUD through `FirstMatchRuntime.cs`. Replace the usual HQ and opening hero lines during practice. | `PracticeGoalsFollowAppliedState` covers all five milestones, rejected taps, canceled queues, early actions and fog. |
| AI-107c | Wire completion and Easy in `FirstMatchFlow.cs`. Guard save, pause, restart and exit in `FirstMatchRuntime.cs`. | `PracticeExitAndEasyHandoff` checks both solo save generations across restart and exit, plus a fresh Easy launch for each race. |
| AI-107d | Expose practice and Skip in `FirstMatchFlow.cs` and `FirstMatchSetupScreen.cs`. Record dismissal in real launch callbacks, including online. | `PracticeOfferIsNewPlayerOnly` covers Skip, legacy saves and preferences, and cold return after practice or real play. |
| AI-107e | Tune the map and marker positions. | `PracticeFirstRunPortrait` is an uncoached first run on a small portrait touch device. Reach PLAY EASY in 3–5 minutes with one line and at most one mark at any time. |

**Checkpoint.** Design complete. Static source and AI-102 decision read at `b35c69ac`. Only this report changes. No fixture, build or playtest run. The project pins Unity `6000.6.5f1`. The future touch gate uses Android portrait. Next action for the coordinator is to assign AI-107a with `PracticeScenarioHasNoWavesOrLoss` as its acceptance test.
