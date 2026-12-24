# AI-434 Army groups 1 through 4

Implemented by Codex in `d493a565` on `codex/ai-434-groups`. The logic is ready for command-bar integration and the coordinator's Unity gate. Dependencies are the seat-relative match view and the offline match-save path. The command-bar assignment consumes the public API below.

- `FirstMatchRuntime.Groups.cs` implements membership, recall, button data, camera centring and desktop keys. `FirstMatchRuntime.cs` calls the input and pruning hooks.
- `MatchArmyGroups.cs` and the field in `FirstMatchState.cs` hold client data. `MatchSaveStore.Groups.cs` and its hooks save a versioned note beside the raw state and the army rally. Saves without the note open with four empty groups. The group field is excluded from raw state JSON, and the simulation and hash have no group reads.
- `FirstMatchFixtureVerifier.Groups.cs` covers the four slots, exclusions, workers and heroes, transfer, replacement, clear, recall, centre, save compatibility, dismissal and death, new units, and both room seats. `VerifyGroups(autoKeys)` runs before the trailing comment and appends `army_groups=1` after the checks pass.

## Command-bar calls

Numbers are one-based. `Group(n)` returns a value with `Number`, `Count`, `MainKind` and `IsSelected`. Stable frame reads reuse storage. `MainKind` is the most numerous kind, with ordinal name order breaking ties and null for an empty slot. `IsSelected` means the current selection exactly matches the group's selectable members. Assigning with no eligible units frees the slot. Clearing keeps the current selection. Ferry passengers retain membership and become selectable again when ashore.

```csharp
ArmyGroupInfo info = runtime.Group(n);  // draw the button
runtime.Assign(n);                    // assign gesture or action
if (runtime.Select(n) == GroupSelectResult.Centre)
    runtime.CentreArmyGroup(n);        // recall tap, then centre on repeat
runtime.Clear(n);                     // clear action
```

Wire each action to its own handler. The desktop 1–4 keys were free and recall groups. Ctrl+1–4 assigns. Online, the room view presents the local player as seat zero in either slot. Group data lasts for the room match in the local client. The existing room lifecycle has no disk save or resume.

## Evidence and handoff

Windows standalone and editor defines, Unity 6000.6.5f1 managed references and bundled .NET SDK 8.0.318 Roslyn. The runtime type-check passed for 114 source files. The editor type-check passed for 86 source files including the new fixture and the real `RoomMatchView`. It reused AI-428's compile-only stand-in for the pre-existing online fog verifier, which requires the full Quantum driver references. Logs are in `.tmp/ai434-check/`. `git diff --check` passed. Codex quota data was unavailable.

Unity fixture execution, pin comparison, keyboard input in the player and a live two-client match are pending.

Next action. In Unity 6000.6.5f1, run `FirstMatchFixtureVerifier.RunOpeningEconomy` on the integrated tree and check for `army_groups=1` while comparing the existing pins against the latest baseline.
