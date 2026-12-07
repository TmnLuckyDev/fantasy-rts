# AI-101 Unity parity matrix

Owner: Ash & Iron Expert (Sonnet). Branch `ai-004-first-unity-match`, HEAD `7a79c66` (it moved from `66d67f1` during this pass; AI-090 landed, `Runtime/` is unchanged). Date 2026-12-05. Source of the structure: [master prompt](unity-parity-prompt.md).

## Evidence boundary

- **Observed play: none by me.** I ran no Unity build, no Phaser dev server, no Playwright. Every status is from fixture keys, reports and code reading.
- **Unity statuses** come from `unity/Assets/AshAndIron/Runtime/*.cs`, `Simulation/*.cs` and the 200 `=1` keys of `AI004_OPENING_FIXTURES_SUCCEEDED` in `Editor/FirstMatchFixtureVerifier.cs` at HEAD. "Fixture" means a key I found in that marker line. "Played" means a Playtester or Coder report with a Web or emulated run, with its build port or commit.
- **Phaser references** are from the AI-071 audit, AI-088 and the prompt's source index. I re-read none of the TypeScript this pass, so line numbers carry over from those reports.
- **In-progress work is not at HEAD.** AI-092 (setup and result screens) lives uncommitted in `.tmp/ai092-unity-20261205` and in a preview on port 4194. AI-087, AI-089, AI-093 step 1 and AI-097 are also staging only. Rows list staging work in the Bevis column but keep the HEAD status.
- **Status rules** (prompt section 1). **Verificeret**: a fixture or a played run shows the player action end to end, and the key or report is cited. **Delvis**: code exists but there is no run, no UI path, or a narrower rule. A menu drawn without a working action is Delvis. **Mangler**: nothing in Unity. **Afventer test**: the work exists and the test needs a device, a second client or a measurement that has not produced a result.
- Emulated touch (Playwright, Pixel 7 profile) counts as played for desktop-class evidence, but physical Pixel 3 evidence stays open under AI-011. Rows marked "emu" say so.

## 0. Normal start scene and what the player sees on launch

- **Scene.** `unity/ProjectSettings/EditorBuildSettings.asset` lists `Assets/Scenes/FirstMatch.unity` first (index 0) and `Smoke.unity` second. `FirstMatch.unity` holds one object, "First Match Runtime Entry", with `FirstMatchRuntime`. The runtime also self-starts through `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` (`FirstMatchRuntime.cs:61`), so any scene that loads gets the match. Android and Web builds use `FirstMatchBuild` and `FirstMatchWebBuild`.
- **What the player sees today (code reading of `FirstMatchRuntime.Start`, lines 68-86).** Portrait, 30 FPS cap. No title screen, no menu, no race card, no map choice.
  - **No save file:** `NewMatch()` runs and the Human-versus-Orc match on the fixed 36x26 `first-land` map starts running at once (`paused=false`). Player 1 Human, computer Orc, bank 45/55/20, three Peasants and two Footmen.
  - **A valid save exists:** the match loads **paused** with a notice (`FirstMatchHud.LoadedNotice`). The player must tap RESUME. There is no choice to start a new match first except NEW, which replaces the save with no confirmation.
  - **Invalid or corrupt save:** a fresh state is shown paused with "Saved match unavailable or invalid. Tap NEW to preserve any saved data and restart."
  - HUD: brass top bar (title ASH & IRON, GOLD, WOOD, STONE, POP, one-line notice), battlefield, bottom panel (selection, minimap), button rows (GOLD WOOD STONE MOVE ATTACK STOP; IDLE, SELECT, DESELECT; ARMY, WORKERS, RETREAT; contextual BUILD or TRAIN row; PAUSE SAVE NEW).
- **Staging, not at HEAD.** AI-092 adds `FirstMatchFlow` (`Runtime/FirstMatchFlow.cs`, `FirstMatchSetup*.cs`, `FirstMatchResultScreen.cs`, `Simulation/MatchSetup.cs`): a setup screen with Human and Orc cards (Orc toasts "soon"), a disabled-looking computer and difficulty row, PLAY, RESUME when a save exists, and a result screen with PLAY AGAIN, SETUP and VIEW MAP. A driver run on port 4194 logged `AI092_SETUP action=play player=human computer=orc difficulty=normal` and then touch and mouse orders (`unity/Logs/ai100-touch/touch.json`, `ai100-touch-box/touch.json`, `ai100-desktop/events.json`). That is a driver log from the stutter measurement, not an AI-092 acceptance report.

## 1. Summary

Counts are at HEAD `7a79c66`, computed from the status column below.

| Prompt section | Rows | Verificeret | Delvis | Mangler | Afventer test |
| --- | --- | --- | --- | --- | --- |
| 2 Menu, guides, setup | 47 | 3 | 6 | 36 | 2 |
| 3 HUD, touch, result | 51 | 18 | 16 | 16 | 1 |
| 4 Gameplay | 71 | 21 | 11 | 39 | 0 |
| 5 Save, audio, online | 21 | 5 | 1 | 14 | 1 |
| 6 Visuals, stutter, load | 10 | 0 | 2 | 3 | 5 |
| **Total** | **200** | **47** | **36** | **108** | **9** |

### Shortest missing path for Leverance 1

Journey: **main menu, solo match, save and resume, victory, return.** Statuses are at HEAD `7a79c66`. "In progress" means AI-092 staging.

| Link | State | Evidence or owner |
| --- | --- | --- |
| 1. Launch shows a main menu with a primary Play action | **In progress** (AI-092 staging draws it; not committed) | Only a staged preview log exists (port 4194). No AI-092 report or accepted fixture run yet |
| 2. Pick race and opponent (Human fixed) | **In progress / Delvis** | Orc card is locked until AI-093; computer race fixed to the opposite race; difficulty not wired (AI-094) |
| 3. Start the match from the menu, one tap, one match | **In progress** | Staged `Play()` with a `Launching` re-entrancy flag. The "double tap gives one transition" fixture is not in staging yet. Card text requires it |
| 4. Play: gather, build, recruit, fight (UI path) | **Verificeret** | AI-084 11-run sign-off on 4188 (`28956a1`, Web desktop mouse); AI-075 placement on 4189; AI-087 contextual card is in progress, so TRAIN PEASANT, PIKEMAN, ARCHER, ATTACK MOVE, EXPLORE and REPAIR have no HUD button yet |
| 5. Pause, SAVE, leave, come back and Resume | **Verificeret for the engine** (`save_resume`, `recovery`, `*_save_restore` keys; AI-018 Web reload restored progress, corrupt-save recovery played) | **Resume as the menu's primary action with race, map, time and saved-at: in progress (AI-092)**. Today the match auto-loads paused |
| 6. Confirm before NEW replaces a save | **Mangler at HEAD; carried by AI-092 card text, not seen in staged code** | `FirstMatchRuntime.NewMatch` saves over the slot at once |
| 7. Victory | **Verificeret** (`victory`, `terminal_reject`, `terminal_no_resume`; played Victory 11 runs on 4188) | Result is one line "Victory · HQ destroyed" at HEAD. AI-092 staged result screen adds stats, PLAY AGAIN, SETUP |
| 8. Finished match is read-only and a reload restores the result | **Fixture only** (`terminal_no_resume`); **not played** | AI-084 verdict makes the played check mandatory on C-RACE (AI-096, gated behind AI-093 and AI-094) |
| 9. Return to the menu and the old save policy | **In progress** (staged SETUP button) | **No decision exists** on what happens to a finished-match save or on Save and quit and Leave consequences (prompt section 5) |
| 10. Whole journey played as a new user at 420x740 and 412x915, offline | **Missing, no card** | AI-050 (observe new players) is a Backlog card but depends on AI-027/029/033, not on the menu. Proposed AI-103 |
| 11. System-back and "one dialog, one close" | **Missing, no card** | Proposed AI-104 |
| 12. Physical device | **Blocked** | AI-011 needs a Pixel 3 |

**Leverance 1 gaps with no card:** (a) save-slot lifecycle and exit consequences (finished-match save, Leave, Save and quit, background resume), (b) the end-to-end menu journey test including the cancel-overwrite and double-tap cases, (c) system-back and the dialog stack, (d) match settings that the E2E flow in the prompt asks the player to change (kept for Leverance 3 per the prompt but needed for the first "ændrer kort/indstillinger" run). Everything else on the path is carried by an in-progress card (AI-092, AI-087, AI-093, AI-096, AI-100).

**Stutter (Leverance 1, parallel).** AI-100 is measuring on 4188/4189. `unity/Logs/ai100-*` hold screenshots and event logs only. There are no frame-time numbers in a report yet. Row 6.1 stays Afventer test.

## 2. Matrix, main menu, guides and setup (prompt section 2)

| ID | Spillerhandling | Referencefil / test | Unity-indgang | Status | Bevis | Næste opgave |
| --- | --- | --- | --- | --- | --- | --- |
| 2.01 | Open the game and see a main menu (battlefield art, title, lobby, primary Play) | `index.html:20-55`, `src/client/main.ts`, `style.css` | none at HEAD (`FirstMatchRuntime.Start` starts a match); staged `FirstMatchFlow.Draw` | Mangler | Code reading of `Start`. Staging draws the screen (4194 log) but is uncommitted | AI-092 |
| 2.02 | Menu layout on a narrow portrait phone with safe area, scroll and keyboard | `style.css`, `tests/offline-mobile.spec.ts` | staged `FirstMatchSetupScreen.Compute` | Afventer test | Staging fixture `VerifySetupTargets48dp` per diff; no run reported | AI-092, then AI-103 |
| 2.03 | Choose Valorian Crown (Human) | `race-picker.ts:5-38`, `tests/races.spec.ts` | staged card; at HEAD the player is always Human (`FirstMatchSimulation.NewMatch`) | Delvis | Match is Human by construction (fixtures use it); no choice UI at HEAD | AI-092 |
| 2.04 | Choose Bloodfang Horde (Orc) and play from the east side | `race-picker.ts`, `shared/race-rules.ts`, `tests/races.test.ts` | none; staged Orc card toasts "soon" | Mangler | AI-088 section 2: `TryBuild` rejects `team != 0` | AI-093 steps 1-4 |
| 2.05 | Choose Ironbound Clans (Dwarf) | `race-rules.ts`, `units.ts` | none | Mangler | Not in Unity | AI-114 (proposed, Leverance 3) |
| 2.06 | Choose Sylvan Covenant (Elf) | `race-rules.ts`, `units.ts` | none | Mangler | Not in Unity | AI-114 |
| 2.07 | Choose Hollow Legion (Undead, corpses) | `race-rules.ts`, `match.ts:35-37` | none | Mangler | Not in Unity | AI-114 |
| 2.08 | See portrait, name and short playstyle on each race card | `race-picker.ts:5-11` | staged `FirstMatchSetupScreen.Blurbs` (two races) | Delvis | Drawn, text only; no portrait art confirmed | AI-092, AI-095 |
| 2.09 | Keep player seat and race separate, same race on both sides | `shared/protocol.ts:7-15`, `tests/races.spec.ts` | none; Architect decision D1 (seat model A) taken in AI-093A | Mangler | `ai-093-race-seat-decisions.md` | AI-093 |
| 2.10 | Play now, start a skirmish against the computer from the normal menu | `main.ts:1706-1713`, `solo.ts:84-122` | HEAD: match starts on launch; staged `FirstMatchFlow.Play` | Delvis | A match is reachable offline and played (4188). No menu action at HEAD | AI-092 |
| 2.11 | Customize solo: Easy, Normal, Hard | `computer.ts:12-16`, `index.html:28-35` | staged row, disabled until AI-094 | Delvis | Drawn without an action (prompt rule) | AI-094 |
| 2.12 | Customize solo: choose the computer race or default opponent | `solo-runtime.ts:44-47` | staged "DEFAULT OPPONENT (ORC)" button only | Delvis | Drawn, one value | AI-093, AI-094 |
| 2.13 | Difficulty changes real AI decisions (wave time, size, workers) | `computer.ts:12-16`, `tests/computer.test.ts` | none | Mangler | Orc AI is one script (AI-027) | AI-094 |
| 2.14 | Resume solo match as the primary action when a save is valid | `main.ts:190-204,1714-1716`, `tests/resume.test.ts` | HEAD: `Start` auto-loads paused (`LoadSave`); staged RESUME button | Delvis | Load works (`save_resume`, AI-018 reload). The choice and button are staged only | AI-092 |
| 2.15 | Resume card shows race, map, play time, saved-at | `main.ts:190-204` | none | Mangler | Save holds `tick` and state; no race, no timestamp surfaced | AI-092, AI-102 |
| 2.16 | New solo match asks for confirmation before replacing a save | `main.ts:1714-1716` | none; `NewMatch()` saves over the slot | Mangler | Code reading (`FirstMatchRuntime.cs:113-120`) | AI-092 (card text), AI-102 |
| 2.17 | Handle a corrupt or abandoned save through the local policy | `solo.ts:8-62` | `MatchSaveStore.TryLoad`, `PreserveRecovery`, NEW | Verificeret | Fixture `recovery`; AI-018 Web run kept two invalid generations and NEW started fresh | AI-102 (policy for finished saves) |
| 2.18 | Double tap on Play, Join, confirm or save gives one transition | `main.ts` handlers | staged `FirstMatchFlow.Launching` | Afventer test | Re-entrancy flag in staged code; fixture `VerifySetupPlayStartsSameState` asserts one launch per Play per diff; no run | AI-092, AI-103 |
| 2.19 | Practice: First orders (worker select, mine inspection, recruit, attack-move) | `main.ts:428`, `game-guide.ts`, `tests/offline-mobile.spec.ts` | none | Mangler | Not in Unity | AI-107 (proposed) |
| 2.20 | Practice: Build a farm | `main.ts:428` | none | Mangler | Farm building itself works (4.11) | AI-115 (proposed, Leverance 3) |
| 2.21 | Practice: Attack move | `main.ts:428` | none | Mangler | Simulation order exists (4.34) | AI-115 |
| 2.22 | Practice: Army groups | `main.ts:428`, `army-groups.test.ts` | none | Mangler | No Army Groups in Unity | AI-115 |
| 2.23 | Practice: Replenish a group | `main.ts:428`, `army-templates.ts` | none | Mangler | No Replenish in Unity | AI-115 |
| 2.24 | Practice: Hero abilities | `main.ts:428`, `heroes.ts` | none | Mangler | No heroes in Unity | AI-039, AI-115 |
| 2.25 | Practice: Naval transport | `main.ts:428`, `naval-islands.test.ts` | none | Mangler | No naval units | AI-115 |
| 2.26 | Practice never overwrites the solo save and returns to the menu | `solo.ts`, `main.ts` | none | Mangler | Needs a second save slot | AI-107, AI-102 |
| 2.27 | How to play: first match, controls, practice list | `game-guide.ts` | none | Mangler | Not in Unity | AI-051 (contextual help) and AI-116 (proposed) |
| 2.28 | Game wiki: switch race, read unit roles and numbers from definitions | `game-guide.ts`, `units.ts`, `economy.ts` | none | Mangler | `FirstMatchTroops` holds Human/Orc stats only | AI-116 |
| 2.29 | Match settings: Classic or Control Points | `match-settings.ts`, `shared/match-settings.ts`, `tests/match-settings.test.ts` | none | Mangler | Classic is hard-wired | AI-105 |
| 2.30 | Match settings: choose map (6) | `match-settings.ts:8-15`, `shared/map.ts` | none | Mangler | One map (2.45) | AI-060, AI-117 |
| 2.31 | Match settings: fixed or random starts, seed | `shared/map.ts`, `match.ts:176-179` | none | Mangler | Not in Unity | AI-117 |
| 2.32 | Match settings: population cap, start gold/wood/stone | `shared/match-settings.ts:47-61`, `economy.ts:9` | none | Mangler | Unity start 45/55/20 is a deliberate AI-009 deviation, not settable | AI-105 |
| 2.33 | Match settings: time limit, stock per source, worker cap per source | `shared/match-settings.ts` | none | Mangler | Deposits are unlimited in Unity (no stock model) | AI-105, AI-118 |
| 2.34 | Reset match settings to defaults, explanation of invalid values | `match-settings.ts` | none | Mangler | Not in Unity | AI-105, AI-106 |
| 2.35 | A saved match keeps its own ruleset | `match-settings.ts`, `resume.test.ts` | none (rules are constants) | Mangler | Needs a versioned settings block in `MatchState` | AI-105 |
| 2.36 | Network status: solo ready, connecting, online, reconnecting | `network.ts`, `main.ts` | none | Mangler | No network code in `Runtime/` | AI-119 (Leverance 5) |
| 2.37 | Solo and Practice open without waiting for a server | `solo.ts`, `native-app.ts` | whole Runtime is offline | Verificeret | Played offline (Web local on 4188, 4189) and Android build has no network code | none |
| 2.38 | Online actions have a working path or a clear development status | `network.ts` | none | Mangler | No online buttons and no status text | AI-119 |
| 2.39 | One active dialog; back and close act on the top dialog | `main.ts`, `index.html` | none | Mangler | No dialog stack | AI-104 (proposed) |
| 2.40 | Loading, empty list and error states with a way back | `main.ts` | none | Mangler | Only the save-recovery notice exists | AI-104 |
| 2.41 | Keyboard focus over room code and input fields on a phone | `main.ts`, `mobile-controls.test.ts` | none | Mangler | No input fields in Unity | AI-119 |
| 2.42 | Map Ashford Crossing Classic | `shared/map.ts:16`, `battlefields.test.ts` | none | Mangler | Not ported | AI-117 |
| 2.43 | Map Ashford Crossing Expanded (web default) | `shared/map.ts` | none | Mangler | Not ported | AI-117 |
| 2.44 | Maps Pinewatch Vale, Ironbreak Pass, Twinmere Basin | `shared/map.ts` | none | Mangler | Not ported | AI-060, AI-117 |
| 2.45 | Map `first-land` (Unity development lane, AI-009) | `ai-009-first-slice-rules.md` | `FirstMatchSimulation.NewMatch`, `FirstMatchPath` | Verificeret | All fixtures; 11 played runs on 4188 | none |
| 2.46 | Map Shattered Isles (water, coasts, naval) | `shared/map.ts`, `naval-islands.test.ts`, `server/coast.ts` | none | Mangler | Not ported | AI-117, AI-120 (Leverance 4) |
| 2.47 | Map data port: bridges, passages, coasts, resources, random start seed rule | `shared/map.ts`, `server/navigation.ts` | none | Mangler | Passage and ridge exist for `first-land` only | AI-117 |

## 3. Matrix, battle layout, HUD, touch and result (prompt section 3)

| ID | Spillerhandling | Referencefil / test | Unity-indgang | Status | Bevis | Næste opgave |
| --- | --- | --- | --- | --- | --- | --- |
| 3.01 | Read gold, wood, stone live | `index.html:157-160`, `hud-format.ts` | `FirstMatchRuntime.OnGUI` `DrawResource` | Verificeret | `hud_text_14`, `font_px_policy`; played every run | none |
| 3.02 | Read population used and capacity | `economy.ts:16-17` | `DrawResource` POP | Verificeret | `capacity`, `build_second_farm_raises_cap`, `peasant_pop_limit`; played | none |
| 3.03 | See how many queue slots are reserved | `production.test.ts`, `global-production.ts` | POP shows used plus reserved as one number | Delvis | `FirstMatchRuntime.cs:530`; no separate reserved figure | AI-108 (proposed) |
| 3.04 | See match status, countdown or Control Points score | `main.ts`, `match-scoring.ts` | none | Mangler | Notice line only | AI-105, AI-121 |
| 3.05 | Options button opening pause, sound, stats, exit | `main.ts`, `index.html` | system row PAUSE SAVE NEW (`FirstMatchHud.SystemRow`) | Delvis | Buttons work; there is no Options panel, no sound, stats or exit item | AI-108 (proposed) |
| 3.06 | Selection ring, HP, owner colour, selected target | `battle.ts:341,1047-1083` | `AshAndIronPresentation.UpdateEntity`, panel `DrawSelection` | Delvis | Ring and panel HP played; in-world HP bars only on the staged AI-089/AI-075 work | AI-089 |
| 3.07 | Order acknowledgement markers (move, attack, reject) | `battle.ts:891,1148-1157` | `AshAndIronPresentation.ShowMarker` | Verificeret | `gesture_*`, `ray_miss_notice`; AI-023 matrix emu runs | none |
| 3.08 | Pending placement shows next step and can be cancelled | `battle.ts:471`, `main.ts:457-462` | `BeginPlacement`, `ConfirmPlacement`, `CancelPlacement` | Verificeret | `placement_ghost_valid_invalid`, `placement_cancel_no_cost`, `placement_pan_no_build`; played 4189 | none |
| 3.09 | Pending rally point or armed target shows next step and can be cancelled | `battle.ts:606` | none | Mangler | No rally, no armed Attack-move | AI-078, AI-122 |
| 3.10 | Fog: unknown, explored, visible; enemies vanish without sight | `shared/fog.ts`, `server/visibility.ts` | `FirstMatchVisibility`, `UpdateFog` | Verificeret | `scouting`, `motion_fog`, `hidden_attack_reject`; AI-021 observed hidden Orcs | none |
| 3.11 | Minimap tap jumps the camera | `battle.ts:1263`, `main.ts:599` | `DrawMinimap` mouse-down handler | Verificeret | GR-01 smoke on 4175 (Pixel 7 emu) minimap tap moved the camera | none |
| 3.12 | Minimap drag, camera rectangle, fog and explored terrain | `battle.ts:1263` | `DrawMinimap` (dots, one camera dot, flat green) | Delvis | Code reading: no drag, no rectangle, no fog | AI-109 (proposed) |
| 3.13 | Map overview (larger tactical map with base and last attack) | `main.ts:47,1915` | none | Mangler | Not in Unity | AI-056, AI-109 |
| 3.14 | Return to the previous camera position; Base button (H) | `battle.ts:555,562` | none | Mangler | Not in Unity | AI-056 |
| 3.15 | Attack alert: tap to focus, HQ priority, merge, mute | `server/attack-alerts.ts`, `tests/attack-alerts.test.ts` | one notice on HQ hit (`Step` notice callback) | Mangler | No chip, no ping | AI-056, AI-078 |
| 3.16 | Worker context: Gather (gold, wood, stone) | `battle.ts:449` | GOLD, WOOD, STONE buttons (`Issue("Gather")`) | Verificeret | `gather`, `group_gather_hud`; played | none |
| 3.17 | Worker context: Gather here by tapping a deposit | `battle.ts:696,716` | none; a Move onto a deposit is rejected | Mangler | `wood_deposit_reject` asserts the rejection | AI-113 (proposed) |
| 3.18 | Worker context: Build, then ghost | `battle.ts:471` | BARRACKS, FARM, RANGE (`FirstMatchPlacement.BuildKinds`) | Verificeret | `placement_confirm_builds`; played 4189 at 420x740 and 412x915 | none |
| 3.19 | Producer context: Train and queue actions | `main.ts:1211` | TRAIN FOOTMAN, CANCEL (n) | Verificeret | `queue_cancel`, `runtime_queue_cancel`, `two_barracks_train_selected`; KA-01 played | AI-087 |
| 3.20 | Contextual command card: only the commands that apply to the selection | `main.ts:649-735` | HEAD: fixed rows; staged AI-087 | Delvis | AI-087 brief done (12 card states); Runtime card in progress on port 4192 | AI-087 |
| 3.21 | Hall context: Train Peasant, Train Scout | `main.ts`, `economy.ts:101-107` | none (Simulation only) | Delvis | `peasant_train_cost_time`, `hall_mixed_queue_scout_peasant`, `scout_train` | AI-087 |
| 3.22 | Research, upgrade, repair or demolish where they apply | `main.ts`, `economy.ts:34-79` | none | Mangler | `repair_*` keys cover Simulation; no button | AI-078, AI-123 |
| 3.23 | Military context: move, attack, Stop | `battle.ts:820,485` | MOVE, ATTACK, STOP, ground and enemy taps | Verificeret | `stop_no_strike`, `move_strike`, `gesture_tap`; played | none |
| 3.24 | Military context: Attack move and Explore buttons | `battle.ts` advance mode, `main.ts:2000` | none (Simulation `Advance`, `Explore`) | Delvis | `advance_*`, `explore_*` keys; no button | AI-087, AI-078 |
| 3.25 | Military context: formation and special actions | `main.ts:77`, `server/formations.ts` | none | Mangler | Slot assignment only (AI-029) | AI-124 (proposed) |
| 3.26 | Hero context: portrait, HP, XP, ability, cooldown | `main.ts:675-685`, `heroes.ts` | none | Mangler | No heroes | AI-039, AI-057-059 |
| 3.27 | Selected resource shows type, remaining stock or unlimited, work here | `battle.ts:696` | none | Mangler | No resource selection panel | AI-113 |
| 3.28 | Understandable text when an order is rejected | `index.html:175` | `Reject`, toast, notice | Verificeret | `terminal_hud`, `ray_miss_notice`, `group_blocked_reason`, `AI023_REJECT` logs | none |
| 3.29 | Recruit panel with price, count, reserved capacity, ETA | `global-production.ts`, `tests/global-production.test.ts` | none | Mangler | Single button per building | AI-125 (proposed) |
| 3.30 | Upgrades panel | `main.ts:1805`, `upgrade-tiers.test.ts` | none | Mangler | No upgrades | AI-125, AI-123 |
| 3.31 | Queues panel with progress, waiting count and correct cancel | `main.ts:1211`, `production.test.ts` | CANCEL (n) cancels the newest only; panel shows `QUEUE n` | Delvis | `queue_batch`, `runtime_queue_cancel`; no per-queue progress or ETA | AI-049, AI-125 |
| 3.32 | Options: pause and resume | `solo.ts:30` | PAUSE or RESUME button | Verificeret | `motion_pause`, `terminal_no_resume`; played | none |
| 3.33 | Options: sound, box-selection and camera settings, graphics | `main.ts`, `audio.ts` | SELECT toggle only | Mangler | No sound, camera or graphics settings | AI-108 |
| 3.34 | Options: statistics and exit | `main.ts:270`, `match-scoring.ts` | none | Mangler | Stats exist in `MatchState.stats` (`stats_*` keys), no screen | AI-092, AI-102, AI-108 |
| 3.35 | Leave Options with no stray tap on the battlefield | `main.ts` | `IsHud` split in `Update` | Verificeret | `gesture_hud`, `gesture_no_group_order` | none |
| 3.36 | Tap to select a unit or building | `battle.ts:381` | `TryWorldTap` | Verificeret | `gesture_tap`, `group_tap`; AI-023 emu | none |
| 3.37 | One-finger box select on touch | `battle.ts:636,725,771`, `input.test.ts` | `FirstMatchGesture` box mode, `CommitBox` | Afventer test | Mouse box played on 4187/4188; touch box log on staged 4194 (`ai100-touch-box/touch.json`, `units=2`) has no report; AI-084 verdict lists touch box Unverified | AI-070 touch run, AI-011 |
| 3.38 | Pan by one finger and an optional two-finger pan | `battle.ts:914-940` | `Pan` in `Update`; one-finger drag | Delvis | `gesture_pan`; two-finger pan is pinch only | AI-110 (proposed) |
| 3.39 | Pinch zoom with clamp | `battle.ts:914-940` | `Update` pinch (6 to 19) | Verificeret | AI-023 emu matrix; no fixture | AI-011 |
| 3.40 | Box filters: all, military, workers | `battle.ts`, `troop-bar.ts` | WORKERS and SELECT ARMY buttons; box takes everything | Delvis | `box_select`, `group_select`; no filter on the box | AI-087 |
| 3.41 | Tap destination or enemy after selection | `battle.ts:820` | `TryWorldTap` Move or Attack | Verificeret | `move_strike`, `AI023_ORDER` logs; played | none |
| 3.42 | Arm Attack move, then point | `main.ts:2000` | none | Mangler | Simulation `Advance` ready, no arm-and-aim control | AI-078, AI-087 |
| 3.43 | Pan, pinch, cancel or an extra finger never issue an order | `mobile-controls.test.ts` | `FirstMatchGesture.Invalidate` | Verificeret | `gesture_pan`, `gesture_extra_finger`, `gesture_cancel`, `gesture_long_hold`; AI-023 emu | AI-011 for device |
| 3.44 | System back (Android) cancels the top dialog or mode | `native-app.ts` | none (Escape deselects on desktop only) | Mangler | `FirstMatchRuntime.Update` handles `KeyCode.Escape` only | AI-104 (proposed) |
| 3.45 | Desktop shortcuts: right click, Shift, A, Q, S, H | `main.ts:1998-2002`, `input.test.ts` | Escape, I, Shift-box in `Update` | Delvis | Playtest branch `playtest/desktop-controls-20261205` (`964ab23`) is not merged | AI-110 (proposed) |
| 3.46 | Result: Victory, Defeat or Draw with the reason | `main.ts:1241-1260` | `OnGUI` result box at HEAD; staged `FirstMatchResultScreen` | Delvis | `victory`, `defeat`, `draw` fixtures; one line and no reason text at HEAD | AI-092 |
| 3.47 | Result: map and statistics for both sides | `match-settings.ts:171-207`, `match-scoring.ts` | staged `FirstMatchResultScreen.Rows` | Delvis | Counters Verificeret (`stats_*`); display staged only | AI-092 |
| 3.48 | Result: Back to map | `index.html:296-306` | staged VIEW MAP | Delvis | Staged button, no run | AI-092 |
| 3.49 | Result: Play again with the same settings | `main.ts:1691-1705` | HEAD: NEW; staged PLAY AGAIN | Delvis | NEW restarts the single fixed match; staged `VerifyResultPlayAgainSameSetup` | AI-092 |
| 3.50 | Result: Back to lobby | `index.html:296-306` | staged SETUP | Delvis | Staged button, no run | AI-092 |
| 3.51 | A finished match is read-only; reload restores the result | `main.ts:240` | `FirstMatchCombat.CanAcceptGameplay` | Verificeret | `terminal_reject`, `terminal_no_resume`, `terminal_hud`; played reload is open (AI-084 verdict) | AI-096 |

## 4. Matrix, gameplay parity (prompt section 4)

| ID | Spillerhandling | Referencefil / test | Unity-indgang | Status | Bevis | Næste opgave |
| --- | --- | --- | --- | --- | --- | --- |
| 4.01 | Gather gold, wood, stone, deliver on return, repeat | `economy.ts:10`, `tests/economy.test.ts` | `Issue("Gather")`, `FirstMatchSimulation.GatherTick` | Verificeret | `gather`; played 11 runs 4188 | none |
| 4.02 | Group gather with several workers | `battle.ts:483,811` | WORKERS then GOLD, WOOD or STONE; `FirstMatchPlacement.GatherGroup` | Delvis | `group_gather_*`, `group_gather_hud`; played 4189 (`units=3`). Rate looks far above Phaser (about 1035 wood by tick 1341) | AI-097 |
| 4.03 | Find idle workers: tap the idle count, cycle | `battle.ts:429`, `main.ts:1998` | IDLE (n) button, key I (`SelectIdleWorker`) | Verificeret | `idle_worker_cycle`, `idle_worker_none`; played 4187, 4188 | none |
| 4.04 | Select all workers | `main.ts:782` | WORKERS button | Verificeret | `group_select` family; played 4187 | none |
| 4.05 | Worker and income breakdown | `main.ts:782` | none | Mangler | Not in Unity | AI-078 |
| 4.06 | Resource inspection: type and remaining stock | `battle.ts:696` | none; deposits have no stock | Mangler | `FirstMatchSimulation` has no stock field | AI-113, AI-118 |
| 4.07 | Finite stock empties and workers redirect | `match.ts`, `pop-cap-dismiss-deposits.test.ts` | none | Mangler | Not modelled | AI-118 (proposed) |
| 4.08 | Per-source worker cap, excess redirect | `shared/match-settings.ts` | none | Mangler | Not modelled | AI-118 |
| 4.09 | See the footprint and cost before placing | `economy.ts:133`, `scouting-placement.test.ts` | `FirstMatchPlacement.Check`, `ShowGhost` | Verificeret | `placement_ghost_valid_invalid`; played 4189 | none |
| 4.10 | Explored-but-fogged ground is buildable; refusals do not reveal hidden objects | `economy.ts:133`, `tests/scouting-placement.test.ts` | `TryBuild` | Verificeret | `build_unexplored_reject`, `build_hidden_generic`, `build_rock_reject`, `build_overlap_reject` | none |
| 4.11 | Place Barracks, Farm, Archery Range on a free legal site | `economy.ts:21-31` | BUILD row, `TryBuild` | Verificeret | `build_free_site_ok`, `archery_range_build`; played 4189 | none |
| 4.12 | Place walls, harbor, tower, smithy, settlement, elite building | `economy.ts:23-34`, `main.ts:457` | none | Mangler | Only three kinds exist | AI-123 (proposed) |
| 4.13 | Build with a worker, add or replace a builder, resume | `server/match.ts` `resume-build` | RESUME (`FirstMatchPlacement.Resume`) | Verificeret | `construction_resume_by_other_worker`, `foundation_resume_cancel_hud`; played 4189 | none |
| 4.14 | Queue several builds or worker tasks | `economy.ts`, `battle.ts` | none | Mangler | One order per worker | AI-123 |
| 4.15 | Cancel a foundation with partial refund | `server/match.ts` `cancel-build` | CANCEL on a foundation (`CancelFoundation`) | Verificeret | `construction_cancel_refund_64_wood`, `_farm`; HUD fixture | none |
| 4.16 | Hall trains Peasants (60 gold, 95 ticks) | `economy.ts:101` | none (Simulation `FirstMatchTroops.Trains`) | Delvis | `peasant_*` keys; no Runtime button | AI-087 |
| 4.17 | Barracks trains Footman | `economy.ts:85-99` | TRAIN FOOTMAN | Verificeret | `recruitment`, `two_barracks_train_selected`; played | none |
| 4.18 | Barracks trains Pikeman; Range trains Archer | `economy.ts:93-95` | none (Simulation) | Delvis | `pikeman_*`, `archer_*`; no TRAIN buttons (AI-085 folded into AI-087) | AI-087 |
| 4.19 | Train Scout | `economy.ts:90` | none (Simulation) | Delvis | `scout_train` | AI-087 |
| 4.20 | Elite production (Knight, Siege) | `economy.ts:86,96` | none | Mangler | Not in Unity | AI-123 |
| 4.21 | Tiers: Hall upgrades, building upgrades, racial requirements | `main.ts:649,1805`, `tests/upgrade-tiers.test.ts` | none | Mangler | Not in Unity | AI-123 |
| 4.22 | Smithy research (weapons, armor, precision, vitality, range, speed) | `economy.ts:41-79` | none | Mangler | Not in Unity | AI-123 |
| 4.23 | Walls and towers, upgradable | `economy.ts:26,27,34` | none | Mangler | Not in Unity | AI-123 |
| 4.24 | Harbor and Settlement | `economy.ts:29,30` | none | Mangler | Not in Unity | AI-123, AI-120 |
| 4.25 | Repair a friendly building (20 HP for 1 wood and 1 stone) | `economy.ts:38-39`, `battle.ts:843` | none (Simulation `TryRepair`) | Delvis | `repair_*` 9 keys; no REPAIR button | AI-078 |
| 4.26 | Demolish with confirmation, HQ protected | `protocol.ts:193` | none | Mangler | Not in Unity | AI-123 |
| 4.27 | Rally point | `battle.ts:606` | none | Mangler | Not in Unity | AI-122 (proposed) |
| 4.28 | Pay and reserve on accept; release on cancel | `economy.ts`, `tests/production.test.ts` | TRAIN, CANCEL | Verificeret | `queue_cancel`, `peasant_cancel_refund`, `legacy_cancel_no_stale_pikeman`; KA-01 played | none |
| 4.29 | Wait for a legal spawn cell and population room | `production.test.ts` | `FirstMatchSimulation.ProductionTick` | Verificeret | `spawn_offset`, `capacity`, `farm_loss_spawn_hold` | none |
| 4.30 | Keep fielded troops when capacity falls; release queued reservations when the producer dies | `production.test.ts` | `Step` | Verificeret | `farm_loss_spawn_hold`, `building_loss_release` | none |
| 4.31 | Global Recruit with 1, 5, 10 buttons and distribution across producers | `global-production.ts`, `global-production.test.ts` | none (`queue_batch` is local FIFO) | Mangler | Not in Unity | AI-125 |
| 4.32 | Heroes are recruited one at a time | `heroes.ts`, `economy.ts:97-98` | none | Mangler | Not in Unity | AI-039 |
| 4.33 | Estimates are separate from live queues | `global-production.ts` | none | Mangler | Not in Unity | AI-125 |
| 4.34 | Attack move (Advance) | `battle.ts` advance mode, `match.ts:1578` | none (Simulation `Issue("Advance")`) | Delvis | `advance_*` 5 keys; no control | AI-087, AI-078 |
| 4.35 | Troop bar: All troops (no workers), unit types, hero shortcut | `troop-bar.ts`, `troop-groups.test.ts` | SELECT ARMY button only | Delvis | `group_select`; no per-type bar, no hero | AI-126 (proposed) |
| 4.36 | Re-tap an active group centres the camera | `troop-bar.ts` | none | Mangler | Not in Unity | AI-126 |
| 4.37 | Formations Line, Compact, Spread, with passage through chokepoints | `server/formations.ts`, `tests/formations.test.ts` | none (group slots only) | Mangler | `group_slot_order` covers slots, not formations | AI-124 |
| 4.38 | Group moves through the passage without stacking | `server/navigation.ts` | `IssueGroup` Move | Verificeret | `group_passage_runs`, `group_passage_queue`, `group_no_stack_arrival`; AI-069 played | none |
| 4.39 | Direct move, attack, Stop | `battle.ts:820,485` | `Issue` | Verificeret | `move_strike`, `stop_no_strike`; played | none |
| 4.40 | New target priority and defence reaction (counterattack) | `match.ts:1551`, `tests/army-regression.test.ts` | `Step` Defend | Verificeret | `counterattack_*`, `orc_defenders_*`; AI-084 passive raid played (Defeat at 3742) | none |
| 4.41 | Scout and Explore the map | `battle.ts:543`, `tests/scout-exploration.test.ts` | none (Simulation `Issue("Explore")`) | Delvis | `explore_*` 6 keys; no button | AI-087, AI-078 |
| 4.42 | Retreat | `battle.ts:547` | RETREAT | Verificeret | `group_retreat`; played | none |
| 4.43 | Melee strike, armor, cooldown, casualties | `match.ts:1903-1920`, `units.ts` | `Strike`, `FirstMatchCombat` | Verificeret | `melee`, `armor`, `casualty`, `strike_reach`; played | none |
| 4.44 | Ranged attack with projectile | `match.ts:1911-1917`, `battle.ts:1222-1237` | `Strike` (damage on the strike tick) | Delvis | `archer_strikes_at_range`; D-086-01 accepts no flight; AI-091 deferred | AI-089 (visual), AI-091 |
| 4.45 | Enemy hidden without sight; no precision targeting | `visibility.ts`, `hidden_target` | `Issue` Attack validation | Verificeret | `hidden_target`, `hidden_attack_reject`, `orc_defenders_fog_no_leak` | none |
| 4.46 | Support, siege and heavy units | `units.ts`, `tests/siege-races.test.ts` | none | Mangler | Not in Unity | AI-114 |
| 4.47 | Graphics and sound follow the combat event | `battle.ts:268-284` | `strike(id,tick)` callback to telemetry only | Delvis | AI-089 in progress (port 4190) | AI-089 |
| 4.48 | Army Groups: create from selection or an empty named template with targets | `army-templates.ts`, `tests/army-groups.test.ts`, `army-groups.spec.ts` | none (`selectedGroup` is a temporary selection) | Mangler | No Army Groups | AI-127 (proposed, Leverance 3) |
| 4.49 | Army Groups: add, move, remove members; exclusive membership; actual versus wanted | `army-group-details.ts` | none | Mangler | Not in Unity | AI-127 |
| 4.50 | Army Groups: expand the plan; priority; saved templates | `army-templates.ts` | none | Mangler | Not in Unity | AI-127 |
| 4.51 | Replenish: preview with price, capacity, queue; confirm; stale preview rejected | `army-templates.ts`, `tests/army-regression.test.ts` | none | Mangler | Not in Unity | AI-127 |
| 4.52 | Group loss, refill, group retreat, reopen | `tests/army-regression.test.ts` | none | Mangler | Not in Unity | AI-127 |
| 4.53 | Recruit a hero (Vanguard or Pathfinder) and Find hero | `heroes.ts`, `main.ts:831` | none | Mangler | Not in Unity | AI-039 |
| 4.54 | Vanguard War Cry | `heroes.ts:8`, `tests/hero-abilities.test.ts` | none | Mangler | Not in Unity | AI-057 |
| 4.55 | Pathfinder Arrow Storm (six nearest visible enemies, stable tie order) | `heroes.ts`, `hero-abilities.test.ts` | none | Mangler | Not in Unity | AI-058, AI-059 |
| 4.56 | Hero XP, level, HP, cooldown and cast signal; same hero after death | `heroes.ts:4-7`, `heroes.test.ts` | none | Mangler | Not in Unity | AI-039 |
| 4.57 | Orc as the computer: collect, build, train, raid, defend | `computer.ts`, `tests/computer.test.ts` | `FirstMatchSimulation.ThinkOrcs`, `HomeDefense` | Verificeret | `orc_milestones`, `orc_home_defense_*`, `orc_defenders_*`; AI-084 11 runs on 4188 (before AI-090; C-RACE reruns after it) | AI-096 |
| 4.58 | Play as Orc | `race-rules.ts`, `tests/races.test.ts` | none | Mangler | `TryBuild` rejects `team != 0` | AI-093 |
| 4.59 | Human as the computer | `computer.ts:52,122` | none | Mangler | Brain keyed to Orc ids | AI-094 |
| 4.60 | Dwarf, Elf, Undead rules and overrides | `race-rules.ts`, `tests/races.test.ts` | none | Mangler | Not in Unity | AI-114 |
| 4.61 | Same race on both sides | `shared/protocol.ts` | none | Mangler | Not in Unity | AI-093 |
| 4.62 | Computer uses scouting, heroes, difficulty and map rules | `computer.ts` | none | Mangler | Scripted Orc plan only | AI-094 |
| 4.63 | Naval: build a Harbor and transports or warships | `economy.ts:29`, `tests/naval-islands.test.ts` | none | Mangler | Not in Unity | AI-120 (Leverance 4) |
| 4.64 | Board, Transfer, Unload at a legal coast; capacity and load status | `protocol.ts:178-180`, `server/coast.ts` | none | Mangler | Not in Unity | AI-120 |
| 4.65 | Auto pickup, interrupted pickup, unload only own passengers | `match.ts`, `naval-islands.test.ts` | none | Mangler | Not in Unity | AI-120 |
| 4.66 | Classic: win by destroying the HQ | `main.ts:240` | `Step` outcome | Verificeret | `victory`, `defeat`; 11 played Victory runs, passive Defeat | none |
| 4.67 | Classic: tie, simultaneous HQ loss, last-tick priority | `match-scoring.ts` | `Step` outcome | Verificeret | `draw` | none |
| 4.68 | Classic with a time limit; score at the limit | `match-scoring.ts` | none | Mangler | No timer | AI-121 (proposed) |
| 4.69 | Control Points: win by HQ or by holding points | `tests/control-match.test.ts`, `match-scoring.ts` | none | Mangler | Not in Unity | AI-121 |
| 4.70 | End statistics: delivered, trained, buildings, losses, survivors, score | `match-scoring.ts`, `match-settings.ts:171-207` | `FirstMatchStats` (counters only) | Delvis | `stats_counts_scripted_match`, `stats_save_restore`; no display | AI-092, AI-121 |
| 4.71 | Balance values fail a test when price, stat or ability changes | `tests/balance.test.ts` | none | Mangler | AI-009 values are literals in `FirstMatchTroops` and `FirstMatchEconomy` | AI-128 (proposed) |

## 5. Matrix, save, pause, audio and online (prompt section 5)

| ID | Spillerhandling | Referencefil / test | Unity-indgang | Status | Bevis | Næste opgave |
| --- | --- | --- | --- | --- | --- | --- |
| 5.01 | Autosave while playing, SAVE button | `solo.ts:8-62` | `Tick` (every 20 ticks), SAVE, `MatchSaveStore.Save` | Verificeret | `save_resume`; AI-018 Web reload restored progress | none |
| 5.02 | Pause and Resume, no tick while paused | `solo.ts:30` | PAUSE, RESUME | Verificeret | `motion_pause`; played | none |
| 5.03 | Cold restart equals an uninterrupted run | `tests/resume.test.ts` | `MatchSaveStore.TryLoad` | Verificeret | `*_save_restore` keys, 40+ at ticks 0 to 400 | none |
| 5.04 | Incomplete write and valid fallback | `solo.ts` | `MatchSaveStore` current plus previous generation | Verificeret | `recovery`; AI-018 played two invalid generations | none |
| 5.05 | Background the app and return (Android home, tab hidden) | `solo.ts:30` | `OnApplicationPause` saves and clears the accumulator | Afventer test | Code only; no device or lifecycle run | AI-011, AI-103 |
| 5.06 | Save keeps map, seed, rules, race, economy, orders, queues, fog, AI, heroes, groups | `resume.test.ts` | `MatchState` | Delvis | Economy, orders, queues, fog, AI Verificeret by the restore keys. No race, rules, heroes or groups exist to save | AI-093, AI-105 |
| 5.07 | Leave: the solo save is removed and the consequence is explicit | `main.ts` Leave | none | Mangler | No Leave or exit item | AI-102 (proposed) |
| 5.08 | Save and quit | `native-app.ts` | none | Mangler | Not in Unity | AI-102 |
| 5.09 | Practice session separate from the solo slot | `solo.ts` | none | Mangler | Single save path (`first-match.json`) | AI-107, AI-102 |
| 5.10 | Cancelled overwrite keeps the old match | prompt E2E 2 | none | Mangler | No confirm (2.16) | AI-092, AI-102 |
| 5.11 | Order accept, reject, attack, hit, loss, alert and victory sounds | `audio.ts:1-105` | none (no `AudioSource` in `Runtime/`) | Mangler | Grep of `Runtime/` | AI-054 (raise to P1) |
| 5.12 | Mute and play with sound off | `audio.ts` | none | Mangler | Not in Unity | AI-054, AI-108 |
| 5.13 | Order, resource and danger info readable without sound | `battle.ts`, `style.css` | markers, toasts, notice line | Verificeret | `ray_miss_notice`, `terminal_hud`; played | none |
| 5.14 | Private room: Play with a friend, five-character code, copy or share, join | `rooms.ts`, `network.ts`, `tests/socket.test.ts` | none | Mangler | No network code in Unity | AI-119 |
| 5.15 | Lobby seats, race pick, Ready and Cancel ready, host edits, guest read view, rule change resets Ready | `rooms.ts:206-222`, `tests/socket.test.ts` | none | Mangler | Not in Unity | AI-119 |
| 5.16 | Public Find opponent and Cancel search; Practice while queued | `rooms.ts`, `main.ts` | none | Mangler | Not in Unity | AI-119 |
| 5.17 | Reconnect to the same seat (45 s, optional 90 s in a private lobby) | `network-lifecycle.test.ts`, `rooms.ts` | none | Mangler | AI-010 fixed the Node restart test on Windows (Phaser side) | AI-119 |
| 5.18 | Disconnect during pause, forfeit | `rooms.ts`, `tests/socket.test.ts` | none | Mangler | Not in Unity | AI-119 |
| 5.19 | Two-sided rematch, map vote, swap sides | `main.ts:1262-1275` | none | Mangler | Not in Unity | AI-119 |
| 5.20 | Server rejects ownership, target and state errors | `server/validate.ts` | none | Mangler | Not in Unity | AI-119 |
| 5.21 | Two independent clients against one target backend | prompt section 5 | none | Mangler | Needs the Node protocol decision under AI-002 | AI-119 |

## 6. Matrix, visuals, stutter and load (prompt section 6)

| ID | Spillerhandling | Referencefil / test | Unity-indgang | Status | Bevis | Næste opgave |
| --- | --- | --- | --- | --- | --- | --- |
| 6.01 | A marching unit moves without hitching at mobile zoom | `battle.ts:994,1019` (smoothing) | `FirstMatchMotion`, `UpdateEntity` | Afventer test | AI-022 removed 28-frame tile jumps on 4178. The user still reports hitching. AI-100 is measuring on 4188/4189 and has no numbers in a report | AI-100, AI-111 (proposed) |
| 6.02 | Pan past terrain and buildings without a frame drop | prompt section 6 | `Pan`, `RenderUnits` | Afventer test | AI-100 | AI-100 |
| 6.03 | A new group order or first attack or first ability without a hitch | prompt section 6 | `IssueGroupOrder`, `Strike` | Afventer test | AI-100 | AI-100 |
| 6.04 | Pause and resume and save do not stall a frame | prompt section 6 | `Save` runs every 20 ticks inside `Tick` | Afventer test | `MeasurementTelemetry` (AI-025, AI-047) can read it; no result | AI-100 |
| 6.05 | Find hero, own side and a danger ability in a dense fight at mobile zoom | AI-040 baseline | `AshAndIronPresentation` | Delvis | AI-013 visual gate **Revise**; AI-042 units done; AI-089, AI-095 pending | AI-089, AI-095, AI-046 |
| 6.06 | Hit flash, death, building damage, arrow visuals | `battle.ts:1207-1262` | `AshAndIronPresentation` (strike pose only at HEAD) | Delvis | AI-089 in progress on port 4190 | AI-089 |
| 6.07 | 32 versus 32 with real orders | `tests/massive.spec.ts` | `FirstMatchDensityFixture` (D20 passage) | Mangler | No 32v32 scenario. AI-031 is Backlog | AI-031 |
| 6.08 | 64 versus 64 | `massive.spec.ts` | none | Mangler | Not built | AI-031 |
| 6.09 | 100 versus 100 at 30 FPS | AI-024 | none | Mangler | Not built | AI-031, AI-063 |
| 6.10 | Cold and long warm run on a Pixel 3 | AI-011 | `MeasurementTelemetry` | Afventer test | Physical device not attached | AI-011, AI-063 |

## 7. Proposed cards (from AI-102)

Common rules: Simulation work stays inside `Simulation/` plus fixture keys, Runtime work has one writer and runs after AI-087 and AI-092 release `FirstMatchRuntime.cs`. Each fixture key is added to the `AI004_OPENING_FIXTURES_SUCCEEDED` line. Orc milestones stay `war_barracks_ready=258 first_raid=1601 hq_attacked=1954` unless a card records a decision.

### Leverance 1

- **AI-102 Save-slot lifecycle and exit consequences** (Runtime plus `MatchSaveStore`; Architect decision first). Decide what a finished-match save does on return to the menu, what Leave and Save and quit mean (prompt section 5), and what the Resume card shows (race, map, play time from `tick`, saved-at from the file time).
  - Scenario: win a match, tap SETUP, relaunch. Start a match, play 60 s, SAVE, tap NEW, cancel the confirm.
  - Fixtures: `savelife_finished_not_resumable_or_marked`, `savelife_new_confirm_cancel_keeps_slot`, `savelife_new_confirm_replaces`, `savelife_resume_card_fields`, `savelife_save_and_quit_roundtrip`, `savelife_old_save_loads`.
  - Expected: the cancelled overwrite leaves the slot byte-identical; the Resume card names race, map, time and saved-at; the policy is written in the report.
- **AI-103 Leverance 1 journey test** (Playtester, no new code). A scripted Playwright journey at 420x740 and 412x915, offline: menu, pick race, Play, gather and build, SAVE, close the tab, reopen, Resume, win by Line B, result, SETUP, Play again. Include a double tap on PLAY, NEW then cancel, and a corrupt save.
  - Fixtures: the AI-092 keys plus a log contract `AI103_JOURNEY step=n ok=1`.
  - Expected: one match per Play, no order from a UI tap, the Victory result after reload is read-only, and a report with build ID, port, viewport and input type.
- **AI-104 System back and the dialog stack** (Runtime). One active dialog; Escape and Android back close the top item (placement, setup, result, confirm), then deselect, then ask to leave.
  - Scenario: open placement, press back, then back again with a unit selected, then back in the menu.
  - Fixtures: `dialog_stack_back_order`, `dialog_stack_no_world_order`, `back_in_menu_exits_confirm`.
  - Expected: no order is issued by a back press; each press closes exactly one layer.
- **AI-105 Match settings model** (Simulation, versioned `settings` block in `MatchState`). Population cap, start resources, optional time limit, Classic only, with defaults, a reset, validation messages and a copy in the save. Default values keep today's state byte-identical.
  - Scenario: start with cap 60 and 100 gold, save, reload, check the stored rules.
  - Fixtures: `settings_default_state_identical`, `settings_cap_enforced`, `settings_start_bank`, `settings_invalid_rejected_text`, `settings_save_restore`, `settings_old_save_loads`.
  - Expected: old saves load unchanged and the AI-009 start stays the default.
- **AI-106 Match settings screen** (Runtime, after AI-105 and AI-092). A settings page reachable from the setup screen with reset and an error line per field.
  - Scenario: set cap 5, see "Population cap must be at least 10", reset, play.
  - Fixtures: `settings_screen_targets_48dp`, `settings_screen_reset`, `settings_screen_play_uses_values`.
  - Expected: the started match shows the entered values in the HUD.

### Leverance 2

- **AI-107 Practice framework and lesson 1 First orders** (Runtime, Simulation start state, separate save slot). Lesson state, a step prompt row and a return to the menu. Uses worker select, mine inspection (stock text from AI-113), TRAIN and Attack move.
  - Scenario: start a solo save, enter Practice, finish lesson 1, return, Resume the solo save.
  - Fixtures: `practice_slot_separate`, `practice_lesson1_steps`, `practice_exit_returns_menu`, `practice_does_not_touch_solo_save`.
  - Expected: the solo save is byte-identical before and after; each step clears on the real action.
- **AI-108 Options panel and top-bar detail** (Runtime). Options opens pause, sound toggle (wired when AI-054 lands), statistics and exit with consequence text; the POP field shows used, reserved and capacity.
  - Scenario: open Options with a worker selected, close, confirm no order was issued.
  - Fixtures: `options_panel_targets`, `options_no_world_tap`, `pop_reserved_shown`.
  - Expected: the panel keeps focus until closed and the reserved figure matches `state.reserved[0]`.
- **AI-109 Minimap upgrade** (Runtime). Fog and explored terrain, a camera rectangle, drag to scroll, and a larger Map overview with base and last attack (alerts stay with AI-056).
  - Scenario: scout across the passage and watch the explored area grow, drag the minimap, open the overview.
  - Fixtures: `minimap_fog_matches_state`, `minimap_drag_moves_camera`, `minimap_hidden_enemy_not_drawn`.
  - Expected: no hidden Orc appears on the minimap.
- **AI-110 Input completion** (Runtime). Optional two-finger pan, right click move and attack, Shift add, A attack move arm, S stop, H base, Q idle, merged from the unmerged `playtest/desktop-controls-20261205` work after review.
  - Scenario: with a mouse and with touch, issue each order, then pan with two fingers.
  - Fixtures: `input_rightclick_move`, `input_a_arms_advance`, `input_two_finger_pan_no_order`.
  - Expected: the existing `gesture_*` keys stay green; a second finger never issues an order.
- **AI-111 Stutter fix** (Simulation or Runtime per the AI-100 finding; placeholder). Scope from AI-100: frame hitch, tick snapping, camera or a costly operation.
  - Scenario: the AI-100 segments (still camera and one marching unit, a pan, a group order, first attack) with three repeats.
  - Fixtures: `stutter_p95_frame_ms_budget`, `stutter_unit_position_smooth`.
  - Expected: p95 at or under 36.7 ms and no frame over 100 ms in each repeat, per the AI-024 budget.
- **AI-112 First-run at real mobile zoom** (Playtester). Prompt section 7 Leverance 2: first-time experience at real zoom after AI-087, AI-092 and AI-109. Fixtures: none new. Expected: the AI-050 observation set on the new HUD.
- **AI-113 Resource inspection and Gather here** (Runtime plus a small Simulation call). Tap a deposit to see type and "unlimited" (or stock once AI-118 lands) and a GATHER HERE button, so a Move onto a deposit is no longer the only tap.
  - Scenario: select a Peasant, tap the wood deposit, tap GATHER HERE.
  - Fixtures: `deposit_select_panel`, `gather_here_order`, `wood_deposit_reject` stays green.
  - Expected: the Peasant gathers at that deposit.
- **AI-125 Production sheet** (Runtime after AI-087). Recruit, Upgrades and Queues tabs with price, count, reserved capacity, status and ETA, and global Recruit 1, 5 and 10 over available producers; heroes one at a time.
  - Scenario: queue 5 Footmen over two Barracks, cancel the newest, see the refund.
  - Fixtures: `recruit_batch_5_distributes`, `recruit_reserved_matches_state`, `recruit_estimate_not_queue`.
  - Expected: the cost and reservation equal the sum of the queued slots.
- **AI-126 Troop bar** (Runtime). All troops, unit type chips, hero shortcut, re-tap centres the camera.
  - Scenario: with 3 Footmen, 2 Pikemen and 1 Archer, tap each chip, re-tap All.
  - Fixtures: `troopbar_all_excludes_workers`, `troopbar_retap_centres`.
  - Expected: no order is sent by a camera move.

Leverance 3 to 5 cards named in the matrix (AI-114 other races, AI-115 remaining practice lessons, AI-116 guide and wiki, AI-117 maps, AI-118 finite stock, AI-119 online, AI-120 naval, AI-121 time limit and Control Points, AI-122 rally point, AI-123 structures and progression, AI-124 formations, AI-127 Army Groups and Replenish, AI-128 balance values test) are **named only**; write their scenarios when the coordinator schedules them.

## 8. Conflicts and risks

- **Runtime is a single writer.** AI-092 and AI-087 both touch `FirstMatchRuntime.cs`. AI-092 uses ≤6 hook lines, so it should merge first, then AI-087. AI-102, AI-104, AI-108, AI-109 and AI-110 all touch Runtime and queue behind them.
- **AI-090 changed behaviour without orders** and the AI-084 sign-off was on 4188 without it. The victory claim at 4.57 and 4.66 must be re-played on C-RACE (AI-096), including the terminal check.
- **AI-097** may change the gather rate. Row 4.02 stays Delvis until that is decided.
- **Unmerged work.** The `playtest/desktop-controls-20261205` and `playtest/claude-20261205` branches carry desktop controls, melee swings and a preview of AI-092. Do not count them as parity.
- **Starting bank.** The matrix treats the AI-009 start 45/55/20 as a deliberate deviation. Phaser starts 300/180/120.
- **Escalation.** The save-slot policy in AI-102 is a product and rules decision that several cards depend on (AI-092, AI-107, AI-119). Recommend escalation to Opus (Architect) before AI-102 starts.

## 9. Matrix, scale and battalions (prompt sections 3, 7-10; from AI-150)

Added by the Architect in [AI-150](ai-150-scale-architecture.md) on 2026-12-07 at `8c28b34`. These rows are not counted in the section 1 summary. "Track A" is the Pixel 3 smaller-battle track (rows 6.07–6.10, unchanged). "Track B" is the 1,000-unit target, proven first in the scale lab (`unity/ScaleLab/`) as a Web build in the phone browser. A phone-browser result is labelled "browser-on-phone, not native". Every Track B phone row stays **Afventer test** (Afventer fysisk test) until the user's export exists.

| ID | Spillerhandling | Referencefil / test | Unity-indgang | Status | Bevis | Næste opgave |
| --- | --- | --- | --- | --- | --- | --- |
| 9.01 | See and play a battle with 1,000 active, simultaneously visible units on a mid-range phone | prompt §10 mobile gate; AI-150 §2.15 | none (lab planned) | Mangler | No lab exists | AI-151, AI-153, AI-157 |
| 9.02 | Same as 9.01 on a high-profile phone at 60 FPS (p95 ≤ 18 ms) | prompt §10 | none | Mangler | — | AI-153, AI-157 |
| 9.03 | Standard soldiers are readable at battle zoom with 300–600-tri LOD0, LOD1 and impostor | prompt §8.1–8.3 | none | Mangler | Blender is not installed; procedural generation is planned | AI-152 |
| 9.04 | Soldiers animate (idle, run, attack, death) with the hit frame on the sim strike tick | prompt §8.2 | none | Mangler | — | AI-151 (format), AI-152 (clips) |
| 9.05 | The army is drawn without per-unit GameObjects (RenderMeshInstanced, chunk batches, bounds) | prompt §7 GPU army | `AshAndIronPresentation` uses about 8 renderers per unit (AI-129 scale notes) | Mangler | AI-129 re-review 2 | AI-151 |
| 9.06 | Rings, HP bars, swings and flashes stay readable at scale (instanced bands 9/10/40–42, bars only on damaged or selected units, selection LOD) | AI-129 scale notes | `FirstMatchCombatFx` (per unit) | Mangler | — | AI-151 |
| 9.07 | A mass order through a bridge reaches the far bank (shared flow field) | `src/server/navigation.ts`; prompt §7 | `FirstMatchNav` (A*, first-land scale) | Mangler | — | AI-151 |
| 9.08 | A new wall or blocked bridge reroutes the army without units entering blocked cells | prompt §7, §9 | none | Mangler | — | AI-151 (`scale_ff_*` keys) |
| 9.09 | An order to an unreachable spot goes to the nearest reachable cell with feedback | Phaser blocked-destination rule | AI-029 group passage (first-land) | Mangler | — | AI-151 |
| 9.10 | Dense crowds on a bridge do not stall the frame (capped hash queries) | prompt §7 | none | Mangler | — | AI-151, AI-153 |
| 9.11 | Units move smoothly between ticks at scale; markers and picking follow the drawn body | prompt §7 rate and display | `FirstMatchMotion` (AI-022, first-land) | Delvis | First-land only | AI-151 |
| 9.12 | Tap a soldier to select its battalion; double-tap to select only that soldier | prompt §3 battalions | none | Mangler | — | AI-154, AI-155 |
| 9.13 | Battalion chip shows symbol, actual/desired strength and one status | prompt §3; `army-group-details.ts` | none | Mangler | — | AI-155 |
| 9.14 | Move, Attack-move, Stop and Line/Compact/Spread give one acknowledgement per battalion | `tests/formations.test.ts`; prompt §3 | AI-124 (named) | Mangler | — | AI-155 |
| 9.15 | Pull one battalion back through a chokepoint while the others keep fighting | prompt §9 | none | Mangler | — | AI-155 |
| 9.16 | Battalion membership is exclusive with stable IDs; replenish follows group priority | `tests/army-groups.test.ts` | AI-139 (Backlog) | Mangler | — | AI-154, AI-159, AI-139 |
| 9.17 | The hero keeps a dedicated icon and its own selection while following a battalion | prompt §3 | none | Mangler | — | AI-156 |
| 9.18 | A hero area ability picks the six nearest visible enemies with a stable tie-break, through the grid | `tests/hero-abilities.test.ts` | none | Mangler | — | AI-156 |
| 9.19 | Touch under maximum load acknowledges within 100 ms (p95) with 0 unintended orders | AI-024 1.4 gesture set | AI-110 touch (first-land) | Mangler | — | AI-155, AI-157 |
| 9.20 | The same seed gives the same battle in editor, desktop browser and phone browser (state hash) | prompt §7 seeded tests | first-land fixtures (separate) | Mangler | — | AI-151, AI-153 |
| 9.21 | Main project on URP with first-land unchanged in rules and accepted in looks | prompt §8.3 | built-in pipeline today (`Shader.Find("Standard")`) | Mangler | — | AI-158 |
| 9.22 | Skirmish with 500 per side from normal production, fog and minimap at scale, save at the tick boundary | `match-settings.ts` cap 500 (max 2,000); prompt §9 | none | Mangler | — | AI-159 |

Candidate deviations D-151-01 (staggered 5 Hz target scan), D-151-02 (visual projectile cap) and D-151-03 (battalion orders as the default in large battles) are ruled in AI-154. They are registered in the deviation register only when AI-159 applies them to the skirmish ruleset.

## Checkpoint

- **Assignment:** AI-101. **Status:** Done (matrix written, evidence from fixtures, reports and code reading; no run by me).
- **Changed files:** `docs/team/parity-matrix.md` only. No code, backlog or checkpoint edit. No commit.
- **Build and environment:** branch `ai-004-first-unity-match`, HEAD `7a79c66`, 200 fixture keys; AI-092 staging read at `.tmp/ai092-unity-20261205` (uncommitted).
- **Open issues:** AI-092 acceptance report, AI-087, AI-089, AI-093 step 1 and AI-097 results are not at HEAD, so rows that depend on them may move to Verificeret once they merge and run. The AI-100 stutter numbers do not exist yet.
- **Exact next action:** the coordinator adds AI-102 to AI-113, AI-125 and AI-126 to the backlog (AI-102 after an Architect decision), keeps AI-092 as the single Runtime writer, then dispatches AI-103 once AI-092 has an accepted run and AI-111 once AI-100 reports.
