# AI-246: run after bootstrap, using Unity batch mode on Windows. The record and replay are separate processes.
param([string]$Out = '')
$ErrorActionPreference = 'Stop'

$toolsProject = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = (Resolve-Path (Join-Path $toolsProject '..')).Path
$unity = if ($env:ASHIRON_UNITY) { $env:ASHIRON_UNITY } else { 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' }
if (-not $Out) { $Out = Join-Path $project 'Logs\replay-gate' }
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path -LiteralPath $Out).Path

function Invoke-Replay([string]$Mode, [string[]]$Arguments) {
    $log = Join-Path $Out "$Mode.log"
    $method = "AshAndIron.QuantumSpike.Editor.QuantumReplay.$Mode"
    $argumentsForUnity = @('-batchmode', '-nographics', '-projectPath', "`"$project`"", '-executeMethod', $method, '-logFile', "`"$log`"") + $Arguments
    $process = Start-Process -FilePath $unity -ArgumentList $argumentsForUnity -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0) { throw "AI246 $Mode exited $($process.ExitCode). See $log" }
    $marker = Select-String -LiteralPath $log -Pattern '^AI246_REPLAY_DONE ' | ForEach-Object Line
    if (-not $marker) { throw "AI246 marker missing. See $log" }
    Write-Host ($marker -join [Environment]::NewLine)
}

$script = Join-Path $toolsProject 'Parity\p1-economy-first-land.replay'
$recording = Join-Path $Out 'recording.replay'
$expected = Join-Path $Out 'recording.checksums'
$actual = Join-Path $Out 'replay.checksums'
$tampered = Join-Path $Out 'tampered.replay'
$tamperedChecks = Join-Path $Out 'tampered.checksums'
Invoke-Replay 'Record' @('-replayInput', "`"$script`"", '-replayRecording', "`"$recording`"", '-replayChecksum', "`"$expected`"")

# A logged Move order changes destination by one tile. It remains a valid order for the same seat.
$text = [System.IO.File]::ReadAllText($recording)
$move = '(?m)^cmd 300 0 Issue 2 10 10 0 0 0 Move$'
if ([regex]::Matches($text, $move).Count -ne 1) { throw 'AI246 expected one recorded Move at command tick 300' }
[System.IO.File]::WriteAllText($tampered, [regex]::Replace($text, $move, 'cmd 300 0 Issue 2 11 10 0 0 0 Move'))
Invoke-Replay 'Play' @('-replayInput', "`"$recording`"", '-replayChecksum', "`"$actual`"", '-replayInput', "`"$tampered`"", '-replayChecksum', "`"$tamperedChecks`"")

$compare = Join-Path $PSScriptRoot 'compare-replay-checksums.mjs'
node $compare $expected $actual
if ($LASTEXITCODE -ne 0) { throw 'AI246 record and replay differ' }
$divergence = node $compare $expected $tamperedChecks
$status = $LASTEXITCODE
Write-Host ($divergence -join [Environment]::NewLine)
if ($status -ne 1 -or $divergence[0] -notmatch '^REPLAY_DIVERGENCE tick=301 commandTick=300 components=(?:[^ ,]+,)*WorldUnit(?:,[^ ,]+)* ') {
    throw 'AI246 tampered order did not diverge first in WorldUnit on the expected tick'
}
Write-Host 'AI246_REPLAY_GATE_OK'
