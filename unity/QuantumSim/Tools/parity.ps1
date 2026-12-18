# AI-231: slice parity (the AI-224 legacy text format), oracle (dotnet, no Unity) against Quantum (FrameEmulator in a batch Unity, no session, no AppId).
# Exit 0 only when equal at tolerance 0. Uses the AI-232 OracleRunner three-path legacy mode and Tools/compare-slice-legacy.mjs.
#   powershell -File unity/QuantumSim/Tools/parity.ps1 [-Out <dir>]
param([string]$Out = '')
$ErrorActionPreference = 'Stop'
$proj = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$uproj = (Resolve-Path (Join-Path $proj '..')).Path   # the Unity project (the Quantum sim lives in it since AI-250b)
$unity = if ($env:ASHIRON_UNITY) { $env:ASHIRON_UNITY } else { 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' }
if (-not $Out) { $Out = Join-Path $proj 'Logs\parity' }
New-Item -ItemType Directory -Force $Out | Out-Null
$script = Join-Path $proj 'Parity\ai-224.replay'; $extras = Join-Path $proj 'Parity\ai-224.extras'
$oracle = Join-Path $Out 'oracle.txt'; $quantum = Join-Path $Out 'quantum.txt'; $cmp = Join-Path $Out 'compare.txt'
$runner = Join-Path $proj 'Tools\OracleRunner'
dotnet build -c Release $runner -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host 'PARITY_FAILED oracle build'; exit 1 }
$dll = Get-ChildItem (Join-Path $runner 'bin\Release') -Recurse -Filter OracleRunner.dll | Select-Object -First 1
dotnet $dll.FullName $script $extras $oracle; if ($LASTEXITCODE -ne 0) { Write-Host 'PARITY_FAILED oracle run'; exit 1 }
$log = Join-Path $Out 'quantum-unity.log'
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList @('-batchmode', '-nographics', '-projectPath', "`"$uproj`"", '-executeMethod', 'AshAndIron.QuantumSpike.Editor.SliceParity.Run', '-parityScript', "`"$script`"", '-parityOut', "`"$quantum`"", '-logFile', "`"$log`"")
if ($p.ExitCode -ne 0) { Write-Host "PARITY_FAILED unity exit $($p.ExitCode)"; exit 1 }
node (Join-Path $proj 'Tools\compare-slice-legacy.mjs') $oracle $quantum --defend-as-idle | Tee-Object -FilePath $cmp
if ($LASTEXITCODE -ne 0 -or -not (Select-String -Path $cmp -Pattern 'PARITY_EQUAL' -SimpleMatch -Quiet)) { Write-Host 'PARITY_FAILED compare'; exit 1 }
Write-Host 'PARITY_OK'; exit 0
