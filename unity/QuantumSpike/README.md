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
