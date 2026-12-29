param(
    [ValidateSet('arena','matches','choices','round2-arena','round2-matches','round2-choices','round2-precision','round2-guards','round2-scripts')][string]$Mode = 'arena',
    [string]$Variants = '0,10,15,20',
    [string]$Shard = '0/1',
    [int]$Panel = 0,
    [int]$Start = 0,
    [int]$Count = 1,
    [string]$Output = 'obj/run',
    [switch]$BuildOnly
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    New-Item obj -ItemType Directory -Force | Out-Null
    $simulation = Get-Content ../../../Assets/AshAndIron/Simulation/FirstMatchSimulation.cs -Raw -Encoding utf8
    $statement = 'AshAndIron.QuantumData.SoldierCounters.Adjust(FirstMatchRaces.RaceIndex(FirstMatchRaces.OwnerRace(attacker)), (int?)FirstMatchRaces.RoleOf(attacker) ?? -1, (int?)FirstMatchRaces.RoleOf(target) ?? -1, damage);'
    if ([regex]::Matches($simulation, [regex]::Escape($statement)).Count -ne 1) {
        throw 'Expected exactly one counter damage binding.'
    }
    $damageLine = 'bool alive = b.hp > 0;' + [Environment]::NewLine + '            b.hp -= damage;'
    $simulation = $simulation -replace '\r?\n', [Environment]::NewLine
    if ([regex]::Matches($simulation, [regex]::Escape($damageLine)).Count -ne 1) {
        throw 'Expected exactly one direct damage observation point.'
    }
    $simulation.Replace($statement, 'global::CounterLab.Adjust(attacker, target, damage);').Replace(
        $damageLine, 'global::CounterLab.RecordHit(team, kind, b, attacker);' + [Environment]::NewLine + '            ' + $damageLine) |
        Set-Content obj/FirstMatchSimulation.cs -Encoding utf8
    dotnet build -c Release -m:1 -o $Output -p:UseSharedCompilation=false --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Counter lab build failed.' }
    if ($BuildOnly) { return }
    dotnet (Join-Path $Output CounterLab.dll) $Mode $Variants $Shard $Panel $Start $Count
    if ($LASTEXITCODE -ne 0) { throw 'Counter lab failed.' }
}
finally { Pop-Location }
