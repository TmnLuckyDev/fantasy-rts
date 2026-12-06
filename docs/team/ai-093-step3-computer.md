# AI-093 step 3: race-generic computer script and the seat-only visibility seam (Simulation)

Owner: Game Coder (Opus). Spec: [AI-093A decisions](ai-093-race-seat-decisions.md) D4 and the "AI-093 step 3" card; the step 2 [review](ai-093-step2-seats.md#review) findings F-093-05 (Runtime list), F-093-06 and F-093-07. Simulation-chain lock (D-130-08). Branch `ai-004-first-unity-match`. Staging worktree `.tmp/ai093s3-unity-20261206` from `be1d190`. Unity 6000.6.5f1 in batch mode. No Web build.

## What changed

Files: `Simulation/FirstMatchSimulation.cs`, `Simulation/FirstMatchTroops.cs`, `Editor/FirstMatchFixtureVerifier.cs`. No Runtime, HUD, Presentation, Setup or Flow file; no save-format change.

- **`ThinkComputer`.** `ThinkOrcs` is renamed `ThinkComputer`; `ThinkOrcs(s)` stays as a public forwarding alias. `Step` defaults to `ThinkComputer`. Names, costs and the headquarters already came from `Kind(RaceOf(s, ComputerTeam), role)` and the bank from `bank[ComputerTeam * 3 + r]` since step 1; ids 8/9/10, the site (26,9) and the waypoints are unchanged. New in this step: the two id lookups that could reach a foreign entity are guarded by team (the gatherer loop over ids 8-10 and the `Find(s, 10)` builder), so every write in the script is to a computer-seat entity. `HomeDefense` already writes only computer Blades.
- **Seat-only visibility seam (D4).** `TeamSees(s, team, target, viewer = null)` (now public; `viewer` is the optional first-tested entity, the answer does not depend on it) and the new `TeamSeesCell(s, team, x, y)` are the only fog readers of the rules. They branch on the seat, never on the race:
  - player seat: the persisted seat-0 fog (`humanVisibility`), `== 2`;
  - computer seat: `TeamSees` is live sight (`FirstMatchVisibility.Sees`), `TeamSeesCell` is `true` (computer occupancy has always treated every cell as known; AI-009/AI-027 behaviour, not a new leak).
  - Converted sites: `CanSee` (so every target, raid, advance, auto-target and `HomeDefense` read), the `Issue` attack check (`enemy.hp <= 0 || !TeamSeesCell(...)`, the same answer as the old `CanTarget`), the `AttackTick` dead-target check, `CallDefenders` and `DefenseTarget` (already `TeamSees`), `SlotFree`, `Taken` and `HostileUnitAt`.
  - Player-only paths keep reading the player fog with an `// AI-093: player seat` comment: `PlacementError` (both reads) and the Scout (`FirstMatchScout.Tick` returns early for any non-player unit).
  - `FirstMatchVisibility.CanTarget` stays (stateless helper; the Runtime-free fixture at verifier line ~483 uses it); no rule calls it any more.
- **F-093-07.** Race-aware texts where the Simulation has state:
  - `TrainNotice(TrainPopulation)`: "Free population required. Build a Boar Farm." for an Orc player (the acting team's race; the two-argument form uses the kind's owner race, else Human).
  - `TryBuild`: `PlacementNotice(reason, race)` with the player's race. `BuildWorker` -> "Select a living Peon to build."; `BuildTeam` -> "Only the Orc side can build here.". The stateless `PlacementNotice(reason)` keeps the Human texts (Runtime `FirstMatchPlacement.cs:56` uses it; listed below).
  - Human texts are byte-identical.

## Orc-player passive tick: 3742, unchanged, and why

`AI093_HUMAN_COMPUTER first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3742 outcome=Defeat`

- Step 3 is a byte-identical refactor for both setups: the computer script was already race-generic since step 1 (names) and step 2 (seats). So the Orc-player passive tick does not move in this step; it was 3742 in step 2 (`AI093_ORC_PLAYER_PASSIVE`) and is 3742 now. I pinned it in `computer_human_milestones` (`Ai093HumanComputerTail`).
- Why a Human computer against an Orc player gives the **same** ticks as the Orc computer against a Human player (the card predicted a difference from 94 vs 96 HP and range 23 vs 24):
  - Economy: seat-based cells and the same costs, so the first seven milestones are equal, as the card expects.
  - Combat is symmetric in hits, not in HP. Footman and Grunt both deal 15 with armor 3, so each hit deals 12 either way. Footman 96 HP and Grunt 94 HP both die on the **8th** hit (ceil(96/12) = 8, ceil(94/12) = 8). Same cooldown (12), same first-strike geometry on a mirror-symmetric map, so every duel ends on the same tick.
  - Reach: base range 24 vs 23 against a radius-9 target is `(24+9)^2 = 1089` vs `(23+9)^2 = 1024` in pixel units. Both reach an orthogonal neighbour (1024) and neither reaches a diagonal (2048), so the reach set on the grid is identical. Against the hall (radius 30) both reach d2 <= 2 cells (2048 <= 53^2 = 2809) and neither reaches d2 = 4 (4096), checked against `FirstMatchCombat.InReach`.
  - The halls are identical (1500 HP, armor 5): 15 - 5 = 10 per hit for both raiders, so `hq_attacked` (1954) and the Defeat (3742) fall on the same ticks.
  - The difference would show only if a fight reached a different hit count (for example with Pikemen, Archers or a repair). The passive line has none.

## Fixtures (`// AI-093 step 3`, 6 keys)

- `computer_human_milestones`: a race-generic copy of the AI-027 trace (Barracks and Blade kinds named by the computer seat's race), run to the outcome or 4500. On the default setup it must reproduce `AI027_ORC_MILESTONES` and the passive end (`… hq_attacked=1954 end_tick=3742 outcome=Defeat`), which proves the helper. On an Orc-player run the first seven milestones must **equal** `first_gold=52 … first_raid=1601`, and `hq_attacked=1954 end_tick=3742 outcome=Defeat` is pinned. Prints `AI093_HUMAN_COMPUTER`. One guard remains when the wave leaves; the Human computer fields only Human kinds and a "Barracks".
- `orc_player_passive_defeat_by_4500` (hard gate): outcome `Defeat`, reason `headquarters`, tick <= 4500, the Great Hall gone.
- `computer_never_orders_player`: Human and Orc player, passive and a push (workers gather, at tick 1200 every player combat unit attack-moves to (27,13), next to the computer hall, which triggers `HomeDefense` and defenders). For up to 4500 ticks, at every think tick, the player seat (its entities as JSON, `bank[0..2]`, `used[0]`, `reserved[0]` and the seat-0 fog) is identical before and after `ThinkComputer`. At least 100 thinks per run.
- `orc_player_fog` (Orc player, Human computer):
  - A Peon at (26,12) hidden in the seat-0 fog (cell 0) but beside the computer Footman: `TeamSees(s, 1, …)`, `CanSee` and `AutoTarget` all pick it.
  - A Peon at (20,20) visible in the seat-0 fog (cell 2) but outside every computer sight radius: not seen, not a target.
  - `TeamSeesCell` is true for the computer seat on any cell and reads the fog for the player seat.
  - `CallDefenders` (by reflection) on the Human computer: a Grunt hit on Footman #11 makes #11 and a reserve Footman `Defend` with the player fog all 0 and the same with it all 2; a Grunt outside computer sight gets no response even with the player fog all 2.
- `seats_read_before_repair` (F-093-06): an Orc-player save (tick 400, wood and stone raised) is damaged three ways (seats stripped; version 0; version 0 with `[human, orc]` stored) plus a terminal stripped save. Each is read with `JsonUtility.FromJson` and checked **before** any `Ensure` or `Step`: unrepaired on load; `RaceOf(s, 0) == orc`, `RaceOf(s, 1) == human`; `SetupOf == orc/human/normal`; `FactionName == Bloodfang Horde`; a "Barracks" is rejected and the JSON is unchanged after all of these; on a second copy a "War Barracks" is accepted and its foundation is a War Barracks.
- `notices_race_aware` (F-093-07): the Orc-player and Human-player texts for `BuildWorker`, `BuildTeam` and `TrainPopulation`, and the stateless Human form.

## Validation

| Run | Tree | Result |
| --- | --- | --- |
| Parent | `be1d190` (step 2 run, same Simulation tree as `d792ee0`) | 258 keys, all `=1` (step 2 report and review) |
| Run 1 | step 3 | Exit 1: `NullReferenceException` in my new fixture (a fallen Great Hall is removed from `units`; the check assumed `hp == 0`). Fixture fixed. |
| Run 2 | `43e7c39` (on `be1d190`) | Exit 0, 264 keys (258 + 6), no `=0`. |
| **Run 3 (final)** | **`cf67e54`, rebased onto `c6bcb08` (AI-127: Runtime and verifier, +9 keys)** | **Exit 0, 273 keys (258 + 9 AI-127 + 6), no `=0`. Lines below identical.** The only conflict was the marker line and the call list; both card blocks are kept. |

The milestone and identity lines of runs 2 and 3 are byte-identical to the step 2 run (`diff` of the sorted lines is empty):
- `AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=`
- `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`
- both `AI080_STATS` lines (`raid`, `opening`) unchanged
- `AI093_STATE_MOVE sha=7a5a44cb840e142b3017f05b9a53fbd73a385025e32f878d98b8936197ab05a3 bytes=5441`
- `races_default_identity` green with the unchanged pins `6ba8a18af568606e`, `cb89dc322d7335ef`, `56781c203e58f46a`, `f268f28632ed7be8`
- `AI093_ORC_PLAYER_PASSIVE end_tick=3742 outcome=Defeat seats=1:orc,human:normal` (unchanged)
- New: `AI093_HUMAN_COMPUTER` as above.

### Mutations (each on `43e7c39` + one edit; all caught, exit 1, no success marker)

Where the brief names a specific catching fixture, a probe (not committed) called that fixture first inside a `try`, so the run shows it catches the mutation even when an earlier fixture fails first.

| Mutation | Caught by |
| --- | --- |
| The script sets Gather on ids 2-4 (loop over `2, 3, 4, 8, 9, 10` without the team guard) | `computer_never_orders_player` (probe): `human passive: think at tick 0 leaves the player seat unchanged`. In the normal order the AI-080 `raid pinned AI-076 baseline counts` fixture fails first (`human_gathered` 0 -> 2775). |
| `TeamSees(…, 1, …)` reads `humanVisibility` | `orc_player_fog` (probe): `the computer seat sees the hidden Peon by live sight`; AI-090 `orc_defenders_fog_no_leak` (probe): `Human fog over the attacker does not change the Orc response`; in the normal order the AI-027 fixture `an Orc does not see a target six cells away` fails first. |
| F-093-06, the reviewer's mutation C (`RaceOf` returns the stored races when present and known, else the seat default; no inference) | `seats_read_before_repair`: `stripped: RaceOf answers Orc before any repair; expected=orc; actual=human`. Before this card it survived with 258 keys. |
| F-093-07: the population notice always says "Build a Farm." | `notices_race_aware`: `Orc player: population names the Boar Farm`. |

An unmutated control run on `43e7c39` after the mutations (the probe script failed to apply once) also gave exit 0 and 264 keys.

## Runtime lines for the lock-window commit (F-093-05 included; not edited here)

Line numbers at `c6bcb08` (after AI-127, which moved the `FirstMatchRuntime.cs`, `FirstMatchCombatFx.cs` and `FirstMatchCommandCard.cs` lines). Replace kind-string matching with `FirstMatchRaces.Of(kind).IsStructure` / `RoleOf(kind)`, `SpawnHp` / `BuildMaxHp`, and `RaceOf(state, team)`.

1. Start and result screen
   - `FirstMatchSetup.cs:59`: `NewMatch()` -> `NewMatch(s)`.
   - `FirstMatchFlow.cs:214` (result detail) and `:183` (Resume info): `FirstMatchRaces.FactionName(FirstMatchRaces.RaceOf(state, t))` for the saved or ended match.
   - `FirstMatchFlow.cs:228` "PLAY AGAIN" -> start `FirstMatchRaces.SetupOf(state)`.
   - `FirstMatchSetup.OrcPlayable` stays false until this commit and the AI-095 minimum (AI-095b) are in.
2. HP (F-093-02)
   - `FirstMatchCombatFx.cs:198` `IsStructure`, `:207-215` `MaxHp`.
   - `FirstMatchCommandCard.cs:324-330` `MaxHp` (Hunting Grounds falls to 96); `FirstMatchRuntime.cs:929` forwards to it.
3. Structure lookups that miss "Boar Farm" and "Hunting Grounds"
   - `AshAndIronPresentation.cs:84` sorting order (`kind == "Farm"`).
   - `AshAndIronPresentation.cs:299-301` `IsStructure` (drives `:85`, `:87`, `:93`, `:98`, `:124-125`, `:149`).
   - `FirstMatchRuntime.cs:590` cube scale; `:925` minimap marker size.
4. Race by seat instead of `seats`
   - `FirstMatchKindArt.cs:37-38` `RaceOf(e) => e.team == 0 ? Human : Orc` (used for the art key at `AshAndIronPresentation.cs:252`).
   - `FirstMatchRuntime.cs:589-594` colours and `Mat(...)` by team; `:595` `u.kind=="Footman"` detail.
   - `FirstMatchRuntime.cs:927` minimap dot by team: needs the Architect's call (ally/enemy by seat, or race per D-093-04).
5. Art table gaps: `FirstMatchKindArt.cs:27-33` has no Cleaver, Spearman, Hunting Grounds or Boar Farm rows (War Barracks only via `Contains("Barracks")` at `:44`). AI-095b.
6. Player command paths (an Orc player cannot build or train without these)
   - `FirstMatchCommandCard.cs:100` `KindOf`, `:102` `TrainKind`, `:136` `producer.kind == "Barracks"`, `:138` `== "Farm"` hint.
   - `FirstMatchPlacement.cs:18` `BuildKinds`, `:104` `IsReadyBarracks`; `:56` should call `PlacementNotice(reason, FirstMatchRaces.RaceOf(state, 0))` (F-093-07).
   - `FirstMatchSelection.cs:103` counts (no Cleaver or Spearman), `:108` plurals ("Spearmans"; `FirstMatchTroops` has the rule now via the notice plurals).
   - `MeasurementTelemetry.cs:139` Footman and Grunt only (telemetry, may wait).
7. Simulation texts still listing both races, not race-aware (left as they are; not in F-093-07): `Issue` "Only Peasants and Peons can gather." and "Only Footmen and Grunts can attack." (the second also omits Pikeman, Archer, Cleaver and Spearman).

## Checkpoint 2026-12-06 / Game Coder

- Status: Done for review (step 3). Simulation-only.
- Changed files: `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`, `FirstMatchTroops.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, this report.
- Results: 273 keys all `=1` on `cf67e54` (on AI-127 `c6bcb08`); milestone, stats, state-move and identity lines byte-identical to the parent; `AI093_HUMAN_COMPUTER` pinned; mutations in the table above.
- Open issues: the minimap dot colour question (Architect); the Runtime list above for the lock-window commit; the two both-race `Issue` texts.
- Exact next action: Game Reviewer reviews AI-093 step 3 on the branch; then AI-094 (difficulty) starts in a new staging worktree from that commit.

## Review

Game Reviewer (Opus), 2026-12-06. Gate: determinism and save format. Scope: `eafed5b` against the parent `9376d82` (which includes AI-127), plus this report (`6e3820e`). I did not edit the reviewed code. Each run used a fresh worktree, `.tmp/ai093r3-{unity,parent,mutc,mutd}-20261206`, with Unity 6000.6.5f1 in batch mode and `Library` copied from `.tmp/ai093s3-unity-20261206`. The candidate and parent runs were unmodified.

**Verdict: Pass for step 3 (Simulation).**
- No Blocker. The default match and the Orc-player passive line are byte-identical to the parent.
- The visibility seam branches on the seat only.
- F-093-06 and F-093-07 are closed.
- The lock-window Runtime list is still incomplete (F-093-08). This does not block step 3, but the missing lines must be added before `OrcPlayable` turns on.

### Findings

- **F-093-08 (Major for the lock-window Runtime commit; not a defect in `eafed5b`).** The coder's list covers most of F-093-05. A new `git grep` of `Runtime/` at `eafed5b` (AI-127 tree, including `FirstMatchPointer.cs`) found these sites that are not listed:
  - `FirstMatchCommandCard.cs:122`: `u.kind == FirstMatchTroops.Hall`. The Town Hall is the only headquarters with a command card, so an Orc player selecting the Great Hall gets no Peon or Scout buttons. **An Orc player cannot train workers or Scouts.**
  - `FirstMatchCommandCard.cs:137`: `producer.kind == FirstMatchTroops.Range`. Hunting Grounds gets no train card, so **no Spearman**.
  - `FirstMatchRuntime.cs:366`: the reject text "No Footmen yet. Train some at the Barracks." is Human-only.
  - `FirstMatchCombatFx.cs:104` and `:242`: `UsesMeleeSwing` lists Footman and Grunt only, so the Cleaver gets no swing. The Pikeman has the same gap and it predates this step. The weapon (`sword : axe`) is picked by kind.
  - `FirstMatchCombatFx.cs:428`: the corpse tint is chosen by team. This is the same colour question as the minimap dot (D-093-04).
  - `FirstMatchPointer.cs` (AI-127) has no kind names. Its `team == 0` and seat-0 fog reads are seat-based, which is correct. Nothing to add from it.
  - Follow-up: the coordinator adds these lines to the lock-window card, and its review re-greps with the same pattern. Searching only for HP and structure lookups misses the role-specific command-card branches.
- **F-093-09 (Minor, wording).** `PlacementError` reads the fog at `:131`, which is the second fog read. The report says "both reads" carry the `// AI-093: player seat` comment, but `:131` has it only as a trailing comment on the next line, `:132`. Behaviour is correct, because `TryBuild` rejects non-player seats before it calls `PlacementError` and the Runtime ghost is player-only. Optional tidy-up.

### Checks against the brief

1. **Keys: verified.**
   - Candidate `eafed5b`: exit 0, 273 keys, all `=1`.
   - Parent `9376d82`: exit 0, 267 keys, all `=1`.
   - The 6 new keys are exactly `computer_human_milestones`, `orc_player_passive_defeat_by_4500`, `computer_never_orders_player`, `orc_player_fog`, `seats_read_before_repair` and `notices_race_aware`.
2. **Lines unchanged: verified against my own parent run.**
   - `diff` of the parent lines against the candidate lines is empty. The lines compared were `AI027_ORC_MILESTONES` (`…260…1601…1954`), `AI083_PASSIVE end_tick=3742 outcome=Defeat`, both `AI080_STATS` lines, `AI093_STATE_MOVE sha=7a5a44cb…05a3 bytes=5441` and `AI093_ORC_PLAYER_PASSIVE end_tick=3742 outcome=Defeat seats=1:orc,human:normal`.
   - `races_default_identity` is green in both trees. Its pins (`6ba8a18a`, `cb89dc32`, `56781c20`, `f268f286`) are untouched by the diff.
   - The new line is `AI093_HUMAN_COMPUTER … first_raid=1601 hq_attacked=1954 end_tick=3742 outcome=Defeat`.
3. **Why the Human computer's milestones equal the Orc computer's: confirmed.**
   - Seats, cells, ids, the site and the waypoints are unchanged. Only names and stats swap.
   - The only stats that differ are Blade HP (96 vs 94) and base range (24 vs 23).
   - Hits: both deal 15 against armor 3, so 12 per hit. ceil(96/12) = ceil(94/12) = 8 hits, with the same cooldown of 12.
   - Reach in pixel units squared, cells × 1024 against (range + radius)²:
     - Against a radius-9 target: 33² = 1089 and 32² = 1024 both reach d² = 1 (1024), and neither reaches d² = 2 (2048).
     - Against a hall (radius 30): 54² = 2916 and 53² = 2809 both reach d² = 2, and neither reaches d² = 4. No integer cell gives d² = 3.
   - Halls take 15 − 5 = 10 per hit either way. Peasant and Peon are both 55 HP, and sight and pace are equal.
   - So no discrete event moves. The explanation holds, and the run shows it.
4. **Fog readers: verified, seat-only.**
   - A `git grep` of `Simulation/` at `eafed5b` for `humanVisibility`, `Visibility.At(`, `Visibility.Sees(` and `CanTarget(` returns only these:
     - `TeamSees` and `TeamSeesCell` (`FirstMatchSimulation.cs:770-776`);
     - fog upkeep in `NewMatch` and `Step` (`Ensure`/`Recompute` for `PlayerTeam`);
     - the player-only paths: `PlacementError` `:121` and `:131`, and `FirstMatchScout` `:67` and `:87`, after its non-player early return;
     - the unused `FirstMatchVisibility.CanTarget`.
   - Both seam functions test `team == PlayerTeam` and never the race. `FirstMatchVisibility.Sees`, `InRadius` and `RevealFrom` filter by team.
   - Each conversion is equivalent to the old code:
     - `Issue` attack: the old `CanTarget` checks hp > 0, a different team and the fog when the attacker is the player. That is the same as `enemy.hp <= 0 || !TeamSeesCell`.
     - `CanSee` gives the same answer for both seats, including the `viewer` pass-through.
     - `SlotFree`, `Taken`, `HostileUnitAt` and the `AttackTick` dead-target check use the same expression as before.
   - The `ThinkComputer` team guards cannot fire in a normal match, because ids 8-10 are always computer-seat. They make the never-orders-player rule explicit.
5. **F-093-06 closed: verified.** I re-applied my mutation C in `.tmp/ai093r3-mutc-20261206`: `RaceOf` returns the stored races when they are present and known, otherwise the seat default, and never infers. It is **caught**: exit 1, no success marker, `Fixture failed: stripped: RaceOf answers Orc before any repair; expected=orc; actual=human`.
6. **My own mutation D: caught.** In `.tmp/ai093r3-mutd-20261206` I made `TeamSeesCell` branch on race instead of seat: `RaceOf(s, team) != Human || fog == 2`. The default match is unchanged by this, so only the Orc-player fixtures can catch it. **Caught**: exit 1, `Fixture failed: computer occupancy treats every cell as known` (`orc_player_fog`).
7. **F-093-07 closed.**
   - "Build a Boar Farm.", "Select a living Peon to build." and "Only the Orc side can build here." are pinned by `notices_race_aware`.
   - The Human texts are byte-identical. For Human, `Kind(human, Farm)` is "Farm" and `Kind(human, Worker)` is "Peasant".
   - The `TryBuild` race lookup is read-only (step 2's `Read`), so a rejected build still leaves the state unchanged.
8. **No save-format change: verified.** Only `FirstMatchSimulation.cs`, `FirstMatchTroops.cs` and the verifier changed. There is no `MatchState`, `MatchSeats` or `MatchSaveStore` diff, and `git diff --check` is clean.

### Not verified

- I did not re-run the coder's other mutations (the gatherer team guard, `TeamSees` reading the fog, the population notice).
- I did not run `npm run check` or `npm test`. `src/` is unchanged.
- No Web or device build. Nothing is player-visible until the lock-window commit.

### Checkpoint 2026-12-06 / Game Reviewer

- Status: review done. Verdict: Pass for step 3.
- Changed files: this report only. The worktrees `.tmp/ai093r3-*-20261206` can be deleted. The `mutc` and `mutd` trees hold one reviewer mutation each.
- Exact next action: the coordinator adds the F-093-08 lines (above all `FirstMatchCommandCard.cs:122` and `:137`) to the lock-window card, and AI-094 starts from `eafed5b`.
