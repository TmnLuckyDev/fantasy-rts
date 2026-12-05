# AI-088 Phaser reference: match setup, race choice and combat animations

Owner: Ash & Iron Expert (Sonnet). Repo `ai-004-first-unity-match` at `9084149`. Read-only on gameplay files.

**Evidence basis.** Everything below is **from code reading** (`src/client/*`, `src/server/*`, `src/shared/*`, `index.html`, `unity/Assets/AshAndIron/*`). I did **not** run `npm run dev` or Playwright, so nothing here is "observed play". Where a timing is derived from code (for example the hit-flash length) it is labelled as such. Before any card below is accepted, run the scenario in section 6 once in a browser to confirm the derived numbers.

Card IDs: the coordinator reserved AI-090 (symmetric `CallDefenders`) and AI-091 (`missiles` list). AI-089 (combat animations, port 4190) already exists. New cards here start at **AI-092**.

## 1. Match setup flow in Phaser

There is no wizard. One lobby screen (`index.html:20-55`, "Game lobby") holds every pre-match choice. The player makes the choices in any order and presses a start button.

| Option | Where | Values | Default | Effect |
| --- | --- | --- | --- | --- |
| Race (faction card) | `.factions` buttons, built by `race-picker.ts:13-38`; click handler `main.ts:1307-1315` | 5 races: Valorian Crown (human), Bloodfang Horde (orc), Ironbound Clans (dwarf), Sylvan Covenant (elf), Hollow Legion (undead). Each card shows icon, name, one-line blurb (`race-picker.ts:5-11`) | human (`main.ts:121`, `race-picker.ts:20` aria-pressed) | Names, art, unit stats, training rules (`shared/race-rules.ts`) and which map side you sit on (below) |
| Computer race | `<select id="solo-race">` inside "Customize solo" (`index.html:28-35`) | "Default opponent" + the 5 races (`race-picker.ts:33`) | Default opponent | Default means the classic opposite: Orc if you are not Orc, Human if you are Orc (`solo-runtime.ts:44-47`) |
| Computer difficulty | `<select id="solo-difficulty">` (`index.html:29-31`) | easy, normal, hard | normal | `computer.ts:12-16` plans: easy cadence 2 s, 4 workers, first wave 105 s, wave 5; normal 1 s, 4, 75 s, 7; hard 1 s, 5, 58 s, 10 |
| Map and rules | "Match settings" dialog (`match-settings.ts`, `shared/match-settings.ts`), saved to `localStorage` key `ash-and-iron-match-settings` (`match-settings.ts:19,118-124`) | 6 maps (`match-settings.ts:8-15`): Ashford Classic, Ashford Expanded, Pinewatch Vale, Ironbreak Pass, Twinmere Basin, Shattered Isles; objective classic or control; random starts; minutes limit; population cap; per-resource site count, stock, workers, starting amounts | Ashford Expanded, classic, random starts on, no time limit, cap 500, start gold 300 / wood 180 / stone 120, `progression` on (`shared/match-settings.ts:47-61`, `economy.ts:9`, `match.ts:176-179`) | Map, resource layout, win conditions |
| Mode | Buttons `solo` ("Play now" / "Resume solo match"), `find-match`, `practice`, `create`, join form (`index.html:36-54`) | Computer (solo), public queue, practice lesson (7 lessons), private room with code | none selected; "Play now" is the primary button | Solo runs in a worker or inline (`solo.ts:84-122`); online uses WebSocket rooms (`rooms.ts`) |
| Hero | **No pre-match hero choice.** Heroes are bought in game at the HQ (`main.ts:1000-1011`, `economy.ts:97-98`: 460 gold + 80 wood, 480 ticks). With `progression` on a hero needs hall level 3 (`match.ts:1176`); AI-035 fixed the Unity skirmish at level 3 | | | |

**How a solo match starts.** `button('solo').onclick = playSolo` (`main.ts:1706-1713`) calls `solo.start(seat, resume, difficulty, matchSettings, chosenRace, opponentRace)`. The seat is `orc` only if the chosen race is Orc, else `human` (`main.ts:1710`). The runtime maps races to seats (`solo-runtime.ts:44-49`), builds `Match.start(settings, races)` (`match.ts:176-179`, random seed unless `randomStarts` is off), creates `ComputerOpponent(opposite(seat), ...)` with a strategy picked from the map seed (`computer.ts:19`, `solo-runtime.ts:50`), and sends the first `room` and view. A saved solo match shows "Resume solo match" plus a "New solo match" button with a confirm (`main.ts:190-204, 1714-1716`).

**Online start.** Host picks race, creates a room (`main.ts:1728`); the guest joins by code. Race can be changed in the room (`rooms.ts:206-208`, resets both ready flags). The match starts when both seats are ready (`rooms.ts:219-222`).

**Victory and Defeat.** `drawResult` (`main.ts:1241-1260`) opens a modal: title Victory, Defeat or Draw from `winner === faction`; one detail line by reason (headquarters, time, control, forfeit) naming the race by `factionNames`; the **match stats table** (`match-settings.ts:171-207`, built from `MatchReport`): gathered gold/wood/stone, soldiers and heroes trained, units trained, buildings completed, enemy buildings razed, enemy units killed, units lost, buildings lost, surviving army, reserves, military value, research, objective control, final score, one column per side headed by race name. Buttons: "Back to map" (review the battlefield; a "Match statistics" button reopens it), "Play again", "Back to lobby" (`index.html:296-306`). In solo, "Play again" restarts at once with the **same seat, races, difficulty and settings** (`main.ts:1691-1705`). Online, it is a vote with a map choice and a "swap starting sides" checkbox (`main.ts:1262-1275`).

## 2. Playing as Orc

**Yes.** Orc is a normal race choice and is the only choice that moves you to the east seat. Because the seat is a position and the race is an attribute (`shared/protocol.ts:7-15`), the same code serves every combination.

**Starting state (identical for any race, mirrored by seat)** (`match.ts:154-172`): one HQ, 3 blade, 2 ranged, 1 polearm, 3 workers; resources 300 / 180 / 120; base population 10, +10 per farm (`economy.ts:16-17`). Human seat is west and faces +x; Orc seat is east and faces -x.

**Orc names** (`shared/protocol.ts:50-57`) against Unity kinds:

| Role | Human | Orc | In Unity today |
| --- | --- | --- | --- |
| worker | Peasant | **Peon** | both |
| blade | Footman | **Grunt** | both |
| polearm | Pikeman | **Cleaver** | Pikeman only. No Cleaver (`FirstMatchTroops.cs:43` says so) |
| ranged | Archer | **Spearman** (a ranged unit) | Archer only |
| marksman | Crossbowman | Axe Thrower | none |
| heavy | Knight | Ogre | none |
| headquarters | Town Hall | **Great Hall** | both |
| barracks | Barracks | **War Barracks** | both |
| range | Archery Range | **Hunting Grounds** | Archery Range only |
| elite | Stables | Ogre Den | none |
| farm | Farm | **Boar Farm** | both |
| smithy / tower / port | Blacksmith / Guard Tower / Harbor | War Forge / Watch Tower / War Port | none |
| heroes | Aldren, Nera | Gorak Ironhand, Vesha Emberbow | none |

**Costs and times are the same for Human and Orc.** `race-rules.ts:15-16` gives Orc only an elite-building production line identical to Human, and no training overrides. Barracks 90 wood + 45 stone, 140 ticks; Range 100/40, 155; Farm 70/20, 100; Peon/Peasant 60 gold, 95 ticks; blade 75 gold, 95; polearm 105, 120; ranged 90, 120 (`economy.ts:21-31,85-99`).

**Orc stat differences from Human** (`units.ts:34-47`): blade 94 HP, range 23, speed 80 (Human 96, 24, 77); ranged range 123, speed 76 (127, 73); polearm 118 HP, armor 3, speed 74 (120, 4, 76); marksman armor 1, range 136, speed 67, cooldown 23; heavy speed 81, cooldown 20, radius 13. Hero health +12% and damage +2 for all races.

**Orc HUD.** The HUD is shared and race-agnostic; only names and icons change through `entityNames[chosenRace]` and `paintPortrait(..., race, kind)` (`main.ts:929-934,1001,1206`). Buttons by selection: Idle worker, Workers, Production, Gather, Build menu (farm, barracks, range, tower, smithy, wall, port, settlement, elite), Hero skill, Retreat, Attack move, Stop, Deselect, Formation, Groups, Hall upgrade. The HQ trains Peon, Scout, the two heroes; War Barracks trains Grunt and Cleaver; Hunting Grounds trains Spearman and Axe Thrower; Ogre Den trains Ogre and Siege Engine (`economy.ts:101-107`, `race-rules.ts:16`).

**The computer as Human.** `ComputerOpponent` is race- and seat-agnostic: `constructor(faction, map, difficulty, strategy)` (`computer.ts:52`) and `think` reads `match.races[this.faction]` (`computer.ts:122`). For `human` and `orc` it builds barracks, smithy, farm, range, tower, elite and trains from `recruit` (`computer.ts:30-34,203-235`): barracks cycles blade, blade, polearm; range cycles ranged, ranged, marksman; elite trains heavy; one hero after 8 army units. It researches weapons and armor, sends waves, defends intruders within 7 tiles, and uses `trainedAt(kind, race)` so names and rules follow the race. So the Human computer **does train ranged units** (see AI-086 trigger 3).

## 3. Combat animations and feedback in Phaser

**Important finding:** Phaser has **no attack swing, no lunge, no attack frames and no floating damage numbers**. Unit art has two frames only (walk 0/1: `sprites.ts:323-336`, `battle.ts:1024-1027`). Everything the player reads comes from the items below. `grep this.add.text` in `src/client` finds nothing in `battle.ts`. Anything Unity adds beyond this list is an **improvement**, not parity.

All timings assume 20 ticks per second, 50 ms per tick (`TICKS_PER_SECOND`, `shared/match-settings.ts:7`). The solo runtime sends a snapshot every 2 ticks (100 ms) and effects are consumed with it (`solo-runtime.ts:84`, `match.ts:2119-2134`).

| Item | Phaser behaviour | File:line |
| --- | --- | --- |
| Strike tick and cooldown | `fight()` strikes when `nextStrike <= tick`, then `nextStrike = tick + cooldown`. Cooldown per kind: blade 12, polearm 15, ranged 17, marksman 24 (Orc 23), heavy 18 (Orc 20), tower 20. The strike also turns the unit to face the target (`facing = -1/1`) | `match.ts:1903-1920`, `units.ts` |
| Melee | Damage applies **on the strike tick**. A `hit` effect is emitted at that tick. No missile | `match.ts:1918,1979` |
| Ranged (ranged, marksman, pathfinder, siege, tower, warship) | A `shot` effect and a missile are created on the strike tick. Flight `max(2, ceil(distance / 24))` ticks (100 to 350 ms for 2 to 7 ticks; Archer at 127 px is 6 ticks, 300 ms). Damage and a `hit` effect land when the missile arrives, even if the shooter died | `match.ts:1911-1917,1468-1472` |
| Arrow visual | Client draws the shot as a line, not a sprite. Duration `max(100, ceil(d / 24) * 50)` ms, matching the flight ticks. Tip travels from shooter to target in a parabola with 17 px peak (`sin(t*pi)*17`), 15 px above feet; 9% tail. Dark 3 px line (#322d34, 0.78), light 1.5 px line (#fce0a2), 3 px bright head (#fff4d5). Crowded or non-high quality drops the dark line and head | `battle.ts:1222-1237` |
| Hit flash on the target | `hit` effect: 5 spark squares (1 when crowded), 3x3 px, alternating #ffdf96 and #eb8c43, spread to 15 px radius over **230 ms**, centred 14 px above the target feet, fading. Plus a single 3x3 pixel (#ffdc99) above the sprite while `hp < lastHp`; `lastHp` is replaced on each new entity object, so it lasts about one snapshot (derived: about 100 ms). No sprite tint, no flash on the sprite itself | `battle.ts:1238-1245,1125` |
| Damage numbers | **None.** The only damage read-outs are the HP bar and the attack-alert HUD | `battle.ts:1070-1083`, `attack-alerts.ts` |
| HP bar | Units: shown only when damaged (cap 65 bars, 30 when crowded), or when selected (full frame when selection <= 12). 22 px wide, 2 to 3 px high, in faction colour (human 0x71ceff, orc 0xff8671). Buildings and heroes always: width `radius * 1.8`, above the sprite at -46 (HQ -85, tower -65, wall -31) | `battle.ts:1069-1083`, `art.ts:6` |
| Death, unit | `fallen` effect at the unit position. At **high quality and not crowded** the dead unit's own sprite is re-created at depth y-1, **rotated** `min(1.4, age/130)` rad (falls to ~80 degrees in ~180 ms) and **faded** `1 - age/950` over **950 ms**, then destroyed. At lower quality or in a crowd: **nothing is drawn** (only the sound) | `battle.ts:273-284,1246-1253` |
| Death, building | `fallen` with a building kind: no sprite. At high quality, not crowded: 3 flame columns plus a dark ellipse 82x38 (#352721, alpha 0.62) fading over 950 ms | `battle.ts:1254-1257` |
| Corpse | **Only when an Undead player is in the match** (`usesCorpses`). Server keeps up to 240 corpses for **34 s (680 ticks)** and sends them in the snapshot. Client draws a bone-coloured 8x3 rect plus a purple ellipse (not when crowded). Human and Orc units leave **no corpse**, only the 950 ms ghost above | `match.ts:35-37,2015-2019,2118`, `battle.ts:999-1003` |
| Building damage states | No damaged art. Below 50% HP (and complete) a looping fire is drawn at the building's right-top: 5 flame rects cycling every 70 ms rising 16 px, colours #f1b44a and #ab5e33. Off at low quality or reduced-motion. Plus the HP bar. Construction: alpha 0.25 queued, `0.4 + 0.55*progress` building, scaffold poles and a progress bar | `battle.ts:1124,1207-1213,1030-1041` |
| Selection | Ellipse ring under the unit: 27x12, dark outline 3.5 px then #ffe89e 1.5 px. Buildings: width `radius*2.1`, height 22. Pooled. In a crowd of 30+ selected, a small 8x2 bar per 14 px cell replaces rings | `battle.ts:133-137,341-358,1047-1068` |
| Range ring | For up to 3 selected ranged kinds (one per kind): faint filled circle plus 1.5 px #c7dc9e circle at the attack range; siege adds an amber ring for structure range | `battle.ts:1129-1138` |
| Order markers | **410 ms** flattened ellipse that grows from size 8 to 21 while fading: dark outline then coloured line plus centre square. Colours: move #add995, attack #ff846f, advance #ffc070, gather #6cdac8, rally #b0b1ff, other #ffdc82 | `battle.ts:891,1148-1157` |
| Sound | `shot`, `hit`, `fallen` synth cues, played only when the effect is in view; rate-limited | `audio.ts:7-14`, `battle.ts:283` |
| Effect budget | In crowds (>= 220 visuals) per snapshot: 16 shots, 8 hits, 6 falls near the camera. Server trims at >= 440 entities: 18, 10, 12 | `battle.ts:21-22,268-284`, `match.ts:2089-2097` |
| Walk animation | Frame flips every 125 ms (200 ms medium or crowded, static at low quality) while `moving`; sprite flips by `facing` | `battle.ts:1005,1024-1028` |
| Smoothing | Rendered position lerps to the sim position with `min(1, delta/70)` | `battle.ts:994,1019` |

**Timing against the server strike tick.** The `hit` effect for melee is created on the strike tick, so the spark and sound appear with the snapshot that carries that tick (0 to 100 ms late). For ranged units the `shot` effect is created on the strike tick and the `hit` effect on the arrival tick, so the arrow and the damage line up by construction: the arrow lasts the same number of ticks as the missile. The client only quantises both to the 100 ms snapshot. The HP bar drops when the arrival snapshot arrives, i.e. with the arrow's end.

## 4. Unity status per item

Sources: `Runtime/FirstMatchRuntime.cs`, `AshAndIronPresentation.cs`, `FirstMatchHud.cs`, `Simulation/*.cs`.

| Item | Unity today | Class of difference |
| --- | --- | --- |
| Setup screen | None. `Start` loads a save or calls `NewMatch()` straight into play (`FirstMatchRuntime.cs:66-84`). NEW restarts with one fixed matchup (`:111-125`, `FirstMatchSimulation.NewMatch`). | Missing feature (requested) |
| Race choice | **Hard-coded.** Player is team 0 = Human, AI is team 1 = Orc. `NewMatch` spawns ids 1-6 Human, 7-11 Orc (`FirstMatchSimulation.cs:15-22`). `TryBuild` rejects `team != 0` with "Only the Human side can build here." (`:76,129`). Visibility is `humanVisibility` only; `CanSee` and `SlotFree` branch on `team == 0` (`:114,311,594,760-764`). Notices go only when `u.team == 0`. HUD Issue calls use team 0 (`FirstMatchRuntime.cs:212,230`). `DepositFor` positions are per team (`:879-883`). Orc AI is `ThinkOrcs` with ids 8, 9, 10 and 3 Grunts, a War Barracks at (26,9) (`:768-791`), and `HomeDefense` (`:796`); `CallDefenders` is Human-only (`:709,720`, AI-090 will generalise). Bank is `bank[team*3+r]` with start `{45,55,20,75,55,20}` (`FirstMatchRuntime.cs:22`). | Deliberate slice scope (AI-009), now a gap |
| Difficulty | None. Orc AI is one scripted plan (raid at tick 1600, two Grunts). | Gap |
| Map, mode, hero | One 36x26 fixed map, solo only, no heroes. | Deliberate slice scope |
| Starting state | Unity: Human 3 Peasant + 2 Footman, Orc 3 Peon + 1 Grunt, resources 45/55/20 and 75/55/20. Phaser: 3 blade, 2 ranged, 1 polearm, 3 workers, 300/180/120. | Deliberate (AI-009 fixed first match) |
| Orc buildings and troops | Orc has War Barracks, Boar Farm kind names and Grunts only. No Cleaver, Spearman, Hunting Grounds. Pikeman, Archer and Range exist for team 0 only (`FirstMatchTroops.cs:42-43`, AI-081). Runtime has no TRAIN PIKEMAN/ARCHER buttons yet (AI-085). | Gap |
| Result screen | `GUI.Box` with outcome text and a NEW button (`FirstMatchRuntime.cs:432,437`). Stats exist in `MatchState.stats` (AI-080) but are not shown. No race names, no Back-to-map, no Play again with the same setup. | Gap |
| Strike timing | `Strike` runs when `cooldown == 0` and sets `cooldown` to 12, 15 or 17 ticks (`FirstMatchSimulation.cs:701-710`, `FirstMatchCombat.CooldownTicks`). The `strike(id, tick)` callback goes only to telemetry (`FirstMatchRuntime.cs:326`). | Same cadence as Phaser; hook exists but unused by presentation |
| Attack pose | Only a reused walk frame: `blade-1` while `cooldown > 7 or movement > 4` (`AshAndIronPresentation.cs:178`). Every combat kind (Pikeman, Archer) falls back to the blade sprite, and there is no ranged, polearm or Range art in `Resources/AshAndIron/ReferenceArt`. | Placeholder |
| Hit flash, damage numbers | None. HP shown only in the selection panel (`FirstMatchRuntime.cs:487-489`). No in-world HP bars. | Gap vs Phaser (HP bars, sparks); damage numbers are not in Phaser |
| Death | `s.units.RemoveAll(hp <= 0)` at the end of the step (`FirstMatchSimulation.cs:345`) and `RenderUnits` destroys the view the same frame (`FirstMatchRuntime.cs:365`). No ghost, no fade. | Gap |
| Arrows | None. Archer damage lands on the strike tick (D-086-01, accepted deviation). The shot is meant to be presentation (AI-045/AI-089). | Accepted deviation; AI-091 closes it |
| Building damage states | Only a sprite alpha for construction (`AshAndIronPresentation.cs:108`). No fire, no HP bar. | Gap |
| Selection and markers | Cylinder ring under the unit (yellow when selected), one shared marker cylinder with 0.5 to 0.9 s pulses: move, attack, reject, select (`AshAndIronPresentation.cs:83-89,136-160`). | Close to Phaser; markers live 700 ms vs 410 ms, only one at a time |

## 5. Decisions needed from the Architect

1. **Seat versus team versus race.** Phaser separates seat (`human`/`orc`, position and wire id) from race. Unity uses team 0/1 for both and uses kind strings that double as race (Peasant, Peon, Footman, Grunt). Choose one of:
   - **(A)** Keep team 0 = the player's slot and team 1 = the AI slot, and add a race field per team. The player gets the west base whatever the race. Smallest change to `Issue`, HUD and `humanVisibility`. Differs from Phaser where Orc sits east.
   - **(B)** Mirror Phaser: team 0 = west seat, team 1 = east seat, add `playerTeam` and `races[2]` to the state. Orc player is team 1 and the Human computer is team 0. Largest change (every `team == 0` check).
   - Recommendation: **(A)** for the first cut (player always the near, west seat; the Orc-player camera and HUD stay identical). Record it as a deviation from Phaser's seat rule. The Architect owns the call because it fixes the save shape.
2. **Save format.** `MatchSaveStore.IsValid` requires `revision == 1`, `bank.Length == 6`, `used.Length == 2` (`MatchSaveStore.cs:120-121`). Add `races` (and `playerTeam` under option B) as an optional versioned block with the AI-080 `stats` pattern (`Ensure`, missing means Human vs Orc). Old saves must load unchanged.
3. **Kind identity.** Keep the display kind strings as ids (`Cleaver`, `Spearman`, `Hunting Grounds`, `Boar Farm`) or move to a race-neutral id plus a name table. The string approach is faster but spreads `kind == "Footman" || kind == "Grunt"` (many sites). A `FirstMatchRaces` table (name, stats, producer, costs) is the safer shape.
4. **Visibility and AI role (from AI-086).** `TeamSees(s, team, target)` must become the single visibility source. A player-controlled team needs persisted three-state fog for HUD and orders; an AI team uses live sight (`FirstMatchVisibility.Sees`). `ThinkOrcs` and `HomeDefense` must **not** run on a team the player controls (they are Orc-AI role scripts keyed to ids 8, 9, 10). A Human computer needs a generalised brain.
5. **AI-091 trigger.** A Human AI that trains Archers fires trigger 3 of the AI-086 decision. Either the Human computer in the first cut trains only melee, or AI-091 (`missiles`) ships before it. Architect picks.
6. **Starting material and population.** Whether a race-choice match keeps the AI-009 small start (45/55/20) or adopts Phaser's 300/180/120 and the six-unit army. That is a product and balance choice, not a rule fix; the victory sign-off (AI-084) covers only the AI-009 start.
7. **Difficulty.** Phaser difficulty tunes cadence, workers, first wave and wave size. Unity's Orc AI has no knobs. Decide which two or three parameters become setup options (see card AI-094).
8. **Re-run rule.** Any change to what units do without a player order invalidates the AI-084 sign-off (AI-086 section on re-runs). Cards AI-093 and AI-094 must bundle with AI-090, AI-085 and the next frozen candidate.

## 6. Repeatable scenario (Phaser reference)

Run once in a browser (`npm run dev`) to confirm the code readings. Build: record the commit; map Ashford Expanded; solo vs Computer.

1. Open the lobby. Expect: faction cards, Human selected, "Play now" primary. Expand "Customize solo": difficulty Normal, computer race "Default opponent".
2. Click Bloodfang Horde, Easy, press "Play now". Expect: banner "Bloodfang Horde vs Computer", HQ named Great Hall, 3 Peons, 3 Grunts, 2 Spearmen, 1 Cleaver, resources 300/180/120, population 6/10, computer is Valorian Crown.
3. Build a Hunting Grounds and a War Barracks; train a Spearman and a Grunt. Expect names and prices from section 2.
4. Attack-move a Grunt group into a Footman line. Expect: spark bursts and an HP bar drop on each strike, no swing, no numbers; a dead unit rotates and fades over about 1 s at high graphics quality.
5. Train Spearmen and shoot a Footman. Expect: a 17 px-arc arrow line, 100 to 350 ms, and the spark on arrival.
6. Destroy the Human Town Hall. Expect: Victory dialog, race names in the stats table headings, buttons Back to map / Play again / Back to lobby; Play again restarts as Orc with the same difficulty.

## 7. Proposed cards (IDs provisional, from AI-092)

### AI-092 Runtime: match setup screen (Game Coder, Mobile UI Expert for layout)

- **Scope:** `Runtime/` only (new `FirstMatchSetup.cs` plus a hook in `FirstMatchRuntime.NewMatch`). No Simulation change in this card.
- **Content, in Phaser order:** two race cards (Valorian Crown, Bloodfang Horde, with the Phaser blurbs, `race-picker.ts:5-6`), computer race (Default / Human / Orc), difficulty row shown but disabled until AI-094 ("Normal"), map line fixed to "First Land", mode fixed to Computer, a Play button, a Resume button when a save exists. Defaults: Human, Default opponent, Normal. Persist the last choice (`PlayerPrefs`) like Phaser `localStorage`.
- **Result screen:** title Victory/Defeat/Draw, detail line with the race names, a stats table from `MatchState.stats` (AI-080) with one column per race, buttons Back to map, Play again (same setup), Back to setup.
- **Until AI-093 lands** the Orc card is visible but the Play button routes to the Human-vs-Orc match and shows "Orc play unlocks soon" (so the screen can ship first). The card must not change a rule.
- **Fixtures:** (1) fresh install shows the setup screen with Human selected; (2) Play with defaults starts the same state JSON as today's `NewMatch` (golden compare); (3) pick Orc, kill and restart, the choice persists; (4) a saved match shows Resume and loads read-only if invalid; (5) at 420x740 and 360x640 no button is below 48 dp and no text below 14 px; (6) the result screen lists race names and the same numbers as `MatchState.stats`.
- **Expected result:** a player can pick a side and start without any other UI change; existing Playwright/Unity fixtures stay green.

### AI-093 Simulation: race data and a player-team seam (Game Coder Opus, after the Architect decision in section 5)

- **Scope:** `Simulation/` plus a minimal `MatchState` change (moves behind the AI-091 step 0 if that card is scheduled first). Add `FirstMatchRaces` (race, names, per-kind stats, producer, costs from `units.ts` and `economy.ts`: Orc Cleaver, Spearman, Hunting Grounds, War Barracks, Boar Farm), `races[2]` in `MatchState` (optional, versioned), `playerTeam` or option (A) per the decision, `TeamSees` as the single visibility source, and a generalised `NewMatch(playerRace, opponentRace)`.
- **Must hold:** `ThinkOrcs` and `HomeDefense` do not run for a player-controlled team; `TryBuild` and `Issue` take the acting team; outcome (Victory/Defeat) is relative to the player team; `PopulationLimit` counts both farm names.
- **Fixtures:** (1) default Human vs Orc state is byte-identical to today's `NewMatch`; (2) Orc player: Great Hall, 3 Peons, Grunts, same costs, War Barracks trains Grunt/Cleaver, Hunting Grounds trains Spearman, stat check Grunt 94 HP/range 23, Cleaver 118 HP/armor 3, Spearman range 123; (3) Orc player builds a War Barracks and a Boar Farm via `TryBuild` and is accepted, a wrong-team build is rejected; (4) save and restore of an Orc-player match equals the straight run, an old save loads as Human vs Orc; (5) with the player as Orc, the Human side's fog does not leak to the Orc HUD and the Human AI sees only what its units see (`TeamSees`).
- **Expected result:** every existing `// AI-0xx` key stays green, plus the new keys. Runs the AI-082 11-run plan once on the bundled candidate.

### AI-094 Simulation: a team-generic computer for either race (Game Coder Opus, depends on AI-093, AI-090, and AI-091 if the Human AI trains Archers)

- **Scope:** replace the id-keyed `ThinkOrcs` with a seat-generic brain that works for either race: workers gather by `DepositFor`, one production building, a small recruit cycle (blade, blade, polearm from the Phaser `recruit` table, `computer.ts:30-34`), guard, wave, home defense. Keep the Orc behaviour for Human vs Orc unchanged so the AI-084 evidence stands. Difficulty (Easy/Normal/Hard) maps to Phaser's three numbers: first wave tick (105/75/58 s), wave size (5/7/10) and worker target (4/4/5) (`computer.ts:12-16`).
- **Fixtures:** the existing `AI027_ORC_MILESTONES` and `AI083_PASSIVE` traces stay unchanged for Normal; Human AI vs Orc player reaches barracks, farm, three footmen and sends a wave at its difficulty tick (compute and pin); Easy sends later than Hard by the pinned amounts; never issues an order for the player team.
- **Expected result:** a playable Orc-vs-Human match with a computer that acts like the Phaser one at the same difficulty, within the bounded Unity scope.

### AI-089 (existing) combat animations: spec to adopt, plus one new card

AI-089 already covers swing, flash, death, corpse, building damage and arrow. Give it these corrections so it matches Phaser first:

- **Parity set (Phaser-exact):** spark burst 230 ms (section 3), arrow 17 px arc and `max(100, ceil(d/24)*50)` ms, fall rotation to 1.4 rad over about 180 ms and fade over 950 ms, building fire below 50% HP, HP bars as above, order marker 410 ms. Human and Orc leave **no corpse**; a corpse system is Undead-only and out of scope.
- **Improvements, not parity (label them so):** attack swing or lunge (Phaser has none), damage numbers (none in Phaser), any attack frame art. They are allowed, but they must not delay or change Simulation, and must be switchable off for the AI-024 budget.
- **Timing hook:** use `FirstMatchRuntime.cs:326` `strike(id, tick)`. Melee: spark on that tick. Ranged: start the arrow on that tick and play the spark on arrival (AI-086: until AI-091 lands the HP bar drops up to 350 ms before the arrow arrives; AI-089 must not change Simulation to hide that).
- **Death ghost:** `RenderUnits` currently destroys the view on removal (`:365`), so the card must keep a short-lived ghost keyed by id with the last position and facing.

New presentation card, **AI-095 Presentation: race-aware art lookup** (Game Coder + Art Director): `SpriteFor` maps by team and falls back to `blade` for every combat kind (`AshAndIronPresentation.cs:169-181`). Add a kind-to-art table so Pikeman, Archer, Cleaver, Spearman, Archery Range and Hunting Grounds get their own sprites (only placeholders if art is not ready), the Orc portrait in the selection panel follows, and `IsStructure` includes the Range. Fixture: every kind in `FirstMatchRaces` resolves a non-null sprite; a missing key logs once and uses a labelled placeholder, never `blade`.

## 8. Risks and notes for the coordinator

- AI-092 can ship alone and gives the user the visible setup screen quickly; AI-093 and AI-094 are the real work and need the Architect decision first.
- All Simulation behaviour changes without a player order invalidate the AI-084 victory sign-off; plan one bundled frozen candidate.
- The Phaser 5-race choice is out of scope for Unity. Offer two races now; the table in AI-093 leaves room for Dwarf, Elf and Undead.

## Checkpoint

- **Assignment:** AI-088. **Status:** Done (spec written; code reading only, no browser run).
- **Changed files:** `docs/team/ai-088-match-setup-race-animations.md` only. No code, backlog or checkpoint edits; nothing committed.
- **Completed:** setup flow, Orc rules, animation inventory with file:line, Unity differences, Architect decisions, four proposed cards (AI-092, AI-093, AI-094, AI-095) and AI-089 corrections.
- **Tests run:** none (read-only; derived timings are flagged).
- **Open issues:** Architect decision on seat versus team (section 5, items 1 to 5); the observed-play confirmation in section 6; whether the user wants Orc start material to be the AI-009 start or Phaser's.
- **Exact next action:** coordinator sends sections 5.1 to 5.5 to the Game Architect (Opus), adds AI-092 to the backlog now (it has no dependency), and passes the section 7 AI-089 corrections to the AI-089 owner.
