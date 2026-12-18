# AI-249: A/B gate of the view seam. The oracle adapter (OracleRunner --view=) and the Quantum adapter (QuantumMatchView through QuantumCommandSinks, FrameEmulator in a
# batch Unity, no AppId) play the same AI-221 scripts; the canonical MatchViewText line of every tick (tick 0 and after each step: units, buildings, bank, population,
# outcome, FX events) must be byte-equal. Exit 0 only when every script is equal.
#   powershell -File unity/QuantumSim/Tools/view-ab.ps1 [-Out <dir>] [-Scripts p1-economy-first-land,p1-combat-first-land]
param([string]$Out = '', [string[]]$Scripts = @('p1-economy-first-land', 'p1-combat-first-land'))
$ErrorActionPreference = 'Stop'
$proj = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$uproj = (Resolve-Path (Join-Path $proj '..')).Path   # the Unity project (the Quantum sim lives in it since AI-250b)
$unity = if ($env:ASHIRON_UNITY) { $env:ASHIRON_UNITY } else { 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' }
if (-not $Out) { $Out = Join-Path $proj 'Logs\view-ab' }
New-Item -ItemType Directory -Force $Out | Out-Null
$runner = Join-Path $proj 'Tools\OracleRunner'
dotnet build -c Release $runner -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host 'VIEW_AB_FAILED oracle build'; exit 1 }
$dll = Get-ChildItem (Join-Path $runner 'bin\Release') -Recurse -Filter OracleRunner.dll | Select-Object -First 1
$in = @(); $quantum = @()
foreach ($n in $Scripts) {
    $script = Join-Path $proj "Parity\$n.replay"
    dotnet $dll.FullName $script (Join-Path $Out "$n.oracle.jsonl") --computer=off "--view=$(Join-Path $Out "$n.oracle.view")" | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host "VIEW_AB_FAILED oracle run $n"; exit 1 }
    $in += $script; $quantum += (Join-Path $Out "$n.quantum.view")
}
$log = Join-Path $Out 'quantum-unity.log'
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList @('-batchmode', '-nographics', '-projectPath', "`"$uproj`"", '-executeMethod', 'AshAndIron.QuantumSpike.Editor.ViewSeamGate.Run', '-viewScript', "`"$($in -join ',')`"", '-viewOut', "`"$($quantum -join ',')`"", '-logFile', "`"$log`"")
Select-String -Path $log -Pattern 'AI249_VIEW' | ForEach-Object { $_.Line }
if ($p.ExitCode -ne 0) { Write-Host "VIEW_AB_FAILED unity exit $($p.ExitCode)"; exit 1 }
$bad = 0
foreach ($n in $Scripts) {
    $a = [IO.File]::ReadAllLines((Join-Path $Out "$n.oracle.view")); $b = [IO.File]::ReadAllLines((Join-Path $Out "$n.quantum.view"))
    $diff = 0; $first = -1
    for ($i = 0; $i -lt [Math]::Max($a.Length, $b.Length); $i++) { if ($i -ge $a.Length -or $i -ge $b.Length -or $a[$i] -ne $b[$i]) { $diff++; if ($first -lt 0) { $first = $i } } }
    $events = 0; foreach ($l in $a) { $k = $l.IndexOf(' | E'); if ($k -ge 0 -and $l.Length -gt $k + 4) { $events++ } }
    if ($diff -gt 0) { Write-Host "VIEW_AB_DIFFERENT $n lines=$($a.Length)/$($b.Length) differing=$diff first=$first"; $bad++ } else { Write-Host "VIEW_AB_EQUAL $n lines=$($a.Length) differing=0 ticksWithEvents=$events" }
}
if ($bad -gt 0) { exit 1 }
Write-Host "VIEW_AB_OK scripts=$($Scripts.Count)"; exit 0
