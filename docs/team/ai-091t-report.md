# AI-091t: Missile test hardening (Game Coder, 2026-12-10)

Source: [AI-091 review](ai-091-review.md) findings M-2, L-4, L-5, M-1. Test-only: no Simulation file changed. The M-2 loop passed, so the `Ensure` cap stays 7.

## New fixtures (`Editor/FirstMatchFixtureVerifier.cs`, called from `RunOpeningEconomy` after `VerifyMissileFxHitOnLanding`)

| Key | Finding | What it pins |
| --- | --- | --- |
| `missile_flight_within_cap` | M-2 | For every ranged kind x every target kind, the largest in-reach d2 flies `FlightTicks <= MaxFlightTicks` (loop covers 2 ranged kinds, 9 targets each) |
| `missile_lands_before_unit_actions` | L-4 | A 10-HP Grunt dies to the arrow on tick 7 and a Footman with cooldown 7 does not strike it; a control without the Archer shows the Footman does strike on tick 7. One Destroyed, one unit lost, population -1 |
| `missile_terminal_in_flight` | L-5 | Hall falls on tick 2 with an arrow in flight: tick frozen, arrow never lands, list kept, state JSON unchanged over 12 more Steps; an unset block stays unset (the terminal early return precedes `Ensure`) |
| `missile_kills_building` | L-5 | An Archer arrow kills a War Barracks on tick 7: razed 1, lost 1, kills 0, building removed, nothing razed in flight |
| `missile_hit_uses_launch_kind` | L-5 | Archer retyped to Footman in flight: landing still deals the Archer's 10, not 12 |

## Mutation checks (throwaway worktrees, not committed)

- L-4 mutant (`Land` moved after the unit loop): the new fixture fails with "the Footman does not strike a target the arrow already killed on that tick; expected=0; actual=1". An existing fixture (`Idle after the kill`) also fails earlier under this mutant, so the review's claim that nothing catches it was too strong; the new case pins it directly.
- M-1 mutant (a) (damage and defenders at launch, landing applies nothing), `Ai093Identity("troops")` printed by a probe: **`troops=4500:none:f268f28632ed7be8`**. This equals the pre-AI-091 golden, so the AI-091r condition holds: arrow flight alone explains `135292aa83d66873`. Run in `.tmp/ai091t-muta-20261210`, log `.tmp/muta.log`.

## Validation

- Parent run at f5d5a9a (staging, before edits): exit 0, 363 keys `=1`, 248 non-marker `AI*` lines.
- Candidate run: exit 0, 368 keys `=1` (363 + 5), no "Fixture failed".
- Pinned lines: `diff` of the 248 non-marker `AI*` lines is empty except the `AI137_NAV_BUDGET` milliseconds (p95_ms 0.122 vs 0.227, max_ms 0.442 vs 0.639; wall-clock noise).
- Command: `Start-Process -Wait` on `FirstMatchFixtureVerifier.RunOpeningEconomy`, Unity 6000.6.5f1.

## Open

- L-1, L-2 (cosmetic, presentation window) and L-3 (held-capture Archer assertion, Runtime lock) are not in this card.
