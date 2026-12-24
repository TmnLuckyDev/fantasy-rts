# AI-396 Calm ground and soft fog edge

## Checkpoint 2026-12-24 (In Progress, computer shutting down)

Branch `c/ai-396-ground-fog`, worktree `.tmp/ai-396`. Presentation only; no simulation file changed.

Done:
- `FirstMatchSoftFog` in `FirstMatchTerrainArt.cs` (painted art only; `?art=classic` keeps `FirstMatchFogArt`): 4 samples per cell, soft rounded edge, painted mist on unexplored land, repaints only cells near a change, uploads only when the grid changed.
- Calmer painted ground (same file). No new texture or asset (all procedural), so no provenance row.
- `soft_fog=1` fixture (`FirstMatchFixtureVerifier.SoftFog.cs`): **never compiled or run in Unity**.

Evidence so far (dotnet harness compiling the real painter with Unity stubs; desktop, not Unity or phone):
- Contact sheet `.tmp/ai-396-shots/ground-variants.png`: left two columns variant A (olive sage, chosen), right two variant B (cool moss). A keeps walkable grass clearly lighter than forest floor; in B green units and trees merge more with the ground.
- Full fog paint: about 15 to 60 ms (start of match only). Step of three sight circles on Twinmere: 1.4 to 1.7 ms, old painter 1.0 to 1.3 ms.
- Ground paint time about the same in both variants (not compared with the old painter).
- Fog texture on the largest map (160x88): 480x264 before, 640x352 now; estimated +1.4 MiB over GPU, managed and native copies, plus 225 KB grain bytes (about 1.6 MiB, under 2 MiB). Not measured in a player.
- Before screenshots (build feab14dd, 412x915, all zoom levels, Ashford, Twinmere, Pinewatch): `.tmp/ai-396-shots/before-*.png` (script `shots.mjs`). Not yet reviewed.

Not done: Quantum bootstrap (was still waiting for a Unity slot; stopped), full fixture and pin diff, Web build, after screenshots, phone CPU measurement.

Exact next action: in `.tmp/ai-396` run `unity/QuantumSim/Tools/bootstrap.ps1 -SkipParity -SdkPackage "c:\projects\Ash and Iron\.tmp\quantum sdk\Photon-Quantum-3.1.0-Stable-2313.unitypackage"` (with fewer than 2 Unity processes), then the full fixture through `.tmp/unity-run.sh` and commit the new `.meta`.
