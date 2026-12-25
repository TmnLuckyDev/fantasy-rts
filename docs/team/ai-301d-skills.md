# AI-301d: rules for the rest of the Human and Orc pool skills

Branch `c/ai-301d-skills` from `8bdbb248`. 2026-12-25, Game Coder. Builds on [ai-301c-loadout-rules.md](ai-301c-loadout-rules.md).

## Skills

Seven of the fifteen refused skills now have a rule, in `FirstMatchSimulation` and Quantum `WorldSim`. Numbers are from design section 7.

| Skill (id) | Hero | State | Rule |
|---|---|---|---|
| Banner Plant (23) | Warden | done | banner at the hero's cell, 100 ticks, cooldown 500: allied land troops within 96 px take 2 less per ordinary hit |
| Last Stand (24) | Warden | done | passive: below 30% HP heals 20% of max over 80 ticks, once per 900 ticks |
| Pinning Shot (25) | Marksman-Captain | done | 18 power to the visible enemy nearest the aim cell, range 224 px, target 40% slower for 40 ticks, cooldown 180 |
| Blood Rush (30) | Warchief | done | 20% faster and +5 damage for 80 ticks or until the hero's next kill, cooldown 280 |
| Cleaving Swing (31) | Warchief | done | passive: 30% of the hero's melee hit also strikes each other enemy unit beside the target |
| Thick Hide (32) | Warchief | done | passive: 2 less per ordinary hit taken, 5% slower |
| Intimidating Roar (33) | Warchief | done | enemy units within 112 px of the hero hit for 3 less, 80 ticks, cooldown 320 |
| Shoulder Charge (22) | Warden | refused | "target slowed 1 s" has no amount; the rules have no dash |
| Spotter's Flare (27) | Marksman-Captain | refused | no cast range, so no rule for where it may be placed; needs a timed fog reveal |
| Caltrop Line (28) | Marksman-Captain | refused | the line has no direction and no cast range |
| Marked Quarry (29) | Marksman-Captain | refused | no cast range |
| Fire Pot (35) | Tusk Raider | refused | the design gives no radius and no cast range (the draft table's 128 px is not in the design) |
| Pace Breaker (37) | Tusk Raider | refused | "disengages" is not defined |
| Raider's Mark (38) | Tusk Raider | refused | no cast range |
| Hamstring Dart (39) | Tusk Raider | refused | no cast range |

A loadout naming a refused skill is dropped whole, as before.

## Choices the design does not spell out (please confirm)

- Banner Plant stands where the hero is (no placement range is given). "Armor" reduces ordinary hits only, as Stoneheart Aura does; the same for Thick Hide.
- Intimidating Roar follows the hero (like Rallying Horn and War Cry's radius), it is not a list of enemies taken at the cast. Towers are not affected.
- Cleaving Swing: "beside" is the eight cells around the target; units only, no buildings; the splash ignores armor, is rounded, at least 1, and calls no defenders.
- Like the first five, every window (also a planted banner and a pin on an enemy) ends when the hero dies.

## How

- `FirstMatchKits.cs` / `WorldKits.cs`: the effects; one hook each in the hit sum and in the melee strike resolution. `MatchKits.data` (banner cell, pinned unit) is new;
  Quantum stores it as three more rows per kit seat in `WAbilityTimers`. No `.qtn` change.
- The parity summary now writes `heroes.kits` (hero, skills, learned, ready, until, data) when a seat has a kit; without one the row is unchanged.
- Parity scripts: `p1-loadout-warchief`, `-warchief-b`, `-banner`, `-pinning`, beside the three of AI-301c.
- Fixture: `FirstMatchFixtureVerifier.HeroSkills.cs`, one section and key per skill (12).
- Replay: `WorldKitReplayTest` records two kit matches in Quantum, replays the recordings and compares every frame checksum.

## Not done

Rank 2, picker, buttons, online handshake, art, Dwarf / Elf / Undead pools. A frame rollback inside a networked session was not exercised.

## Checkpoint

### AI-301d / Game Coder (2026-12-25)
- Status: the seven skills that can be built from the design are done in both simulations; ready for review and merge. Eight stay refused (table above). Branch `c/ai-301d-skills`, not pushed.
- Files changed: `git diff --stat 8bdbb248`.
- Validation (in `.tmp/ai-400d/unity`):
  - `RunOpeningEconomy` exit 0, marker with `hero_kits=1` and twelve `kit_*=1` keys (`Logs/ai301d-fixtures.log`).
  - Pins: 801 lines, identical to `.tmp/pins-current.txt` (`Logs/ai301d-pins.txt`).
  - `WORLD_PARITY_OK scripts=45 areas=match,units,bank,buildings,heroes` (`Logs/ai301d-parity.txt`).
  - `AI248A_GOLDEN scripts=6 ... checksumsEqual=1`, `AI248A_SKIRMISH_OK checks=701912` (`Logs/ai301d-golden.log`).
  - `AI301D_KIT_REPLAY_OK ticks=6000 commands=1006` (`Logs/ai301d-kitreplay.log`).
  - Oracle output with `--stats` of the 39 replays without a loadout (and the rejected one): byte-identical to a build of `8bdbb248`.
  - `uncalled.py`: only `VerifyAi095UnknownKindFallback`, not from this card.
- Not verified: a networked session or Web build; balance (the design numbers are a first pass); no player can reach these skills until the picker and buttons exist.
- Exact next action: review and merge `c/ai-301d-skills`, and ask the user for the missing numbers (cast ranges for 27, 28, 29, 35, 38, 39; slow amount for 22; what "disengages" means for 37).
