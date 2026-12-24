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
$statsArgs = @(); $statsFlag = '0'
if (($Areas -split ',') -contains 'stats') { $statsArgs = @('--stats'); $statsFlag = '1' }
$in = @(); $quantum = @()
foreach ($s in $scripts) {
    $name = $s.BaseName
    dotnet $dll.FullName $s.FullName (Join-Path $Out "$name.oracle.jsonl") --computer=off @statsArgs | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host "WORLD_PARITY_FAILED oracle run $name"; exit 1 }
    $in += $s.FullName; $quantum += (Join-Path $Out "$name.quantum.jsonl")
}
# AI-296: a file left by an earlier run must never stand in for this run's Quantum output.
$quantum | Where-Object { Test-Path $_ } | Remove-Item -Force
$log = Join-Path $Out 'quantum-unity.log'
$p = Start-Process -FilePath $unity -PassThru -WindowStyle Hidden -ArgumentList @('-batchmode', '-nographics', '-projectPath', "`"$uproj`"", '-executeMethod', 'AshAndIron.QuantumSpike.Editor.WorldParity.Run', '-parityScript', "`"$($in -join ',')`"", '-parityOut', "`"$($quantum -join ',')`"", '-parityStats', $statsFlag, '-logFile', "`"$log`"")
# -Wait also waits for processes Unity leaves behind (a compiler server held it for an hour on 2026-12-24). The handle is read first so that ExitCode works.
$null = $p.Handle; $p.WaitForExit()
if ($p.ExitCode -ne 0) { Write-Host "WORLD_PARITY_FAILED unity exit $($p.ExitCode)"; exit 1 }
$missing = @($quantum | Where-Object { -not (Test-Path $_) })
if ($missing.Count -gt 0) { Write-Host "WORLD_PARITY_FAILED missing Quantum output: $($missing -join ', ') (log $log)"; exit 1 }
# AI-296: a compare that ends without a PARITY_ verdict did not compare anything (AI-303 saw 32 silent non-zero exits). It is retried once and
# reported with its exit code and stderr as an error, never as a difference. A real difference has a verdict and is not retried.
function Invoke-Compare($name) {
    $ErrorActionPreference = 'Continue'   # Windows PowerShell 5.1 turns redirected native stderr into a terminating error under Stop
    $out = @(node (Join-Path $proj 'Tools\compare-summary.mjs') (Join-Path $Out "$name.oracle.jsonl") (Join-Path $Out "$name.quantum.jsonl") "--areas=$Areas" 2>&1 | ForEach-Object { "$_" })
    return @{ Exit = $LASTEXITCODE; Text = ($out -join ' | '); Verdict = [bool]($out -match 'PARITY_(EQUAL|DIFFERENCES)') }
}
$bad = 0; $broken = 0
foreach ($s in $scripts) {
    $name = $s.BaseName
    $r = Invoke-Compare $name
    if (-not $r.Verdict) { Write-Host "$name compare gave no verdict (exit $($r.Exit)) $($r.Text); retrying"; Start-Sleep -Seconds 5; $r = Invoke-Compare $name }
    Write-Host "$name $($r.Text)"
    if (-not $r.Verdict) { Write-Host "$name COMPARE_ERROR exit=$($r.Exit)"; $broken++ } elseif ($r.Exit -ne 0) { $bad++ }
}
if ($broken -gt 0) { Write-Host "WORLD_PARITY_FAILED compare did not run for $broken scripts (differences in $bad)"; exit 1 }
if ($bad -gt 0) { Write-Host "WORLD_PARITY_DIFFERENCES scripts=$bad"; exit 1 }
Write-Host "WORLD_PARITY_OK scripts=$($scripts.Count) areas=$Areas"; exit 0
