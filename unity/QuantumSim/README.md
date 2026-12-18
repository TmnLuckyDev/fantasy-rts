# QuantumSim (AI-231; was QuantumSpike, AI-218)

AI-250b: the Quantum sim now lives in the MAIN Unity project (`unity/Assets/QuantumSim`, `unity/Assets/QuantumBootstrap`, the two registration files in `unity/Assets/QuantumUser/Simulation`, `unity/ProjectSettings/QuantumCodeGenQtnSettings.json`). This folder keeps only the tools (`Tools/`, all `-projectPath` calls target `unity/`), `Parity/`, `NavCore/` and the dotnet checks; there is no separate Unity project any more. Paths below that start with `Assets/` mean `unity/Assets/`.
Photon Quantum 3 sim port for the game. Not committed: the SDK (`unity/Assets/Photon`), its generated user files, `PhotonServerSettings` (AppId), see `unity/.gitignore`.
Plans: `docs/team/ai-230-quantum-port-architecture.md` (layout, parity tiers, cards), `docs/team/ai-215-quantum3-plan.md`.

Not committed (ignored): the SDK (`Assets/Photon/`), the Quantum user files the SDK installs (`Assets/QuantumUser/*`, except the two registration
files `Simulation/CommandSetup.User.cs` and `SystemSetup.User.cs`), `PhotonServerSettings.asset` (holds the AppId), `Library/`, `Builds/`, `Logs/`.
The SDK unitypackage and the AppId live outside the repo (`ASHIRON_SDK_DIR`, default `C:\projects\_sdk\`). Never paste the AppId anywhere in the repo.

## Layout
```
Assets/QuantumSim/          ONE tracked folder: everything that later moves into the main project (AI-250)
  Simulation/               asmref -> Quantum.Simulation; Slice/ = the 30-unit slice (regression for Parity/ai-224.replay)
  Data/                     generated tables (SliceTables.g.cs; RulesTables.g.cs, MapTables.g.cs, TerrainMap.cs moved here from Tools/Data in AI-237), own asmref -> Quantum.Simulation, never hand-edited
  Editor/                   parity, bench, build, setup, local-mode probe entry points (asmdef AshAndIron.QuantumSpike.Editor)
  Harness/                  spike client, scale plan, local-mode probe (asmdef AshAndIron.QuantumSpike; stays in this project)
  View/                     AI-249: QuantumMatchView (Frame -> IMatchView, smoothing, events from verified frames) and QuantumCommandSink (IMatchCommandSink -> OrderCommand); asmdef AshAndIron.QuantumSim.View. The interfaces live once in ../Shared/MatchView (UPM `file:` package in both manifests, also linked by OracleRunner); the oracle adapter is unity/Assets/AshAndIron/View/
Assets/QuantumBootstrap/    SDK import entry (no asmdef: must compile before the SDK exists); stays in this project
Assets/QuantumUser/Simulation/{CommandSetup,SystemSetup}.User.cs   tracked registration files (append-only lines)
Tools/  bootstrap.ps1, parity.ps1, check-hygiene.mjs, import-rules.mjs, web-spike.mjs (AI-231); OracleRunner/, compare-*.mjs, generate-rule-tables.mjs, Data/ (AI-232..234); NavCore tests are in ../NavCore (AI-235); its sources live in Assets/QuantumSim/Simulation/Nav/Core (compiled into Quantum.Simulation, linked by NavCore.csproj; AI-235b)
Tools/view-ab.ps1 (AI-249): A/B of the view seam, oracle adapter against Quantum adapter on the first-land P1 scripts, every tick; ViewSeamGate.Bench = adapter frame time
Parity/ AI-221-format scripts and expected summaries
```

## Fresh checkout (no manual step, no AppId)
```
powershell -File unity/QuantumSim/Tools/bootstrap.ps1      # import SDK, install user files, .qtn codegen, ConfigureSim, slice parity
powershell -File unity/QuantumSim/Tools/parity.ps1         # slice parity alone (oracle on dotnet vs Quantum FrameEmulator, tolerance 0)
node unity/QuantumSim/Tools/check-hygiene.mjs              # before every commit
```
`bootstrap.ps1` is idempotent (steps are skipped when done), takes `-SkipParity`, `-ForceCodegen`, `-SdkPackage`. It hides every sim `.cs` and our two
registration files while the codegen runs (they do not compile before the generated `.qtn` types exist), and a watchdog stops Unity after the
`Finished Qtn CodeGen` line (the codegen method never exits). A fresh Library import takes several minutes and about 1 GB. Each worktree has its own Unity project copy.
Unity from PowerShell: `Start-Process -Wait -PassThru`; do not pass `-quit` to `-executeMethod` entries that exit themselves.

## Local mode (no AppId, no server)
`-executeMethod AshAndIron.QuantumSpike.Editor.LocalModeProbeEntry.Run -localProbe` opens the SDK scene in play mode; its `QuantumRunnerLocalDebug`
starts a `DeterministicGameMode.Local` session, `LocalModeProbe` sends two spawn commands and logs `LOCAL_MODE_OK mode=Local tick=100 units=11 network=False`.

## Rules, 20 Hz, parity
- `node unity/QuantumSim/Tools/import-rules.mjs` reads `unity/Assets/AshAndIron/Data/rules-export.json` (and `Parity/ai-224.extras`) and writes `Assets/QuantumSim/Data/SliceTables.g.cs`; `--check` reports a stale file.
- `SpikeSetup.ConfigureSim` sets the git-ignored `SessionConfig.asset`: `UpdateFPS 20`, `RollbackWindow 20`, `ChecksumInterval 20`, `InputDelayMax 20`.
- Parity commands are inside `Tools/parity.ps1`: oracle `OracleRunner <script> <extras> <out>` (links `unity/Assets/AshAndIron/Simulation/*.cs` read-only), Quantum
  `-executeMethod AshAndIron.QuantumSpike.Editor.SliceParity.Run -parityScript ... -parityOut ...`, then `node Tools/compare-slice-legacy.mjs oracle.txt quantum.txt --defend-as-idle`.

## Cloud run and builds (need the AppId)
`SpikeBuild.BuildWindows` (and the Web/Android variants) read the AppId from `C:\projects\_sdk\quantum-appid.txt` into the ignored settings asset, region eu.
```
QuantumSpike.exe -batchmode -nographics -spikeRoom <room> -spikeSeconds 330 -spikeLog <fileA> -logFile <playerA.log>   # run two clients, add -spikeSlice 1 for the slice
```
Each client logs `TICK`, `CHECKSUM` and `CHECKSUM_ERROR` lines and exits 0 without a checksum error.
