# AI-486: the computer's hero learns and casts its Standard kit

2026-12-28, branch `c/ai-486-computer-kit` (on `c/ai-301i-hero-buttons` at 8826c061).

## Rules (Normal and Hard; Easy keeps only the signature)

Code: `FirstMatchComputerKit.cs`, one call from `CastClassicHero`. Points are spent at once; at most one skill per think; same commands, costs, cooldowns and sight as a player. No balance number changed, waves unchanged.

| Hero | Learns in order | Casts when |
| --- | --- | --- |
| Warden | Horn, Brace, Banner | Horn/Banner: a seen soldier within 5 cells and 3 own soldiers inside the radius. Brace: 2 enemies adjacent, or below 70% HP in a fight |
| Marksman-Captain | Quickdraw, Caltrops, Flare | Quickdraw: something in reach. Caltrops: 2 seen soldiers near, or hurt; one cell in front of the nearest. Flare: on a wave within 16 cells of the enemy start with no soldier within 8 |
| Warchief | Axe, Thick Hide, Blood Rush | Axe: softest seen soldier in range (workers last). Blood Rush: a seen soldier within 3 cells |
| Tusk Raider | Fire Pot, Scavenger, Pace Breaker | Fire Pot: 2 or more seen enemies in one blast. Pace Breaker: below 40% HP in a fight, then Retreat home |

Quantum holds no computer code (only the `WComputerSeat1` flag; parity scripts run `--computer=off`), so parity is not affected.

## Strength (dotnet, existing scripted bots, scratch harness)

Each row: 20 matches (computer Vanguard and Pathfinder forced, 2 player heroes x 5 offsets). "kit" = the player bot also uses its kit by the same rules (harness only). Win-loss-held, mean end tick, before -> after. Player race Human means an Orc computer.

| Average bot | Normal | Hard |
| --- | --- | --- |
| Human, no kit | 0-20-0 @9042 -> 0-20-0 @9063 | 0-20-0 @5419 -> 0-20-0 @5230 |
| Orc, no kit | 0-20-0 @10607 -> 0-20-0 @10186 | 0-20-0 @5594 -> 0-20-0 @5147 |
| Human, kit | 0-20-0 @10165 -> 0-19-1 @10306 | 0-20-0 @6014 -> 0-20-0 @5964 |
| Orc, kit | 0-18-2 @12416 -> 0-16-4 @12806 | 0-20-0 @6454 -> 0-20-0 @5702 |

Good bot: 20-0-0 in every cell before and after, end tick within 1%.

Reading: a small gain for the computer (Hard ends up to 11% sooner). One cell goes the other way (Normal, Orc player with kit). No skill looks too strong; nothing tuned. All twelve skills were learned and all castable ones cast in the matches.

## Fixture

`VerifyComputerKit` (`computer_kit=1`): all four heroes learn; each castable skill is cast; Easy learns and casts nothing; nothing is cast with the enemy out of sight.

The whole fixture is run by the coordinator on the joined version (hero buttons, second ability, computer kit).
