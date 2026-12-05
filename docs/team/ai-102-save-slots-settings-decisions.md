# AI-102 and AI-105 Architect decisions: save slots, exit policy and match settings

Owner: Game Architect (Opus). Branch `ai-004-first-unity-match`, HEAD `a1c55e4`. Date 2026-12-05. These decisions gate Leverance 1 in the [master prompt](unity-parity-prompt.md) (sections 2, 5 and 7). They also close the "no decision exists" links 6, 8 and 9 in the [parity matrix](parity-matrix.md#shortest-missing-path-for-leverance-1).

## Recommendation

1. **One solo slot with a backup generation. No practice slot.** Unity keeps today's key names: `first-match.json` plus `.previous` on native, and `AshAndIron.FirstMatch.Save.Current` plus `.Previous` on Web. Practice is session-only and never writes, as in Phaser. The time of the last save stays outside `MatchState`, using the sidecar that AI-092 already staged.
2. **A finished match is a record until the player leaves the result screen.** A cold start with a finished save reopens the result screen, read-only. BACK TO MENU and PLAY AGAIN clear the slot, the same as Phaser's `leave()`. A finished save is never offered as RESUME.
3. **Exits.**
   - **Save & quit** keeps the slot. Unity adds it; Phaser has no such action.
   - **End match** deletes the slot. It asks for confirmation and says so in the dialog. It matches Phaser's "End this solo match?".
   - **Solo has no Surrender.**
   - **Backgrounding** saves and pauses while the app is away, and play continues on return, as in Phaser.
   - **A cold start never auto-resumes.** It shows the menu with a RESUME card.
4. **The Resume card** shows player race vs computer race, map, play time (`tick / 20`) and saved-at. A pure Simulation summary computes it from `MatchState`, and the menu reads saved-at from the store. Old saves load unchanged.
5. **Replacing a save.**
   - **NEW over a live save** asks for confirmation. A cancel writes nothing.
   - **REPLACE** preserves any damaged files, then clears both generations, then writes the new match. An old match can never come back through the backup.
   - **The menu's probe is read-only.** Repair only happens on RESUME.
6. **Settings (AI-105).** Add one optional, versioned `settings` block in `MatchState` after `seats`, following the AI-080 pattern.
   - **Supported now:** Classic, the `first-land` map, fixed starts, population cap and start gold, wood and stone.
   - **Shown but greyed out as "later":** Control Points, other maps, random starts, time limit, sites per side, finite stock and worker limits.
   - **Defaults keep the AI-009 start byte-identical:** cap 500, which never binds on first-land, and a start of 45/55/20 for the player and 75/55/20 for the computer.
7. **Order of work.**
   - AI-102a (store and summary) starts as soon as AI-092 merges, in parallel with AI-087.
   - AI-102b (Runtime lifecycle) waits for AI-087.
   - Then AI-104 (back key), then AI-106 (settings screen).
   - AI-105 (settings model) waits only for AI-093 step 2.

## Evidence read

Phaser reference (code and tests win over README):

- [`src/client/solo.ts`](../../src/client/solo.ts)
  - `:6-8` keys `ash-and-iron-solo` and `ash-and-iron-solo-active`. The slot is `{version: 1, owner, savedAt?, save}`.
  - `:54` `simulationPaused = manualPause || document.hidden || !appActive`.
  - `:59-65` `saved` and `savedMatch`: `savedAt`, `settings.map`, `tick` and race.
  - `:66-68` `restoreOnReload` applies only while the tab session flag is set.
  - `:72` a start or resume clears manual pause.
  - `:74-76` a practice start never reads or writes the slot.
  - `:139-143` `leave()` removes the slot unless practising.
  - `:158-163` `write()` stamps `savedAt: Date.now()` on every write.
- [`src/client/solo-runtime.ts`](../../src/client/solo-runtime.ts)
  - `:195-199` `save()` returns early in practice.
  - `:227` saves on start.
  - `:231-233` saves on pause.
  - `:257` saves every `TICK_HZ` ticks (1 s) and at the result.
- [`src/client/main.ts`](../../src/client/main.ts)
  - `:188` auto-resumes on a same-tab reload.
  - `:190-203` Resume label and summary: race · map · `clockText(tick/20)` · "Saved …". Saved-at is omitted when missing.
  - `:1686-1690` Practice and Finish practice. `leave()` keeps the solo save.
  - `:1691-1705` PLAY AGAIN = `leave()` then `start(..., previous.settings, ...)`.
  - `:1713-1716` NEW asks "Replace the saved solo match with a new one?".
  - `:1762-1765` exit asks "End this solo match?", with no confirmation when the match is finished.
  - `:1977-1990` Android back chain: top dialog, then open menus, then targeting, then the exit confirmation, then leave room. Otherwise the app minimises.
  - `:1997` Escape deselects.
- [`src/client/native-app.ts:17-28`](../../src/client/native-app.ts): `appStateChange` drives pause. Android back that nothing consumes calls `App.minimizeApp()`, never quit.
- [`src/shared/match-settings.ts`](../../src/shared/match-settings.ts)
  - `:11-17` bounds: sites 24, start 100,000, stock 1,000,000, workers 100, minutes 720, cap 10..2000 with default 500.
  - `:47-61` defaults: random starts on, gold and stone 5 workers, wood unlimited, `STARTING_RESOURCES`.
  - `:73-99` `parseMatchSettings`: `null` means unlimited, and an invalid value rejects silently.
- [`src/client/match-settings.ts`](../../src/client/match-settings.ts)
  - `:19` preference key.
  - `:21-23` `clockText`.
  - `:69` Reset fills the defaults.
  - `:92-114` Save settings.
  - `:117-124` load and remember.
- [`src/server/match.ts`](../../src/server/match.ts)
  - `:152` both sides get the same `starting` bank.
  - `:182` practice uses `ashford-original`, fixed starts and cap 30.
  - `:1154` `limit = min(housing, populationCap ?? 500)`.
  - `:1622` time-limit end.
- Tests:
  - [`tests/custom-match.spec.ts`](../../tests/custom-match.spec.ts)
    - `:32-39` settings survive a reload and start gold 123.
    - `:52-54` PLAY AGAIN keeps the settings.
    - `:56` Leave goes back to the lobby.
    - `:64-96` practice leaves the solo slot byte-identical (`:96`).
  - [`tests/resume.test.ts:83-106`](../../tests/resume.test.ts): a restored solo match equals the uninterrupted run for 1000 ticks.

Unity at HEAD:

- [`MatchSaveStore.cs`](../../unity/Assets/AshAndIron/Runtime/MatchSaveStore.cs)
  - `:12-13` Web keys.
  - `:25-40` native save: `.tmp`, then `File.Replace` to `.previous`.
  - `:42-92` `TryLoad`. It falls back to `.previous` and repairs the current file, which is a write.
  - `:94-116` `PreserveRecovery`. On native it copies to `.invalid-*`. On Web it archives and deletes the keys.
  - `:118-139` `IsValid` checks `revision == 1`.
- [`FirstMatchRuntime.cs`](../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs)
  - `:37` `first-match.json`.
  - `:68-86` today's launch auto-loads paused.
  - `:113-120` NEW saves over the slot immediately.
  - `:437-443` autosave every 20 ticks and at the outcome.
  - `:448-453` `Save()` swallows errors into the notice.
  - `:471` `OnApplicationPause` saves.
- [`FirstMatchSimulation.cs`](../../unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs)
  - `:14-23` AI-009 start.
  - `:515-521` `PopulationLimit = 10 + 10 per Farm`.
- AI-092 staging (`.tmp/ai092-unity-20261205`, uncommitted, no report yet):
  - `FirstMatchFlow.cs`
    - `:29` `HasSave = Valid && !Terminal`.
    - `:52` confirmation before replacing a save.
    - `:59-67` `Launch`.
    - `:78` BACK TO MENU only shows the menu.
    - `:82-88` Back.
    - `:183` the info line uses the menu **Choice**, not the save.
  - `FirstMatchSetup.cs`
    - `:30-36` `FileSaveProbe.Peek` calls `TryLoad`, which can write.
    - `:46` key `AshAndIron.Setup.MatchSetup`.
  - `MatchSaveStore.cs` diff: `SavedAtTicks` reads the file modification time on native and the Web key `AshAndIron.FirstMatch.Save.At`, written in the same `PlayerPrefs.Save()`.
- AI-087 brief [§ Menu](ai-087-contextual-command-card.md): the MENU sheet holds PAUSE/RESUME, SAVE and `NEW?` (second tap). At the outcome only NEW is drawn (`card_terminal_new_only`).
- [AI-093A](ai-093-race-seat-decisions.md) D2, D6 and section 3: the `seats` block, `MatchSetup`, `NewMatch(MatchSetup)`, `SetupOf` and `RaceOf`.
- [AI-080](ai-080-match-stats.md): the optional versioned block pattern under `revision = 1`, using `Ensure`.

**Not run:** no build, Unity batch run, Playwright or Phaser test. Every statement about Unity behaviour comes from reading the code. The Android behaviour of `File.Replace` and `OnApplicationPause`, and whether `OnApplicationPause` fires on Unity WebGL, are **Unverified**.

## AI-102 decisions: save slots and exit policy

### D-102-01. Slots and key names

The current names stay. Renaming them would orphan every existing save.

| Slot | Native (`Application.persistentDataPath`) | Web (PlayerPrefs) | Holds | Read by |
| --- | --- | --- | --- | --- |
| Solo, current | `first-match.json` | `AshAndIron.FirstMatch.Save.Current` | The `MatchState` JSON at `revision = 1`, with the optional blocks `stats` (AI-080), `seats` (AI-093) and `settings` (AI-105) | Peek, RESUME, cold start |
| Solo, backup (previous generation) | `first-match.json.previous` | `AshAndIron.FirstMatch.Save.Previous` | The last valid generation **of the same match**. It rotates on every save. Clear removes it. | `TryLoad` fallback only |
| Solo, saved-at | Last write time (UTC) of `first-match.json` | `AshAndIron.FirstMatch.Save.At` | UTC .NET ticks as a string. It is written in the same `PlayerPrefs.Save()` as Current. | Resume card |
| Write temp | `first-match.json.tmp` | none | A write in progress. It is never read, the next save overwrites it and Clear deletes it. | none |
| Quarantine | `first-match.json.invalid-<utc>`, `first-match.json.previous.invalid-<utc>` | `AshAndIron.FirstMatch.Save.Invalid.<guid>` | Damaged generations, kept for diagnosis. They are never loaded and Clear does **not** remove them. | none |
| Practice | **none** | **none** | Practice lives in memory for the session only, as Phaser does (`solo.ts:74-76`, `solo-runtime.ts:196`). A later card that needs persisted lessons must come back to the Architect first. Any such slot must not start with `AshAndIron.FirstMatch.`. | — |
| Setup preference | PlayerPrefs `AshAndIron.Setup.MatchSetup` | same | The last race, opponent and difficulty choice (AI-092) | Menu |
| Settings preference | PlayerPrefs `AshAndIron.Setup.MatchSettings` | same | The last **saved** settings form (AI-106). The Phaser equivalent is `match-settings.ts:19`. | Menu, settings screen |

The D20 density fixture and measurement runs never read or write the solo slot (`FirstMatchRuntime.cs:88`). AI-107 practice uses the same guard.

### D-102-02. A finished match's save

| Moment | Slot | Screen |
| --- | --- | --- |
| The outcome tick | Saved at the terminal tick (`FirstMatchRuntime.cs:442`) | The result screen (AI-092) |
| Reload or cold start while the slot is terminal | Kept | **The result screen opens directly, read-only.** The match never ticks again (fixture `terminal_no_resume`). This covers the AI-084 must-check "a reload restores the result" and matches Phaser's `restoreOnReload` into a finished room. |
| BACK TO MENU (button or Back) | **Cleared** (D-102-05) | Menu with PLAY |
| PLAY AGAIN | **Cleared**, then the new match is written | The new match uses `SetupOf(s)` and `SettingsOf(s)` of the finished state (`main.ts:1700-1704`) |

- The menu never offers a finished save as RESUME (AI-092 `HasSave = Valid && !Terminal` stays). If a terminal save ever reaches the menu, PLAY starts without confirmation, because nothing playable is lost (**deviation D-102-04**; Phaser asks on any slot, `main.ts:1715`).
- No archive is kept. The AI-080 stats exist only in the slot. A match history is a separate product card if the user wants one.

### D-102-03. Exit consequences

| Exit | Slot | Confirmation and text the player sees first | Phaser |
| --- | --- | --- | --- |
| **SAVE & QUIT** (MENU sheet) | Kept. `Save()` must succeed first, and the live flag is turned off (D-102-06). | No confirmation, because nothing is lost. The menu then shows a toast: "Match saved. Tap RESUME to continue." | Not in Phaser; added by **D-102-02a** as the prompt allows. Closing the tab is the implicit Phaser form. |
| **END MATCH** (MENU sheet) | **Cleared.** No result screen, no stats. | Confirmation dialog. Title "End this solo match?" Body "The saved match is deleted and cannot be resumed." Buttons END MATCH (danger) and KEEP PLAYING. | `main.ts:1763-1764` and `solo.ts:140` (Phaser's text does not mention the deletion; Unity states it). |
| **Surrender** | — | Not offered in solo. | Phaser solo has none. The online "Leave the battle and forfeit?" goes to AI-119. |
| **Back with nothing to cancel** (in a match) | — | Opens the MENU sheet. It never exits directly. | Phaser opens the exit confirmation (`main.ts:1986`). The sheet holds both exits. |
| **Backgrounding** (Android Home, tab hidden) | Saved if the match is live | None. The simulation does not tick while away. On return play continues unless the player had paused (Phaser parity, `solo.ts:54`). | `solo-runtime.ts:231-233` |
| **Cold restart or process kill** | At most 20 ticks (1 s) lost, as with Phaser's 1 s cadence | Menu with the RESUME card. A terminal slot reopens the result screen (D-102-02). **Never auto-resumes** (deviation D-102-01: Unity has no tab session, so `solo.ts:66-68` does not apply). | — |
| **RESUME** (menu) | `TryLoad`, which may repair | The match **runs** (`solo.ts:72`). A `PreviousRestored` or `PreviousReadOnly` result loads paused with its notice. | Parity |
| **Practice exit** (AI-107) | Untouched | "Leave practice? Your solo match is not affected." with LEAVE and STAY. | `main.ts:1690`, `solo.ts:140` |
| **Back on the menu root** (AI-104) | Untouched | None. Android minimises the app (`moveTaskToBack`). Web and desktop do nothing. `Application.Quit` is never called. | `native-app.ts:25-26` |

- **Read-only recovery state** (`saveRecoveryRequired`): SAVE and SAVE & QUIT are disabled with the reason "Saving is off until the damaged save is set aside. Start a new match to keep a copy." END MATCH stays available.
- **Save failure** (`Save()` throws): SAVE & QUIT stays in the match, paused, with the toast "Save failed. Your match is still open." `Save()` must return `bool`.
- **AI-087's MENU sheet** is replaced in AI-102b by PAUSE/RESUME, SAVE, SAVE & QUIT and END MATCH. The in-match `NEW?` is removed. A new match starts only from the menu, behind the replace confirmation. AI-087 ships its sheet as briefed. Its `card_terminal_new_only` is superseded once AI-092's result screen covers the outcome.

### D-102-04. Resume card metadata

| Field | Source | Old save (HEAD, no `seats` or `settings`) |
| --- | --- | --- |
| Player race and computer race | `seats.races[0]` and `[1]` through `FirstMatchRaces.RaceOf(s, t)` and `FactionName` (AI-093 step 2). Before step 2: "Valorian Crown" vs "Bloodfang Horde". | Inferred Human vs Orc (AI-093 D2) |
| Difficulty (optional, after AI-094) | `seats.difficulty` | `normal` |
| Map | `FirstMatchSettings.MapName(SettingsOf(s).map)` (AI-105). Before AI-105: the constant "First Land". | "First Land" |
| Play time | `tick / 20`, formatted `m:ss` (Phaser `clockText`, `match-settings.ts:21-23`) | from `tick` |
| Saved-at | **Not in `MatchState`.** Wall-clock time would break the save/restore equality fixtures and determinism. `MatchSaveStore.SavedAtTicks(path)` as AI-092 staged it: the file's modification time on native, the `.At` key on Web. Shown in local time as "Saved 5 Dec 14:32". **Omitted when 0** (`main.ts:198`). After a Web `PreviousRestored`, `.At` is set to `""` until the next save, so the card does not show the damaged copy's time. | Native: file time. Web: omitted until the next save. |
| Finished flag | `s.outcome.Length > 0` | from `outcome` |

- New pure file `Simulation/FirstMatchSaveSummary.cs`: `public struct SaveSummary { public string playerRace, computerRace, map, difficulty, outcome; public int tick; }` and `public static SaveSummary Of(MatchState s)`. It never throws, never mutates and calls `RaceOf` or `SettingsOf` only where they exist.
- **Defect to fix in AI-102a:** the AI-092 info line uses `Choice` (`FirstMatchFlow.cs:183`), so after AI-093 an Orc save would read "Human vs Orc". The card must use `SaveSummary.Of(save)`. Before AI-093 it is harmless, because Orc is locked.
- The probe returns the summary from a **read-only** peek (D-102-05).

### D-102-05. Overwrite, partial write and atomicity

**Probe is read-only.**
- Add `MatchSaveStore.TryPeek(path, out MatchState, out MatchSaveLoadResult)`. It classifies Current, Previous or Invalid and **writes nothing**: no quarantine, no copy and no key change.
- `FileSaveProbe.Peek` uses it. Today's `TryLoad` inside the probe (AI-092 `FirstMatchSetup.cs:33`) repairs on the menu. Repair stays in `TryLoad`, which only RESUME calls.

**NEW over a live save.**
1. PLAY or NEW MATCH, then the confirmation from AI-092: "Replace your saved match? Starting a new match deletes the saved one." with KEEP SAVE and REPLACE.
2. **KEEP SAVE, or Back, writes nothing.** The current and previous generations, `.At` and the directory listing are byte-identical to before the confirmation opened.
3. **REPLACE**, in this order:
   1. Build the new state in memory (no write).
   2. If the slot is corrupt, call `PreserveRecovery`. If that fails, abort with "Could not preserve invalid saves. They have not been replaced." and leave the slot unchanged.
   3. Call `MatchSaveStore.Clear(path)`. On native it deletes current, `.previous` and `.tmp`. On Web it deletes Current, Previous and At, then calls `PlayerPrefs.Save()`. Quarantine files stay.
   4. Call `Save(path, new)`, which writes the first generation with no previous.
   - A crash between iii and iv leaves an empty slot, and the next launch shows PLAY. The player had already chosen to discard the old match.
   - The old match can never come back through `.previous`. This is **deviation D-102-03**: Phaser keeps one generation, and Unity keeps two for the same match only.

**Clear** is the single delete path. END MATCH, BACK TO MENU from the result, PLAY AGAIN and REPLACE all use it.

**Partial writes.** This only restates the behaviour at HEAD. Nothing changes.
- On native, a crash while writing `.tmp` leaves current intact, and `.tmp` is never read.
- A crash between the two renames inside `File.Replace` (POSIX) leaves no current but a valid `.previous`. `TryLoad` then returns `PreviousRestored`.
- On Web, `PlayerPrefs.Save()` flushes the whole prefs file. An interrupted flush keeps the previous whole file, so Current, Previous and `.At` stay consistent with each other. At most the last save is lost.
- **Unverified:** no `fsync` is issued, and Android `File.Replace` under IL2CPP has no device evidence. Both go to AI-011.

### D-102-06. The live flag (prevents a cleared match from coming back)

- `Save()` writes only while a solo match is **live**. Live runs from Launch or RESUME until SAVE & QUIT, END MATCH, Clear, or entering Practice or the D20 fixture.
- While the menu is shown, `OnApplicationPause(true)` must not write, even with an old `state` in memory. Otherwise backgrounding after END MATCH would bring the deleted match back.
- The menu is never drawn over a live match. AI-092's BACK TO MATCH and `CanReturn` go away, and the MENU sheet replaces them.

### Deviation register additions (for the coordinator)

- **D-102-01:** a cold start never auto-resumes.
- **D-102-02a:** Unity adds SAVE & QUIT.
- **D-102-03:** two generations of the same match; Clear before replace.
- **D-102-04:** no RESUME and no confirmation for a finished slot.
- **D-102-05:** END MATCH states the deletion in its text.
- **D-105-01 to D-105-03:** see below.

## AI-105 decisions: match settings model

### D-105-04. The model

New Simulation file `Simulation/FirstMatchSettings.cs`. `MatchSettings` lives in the same namespace as `MatchSeats`. The resource order is gold, wood, stone, which is both Unity's `bank` order and Phaser's `resourceKinds` (`protocol.ts:37`). JsonUtility cannot store `null`, so **0 means unlimited or none** for `minutes`, `stock` and `workers`. Phaser's minimum for each is 1, so 0 is free to use. `sites` keeps 0 as a valid count.

```csharp
[Serializable]
public sealed class MatchSettings
{
    public int version;                      // FirstMatchSettings.Version = 1; 0 = missing (pre-AI-105 save)
    public string mode = "classic";          // "classic" | "control" (control: AI-121)
    public string map = "first-land";        // only "first-land" until AI-117; later Phaser MapId strings
    public bool randomStarts;                // false: first-land seats are fixed (D-093-01); AI-117
    public int populationCap = 500;          // 10..2000, ceiling on housing (match.ts:1154)
    public int[] starting = { 45, 55, 20 };  // player seat gold, wood, stone; 0..100000
    public int minutes;                      // 0 = no limit; 1..720 later (AI-121)
    public int[] sites = { 1, 1, 1 };        // per side; fixed by first-land (AI-117); 0..24, wood 0..tree limit
    public int[] stock = { 0, 0, 0 };        // 0 = unlimited; 1..1000000 later (AI-118)
    public int[] workers = { 0, 0, 0 };      // active workers per site; 0 = unlimited; 1..100 later (AI-118)
}
// MatchState, after seats:
public MatchSettings settings = new MatchSettings(); // AI-105: optional, versioned (FirstMatchSettings.Ensure)
```

```csharp
public static class FirstMatchSettings
{
    public const int Version = 1;
    public const string Classic = "classic", Control = "control", FirstLand = "first-land";
    public const int PopCapMin = 10, PopCapMax = 2000, PopCapDefault = 500, StartMax = 100000, MinutesMax = 720,
        SitesMax = 24, StockMax = 1000000, WorkersMax = 100, ComputerGoldHeadStart = 30;
    public static MatchSettings Defaults();                         // first-land defaults, version 1
    public static MatchSettings Ensure(MatchState s);               // pure, never throws (AI-080 pattern)
    public static string Validate(MatchSettings m, out string field); // "" = startable now; else the first message
    public static MatchSettings Resolve(MatchSettings m);           // null -> Defaults(); each invalid or unsupported field -> its default
    public static MatchSettings SettingsOf(MatchState s);           // deep copy after Ensure; for Play again and the Resume card
    public static int Cap(MatchState s);                            // read-only: populationCap, or PopCapDefault if missing/invalid
    public static bool Supported(string field);                     // false today for mode=control, map, randomStarts, minutes, sites, stock, workers
    public static string MapName(string map);                       // "first-land" -> "First Land"
}
// FirstMatchSimulation (after AI-093 step 2):
public static MatchState NewMatch(MatchSetup setup, MatchSettings settings); // never throws; settings = Resolve(settings)
// NewMatch(setup) == NewMatch(setup, null); NewMatch() == NewMatch(new MatchSetup(), null)
// PopulationLimit(s, team) = Math.Min(10 + 10 * readyFarms, FirstMatchSettings.Cap(s))
```

Rules:

- **Start bank.** Seat 0 gets `starting`. Seat 1 gets `starting + {ComputerGoldHeadStart, 0, 0}`. The defaults give 45/55/20 and 75/55/20, the AI-009 seat start (AI-093 D6). This is **deviation D-105-01**: Phaser gives both sides the same bank (`match.ts:152`). The +30 gold offsets the computer's one fewer soldier.
- **`Ensure`** runs in `NewMatch`, at the top of `Step` next to `FirstMatchStats.Ensure` and `FirstMatchRaces.Ensure`, and inside `SettingsOf`.
  - A missing block (version 0) becomes `Defaults()`. Every pre-AI-105 save played under exactly these rules, and cap 500 needs 49 Farms to bind.
  - In a damaged block (null or wrong-length array, null string), each damaged field is reset to its default and every well-formed field is kept.
  - Version 1 or later with well-formed fields is kept unchanged.
- **`MatchSaveStore` does not change**, and `IsValid` keeps `revision == 1`. An older build ignores the `settings` key. That is the same accepted forward-compatibility rule as AI-080 and AI-093.
- **The save keeps its own ruleset**, as the prompt requires ("Den konkrete gemning beholder sit regelsæt"). Changing the settings preference never touches a save. PLAY AGAIN uses `SettingsOf(finished)`, not the preference (`main.ts:1704`, `custom-match.spec.ts:52-54`).
- **The Runtime HUD's copy of the population limit** (`FirstMatchRuntime.cs:662`, `PopulationLimit(0)`) must call the Simulation's `PopulationLimit`. This happens in AI-106, which is the first point where a cap other than the default can be set.

### D-105-05. Supported now vs "later"

| Setting | Phaser default | first-land default | Unity now | Greyed label |
| --- | --- | --- | --- | --- |
| Game type | Classic | Classic | **Classic** | CONTROL POINTS · LATER (AI-121) |
| Map | `ashford-expanded` | `first-land` | **First Land** only | Other maps · LATER (AI-117) |
| Starts | Random | Fixed | **Fixed** | RANDOM · LATER (AI-117). **D-105-02:** first-land is fixed by D-093-01. |
| Population cap | 500 | 500 | **10..2000** | — |
| Start gold / wood / stone | 300 / 180 / 120 | 45 / 55 / 20 (D-093-03) | **0..100000 each** | — |
| Time limit | None | None | Off | NONE · LATER (AI-121, which also needs the score rule) |
| Sites per side | per map | 1 / 1 / 1 | Fixed | FIXED ON FIRST LAND (AI-117) |
| Stock per site | Unlimited | Unlimited | Unlimited | UNLIMITED · LATER (AI-118) |
| Active workers per site | 5 / unlimited / 5 | Unlimited (no cap in Unity today) | Unlimited | UNLIMITED · LATER (AI-118). **D-105-02:** turning on Phaser's cap of 5 would change first-land behaviour, so first-land stays unlimited by default. |

Greyed rows are drawn with their value and the "LATER" tag, and tapping one shows a toast with the same text. This follows the prompt's "tydeligt angivet udviklingsstatus" (a clearly stated development status).

### D-105-06. Composition with `seats` and `MatchSetup`

```
Menu choice     MatchSetup     (pref AshAndIron.Setup.MatchSetup)    --Resolve-->  MatchState.seats    (v1, AI-093)
Settings form   MatchSettings  (pref AshAndIron.Setup.MatchSettings) --Resolve-->  MatchState.settings (v1, AI-105)
Start           FirstMatchSetup.Start(setup, settings) -> FirstMatchSimulation.NewMatch(setup, settings)
Play again      NewMatch(SetupOf(s), SettingsOf(s))
Resume card     SaveSummary.Of(s) = RaceOf(s,0), RaceOf(s,1), MapName(SettingsOf(s).map), s.tick, s.outcome  (+ store saved-at)
```

- `MatchSetup` stays exactly as AI-093A section 3 fixed it. Settings travel as a separate argument and a separate preference, as Phaser keeps them (`solo.ts:70`, `match-settings.ts:19`).
- Member order in `MatchState`: `…, stats, seats, settings`.
- **Byte-identical default:**
  - `ToJson(NewMatch(new MatchSetup(), null)) == ToJson(NewMatch())`.
  - With the `"settings":{…}` member removed, it equals the golden JSON from the AI-093 step 2 parent.
  - `AI027_ORC_MILESTONES`, `AI083_PASSIVE`, `AI080_STATS` and every existing key stay unchanged.

### D-105-07. Validation messages and reset

`Validate` checks fields in this order and returns the first failure. Numbers are plain digits with no locale separators.

| Field | Condition | Message |
| --- | --- | --- |
| `mode` | unknown | "Choose Classic or Control Points." |
| `mode` | `control` | "Control Points arrives in a later update." |
| `map` | not `first-land` | "Only First Land is available for now." |
| `randomStarts` | true | "Random starts arrive with more maps." |
| `populationCap` | < 10 | "Population cap must be at least 10." |
| `populationCap` | > 2000 | "Population cap can be at most 2000." |
| `starting[i]` | < 0 or > 100000 | "Starting gold must be 0 to 100000." (wood, stone) |
| `minutes` | not 0 | "Time limit arrives in a later update." (AI-121 changes this to "Time limit must be 1 to 720 minutes, or None.") |
| `sites` | not {1,1,1} | "Site count is fixed on First Land." |
| `stock` | not 0 | "Finite stock arrives in a later update." |
| `workers` | not 0 | "Worker limits arrive in a later update." |
| any array | null or wrong length | "Settings were damaged and have been reset." |

- **Reset** fills the form with `Defaults()` and stores nothing until SAVE (`match-settings.ts:69`).
- **SAVE** validates, stores the preference and closes. **CLOSE** or Back discards the edits.
- A stored preference that fails `Validate` loads as `Resolve(pref)` and shows "Saved settings were invalid and have been reset." once.
- PLAY with an invalid setting shows the message as a toast and starts nothing.
- **D-105-03:** Unity shows messages where Phaser rejects silently (`match-settings.ts:110-111`).
- **Input is steppers, not text fields.** A − and + pair per number field: steps of 10 for the cap, 5 for start resources, and a long press for steps of 100. This avoids the IMGUI mobile and WebGL keyboard. Pressing past a bound shows that field's message.

## Cards and order of operations

```
AI-092 merge ──► AI-102a (store + summary) ─┐
AI-087 merge (incl. AI-093 step 0) ─────────┴─► AI-102b (Runtime lifecycle) ─► AI-104 (back/dialogs) ─► AI-106 (settings screen)
AI-093 step 2 ─► AI-105 (settings model, Simulation) ──────────────────────────────────────────────────┘
AI-102b ─► AI-103 journey (Playtester) ; AI-102b + AI-087 ─► AI-107 practice
```

Common rules:
- Every new key joins the `AI004_OPENING_FIXTURES_SUCCEEDED` line.
- All existing keys and the three milestone lines stay unchanged.
- One writer at a time for `FirstMatchRuntime.cs` and `FirstMatchFlow.cs`.
- Each mutation listed is applied once, must be caught, and is then reverted.

### AI-102a: save store and summary (Runtime store plus a small Simulation part)

- **Owner:** Game Coder (Sonnet, medium).
- **Waits for:** AI-092 merged, because it edits `MatchSaveStore.cs` and `FirstMatchSetup.cs`. It does **not** touch `FirstMatchRuntime.cs`, so it may run alongside AI-087.
- **Files:** `Runtime/MatchSaveStore.cs` (`TryPeek`, `Clear`, Web `.At` cleared on `PreviousRestored`), `Runtime/FirstMatchSetup.cs` (`FileSaveProbe.Peek` uses `TryPeek` and fills a `SaveSummary`), new `Simulation/FirstMatchSaveSummary.cs`, `Editor/FirstMatchFixtureVerifier.cs`.
- **Fixtures:**
  - `savelife_peek_readonly`: a corrupt current with a valid previous. Two peeks give `Previous`. The directory listing and the bytes of every file are identical, and no `.invalid-*` file appears.
  - `savelife_clear_removes_generations`: current, `.previous` and `.tmp` are gone, `.invalid-*` files are kept, `HasAny` is false and `TryLoad` gives `Invalid`.
  - `savelife_replace_sequence`: save A at tick 400, rotated once, then Clear and save B at tick 0. `TryLoad` gives B. Then write garbage to current: `TryLoad` gives `Invalid` and never A.
  - `savelife_partial_write_recovers`: (a) garbage `.tmp` with a valid current gives `Current`; (b) a missing current with a valid `.previous` gives `PreviousRestored`.
  - `savelife_resume_card_fields`: the default state at tick 1234 summarises to human, orc, first-land, 1:01 and no outcome; a terminal state reports its outcome.
  - `savelife_old_save_loads`: a golden HEAD JSON with no `seats` or `settings` peeks and loads as `Current`. Its summary reads Human vs Orc on First Land, and continuing it to tick 1000 equals the straight run.
- **Mutations:**
  - (a) `Peek` calls `TryLoad`. Caught by `peek_readonly`.
  - (b) `Clear` leaves `.previous`. Caught by `replace_sequence`.

### AI-102b: Runtime lifecycle and exits

- **Owner:** Game Coder (Opus, high).
- **Waits for:** AI-092 and AI-087 merged (`FirstMatchRuntime.cs` writer), AI-102a, and AI-093 step 4 if it is in flight (one Runtime writer).
- **Files:** `FirstMatchRuntime.cs`, `FirstMatchFlow.cs`, `FirstMatchSetupScreen.cs`, `FirstMatchResultScreen.cs`, and the AI-087 sheet code.
- **Scope:**
  - The live flag (D-102-06), and `Save()` returning `bool`.
  - The MENU sheet holds PAUSE/RESUME, SAVE, SAVE & QUIT and END MATCH, plus the END MATCH confirmation. `NEW?` is removed.
  - BACK TO MENU and PLAY AGAIN clear the slot.
  - A terminal slot at cold start opens the result screen.
  - RESUME runs the match, except after recovery.
  - The menu info line uses `SaveSummary` and saved-at.
  - BACK TO MATCH and `CanReturn` are removed.
  - The read-only recovery state and save failure follow D-102-03.
  - The double-tap lock (`FirstMatchFlow.LockSeconds`) also guards SAVE & QUIT and both END MATCH buttons.
- **Fixtures** (flow-level, with a temp-directory store; the Web paths have their own played check):
  - `savelife_new_confirm_cancel_keeps_slot`: KEEP SAVE, and Back, leave the bytes of current and previous, the saved-at value and the directory listing unchanged.
  - `savelife_new_confirm_replaces`: REPLACE gives one new match at tick 0 with no `.previous`.
  - `savelife_save_and_quit_roundtrip`: at tick 437, SAVE & QUIT then RESUME. The loaded JSON equals the in-memory JSON, and 600 more ticks equal the straight run.
  - `savelife_end_match_clears`: confirm, then `HasAny` is false and the menu shows PLAY. KEEP PLAYING writes nothing.
  - `savelife_end_then_background_no_resurrect`: END MATCH, then `OnApplicationPause(true)` with the old state still in memory. `HasAny` stays false.
  - `savelife_finished_reopens_result`: with a terminal slot, a cold start shows the result screen, the tick does not advance, and no RESUME is shown. BACK TO MENU clears the slot. PLAY then starts without a confirmation.
  - `savelife_exit_double_tap_one_transition`: two SAVE & QUIT taps inside the lock give one transition and one write.
  - `savelife_readonly_recovery_blocks_save_quit`: with `PreviousReadOnly`, SAVE & QUIT is disabled and shows its reason.
- **Mutations:**
  - (a) `Save()` ignores the live flag. Caught by `no_resurrect`.
  - (b) BACK TO MENU skips `Clear`. Caught by `finished_reopens_result`.
- **Played:** owned by AI-103. Web at 420x740 and 412x915, mouse and emulated touch.
  1. Play 60 s, then SAVE & QUIT, reload and RESUME.
  2. END MATCH, then reload shows PLAY.
  3. Win, reload: the result screen is shown. BACK TO MENU, then reload shows PLAY.
  4. Hide the tab for 10 s and return. The tick did not advance while hidden. **Unverified on WebGL:** whether `OnApplicationPause` fires. The card adds an `OnApplicationFocus(false)` save if the BACKGROUND marker is missing.

### AI-104: system back and the dialog stack (Runtime)

- **Owner:** Game Coder (Sonnet, medium).
- **Waits for:** AI-102b, which it touches the same files as.
- **Files:** a new pure `Runtime/FirstMatchBack.cs` (a router that takes a snapshot of the layer flags and returns one action), `FirstMatchRuntime.cs` and `FirstMatchFlow.cs`.
- **Chain.** One press closes exactly one layer, in this order:
  1. a confirmation dialog (cancel or keep)
  2. the settings screen (discard)
  3. the MENU sheet or production sheet
  4. the result screen (= BACK TO MENU, which clears)
  5. placement or armed targeting (cancel)
  6. the selection (deselect, the same as Escape, `main.ts:1997`)
  7. in a match with nothing to cancel: open the MENU sheet
  8. the menu root: Android `moveTaskToBack`, otherwise nothing
- **A single handler.** Today both the IMGUI `KeyDown` handler (`FirstMatchFlow.cs:128`) and `Input.GetKeyDown(Escape)` (`FirstMatchRuntime.cs:163`) react to one press. Android back arrives as Escape. AI-104 keeps only the `Update` read.
- **Fixtures:**
  - `dialog_stack_back_order`: a table of layer states mapped to the expected action.
  - `dialog_stack_no_world_order`: `orderSeq`, `rejectSeq` and the `MatchState` JSON are unchanged across every Back press.
  - `back_single_handler`: one press with a confirmation open and a unit selected closes the confirmation and keeps the selection.
  - `back_menu_root_minimizes`: the minimise hook is called once; there is no `Application.Quit`.
  - This replaces AI-101's `back_in_menu_exits_confirm`.
- **Mutation:** the IMGUI handler restored. Caught by `back_single_handler`.

### AI-105: match settings model (Simulation)

- **Owner:** Game Coder (Sonnet or Opus, medium).
- **Waits for:** AI-093 step 2 merged (`MatchState` in Simulation via step 0, plus `seats` and `NewMatch(MatchSetup)`). It does not wait for AI-092 or AI-087. It must not run at the same time as another `MatchState` field change.
- **Files:** new `Simulation/FirstMatchSettings.cs`, the `MatchState` field, the `FirstMatchSimulation.NewMatch` overload and `PopulationLimit`, `Runtime/FirstMatchSetup.cs` (`Start(setup, settings)` signature only, default `null`), and the verifier.
- **Fixtures** (AI-101 names kept):
  - `settings_default_state_identical`: the byte-identical default from D-105-06.
  - `settings_cap_enforced`: cap 20 with three Ready Farms gives limit 20, and TRAIN at 20 used is rejected. Cap 500 with one Farm gives 20.
  - `settings_start_bank`: start 100/0/7 gives seat 0 `{100,0,7}` and seat 1 `{130,0,7}`.
  - `settings_invalid_rejected_text`: every row of the D-105-07 table returns its exact field and message.
  - `settings_unsupported_forced_default`: `Resolve` resets `control`, a foreign map, `randomStarts`, `minutes = 5`, `stock` and `workers`.
  - `settings_reset_defaults`: `Defaults()` equals the first-land column.
  - `settings_save_restore`: a cap-20 / 100-gold match saved and restored at ticks 0, 400 and 1000 equals the straight run.
  - `settings_old_save_loads`: a HEAD save with no block normalises to `Defaults()` and continues byte-identical.
- **Mutations:**
  - (a) the cap is ignored in `PopulationLimit`. Caught by `cap_enforced`.
  - (b) seat 1 loses its +30 gold. Caught by `start_bank`.
  - (c) `Ensure` resets a valid custom cap. Caught by `save_restore`.

### AI-106: match settings screen (Runtime)

- **Owner:** Game Coder (Sonnet, medium).
- **Waits for:** AI-105, AI-104 (flow writer and back chain) and AI-092.
- **Files:** a new `Runtime/FirstMatchSettingsScreen.cs` (pure layout plus drawing), and hooks in `FirstMatchFlow.cs` and `FirstMatchRuntime.cs` (`TrainHuman` uses the Simulation `PopulationLimit`).
- **Screen:**
  - MATCH SETTINGS sits under the race cards on the menu and shows a "CUSTOM" tag when the settings differ from `Defaults()`.
  - The rows follow D-105-05. The number fields use steppers, and the greyed rows carry the LATER tag.
  - The buttons are RESET, SAVE and CLOSE. One error line shows for the active field, and every target is at least 48 dp.
- **Fixtures:**
  - `settings_screen_targets_48dp`.
  - `settings_screen_reset`: Reset fills the defaults and the preference is unchanged until SAVE.
  - `settings_screen_close_discards`.
  - `settings_screen_bound_message`: − at cap 10 shows "Population cap must be at least 10." and the value stays 10.
  - `settings_screen_greyed_later`: tapping CONTROL POINTS toasts its text and changes nothing.
  - `settings_screen_play_uses_values`: cap 20 and 100 gold give a top bar of 100 gold and POP n/20 after 2 Farms.
  - `settings_play_again_keeps`: after the outcome, PLAY AGAIN starts with bank[0] = 100 (`custom-match.spec.ts:52-54`).
  - `settings_screen_back_closes` (AI-104 chain, layer 2).
- **Played:** part of the AI-103 "ændrer kort/indstillinger" (change map and settings) run.

### Other cards affected

- **AI-092** (in flight): no change of scope. Its BACK TO MATCH, `CanReturn`, the probe's repair and the `Choice`-based info line are corrected in AI-102a and AI-102b. The coordinator should tell the AI-092 coder this, so it does not rework them now.
- **AI-087** (in flight): it ships its MENU sheet as briefed. AI-102b then replaces `NEW?` (D-102-03).
- **AI-103:** add the AI-102b played steps and the cancelled-overwrite byte check. It starts after AI-092 is accepted **and** AI-102b has merged.
- **AI-107:** practice is session-only. It reuses the live-flag guard. `practice_does_not_touch_solo_save` compares the bytes of current, previous and `.At` before and after (`custom-match.spec.ts:96`). For its start state, Phaser practice uses cap 30 and fixed starts (`match.ts:182`), and the lesson can pass these as `MatchSettings`.

## Open questions

1. **Product:** should a return from the background resume running (Phaser parity, decided) or stay paused on mobile? Revisit after the first AI-011 device session or user playtest. Changing it is one line in AI-102b.
2. **Product:** should Unity keep a match history or archive of finished results? Not decided. Today the result is lost at BACK TO MENU, as in Phaser.
3. **Engineering (low):** the `.invalid-*` quarantine has no cap. Proposed rule: keep the newest 5 per slot. Defer to AI-102a only if that card has spare room.
4. **Engineering:** two Web tabs share PlayerPrefs, and Unity has no owner check like `solo.ts:33-36`. This is out of scope for Leverance 1. Record it under AI-119.
5. **Unverified platform facts:** `OnApplicationPause` on WebGL, `File.Replace` atomicity and the file modification time after `File.Copy` on Android IL2CPP. Owners are AI-103 (Web) and AI-011 (device).

**Business:** save slots and settings are free core features. Never sell extra save slots, settings or practice access: that would gate progression or convenience in a competitive game. No game-marketing pass is needed. Content cost is low: IMGUI screens with no new art, apart from optional greyed-row icons.

## Prioritized IDs

| ID | Owner | Depends on | Acceptance |
| --- | --- | --- | --- |
| AI-102a | Game Coder (Sonnet, medium) | AI-092 merged | 6 `savelife_*` store keys, 2 mutations caught, all existing keys unchanged |
| AI-105 | Game Coder (Sonnet or Opus, medium) | AI-093 step 2 | 8 `settings_*` keys, 3 mutations, milestone lines and default JSON byte-identical |
| AI-102b | Game Coder (Opus, high) | AI-087 merged, AI-102a | 8 `savelife_*` lifecycle keys, 2 mutations, played steps handed to AI-103 |
| AI-103 | Game Playtester | AI-092 accepted, AI-102b | Journey at 420x740 and 412x915, offline, including cancelled overwrite, double tap, corrupt save, finished reload |
| AI-104 | Game Coder (Sonnet, medium) | AI-102b | 4 keys, 1 mutation, no world order on any Back |
| AI-106 | Game Coder (Sonnet, medium) | AI-105, AI-104 | 8 keys; HUD shows the chosen values; PLAY AGAIN keeps them |
| AI-107 | Game Coder | AI-102b, AI-087 | Solo slot bytes unchanged across a full lesson |

## Checkpoint

### AI-102 and AI-105 / Game Architect

- **Status:** Done (decisions). Implementation cards are written and not started.
- **Completed:**
  - AI-102 decisions:
    - D-102-01: slots and key names.
    - D-102-02: finished-match lifecycle.
    - D-102-03: exits.
    - D-102-04: Resume card fields.
    - D-102-05: overwrite and atomicity.
    - D-102-06: live flag.
  - AI-105 decisions:
    - D-105-04: model.
    - D-105-05: supported or later.
    - D-105-06: composition.
    - D-105-07: validation and reset.
  - Bounded cards: AI-102a, AI-102b, AI-104, AI-105 and AI-106, with fixtures, mutations and order.
- **Decisions and files changed:** this file only (`docs/team/ai-102-save-slots-settings-decisions.md`). No code, backlog or checkpoint edits. No commit.
  - Deviations for the register: D-102-01 to D-102-05 and D-105-01 to D-105-03.
- **Validation and results:**
  - Code reading only: Phaser `solo.ts`, `solo-runtime.ts`, `main.ts`, `native-app.ts`, `match-settings.ts` (client and shared), `match.ts`, and tests `custom-match.spec.ts`, `resume.test.ts`; Unity HEAD `MatchSaveStore.cs`, `FirstMatchRuntime.cs`, `FirstMatchSimulation.cs`; AI-092 staging.
  - No build, fixture run or playtest.
- **Remaining work or blockers:**
  - AI-102a waits for the AI-092 merge.
  - AI-102b waits for AI-087.
  - AI-105 waits for AI-093 step 2.
  - The WebGL and Android lifecycle facts are Unverified.
- **Recommended effort for the next assignment:**
  - AI-102a medium.
  - AI-102b high (Opus).
  - AI-104, AI-105 and AI-106 medium.
- **Exact next action:** the coordinator records D-102 and D-105 in the backlog and the deviation register. It tells the AI-092 coder not to rework BACK TO MATCH, the probe or the info line. When AI-092 merges, it dispatches a Game Coder (Sonnet, medium) on AI-102a, in a new staging worktree from the AI-092 merge commit, using the AI-102a card above as written.
