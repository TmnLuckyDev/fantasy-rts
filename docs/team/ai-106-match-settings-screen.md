# AI-106: match settings screen and the AI-105 Runtime sites (Game Coder)

- **Owner:** Game Coder. Held the Runtime writer lock.
- **Spec:** D-105-04..07 and the AI-106 card in [AI-102/105 decisions](ai-102-save-slots-settings-decisions.md), the "Runtime sites left for AI-106" in [AI-105](ai-105-match-settings.md), and the flow state in [AI-093 step 4](ai-093-step4-runtime.md).
- **Branch:** `ai-004-first-unity-match`. Staging worktree `.tmp/ai106-unity-20261207`, started on `955cdff`, moved to `05030b0` before any edit landed, then rebased onto `37e6934` (AI-091 missiles, AI-117b map terrain). The rebase conflicted only in the verifier's call list and marker line, and those conflicts were resolved by keeping both sides. `Library` was copied from `.tmp/ai093s4-unity-20261206`.
- **Port:** 4202.

## 1. What the player can do now

- **Open MATCH SETTINGS from the menu.** The button is the last menu row. When BACK TO MATCH is shown, the two buttons share the row, so the menu still fits 360x640. The button reads "MATCH SETTINGS · CUSTOM" when the stored settings differ from the defaults. On a half-width button the label takes two lines.
- **Set the population cap and the starting gold, wood and stone.**
  - Each value has a `-` and a `+` stepper.
  - A tap steps the cap by 10 and each resource by 5.
  - Holding a stepper steps by 100: the first step comes at 0.45 s and the next ones every 0.25 s, and the release adds nothing.
- **See why a value is refused.** A step past a bound leaves the value at the bound and shows that field's `Validate` text under the rows, for example "Population cap must be at least 10." or "Starting gold must be 0 to 100000.". Only the failing row's value box turns red.
- **See what is not available yet.** Eight greyed rows are shown: CONTROL POINTS, MORE MAPS, RANDOM STARTS, TIME LIMIT, SITES PER SIDE (FIXED), FINITE STOCK, WORKER LIMITS and TOWN HALL TIERS. Each one reads "NAME · LATER" when it fits on one line and wraps to two lines when it does not. Tapping a row shows `Validate`'s text for that field (for example "Town Hall tiers arrive in a later update.") and changes nothing.
- **RESET, SAVE, CLOSE.**
  - RESET fills the form with `Defaults()` and stores nothing.
  - SAVE validates the form, stores it as the `AshAndIron.Setup.MatchSettings` preference and closes the screen.
  - CLOSE, Esc and Back discard the edits. They are the one back path.
- **Start a match with those values.** PLAY starts with the preference. The HUD bank and the POP limit follow it, and the computer keeps its +30 gold head start on First Land.
- **Keep a saved match's own rules.** Changing the preference never touches a save. RESUME continues with the save's own cap and start. PLAY AGAIN replays the ended match's own settings, `SettingsOf(s)`, and does not write the preference.
- **A broken preference resets itself.** A stored preference that fails `Validate` or does not parse loads as `Resolve(pref)`, and the menu shows "Saved settings were invalid and have been reset." once.

## 2. Changes by file

Only Runtime-lock files, the verifier and `unity/scripts` changed. Nothing in Simulation, `AshAndIronPresentation.cs`, `FirstMatchCombatFx.cs`, `FirstMatchKindArt.cs` or `unity/ScaleLab/` changed, and the save format is unchanged.

| File | Change |
|---|---|
| `Runtime/FirstMatchSettingsScreen.cs` (+ `.meta`, new) | `MatchSettingsForm`: the draft, the stepper press, hold and release contract, the bound messages taken from `Validate`, the LATER rows and their `Validate` texts, and `IsCustom`. `FirstMatchSettingsScreen.Compute`: the pure layout in HUD units. |
| `Runtime/FirstMatchFlow.cs` | `Settings` (the preference) and `Form`, plus `OpenSettings`, `SaveSettings`, `CloseSettings`, `ResetSettings`, `TapLater`, `StepperDown` and `StepperUp`. `StartSettings` is either the one-shot PLAY AGAIN settings or `Settings`. `PlayAgain` sets `SettingsOf(s)` for that one start. `Play` toasts an invalid preference and starts nothing (D-105-07). `Back` closes the settings screen first. The menu row and `DrawSettings` were added. Opening, SAVE, CLOSE and Back use the existing double-tap lock, and every other settings input is ignored while the lock runs. |
| `Runtime/FirstMatchSetup.cs` | `Start(setup, settings, out toast)` calls `NewMatch(setup, settings)`, and `Start(setup, out toast)` is `Start(setup, null, …)`. New `LoadSettings`, `StoreSettings`, `SettingsKey` and `SettingsResetToast`. New `SaveInfo.Map` = `MapName(SettingsOf(s).map)` in `FileSaveProbe`. |
| `Runtime/FirstMatchSetupScreen.cs` | New `SetupLayout.Settings` row. `InfoLine` uses `SaveInfo.Map`, falling back to "First Land". |
| `Runtime/FirstMatchRuntime.cs` | `NewStateWithoutSaving` passes `flow.StartSettings`. The `AI106_HUD` log line records the drawn POP limit, the cap and the bank when the match or the limit changes. The HUD limit already called `FirstMatchSimulation.PopulationLimit`, so it needed no change. |
| `Editor/FirstMatchFixtureVerifier.cs` | 12 new keys (section 3), `InputProbe.Ret`. |
| `unity/scripts/menu-geometry.mjs` | `noSave.settings`, `withSave.settings` and `settingsGeo` (the settings screen targets). |
| `unity/scripts/ai106-settings-playtest.mjs` (new) | The played checks (section 4). |

### Decisions and deviations

- **Placement of MATCH SETTINGS.** The AI-102 card puts the button under the race cards. I put it as the last menu row so that no existing target moves (race cards, difficulty, PLAY, RESUME). The button shares its row with BACK TO MATCH, which keeps the menu inside 360x640 with insets. The existing drivers' PLAY and RESUME coordinates are unchanged.
- **LATER row texts.** Each tap toast is `Validate`'s own message for that field, so there is one source of truth. The SITES row is tagged FIXED, following D-105-05 ("FIXED ON FIRST LAND").
- **PLAY AGAIN does not write the settings preference.** It uses the ended match's settings for that one start. The race choice is still stored, as in AI-093 step 4.

## 3. Evidence: fixtures

Unity 6000.6.5f1 in batch mode, `FirstMatchFixtureVerifier.RunOpeningEconomy`, run through `Start-Process -Wait`.

- **Parent** (`37e6934` in `.tmp/ai106-parent-20261210`, unmodified, `unity/Logs/ai106-parent3.log`): exit 0, 363 keys.
- **AI-106** (rebased staging `6e3b4ef`, `unity/Logs/ai106-run4.log`): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with **375 keys, all `=1`**, which is 363 plus 12 new. No fixture failure and no compile error.
- **Before the rebase** (`05030b0`): parent 347 keys against AI-106 359 keys, with the same pinned-line result as below.

**Pinned lines (241 sorted `AI0xx_`/`AI1xx_` lines, parent against AI-106):** the only differences are:
- 8 extra `AI092_SETUP action=play player=human opponent=orc difficulty=normal supported=1` lines, logged by the new fixtures' PLAY calls;
- the wall-clock `p95_ms` and `max_ms` values in `AI137_NAV_BUDGET`, which are not pinned. `max_expanded=914` and the allocation counters are unchanged.

Everything else is byte-identical, including:
- `AI027_ORC_MILESTONES`
- `AI083_PASSIVE`
- both `AI080_STATS` lines
- `AI093_STATE_MOVE`
- `AI093_*`
- `AI094_*`
- `AI117B_FIRST_LAND`

The default path is byte-identical: `settings_runtime_sites_wired` checks that a default menu PLAY through the real `NewStateWithoutSaving` gives the same JSON as `NewMatch()`.

| Key | What it proves |
|---|---|
| `settings_screen_targets_48dp` | At 412x915 (with no insets and with 48/34 insets), 420x740, 390x844, 360x640 (24/20), 1440x900 and 1280x720: all 19 settings targets are at least 48 dp, inside the safe area and not overlapping. The screen fits. Labels, six-digit values, two-line LATER rows and the longest message fit. The menu with MATCH SETTINGS fits in all four save/back combinations, and its label fits with and without CUSTOM. |
| `settings_screen_reset` | RESET fills `Defaults()` and stores nothing. SAVE stores the preference exactly. The menu shows CUSTOM. The preference loads in a new session. RESET followed by SAVE stores the defaults again. |
| `settings_screen_close_discards` | CLOSE drops the edits, and the next open starts from the stored preference. CLOSE after a SAVE keeps the saved values. |
| `settings_screen_bound_message` | `-` at cap 10 keeps 10 and shows "Population cap must be at least 10.", which is `Validate`'s text. Past 2000 stops at 2000. Gold 3 minus 5 gives 0 with the gold text, and only the gold row is marked. Stone at 100000 stays. The long press gives +100 at 0.45 s and every 0.25 s with no step on release. A button seen up after the 0.1 s grace counts as a tap. SAVE refuses an invalid draft with the message. |
| `settings_screen_greyed_later` | All 8 rows toast their exact D-105-07 text and change neither the form nor the preference. Each row is an unsupported field per `Supported`. The row texts include "TOWN HALL TIERS  ·  LATER". |
| `settings_screen_play_uses_values` | Cap 20 and gold 100 are set with the steppers and saved, then PLAY runs through the Runtime. The state equals `NewMatch(setup, Custom(20,100,55,20))` and the bank is 100/55/20 against 130/55/20. The Runtime `PopulationLimit` is 10, then 20 with 1 Farm, 20 with 2 Farms and still 20 with 3. The default cap with 3 Farms gives 40. |
| `settings_play_again_keeps` | PLAY AGAIN on an ended cap-20 / 100/0/7 match starts with bank 100/0/7 against 130/0/7. The result equals `NewMatch(SetupOf(s), SettingsOf(s))`. The preference is not written and the one-shot is cleared. The next menu PLAY uses the defaults. |
| `settings_screen_back_closes` | Back closes the settings screen first and discards the edits. A Back inside the lock is used up and does nothing. Then the old chain runs: back to the match, or nothing left on the first menu. |
| `settings_saved_match_keeps` | A cap-50 / 200-gold match is saved, and the preference is then changed to the defaults. The loaded save is unchanged and keeps cap 50, and 5 Farms give 50. The resumed match continues byte-identical for 300 ticks. The Resume card reads "First Land", reads "Ashford Crossing Classic" for a save on that map, and reads "First Land" for a save without a settings block. A new match then uses the changed preference. |
| `settings_pref_invalid_reset` | A valid preference loads silently. A cap of 5 resolves to 500 and keeps the start. `mode=control` resolves to classic and keeps the cap. Unparsable text gives `Defaults()`. Each invalid case shows the reset text once, and loading never rewrites the stored preference. PLAY with an invalid preference toasts and starts nothing. |
| `settings_double_tap_one_transition` | A double tap on MATCH SETTINGS, SAVE or CLOSE causes one transition. Steppers, LATER rows, RESET, SAVE and CLOSE inside the lock are ignored. A second tap after SAVE can neither start a match nor reopen the screen. |
| `settings_runtime_sites_wired` | The default menu PLAY through the Runtime is byte-identical to `NewMatch()`. `Start(setup, settings)` equals `NewMatch(setup, settings)`, and `Start(setup)` equals `Start(setup, null)`. Source pins cover the four AI-105 sites and the HUD limit. |

## 4. Evidence: candidate and played checks

| Item | Value |
|---|---|
| Source | staging `6e3b4ef` on `37e6934` |
| Build | `FirstMatchWebBuild.BuildWeb`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6613740`, exit 0 |
| `Build/Web.wasm.gz` SHA-256 | `b6f14795612300cb65147fc6d3e4800275486e55051b1462e42f520ebf9f5b79` (the served file matches) |
| `Build/Web.data.gz` SHA-256 | `a3a29c2be9d478770d53ef5ae9f84d5c5104f187ea1514b3504dfae5459e5c85` |
| Served at | `http://127.0.0.1:4202/` from `.tmp/ai106-unity-20261207/unity` |
| `check-web` | Pixel 7 emulation PASS (20.4 s); desktop Chromium 1440x900 PASS (12.8 s) |

**Playwright: `unity/scripts/ai106-settings-playtest.mjs 4202 1440 900`, Chromium with `GFX=gpu`, mouse, fresh profile. PASS 14/14, no page errors.** Screenshots are in `.tmp/ai106-unity-20261207/unity/Logs/ai106/`.

1. **Invalid value, message, reset** (steps 3a-3e):
   - Gold `-` down to 0, then one more press, logs `action=step field=gold value=0 message=Starting gold must be 0 to 100000.` (`03-invalid-message`).
   - TOWN HALL TIERS toasts "Town Hall tiers arrive in a later update." (`04-later-toast`).
   - RESET logs `cap=500 start=45,55,20`.
   - CLOSE leaves the preference unchanged.
2. **Pop cap 50 and gold 200** (steps 1a-1e):
   - Taps set cap 50 and gold 200. The long press sets wood to 455 and stone to 120, enough for five Farms.
   - SAVE logs `cap=50 start=200,455,120`, and the menu shows "MATCH SETTINGS · CUSTOM" (`07-menu-custom`).
   - PLAY gives the first HUD line `AI106_HUD tick=0 pop=5/10 cap=50 bank=200,455,120` (`08-hud-start`). The save holds the settings block with cap 50.
   - Five Farms built through the card give housing 60, and the HUD reads `pop=5/50 cap=50` (`09-hud-five-farms`, top bar "POP 5/50").
3. **Save, change the preference, resume** (steps 2a-2c):
   - After a reload, the settings screen is opened and RESET then SAVE stores `cap=500 start=45,55,20`.
   - RESUME then logs `AI106_HUD tick=1140 pop=5/50 cap=50`.
   - The save at tick 1200 still carries cap 50 and start 200/455/120.

**Other runs on the same candidate:**
- **412x915, `--quick`** (flow 1 above, mouse): PASS 6/6, with screenshots of the settings screen at 412x915.
- **AI-092 menu playtest (`ai092-menu-playtest.mjs 4202 420 740`):** PASS 7/7. The PLAY and RESUME targets did not move, and a double tap on RESUME still resumes once.

## 5. Checkpoint

### Checkpoint 2026-12-10 / Game Coder

- **Assignment:** AI-106.
- **Status:** Done, pending review and the playtester replay. The Runtime writer lock goes back to the coordinator.
- **Commits:** three staging commits on `37e6934`, cherry-picked to `ai-004-first-unity-match` and not pushed:
  - `d735a28`, the feature;
  - `6e3b4ef`, the row-highlight fix;
  - this report.
- **Results:**
  - Fixtures exit 0 with 375 keys (363 + 12), all `=1`. The pinned lines are byte-identical to the 363-key parent, apart from the new `AI092_SETUP` lines and the `AI137_NAV_BUDGET` wall-clock timings.
  - The candidate is on port 4202 with `Web.wasm.gz` `b6f14795…9f5b79`. `check-web` passed on mobile and desktop.
  - Playwright 14/14 at 1440x900, 6/6 at 412x915, and the AI-092 menu playtest 7/7.
- **Open:**
  - The played checks used the mouse. The 412x915 layout is checked in a fixture (with 48/34 insets) and played with the mouse, but not yet with touch on a device or in emulation. The stepper's hold uses `Input.GetMouseButton`/`touchCount` as a backstop when the release event is missed.
  - The ai110 touch driver in `.tmp` imports its own copy of `menu-geometry.mjs`. The menu targets it uses (cards, difficulty, PLAY, RESUME) did not move.
  - AI-143 will widen `Validate` and `Resolve` for skirmish maps. The MORE MAPS row then becomes live.
- **Exact next action:** game-playtester replays the settings screen at `http://127.0.0.1:4202/`, at 412x915 by touch and at 1440x900 by mouse. The replay sets cap 50 and gold 200, starts a match and checks the HUD, then saves, changes the settings, resumes and checks the old settings are kept, then enters an invalid value and uses RESET.

### Checkpoint 2026-12-10 (usage stop) / Game Coder

- **Status: In Progress.** The work is complete and verified on the staging branch `ai106-staging`. Landing is not done, and nothing is cherry-picked or pushed.
- **Staging commits on `beb89bc`:**
  - `6d57253`, the feature;
  - `b9c25a3`, the row-highlight fix;
  - `7d8ecc1`, this report;
  - the AI-143 follow-up fix;
  - this checkpoint.
- **AI-143 follow-up (coordinator note):**
  - Since AI-143, `Validate` accepts `ashford-original`, so the MORE MAPS row now toasts its own text, "More maps arrive in a later update.".
  - The settings preference is pinned to First Land in `LoadSettings` and `StoreSettings`.
  - PLAY AGAIN on an ended skirmish replays Ashford Crossing Classic with the skirmish bank. A fixture asserts this inside `settings_play_again_keeps`.
  - **The map selector is deferred to AI-144**, under the coordinator's "if it grows the card a lot" clause:
    - an extra row overflows the 360x640 menu fit;
    - a skirmish started from the menu cannot be drawn until AI-144 replaces the 36x26 presentation constants;
    - whether the start values follow `SkirmishDefaults()` on a map change needs a decision.
  - **The hookup for AI-144:** add a map row to `FirstMatchSettingsScreen.Compute` and `MatchSettingsForm`, decide startability with `FirstMatchSettings.Validate`, show the name with `MapName`, and remove `FirstLandOnly` in `FirstMatchSetup`.
- **Last verifier result (landing tree `beb89bc` + AI-106 + the AI-143 follow-up, `unity/Logs/ai106-run6.log`):** exit 0, **385 keys** (373 + 12), all `=1`.
  - Parent `beb89bc` (`.tmp/ai106-parent-20261210/unity/Logs/ai106-parent5.log`): 373 keys.
  - The pinned lines are byte-identical. The only differences are 9 new `AI092_SETUP` play lines from the new fixtures and the `AI137_NAV_BUDGET` wall-clock timings. `AI117B_*` is included in the comparison.
- **Candidate:**
  - The last fully played candidate is on port 4202. It was built from the pre-AI-143 tree, at `6e3b4ef` on `37e6934`, with `Web.wasm.gz` `b6f14795…9f5b79`.
  - On it: `check-web` mobile and desktop PASS, Playwright 14/14 at 1440x900, 6/6 at 412x915, and the AI-092 menu playtest 7/7.
  - A rebuild on the landing tree (`unity/Logs/ai106-web4.log`) was started at the usage stop. Its result and hash are not yet recorded, so 4202 may now serve that build.
- **Open:**
  1. Record the web4 build result and hashes, then re-run `check-web` (both profiles), `ai106-settings-playtest.mjs 4202 1440 900`, `--quick` at 412x915 and `ai092-menu-playtest.mjs 4202 420 740` on it.
  2. Rebase onto the newest HEAD, re-run the fixtures, and cherry-pick the staging commits onto `ai-004-first-unity-match` without pushing.
  3. A touch replay at 412x915.
- **Exact next action:** in `.tmp/ai106-unity-20261207/unity`, check `Logs/ai106-web4.log` for `AI018_WEBGL_BUILD_SUCCEEDED` and record the hash of `Builds/Web/Build/Web.wasm.gz`. Then run the browser checks listed in Open item 1 against `http://127.0.0.1:4202/`, rebase `ai106-staging` onto HEAD, re-run `RunOpeningEconomy` (expect 373 + 12 keys, or the newer parent count + 12) and cherry-pick.

### Checkpoint 2026-12-11 (landing) / Game Coder

- **Status:** Done, landed on `ai-004-first-unity-match` and not pushed. The Runtime writer lock goes back to the coordinator.
- **Rebase:** onto `5269c88`. Between `beb89bc` and `5269c88` only ScaleLab changed, and `unity/Assets` is identical, so the `beb89bc` parent (`ai106-parent5.log`, 373 keys) is still the parent.
- **Fixtures** (`unity/Logs/ai106-run7.log`):
  - Exit 0, **385 keys (373 + 12), all `=1`**.
  - The pinned lines are byte-identical to the parent, apart from 9 new `AI092_SETUP` play lines and the `AI137_NAV_BUDGET` ms values.
- **Candidate (frozen):**
  - Build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6611905`, exit 0 (`ai106-web5.log`).
  - `Web.wasm.gz`: `2a98d9d56b45ecbad586b2063aca9bc2fed4e3934b2975fa2653449715a9970f`. The served file matches.
  - `Web.data.gz`: `4b060291819d07c47e403779009a4fe63b9cb68f387993d79cd25193e83f5a00`.
  - Served at `http://127.0.0.1:4202/`.
- **Browser checks on that candidate:**
  - `check-web`: Pixel 7 PASS (16.4 s) and desktop 1440x900 PASS (10.7 s).
  - `ai106-settings-playtest.mjs 4202 1440 900` (GPU, mouse): PASS 14/14.
  - `--quick` at 412x915: PASS 6/6.
  - `ai092-menu-playtest.mjs 4202 420 740`: PASS 7/7.
- **Open:**
  - A touch replay at 412x915 is still to be done.
  - The map selector is handed to AI-144 (see the 2026-12-10 checkpoint).
- **Exact next action:** game-playtester replays the settings screen at `http://127.0.0.1:4202/`, at 412x915 by touch and at 1440x900 by mouse. The replay sets cap 50 and gold 200 and checks the HUD, then saves, changes the settings, resumes and checks the old settings are kept, then enters an invalid value and uses RESET.
