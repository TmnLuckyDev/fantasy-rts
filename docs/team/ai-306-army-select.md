# AI-306 Whole-army selection and group top-up

**Status** Ready for the coordinator's Unity gate. Codex owns this slice on `codex/ai-306-army`, based on `3b6a8e86`. Implementation commit `a2ef9d37`. Depends on the existing AI-434 group controls and AI-460 layout.

## Before the change

These are the live match controls with menus and placement closed. ARMY and WORKERS are on the empty command card. DESELECT is above the selected panel.

| Current selection | ARMY | WORKERS | DESELECT |
| --- | --- | --- | --- |
| None | Selects all living own combat units. With none, shows the existing notice. | Selects all living own workers. With none, shows the existing notice. | Hidden. |
| Part of the army | Hidden. | Hidden. | Clears the selection. |
| Whole army | Hidden. | Hidden. | Clears the selection. |
| Workers | Hidden. | Hidden. | Clears the selection. |
| Own building or Hall | Hidden. The card shows the building's controls. | Hidden. | Clears the selection. |

A tap recalls an occupied group and centers the camera if its members are already selected. A tap saves to an empty slot when units are selected. Holding a slot for 0.5 seconds saves or replaces it. Sliding off cancels the press unless a hold already saved it.

## Player controls

- Tap **ARMY** beside **DESELECT** whenever the current selection can switch to or expand into the whole army. The empty card keeps its existing ARMY and WORKERS controls. The exit row keeps the AI-460 target sizes, including its 42 CSS px height at 320 CSS px wide. The existing group teaching hint waits until ARMY is out of the exit row.
- With reinforcements selected, swipe up from an occupied slot **1–4**. Leave through the top before the 0.5-second hold fires, stay within the slot's horizontal bounds, and release at least one button height above the press. The slot flashes and the existing message area shows the new count. Tap and hold keep their existing meanings.
- The swipe keeps surviving group members, including passengers, and adds each selected living own combat unit once. A reinforcement already saved elsewhere moves to this slot under the existing one-slot-per-unit convention. A slot whose members all died is empty and can be saved by tapping it. The gesture preserves the active selection and issues no orders.

## Verification

- `FirstMatchFixtureVerifier.ArmySelect.cs` adds `army_select=1`. Its call is directly after `VerifyTargetPreview(autoKeys);`. It covers the empty, partial, full, worker, mixed and building selections, the HUD hit path and sizing, dead members, duplicates, short and diagonal slides, existing tap and hold behavior, and offline plus both normalized online seats. The existing HUD teaching fixture now checks that the partial-army shortcut takes priority over the hint, then checks the hint on full-army selection. The existing source-text assertions still have their original anchors.
- Unity **6000.6.5f1** assembly references and the installed .NET SDK **8.0.318** Roslyn compiler on Windows. The scoped editor C# compile passed with the new fixture and its real call site. The WebGL player C# compile passed with `UNITY_WEBGL`, including the Web touch callback. Logs are in `unity/Logs/ai-306-dotnet/`. `git diff --check` passed. The local quota script returned no data.
- The editor compile excluded the unrelated `HiddenDeposits`, `OnlineFog`, `OnlineMenu`, `DepositInfo` and `TargetPreview` fixture partials and supplied temporary no-op signatures for their six calls. It did compile the real `RoomMatchView`. Photon/Quantum assemblies and integration, Unity's full assembly and WebGL build pipeline, fixture execution, pin comparison, and live touch behavior remain unverified.

**Next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and compare its output with the current pin baseline, confirming `army_select=1`.
