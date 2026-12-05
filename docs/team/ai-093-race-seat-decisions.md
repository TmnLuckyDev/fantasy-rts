# AI-093A Architect decisions: race choice and the player seat (play as Orc)

Owner: Game Architect (Opus). Date 2026-12-05. Branch `ai-004-first-unity-match` at `d026a42`. Read-only assignment: no code, backlog or checkpoint edits, no commit, no Unity run.

## Recommendation

1. **Seat model (A): the player always holds seat 0, the west base. Each seat has a race.** Team 0 stays "player seat, west" and team 1 stays "computer seat, east". The race of a seat is a separate value. An Orc player gets the west base, Peons, Grunts and a Great Hall. The Human computer gets the east base and runs the same AI-009 script with Human names. This differs from Phaser, where Orc always sits east (deviation **D-093-01**). It is the only option that keeps all 180 keys, both milestone lines and the AI-084 evidence valid without edits. It also turns AI-094 from a "seat-generic brain" into a small difficulty card.
2. **Save:** add one optional, versioned block `seats` (`version`, `races[2]` indexed by team, `difficulty`) using the AI-080 pattern. `revision` stays 1 and `MatchSaveStore` does not change. A missing or damaged block is repaired by inferring each team's race from its own kinds, which falls back to Human vs Orc, Normal.
3. **Kind ids:** keep the display strings as the stored ids (`"Grunt"`, `"War Barracks"`). Add one `FirstMatchRaces` table that maps each kind string to a race-neutral **role**, plus per-kind stats. Every rule asks by role. Saves, fixtures and golden JSON do not change.
4. **Visibility branches on seat, never on race.** `TeamSees` / `TeamSeesCell` are the only fog readers. Seat 0 uses the persisted fog and seat 1 uses live sight. The computer scripts act on seat 1 only, and a fixture proves they never touch seat 0.
5. **The computer trains no ranged unit,** for either race or any difficulty, until AI-091 lands. D-086-01 trigger 3 therefore does not fire. Trigger 2 is clarified: it means the *computer seat*. A player's Orc Spearman mirrors the accepted Human Archer.
6. **Starting material:** keep the AI-009 small start **per seat**, for any race. Phaser's 300/180/120 plus nine units goes to the later skirmish ruleset.
7. **Difficulty:** the player sees one choice (Easy / Normal / Hard). It maps to three computer knobs: first-wave tick, wave size and think cadence. **Normal is byte-identical to today.** Worker target is deferred.
8. **Bundling:** every Simulation card in this chain is byte-identical for the default setup (Human, Normal), except AI-090. That separates the evidence. One frozen candidate runs the AI-082 11-run plan once (triggered by AI-090), plus a 4-run Orc-player set and 2 difficulty runs. A card that lands after the freeze re-runs only its own set.

AI-092 gets a stable call now: `FirstMatchSimulation.NewMatch(MatchSetup setup)`. The exact `MatchSetup` file is in [section 3](#3-interface-for-ai-092-define-now).

## Evidence read

- [AI-088 spec](ai-088-match-setup-race-animations.md) section 5, decisions 1-8, and cards AI-092 to AI-095. The file was uncommitted when I read it and is in `d026a42` now.
- [AI-086 decisions](ai-086-ranged-and-orc-defense-decisions.md): D-086-01 and its triggers, the AI-090 card (`TeamSees`, responder rules by team), the AI-091 step 0, and the victory-line re-run rule.
- [AI-080 stats](ai-080-match-stats.md): the optional versioned block under `revision = 1`, normalised with `Ensure`.
- [AI-009 rules](ai-009-first-slice-rules.md): the starting fixture table (ids 1-11, banks `45/55/20` and `75/55/20`, used `5/4`), the Orc script, and the deviations.
- [AI-082 ruling](ai-069-victory-replay.md#ai-082-gameplay-ruling): the revised Line A gate (Victory 3/3, median ≤ 3400, max ≤ 3600, ≤ 6 lost with median ≤ 5, Town Hall ≥ 1200), and the passive Defeat by 4500. Milestones are 258 / 1601 / 1954 and the passive Defeat is at 3742.
- Code at `d026a42`:
  - `Simulation/FirstMatchSimulation.cs`:
    - `NewMatch` (14-23): ids by seat.
    - `TryBuild` `team != 0` (76) and the kind whitelist (77).
    - `PlacementError` reads the seat-0 fog (103, 113).
    - `SlotFree`, `Taken` and `HostileUnitAt` (311, 594, 605) treat seat 1 as seeing every cell.
    - The `AttackTick` dead-target check (624).
    - `Strike` hook (709), `CallDefenders` and `DefenseTarget` (722, 741), `CanSee` (763).
    - `ThinkOrcs` (768-791): ids 8/9/10, site (26,9), `bank[3..5]`, `"Grunt"` and `"War Barracks"` literals.
    - `HomeDefense` (796-836): `"Great Hall"`, `"Grunt"`, `e.team != 0`.
    - Outcome from ids 1 and 7 (353-355), `DepositFor` by seat (879-883), and the kind predicates (886-888).
  - `FirstMatchTroops.cs`: `KindAt` returns `team == 0 ? "Footman" : "Grunt"` (50). `Trains` and the build tables compare `== "Farm"` (34-38), so `"Boar Farm"` would get Barracks values today.
  - `FirstMatchCombat.cs`: per-kind literals (22-86).
  - `FirstMatchVisibility.cs`: `Radius` gives `"Boar Farm"` 5, not 4 (56-57).
  - `FirstMatchScout.cs`: `Hall()` and `ProductionTick` use `"Town Hall"` only, and `Tick` uses `team != 0`.
  - `FirstMatchStats.cs`: arrays by team, and `Trained` compares against the worker literals.
  - `Runtime/FirstMatchRuntime.cs`:
    - `MatchState` (19-30), with the default bank and used values.
    - `Issue` and `IssueGroup` with team 0 (212, 230).
    - The legacy `BuildHuman`, `BuildFarm` and `TrainHuman` (517-521) write `"Barracks"` and `"Farm"` directly.
    - `MaxHp` (515) and the minimap colour by team (512).
  - `Runtime/MatchSaveStore.cs:118-139`: `revision == 1`, `bank.Length == 6`, `used.Length == 2`, team in 0..1.
  - `Runtime/AshAndIronPresentation.cs:169-181`: art keyed by team.
  - `Runtime/FirstMatchSelection.cs`: team 0 and the kind literal counts.
- The AI-099 working diff in `.tmp/ai099-unity-20261205` (uncommitted, read only): `KindAt` for the `"Town Hall"` queue now uses Peasant bits.
- Phaser:
  - `src/shared/units.ts:34-55`: Orc blade 94/23, ranged range 123, polearm 118 HP / armor 3.
  - `src/shared/protocol.ts:42,50-57`: faction names and the Orc name table.
  - `src/server/computer.ts:12-16`: plans.
  - `src/server/computer.ts:329-359`: intruder response, guard and wave.

Verified facts are the readings above. I ran nothing. Counts from `grep` at `d026a42`:
- 26 seat literals (`team ==/!= 0/1`) in `FirstMatchSimulation.cs`;
- 16 in `FirstMatchRuntime.cs`;
- 31 in the verifier;
- 32 `NewMatch()` calls in the verifier;
- 14 `humanVisibility` reads in `FirstMatchSimulation.cs`.

Statements about future traces are predictions.

## 1. Decisions

### D1. Seat, team and race: option (A)

**Ruling:** keep the meaning of team 0 = player seat (west, ids 1-6) and team 1 = computer seat (east, ids 7-11). Add a race per seat. Replace every literal `0` or `1` that means "player" or "computer" with `FirstMatchRaces.PlayerTeam` or `ComputerTeam`. These are constants, not stored fields.

| Criterion | (A) player = seat 0, race per seat | (B) Phaser `playerTeam` + `races[2]` |
| --- | --- | --- |
| Change size | Seat literals become named constants with no behaviour change. Kind checks go through roles. The computer script swaps names. | Every seat literal becomes `s.playerTeam`, which changes behaviour when the player is Orc. The seat-0 fog must follow the player. The computer script's site (26,9), the waypoints `{24,19,14,9}` and the builder ids must be mirrored for a computer at seat 0. |
| Fixtures (180 keys, 32 `NewMatch()`) | Untouched. The default setup is the same state. | Untouched for Human. An Orc player needs a second, mirrored copy of every seat-dependent fixture. |
| Evidence | The AI-027 and AI-083 lines stay valid. The Human computer runs the *same* geometry, so its economic milestones must equal the Orc ones (a strong fixture). | A Human computer at the west seat has a new script geometry, so new milestone evidence is needed for both seats. |
| Save | One block: `races` and `difficulty`. | The same block plus `playerTeam`, and the `humanVisibility` meaning changes with `playerTeam`. |
| Phaser parity | Orc sits west (D-093-01). The map is mirror-symmetric: halls (5,13)/(30,13), mines (2,9)/(33,9), wood (2,17)/(33,17), stone (9,18)/(26,18). Only the orientation differs. | Exact. |
| Online later | Online authority is the Node server (Phaser seats). Unity's offline Simulation is not the authority. If Unity ever needs a second local seat, B is a mechanical follow-up: add `seats.playerTeam` (block version 2) and turn the constant into `PlayerTeam(s)`. All sites are already routed through one name. | Ready now, paid for now. |

(A) gives the same player experience: same camera start, same HUD side, same pathing. It also keeps the evidence. B's only gain is the Orc-east orientation, which costs a second script geometry. **D-093-01** (recorded deviation): in the Unity offline match the player always holds the west seat, whatever their race. Revisit when AI-092 offers a "swap sides" choice or Unity runs a second local seat.

Consequences of (A):
- `Victory` and `Defeat` remain relative to seat 0, which is the player. `ResolveOutcome(id 1 alive, id 7 alive)` does not change.
- `DepositFor`, the spawn cells, the checkpoint build cells, `RaidTick` waypoints and the computer site (26,9) stay seat-based. They do not change.
- The AI-090 responder rules are keyed by team. Read them as player seat (full parity) and computer seat (Guard, Raid and Attack excluded). They hold for either race unchanged.

### D2. Save shape: optional versioned `seats` block

New file `Simulation/FirstMatchRaces.cs`. Add one field to `MatchState`, after `stats`:

```csharp
[Serializable]
public sealed class MatchSeats
{
    public int version;                                          // FirstMatchRaces.SeatsVersion = 1; 0 = missing (pre-AI-093 save)
    public string[] races = { MatchSetup.Human, MatchSetup.Orc }; // by team: [0] player seat (west), [1] computer seat (east)
    public string difficulty = MatchSetup.Normal;                // computer seat: "easy" | "normal" | "hard" (used from AI-094)
}
// MatchState:
public MatchSeats seats = new MatchSeats(); // AI-093: optional, versioned (FirstMatchRaces.Ensure)
```

Race and difficulty ids are lower-case strings that equal Phaser's `Race` and `Difficulty` ids, so they are stable on the wire later. Do not use a C# enum, because JsonUtility writes enums as ints.

`FirstMatchRaces.Ensure(MatchState s)` is pure and never throws. It runs:
- in `NewMatch`;
- at the top of `Step`, after the terminal check and next to `FirstMatchStats.Ensure`;
- inside `RaceOf`, so a terminal save reads correctly.

Its cases:

| Case | Result |
| --- | --- |
| `version >= 1`, `races` non-null with length 2, both ids known, `difficulty` known | Kept unchanged. Mirror pairs are allowed in the data. |
| Version 0 (key missing), or any malformed part | `version = 1`. Each `races[t]` is **inferred** from team `t`'s own entities: the headquarters kind first, then any race-unique kind in `units` or `buildings` (lowest id first), else the seat default (`human` for 0, `orc` for 1). An unknown difficulty becomes `normal`, and a known one is kept. |

- Every pre-AI-093 save infers Human vs Orc, Normal. That matches what was played.
- A damaged Orc-player save infers Orc vs Human.

`MatchSaveStore` is unchanged:
- `IsValid` keeps `revision == 1`.
- An older build ignores the `seats` key and would run an Orc-player save with Human rules for the computer script. Old builds are not shipped to users, so this is accepted forward compatibility, the same as AI-080.
- Do not rename `humanVisibility`. It is a save key. It now means "the seat-0 (player) fog", so document that at the field.

### D3. Kind ids: keep strings, add a role table

| Option | Cost | Ruling |
| --- | --- | --- |
| Race-neutral ids stored (`"blade"`) plus a name table | Migrates every saved `kind`. Breaks golden JSON, every fixture that reads `.kind`, presentation keys and the AI-080 `Destroyed` stats inputs. | Rejected |
| **Display strings stay the stored ids, and `FirstMatchRaces` derives the role** | Two kind names collide: `Scout` (both races) and `Siege Engine`/`Support` (out of scope). The race of an entity therefore always comes from `races[team]`, never from its kind. | **Chosen** |

Table contents:
- `enum Role { Worker, Blade, Polearm, Ranged, Scout, Headquarters, Barracks, Range, Farm }`. It is for code only and is never serialised.
- `Kind(race, role)`.
- `RoleOf(kind)`.
- One stats row per kind string: hp, damage, armor, base range, radius, cooldown, sight, gold, wood, stone, train or build ticks, foundation hp, population use, producer role.

All predicates and stat functions become lookups:
- `IsWorker`, `IsCombat`, `IsHeadquarters`;
- `FirstMatchCombat.*`, `FirstMatchTroops.*`, `FirstMatchVisibility.Radius`, `BuildRadius`, `RepairMaxHp`;
- `FirstMatchStats.Trained`, `PopulationLimit`.

Producer queues resolve the trained kind as `Kind(RaceOf(s, producer.team), role)`:
- Barracks role: Blade, with the polearm bit giving Polearm.
- Range role: Ranged.
- Headquarters role: Scout, with the AI-099 worker bit giving Worker.

| Role | Human | Orc | Orc values (Phaser `units.ts`; Unity-only values unchanged) |
| --- | --- | --- | --- |
| Worker | Peasant | Peon | Same as Human. |
| Blade | Footman | Grunt | 94 HP, range 23 (already in Unity). |
| Polearm | Pikeman | **Cleaver** (new) | 118 HP, armor 3. Damage 19, range 34, radius 10, cooldown 15, 105 gold, 120 ticks and sight 5 are the same as Pikeman. |
| Ranged | Archer | **Spearman** (new) | Range 123. 66 HP, damage 13, armor 1, radius 9, cooldown 17, 90 gold, 120 ticks and sight 6 are the same as Archer. |
| Scout | Scout | Scout | Same. |
| Headquarters | Town Hall | Great Hall | Same. |
| Barracks | Barracks | War Barracks | Same. |
| Range | Archery Range | **Hunting Grounds** (new) | Same as Archery Range: 490 HP, armor 2, radius 24, 100 wood / 40 stone, 155 ticks, foundation 98, sight 4, placement radius 19. |
| Farm | Farm | Boar Farm | Same as Farm. |

- Unity has one combat pace, so Phaser's per-race speeds are not modelled. That deviation already exists for Human kinds.
- Reach check (integer, against a radius-9 target):
  - Spearman `(123+9)^2 = 17424`, so it reaches d2 = 17 (17408) but not d2 = 18 (18432).
  - Archer `136^2 = 18496`, so it reaches d2 = 18.
- **Intentional corrections, unreachable in the AI-009 script.** No Orc Farm is ever built today, so these change no trace:
  - `"Boar Farm"` sight goes from 5 to 4.
  - `"Boar Farm"` `BuildTicks`, `BuildMaxHp`, `BuildWood` and `BuildStone` go from the Barracks values to the Farm values.

### D4. Visibility: one seat-based source

- `public static bool TeamSees(MatchState s, int team, MatchUnit target)`:
  - The player seat reads `FirstMatchVisibility.At(s.humanVisibility, target.x, target.y) == 2`.
  - The computer seat reads `FirstMatchVisibility.Sees(team, target, …)` (live sight, AI-027).
  - AI-090 defines this function as specified in AI-086. AI-093 adopts it.
- `public static bool TeamSeesCell(MatchState s, int team, int x, int y)` is new in AI-093 and is used for occupancy:
  - The player seat reads the persisted fog `== 2`.
  - The computer seat returns `true`. This keeps today's `SlotFree`, `Taken` and `HostileUnitAt` behaviour byte-identical. Computer pathing has always treated every cell as known, which is existing AI-009/AI-027 behaviour and not a new leak.
- After AI-093:
  - `CanSee`, `CanTarget`, the `AttackTick` dead-target check, `CallDefenders`, `DefenseTarget`, `SlotFree`, `Taken` and `HostileUnitAt` call only these two helpers.
  - The `PlacementError` hidden test and the Scout read the player fog, because they are player-only paths. Each gets an `// AI-093: player seat` comment.
- Branch on **seat**, never on race. Under (A) the player is always seat 0, so an Orc player gets the persisted fog and the Human computer gets live sight, with no new code path.
- **Role scripts never run on a player seat.** `ThinkOrcs` (renamed `ThinkComputer`, with `ThinkOrcs` kept as a forwarding alias for the fixtures), `HomeDefense` and the raid wave act only on `ComputerTeam`. Every write in them is guarded by `team == ComputerTeam`. A fixture proves that the player seat is unchanged across every think (see step 3).

### D5. Computer Archers before AI-091: No

- The first-cut computer is the AI-009 script with race names. It trains the Blade role only (3 living or queued), for both races and every difficulty. It builds no Range and trains no Polearm. D-086-01 **trigger 3 does not fire.**
- **Clarification of D-086-01 trigger 2 (amendment D-093-02).** "Any ranged kind on the Orc side" means *on the computer seat*. A player-controlled Orc Spearman mirrors the player's Human Archer. It sits under D-086-01 as it stands: functional checks only, no balance claim involving ranged units.
- Computer Polearm and Ranged recruiting goes to a later card. The ranged part needs AI-091 first. Phaser's `recruit` table (`blade, blade, polearm` / `ranged, ranged, marksman`) is the reference.

### D6. Starting material: the AI-009 start per seat, any race

| Seat | Entities (ids, cells as AI-009) | Bank | Used / limit |
| --- | --- | --- | --- |
| 0 player | #1 HQ (5,13); #2-#4 Worker; #5-#6 Blade | 45 / 55 / 20 | 5 / 10 |
| 1 computer | #7 HQ (30,13); #8-#10 Worker; #11 Blade | 75 / 55 / 20 | 4 / 10 |

- Names and HP come from `Kind(races[seat], role)`. An Orc player gets 3 Peons and 2 Grunts at 94 HP. A Human computer gets 3 Peasants and a Footman at 96 HP.
- The asymmetry is the AI-009 seat handicap, not a race property, so it stays per seat.
- Phaser's 300/180/120 and the 3 blade + 2 ranged + 1 polearm + 3 worker start belong to the **skirmish ruleset** (heroes, large battles). That keeps the AI-009 fixtures and `first-land` stable, as the product direction requires. Using it here would invalidate every economy fixture and the AI-084 sign-off, and it would start the player with ranged units (D-086-01 trigger 1).
- **D-093-03** (recorded deviation): the race-choice match uses the AI-009 seat start, not Phaser's.

### D7. Difficulty: one choice, three knobs

The setup screen shows Easy, Normal and Hard. The Simulation maps the choice to these values for the computer seat:

| Knob | Easy | Normal (= AI-009 today) | Hard | Phaser reference (`computer.ts:12-16`) |
| --- | --- | --- | --- | --- |
| Think cadence, ticks | 40 | 20 | 20 | cadence 2 / 1 / 1 s |
| First-wave tick (`RaidStartTick`) | 2240 | 1600 | 1240 | first 105 / 75 / 58 s; ratios 1.40 / 1 / 0.773 applied to 1600, rounded to the cadence |
| Wave size (raiders sent together) | 2 | 2 | 3 | wave 5 / 7 / 10 |
| Blade target (guard + wave) | 3 | 3 | 4 | guard 3 / 3 / 4 |

- **Normal must be byte-identical.** `AI027_ORC_MILESTONES`, `AI083_PASSIVE` and `AI080_STATS` must not change.
- **Worker target is deferred.** The Unity computer trains no workers today, so Normal's value is "none". Adding worker training is a new computer behaviour that needs AI-099 on both halls and a second evidence set. It can go into a later "computer economy" card.
- Phaser's wave `interval` is not adopted. Unity sends the next pair once both raiders are dead (AI-009).
- **Pre-declared fallback (Hard only).** If the passive-line trace shows Hard's first raid later than Normal's 1601 (four Blades not ready by 1240), Hard becomes wave 2 / target 3 / first wave 1240. That is the only lever allowed without a new decision. It is recorded with the trace.

### D8. Bundling and re-runs

Rule refinement, extending the [AI-086 re-run rule](ai-086-ranged-and-orc-defense-decisions.md#victory-line-re-run-rule):
- A Simulation card must leave **all** existing keys and the three milestone lines byte-identical for the default setup (Human player, Normal). If it does, it does **not** invalidate the Human victory sign-off.
- The card brings its own evidence set instead. AI-093 brings the Orc-player set and AI-094 brings the difficulty set.
- AI-090 is the only card in the chain that changes default behaviour by design, so it triggers the full 11-run plan.

One frozen candidate, **C-RACE**, contains:
- AI-081 (`264b214`), AI-099, AI-090, AI-093 steps 0-4, AI-094 if ready;
- AI-087 with the AI-085 wiring, AI-092 with Orc enabled, the AI-095 minimum, and AI-089.

| Set | Runs | Gate (pre-declared, before any run) | Owner |
| --- | --- | --- | --- |
| AI-082 (d) 11-run plan, Human, Normal | 11 | As in AI-082. The AI-086 bystander-cap fallback is the only lever. | Game Playtester, then RTS Gameplay Expert (AI-021) |
| Orc-player Line A (the AI-065 Line A script with Orc buttons), Normal | 3 | The revised Line A numbers: Victory 3/3, median ≤ 3400, max ≤ 3600, ≤ 6 lost (median ≤ 5), Great Hall ≥ 1200 | Same |
| Orc-player passive, Normal | 1 | Defeat by tick 4500. This is also a deterministic fixture. | Same |
| Difficulty smoke, Human Line A, Easy and Hard | 2 | Descriptive. The outcome is reached, the first raid happens at the pinned tick, and nothing crashes. AI-021 records feel notes. No numeric gate. | RTS Gameplay Expert |

- If an Orc-player row fails, it comes back to the Architect as a balance finding, with traces. Do not fix it by retuning Grunt or Footman stats or by weakening AI-076 or AI-090.
- If AI-094 misses the freeze, the difficulty row stays disabled in AI-092 and C-RACE ships with Normal only. When AI-094 lands later, only its 2 runs and its fixtures are needed.
- The same holds for AI-093 after the freeze: only the 4 Orc runs.

## 2. Cards and order of operations

Single-writer rules:
- `FirstMatchSimulation.cs`, `FirstMatchTroops.cs` and the verifier have **one Simulation writer at a time**, in this order: AI-099, then AI-090, then AI-093 steps 1-3, then AI-094.
- `FirstMatchRuntime.cs` keeps its existing single-writer lock: AI-075, then the step-0 window, then AI-087/085, then AI-092 enable, then AI-095.
- The two chains run in parallel.

```
Simulation chain:  AI-099 ─► AI-090 (staging; merge after the AI-084 verdict) ─┐
                            └► AI-093 s1 ─► s2 ─► s3 ─► AI-094 ───────────────┤
Runtime chain:     AI-075 ─► AI-093 s0 (move-only window) ─► AI-087/085 ─► AI-093 s4 (race wiring; fold into AI-087 if open)
                   AI-092 (in progress, MatchSetup.cs now) ─► flip to NewMatch(setup) after s2 ─► enable Orc after s3 + AI-095 min
                                                                                                   └─► freeze C-RACE ─► 17 runs
```

- AI-093 steps 1-3 and AI-094 are byte-identical for the default setup. They may **merge after review without waiting for the AI-084 verdict**. Only AI-090 waits.
- Whichever of AI-090 and AI-093 s1 starts second rebases on the other. AI-090's diff is about 30 lines, so AI-090 should be the one to rebase if both are open.

### AI-093 step 0: move `MatchState` and `MatchUnit` to Simulation (the AI-091 step 0)

- **Owner:** whoever holds the `FirstMatchRuntime.cs` lock at a commit boundary. Expect about 15 minutes. Any Game Coder.
- **Scope:** exactly the AI-086 step 0. Move lines 9-30 into `Simulation/FirstMatchState.cs`. Keep the namespace `AshAndIron.Game`, every field, every initializer and the attributes. No other edit goes in that commit.
- **Acceptance:**
  - the key count is unchanged;
  - the three milestone lines are byte-identical;
  - a save from the previous build at tick 400, continued to tick 1000, gives byte-identical JSON in both builds.
- This step is optional for AI-093, because a one-line field add in the Runtime file also works. It is recommended because AI-091 and AI-093 both add `MatchState` fields, and the move takes them off the contended file for good.

### AI-093 step 1: race table and role refactor, byte-identical

- **Owner:** Game Coder (Opus). Game Reviewer reviews.
- **Dependencies:** AI-099 committed. AI-090 may come before or after (see the rebase rule).
- **Scope:**
  - New `Simulation/FirstMatchRaces.cs` with the `Role` table, `Kind`, `RoleOf`, the per-kind stats and the constants `PlayerTeam = 0` and `ComputerTeam = 1`.
  - Route every kind literal and seat literal in `Simulation/*.cs` through the table and the constants. That includes the AI-099 Hall rows (Headquarters role, so the Great Hall trains Peon and Scout).
  - Add the Orc rows for Cleaver, Spearman and Hunting Grounds.
  - **No `MatchState` change, no save change, no Runtime change.**
  - The races are still implicitly `{human, orc}`: `RaceOf` returns the seat default until step 2.
- **Fixtures (`// AI-093` block):**
  - `races_table_matches_legacy`:
    - Generate on the parent commit a literal table of every pre-refactor function value for the 14 existing kinds (AI-099 adds a Hall queue bit, not a kind). Cover `MaxHp`, `BuildMaxHp`, `FoundationHp`, `BuildTicks`, `BuildWood`, `BuildStone`, `GoldCost`, `TrainTicks`, `BaseRange`, `Radius`, `CooldownTicks`, `UsesPopulation`, `IsWorker`, `IsCombat`, `IsHeadquarters`, sight radius, `BuildRadius` and `RepairMaxHp`.
    - Add the full attacker × target `ApplyHit` damage matrix.
    - Paste the table into the fixture. After the refactor, every value must be equal except the five `"Boar Farm"` corrections in D3. List those five in the report.
  - `races_orc_rows`:
    - Cleaver, Spearman and Hunting Grounds values as in D3.
    - Spearman reaches a Footman at d2 = 17 but not at 18. Archer reaches at 18.
    - Damage: Cleaver to Footman 16, Footman to Cleaver 12, Pikeman to Grunt 16, Footman to Pikeman 11.
  - `races_role_lookup_total`: every kind in the table round-trips `Kind(race, RoleOf(kind)) == kind` for its race. `Scout` maps to the Scout role for both races.
- **Acceptance:**
  - All earlier keys are green and the new keys are added.
  - `AI027_ORC_MILESTONES`, `AI083_PASSIVE` and `AI080_STATS` are byte-identical to the parent.
  - Two mutations are caught: (a) the Grunt row uses 96 HP; (b) `IsCombat` is reverted to the literal list, so Cleaver cannot attack.
  - In the report, list the `grep` hits for the human and orc kind literals left in `Simulation/*.cs` outside `FirstMatchRaces.cs`. Only notice texts are allowed.

### AI-093 step 2: `seats` block, `NewMatch(MatchSetup)` and player-seat build and train

- **Owner:** Game Coder (Opus, save format). Game Reviewer reviews.
- **Dependency:** step 1.
- **Scope:**
  - Add `MatchSeats` and `Ensure` (D2), `RaceOf`, `SetupOf`, `FactionName` and `Resolve` (section 3).
  - `NewMatch(MatchSetup)` spawns names and HP per D6.
  - `NewMatch()` becomes `NewMatch(new MatchSetup())`.
  - `TryBuild` accepts only the acting player seat's race names: `Kind(RaceOf(s, team), Barracks | Farm | Range)`. The `team != PlayerTeam` reject keeps its code and text.
  - `BuildAtCheckpoint` uses roles.
- **Fixtures:**
  - `setup_default_equals_legacy`:
    - `ToJson(NewMatch(new MatchSetup())) == ToJson(NewMatch())`.
    - With the `"seats":{…}` member removed, it equals a golden JSON string captured on the parent commit.
  - `setup_orc_player_start`:
    - #1 `Great Hall` at team 0, 1500 HP; #2-#4 `Peon`, 55 HP; #5-#6 `Grunt`, 94 HP.
    - #7 `Town Hall`; #8-#10 `Peasant`; #11 `Footman`, 96 HP.
    - Banks `45/55/20/75/55/20`, used `5/4`.
    - `seats = {1, [orc, human], normal}`, with the seat-0 fog seeded from the Orc units.
  - `setup_resolve`:
    - An empty opponent resolves to the opposite race.
    - Unknown or null fields fall back field by field to `human`, the opposite race and `normal`.
    - `orc` vs `orc` is accepted: smoke run to 600 ticks with no exception.
  - `orc_player_builds_and_trains`:
    - With a funded bank, `TryBuild(0, 2, "War Barracks", 9, 9)` and `TryBuild(0, 3, "Boar Farm", 9, 16)` are accepted at 90/45 and 70/20.
    - `"Barracks"` from an Orc player returns `unknown_kind`.
    - A completed War Barracks trains `Grunt` and `Cleaver` and rejects `Footman` with `wrong_producer`.
    - Hunting Grounds trains `Spearman`.
    - The Great Hall trains `Scout` and `Peon`.
    - A completed Boar Farm lifts the limit from 10 to 20.
  - `seats_old_save_loads`:
    - A tick-400 default save with `seats` stripped loads as `Current` and is normalised to `{1, [human, orc], normal}`.
    - Continued to tick 1000, it is byte-identical to the straight run.
  - `seats_damaged_infers`: on an Orc-player save, each of these infers `[orc, human]` with no throw, and `IsValid` stays true:
    - `races = ["elf","orc"]`;
    - `races` of length 1;
    - `races = null`.

    Separately, `difficulty = "nightmare"` becomes `normal`.
  - `seats_save_restore_orc`: an Orc-player passive run, saved and restored at ticks 0, 400, 1000 and 1601 and at the terminal tick, equals the straight run.
- **Acceptance:**
  - All keys are green and the milestone lines are byte-identical.
  - Two mutations are caught: (a) `Ensure` resets to `[human, orc]` instead of inferring; (b) the spawn uses seat-default names.

### AI-093 step 3: race-generic computer script and the seat-only visibility seam

- **Owner:** Game Coder (Opus). Game Reviewer reviews.
- **Dependencies:** step 2, and AI-090's `TeamSees` (if AI-090 is not in yet, step 3 adds `TeamSees` exactly as AI-086 specifies and AI-090 adopts it).
- **Scope:**
  - Rename `ThinkOrcs` to `ThinkComputer` and keep a `ThinkOrcs` alias.
  - `ThinkComputer` and `HomeDefense` read names, costs and the headquarters through `Kind(RaceOf(s, ComputerTeam), role)` and the table.
  - Banks are read as `bank[ComputerTeam*3 + r]`.
  - Ids 8/9/10, the site (26,9) and the waypoints do not change.
  - Add `TeamSeesCell` and convert every site listed in D4.
- **Fixtures:**
  - `computer_human_milestones`, on an Orc-player passive run:
    - `first_gold`, `first_wood`, `first_stone`, `barracks_paid`, `war_barracks_ready` (the Barracks for a Human computer), `reinforcements_done` and `first_raid` **equal** the `AI027_ORC_MILESTONES` values. The economy is seat-based and the costs are equal.
    - `hq_attacked` and the passive end tick are pinned from the first trace and printed as `AI093_HUMAN_COMPUTER`. The values differ because Grunt has 94 HP and range 23 against Footman 96 and 24.
  - `orc_player_passive_defeat_by_4500`: a hard gate.
  - `computer_never_orders_player`:
    - For 4500 ticks in both setups, at every think tick, the team-0 entities serialised before and after `ThinkComputer(s)` are identical.
    - Mutation: let the script set `Gather` on ids 2-4. It is caught.
  - `orc_player_fog`, with the player as Orc:
    - A Peon hidden in the seat-0 fog but inside a Human computer unit's live sight is a valid computer target.
    - A Peon visible in the seat-0 fog but outside all computer sight is not targeted.
    - The Human computer's `CallDefenders` (AI-090) is unaffected by `humanVisibility`.
- **Acceptance:**
  - All keys are green and the milestone lines are byte-identical.
  - Mutation: `TeamSees(…, 1, …)` reads `humanVisibility`. It is caught by `orc_player_fog` and AI-090's `orc_defenders_fog_no_leak`.

### AI-093 step 4: Runtime race wiring

- **Owner:** the Runtime writer. Fold it into AI-087 if AI-087 is still open, otherwise make it a separate small commit under the lock.
- **Dependency:** steps 1-2.
- **Scope:** Runtime sites only. Presentation art stays in AI-095.
  - HUD build and train buttons:
    - labels and kinds come from `Kind(RaceOf(state, PlayerTeam), role)`;
    - the legacy `BuildHuman`, `BuildFarm` and `TrainHuman` direct writes (517-521) are replaced by `TryBuild` and `FirstMatchTroops.Train`. AI-085 and AI-087 already plan this.
  - `MaxHp` (515) comes from the table.
  - `FirstMatchSelection` counts and plurals go through roles.
  - The notice texts "Orc Hall" (424), "Town Hall" (234) and "Footmen" (251, 253) use the enemy and own names.
  - The minimap dot colour follows the race (D-093-04 below).
- **Acceptance:**
  - With an Orc player, no HUD path creates a Human-named entity on team 0. Test this as a fixture over the HUD handlers where they are static, and otherwise with one played check.
  - The default-setup Runtime is unchanged, apart from what AI-087 already changed. Recalibrate the driver if layout moves.

### AI-094: computer difficulty (redefined under option A)

- **Owner:** Game Coder (Sonnet is enough, because the values are fixed here). Game Reviewer reviews.
- **Dependency:** AI-093 step 3.
- **Scope:** a `FirstMatchDifficulty` table per D7, read from `s.seats.difficulty`.
  - `Step` calls think when `s.tick % ThinkTicks(s) == 0`.
  - The wave uses `FirstWaveTick`, `WaveSize` and the blade target.
  - No save change, because the field already exists from step 2.
- **Fixtures:**
  - `difficulty_normal_identical`: the three milestone lines and all keys are unchanged.
  - `difficulty_first_raid`: passive runs for both races of the computer.
    - Easy's first raid is at or after 2241 and Hard's is before 1601.
    - Pin the exact ticks and wave sizes (2 and 3) in `AI094_DIFFICULTY`. If Hard is not before 1601, apply the D7 fallback and record the trace.
  - `difficulty_passive`: pin the passive outcome and tick for Easy and Hard. Normal stays at 3742.
  - `difficulty_save_restore`: a Hard match saved and restored at 1240, 1241 and 2000 equals the straight run.
  - `difficulty_never_orders_player`: the step 3 check, for Easy and Hard.
- **Acceptance:** all keys are green, Normal is byte-identical, and one mutation is caught: Easy cadence ignored.

### AI-095: race-aware art lookup (minimum required for C-RACE)

- The AI-088 card stands, with one addition. Art keys use `RaceOf(s, u.team)`, not `team == 0`. An Orc player must see Orc art on their own units.
- **D-093-04:** team colour, minimap dots and HP-bar colour follow the race, as in Phaser where each faction keeps its colour. Mirror matches would then show both sides in the same colours, so **AI-092 keeps the computer-race selector fixed to "Default opponent"** until AI-095 shows a readable mirror (Art Director's call). The Simulation already supports mirror matches.
- The minimum for C-RACE: every kind in `FirstMatchRaces` resolves to a non-null sprite, using labelled placeholders for Cleaver, Spearman, Hunting Grounds, Pikeman, Archer and Archery Range.
- Final art for those kinds is AI-013 polish scope, not AI-004.

### Candidate C-RACE freeze and runs

- **ID:** proposed **AI-096**, inside the AI-092..AI-098 range reserved for AI-088 proposals. The coordinator confirms.
- **Owner:** Game Coder (freeze), Game Playtester (runs), RTS Gameplay Expert (gameplay verdict), Art Director (visual check).
- **Dependencies:**
  - the AI-084 verdict recorded;
  - AI-090 merged;
  - AI-093 steps 0-4, AI-087/085, AI-092 with Orc enabled, the AI-095 minimum and AI-089;
  - AI-094 if ready.
- **Acceptance:**
  - Record the frozen SHA, the port and the served `Web.wasm.gz` SHA-256, plus the fixture key count, the three milestone lines and `AI093_HUMAN_COMPUTER` on that SHA.
  - Run the 17 runs in D8 under the gates declared there.
  - Visual check (AI-020 owner): screenshots at 420x740 of an Orc-player opening and a mid-raid frame. Gate: own and enemy units can be told apart at a glance, and placeholders are labelled. Blocker owner: Art Director. Evidence: the two screenshots. Retest: the same two frames on the next candidate.
- **Specialist gates on the same frozen SHA:**

  | Gate | Owner | Evidence | Retest |
  | --- | --- | --- | --- |
  | Gameplay feel | AI-021 (RTS Gameplay Expert) | D-090-01 Guard, the Orc-player set and difficulty feel | The same row on the next candidate |
  | Visual quality | AI-020 (Art Director) | The two Orc-player frames above | The same two frames |

## 3. Interface for AI-092 (define now)

AI-092 creates this file now, unchanged. It is pure data, has no behaviour and conflicts with no Simulation writer. Path: `unity/Assets/AshAndIron/Simulation/MatchSetup.cs`.

```csharp
using System;

namespace AshAndIron.Game.Rules
{
    // AI-093A: the pre-match choice, from the player's point of view. Pure data, safe to store with JsonUtility
    // (PlayerPrefs). The Simulation resolves it into seats: the player always holds seat 0 (west), the computer seat 1.
    [Serializable]
    public sealed class MatchSetup
    {
        public const string Human = "human", Orc = "orc", DefaultOpponent = "";
        public const string Easy = "easy", Normal = "normal", Hard = "hard";
        public string playerRace = Human;          // "human" | "orc"
        public string opponentRace = DefaultOpponent; // "" = the opposite race; "human" | "orc"
        public string difficulty = Normal;         // "easy" | "normal" | "hard"
    }
}
```

AI-093 step 2 adds the calls below. The signatures are fixed now.

```csharp
// FirstMatchSimulation
public static MatchState NewMatch();                     // == NewMatch(new MatchSetup()), unchanged result
public static MatchState NewMatch(MatchSetup setup);     // never throws; null/unknown fields fall back field by field
// FirstMatchRaces
public static MatchSetup Resolve(MatchSetup setup);      // defaults filled, opponent resolved; what NewMatch will start
public static bool IsValid(MatchSetup setup);            // true when every field is a known id ("" opponent allowed)
public static MatchSetup SetupOf(MatchState s);          // the started setup, for "Play again" and the Resume label
public static string RaceOf(MatchState s, int team);     // "human" | "orc"; normalises an old save first
public static string FactionName(string race);           // "Valorian Crown" | "Bloodfang Horde" (protocol.ts:42)
public static string Kind(string race, Role role);       // e.g. Kind("orc", Role.Barracks) == "War Barracks"
public const int PlayerTeam = 0, ComputerTeam = 1;
```

What AI-092 does until each step lands:
- **Until step 2:** the adapter `FirstMatchSetup.Start(MatchSetup)` calls `FirstMatchSimulation.NewMatch()` when `Resolve` would give Human vs Orc. It reaches no other setup: the Orc card shows "Orc play unlocks soon" and the difficulty row is disabled.
  - The result screen uses team 0 = "Valorian Crown" and team 1 = "Bloodfang Horde".
  - `Victory` and `Defeat` are already player-relative.
- **After step 2:** change one line to `NewMatch(setup)`.
  - The result screen reads `FactionName(RaceOf(s, t))`.
  - "Play again" uses `SetupOf(s)`.
  - The Orc card stays locked until step 3 and the AI-095 minimum are merged. A Human computer before step 3 would build Orc buildings.
- **After AI-094:** enable the difficulty row.

## 4. Open decisions and notes

- **Product: mirror matches.** The Simulation supports them, and the screen hides them until AI-095 makes them readable. The user decides later whether to offer them.
- **Product: Orc east (Phaser seat) or "swap sides".** Not now (D-093-01). Revisit when a second local seat or swap-sides becomes a goal. The migration path to (B) is in D1.
- **Product: Phaser start and worker training for the computer.** Both go to the skirmish ruleset or a later computer-economy card. They are not part of this chain.
- **Gameplay: D-090-01** (Guard excluded) is still with AI-021 on C-RACE.
- **Business (reviewed, no game-marketing pass needed).**
  - Race choice is gameplay content. Both races must stay free and never become a paid unlock, because a race changes competitive options. A purchasable cosmetic skin per race stays allowed.
  - Content cost: 3 Orc kinds plus 3 Human kinds lack art (placeholders in AI-095, final art in the AI-013 wave).
- **Deviation register additions for the coordinator:**
  - D-093-01: player always west.
  - D-093-02: D-086-01 trigger 2 read as the computer seat.
  - D-093-03: AI-009 seat start for every race.
  - D-093-04: colour follows race; mirror is hidden.
  - The five `"Boar Farm"` table corrections.

## 5. Prioritized IDs

| ID | Owner | Depends on | Acceptance |
| --- | --- | --- | --- |
| AI-092 (in progress) | Game Coder (Sonnet) | — | Creates `MatchSetup.cs` exactly as in section 3. Orc stays locked until AI-093 step 3 and the AI-095 minimum. |
| AI-093 s1 | Game Coder (Opus) | AI-099 committed | Table equals legacy, Orc rows, byte-identical lines, 2 mutations |
| AI-093 s0 | Runtime lock holder | Runtime lock window | AI-086 step 0 acceptance |
| AI-090 | Game Coder | AI-081 re-review. Merge after the AI-084 verdict. | As in AI-086 |
| AI-093 s2 | Game Coder (Opus) | s1, s0 recommended | Default equals legacy, Orc start, save infer, restore |
| AI-093 s3 | Game Coder (Opus) | s2, AI-090 `TeamSees` | Human-computer economic milestones equal the Orc ones, passive Defeat by 4500, never orders the player |
| AI-093 s4 | Runtime writer (AI-087 if open) | s1-s2 | No Human-named entity for an Orc player |
| AI-095 minimum | Game Coder + Art Director | AI-089, s2 | Race-keyed art, labelled placeholders |
| AI-094 | Game Coder (Sonnet) | s3 | Normal identical, pinned Easy and Hard raids, Hard fallback |
| AI-096 C-RACE (proposed) | Coder, Playtester, AI-021, AI-020 | All the above, plus the AI-084 verdict | 17 runs under the D8 gates, plus the visual frames |
| AI-091 | Game Coder (Opus) | Still deferred. Not triggered by this chain. | As in AI-086 |

## Checkpoint

### AI-093 / Game Architect
- Status: Done (AI-093A decisions). AI-093 implementation stays In Progress under the coder steps.
- Completed:
  - Decided all eight AI-088 section-5 questions:
    - D1: option (A), with D-093-01.
    - D2: the `seats` block and its infer rule.
    - D3: string ids plus a role table.
    - D4: seat-only visibility through `TeamSees` / `TeamSeesCell`; role scripts act only on the computer seat.
    - D5: no computer ranged units, and the D-093-02 trigger-2 clarification.
    - D6: the AI-009 seat start for any race (D-093-03).
    - D7: the Easy / Normal / Hard knob table, with Normal identical and a Hard fallback.
    - D8: the byte-identity re-run refinement and the C-RACE bundle with 17 runs.
  - Wrote AI-093 steps 0-4, redefined AI-094, added an AI-095 rule (D-093-04), and proposed AI-096 for the C-RACE freeze.
  - Fixed the AI-092 interface: the exact `MatchSetup.cs` and the `NewMatch(MatchSetup)` signatures.
- Decisions and files changed: `docs/team/ai-093-race-seat-decisions.md` only. No code, backlog or checkpoint edits, and nothing committed. AI-096 is proposed and needs coordinator confirmation.
- Validation and results:
  - Code and doc reading at `d026a42`, the AI-099 working diff, and the Phaser `units.ts`, `protocol.ts` and `computer.ts`.
  - Seat-literal and fog-read counts come from `grep`.
  - The Spearman and Archer reach values were computed by hand from `InReach`.
  - No Unity run, no tests, no Web build.
  - The Hard first-raid ordering is a prediction with a pre-declared fallback.
- Remaining work or blockers:
  - AI-093 s1 waits for AI-099 to be committed.
  - s0 waits for a Runtime lock window.
  - s3 needs `TeamSees` from AI-090 or adds it itself.
  - C-RACE waits for the AI-084 verdict.
- Recommended effort for next assignment: high for AI-093 steps 1-2 (cross-cutting refactor plus the save format, with byte-identity proofs); medium for step 3 and AI-094.
- Exact next action: the coordinator sends section 3 (`MatchSetup.cs` text and signatures) to the AI-092 coder. In the same dispatch round, they start the Game Coder (Opus, high effort) on AI-093 step 1 in a new staging worktree from the AI-099 commit, using the step 1 brief and acceptance above as written.
