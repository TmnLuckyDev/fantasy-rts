# AI-093 step 1: race table and role refactor (Simulation)

Owner: Game Coder (Opus). Spec: [AI-093A decisions](ai-093-race-seat-decisions.md), D1, D3 and the "AI-093 step 1" card. Branch `ai-004-first-unity-match`. Isolated worktree `.tmp/ai093s1-unity-20261205`. Unity 6000.6.5f1 in batch mode. No Web build.

## What changed

- New `unity/Assets/AshAndIron/Simulation/FirstMatchRaces.cs`:
  - `enum Role { Worker, Blade, Polearm, Ranged, Scout, Headquarters, Barracks, Range, Farm }`. Code only, never serialised.
  - It is a **registry keyed by race id**. `Define(race, nine (kind, row) pairs in Role order)` registers a race. Human and Orc are defined now. A later race (dwarf, elf or undead, per the master parity prompt) is one more `Define` block and needs no rule change. A kind id that several races share (`Scout`) keeps a single row.
  - API:
    - `Kind(race, role)`, `RoleOf(kind)`, `Of(kind)` (the stats row), `Races`, `Kinds`, `IsRace`.
    - `RaceOf(s, team)`. In step 1 this is the seat default: team 0 is human, team 1 is orc. Step 2 will read `seats`.
    - `PlayerTeam = 0`, `ComputerTeam = 1`.
    - Predicates `IsWorker`, `IsCombat`, `IsHeadquarters`, `IsFarm`, `UsesPopulation`.
    - Value functions `MaxHp`, `GoldCost`, `TrainTicks`, `BuildMaxHp`, `BuildTicks`, `BuildWood`, `BuildStone`, `FoundationHp`, `RepairMaxHp`, `SpawnHp`, and `Trained(s, team, role)`.
  - One row per kind holds: hp, damage, armor, base range, radius, cooldown, sight, gold, wood, stone, train or build ticks, foundation hp, placement radius, population use (unit roles) and producer role.
  - A field that does not apply to a row answers the AI-009 default the rules always used, so the legacy values stay equal. For example, `BuildWood("Footman")` is 90 and `MaxHp("Barracks")` is 96.
  - An unknown kind gets the old fall-through values. An unregistered race id answers the Human kind and never throws.
- Every Simulation rule now asks by role or reads the row:
  - `FirstMatchCombat`: `UsesPopulation`, `BaseRange`, `CooldownTicks`, `Radius`, `Damage`, `Armor`.
  - `FirstMatchTroops`: costs, ticks, HP and build values. `Trains` and `KindAt` name the trained kind as `Kind(RaceOf(s, producer.team), role)`:
    - Barracks role: Blade, or Polearm when the slot bit is set.
    - Range role: Ranged.
    - Headquarters role: Scout, or Worker when the slot bit is set (AI-099).
  - `FirstMatchTroops.Append` marks slots by role. New overloads `Trains(s, …)`, `KindAt(s, …)` and `HeadKind(s, …)` are what the rules use. The old two-argument forms forward with `s = null` (seat default), so the fixtures and Runtime callers are unchanged.
  - `FirstMatchVisibility`: the sight radius comes from the row. `CanTarget` uses `PlayerTeam`.
  - `FirstMatchScout`: `Kind = FirstMatchRaces.Scout`. `Hall` and `ProductionTick` use the Headquarters role, so the Great Hall trains Scout and Peon. Explore uses the player seat only.
  - `FirstMatchStats.Trained`: counts troops by role.
  - `FirstMatchSimulation`:
    - `NewMatch` spawns by seat and role, with names and HP from the seat race (`Spawn`).
    - `TryBuild` accepts only the acting seat's Barracks, Range and Farm kinds (`Buildable`) and spends the bank with `team * 3 + r`.
    - `BuildAtCheckpoint` uses the Farm role.
    - `BuildRadius`, `RepairMaxHp`, `PopulationLimit` and the `IsWorker`, `IsCombat` and `IsHeadquarters` predicates read the table.
    - Every `team ==/!= 0/1` literal is now `PlayerTeam` or `ComputerTeam`.
    - `ThinkOrcs` and `HomeDefense` read the computer seat's Barracks, Blade and Headquarters names, the Barracks wood, stone and foundation, and the Blade gold through the table. They use `bank[ComputerTeam * 3 + r]`. Ids 8/9/10, site (26,9) and the waypoints are unchanged.
    - The AI-090 `CallDefenders` responder filter reads the computer seat's Blade kind, and `TeamSees` uses `PlayerTeam`.
- The `FirstMatchTroops` constants (`Pikeman`, `Archer`, `Range`, `Peasant`, `Hall`) now alias the `FirstMatchRaces` constants. Their values are unchanged.
- No `MatchState` change, no save change, no Runtime edit and no Web build.

### Corrections (intentional, listed in the fixture)

| Kind | Field | Legacy | Now | Source |
| --- | --- | --- | --- | --- |
| Boar Farm | Sight | 5 | 4 | D3 |
| Boar Farm | BuildTicks | 140 | 100 | D3 |
| Boar Farm | BuildMaxHp | 550 | 310 | D3 |
| Boar Farm | BuildWood | 90 | 70 | D3 |
| Boar Farm | BuildStone | 45 | 20 | D3 |
| Peon | MaxHp | 96 | 55 | D3 "Worker: same as Human" |
| Peon | GoldCost | 0 | 60 | D3 "Worker: same as Human" |

**For Architect and Reviewer:**
- The parent table showed two more legacy values that D3's list of five does not mention: `MaxHp("Peon") = 96` and `GoldCost("Peon") = 0`. Both are fall-through defaults.
- They were unreachable before AI-093, because no Peon was ever trained; the spawn passes 55 explicitly.
- They become reachable as soon as a Great Hall trains Peons, which step 1 enables and step 2 exercises. Keeping them would give free 96 HP Peons.
- I applied D3's Worker row (55 HP, 60 gold) and recorded both as corrections. If the Architect wants exactly five, revert the two Peon arguments in `Define(Orc, …)` and drop the two `Peon|…` entries from `Ai093Corrections`.

### Behaviour notes (not reachable in the default match)

- A Great Hall is now a producer. `Train(s, 1, 7, "Peon" | "Scout")` is accepted. Before, it was `no_producer`.
- A War Barracks trains Grunt and **Cleaver**. Hunting Grounds trains **Spearman**.
- `KindAt` for a team-1 Archery Range now answers Spearman, because race comes from the team. No fixture or script queues one.
- The computer script trains only the Blade role (D5) and never queues a Hall. `MaskQueue` on the Great Hall (queued 0, resource 0) is a no-op. The identity hashes below confirm both.

## Fixtures (`// AI-093`, 4 keys)

- `races_table_matches_legacy`:
  - `Ai093Table` reads 21 values for each of the 14 existing kinds: `MaxHp`, `BuildMaxHp`, `FoundationHp`, `BuildTicks`, `BuildWood`, `BuildStone`, `GoldCost`, `TrainTicks`, `BaseRange`, `Radius`, `CooldownTicks`, `ReachCells`, `UsesPopulation`, `IsRanged`, `IsWorker`, `IsCombat`, `IsHeadquarters`, sight (private `FirstMatchVisibility.Radius` by reflection), `BuildRadius` (private, by reflection), `RepairMaxHp` and `Pace`.
  - It also reads the full 14 × 14 `ApplyHit` damage matrix.
  - The table was generated on the parent `ead81bb` and pasted verbatim (`Ai093Legacy`). `7a79c66` (AI-090), `a09451d` (AI-097/AI-089) and `eb44dca` (AI-090 follow-up) print the identical table.
  - Every cell must be equal except exactly the 7 corrections above.
- `races_orc_rows`:
  - Values:
    - Cleaver: 118 HP, range 34, radius 10, cooldown 15, 105 gold, 120 ticks, sight 5.
    - Spearman: 66 HP, range 123, radius 9, cooldown 17, 90 gold, 120 ticks, sight 6, ranged.
    - Hunting Grounds: 490 HP, radius 24, 100 wood / 40 stone, 155 ticks, foundation 98, sight 4, placement radius 19, repair limit 490.
  - Reach: the Spearman reaches a Footman at d2 = 17 but not at 18. The Archer reaches at 18.
  - Damage:
    - Cleaver → Footman 16.
    - Footman → Cleaver 12.
    - Pikeman → Grunt 16.
    - Footman → Pikeman 11.
    - Footman → Spearman 14.
  - An Idle Cleaver strikes an adjacent Footman for 16.
  - Orc seat producers:
    - War Barracks trains Grunt and Cleaver, and rejects Footman and Pikeman with `wrong_producer`.
    - Hunting Grounds trains Spearman and rejects Archer.
    - The Great Hall trains Peon and Scout, and rejects Peasant.
    - Gold is spent per kind.
    - Spawns: `Cleaver@215:118, Grunt@95:94, Peon@95:55, Scout@205:48, Spearman@120:66`. No Human-named unit appears on the Orc seat.
  - The Human seat rejects Cleaver, Peon, Hunting Grounds and War Barracks.
- `races_role_lookup_total`:
  - The registered races are `human,orc`.
  - For each race, all 9 roles have distinct kinds, and `RoleOf(Kind(race, role)) == role` and `Kind(race, RoleOf(kind)) == kind`.
  - There are 17 kind ids. Each belongs to exactly one race, except `Scout`, which belongs to both.
  - Unknown and null kinds have no role. An unregistered race id (`"elf"`) answers the Human kind.
  - `RaceOf` is human for seat 0 and orc for seat 1. `NewMatch` names by seat race.
- `races_default_identity`:
  - Each of four full default matches (tick 0 to the outcome or 4500) is hashed with SHA-256 over the JSON of every state:
    - passive;
    - the AI-080 opening script;
    - the AI-099 Hall script;
    - a Barracks + Archery Range script that trains Pikeman, Footman and Archer and attack-moves at 1400.
  - Each hash must equal the same helper run on the parent.

## Validation

| Run | Tree | Result |
| --- | --- | --- |
| Baseline | `42f6708` (Simulation = `ead81bb`) + helpers only | Exit 0, 193 keys, legacy table and hashes printed |
| Run 1 | `162a06d` (step 1 on `42f6708`) | Exit 0, **197 keys**, the 3 milestone lines byte-identical, 4 hashes equal |
| Mutation (a): Grunt row 96 HP | `162a06d` + edit | **Caught**, exit 1: `Fixture failed: Grunt\|MaxHp equals the parent; expected=94; actual=96`. The 3 milestone lines did not change, so only this fixture catches it. |
| Mutation (b): `FirstMatchSimulation.IsCombat` reverted to the literal list | `162a06d` + edit | **Caught**, exit 1: `Fixture failed: an Idle Cleaver strikes an adjacent Footman for 16; expected=80; actual=96` |
| Parent baseline | `7a79c66` (AI-090) + helpers only | Exit 0, 200 keys, the same table. Only the `troops` hash moved (AI-090 Orc responders). |
| Run 2 | rebased on `7a79c66` | Exit 0, 204 keys, lines identical |
| Parent baseline | `a09451d` (AI-097, AI-089) + helpers only | Exit 0, 207 keys, the same table. All 4 hashes moved (AI-097 gather ticks). |
| Run 3 | `3249c5d` on `a09451d` | Exit 0, 211 keys, no `=0`. The milestone lines and the 4 hashes are byte-identical to the parent. |
| Parent baseline | `eb44dca` (AI-090 follow-up `b68d8de`, F-090-02) + helpers only | Exit 0, 209 keys, the same table. Only the `opening` hash moved. |
| **Run 4 (final)** | **`be6f053` on `eb44dca`** | **Exit 0, 213 keys (209 + 4), no `=0`. The milestone lines and the 4 hashes are byte-identical to the parent.** |
| **Mutations (a) and (b) re-run** | **`be6f053` + edit** | **Both caught, exit 1 each: (a) `Grunt|MaxHp equals the parent; expected=94; actual=96`; (b) `an Idle Cleaver strikes an adjacent Footman for 16; expected=80; actual=96`.** |

Final lines, identical on `eb44dca` and `be6f053`:
- `AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=`
- `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`
- `AI080_STATS line=raid tick=3000 outcome=none human_gathered=0/0/0 orc_gathered=1500/1855/875 trained=0/3 built=0/1 razed=0/0 killed=1/2 units_lost=2/1 buildings_lost=0/0 army=0/3 military=0/225`
- `AI080_STATS line=opening tick=1000 outcome=none human_gathered=390/630/300 orc_gathered=480/630/250 trained=1/2 built=1/1 razed=0/0 killed=0/0 units_lost=0/0 buildings_lost=0/0 army=3/3 military=225/225`
- Identity: `passive=3742:Defeat:6ba8a18af568606e`, `opening=4500:none:cb89dc322d7335ef`, `hall=3742:Defeat:56781c203e58f46a`, `troops=4500:none:f268f28632ed7be8`. On `a09451d` the opening hash was `b527a35e037c8a91`.

Notes on the results:
- **Milestones.** The brief's 258/1601/1954 is the pre-AI-097 line. AI-097 moved `war_barracks_ready` to 260 on the parent, and step 1 keeps it byte-identical, at 260/1601/1954. The passive Defeat stays at 3742.
- **Mutations.** Both first ran on the `ead81bb`-based commit `162a06d`, then again on the final commit `be6f053` (rows above).

Kind literals left in `Simulation/*.cs` outside `FirstMatchRaces.cs`:
- `grep` for exact quoted kind ids finds one comment, `FirstMatchSimulation.cs:69` (`state kind "Barracks" or "Farm"`).
- Every other hit is notice text:
  - `FirstMatchScout.cs`: 25, 27, 37.
  - `FirstMatchSimulation.cs`: 44, 49, 55, 58, 61, 141, 143, 198, 228, 269, 455, 457. Examples: "Only Peasants and Peons can gather.", "Only Footmen and Grunts can attack.", "Only the Human side can build here.".
  - `FirstMatchTroops.cs`: 149 (the wrong-producer text, which compares `kind` against the alias constants to choose the sentence) and 151.
- Seat literals (`team ==/!= 0/1`, `bank[1..5]`) in Simulation: none left.

## Checkpoint 2026-12-05 / Game Coder

- Status: Done for review (step 1). At the coordinator's request I rebased onto `eb44dca` (the AI-090 follow-up), regenerated the parent baseline, re-pinned the `opening` hash and re-ran the suite and both mutations on the final commit. Both commits are cherry-picked into the main checkout on `ai-004-first-unity-match`. Not pushed; the coordinator pushes.
- The 7 corrections stay as they are; the Architect rules on the two Peon ones during review.
- Exact next action: Game Reviewer reviews step 1 on the branch. Step 2 (`seats` block, `NewMatch(MatchSetup)`) should rebase on AI-087 step 0 if that has landed.

## Review

Game Reviewer (Opus), 2026-12-06. Gate: determinism and data integrity. Scope: `8691f63` against the parent `75eb989` (the same `unity/` tree as `eb44dca`), plus this report (`3f23f31`). The reviewed code was not edited. Runs used fresh worktrees `.tmp/ai093r-unity-20261206` (`8691f63`) and `.tmp/ai093r-parent-20261206` (`75eb989`). Both used Unity 6000.6.5f1 in batch mode, with `Library` copied from `.tmp/ai093s1-unity-20261205`.

**Verdict: Pass.** No Blocker and no Major findings. The default Human vs Orc match is byte-identical to the parent, and the table equals the parent except for the 7 listed corrections. **Keep all 7 corrections.** Step 2 may start once the coordinator files the Minor findings below as step 2 or follow-up items.

### Findings

No Blocker. No Major.

- **F-093-01 (Minor, fixture gap, observed).** Nothing tests the cross-race guard on building placement.
  - Where: `Buildable` in `FirstMatchSimulation.cs:103-107`.
  - Mutation A: I changed the return to `(role == Barracks || Range || Farm) && (role == Role.Farm || kind == Kind(RaceOf(s, team), role))`. This lets the Human seat place a `"Boar Farm"`.
  - Result: exit 0, all 213 keys `=1`. **The mutation survived.**
  - `races_orc_rows` checks that the Human seat rejects Hunting Grounds and War Barracks, but not Boar Farm. The Farm role has no negative case.
  - Impact: none in step 1, because the HUD only passes `"Farm"`. In step 2 this guard is all that stops an Orc player from placing Human buildings, or the reverse.
  - Follow-up (step 2): add a negative case for every role in both directions. The Human seat must reject `"Boar Farm"`. The Orc player seat must reject `"Barracks"`, `"Archery Range"` and `"Farm"`.
- **F-093-02 (Minor, step 2 readiness, not reachable now).** Runtime still matches kind names in two places:
  - `FirstMatchCombatFx.MaxHp` and `IsStructure` (`Runtime/FirstMatchCombatFx.cs:185-203`). `"Hunting Grounds"` contains none of `Hall`, `Farm`, `Barracks` or `Range`. It is therefore not a structure to the FX code, and `MaxHp` falls through to `FirstMatchTroops.MaxHp` = 96. Its HP bar and damage tiers would be wrong.
  - `FirstMatchRuntime.MaxHp` (`FirstMatchRuntime.cs:658-659`). Cleaver, Spearman, War Barracks, Boar Farm and Hunting Grounds fall back to 110. This extends the known Barracks/Farm `MaxHp` 110 open item.
  - Neither path is reached in step 1, because no new kind spawns in the default match.
  - Follow-up: the Runtime card that lands with step 2 or AI-092 should read `FirstMatchRaces` (`SpawnHp`, `BuildMaxHp`, `Of(kind).IsStructure`) instead of matching kind strings.
- **F-093-03 (Minor, step 2 readiness).** The `TrainWrongProducer` notice (`FirstMatchTroops.cs:149`) uses Human-only wording. For an Orc player, Grunt, Cleaver, Spearman and Peon all get the generic "That building cannot train it.". The player is never Orc in step 1. Follow-up (step 2): build the sentence from role and race, for example "Spearmen train at the Hunting Grounds.".
- **F-093-04 (Minor, design guard).** `Define` (`FirstMatchRaces.cs`) silently keeps the first row when a race registers a kind id that already exists. The comment says a shared id "must carry the same row", but nothing checks it. A later race could give `Scout` different values, and the change would be dropped without warning. Follow-up: have `races_role_lookup_total` check that every shared id gets an identical row from each race, or make `Define` throw when they differ.

### Checks against the claims

1. **Byte identity with the parent: verified, independently.**
   - I ran `FirstMatchFixtureVerifier.RunOpeningEconomy` on `8691f63`. Exit 0. The `AI004_OPENING_FIXTURES_SUCCEEDED` marker has 213 keys, all `=1`, including the 4 `races_*` keys.
   - Lines from that run:
     - `AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=`
     - `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`
     - Both `AI080_STATS` lines (`raid`, `opening`) match the lines in this report character for character.
   - The pinned hashes are only as good as where they came from, so I did not rely on them. On a clean `75eb989` worktree I added the coder's helper (`Ai093Row` … `Ai093Identity`, verbatim) plus a printer that is not committed, and ran it.
   - On the parent the printer gave `passive=3742:Defeat:6ba8a18af568606e`, `opening=4500:none:cb89dc322d7335ef`, `hall=3742:Defeat:56781c203e58f46a` and `troops=4500:none:f268f28632ed7be8`. The same printer gave identical values on `8691f63`.
2. **Seat and kind literals: verified.**
   - In `Simulation/*.cs`, `grep` for `team ==/!= 0|1`, `0|1 ==/!= team` and `bank[1..5]` finds nothing.
   - Quoted kind ids outside `FirstMatchRaces.cs` appear only in the comment at `FirstMatchSimulation.cs:69`.
   - Comparisons against kind constants remain only in the notice text (`FirstMatchTroops.cs:149`) and in `FirstMatchScout.Kind`. That one is the Scout id, which both races share by design (D3).
   - The remaining `u.kind == blade` / `headquarters` checks in `ThinkOrcs`, `HomeDefense` and `CallDefenders` compare against names resolved through the table, not literals.
   - `FirstMatchEconomy.cs` (the older `BuildingKind` model) is untouched and outside the card's scope.
3. **The role table is complete and correct: verified.**
   - All 14 legacy kinds: I diffed the table printed on the parent against the one printed on `8691f63`, row by row (21 values per kind and the 14 × 14 `ApplyHit` matrix). Exactly 7 cells differ: Peon `MaxHp` and `GoldCost`, and Boar Farm `BuildMaxHp`, `BuildTicks`, `BuildWood`, `BuildStone` and `Sight`.
   - The `Ai093Legacy` table pasted into the fixture equals my independently printed parent table byte for byte.
   - New rows against Phaser (`src/shared/units.ts`, `economy.ts`, `race-rules.ts`; Orc has no training override):
     - Cleaver 118 / 19 / 3 / 34 / 10 / 15, 105 gold, 120 ticks: Phaser orc `polearm` and `training.polearm`.
     - Spearman 66 / 13 / 1 / 123 / 9 / 17, 90 gold, 120 ticks: Phaser orc `ranged`.
     - Hunting Grounds 490 HP, armor 2, radius 24, 100 wood / 40 stone, 155 ticks: Phaser `range` and `buildings.range`.
     - Values that exist only in Unity (sight, foundation 98, placement radius 19) follow D3.
   - Printed `ApplyHit` values: Cleaver deals 16 / 18 / 17 to Cleaver / Spearman / Hunting Grounds, and Spearman deals 10 / 12 / 11 to the same targets. Each equals damage minus armor.
4. **The fixtures catch regressions: partly.**
   - Mutation B (my own choice; it differs from the coder's two): the `CallDefenders` responder filter resolves `Role.Polearm` instead of `Role.Blade` (`FirstMatchSimulation.cs:746`). **Caught**, exit 1, no success marker: `Fixture failed: Grunt #61 within 8 cells defends; expected=Defend; actual=Idle`. It was caught by the AI-090 `orc_defenders_idle_engage` fixture, not by an AI-093 key.
   - Mutation A **survived**; see F-093-01.
   - I did not re-run the coder's mutations (a) and (b).
5. **No `MatchState` or save-format change, and Runtime untouched: verified.**
   - `git diff 75eb989 8691f63 --stat` lists only `Simulation/` (6 files and the new `FirstMatchRaces.cs` with its `.meta`) and `Editor/FirstMatchFixtureVerifier.cs`.
   - `MatchState` (in `Runtime/FirstMatchRuntime.cs`) and everything else under `Runtime/` show no diff.
   - `Role` is never serialised.
   - The `.meta` GUID `d053c453…` is unique in the tree.
   - `git diff --check` is clean.

### Architect question: 7 corrections or 5. Ruling: keep 7.

- **Phaser reference.** Phaser `units.ts:25` gives `worker` 55 HP, and `economy.ts:91` gives it 60 gold, 95 ticks and 1 population. `economyStats` spreads into both `human` and `orc`, and `raceRules.orc` has no `training` override. A Phaser Peon is therefore exactly 55 HP and 60 gold, the same as a Peasant. D3's Worker row also says "Same as Human".
- **Not reachable before this step.** The legacy values 96 and 0 were fall-through defaults. No Peon was ever trained, and `NewMatch` passed 55 explicitly.
  - Before this step, Runtime already special-cased Peon as 55: `FirstMatchCombatFx.MaxHp:201` and `FirstMatchRuntime.MaxHp:659`.
  - `FirstMatchStats.Read` skips workers when it sums military gold.
  - So the correction changes no state, stats line or presentation in the default match. The parent and step 1 hashes are equal.
- **Reverting would add a bug.** Step 1 lets the Great Hall train Peons. With 5 corrections, a Peon would cost 0 gold, spawn at 96 HP and refund 0 when cancelled. That would be a free unit and a parity defect from the moment step 2 exposes it.
- **Keep all 7.** Both Peon corrections are listed in `Ai093Corrections` and pinned by `races_table_matches_legacy`. No deviation-register entry is needed, because this matches Phaser.

### Not verified and evidence gaps

- I did not run `npm run check` or `npm test`. No shared TypeScript changed (`src/` diff is empty).
- I did not re-run the coder's mutations (a) and (b) or the earlier rebase steps (`162a06d`, `3249c5d`, `be6f053`). The identity evidence in this review rests on my own parent-against-candidate run.
- No device or Web build. None was needed: this is a Simulation refactor and the default match is byte-identical.

### Checkpoint 2026-12-06 / Game Reviewer

- Status: Review done, verdict Pass. F-093-01 to F-093-04 are Minor and fall to step 2 or a Runtime follow-up. Corrections: keep 7.
- Changed files: this report only. The review worktrees `.tmp/ai093r-unity-20261206` and `.tmp/ai093r-parent-20261206` hold uncommitted reviewer printers and logs; they can be deleted.
- Exact next action: the coordinator marks AI-093 step 1 reviewed and adds F-093-01 (negative placement cases in both directions), F-093-03 and F-093-04 to the step 2 acceptance. F-093-02 goes to the Runtime card that lands with step 2 or AI-092.
