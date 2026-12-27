# AI-306 Target preview on press

Status: implementation committed as `b4b2d89d` on `codex/ai-306-target-preview`. Unity gate pending. Owner: Codex. The preview uses the existing touch gesture and seat-relative match state, including the online shadow.

- `FirstMatchRuntime.TargetPreview.cs` and the input helpers share the contextual touch decision between press and release. A press draws a red attack ring, gold/green/grey gather ring, blue repair/build ring or neutral move mark. The marker clears when the gesture can no longer tap or a blocking overlay or placement takes the input. Recipient arrays are built on release. The preview reuses hit-test buffers and creates its two textures during world setup.
- `FirstMatchFixtureVerifier.TargetPreview.cs` adds `target_preview=1`. Its cases compare preview with the command sent on release for offline and both seat-relative online states, check unexplored contents, and exercise pan, box drag, second finger, release, cancellation, timeout, HUD, menu and placement. Two source assertions in the existing verifier follow the refactored tap paths.
- On unexplored cells the display always uses the same neutral mark. The existing tap can still gather a starting mine or quarry already known to that seat, even if its cell is unexplored. Explicitly armed commands, selection and cargo return have no contextual marker.

Evidence: `git diff --check` passed. Roslyn via dotnet from Unity 6000.6.5f1 compiled the Ash & Iron runtime sources with shared MatchView and navigation core sources, using Unity Editor managed references. The new fixture partial also compiled against that runtime with the existing probe and fixture helpers. Compiling the complete editor verifier failed on missing Photon and Quantum assemblies.

Pending verification: Unity import, full editor and player/WebGL builds, execution of `target_preview=1` and existing fixture pins, visual and touch behavior on device, live online play, and runtime allocation profiling.

Next action: run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `b4b2d89d` and confirm `target_preview=1` and the existing pinned checks.
