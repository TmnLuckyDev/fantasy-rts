# AI-238. Compare build and economy replays against the Oracle with queues included.
param([string]$Out = '')
$ErrorActionPreference = 'Stop'
$proj = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$uproj = (Resolve-Path (Join-Path $proj '..')).Path
$unity = if ($env:ASHIRON_UNITY) { $env:ASHIRON_UNITY } else { 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' }
if (-not $Out) { $Out = Join-Path $proj 'Logs\build-parity' }
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$runner = Join-Path $proj 'Tools\OracleRunner'
dotnet build -c Release $runner -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'OracleRunner build failed' }
$dll = Get-ChildItem (Join-Path $runner 'bin\Release') -Recurse -Filter OracleRunner.dll | Select-Object -First 1
$scripts = Get-ChildItem (Join-Path $proj 'Parity') -Filter 'p1-*.replay' |
    Where-Object { $_.BaseName -match '^p1-(build|economy)-' } | Sort-Object Name
$inputs = @()
$outputs = @()
foreach ($script in $scripts) {
    dotnet $dll.FullName $script.FullName (Join-Path $Out "$($script.BaseName).oracle.jsonl") --computer=off
    if ($LASTEXITCODE -ne 0) { throw "OracleRunner failed on $($script.Name)" }
    $inputs += $script.FullName
    $outputs += Join-Path $Out "$($script.BaseName).quantum.jsonl"
}
$log = Join-Path $Out 'quantum-unity.log'
$quote = [char]34
$p = Start-Process -FilePath $unity -Wait -PassThru -WindowStyle Hidden -ArgumentList @(
    '-batchmode', '-nographics', '-projectPath', "$quote$uproj$quote",
    '-executeMethod', 'AshAndIron.QuantumSpike.Editor.WorldParity.Run',
    '-parityScript', "$quote$($inputs -join ',')$quote", '-parityOut', "$quote$($outputs -join ',')$quote", '-logFile', "$quote$log$quote")
if ($p.ExitCode -ne 0) { throw "Unity exited $($p.ExitCode). See $log" }
$failed = 0
foreach ($script in $scripts) {
    $name = $script.BaseName
    $result = node (Join-Path $proj 'Tools\compare-summary.mjs') (Join-Path $Out "$name.oracle.jsonl") (Join-Path $Out "$name.quantum.jsonl") '--areas=match,units,bank,queues,buildings'
    if ($LASTEXITCODE -ne 0) { $failed++ }
    Write-Host "$name $result"
}
if ($failed -gt 0) { throw "$failed scripts diverged. See $Out" }
Write-Host "AI238_BUILD_PARITY_OK scripts=$($scripts.Count)"
