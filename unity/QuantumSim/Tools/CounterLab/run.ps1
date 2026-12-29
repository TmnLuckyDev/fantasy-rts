param(
    [ValidateSet('arena','matches')][string]$Mode = 'arena',
    [string]$Variants = '0,10,15,20',
    [string]$Shard = '0/1'
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    New-Item obj -ItemType Directory -Force | Out-Null
    $combat = Get-Content ../../../Assets/AshAndIron/Simulation/FirstMatchCombat.cs -Raw
    $statement = 'targetHitPoints -= damage;'
    if ([regex]::Matches($combat, [regex]::Escape($statement)).Count -ne 1) {
        throw 'Expected exactly one ordinary-hit damage statement.'
    }
    $combat.Replace($statement, "damage = CounterLab.Adjust(attackerKind, targetKind, damage);`n            $statement") |
        Set-Content obj/FirstMatchCombat.cs -Encoding utf8
    dotnet build -c Release -m:1 -p:UseSharedCompilation=false --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Counter lab build failed.' }
    dotnet bin/Release/net5.0/CounterLab.dll $Mode $Variants $Shard
    if ($LASTEXITCODE -ne 0) { throw 'Counter lab failed.' }
}
finally { Pop-Location }
