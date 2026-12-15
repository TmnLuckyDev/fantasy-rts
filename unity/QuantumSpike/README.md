# QuantumSpike (AI-218, Q-1)

Separate Unity project (Unity 6000.6.5f1) for the Photon Quantum 3 spike. It does not touch the main `unity/` project.
Plan: `docs/team/ai-215-quantum3-plan.md`, section 5.

Not committed (ignored): the SDK (`Assets/Photon/`), the Quantum user files the SDK installs (`Assets/QuantumUser/`, including the
`PhotonServerSettings` asset that holds the AppId), `Library/`, `Builds/`, logs.

## Local setup
1. Put the SDK package `Photon-Quantum-3.1.0-Stable-2313.unitypackage` outside the repo. Put the Quantum AppId (one line) in
   `C:\projects\_sdk\quantum-appid.txt`. Never paste the AppId anywhere in the repo.
2. Packages: `Packages/manifest.json` already lists `com.unity.sharp-zip-lib` and `com.unity.ugui`.
3. Import (batchmode; `Unity.exe` returns at once from PowerShell, so use `Start-Process -Wait`; do not pass `-quit`):
   `-executeMethod AshAndIron.QuantumSpike.Editor.SpikeSetup.ImportSdk -sdkPackage <path to unitypackage>`
4. Install the user files (one-time, a few minutes): `-executeMethod Quantum.Editor.QuantumEditorHubWindow.InstallAllUserFiles`
5. Build the Windows player (also writes the AppId into the ignored settings asset, region eu):
   `-executeMethod AshAndIron.QuantumSpike.Editor.SpikeBuild.BuildWindows` -> `Builds/Win/QuantumSpike.exe`

## Run two clients
```
QuantumSpike.exe -batchmode -nographics -spikeRoom <room> -spikeSeconds 330 -spikeLog <fileA> -logFile <playerA.log>
QuantumSpike.exe -batchmode -nographics -spikeRoom <room> -spikeSeconds 330 -spikeLog <fileB> -logFile <playerB.log>
```
Each client joins the room on the Photon cloud (EU), runs the empty sim, logs `TICK` lines (verified/predicted frame) and every
`CHECKSUM` / `CHECKSUM_ERROR`, then exits 0 if no checksum error was seen. Compare `CHECKSUM` values across the two logs.

## Q-2 sim slice (AI-224)
Sim code: `Assets/Spike/Simulation/` (assembly `Quantum.Simulation` through its own `asmref`): `Slice.qtn` (component `SliceUnit`, global bank/tick),
`SliceSim.cs` (rules port), `SliceSystem.cs`, `SliceCommand.cs` (the `DeterministicCommand`), `SliceSummary.cs`, and `SliceTables.g.cs` (generated).
The two registration files `Assets/QuantumUser/Simulation/CommandSetup.User.cs` and `SystemSetup.User.cs` are tracked (see `.gitignore`); the rest of `QuantumUser` is not.
- Rules import: `node unity/QuantumSpike/Tools/import-rules.mjs` reads `unity/Assets/AshAndIron/Data/rules-export.json` (and `Parity/slice-extras.txt`) and writes
  `SliceTables.g.cs`; `--check` reports a stale file. Re-run after any table change.
- 20 Hz: `SpikeSetup.ConfigureSim` (called by `BuildWindows`) sets the git-ignored `SessionConfig.asset`: `UpdateFPS 20`, `RollbackWindow 20`, `ChecksumInterval 20`, `InputDelayMax 20`.
- Codegen on a fresh checkout: the `.qtn` types must exist before the slice sources compile. Move `Assets/Spike/Simulation/Slice*.cs` and `Assets/Spike/Editor/SliceParity.cs`
  aside once, run `Start-Process Unity.exe -batchmode -nographics -projectPath ... -executeMethod Quantum.Editor.QuantumCodeGenQtn.Run -logFile ...` (it does not exit; stop the process after the
  `Generated/Quantum.CodeGen.Core.cs` line), move the files back.
- Parity: oracle `dotnet build -c Release Tools/OracleRunner` then `OracleRunner.dll Parity/slice-script.txt Parity/slice-extras.txt oracle.txt` (the oracle sources are linked read-only);
  Quantum `-executeMethod AshAndIron.QuantumSpike.Editor.SliceParity.Run -parityScript Parity/slice-script.txt -parityOut quantum.txt` (FrameEmulator, no session);
  compare `node Tools/compare-summary.mjs oracle.txt quantum.txt --defend-as-idle`.
- Cloud: add `-spikeSlice 1` to the two client command lines; each client plays its team (seat = player slot) and logs `SLICE` lines.
