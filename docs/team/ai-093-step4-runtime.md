# AI-093 step 4: Runtime race wiring and the difficulty row (Game Coder)

- **Owner:** Game Coder (Opus). Held the Runtime writer lock (D-130-08).
- **Spec:** [AI-093A decisions](ai-093-race-seat-decisions.md), "AI-093 step 4". It also closes the Runtime sites of F-093-05 ([step 2 review](ai-093-step2-seats.md#review)) and F-093-08 ([step 3 review](ai-093-step3-computer.md#review)), plus the [AI-094](ai-094-difficulty.md) Runtime row.
- **Branch:** `ai-004-first-unity-match`. Staging worktree `.tmp/ai093s4-unity-20261206`, started on `8c28b34` and rebased onto `47737fd` (AI-127a, AI-129b, AI-138a, AI-105) and then `604db12` (340 keys). `Library` was copied from `.tmp/ai110-unity-20261206`.
- **Port:** 4200.

## 1. What the player can do now

- **Pick Orc in the menu.** The Orc card now selects, and PLAY starts Orc against the default opponent (Human).
  - The player has a Great Hall, 3 Peons and 2 Grunts.
  - The player can gather, build, train and fight through the normal card.
- **Pick a difficulty.** EASY, NORMAL and HARD are live. The "coming soon" label is gone.
  - The choice is stored with the race.
  - It reaches the seats block and survives a save and load.
- **See the saved match on Resume.** The Resume line shows the save's own races and difficulty, for example "Orc vs Human · Hard · First Land · 3:25 played". Before this change it showed the current menu choice.
- **See the races on the result screen.** It shows "Orc vs Human · Hard", then the fallen headquarters by race ("The Town Hall has fallen." or "Your Great Hall has fallen."). Its columns are named by seat race.
- **PLAY AGAIN replays the ended match's own setup** (`SetupOf(state)`). That setup becomes the stored menu choice.
- **Mirror matches stay hidden** (D-093-04). A separate `MirrorPlayable` switch, still off, guards them, so turning Orc on does not open them.

## 2. Changes by file

Only Runtime-lock files, plus the verifier and the two AI-092 menu scripts, changed. No Simulation, save-format, `AshAndIronPresentation.cs`, `FirstMatchCombatFx.cs` or `FirstMatchKindArt.cs` change. Nothing new is serialized: `SaveInfo.Setup` is read from the save by the menu probe and is never stored.

| File | Change |
|---|---|
| `Runtime/FirstMatchSetup.cs` | `Start` calls `NewMatch(s)`. `OrcPlayable = true`. New `MirrorPlayable = false` and `MirrorSoonToast`. New helpers: `DifficultyName`, `Matchup`, and `ChoiceOf` (a started setup turned back into the canonical menu choice). `SaveInfo.Setup` is filled from `FirstMatchRaces.SetupOf(save)`. |
| `Runtime/FirstMatchFlow.cs` | New `SelectDifficulty`, `PlayAgain` and `SaveMatchup`. The difficulty buttons are drawn enabled and clickable, and only the computer selector stays disabled. The result screen uses `Detail(state)` and `Column(state, t)`. `SelectPlayer` logs `AI093_SETUP action=player`, and `SelectDifficulty` logs `AI093_SETUP action=difficulty`. |
| `Runtime/FirstMatchSetupScreen.cs` | New `Difficulties` (easy, normal, hard). |
| `Runtime/FirstMatchResultScreen.cs` | `Detail(MatchState)` (two lines) and `Column(MatchState, team)`. The Detail rect is now 2 lines high (`fu*3.2`, was `fu*1.8`). |
| `Runtime/FirstMatchCommandCard.cs` | Cards are chosen by role and named by the player's race (`RaceOf(state, 0)`). New Orc slot ids (see 2.1). `KindOf` and `TrainKind` cover both races. `TrainId` and `BuildId` give the slot for a race and role. Hints read prices from the table. `MaxHp` is `FirstMatchRaces.SpawnHp`. |
| `Runtime/FirstMatchPlacement.cs` | New `BuildKindsOf(race)` and `WorkerName(state)`. `IsReadyBarracks` uses the role, so a War Barracks counts. `GhostNotice(state, …)` gives the race-aware rejection text (F-093-07). `SiteNotice` names the race's worker. |
| `Runtime/FirstMatchSelection.cs` | `Counts` order is built from the table (adds Cleaver and Spearman). Public `Plural` gives "Spearmen". New `NoWorkersInGroup(state)`. |
| `Runtime/FirstMatchRuntime.cs` | `CardTap` and `SlotStyle` handle the Orc build and train ids. The SELECT ARMY reject is `NoArmyNotice(state)`, and "Only one X" uses the unit's own kind. The retreat, placement and resume notices use the race's headquarters and worker names. In the cube fallback, colour and material follow the race and size follows the role. The minimap dot colour follows the race and its size uses `MiniSize(kind)`, by role. |
| `Editor/FirstMatchFixtureVerifier.cs` | 7 new keys (section 3). The three locked-Orc fixtures now turn `OrcPlayable` off around their check and restore it. One source pin moves to `GhostNotice(state,…)`. |
| `unity/scripts/menu-geometry.mjs` | Adds the Human card and the difficulty buttons. The result buttons move for the 2-line detail. |
| `unity/scripts/ai092-menu-playtest.mjs` | The Orc card now selects, and the script taps Human again before PLAY. |

### 2.1 Slot ids (decision)

Each slot id names its kind, so ids stay unique across races and the `AI087_CARD` log shows the player's own kinds. The Human ids are unchanged, so the default card logs, the drivers and the fixtures do not move.

| Card | Human (unchanged) | Orc |
|---|---|---|
| Headquarters | `TRAIN PEASANT`, `TRAIN SCOUT`, `CANCEL` | `TRAIN PEON`, `TRAIN SCOUT`, `CANCEL` |
| Barracks role | `TRAIN FOOTMAN`, `TRAIN PIKEMAN`, `CANCEL` | `TRAIN GRUNT`, `TRAIN CLEAVER`, `CANCEL` |
| Range role | `TRAIN ARCHER`, `CANCEL` | `TRAIN SPEARMAN`, `CANCEL` |
| BUILD | `BARRACKS`, `FARM`, `RANGE` | `WAR BARRACKS`, `BOAR FARM`, `HUNTING GROUNDS` (two-line labels) |

Card states (`hall`, `barracks`, `range`, `building`, `build`) are named by role, not by race.

### 2.2 Minimap and cube colour

The minimap dot and the cube colour follow the seat's race, as D-093-04 says ("team colour, minimap dots and HP-bar colour follow the race"). An Orc player therefore sees their own dots in red and the Human enemy in blue. The fog filter stays seat-based (`team == 1`). F-093-05 asked the Architect to confirm ally/enemy versus race for the dot. I followed the written D-093-04 rule, and it is a one-line change if the Architect rules otherwise.

## 3. Evidence

Source: staging commit `3e69b55` on `604db12` (the brief's newest HEAD; AI-127a, AI-129b, AI-138a and AI-105 included).

### Fixtures

I ran `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 batch mode. It exited 0 with **347 keys, all `=1`**: the parent's 340 keys plus 7 new ones. Log: `.tmp/ai093s4-unity-20261206/unity/Logs/ai093s4-fixtures-4.log`. The rebase from `47737fd` to `604db12` touched only docs, so the Unity tree is the same.

**Pinned lines against the parent.** The parent run is `.tmp/ai091-parent-20261207/unity/Logs/parent1.log` at `47737fd` (340 keys). I diffed every sorted `AI0xx_`/`AI1xx_` line and found only expected differences:
- the new `AI092_SETUP`/`AI093_SETUP` lines from the new fixtures;
- the wall-clock `AI137_NAV_BUDGET` timings, which are not pinned.

Everything else is byte-identical, including:
- `AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000`
- `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`
- both `AI080_STATS` lines
- `AI093_STATE_MOVE sha=7a5a44cb840e142b3017f05b9a53fbd73a385025e32f878d98b8936197ab05a3 bytes=5441`
- `AI093_HUMAN_COMPUTER … end_tick=3742 outcome=Defeat`
- `AI093_ORC_PLAYER_PASSIVE end_tick=3742 outcome=Defeat seats=1:orc,human:normal`
- `AI094_HARD … first_raid=1241 raiders=3 peak_blades=4 hq_attacked=1661 end_tick=2258 outcome=Defeat`, the AI-127a re-pin

`setup_play_starts_same_state` and `orc_menu_start` both prove that the default menu start is byte-identical to `NewMatch()`.

**New keys:**

| Key | What it proves |
|---|---|
| `orc_menu_start` | Orc card, then PLAY, gives the same JSON as `NewMatch(orc)`, with seats `1:orc,human:normal`. Team 0 is exactly Great Hall, 2 Grunts and 3 Peons, with no Human-owned kind. The choice persists. A stored mirror setup does not start. |
| `card_great_hall_trains_peon` | Great Hall card slots `TRAIN_PEON,TRAIN_SCOUT,CANCEL` and hint `Peon 60g. Scout 85g.`. The slot's kind is queued, and a Peon spawns with 55 HP. A Human `TRAIN PEASANT` id is rejected with the state unchanged. The Town Hall card is unchanged. |
| `card_hunting_grounds_trains_spearman` | The Hunting Grounds card trains a Spearman (66 HP). The War Barracks card shows `TRAIN_GRUNT,TRAIN_CLEAVER`. The Boar Farm card shows the population hint. `TrainBarracks` picks a War Barracks. The panel max HP of the Hunting Grounds is 490 (was 96). Counts read "2 Grunts · 1 Spearman · 3 Peons". |
| `card_builds_war_barracks` | The worker BUILD card shows `WAR_BARRACKS,BOAR_FARM,HUNTING_GROUNDS` with two-line labels, and the Human build card is unchanged. `KindOf`, then `Check`, then the Runtime confirm path (`PickWorker` + `TryBuild`) builds it: 90 wood and 45 stone are spent, and a Peon finishes it. Its card then trains a Grunt (94 HP). A Human `BARRACKS` id is rejected `unknown_kind` with the state unchanged. A source pin covers the `CardTap` dispatch. |
| `difficulty_choice_seats_save_resume` | HARD writes `Choice.difficulty`, an unknown value is refused, and the choice persists. PLAY gives seats `1:human,orc:hard`, equal to `NewMatch(hard)`. It survives a `MatchSaveStore` save and load. The `FileSaveProbe` reads the save's own setup, and the Resume line reads "Human vs Orc · Hard · First Land · 0:02 played" while the menu choice is Normal. An Orc Easy save reads "Orc vs Human · Easy". A source pin confirms that the row is enabled and that "coming soon" is gone. |
| `result_race_play_again` | Orc Hard Victory and Defeat detail texts, the column names by seat race, and the default Victory text. PLAY AGAIN on an ended Orc Hard match starts `1:orc,human:hard` while the menu choice was Human Normal. The choice becomes `orc//hard` and is stored. |
| `runtime_race_lookups` | `CommandCard.MaxHp` equals `SpawnHp` for every kind in the table, and an unknown kind stays at 96. `MiniSize` is by role. The no-army, no-workers, plural and ghost texts are race-aware, and the Human texts are unchanged. Across every Orc card (headquarters, worker, combat, mixed, build, War Barracks, Hunting Grounds, Boar Farm and empty), none of the 8 creatable kinds is Human-owned. Every Orc label fits at the 6 AI-087 card views. Runtime source pins confirm that the kind-name tests are gone. |

### Candidate

| Item | Value |
|---|---|
| Source | staging `3e69b55` (cherry-picked to the branch as listed in the hand-off) |
| Build | `FirstMatchWebBuild.BuildWeb`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6590683`, exit 0 |
| `Build/Web.wasm.gz` SHA-256 | `9d60dd6f5bc5a64782824b59e6587cb4b5e9975d8ae449672f7e351232cdf304` (the served file matches) |
| `Build/Web.data.gz` SHA-256 | `4cf49b4d65d9e51f592773873aa4f223a0ad5b1c5d66a19621538eed68b9723d` |
| Served at | `http://127.0.0.1:4200/` from `.tmp/ai093s4-unity-20261206/unity` |
| `check-web` | Pixel 7 emulation PASS (14.8 s); desktop Chromium 1440x900 PASS (10.5 s) |

### Playwright (Chromium, `GFX=gpu`, mouse, 1440x900, driver `.tmp/ai093s4-play.mjs`)

**Orc from the menu: PASS 15/15.** Output is in `.tmp/ai093s4-out/orc-final/`, with screenshots `o03` (Great Hall card), `o04` (Orc build menu) and `o06` (War Barracks card). The steps:

| Step | Result |
|---|---|
| Orc card | `AI093_SETUP action=player value=orc` |
| PLAY | `AI092_SETUP action=play player=orc opponent=human difficulty=normal supported=1` |
| Start state | Team 0 is Great Hall, 2 Grunts and 3 Peons, with seats `orc,human` |
| Gather | WORKERS then WOOD (`AI077_GROUP_GATHER reason=ok units=3 resource=1`), then STONE, then GOLD |
| Build | BUILD shows `WAR_BARRACKS,BOAR_FARM,HUNTING_GROUNDS`; WAR BARRACKS, then a click on (9,9): `AI075_PLACE kind=War Barracks … reason=ok`. Ready about 185 ticks later |
| Great Hall card | `TRAIN_PEON,TRAIN_SCOUT,CANCEL`, then `AI087_TRAIN kind=Peon reason=ok` |
| War Barracks card | `TRAIN_GRUNT,TRAIN_CLEAVER,CANCEL`, then `AI087_TRAIN kind=Grunt reason=ok` |
| Spawns | A new Peon and a new Grunt spawn on seat 0. No Human kind is on seat 0 |
| SELECT ARMY | Selects 3 Grunts, with no Footman wording |
| Page errors | None |

Two earlier runs failed on the driver, not the game: the start bank of 45 gold could not pay for a Peon, and WORKERS → GOLD pulled the builder off the foundation. The driver now waits for the War Barracks to finish before it sends the Peons to gold.

**Difficulty from the menu, raid timing (Human player, passive):**

| Difficulty | First snapshot with a computer unit on `Raid` (saves every 20 ticks) | Raiders | Fixture tick |
|---|---|---|---|
| Hard | **1260** | 3 | 1241 (`AI094_HARD`) |
| Normal | **1620** | 2 | 1601 (`AI027_ORC_MILESTONES`) |

On Hard, the raid comes 360 ticks (18 s) earlier, with one more raider. Both runs passed the menu, PLAY and seats checks (`difficulty=hard` reached the seats block), with no page errors.

**AI-092 menu playtest (`unity/scripts/ai092-menu-playtest.mjs 4200 <w> <h> --result`, SwiftShader, mouse): PASS 8/8 at both 420x740 and 1440x900, exit 0.** It covers:
- the Orc card selects and starts nothing;
- Human again;
- PLAY;
- RESUME after a reload;
- a double-tap on RESUME resumes once;
- Esc keeps the save;
- the match reaches Defeat;
- no page errors.

The first two runs of the edited script failed only on its own check: the needle `action=play` also matches `action=player`. The script fix is in the second commit.

**AI-110 touch driver (`GFX=gpu node .tmp/ai110-touch.mjs http://127.0.0.1:4200/ … 412x915`, Pixel 7, touch only): PASS 17/17.** This is the same contract as on port 4197, and the Human default is unchanged.

## 4. Sites for AI-095b (files outside this card: the presentation chain, AI-129b and then AI-129c)

These are the race sites that remain. Line numbers are at `604db12` (after AI-129b). Each is a presentation defect for an Orc player only. None blocks the rules, and each is byte-identical for the default match once fixed as described.

| # | File:line | Today | Needed |
|---|---|---|---|
| 1 | `FirstMatchKindArt.cs:37-38` | `RaceOf(e) => e.team == 0 ? Human : Orc` | Race from the seats block: `FirstMatchRaces.RaceOf(state, e.team)` mapped to `Human`/`Orc`. It needs the state (or the race) passed in, because the art key at `AshAndIronPresentation.cs:317` calls it. **Visible today: an Orc player's own Grunts, Scout and War Barracks use the Human blade and barracks art tint, and the Human computer's Footmen use the Orc tint.** Peon and Great Hall are already correct, because they carry `FixedRace`. |
| 2 | `FirstMatchKindArt.cs:27-33` | No rows for `Cleaver`, `Spearman`, `Hunting Grounds` or `Boar Farm` (War Barracks only through `Contains("Barracks")` at `:44`) | Rows, or labelled placeholders, for those four kinds (the AI-095 minimum for C-RACE). |
| 3 | `AshAndIronPresentation.cs:84` | Sorting order tests `kind == "Farm"` and `== FirstMatchTroops.Range` | `FirstMatchRaces.Of(kind)`: Headquarters 5, `IsBuilding` 6, else 10. Boar Farm and Hunting Grounds get the unit order 10 today. |
| 4 | `AshAndIronPresentation.cs:364-366` `IsStructure` | `Contains("Hall") \|\| Contains("Barracks") \|\| == "Farm" \|\| == Range` | `FirstMatchRaces.Of(entity.kind).IsStructure`. It drives the structure scale, height and HP-bar width (the `IsStructure(entity)` calls in the same file). Boar Farm and Hunting Grounds are drawn and scaled as units today. |
| 5 | `AshAndIronPresentation.cs:85`, `:119` | `kind.Contains("Hall")` for the HQ scale | `RoleOf(kind) == Role.Headquarters` (works today by luck of the names). |
| 6 | `FirstMatchCombatFx.cs:255` `IsStructure` | `Contains("Hall"/"Barracks"/"Farm"/"Range")` | `FirstMatchRaces.Of(kind).IsStructure`. **Hunting Grounds** does not contain "Range", so it never burns under 50% and is tracked as a unit. |
| 7 | `FirstMatchCombatFx.cs:264-272` `MaxHp` | Kind-name chain; Hunting Grounds falls to 96 | `FirstMatchRaces.SpawnHp(e.kind)`, the same as the HUD (`FirstMatchCommandCard.MaxHp` now). **The Hunting Grounds HP bar (`AshAndIronPresentation.cs:141-143`, shown when `hp < max`) stays hidden until it is below 96 HP, and the fire never shows.** |
| 8 | `FirstMatchCombatFx.cs:155` `UsesMeleeSwing` | `kind == Footman \|\| kind == Grunt` | Melee roles from the table (`Role.Blade`, `Role.Polearm`), so Cleaver (and Pikeman) swing. |
| 9 | `FirstMatchCombatFx.cs:300` | `st.kind == Footman ? sword : axe` | Weapon by the race of the striker's seat (`RaceOf(state, team) == Human ? sword : axe`), or by an art-table field. |
| 10 | `FirstMatchCombatFx.cs:353`, `:362`, `:525` | `Contains("Hall")` for scale | `RoleOf == Headquarters` (works today). |
| 11 | `FirstMatchCombatFx.cs:537` | Corpse or flash tint by `team == 0` | By race per D-093-04, the same as the minimap and the cube (`FirstMatchRuntime.cs` now uses `RaceOf(state, team) == Human`). |
| 12 | `MeasurementTelemetry.cs:139` | Footman and Grunt only | `FirstMatchRaces.IsCombat(kind)` (telemetry; not in either lock; can wait). |

The suggested acceptance for AI-095b is an Orc-player screenshot at 420x740 in which:
- own Grunts use the Orc art, and enemy Footmen use the Human art;
- a damaged Hunting Grounds shows its HP bar against 490 and burns below 50%;
- a Cleaver swings.

## 5. Open items

- **Art (AI-095b):** see section 4. The Orc player is playable, but it is not yet visually right.
  - Own Grunts and the War Barracks use the Human-tinted art, which is item 1.
  - Cleaver, Spearman, Boar Farm and Hunting Grounds draw the generic placeholder, which is item 2.
  - This deviates from the AI-093A text ("Orc card stays locked until … the AI-095 minimum"). The brief for this card asked for the unlock once the rules are playable through the UI. The coordinator should either confirm this order or set `OrcPlayable = false` until AI-095b.
- **Minimap colour:** I followed D-093-04 (race). The Architect may still rule ally/enemy by seat.
- **AI-106 (from the AI-105 report):** `Start` and PLAY AGAIN still pass only the setup. `NewMatch(setup)` uses the default settings, which is what every menu start uses today. AI-106 adds `Start(setup, settings)` and `SettingsOf(state)` for PLAY AGAIN.
- **Not changed:** the Simulation texts that list both races ("Only Peasants and Peons can gather.", "Only Footmen and Grunts can attack."), which were step 3 item 7.

## 6. Checkpoint 2026-12-07 / Game Coder

- **Assignment:** AI-093 step 4.
- **Status:** Done, pending review and the playtester replay. The Runtime writer lock goes back to the coordinator.
- **Commits:** both are on `604db12`:
  - `3e69b55`, the feature;
  - the follow-up commit with the AI-092 playtest needle fix and this report.

  Both are cherry-picked to `ai-004-first-unity-match` and not pushed.
- **Results:** fixtures exit 0 with 347 keys (340 + 7), all `=1`, and the pinned lines are byte-identical to the 340-key parent. The candidate is served on 4200 with `Web.wasm.gz` `9d60dd6f…cdf304`. `check-web` passed on mobile and desktop. The Orc Playwright pass is 15/15, the Hard raid comes at 1260 against Normal at 1620, the menu playtest is 8/8 at two sizes, and the touch driver is 17/17.
- **Open:** see section 5:
  - the AI-095b art list (section 4);
  - the OrcPlayable order against AI-095b;
  - the minimap colour ruling;
  - the AI-106 settings pass-through.
- **Exact next action:** game-playtester replays an Orc match and a Hard match from the menu at `http://127.0.0.1:4200/`, at 412x915 by touch and at 1440x900 by mouse. In parallel, the coordinator dispatches AI-095b with section 4.
