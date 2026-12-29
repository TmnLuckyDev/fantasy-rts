param(
    [ValidateSet('arena','matches','choices')][string]$Mode = 'arena',
    [string]$Variants = '0,10,15,20',
    [string]$Shard = '0/1'
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    New-Item obj -ItemType Directory -Force | Out-Null
    $simulation = Get-Content ../../../Assets/AshAndIron/Simulation/FirstMatchSimulation.cs -Raw
    $statement = 'AshAndIron.QuantumData.SoldierCounters.Adjust((int?)FirstMatchRaces.RoleOf(attacker) ?? -1, (int?)FirstMatchRaces.RoleOf(target) ?? -1, damage);'
    if ([regex]::Matches($simulation, [regex]::Escape($statement)).Count -ne 1) {
        throw 'Expected exactly one counter damage binding.'
    }
    $simulation.Replace($statement, 'global::CounterLab.Adjust(attacker, target, damage);') |
        Set-Content obj/FirstMatchSimulation.cs -Encoding utf8
    dotnet build -c Release -m:1 -o obj/run -p:UseSharedCompilation=false --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Counter lab build failed.' }
    dotnet obj/run/CounterLab.dll $Mode $Variants $Shard
    if ($LASTEXITCODE -ne 0) { throw 'Counter lab failed.' }
}
finally { Pop-Location }
