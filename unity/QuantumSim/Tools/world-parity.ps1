# AI-237: P1 economy parity, oracle (dotnet OracleRunner) against Quantum (FrameEmulator in a batch Unity, no session, no AppId).
# Plays every Parity/p1-*.replay on both sides and compares the economy areas at tolerance 0 with compare-summary.mjs.
#   powershell -File unity/QuantumSim/Tools/world-parity.ps1 [-Out <dir>] [-Areas match,units,bank,buildings]
# Exit 0 only when every script is PARITY_EQUAL (or each diff is registered in Parity/README.md, which this script does not read: a register entry needs a flag).
param([string]$Out = '', [string]$Areas = 'match,units,bank,buildings')
$ErrorActionPreference = 'Stop'
$proj = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$uproj = (Resolve-Path (Join-Path $proj '..')).Path   # the Unity project (the Quantum sim lives in it since AI-250b)
$unity = if ($env:ASHIRON_UNITY) { $env:ASHIRON_UNITY } else { 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' }
if (-not $Out) { $Out = Join-Path $proj 'Logs\world-parity' }
New-Item -ItemType Directory -Force $Out | Out-Null
$runner = Join-Path $proj 'Tools\OracleRunner'
dotnet build -c Release $runner -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host 'WORLD_PARITY_FAILED oracle build'; exit 1 }
$dll = Get-ChildItem (Join-Path $runner 'bin\Release') -Recurse -Filter OracleRunner.dll | Select-Object -First 1
$scripts = Get-ChildItem (Join-Path $proj 'Parity') -Filter 'p1-*.replay' | Sort-Object Name
# AI-366 guard: a Train/Build kind that no longer exists would be rejected on both sides and still compare equal.
node (Join-Path $proj 'Tools\check-replay-kinds.mjs') (Join-Path $uproj 'Assets\AshAndIron\Data\rules-export.json') ($scripts | ForEach-Object { $_.FullName })
if ($LASTEXITCODE -ne 0) { Write-Host 'WORLD_PARITY_FAILED unknown Train/Build kind in a replay'; exit 1 }
$in = @(); $quantum = @()
foreach ($s in $scripts) {
    $name = $s.BaseName
    dotnet $dll.FullName $s.FullName (Join-Path $Out "$name.oracle.jsonl") --computer=off | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host "WORLD_PARITY_FAILED oracle run $name"; exit 1 }
    $in += $s.FullName; $quantum += (Join-Path $Out "$name.quantum.jsonl")
}
$log = Join-Path $Out 'quantum-unity.log'
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList @('-batchmode', '-nographics', '-projectPath', "`"$uproj`"", '-executeMethod', 'AshAndIron.QuantumSpike.Editor.WorldParity.Run', '-parityScript', "`"$($in -join ',')`"", '-parityOut', "`"$($quantum -join ',')`"", '-logFile', "`"$log`"")
if ($p.ExitCode -ne 0) { Write-Host "WORLD_PARITY_FAILED unity exit $($p.ExitCode)"; exit 1 }
$bad = 0
foreach ($s in $scripts) {
    $name = $s.BaseName
    $line = node (Join-Path $proj 'Tools\compare-summary.mjs') (Join-Path $Out "$name.oracle.jsonl") (Join-Path $Out "$name.quantum.jsonl") "--areas=$Areas"
    Write-Host "$name $line"
    if ($LASTEXITCODE -ne 0) { $bad++ }
}
if ($bad -gt 0) { Write-Host "WORLD_PARITY_DIFFERENCES scripts=$bad"; exit 1 }
Write-Host "WORLD_PARITY_OK scripts=$($scripts.Count) areas=$Areas"; exit 0
