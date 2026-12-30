# AI-520b: what the campaign needs, and in which order (Game Architect)

**Recommendation.** Build missions as C# data in `Simulation/`, run by one small trigger evaluator inside the old simulation. Reuse the practice pattern (own map, own start, own goal line, own end screen). Do not port it to Quantum. First milestone: mission 1 from the menu to the result screen and on to "mission 2 unlocked".

**Engine today (verified in code).** An offline match in the Web build runs `FirstMatchSimulation` (the old simulation). Quantum is used only for online rooms or with `?backend=quantum` (`Runtime/FirstMatchRuntime.Quantum.cs:19,41`). So missions are written once, need no `.qtn` change and no world parity, and must always start on the old simulation, also when the URL asks for Quantum. **Decision for the coordinator:** this is an exception to "rules change in both engines", valid only for code that runs when a mission block is present.

Paths are under `unity/Assets/AshAndIron/`. Read from `int/batch6` (238a4cc8). Nothing was run.

## 1. What exists and can be used

| Need | Exists | Where |
|---|---|---|
| Hand-made start (map, units, bank) | `NewPractice()` | `Simulation/FirstMatchSimulation.cs:58` |
| A match that ignores "no headquarters = defeat" | practice returns before the outcome rule | `FirstMatchSimulation.cs:647` (`Step`) |
| No computer player | `FirstMatchTwoSeats.Enable`; `Step` also takes a `think` callback | same file |
| Map loading outside the menu list | practice special case | `FirstMatchTerrain.cs:92,133`; format `FirstMatchMapData.cs:86` |
| Five skirmish maps and the practice map | 36x22 to 176x80; a mission only names the id | `Maps/Resources/AshAndIronMaps/` |
| Scripted goals with marks on buttons and ground | `FirstMatchGoal.Practice`, `PracticeLine`, `PracticeMark` | `Runtime/FirstMatchGoal.cs:22`, `FirstMatchRuntime.Goal.cs:119-260` |
| Goal line slot and message priority | `Slot`, `MessageRect` | `FirstMatchGoal.cs:152`, `FirstMatchRuntime.Messages.cs:14` |
| Start, restart, leave, end card | practice runtime and flow | `FirstMatchRuntime.Practice.cs:24-60`, `FirstMatchFlow.Practice.cs:138` |
| Building tiers and hall levels | `BuildError`, `UpgradeHall`, `StartResearch` | `FirstMatchProgression.cs:282,222,250` |
| Training gate | `Train` | `FirstMatchTroops.cs:154` |
| Computer player with waves | `Think` (needs an enemy Hall) | `FirstMatchComputer.cs:70,98` |
| Hero XP (5 levels) and skill kits | `Xp`, `Thresholds`, `Apply` | `FirstMatchHeroes.cs:25,41`, `FirstMatchKits.cs:59` |
| Save with extra blocks that old saves ignore | `KitsNote` pattern | `Runtime/MatchSaveStore.cs:169` |
| Versioned local record | medals | `Runtime/FirstMatchMedals.cs:39,56` |

## 2. The smallest mission system

**Data.** `MissionDef`: id, revision, map id, the two races, computer on/off and difficulty, start bank, hall level, hero XP floor, placed units and buildings (team, kind, cell, tag, order), named areas (rectangles), allowed list (build roles, train roles, top research level, top hall level, number of skill slots), goals (text, optional yes/no) and triggers. C# tables, not JSON: no new parser, the compiler checks them, dotnet tests read them. Text stays in the same file as ids plus strings, so AI-520a's lines drop in.

**Trigger** = one condition, a list of actions, fires once; an optional "only after trigger N".

- Conditions (5): unit with tag (or any hero) is in area; building of a role stands (count); all units/buildings with a tag are dead; ticks passed since trigger N (or start); a tagged unit has been hit.
- Actions (8): spawn group (tag, cell, order "Advance to area"); say line; reveal area (write explored into the fog cells); show goal; complete goal; unlock (add to the allowed list) or grant resources; win; lose.

**State** (`MatchMission`): version, mission id, def revision, fired-at tick per trigger (-1 = not yet), tag list per unit id, goal states, allowed list, last dialogue line and its tick. Nothing else. No callbacks: the screen reads the state, so a loaded save shows the same goal and line.

**Where.** Flat files in `Simulation/` (`FirstMatchMission*.cs`, one `Mission01.cs` per mission). Flat matters: `OracleRunner.csproj` compiles `Simulation\*.cs` only, not subfolders. New map ids start with `c1-` and load like `practice` (not in `FirstMatchMaps.Selectable`, so they never reach the menu or the Quantum map tables).

**Determinism.** Integers only. Triggers are checked in list order at one place: in `Step`, after deaths and fog, in place of the headquarters outcome rule. Spawns use `nextId`, add to `used[]`, and pick cells with the existing spawn search. `MatchHash` adds the block only when version is not 0.

**Save and load mid-mission.** `[NonSerialized]` field on `MatchState`, written beside the JSON like kits, so ordinary saves stay byte for byte. A mission needs **its own save slot**: on the Web the save keys are constants and the path argument is ignored (`MatchSaveStore.cs:13-15`), so today a mission autosave would overwrite the skirmish match. If the saved def revision differs from the build's, restart the mission instead of resuming.

**Campaign progress.** One versioned record `AshAndIron.Campaign` (the medals pattern): stars per mission (0-3), and hero XP at the end of each won mission. Next mission = first without a star. Mission n starts from the XP stored after n-1, so replaying cannot lose or farm progress. Skills follow from hero level and the mission's slot count; no skill picker in v1. Proposed stars: won; optional goal; no hero died. Missions give no medals and no best time.

**The five mission forms:**

| Form | Start | Win | Lose |
|---|---|---|---|
| Hero party, no base | heroes and soldiers, computer off | reach area, or tag dead | all heroes dead |
| Hold for a time | a hall or keep, spawned waves | ticks passed | keep dead |
| Escort | a cart = one Peasant tagged "escort" | it reaches the area | it dies |
| Destroy a base | enemy hall (computer on if it should build) | hall tag dead | own hall or hero dead |
| Limited list | any of the above | any | any |

With the computer on, tagged guard units must be left out of its army (one filter at `FirstMatchComputer.cs:98`), or its waves pull the camps home.

**Limits AI-520a must write within** (each would be its own later card): two sides only (no allied AI, third faction or neutrals; an escort is controlled by the player); at most one Vanguard and one Pathfinder per side with XP (other named people are ordinary units named in dialogue); one race per side (mixed kinds are untested for art); no cutscenes, items, transport by script or branching story.

## 3. What must not change

- Online rules, `unity/Assets/QuantumSim`, `.qtn` files, the five selectable maps and their checksums, `MapTables.g.cs`.
- World parity (84 scripts) and the existing pin lines: every mission hook is behind `mission.version != 0`. New fixtures only add pin lines.
- Old saves: `Editor/OldSaves` must still load and round-trip. Ordinary save text is unchanged.
- Practice, medals, best times, the skirmish save slot, `src/`.

## 4. Screens on a 320 px wide phone (words only, not tried)

- **Lobby:** one CAMPAIGN button, 48 CSS px high, in the header row beside medals and HOW TO PLAY; the header title gives way. That row is already tight, so measure with `FirstMatchSetupScreen.Compute` at 640x1136, pixel ratio 2; if it does not fit, give it a full row above PLAY.
- **Mission page:** title, a 2 x 4 grid of numbered tiles with stars (locked ones dimmed), below it the chosen mission's name and two lines of summary, then START (or RESUME and RESTART) and BACK. Eight full-width rows would not fit in 568 px.
- **Goal line:** the existing slot under the top bar, beside the small map: one short goal plus a count ("Hold 3:10"). It stays on in missions. All goals, with the optional one marked, are listed in the MENU sheet.
- **Dialogue box:** the existing message place above the DESELECT row, full width, speaker name and at most three lines, tap to close, else closes after a few seconds; never covers order buttons. The match pauses only for the opening and closing lines. It ranks below the attack alert and the armed banner.
- **No base:** hide BASE, idle workers and resources that do not apply; the camera starts on the hero.
- **End card:** like the practice card: stars, NEXT MISSION or RETRY, MENU.

## 5. Making a new map

Today: skirmish maps are exported from the Phaser source by `unity/scripts/export-map.mjs`; `src/` may not change, so campaign maps are written by hand like `practice.map.txt` (AI-107a). Steps: draw the rows as letters; add `base` lines (two are required, even with no hall) and `deposit` lines; compute the FNV-1a checksum; register the id; run a fixture for the `.meta` and a picture. `QuantumSim/Tools/MapCheck` only checks the selectable maps and the Quantum tables. No per-map time has been measured; one fixture method takes about 90 s plus the Unity queue.

A tool lacks: stamping the checksum; a reachability check (hero start to every area, spawn cell and deposit, with the game's own path code); a check that placed units and buildings stand on open ground; a preview picture; a cheap loop. A dotnet tool beside `OracleRunner` does all of it without Unity.

## 6. Build order

IDs are proposed (AI-520 was the highest used); the coordinator confirms them.

| ID | Size | Finished piece | Proof | Needs |
|---|---|---|---|---|
| AI-521 | S | Map tool (stamp, checks, preview) and the `c1-` map loading; mission 1 map | tool output, preview picture | - |
| AI-522 | M | Mission data, state, evaluator, `NewMission`, the `Step` hook | dotnet run: all five forms reach win and lose; same hash twice | - (test on the practice map) |
| AI-523 | S | Own save slot, mission block in the save, progress record | save mid-mission, load, same hash at the end; old saves pass | 522 |
| AI-524 | M | CAMPAIGN button, mission page, start, end card, progress; no medals | screens at 640x1136; fixture for unlock | 522 |
| AI-525 | M | In match: goal line, dialogue box, MENU items (restart, leave), no-base HUD | screens at 640x1136, fixture | 522 |
| AI-526 | S | Mission 1 content, end-to-end fixture, Web build | **Milestone 1:** played from menu to "mission 2 unlocked", including leave and resume | 521-525 |
| AI-527 | M | Allowed lists in build, train, research, hall and keep-training; lock text "Not yet in this campaign" | fixture: refused and allowed | 526 |
| AI-528 | S | Hero XP carried over, skill slots by mission | fixture over two missions | 526 |
| AI-529 | S | Computer in a mission: held units, mission difficulty | dotnet run of a base mission | 526 |
| AI-530+ | S each | Missions 2-8, map and data, two or three at a time | scripted win per mission, then a human play | 527-529 |

If mission 1 as AI-520a writes it has building or training, AI-527 moves before AI-526.

**Parallel:** AI-521 with AI-522. Then AI-523, 524 and 525 together (at most two Unity users at once). Then 527, 528, 529. Then missions, each in its own `MissionNN.cs` and map.

**Collisions:** `FirstMatchRuntime.cs` (one writer: AI-524 adds the few hook lines; 523 and 525 work in a new `FirstMatchRuntime.Campaign.cs` and follow it); `FirstMatchFlow.cs` and `FirstMatchSetupScreen.cs` (524 only); `FirstMatchSimulation.cs` (522, later 529); `FirstMatchFixtureVerifier.cs` registration list (every card, merge by hand); the mission list file (one line per mission).

## 7. Risks, and the cheapest early check

1. **The screen code assumes the player has a headquarters** (camera, BASE, goal arrow, resource bar, idle button, hero notice). Check: in AI-522, start a no-hall state and AI-525 starts by taking pictures of it, before building anything new.
2. **The story asks for more than the engine has** (third side, more heroes, neutral creeps). Check: give AI-520a the limits in section 2 now.
3. **A mission is unwinnable or trivial.** Check: a scripted dotnet run per mission that wins it, before a human plays.
4. **Scenery or art on new maps looks wrong** (not verified for unknown ids; only the practice map proves the path). Check: the first `c1-` map picture in AI-521.
5. **The mission page or button does not fit 320 px.** Check: layout fixture first in AI-524.

### AI-520b / Game Architect
- Status: Done (design only; nothing run)
- Decisions: missions as C# data on the old simulation; no Quantum port; own save slot. Needs the coordinator's yes to the exception above.
- Exact next action: send AI-520a the limits in section 2, then start AI-521 and AI-522.
- Effort for the next assignment: high for AI-522, medium for AI-521.
