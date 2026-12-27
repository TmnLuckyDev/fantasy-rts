# AI-306 Whole-army selection and group top-up

**Status** In progress. Codex owns this slice on `codex/ai-306-army`, based on `3b6a8e86`. It builds on the AI-434 group controls and AI-460 layout.

## Before the change

These are the live match controls with menus and placement closed. The command card offers ARMY and WORKERS on its empty card. DESELECT is a separate control above the selected panel.

| Current selection | ARMY | WORKERS | DESELECT |
| --- | --- | --- | --- |
| None | Selects all living own combat units. With none, shows the existing notice. | Selects all living own workers. With none, shows the existing notice. | Hidden. |
| Part of the army | Hidden. | Hidden. | Clears the selection. |
| Whole army | Hidden. | Hidden. | Clears the selection. |
| Workers | Hidden. | Hidden. | Clears the selection. |
| Own building or Hall | Hidden. The card shows the building's controls. | Hidden. | Clears the selection. |

A tap recalls an occupied group and centers the camera if its members are already selected. A tap saves to an empty slot when units are selected. Holding a slot for 0.5 seconds saves or replaces it. Sliding off cancels the press unless a hold already saved it.

**Checkpoint** Traced command-card visibility, the separate DESELECT hit target, native and Web group input, and group membership filtering. The local quota script returned no data.

**Next action** Reuse ARMY next to DESELECT when it can expand or switch the selection, then add a separate upward swipe on occupied group buttons.

**Implementation checkpoint** The existing ARMY command has a contextual target in the DESELECT row. The upward group swipe has its own release path. The existing teaching hint waits until ARMY is out of that row. The new fixture is wired after `VerifyTargetPreview`. A broad Roslyn check reached the changed files, then failed on unrelated fixture dependencies. Quota data remains unavailable.

**Next action** Compile the scoped editor fixture and WebGL runtime against installed Unity assemblies with dotnet.
