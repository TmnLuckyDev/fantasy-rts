# AI-301e Online hero kits

**Status** Implemented and committed on `codex/ai-301e-room-kits` from `int/heroes2` at `bcffc05c`. Owner Codex. Code commits `e850f6d0` and `255a268b`. Depends on AI-253a room start, AI-301b validation, AI-301c/d/d2 rules, AI-301i Standard presets, AI-272 rematch and AI-481 rejoin.

## Online start

- Device preferences store one versioned code per hero ID. A missing, invalid or stale preference resolves to Standard. The code contains a rule version and the canonical 16-byte loadout as Base64.
- When a player readies, their own actor publishes its hero pick and kit together. Each client validates both offers in host/guest order. The guest acknowledges that exact pair before the host starts. The guest checks the room's start record against its acknowledgement before joining. Both drivers verify the effective Quantum config before adding their player. An illegal offer fails the start with the offending seat and validation reason. A version mismatch is refused on room join.
- The accepted overrides go into `RuntimeConfig.WorldLoadout0/1`. Standard leaves the existing null overrides and `WorldStandardKit = true`. The no-choice RuntimeConfig retains the previous field values for the same setup, seed and heroes. The room protocol version advances to `ai301e-1`.
- A rematch carries both offers across the seat swap when either side chose a kit. Standard-only rematches retain the existing hero roll. Warm and cold rejoin recover the frozen pair from the room and check the effective match config.

## Approved custom skills and picker calls

The 2026-12-27 user approval is recorded in [backlog.md](backlog.md#L125), [checkpoint.md](checkpoint.md#L42) and commit `26f0683d`. Values are in [the numbers proposal](ai-301-numbers-proposal.md) and implementation evidence is in [AI-301d2](ai-301d2-skills.md).

| Hero | Rank 1 custom choices |
| --- | --- |
| Human Warden | Shoulder Charge (22) |
| Human Marksman-Captain | Spotter's Flare (27), Caltrop Line (28), Marked Quarry (29) |
| Orc Tusk Raider | Fire Pot (35), Pace Breaker (37), Raider's Mark (38), Hamstring Dart (39) |

The twelve other pool skills (20, 21, 23–26, 30–34 and 36) lack a recorded individual rank-1 numbers approval in the reviewed decisions. Their existing Standard placements follow the separate preset approval recorded in [AI-301i](ai-301i-hero-buttons.md). Orc Warchief, Dwarf, Elf and Undead consequently have Standard only for this picker. A custom kit uses the hero's signature plus one to three approved pool skills within budget, all at rank 1.

AI-301g can obtain the hero via `RoomHeroKits.HeroFor(race, heroPick)`, filter its `Pool` with `RoomHeroKits.IsApprovedSkill`, and preview legality with `RoomHeroKits.TryEncode(hero.Id, choice, out code, out error)`. Read the current choice with `RoomHeroKitStore.ReadCode` and decode a custom code with `RoomHeroKits.TryDecode`. To save, call `RoomHeroKitStore.TrySave(hero.Id, choice, out error)`. Pass `null` to select Standard. Use `HeroLoadoutRules.StandardKit(FirstMatchKits.Table, hero.Id)` for the Standard preview. READY reads the latest saved choice for the hero resolved by the room.

## Verification and handoff

- Windows .NET SDK 5.0.401 Release fixture emitted `room_kits=1`. It covered stale/corrupt saves, rank-2 and forged offers, guest-kit substitution, rematch/rejoin, and default config field and JSON equality with a .NET serializer. `OracleRunner` Release built with zero warnings and errors. Diff checks and all five new 32-character unique meta GUIDs passed. Local quota data was unavailable.
- Changed files are the room-kit rules and store, shared room setup and session contract, online flow, Quantum room driver and its rematch/rejoin partials, opening fixtures, and their Unity metadata.
- Unity 6000.6.5f1 compilation and serialization, game/build checks for the WebGL target, and live Photon start, rematch, rejoin and checksum parity remain pending.

**Exact next action** Coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 from this worktree and checks for `room_kits=1`.
