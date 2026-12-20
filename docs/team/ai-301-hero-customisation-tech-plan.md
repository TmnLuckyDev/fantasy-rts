# AI-301 (architecture half): customisable, persistent heroes - technical plan

Role: Game Architect. Date: 2026-12-20. Docs only; no code touched. Independent of the numbers in `ai-301-hero-customisation-design.md` (RTS expert). Inputs read: AI-230 (RuntimeConfig, AI-250b, AI-253a), Codex inbox AI-244/AI-245, `FirstMatchHeroes.cs`, `AI-293` store plan.

## Recommendation

1. Heroes and skills are **data tables** (generated `.g.cs` from one source, like `RulesTables.g.cs`), not hand-made Quantum assets. A **loadout is a small integer record** carried in `RuntimePlayer`, validated in-sim against the tables on every client; an illegal loadout is replaced by the race default (never a crash, never a desync).
2. v1 persistence = **local save, honest about being untrusted**. PvP v1 (room code, unranked, friends) lets a loadout be any combination the *ruleset* allows, scaled to a **match-start power budget that does not depend on the save**. Progression in v1 unlocks **breadth (options), not power**.
3. Do not build accounts, server profiles, ranked trust or cosmetics shops now. Build the loadout seam so a signed profile can plug in later.
4. Land it **after AI-244/AI-245** (heroes and abilities must exist on Quantum first), as a separate ruleset flag, so AI-009 fixtures and `first-land` pins stay frozen.

## Verified facts (from files read)

- Phaser/Unity oracle hero state is a fixed block: `MatchHeroes { version, xp[4] (team*2+Vanguard/Pathfinder), recover[2], ready[2], cry[2] }`, `FirstMatchHeroes.Version = 1`, level thresholds `{0,60,140,240,360}`, two hard-coded abilities (War Cry, Arrow volley), passives via `PassiveBonus`. There is no hero or skill identity beyond role per race.
- Quantum side: `RuntimePlayer` is used only in `QuantumMatchDriver.cs` and `SpikeClient.cs` today; world init comes from `RuntimeConfig` (+ `RuntimeConfig.World.cs`); version handshake is `ai253a-1`, `NavRuleset` is already a room property that is also checksummed (AI-248a/AI-253). The same pattern fits a `HeroRuleset` flag.
- AI-244/AI-245 are Codex cards (high effort, pinned exact parity, P1 hero and ability scripts equal at tolerance 0). Hero only at Hall 3 under `pvp1v1` (AI-267).
- AI-293: v1 is free, unranked, no accounts, no IAP, no ads. Account deletion/privacy surface stays minimal if there is no account.
- Not verified: the SDK shape of `RuntimePlayer` serialization limits (size, `Serialize` hooks); AI-244/245 are not started, so frame-component layout for heroes is not fixed. Check both at the start of 301c.

## 1. Data model

- **HeroDef** (id, race, role, base stats, allowed skill slots), **SkillDef** (id, kind: passive/active/aura, tier, prerequisite skill, max rank, cooldown ticks, effect parameters, `cost` in loadout points). All integer, ticks at 20 Hz.
- Source of truth: one human-edited table (`unity/Assets/AshAndIron/Simulation/Data/heroes.tsv` or C# literal), exported by an editor tool into `RulesTables.g.cs` next to the existing tables. Reasons: the oracle Simulation (pure, no Quantum types) and the Quantum sim must read the **same** numbers; Quantum assets would fork the data and need a DB-asset path in room join. Edit-time check: hash of the table goes into the handshake.
- Effects are a **closed enum of effect kinds** interpreted by sim code (`StatMod`, `OnHitProc`, `AreaDamage`, `AuraBuff`, `Summon` later). Skills are parameters on those kinds, so balance changes are data only and new kinds are code cards.
- **Loadout** = `HeroLoadout { byte heroId; byte[] skillIds (max 4); byte[] ranks }` packed to <= 16 bytes. In `RuntimePlayer` as a fixed-size list/struct; one per owned hero slot used in this match (v1: one hero in match, Hall 3 only).
- **Per-match hero state** (frame): extend the AI-244 hero component with `loadoutHash`, `learnedMask`, `skillPoints`, per-skill `cooldownReady[]` (replaces the single `ready`/`cry`). Oracle `MatchHeroes` gets a new `version=2` block under the new ruleset only; version 1 stays byte-identical for the old pins.

## 2. Where progression lives, and what PvP may trust

| Phase | Storage | Authority | What PvP trusts |
|---|---|---|---|
| v1 (now) | Local save on device (JSON, versioned), no account | None; modified client can write anything | Nothing from the save except **unlocked option set**, and that is clamped by the match-start budget in section 3. A cheater at worst picks from options all legit players could pick anyway if they grinded. |
| v1.x | Same, plus optional **HMAC-less checksum only for corruption**, not security | None | Same. Do not advertise ranked. |
| Later (accounts exist, ranked) | Server profile on the Node service: owned heroes, unlock set, cosmetic items | Server | Server signs a **loadout token** (heroId, skills, expiry, account id); room handshake includes the token; clients verify the signature with a baked public key. Sim still validates legality, the token only proves entitlement. |

Principle: **the sim never reads persistent progression as a power multiplier.** Anything persistent only widens the *menu*. Power at match start comes from the loadout budget, which every client recomputes identically. This keeps pay-to-win off the table (cosmetics-only IAP, AI-293) and makes the no-account phase safe enough for friend rooms.

In-match learning (XP -> skill points) is deterministic sim state, not persistent, so it is cheat-proof by construction.

## 3. Loadout validation (deterministic)

Run `HeroLoadoutRules.Validate(config, seat, loadout) -> (legalLoadout, reasonCode)` as a pure function in `Simulation/`, called by:
1. the lobby UI (grey out illegal picks),
2. the room join/start handshake (host refuses start; guest refuses with a code), and
3. **the sim at tick 0** for every `RuntimePlayer`.

Rules (shape only; numbers from the design doc):
- hero belongs to the seat's race; skill belongs to that hero's pool; no duplicates; slot count <= max; prerequisites met; sum of `cost` <= `LoadoutBudget` for the ruleset; ranks <= max.
- Input is canonicalised first (sorted skill ids, truncated lists, unknown ids = illegal). Validation uses only table data and the `RuntimeConfig` ruleset, never the local save.
- Illegal at tick 0: the sim substitutes `HeroDef.defaultLoadout` and sets a frame flag `loadoutRejected[seat]`; the `loadoutHash` of the **applied** loadout is in the checksum. Because every client runs the same function over the same `RuntimePlayer` bytes, all clients reach the same applied loadout, so there is no desync and no one-sided rejection. The room handshake additionally compares the table hash, so a client with different tables is refused before start.
- A modified client can still claim any **legal** loadout, including options it has not unlocked. v1 accepts this: all options are within budget and differences are side-grades. If an option is too strong to be acceptable un-gated, it does not ship in v1.
- Fixtures: golden accept/reject table (~40 cases) in `FirstMatchFixtureVerifier`, plus a Quantum parity script with one rejected loadout.

## 4. Save and version migration

- Save file `hero_profile.json` in `Application.persistentDataPath`: `{ schema, tablesVersion, heroes: [{id, xp, level, unlockedSkills[], lastLoadout}], flags }`. Atomic write (temp + rename), keep one `.bak`.
- Two version axes: **schema** (file layout; migrated by a chain of pure `Migrate(n -> n+1)` functions with golden tests) and **tablesVersion** (balance data; the save stores ids, never numbers, so rebalances need no migration). Removed skill id -> mapped to a replacement or refunded as an unlock; stored `lastLoadout` is re-validated on load and reset to default if illegal.
- Unknown newer schema: load read-only, do not overwrite, show "update the app".
- Online versioning: add `HeroRuleset` and the heroes table hash to the room property set and the handshake string (bump `ai253a-1` format). Mismatch -> reject at join, same as `NavRuleset`.
- Later server profile: the same schema is the upload format; first sign-in imports the local save once, capped by the server to the unlock rules.

## 5. UI surfaces and the Runtime seam

- **Hero hall screen** (main menu): list of owned heroes, level/XP, unlocked skills, preview. IMGUI like the rest; reads/writes `HeroProfileStore` only. No sim dependency except the pure validation and tables.
- **Loadout picker** (match setup and online lobby, per seat): produces a `HeroLoadout`, shows `Validate` reason codes live; the chosen loadout goes into `RuntimePlayer` (online) or `RuntimeConfig` seat data (local/computer). Opponent's loadout becomes visible at match start only (Photon room property shows hero id, not skills) to avoid counter-picking in the lobby; revisit with design doc.
- **In-match skill learning**: a command in the existing order pipeline (`LearnSkill{heroId, skillId}`), validated in-sim (points, prerequisites, hero alive), so it replays and syncs. HUD: command card gains a "level up" badge and a skill row, built on the AI-273 command-card work. It goes through `IMatchView` as new view data (`HeroSkillState`) plus one rejection toast code, mirroring the AI-250a `OrderRejected` path. No tick-loop logic in `FirstMatchRuntime.cs`; one writer at a time for it and the scene.
- End-of-match: result carries `heroXpGained`; `HeroProfileStore.Apply` runs on the **view/result side** after the match, never inside the sim.

## 6. Card list (local labels under AI-301; coordinator allocates real IDs if the suffix is not accepted)

| Card | Content | Owner | Depends on | Gate | Effort |
|---|---|---|---|---|---|
| 301a | Table schema + export tool, `HeroDef/SkillDef` for the 2 existing heroes with their current abilities expressed as data (0 behaviour change) | Claude | design doc numbers (shape only) | Table export equals current constants; 0 pin changes | medium |
| 301b | `HeroLoadoutRules.Validate` pure function + golden accept/reject fixtures | Claude | 301a | 40 golden cases pass in fixture verifier | medium |
| 301c | Skill effect interpreter in oracle sim under `HeroRuleset=Custom` (old ruleset untouched), `LearnSkill` command, per-skill cooldowns, `MatchHeroes v2` | Codex | **AI-244, AI-245 done**, 301a/b | Fixture: default loadout reproduces v1 hero scripts exactly; AI-009 pins 0 changed | high |
| 301d | Quantum port: `RuntimePlayer` loadout, tick-0 validation, frame state, checksum | Codex | 301c | P1 hero-loadout scripts oracle == Quantum at tolerance 0, incl. one rejected loadout | high |
| 301e | Room handshake: `HeroRuleset` + table hash room property, reject on mismatch | Codex | 301d, AI-253a merged | Two clients with different hash are refused; same hash plays 185 s with 0 checksum diffs | medium |
| 301f | `HeroProfileStore` (local save, atomic write, migrations chain, corruption/newer-schema handling) + tests | Claude | 301a | Golden migration tests; kill-during-write test keeps `.bak` | medium |
| 301g | Loadout picker UI (setup + lobby) | Codex | 301b, 301f | Web build check, 412x915 capture, illegal picks greyed with code | medium |
| 301h | Hero hall screen | Claude | 301f, 301g | Captures on phone aspect; art review by AI-020 gate | medium |
| 301i | In-match skill learning HUD + `IMatchView` data | Codex | 301c, AI-273 | Playtester: learn a skill by touch in a 2-client match | medium |
| 301j | Progression: XP-to-profile at match end, unlock rules (breadth only) | Claude | 301f, 301c | Design-doc unlock table implemented; no power multiplier read from the save (reviewer checks) | medium |
| 301k | Gameplay-feel gate (AI-021) and visual gate (AI-020) on one frozen candidate | specialists | 301g-j | Both pass or blockers recorded with owner/retest | low-medium |
| 301l | Computer opponent uses loadouts (default per race, one alternative) | Codex | 301c, AI-247/264 | Computer vs Computer parity script | medium |
| 301m | Balance pass on tables (data only) | Claude + RTS expert | 301k | Win-rate sampling with the computer, report | medium |
| 301n | Server-signed loadout token + server profile | Codex | accounts decision, ranked plan | Separate plan card; not scheduled | high |

Critical path: AI-244 -> AI-245 -> 301c -> 301d -> 301e. 301a/b/f can start now in parallel because they touch only new files and `Simulation/` data (no `FirstMatchRuntime.cs`). One executing agent per card.

## 7. Do not build yet

- Accounts, cloud save, server profile, signed tokens, anti-cheat, replay-based verification (301n only after a ranked decision).
- Cosmetic hero skins/IAP or any purchase hook in the sim.
- Persistent stat growth that raises match-start power; hero inventory/items; more than one hero per player in a match; more than 2 heroes per race until the 2-hero loop is playable end to end.
- Quantum DB assets for heroes; data-driven scripting or a skill DSL (closed effect enum only).
- Lobby-visible opposing skills, hero trading, hero ladders.
- Anything touching `first-land` fixtures or AI-009 pins.

## Open decisions

1. Budget model: points per loadout vs fixed slot counts (design doc owns the numbers; this plan works with either).
2. Whether v1 ships any unlock gating at all, or all options available and persistence only stores XP/levels and last loadout.
3. Show the opponent's hero in lobby: yes/no.
4. Save location on Web (IndexedDB via `PlayerPrefs`) has size and clear-data risk; accept for v1?

### AI-301 / Game Architect
- Status: Done (architecture half)
- Completed: technical plan for data model, persistence, validation, migration, UI seams, card list 301a..301n, not-yet list.
- Decisions and files changed: new `docs/team/ai-301-hero-customisation-tech-plan.md` only; no code, no commit.
- Validation and results: read-only analysis; SDK `RuntimePlayer` limits and AI-244/245 component layout not verified (not started).
- Remaining work or blockers: coordinator to reconcile with the RTS design doc, allocate IDs, answer the four open decisions.
- Recommended effort for next assignment: medium (301a/301b/301f are bounded); high for 301c/301d.
- Exact next action: after the design doc lands, dispatch 301a then 301b and 301f in parallel to Claude; keep 301c queued behind AI-244/AI-245.

### AI-301a / 301b / 301f / Game Coder (2026-12-21)
- Status: Done (branch `c/ai-301a-hero-data`, three commits, not pushed).
- Completed: hero and skill tables as data (301a), the pure `HeroLoadoutRules.Validate` with 53 golden cases (301b), the local `HeroProfileStore` with atomic write, `.bak`, migration chain and read-only handling (301f). No Simulation behaviour, Runtime HUD, SkirmishNav or WebGL template touched; `rules-export.json` and its AI220 pin are byte-identical (the hero export is a separate file).
- Location (justified): `Simulation/HeroTables.cs` and `Simulation/HeroLoadoutRules.cs`, flat, plain C# with no Unity or Quantum types. The OracleRunner already links `Simulation/*.cs`, and `HeroTableExport` writes `Assets/AshAndIron/Data/heroes-export.json` (same writer as `rules-export.json`) for the Quantum generator in AI-244/245, which may also link the two files directly. One set of numbers, two readers. `HeroProfileStore` lives in `Runtime/` (UnityEngine: JsonUtility, PlayerPrefs) because the sim never reads it.
- Model: `HeroTable` = heroes + skills + `Budget`; `HeroTables.Live` (10 heroes, signature = today's ability, Human/Orc innate Iron Will / Deadeye, budget 0, MaxRank 1) restates current constants (fixture compares every field with `FirstMatchHeroes` and `FirstMatchAbilities`); `HeroTables.Draft` adds the design's first-pass Human and Orc pools (budget 3, pool skills cost 1, MaxRank 2) as data only, not wired into any rule. `HeroLoadout` = hero, 4 sorted skill ids, 4 ranks, talent, relic (talent/relic reserved, only 0 legal until a table defines them); packs to 16 bytes; `StandardKit` == `AutoKit` (D-301-03); illegal input applies the race default; `HeroTable.Hash()` and `HeroLoadoutRules.Hash` (FNV-1a) are for the handshake and checksum.
- Profile: schema 1 file `hero_profile.json` (`persistentDataPath`, `.tmp`, `.bak`, `.corrupt`) or PlayerPrefs key `AshAndIron.HeroProfile.*` on WebGL (same mechanism as `MatchSaveStore`). Load sanitises every record (unknown/duplicate heroes, names, unlocks, re-validated last loadout -> Auto kit). Newer schema -> read-only, file untouched. `HeroProfileFormat.Steps` is empty; the first real schema change appends one pure string step and bumps `Current`.
- Gate: one `FirstMatchFixtureVerifier.RunOpeningEconomy` run (marker present, 0 `Fixture failed`, keys `hero_data=1 hero_loadout=1 hero_profile=1` appended), 0 changed existing pins vs `.tmp/pins-current.txt`; `check-hygiene.mjs` HYGIENE_OK. New pins: `AI301_HERO_TABLE values=657 sha=9b32c36f34c80ed6 live_hash=811031184 draft_hash=-1024891420`, `AI301_LOADOUT_GOLDEN cases=53 standard_hash_human_vanguard=620349044`, `AI301_PROFILE checks=64 golden_sha_len=683`.
- Open for later cards: talent/relic tables; Draft pools for Dwarf, Elf, Undead; unlock gating (301j); the migration chain has only synthetic golden steps until schema 2 exists; a PlayerPrefs profile has no size guard yet (open decision 4).
- Exact next action: 301g (loadout picker UI, Codex) reads `HeroLoadoutRules.Validate` and `HeroProfileStore`; Codex AI-244/245 reads `heroes-export.json`.
