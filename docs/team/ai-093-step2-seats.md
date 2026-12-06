# AI-093 step 2: `seats` block, `NewMatch(MatchSetup)` and player-seat build and train (Simulation)

Owner: Game Coder (Opus). Spec: [AI-093A decisions](ai-093-race-seat-decisions.md) D2, D6, the "AI-093 step 2" card and the section 3 API; the step 1 [review](ai-093-step1-race-table.md#review) findings F-093-01, F-093-03 and F-093-04; [AI-130a D-130-08](ai-130-progression-difficulty-spec.md) (Simulation-only lock). Branch `ai-004-first-unity-match`. Staging worktree `.tmp/ai093s2-unity-20261206`. Unity 6000.6.5f1 in batch mode. No Web build (nothing is player-visible until the Runtime switch).

## What changed

Files: `Simulation/FirstMatchState.cs`, `Simulation/FirstMatchRaces.cs`, `Simulation/FirstMatchSimulation.cs`, `Simulation/FirstMatchTroops.cs`, `Editor/FirstMatchFixtureVerifier.cs`. No Runtime file, no `MatchSaveStore` change.

- **Save block (D2).** `MatchSeats { int version; string[] races = {human, orc}; string difficulty = normal }` in `FirstMatchRaces.cs`, and `MatchState.seats` after `stats`. `revision` stays 1. `humanVisibility` is documented as the seat-0 (player) fog.
- **`FirstMatchRaces.Ensure(s)`.** Pure, never throws, touches only `s.seats`. A block with `version >= 1`, two known races and a known difficulty is kept (mirror pairs too). Anything else becomes version 1 with each race inferred from that team's own entities: the headquarters kind first, then the lowest-id kind owned by exactly one race (units and buildings), else the seat default. An unknown difficulty becomes `normal`, a known one is kept. Called in `NewMatch` (via `SeatsFor`) and at the top of `Step` next to `FirstMatchStats.Ensure`.
- **`RaceOf(s, team)`** reads the block. For an old or damaged block it answers what `Ensure` would store, but **does not write the state** (see deviation below). `s == null` keeps the seat default, so the two-argument `Trains`/`KindAt` forms are unchanged.
- **Section 3 API**, signatures as fixed: `NewMatch()` = `NewMatch(new MatchSetup())`; `NewMatch(MatchSetup)` (never throws, null-safe); `Resolve`, `IsValid`, `SetupOf`, `RaceOf`, `FactionName` ("Valorian Crown" / "Bloodfang Horde", `protocol.ts:42`), `Kind`, `PlayerTeam`, `ComputerTeam`. Helpers added: `SeatsVersion`, `IsDifficulty`, `Opposite`, `SeatsFor`, `OwnerRace(kind)` (null for a shared or unknown kind).
- **`NewMatch(setup)` (D6).** Writes `seats = SeatsFor(setup)` before spawning, so the AI-009 seat start (ids, cells, banks `45/55/20/75/55/20`, used `5/4`) gets names and HP from each seat's race. The seat-0 fog is seeded from the player's units.
- **`TryBuild`.** Unchanged in shape: the `team != PlayerTeam` reject keeps `team` / "Only the Human side can build here."; `Buildable` accepts only `Kind(RaceOf(s, team), Barracks | Range | Farm)`, which now reads the seats block. `BuildAtCheckpoint` goes by the Farm role (step 1).
- **F-093-03.** `TrainNotice(reason, kind, race)` (the two-argument form forwards with the kind's own race). The wrong-producer sentence is built from the kind's producer role in the acting team's race: "Grunts train at a War Barracks.", "Cleavers train at a War Barracks.", "Spearmen train at the Hunting Grounds.", "Peons train at the Great Hall.", "Scouts train at the Great Hall." (Scout is shared, so it takes the acting race). Another race's kind or an unknown kind gets "That building cannot train it.". Human texts are unchanged except the plural fix "Footmans/Pikemans" -> "Footmen/Pikemen" (no fixture or Runtime path pinned the old text).
- **F-093-04.** `Define` validates everything before writing: the race id is new, one kind per role in Role order, no kind twice, and a kind id that is already registered (Scout) must bring a row that is `SameAs` the stored one; otherwise it throws `InvalidOperationException` and the registry stays unchanged.

### Deviation from the D2 wording (for the Reviewer)

D2 lists "inside `RaceOf`" as a place where `Ensure` runs. A storing `RaceOf` broke an existing contract on the first run: `Train`/`TryBuild` call `RaceOf`, and on a state built without a block (`Arena()` fixtures) a *rejected* intent then changed the JSON (`reject need_gold leaves the state identical` failed on `"seats":{"version":0…}` vs `{"version":1…}`). So `RaceOf` and `SetupOf` return the normalised block without storing it; `NewMatch` and `Step` store it. A terminal save still reads correctly (fixture `seats_old_save_loads`), and the answers are identical to a storing `Ensure`.

## Fixtures (`// AI-093 step 2`, 10 keys)

- `setup_default_equals_legacy`: `ToJson(NewMatch(new MatchSetup())) == ToJson(NewMatch()) == ToJson(NewMatch(null))`; the JSON ends with `,"seats":{"version":1,"races":["human","orc"],"difficulty":"normal"}}`; with the member removed it is 4419 bytes with SHA-256 `8c1cf4db3509b9d1295f4fbaa34345278f2b07913ced3b497bdecdf673b1e123`, printed from `ToJson(NewMatch())` on the parent `912756d`. (Pinned as a hash instead of the 4.4 KB literal; the parent JSON was kept outside the repo.)
- `setup_orc_player_start`: ids, cells, names and HP `1 Great Hall 1500, 2-4 Peon 55, 5-6 Grunt 94, 7 Town Hall 1500, 8-10 Peasant 55, 11 Footman 96`; banks, used, reserved, `nextId`; seats `1:orc,human:normal`; `RaceOf`, `SetupOf`, `FactionName`; the seat-0 fog equals a fresh `Recompute` over the Orc units (and equals the Human start's fog, same sight rows); a valid save. Orc-vs-Orc Hard spawns two Great Halls and keeps `hard`.
- `setup_resolve`: empty or null opponent -> opposite race; null or unknown fields fall back field by field; mirrors kept; `Resolve` does not edit its argument; `IsValid` table; faction names; Orc-vs-Orc **and** Human-vs-Human smoke to 600 ticks with the default think, no exception, each side fields only its race's kinds.
- `build_cross_race_rejected` (F-093-01): for a Human player and an Orc player, all 9 roles of **both** races go through `TryBuild(0, 2, kind, 9, 9)`: own Barracks/Range/Farm are accepted and pay their wood; every other-race kind and every own non-building role is `unknown_kind` with the JSON unchanged. Also: the computer seat gets `team` with the unchanged text, and `BuildAtCheckpoint` places an Orc player's "Boar Farm" at (9,16) with worker 3 and rejects "Farm".
- `orc_player_builds_and_trains`: War Barracks 90/45 and Boar Farm 70/20 accepted, "Barracks" `unknown_kind` with no state change, Hunting Grounds 100/40; a foundation trains nothing; Peons complete all three; limit 10 -> 20; War Barracks trains Grunt and Cleaver and rejects Footman (`wrong_producer`), Hunting Grounds trains Spearman, Great Hall trains Scout and Peon and rejects Peasant; gold per kind; the F-093-03 Orc sentences; spawns `Cleaver:0:118, Grunt:0:94, Peon:0:55, Scout:0:48, Spearman:0:66`, no Human-named unit on seat 0; the Orc player's banks after 400 ticks of gathering equal the Human player's.
- `human_computer_seat_mirrors`: with an Orc player, the Human computer seat trains Footman, Pikeman (Barracks), Archer (Archery Range), Peasant and Scout (Town Hall) and rejects Grunt, Spearman and Peon; spawns `Archer:1:66, Footman:1:96, Peasant:1:55, Pikeman:1:120, Scout:1:48`; gathers all three resources. Human wording checks.
- `seats_old_save_loads`: a tick-400 opening save with `seats` stripped loads as `Current`, reads version 0, `RaceOf` answers Human without writing, `Ensure` gives `1:human,orc:normal`, the normalised state equals the save with the block, and continued to 1000 it is byte-identical to the straight run. `Step` alone also normalises. A terminal stripped save (tick 2222, Victory) reads its races and `SetupOf`.
- `seats_damaged_infers`: on an Orc-player tick-400 save: `races = [elf, orc]`, length 1, `null`, `version 0`, `[human, orc]` at version 0, `difficulty = nightmare`, and `null` + `hard` — each in memory and through a file round trip: no throw, `MatchSaveStore.IsValid` true, `Current`, inferred `[orc, human]` (`hard` kept, `nightmare` -> `normal`), the player is Orc, and (normal cases) continued to 1000 it equals the straight Orc-player run. Also a `null` block, a stripped Orc-player save, the no-hall unique-kind rule and the hall-first rule.
- `seats_save_restore_orc`: the Orc-player passive run (default think, no input) saved through `MatchSaveStore` and restored at 0, 400, 1000, 1601 and the terminal tick; each restored state equals the saved one and the continued run equals the straight run. Prints `AI093_ORC_PLAYER_PASSIVE`.
- `races_shared_row_guard` (F-093-04): `Define` (by reflection) with a Scout or a Footman row that differs by 1 HP throws `InvalidOperationException`; afterwards the races are still `human,orc` and there are still 17 kinds; `SameAs` holds for an equal row only.

Existing fixtures: `Ai093Identity` (races_default_identity) and `VerifyStateMoveByteIdentical` hash the JSON with the `seats` member stripped, so their parent pins stay unchanged (the AI-080 strip-and-pin pattern). `VerifyStatsOldSaveLoads`' stats strip regex still matches (no nested braces in either block).

## Validation

| Run | Tree | Result |
| --- | --- | --- |
| Baseline | `912756d` + a temporary print (not committed) | Exit 0, 248 keys all `=1`. `ToJson(NewMatch())` = 4419 bytes, SHA-256 `8c1cf4db…b1e123`. |
| Run 1 | step 2 with a storing `RaceOf` | Exit 1: `reject need_gold leaves the state identical` (see the deviation). |
| Run 2 | `507fef1` (rebased onto `d23379f` as `f2297ea`; the `unity/` tree is identical, `d23379f` changed docs only) | **Exit 0, 258 keys (248 + 10), no `=0`.** |

Lines from run 2, byte-identical to the baseline:
- `AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=`
- `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`
- `AI080_STATS line=raid tick=3000 outcome=none human_gathered=0/0/0 orc_gathered=1500/1855/875 trained=0/3 built=0/1 razed=0/0 killed=1/2 units_lost=2/1 buildings_lost=0/0 army=0/3 military=0/225`
- `AI080_STATS line=opening tick=1000 outcome=none human_gathered=390/630/300 orc_gathered=480/630/250 trained=1/2 built=1/1 razed=0/0 killed=0/0 units_lost=0/0 buildings_lost=0/0 army=3/3 military=225/225`
- `AI093_STATE_MOVE sha=7a5a44cb840e142b3017f05b9a53fbd73a385025e32f878d98b8936197ab05a3 bytes=5441` (seats stripped; equals the step 0 golden)
- `races_default_identity` green with the unchanged pins `passive=3742:Defeat:6ba8a18af568606e`, `opening=4500:none:cb89dc322d7335ef`, `hall=3742:Defeat:56781c203e58f46a`, `troops=4500:none:f268f28632ed7be8`.
- New: `AI093_ORC_PLAYER_PASSIVE end_tick=3742 outcome=Defeat seats=1:orc,human:normal`.

### Mutations (each on `507fef1` + one edit, all caught, exit 1, no success marker)

| Mutation | Caught by |
| --- | --- |
| (a) `Ensure` resets a damaged block to `[human, orc]` instead of inferring | `seats_damaged_infers`: `races [elf, orc]: in memory, no throw; expected=1:orc,human:normal; actual=1:human,orc:normal` |
| (b) the spawn uses the seat-default names | `setup_orc_player_start`: `Orc player start: ids, cells, names and HP per seat race (D6); expected=1:Great Hall:0:1500@5,13,… actual=1:Town Hall:0:1500@5,13,2:Peasant:…` |
| F-093-01: the reviewer's mutation A (`role == Role.Farm \|\| kind == Kind(…)` in `Buildable`), which survived step 1 | `build_cross_race_rejected`: `human seat rejects Boar Farm (orc Farm); expected=unknown_kind; actual=` |
| F-093-04: `Define` skips the shared-row check | `races_shared_row_guard`: `Define throws for a Scout with 1 more HP` |
| F-093-03: the wrong-producer sentence always names the Human producer | `orc_player_builds_and_trains`: `Grunt at the Great Hall: Orc wording; expected=Grunts train at a War Barracks.; actual=Grunts train at a Barracks.` |

### Notes for step 3 and the Reviewer

- The Orc-player passive run ends **Defeat at 3742**, the same tick as the Human player (`AI093_ORC_PLAYER_PASSIVE`). The card for step 3 expects `hq_attacked` and the passive end tick to differ (Grunt 94 HP and range 23 against Footman 96 and 24). The difference does not reach the end tick in this run; step 3 should pin what it sees rather than assume a difference.
- With an Orc player, the existing (step 1) `ThinkOrcs` already reads the computer seat's names, so a Human computer builds a Barracks and trains Footmen; the mirror smoke shows no Orc kind on a Human seat. Step 3 still owns the rename, `TeamSeesCell` and the never-orders-player fixture.
- `PlacementNotice(BuildWorker)` still says "Select a living Peasant to build." and `BuildTeam` "Only the Human side can build here." (the brief keeps the team text). The worker text is a Runtime-visible Human wording for an Orc player; left for the lock-window commit or step 4 to decide, since `PlacementNotice(reason)` has no state.
- `SetupOf` returns the resolved setup (explicit opponent, e.g. `orc/human/normal`), not the stored `""` choice. "Play again" with `NewMatch(SetupOf(s))` gives the same seats.

## Runtime lines for the later lock-window commit (not edited here)

Line numbers at `d23379f`:
1. `Runtime/FirstMatchSetup.cs:59` — the one-line switch: `return toast.Length > 0 ? null : FirstMatchSimulation.NewMatch(s);` (replace `NewMatch()`).
2. Result screen (`Runtime/FirstMatchFlow.cs:214`) and the Resume label (`:183`) use `FirstMatchSetup.Name(Choice…)`. After the switch they should read `FirstMatchRaces.FactionName(FirstMatchRaces.RaceOf(state, t))` for the ended or saved match, and "Play again" (`:228`, `Play(now)`) should start `FirstMatchRaces.SetupOf(state)`.
3. F-093-02, three kind-string HP sites that give Hunting Grounds (and Cleaver/Spearman/War Barracks/Boar Farm where noted) wrong values:
   - `Runtime/FirstMatchCombatFx.cs:185` `IsStructure` (no "Hunting Grounds") and `:194-202` `MaxHp` -> use `FirstMatchRaces.Of(kind).IsStructure` and `FirstMatchRaces.SpawnHp(kind)` / `BuildMaxHp`.
   - `Runtime/FirstMatchCommandCard.cs:323-329` `MaxHp` (Hunting Grounds falls to 96) -> the same.
   - `Runtime/FirstMatchRuntime.cs:823` forwards to `FirstMatchCommandCard.MaxHp` and is fixed with it.
4. `FirstMatchSetup.OrcPlayable` stays false until step 3 and the AI-095 minimum (unchanged by this card).

## Checkpoint 2026-12-06 / Game Coder

- Status: Done for review (step 2). Simulation-only; no Runtime file touched.
- Changed files: `unity/Assets/AshAndIron/Simulation/FirstMatchState.cs`, `FirstMatchRaces.cs`, `FirstMatchSimulation.cs`, `FirstMatchTroops.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, this report.
- Results: 258 keys all `=1` (248 + 10), the milestone lines, `AI083_PASSIVE`, both `AI080_STATS` lines, `AI093_STATE_MOVE` and the four `races_default_identity` hashes byte-identical to the parent; 5 mutations caught.
- Open issues: the D2 "`Ensure` inside `RaceOf`" deviation (read without storing) for the Reviewer; the Runtime lines above for the lock-window commit; the Peasant wording in `PlacementNotice(BuildWorker)`.
- Exact next action: Game Reviewer reviews AI-093 step 2 on the branch (determinism and save-format gate), then AI-093 step 3 starts in a new staging worktree from that commit.

## Review

Game Reviewer (Opus), 2026-12-06. Gate: determinism and save format. Scope: `d792ee0` against the parent `d23379f`, plus this report (`271003c`). The reviewed code was not edited. I ran both trees in fresh worktrees, `.tmp/ai093r2-unity-20261206` (`d792ee0`) and `.tmp/ai093r2-parent-20261206` (`d23379f`), with Unity 6000.6.5f1 in batch mode. `Library` was copied from `.tmp/ai093s2-unity-20261206`. Each tree got one reviewer-only log line at the top of `RunOpeningEconomy`, which is not committed.

**Verdict: Pass for step 2 (Simulation).**
- No Blocker. The default match is byte-identical to the parent once the seats block is stripped. The seats block, its versioning and the `Ensure` repair are sound, and old saves load.
- I accept the D2 deviation. A fixture should still pin it (F-093-06).
- The Runtime list for the lock-window commit is **incomplete** (F-093-05, Major). This does not block step 2, but it must be fixed before `OrcPlayable` turns on.

### Findings

- **F-093-05 (Major for the lock-window Runtime commit; not a defect in `d792ee0`).** The Runtime list ("Runtime lines for the later lock-window commit", item 3) names only the HP sites: `FirstMatchCombatFx.cs:185/194-202`, `FirstMatchCommandCard.cs:323-329` and `FirstMatchRuntime.cs:823`. A grep of `Runtime/` at `d792ee0` finds these other kind-name structure, race or colour lookups. Each one would misdraw or block an Orc player:
  - **Structure lookups that miss `"Boar Farm"` and `"Hunting Grounds"`:**
    - `AshAndIronPresentation.cs:84`: sorting order. It tests `entity.kind == "Farm"`, so both kinds get the unit order 10.
    - `AshAndIronPresentation.cs:301`: `IsStructure`, with the same exclusion. It drives the scale at `:85` and `:125` and the HP bar width.
    - `FirstMatchRuntime.cs:485`: cube scale.
    - `FirstMatchRuntime.cs:819`: minimap marker size.
  - **Race by seat instead of by `seats`:**
    - `FirstMatchKindArt.cs:38`: `RaceOf(e) => e.team == 0 ? Human : Orc`. The source still carries the comment "replace with FirstMatchRaces.RaceOf … once step 1 lands". It is used for the art key at `AshAndIronPresentation.cs:252`, so an Orc player gets Human art and tint.
    - `FirstMatchRuntime.cs:485`: `Mat(u.team==0?"human":"orc")`.
    - `FirstMatchRuntime.cs:821`: minimap dot colour by team. D-093-04 says colour follows race. The Architect should confirm whether the minimap dot means ally/enemy, which is seat-based, or race.
  - **Art table gaps:** `FirstMatchKindArt.cs:27-33` has no `Cleaver`, `Spearman`, `Hunting Grounds` or `Boar Farm` rows. Only `War Barracks` is covered, through the `Contains("Barracks")` fallback.
  - **Human-only player command paths.** These are not HP or structure lookups, but an Orc player cannot build or train without them:
    - `FirstMatchCommandCard.cs:100` (`KindOf`), `:102` (`TrainKind`), `:136` (`producer.kind == "Barracks"`) and `:138` (`== "Farm"` hint).
    - `FirstMatchPlacement.cs:18` (`BuildKinds`) and `:104` (`IsReadyBarracks`).
    - `FirstMatchSelection.cs:103` and `:108`: no Cleaver or Spearman count, and "Spearmans" as the plural.
    - `MeasurementTelemetry.cs:139`: Footman and Grunt only. It is telemetry, so this one can wait.
  - Follow-up: the coordinator adds these lines to the lock-window card. That commit reads `FirstMatchRaces.Of(kind).IsStructure`, `SpawnHp`/`BuildMaxHp` and `RaceOf(state, team)`, and gets its own review.
- **F-093-06 (Minor, fixture gap, observed).** No fixture covers the D2 deviation path: `RaceOf` on an unrepaired Orc-player block, read *before* `Ensure` or `Step`.
  - Mutation C: `RaceOf` reads the stored `s.seats.races[team]` when the array is present and known, and otherwise falls back to the seat default. It never repairs or infers. Result: exit 0, 258 keys `=1`. **The mutation survived.**
  - Why it survives:
    - `seats_old_save_loads` reads `RaceOf` before `Ensure` only on Human vs Orc saves, where the defaults happen to be right.
    - `seats_damaged_infers` asserts "the player is Orc" only after `Ensure(loaded)` has already stored the repaired block.
  - Real exposure is a damaged or stripped Orc-player save, read before its first `Step`. Examples: a terminal save, whose result screen would show the wrong faction; or an intent issued right after loading, which would reject `War Barracks` as `unknown_kind`.
  - Follow-up (step 3 or a fixture-only commit): on a stripped Orc-player save and on a `version 0` Orc-player save, check two things *before* `Ensure` or `Step`: `RaceOf(s, 0) == orc`, `SetupOf(s)` gives `orc/human/normal`, and `TryBuild` accepts `War Barracks`; and the JSON is unchanged afterwards.
- **F-093-07 (Minor, wording, step 3 or step 4).**
  - `TrainNotice(TrainPopulation)` still says "Build a Farm." to an Orc player.
  - The report already lists `PlacementNotice(BuildWorker)` ("Select a living Peasant") and `BuildTeam` ("Only the Human side").
  - All three are Human-only texts, and the player sees them once Orc is playable. Fold them into the same decision as `BuildWorker`.

### Checks against the brief

1. **258 keys, all `=1`: verified.** `RunOpeningEconomy` on `d792ee0` exited 0 with no `Fixture failed`. The marker has 258 keys and none is `=0`. The 10 new keys are exactly `setup_default_equals_legacy`, `setup_orc_player_start`, `setup_resolve`, `build_cross_race_rejected`, `orc_player_builds_and_trains`, `human_computer_seat_mirrors`, `seats_old_save_loads`, `seats_damaged_infers`, `seats_save_restore_orc` and `races_shared_row_guard`. The parent run gave 248 keys, all `=1`.
2. **Byte identity with seats stripped: verified against my own parent run.**
   - `AI027_ORC_MILESTONES`, `AI083_PASSIVE`, both `AI080_STATS` lines and `AI093_STATE_MOVE sha=7a5a44cb…05a3 bytes=5441` are identical line for line in the two runs (`diff` is empty).
   - `ToJson(NewMatch())`: on the parent, 4419 bytes, SHA-256 `8c1cf4db…b1e123`. On `d792ee0` with the seats block stripped, the bytes and hash are the same. The stripped tail is exactly `,"seats":{"version":1,"races":["human","orc"],"difficulty":"normal"}`.
   - `Ai093Identity` printed the same 4 hashes in both trees, equal to the pins: `6ba8a18a…`, `cb89dc32…`, `56781c20…`, `f268f286…`.
   - The strip regex (`,"seats":\{[^{}]*\}`) removes only a brace-free seats object, so it cannot hide changes in other members.
   - The new line is `AI093_ORC_PLAYER_PASSIVE end_tick=3742 outcome=Defeat seats=1:orc,human:normal`.
3. **The seats block, its versioning, `Ensure` and old saves: verified by reading the code and by the fixtures above.**
   - `MatchSeats` is `[Serializable]` with string ids (no enums), and it is appended after `stats`. `revision` and `MatchSaveStore` are unchanged.
   - `Ensure` is pure, never throws and writes only `s.seats`. `WellFormed` requires version 1 or later, two known races and a known difficulty.
   - `Infer` is deterministic: the headquarters kind decides first; otherwise the lowest id wins among units and buildings with an `OwnerRace`. `Scout` has no single owner, so it is skipped. Dead entities count, so the answer does not drift over time.
   - `Step` calls `Ensure` after the terminal check, and the `RaceOf` read path covers terminal saves.
   - No presentation-only field is serialised.
   - A save with the block stripped loads as `Current`, normalises to `1:human,orc:normal`, and when continued it is byte-identical to the straight run (`seats_old_save_loads`).
4. **F-093-01, -03 and -04 closures: verified.**
   - F-093-01: my step 1 mutation A is now caught by `build_cross_race_rejected`, per this report's table. The fixture loops over all 9 roles of both races for both player races.
   - F-093-03: `WrongProducerNotice` builds "Grunts train at a War Barracks.", "Spearmen train at the Hunting Grounds." and "Peons train at the Great Hall.". The plural and article rules hold for all 17 kinds, and another race's kind gets the generic text.
   - F-093-04: `Define` validates everything before it writes and throws when a shared row differs (`races_shared_row_guard`).
   - My own mutation C is in F-093-06.
5. **D2 deviation (`RaceOf` and `SetupOf` return the repaired block without storing it): accepted.**
   - Rejected intents leaving the state byte-identical is an older and stronger contract than D2's placement note. A storing read would break it.
   - The read is a pure function of the state, and gives the same answer `Ensure` would store.
   - `NewMatch` and `Step` store the block, so a live match holds a normalised block from its first tick.
   - The cost is that a block is re-derived on every read until the first `Step`. That is negligible.
   - Conditions: F-093-06's fixture pins the behaviour, and the Architect amends the D2 text ("`Ensure` in `NewMatch` and `Step`; `RaceOf` and `SetupOf` read it without storing") instead of adding a register entry. This is not a Phaser deviation.

### Not verified

- I did not re-run the coder's 5 mutations.
- I did not run `npm run check` or `npm test`; `src/` is unchanged.
- No Web or device build. Nothing is player-visible until the Runtime switch.
- I did not check the Architect's intent on the minimap colour (F-093-05).

### Checkpoint 2026-12-06 / Game Reviewer

- Status: Review done. Verdict: Pass for step 2. D2 deviation accepted, subject to the F-093-06 fixture and an amendment to the D2 text.
- Changed files: this report only. The review worktrees `.tmp/ai093r2-unity-20261206` and `.tmp/ai093r2-parent-20261206` hold one reviewer-only log line each and the logs `ai093r2-run.log` and `ai093r2-mutC.log`. They can be deleted.
- Exact next action: the coordinator adds the F-093-05 Runtime lines to the lock-window card, and F-093-06 and F-093-07 to the AI-093 step 3 acceptance. Step 3 then starts from `d792ee0`.
