# AI-301c: hero loadouts in the rules

Branch `c/ai-301c-loadout-rules` from `aabb1165`. 2026-12-25, Game Coder.

## What works

A match can start with a loadout per seat. The seat's hero can learn the kit skills (one point for each level above 1) and use them, in
`FirstMatchSimulation` and in the Quantum `WorldSim`. There is no picker and no HUD button yet, so a player cannot choose or cast from the game screen.

| Skill (id) | Hero | Rule (numbers from the design, section 7) |
|---|---|---|
| Rallying Horn (20) | Human Warden | allied land troops within 112 px of the hero 15% faster, 100 ticks, cooldown 320 |
| Brace (21) | Human Warden | hero takes 30% less damage, 80 ticks, cooldown 280 |
| Quickdraw (26) | Human Marksman-Captain | hero attacks 25% faster, 100 ticks, cooldown 300 |
| Hurled Axe (34) | Orc Warchief | 22 power to the visible enemy nearest the aim cell, range 224 px, cooldown 200 |
| Scavenger (36) | Orc Tusk Raider | passive: each kill by the hero restores 6 HP |

- Commands: `LearnSkill` (target = skill id, acts for the seat) and `SkillCast` (ids[0] = hero, target = skill id, x, y). Both are appended, so
  earlier recordings keep their numbers.
- Input: `MatchSetup.loadout0/1` (not serialized) and `RuntimeConfig.WorldLoadout0/1` = `{hero, skill 1-4, rank 1-4, talent, relic}`.
  Replay rows `loadout <seat> <hero> <skills> <ranks>` follow the head lines.
- A loadout that is absent, signature-only or illegal (wrong race, a skill without a rule, another hero's skill, rank 2, over budget 3, no
  signature) is dropped whole. The match is then as before: no state block, no hash change, no extra Quantum rows.
- State, only in a match with a kit: `MatchKits` (saved beside the state by `MatchSaveStore`, checked again on load) and, in Quantum, rows with
  negative `Unit` keys at the front of `WAbilityTimers` (layout in `WorldKits.cs`). Learned skills survive the hero's death; cooldowns and open
  windows end with it.
- No `.qtn` change, so no codegen is needed after a merge. A first version used a new singleton component; that changed the frame checksum of every
  match and broke the skirmish goldens (the base commit passed them), so it was replaced.

## Where this differs from the tech plan

- 301c and 301d are done together (the card asks for both simulations).
- The plan's `MatchHeroes v2` and `HeroRuleset` flag are not used. A separate block that exists only with a kit keeps every old state byte-identical.
- The loadout goes in `RuntimeConfig`, not `RuntimePlayer`: the world starts from the config before players join. The online handshake (301e)
  has to fill it, from `RuntimePlayer` or a room property.
- Only five of the twenty Human and Orc pool skills have a rule. The other fifteen are refused until they get one.
- No rank 2: the design says "about 40%" plus a rider per skill and does not give the numbers.

## Not done

Picker (301g), learn and cast buttons (301i), room handshake (301e), computer use of loadouts (301l), Dwarf, Elf and Undead pools.

## Open questions for the user

1. The design says the Standard kit is "signature + first 3 pool skills" and also that it plays exactly as today. Here "today" won: no loadout and
   signature-only play as before. `HeroLoadoutRules.StandardKit` on the kit table would add pool skills, so the picker (301g) must not use it as
   "Standard" without a decision.
2. Rank 2 numbers and riders.

## Evidence

See the checkpoint below.

### AI-301c / Game Coder (2026-12-25)
- Status: rules done in both simulations; ready for review and merge. Branch `c/ai-301c-loadout-rules`, not pushed.
- Completed: see "What works".
- Files changed: `git diff --stat aabb1165` (main ones: `Simulation/FirstMatchKits.cs`, `QuantumSim/Simulation/World/WorldKits.cs`,
  `FirstMatchFixtureVerifier.HeroKits.cs`, `generate-rule-tables.mjs` and `RulesTables.g.cs`, `Parity/gen-p1-loadout.mjs` and three replays).
- Validation (in `.tmp/ai-400d/unity`):
  - Oracle output of the 40 earlier replays with `--stats`: byte-identical to a build of `aabb1165`.
  - `RunOpeningEconomy`: marker with `hero_kits=1`; 801 pins, identical to `.tmp/pins-current.txt` (`Logs/ai301c-fixtures.log`, `Logs/ai301c-pins.txt`).
    This run was before the Quantum storage rework, which touched only `WorldKits.cs`, `WorldAbilities.cs` and `Heroes.qtn`.
  - `WORLD_PARITY_OK scripts=41 areas=match,units,bank,buildings,heroes` on the final code (`Logs/ai301c-parity2.txt`).
  - `WorldSkirmishTest -skirmishPhase all` on the final code: `AI248A_GOLDEN scripts=6 ... checksumsEqual=1`, `AI248A_SKIRMISH_OK checks=701912`
    (`Logs/ai301c-golden2.log`).
  - `uncalled.py`: only `VerifyAi095UnknownKindFallback`, not from this card.
- Not verified: a real online session or Web build; `QuantumCommandRecorder` with a loadout (compiles, not exercised); a Quantum frame rollback in
  a session with a kit; the parity scripts do not compare cooldowns or learned skills directly, only their effects on units, HP and XP; Hurled Axe
  aim and Scavenger's heal amount have no own assertion beyond parity between the two simulations.
- Exact next action: review and merge `c/ai-301c-loadout-rules`, then dispatch 301g (picker) and 301i (learn and cast buttons).
