# AI-231: idempotent fresh-checkout setup of the Quantum sim in the main Unity project (unity/; since AI-250b the tools stay in unity/QuantumSim/Tools). Needs no AppId and never reads one.
#   powershell -File unity/QuantumSim/Tools/bootstrap.ps1 [-SkipParity] [-ForceCodegen] [-SdkPackage <path to the unitypackage>]
# Order (architecture doc section 1): (a) import the SDK, (b) install the Quantum user files, (c) codegen of the .qtn with every sim .cs stashed
# (they do not compile before the generated types exist; the codegen method never exits, so a watchdog stops Unity), (d) restore the sources and
# the tracked registration files, (e) ConfigureSim (20 Hz, rollback 20, checksum 20, input delay 20) which also compiles the whole project.
# Bootstrap runs no parity check. The check of the live simulation (WorldSim) is Tools/world-parity.ps1; run it after a rules change (AI-414).
# -SkipParity is accepted and does nothing: older instructions still pass it.
# The SDK package comes from -SdkPackage, else $env:ASHIRON_SDK_DIR, else C:\projects\_sdk\, else <repo>\.tmp\quantum sdk\ (only *.unitypackage is listed there).
param([string]$SdkPackage = '', [switch]$SkipParity, [switch]$ForceCodegen, [int]$CodegenTimeoutSec = 900)
$ErrorActionPreference = 'Stop'
$proj = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path   # AI-250b: the Quantum sim lives in the main Unity project (unity/)
$unity = if ($env:ASHIRON_UNITY) { $env:ASHIRON_UNITY } else { 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' }
$logs = Join-Path $proj 'Logs'; New-Item -ItemType Directory -Force $logs | Out-Null
$stash = Join-Path $logs 'bootstrap-stash'
$editorStash = Join-Path $logs 'bootstrap-game-editor'
$assets = Join-Path $proj 'Assets'
$gameEditor = Join-Path $assets 'AshAndIron\Editor'
$qs = Join-Path $assets 'QuantumSim'
$userSim = Join-Path $assets 'QuantumUser\Simulation'
$regs = @('CommandSetup.User.cs', 'SystemSetup.User.cs')
function Say($m) { Write-Host ("[bootstrap] " + $m) }

function Invoke-Unity([string]$Name, [string[]]$UnityArgs, [int]$TimeoutSec, [string]$Marker = '', [switch]$KillOnMarker, [string[]]$DoneFiles = @(), [int]$SettleSec = 30) {
    $log = Join-Path $logs ("bootstrap-$Name.log"); if (Test-Path $log) { Remove-Item $log -Force }
    $a = @('-batchmode', '-nographics', '-projectPath', "`"$proj`"") + $UnityArgs + @('-logFile', "`"$log`"")
    $p = Start-Process -FilePath $unity -ArgumentList $a -PassThru
    $t0 = Get-Date; $hit = $false; $doneByFiles = $false
    while (-not $p.HasExited) {
        Start-Sleep -Seconds 3
        if ($DoneFiles.Count -gt 0 -and -not ($DoneFiles | Where-Object { -not (Test-Path $_) })) { Start-Sleep -Seconds $SettleSec; if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }; $hit = $true; $doneByFiles = $true; break }
        if ($Marker -and (Test-Path $log) -and (Select-String -Path $log -Pattern $Marker -SimpleMatch -Quiet)) { $hit = $true; if ($KillOnMarker) { Start-Sleep -Seconds 5; if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }; break } }
        if (((Get-Date) - $t0).TotalSeconds -gt $TimeoutSec) { Stop-Process -Id $p.Id -Force; throw "unity step $Name timed out after $TimeoutSec s (log $log)" }
    }
    $p.WaitForExit()
    if (-not $KillOnMarker -and -not $doneByFiles -and $p.ExitCode -ne 0) { throw "unity step $Name exit code $($p.ExitCode) (log $log)" }
    if ($Marker -and -not $hit -and -not $doneByFiles -and -not (Select-String -Path $log -Pattern $Marker -SimpleMatch -Quiet)) { throw "unity step ${Name}: marker '$Marker' not found (log $log)" }
    Say "$Name ok ($([int]((Get-Date) - $t0).TotalSeconds) s)"
}

# ---- stash helpers: files move together with their .meta; a leftover stash from an interrupted run is restored first
function Stash-Files([string[]]$Files) {
    foreach ($f in $Files) {
        $rel = $f.Substring($proj.Length + 1); $dst = Join-Path $stash $rel
        New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
        Move-Item $f $dst -Force; if (Test-Path "$f.meta") { Move-Item "$f.meta" "$dst.meta" -Force }
    }
}
function Restore-Stash {
    if (-not (Test-Path $stash)) { return }
    Get-ChildItem $stash -Recurse -File | ForEach-Object {
        $rel = $_.FullName.Substring($stash.Length + 1); $dst = Join-Path $proj $rel
        New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null; Move-Item $_.FullName $dst -Force
    }
    Remove-Item $stash -Recurse -Force
}
function Restore-GameEditor {
    if (Test-Path $editorStash) { Move-Item -LiteralPath $editorStash -Destination $gameEditor }
    if (Test-Path "$editorStash.meta") { Move-Item -LiteralPath "$editorStash.meta" -Destination "$gameEditor.meta" }
}
$stockCommand = "namespace Quantum`n{`n    using System.Collections.Generic;`n    using Photon.Deterministic;`n    public static partial class DeterministicCommandSetup`n    {`n        static partial void AddCommandFactoriesUser(ICollection<IDeterministicCommandFactory> factories, RuntimeConfig gameConfig, SimulationConfig simulationConfig) { }`n    }`n}`n"
$stockSystem = "namespace Quantum`n{`n    using System.Collections.Generic;`n    public static partial class DeterministicSystemSetup`n    {`n        static partial void AddSystemsUser(ICollection<SystemBase> systems, RuntimeConfig gameConfig, SimulationConfig simulationConfig, SystemsConfig systemsConfig) { }`n    }`n}`n"

Restore-Stash
Restore-GameEditor
$hidden = Join-Path $assets 'QuantumSim~'; $hiddenMeta = Join-Path $assets 'QuantumSim.meta~'
if ((Test-Path $hidden) -and -not (Test-Path $qs)) { Move-Item $hidden $qs; if (Test-Path $hiddenMeta) { Move-Item $hiddenMeta (Join-Path $assets 'QuantumSim.meta') } }

try {
    # Game editor fixtures can reference Quantum types that import and codegen temporarily hide.
    Move-Item -LiteralPath $gameEditor -Destination $editorStash
    Move-Item -LiteralPath "$gameEditor.meta" -Destination "$editorStash.meta"
    # (a) SDK import. Everything under Assets/QuantumSim is hidden: it cannot compile before the SDK exists.
    if (-not (Test-Path (Join-Path $assets 'Photon\Quantum'))) {
        if (-not $SdkPackage) {
            $dirs = @($env:ASHIRON_SDK_DIR, 'C:\projects\_sdk', (Join-Path $proj '..\..\..\.tmp\quantum sdk'), (Join-Path $proj '..\.tmp\quantum sdk')) | Where-Object { $_ -and (Test-Path $_) }
            foreach ($d in $dirs) { $f = Get-ChildItem -Path $d -Filter '*.unitypackage' -File -ErrorAction SilentlyContinue | Select-Object -First 1; if ($f) { $SdkPackage = $f.FullName; break } }
        }
        if (-not $SdkPackage -or -not (Test-Path $SdkPackage)) { throw 'no SDK unitypackage found: pass -SdkPackage or set ASHIRON_SDK_DIR' }
        Say "import SDK ($(Split-Path $SdkPackage -Leaf))"
        Move-Item $qs $hidden; if (Test-Path "$qs.meta") { Move-Item "$qs.meta" $hiddenMeta }
        Stash-Files @($regs | ForEach-Object { Join-Path $userSim $_ } | Where-Object { Test-Path $_ })  # our registration files reference types the SDK has not provided yet
        try { Invoke-Unity 'import' @('-executeMethod', 'AshAndIron.QuantumBootstrap.SdkImport.Run', '-sdkPackage', "`"$SdkPackage`"") 1800 'SPIKE_IMPORT_DONE' }
        finally { Move-Item $hidden $qs; if (Test-Path $hiddenMeta) { Move-Item $hiddenMeta "$qs.meta" }; Restore-Stash }
    } else { Say 'SDK already imported' }

    # (b) + (c): user files and codegen, with all QuantumSim sources and our registration files stashed
    $core = Join-Path $userSim 'Generated\Quantum.CodeGen.Core.cs'
    $needInstall = -not (Test-Path (Join-Path $userSim 'Frame.User.cs'))
    $needCodegen = $ForceCodegen -or -not ((Test-Path $core) -and (Select-String -Path $core -Pattern 'SliceUnit' -SimpleMatch -Quiet))
    if ($needInstall -or $needCodegen) {
        $tracked = @{}; foreach ($r in $regs) { $p = Join-Path $userSim $r; if (Test-Path $p) { $tracked[$r] = [IO.File]::ReadAllBytes($p); Remove-Item $p -Force; if (Test-Path "$p.meta") { Remove-Item "$p.meta" -Force } } }
        Stash-Files (Get-ChildItem $qs -Recurse -Filter '*.cs' -File | ForEach-Object FullName)
        try {
            if ($needInstall) { Say 'install Quantum user files'; # the install method does not exit once the SDK is imported in a fresh project (it queues a recompile), so the watchdog stops Unity when its output exists
                Invoke-Unity 'install' @('-executeMethod', 'Quantum.Editor.QuantumEditorHubWindow.InstallAllUserFiles') 1800 -DoneFiles @((Join-Path $userSim 'SystemSetup.User.cs'), (Join-Path $userSim 'Generated\Quantum.CodeGen.Core.cs'), (Join-Path $userSim 'Frame.User.cs')) }
            foreach ($r in $regs) { $p = Join-Path $userSim $r; if (-not (Test-Path $p)) { [IO.File]::WriteAllText($p, $(if ($r -like 'Command*') { $stockCommand } else { $stockSystem })) } }
            if ($needCodegen) {
                Say 'codegen .qtn (watchdog stops Unity after the Finished Qtn CodeGen log line)'
                Invoke-Unity 'codegen' @('-executeMethod', 'Quantum.Editor.QuantumCodeGenQtn.Run') $CodegenTimeoutSec 'Finished Qtn CodeGen' -KillOnMarker
            }
        } finally {
            Restore-Stash
            foreach ($r in $regs) { if ($tracked.ContainsKey($r)) { [IO.File]::WriteAllBytes((Join-Path $userSim $r), $tracked[$r]) } }
        }
        if (-not (Select-String -Path $core -Pattern 'SliceUnit' -SimpleMatch -Quiet)) { throw 'codegen did not produce SliceUnit' }
    } else { Say 'user files and codegen already present' }

    # (e) simulation config; this launch also compiles the full project with the restored sources
    Restore-GameEditor
    Say 'ConfigureSim'
    Invoke-Unity 'configure' @('-executeMethod', 'AshAndIron.QuantumSpike.Editor.SpikeSetup.ConfigureSim', '-configureSimOnly') 1800 'SPIKE_SIM_CONFIG'
} finally { Restore-Stash; Restore-GameEditor }

Say 'no parity check here; after a rules change run unity/QuantumSim/Tools/world-parity.ps1'
Say 'BOOTSTRAP_OK'
