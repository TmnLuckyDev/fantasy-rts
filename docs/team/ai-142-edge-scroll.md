# AI-142 Mouse edge scrolling

**Status** Implemented in `7371cae8` on `codex/ai-142-edge-scroll`, based on local `int/batch6` at `fc59cf27`. Owner is Codex. The card has no assignment dependencies. Unity acceptance is pending.

**Behavior** A mouse held within 12 pixels of the focused window edge pans after 200 ms. WebGL measures the band in CSS pixels and uses browser pointer events to identify the mouse and detect canvas exit. The native path uses Unity mouse input and waits for fresh mouse movement after touch. The delay resets on edge changes, focus loss, UI hover, and gestures. Edge scrolling is suspended throughout building placement to keep the silhouette stable. The mouse switch is under **Match Settings → Comfort** and saves immediately on the device. It defaults to on.

**Camera** Mouse dragging and arrow keys already use `Pan`. The minimap uses `MiniPan` and `LitSpot` for direct jumps. Edge scrolling uses `Pan` and the existing end-of-frame map and explored-land clamps. Fog and exploration state are read by those clamps.

**Files** `FirstMatchRuntime.EdgeScroll.cs` contains the pure decision function and runtime wiring, with changes in `FirstMatchRuntime.cs` and `FirstMatchCardTouch.jslib`. `FirstMatchComfort.cs` and `FirstMatchFlow.Comfort.cs` provide the switch. `FirstMatchFixtureVerifier.EdgeScroll.cs` adds the fixture, registered in `FirstMatchFixtureVerifier.cs`. The two new C# files have unique 32-character Unity GUIDs.

**Evidence** On Windows, a focused .NET 5 harness with Unity API shims compiled the native and WebGL branches and ran the new fixture with `edgeScroll=1`. Node passed WebGL pointer checks for touch, pen, compatibility mouse events, exit, blur, canvas bounds, overlays, and listener cleanup. Git whitespace and GUID checks passed. The local quota script returned no usage data.

**Still to verify** Unity `6000.6.5f1` editor fixture and pinned output, then live mouse, touch and fog-boundary behavior on Windows standalone and WebGL.

**Next action** The coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` on `7371cae8` and checks for `edgeScroll=1` and unchanged pinned output.
