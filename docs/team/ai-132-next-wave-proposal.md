# AI-132 Next-wave proposal (RTS Gameplay Expert)

Date 2026-12-06. Owner: RTS Gameplay Expert (Opus). Planning deliverable only: no implementation, backlog or checkpoint file was changed. The coordinator adds the cards.

## 0. Build, references and evidence boundary

- **Unity build played:** port 4196, AI-127 staging `.tmp/ai127-unity-20261206` at `fc45cf1` (content equal to branch `c523904` + `c6bcb08`), `Web.wasm.gz` sha256 prefix `d8fda9f3a3fc5062`. I assume 4196 serves that worktree; the listening process was not traced to the folder. Desktop Chromium headless 1440x900, DPR 1, mouse. Menu → PLAY (Human vs Orc, Normal, first-land). Input: WORKERS card button, then a right click on the gold mine (the AI-127 contract). Then no further input. State read with `readWebMatch` every 10 s, and every 1.5 s from tick 1500. Two runs; the drivers are in my scratchpad, not committed.
- **Reference used:** Phaser source in `src/` (read-only), the AI-128 live passes (three sessions, n is small and says so), the AI-130 headless reproduction, the AI-097 Node probe. **Not played by me:** the live game (no login, no online), any touch run, any physical device. Warcraft III is used only as a genre reference for "a match escalates over time", and not for any number.

### Evidence table

| Scenario | Reference behavior | Unity behavior | Platform/build | Evidence | Impact | Severity | Measurable retest |
|---|---|---|---|---|---|---|---|
| Opening economy, 3 workers on gold | `GATHERING` gold 30 per 28 work ticks (`src/shared/economy.ts:10-13`). Live: about +10 gold/s per Peasant (AI-128 d30) | +5040 gold from tick 40 to tick 3742 = 1.37 gold/tick = **9.2 gold/s per Peasant** | 4196, mouse | Played (run 1, `bank[0]` samples) | **Parity** per worker. Deposits sit 3-4 cells from the Hall (AI-097) | None | AI-134 rows 1-3 |
| Wood income (coordinator input 2) | Wood 35 per 24 ticks. Live about 7 wood/s per Peasant on Expanded and Classic random starts. The AI-097 Node probe on Phaser's own fixed start: 3 workers, 1200 ticks, 2625 wood = **2.19/tick** | 2435 wood from tick 406 to 1790 = **1.76/tick** for 3 = 11.7 wood/s per Peasant | AI-127 report | Measured by AI-127; source compare | Per trip this is parity. The live 7/s comes from longer walks on bigger maps. Unity is **slower** than Phaser's own fixed-start probe | Low | AI-134 row 2 |
| Bank float (what the income buys) | Live Normal: 25k wood and 14k stone banked by 35 min, with 34 troops fielded and pop 70 (AI-128 d30) | **5085 gold banked at 187 s** with 2 starting Footmen, pop cap 10 and nothing new built. The computer ends with **1710/2275/1075 unspent** while fielding 3-4 Grunts | 4196 | Played (run 1) | The income is fine. **There is nothing to spend it on and no reason to**: the roster is three units, no tiers, no research, and the opponent never grows | **High** (feel) | AI-134 row 4: bank float at 180 s and 600 s, both sides |
| First raid and passive end | Phaser Normal plans the first wave at 75 s with 7 units, then waves of 7 every ≥ 28 s; the strategy is chosen by seed (`computer.ts:12-19, :55, :343-359`). Live: Hard 1:30 or never; Normal never (target-probe defect, D-130-02) | Raid departs at tick 1601 with **2 Grunts**. In a 2v2 with the idle starting Footmen both Footmen die. The survivor is 1 Grunt at **10 HP**. It alone takes the Hall from 1500 to 0 between tick 1980 and **3742 (187 s)**. The computer trains one replacement and keeps it at home | 4196 | Played (run 2, 1.5 s samples) | The whole match is decided by a 2v2 at 90 s. Then one 10-HP Grunt hits the Hall for 88 s while three Peasants keep mining 3000 gold beside it, and nothing tells the player (no alert, AI-109) | **High** | AI-134 row 5; playtester scenario S3 |
| Match length | Live: Victory 36:42 (Normal), Defeat 1:41 (Hard rush seed). Typical first wave 58-125 s, then escalation | Passive Defeat 187 s. AI-084 victory band 1601-2800 ticks (80-140 s) | Fixture + AI-084 | Pinned (`AI083_PASSIVE end_tick=3742`) | A Unity match ends before any second decision (tier, hero, counter, expansion) can matter | **High** | AI-134 row 6 |
| Attack an enemy building | `match.ts` accepts `attack` on any visible enemy entity. The live Victory razed buildings (stats row "enemy buildings razed") | PC right click resolves Attack, and the Simulation rejects it: "That target cannot be attacked." Only units and the Hall are valid | AI-127 report, section 2 | Source + AI-127 key | **Legacy regression.** The player cannot raze the War Barracks to stop the raids, which is the most natural counter-play | **High** | AI-127a acceptance |
| Counters | No damage multipliers. Counters come from armor and HP: Pikeman 19 dmg vs Knight 7 armor = 12, Footman 15 → 8, Archer 13 → 6 (`units.ts:37-42`, `match.ts:1951-1959`). The computer cycles blade, blade, polearm and ranged, ranged, marksman, plus one heavy at army ≥ 8 (`computer.ts:30-34, :203-235`) | Footman, Pikeman, Archer exist. There is **no heavy**, so Pikeman is only a costlier Footman. The computer trains **blades only** (D-093-02). Movement is one pace for all soldiers (`FirstMatchSimulation.cs:541`: 9 ticks per cell) | Source | Source-only | No counter decision exists in a Unity match | Medium | AI-141 acceptance |
| Archer strike tick (D-086-01) | Arrow flies 2-7 ticks; a target that dies first wastes it | Damage on the strike tick. Only the player trains Archers today | Register | Source-only | It is small while the computer has no ranged units. **The Phaser skirmish start gives each side 2 ranged units** (`match.ts:158-160`), so any skirmish start fires D-086-01 trigger 2 | Medium (latent) | AI-133 decision Q3 |
| Shift-queued orders, edge scrolling (coordinator input 3) | `input.ts:168-169`: Shift only appends to a selection. Phaser has no order queue and no edge scrolling. Double tap or double click selects the same kind (`battle.ts:649, :725-727`). Rally is `match.ts:380-385` | None of the four exists | Source | Source-only | Double click same kind and rally are **parity gaps**. Shift-queue and edge scroll are **proposed improvements** (PC genre QOL, Warcraft III-style), not parity | Low-Medium | AI-142 and changes to AI-110/AI-122 |

## 1. What a player misses most (the match loop)

| Phase | Reference | Unity today | Gap |
|---|---|---|---|
| Opening | 300/180/120, 3 Peasants + 3 blade, 2 ranged, 1 polearm, a big map, fog | 45/55/20, 3 Peasants + 2 Footmen, 36x26 map, fog | The small start is fine for a tutorial but cannot carry a full match |
| Economy | 3 resources, farms, more workers, stock and worker caps, Settlement | The same 3 resources at parity rates, Farm, TRAIN PEASANT | Parity per worker. Sinks are missing |
| Build-up | Barracks, Range, Stables, Blacksmith, Tower, Wall, Harbor, hall L1-3, research | Barracks, Range, Farm | Tiers and research are on the AI-130 chain. Stables, Wall and Harbor have no card |
| First fight | 75 s wave of 7, mixed units, alerts | A 2v2 at 90 s, no alert | Too small to read as a battle. No alert |
| Mid-game | Waves every 24-38 s, growing, a hero at L3, groups, formations | **None. The match ends at 80-190 s** | **The largest gap** |
| Ending | HQ razed after a push through a defended base, 16-row stats | HQ razed, result screen with stats (AI-092) | The ending exists but arrives too early |

## 2. New cards

Numbers are checked against `backlog.md` and the parity matrix: AI-133 upward are free. **AI-127a is reserved by the coordinator** for building attacks and is used here only by reference. Two old matrix placeholders reuse numbers that are now taken by other cards ("AI-127 Army Groups" and "AI-128 balance values test", `parity-matrix.md:347`). They get new numbers below (AI-139, AI-138).

Model rule: Opus for determinism, the save format or cross-system work; Sonnet otherwise.

### AI-133 Skirmish v1: decide what a full solo match is, and reorder the Simulation chain around it (decision)

- **Player-visible outcome:** none by itself. It defines the match that PLAY launches once L1 closes: a 10-20 minute Human vs Orc skirmish that escalates. First-land stays as the tutorial and fixture lane.
- **Reference evidence:** `match.ts:152-163` (both sides 300/180/120 plus 3 blade, 2 ranged, 1 polearm). `computer.ts:12-16, :55, :343-359` (waves, interval, strategy). `map.ts:16, :85` (Ashford Crossing Classic 88x40, fixed bases). AI-128: live first waves 43-125 s, Victory at 36:42.
- **Delivery:** L1 (the "complete match" in the user's goal) and L3.
- **Chain:** decision (Architect). Runs now, in parallel with both chains.
- **Dependencies:** none. It reads the AI-134 numbers if they arrive first. If not, it pins targets for AI-134 to verify.
- **Model:** Opus (gate-level decision; the next 6+ cards depend on it).
- **Questions it must answer:**
  1. **Ruleset:** a `settings.ruleset = skirmish` value or flag (AI-105 block, no new save version). It implies map = Ashford Crossing Classic, fixed starts, the Phaser start bank and army, and the computer growth from AI-135. First-land defaults stay byte-identical.
  2. **Chain order:** put AI-143, AI-135 and AI-117b before AI-130b..i (reason: tiers and research change nothing in a match that ends at 187 s). Recommended order is in section 3.
  3. **D-086-01:** the skirmish start gives the computer 2 Axe Throwers. Either pull AI-091 (`missiles`) before AI-143, or start the computer with 3 blades + 1 polearm + 2 more blades and record the deviation. I recommend pulling AI-091: its trigger 2 fires by design here.
  4. **D-093-03 and D-105-01:** both seats get the same bank in skirmish (Phaser parity). Drop the computer's +30 gold there.
  5. **Random starts:** off in v1 (fixed starts give Phaser `balanced`). On only after AI-130h, as D-130-02 already decided.
- **Acceptance (decision):** a written answer to Q1-Q5 with a deviation-register row for each accepted difference. Reject case: a proposal that changes any first-land fixture value is refused, unless the decision names the fixture and its new pinned value. Cancel case: if AI-134 shows that skirmish passive Defeat on Normal lands outside 240-600 s in the Phaser headless run, the decision is reopened before AI-135 starts.

### AI-134 Pacing and match-length probe, Phaser vs Unity (playtest-only)

- **Player-visible outcome:** none. It produces the numbers that tell the team whether the economy is "too fast" and how long a match should last.
- **Reference evidence:** `economy.ts:10-13`. The AI-097 Node probe. The AI-130 section 2.6 headless harness. AI-128 d30 (economy summary). Coordinator input 2 (1.76 wood/tick).
- **Delivery:** L1 (feel), feeds L3 balance.
- **Chain:** playtest-only. Phaser headless (`node` on `src/`, read-only) plus the Unity Web build. No Unity code change. Runs now.
- **Dependencies:** none.
- **Model:** Sonnet (Game Playtester).
- **Rows to measure (three repeats each, same worker split on both sides):**
  1. Gold, wood and stone per worker per second at the start site: Phaser fixed-start Classic vs Unity first-land.
  2. The same at a pinned walk distance (deposit 3 and 8 cells from the drop-off) to separate geometry from rules.
  3. Time to Barracks + 5 Footmen, with 3 and with 6 workers.
  4. **Bank float**: unspent bank of each side at 180 s and 600 s in a passive run, plus army count.
  5. First wave: departure tick, size, first hit on the player, for Easy, Normal, Hard. Phaser: fixed starts, strategy balanced, plus seed 15851 rush.
  6. Passive Defeat tick per difficulty.
- **Acceptance:** a table with all six rows for both runtimes, each with n and the build hash. The verdict rule is set before the runs: **income is "too fast" only if row 2 differs by more than 10% at the same distance.** Otherwise the gap is geometry or sinks, and the report says which. Reject case: a row with n < 3 is reported as "indicative" and cannot support a balance change. Recover case: if the Phaser harness cannot run without changing `src/`, record "unverified" and use AI-128 live numbers, labelled as such.

### AI-135 Computer economy, production and growing waves (Simulation)

- **Player-visible outcome:** in a skirmish, the Orc spends what it gathers. It trains Peons up to 4/4/5, builds Farms before it is pop-capped, keeps its Barracks busy (Hard: 2 queued), and sends waves that grow (5/7/10 when its reserve ≥ guard + 4), at least 38/28/24 s apart. Its home defense pulls idle reserves onto a visible intruder within 7 cells. Waves are never retasked.
- **Reference evidence:** `computer.ts:131-136` (workers), `:205` (production depth), `:246` (farms), `:330-338` (home defense), `:341-359` (wave rules), `:30-34` (blade, blade, polearm cycle). D-130-06 names this "computer-economy card" but no card exists.
- **Delivery:** L3 (races and AI), and it carries the L1 "complete match".
- **Chain:** Simulation-only, gated by the skirmish ruleset. The first-land computer stays byte-identical.
- **Dependencies:** AI-133, AI-094, AI-105, AI-143. AI-091 before any computer ranged unit (D-086-01).
- **Model:** Opus (tick order, determinism, the computer's save checkpoint).
- **Acceptance:**
  - `computer_skirmish_spends`: in a passive Normal skirmish, the computer bank never stays above 600 gold for more than 600 ticks once it has a Barracks. Compare 1710 gold unspent today.
  - `computer_skirmish_waves`: waves 1-3 depart at pinned ticks, sizes are non-decreasing, and the spacing is ≥ the interval.
  - `computer_pop_capped_builds_farm`: at free pop ≤ 1 (Hard ≤ 3) a Farm is placed within 2 think cycles.
  - **Reject case:** a blocked build site is refused and retried at the next think, with no charge (AI-009 rule).
  - **Recover case:** save mid-wave and restore; the trace equals the straight run (the `attacking` set and `nextAssault` are in the checkpoint).
  - First-land: `AI027_ORC_MILESTONES`, `AI083_PASSIVE` and all keys are unchanged.

### AI-136 Five seeded computer strategies (Simulation)

- **Player-visible outcome:** two skirmishes do not play the same. Rush hits early and goes for workers. Defensive and expansion come late and bigger. Counter adds polearms against a visible heavy.
- **Reference evidence:** `computer.ts:17-19` (`seed % 5`), `:55` (−15 / +20 s), `:131` (+2 workers for expansion), `:208-209, :224` (counter mix), `:351-357` (rush targets workers, targets after 120 s). AI-128 addendum 3: live first attack from about 90 s to never across 5 runs.
- **Delivery:** L3.
- **Chain:** Simulation-only.
- **Dependencies:** AI-135. AI-105 for a stored seed.
- **Model:** Opus (the seed and strategy in the save; determinism).
- **Acceptance:** `strategy_first_wave_ticks` pins the first-wave tick for 5 strategies × 3 difficulties against the AI-130 table (for example Normal rush 60 s, balanced 75 s, defensive 95 s, each +5 s under the D-130-06 offset if kept). Fixed starts give balanced. **Recover case:** the strategy survives save and restore, and an old save without it reads as balanced. **Reject case:** an out-of-range stored strategy is repaired to balanced by `Ensure`, with a notice.

### AI-137 Deterministic grid pathfinding library (Simulation library, new file)

- **Player-visible outcome:** units walk around rivers and buildings and through bridges on any map. This is the prerequisite for every Phaser map, for formations and for path separation (the old AI-021 finding: "no path separation").
- **Reference evidence:** `src/server/navigation.ts` (A* routing, separated formations). AI-021: Unity `Walk` steps diagonally and special-cases only the first-land ridge.
- **Delivery:** L3/L4 (maps).
- **Chain:** Simulation, **built in a new file** (`Simulation/FirstMatchNav.cs`) with its own editor verifier class. It does not touch `FirstMatchSimulation.cs`, so it can run **in parallel** with the Simulation chain. Integration into `Walk` is AI-117b.
- **Dependencies:** none for the library.
- **Model:** Opus (determinism: integer costs, a fixed neighbour order, tie-breaks by cell index, no float).
- **Acceptance:**
  - On a Classic-sized 88x40 grid, a route through the nearest bridge is pinned cell by cell.
  - 200 random pairs give an identical result on two runs and after a JSON round trip of the grid.
  - Budget: p95 under 0.5 ms per query in the editor on 88x40 (Web measured later in AI-031).
  - **Reject case:** an unreachable target returns "no route" and the caller can show "No path to that spot." without moving the unit.

### AI-138 Balance values guard (replaces the matrix placeholder "AI-128 balance values test")

- **Player-visible outcome:** none directly. Prices, HP, damage, gather values and hero numbers in Unity cannot drift from Phaser without a red fixture. The master prompt asks for this in section 4 ("En testsamling for balanceværdier").
- **Reference evidence:** `src/shared/units.ts`, `economy.ts`, `heroes.ts` (+26 HP and +4 damage per level), `race-rules.ts`.
- **Delivery:** L3.
- **Chain:** new files only. A Node export script writes `unity/Assets/AshAndIron/Data/phaser-values.json` from `src/` (read-only). A separate editor verifier compares it with `FirstMatchRaces`. Runs **in parallel**. It does not edit the locked Simulation files.
- **Dependencies:** none.
- **Model:** Sonnet.
- **Acceptance:** every Unity kind row maps to a Phaser key, or is listed as an accepted deviation with a register ID (for example AI-074 Scout sight). Mutation test: changing Footman damage 15 → 16 in a copy turns the guard red. **Reject case:** a Phaser key with no Unity row is reported as "not ported" and does not fail. **Recover case:** if the export cannot parse a file, the guard fails closed with the file name.

### AI-139 Army Groups and Replenish (replaces the matrix placeholder "AI-127 Army Groups")

- **Player-visible outcome:** create a named group from the selection, see "Strike 12/16", replenish it with a priced preview and a confirm, and select it from the troop bar.
- **Reference evidence:** `army-templates.ts`. `match.ts:979-1002` (replenish plan, "No additional recruits can be queued for this group."). `tests/army-groups.test.ts`. AI-128 d66-d69.
- **Delivery:** L3.
- **Chain:** Simulation (groups block), then Runtime (panel). Two parts.
- **Dependencies:** AI-126 (troop bar), AI-125 (production sheet), AI-135 (a match long enough for groups to matter).
- **Model:** Opus for the Simulation part (save block), Sonnet for the panel.
- **Acceptance:** membership is exclusive. Replenish charges once and reserves pop. **Reject case:** a stale preview is refused and recomputed. **Recover case:** groups survive save and restore.

### AI-140 Per-unit movement speed (Simulation)

- **Player-visible outcome:** Archers are a little slower than Footmen, Knights are fast, Scouts are fastest, and Orc and Human paces differ as in Phaser. Kiting and running down become possible.
- **Reference evidence:** `units.ts:25, :37-50` (blade 77, ranged 73, heavy 104 or 81, worker 86, scout 148). `match.ts:1892-1895`. Unity: `FirstMatchSimulation.cs:541` (9/8 ticks per cell, Scout special-cased). D-130-05b waits on this.
- **Delivery:** L3.
- **Chain:** Simulation-only.
- **Dependencies:** AI-137 is not required. Order it before AI-141.
- **Model:** Opus (an integer sub-cell accumulator changes every movement trace).
- **Acceptance:** under the skirmish ruleset, ticks to cross 10 open cells are pinned per kind, within 5% of Phaser px/s ÷ 32. First-land stays byte-identical (the speed table applies only under the skirmish ruleset, or with an explicit re-baseline that the Architect approves). **Reject case:** none in rules. The recover case is save mid-step and restore equal to the straight run. Unblocks AI-130f3.

### AI-141 Stables, Knight and the counter loop (Simulation + Presentation)

- **Player-visible outcome:** a heavy unit worth building, and Pikemen that are worth their 105 gold against it. The computer adds one heavy at army ≥ 8 and polearms against a visible heavy on Hard or counter.
- **Reference evidence:** `units.ts:42` (Knight 240 HP, 34 dmg, 7 armor, speed 104). `economy.ts` (Stables 135 wood / 100 stone, L3). `computer.ts:30-34, :208-224`. AI-128 d14.
- **Delivery:** L3.
- **Chain:** Simulation (kind rows, producer), then a Presentation art row.
- **Dependencies:** AI-140, AI-135; AI-130e if tiers are on.
- **Model:** Sonnet (it follows the AI-081 new-kind pattern), with an Opus review.
- **Acceptance:** fixtures pin a Knight vs Footman, a Knight vs Pikeman and a Knight vs Archer 1v1 (time to kill and the survivor). The Pikeman must beat the Knight in fewer strikes per cost than the Footman. **Reject case:** TRAIN KNIGHT without Stables shows "Requires Stables". **Recover case:** a Knight in the queue survives save and restore.

### AI-142 PC camera and selection QOL (Runtime)

- **Player-visible outcome:** on PC, a double click selects all visible units of that kind (Phaser parity). Edge scrolling pans the camera (proposed improvement, with an Options toggle). Ctrl+1..9 control groups are **not** included: Phaser has none, and Army Groups (AI-139) is the reference answer.
- **Reference evidence:** `battle.ts:649, :725-727` (same kind). `input.ts` has no edge scroll and no order queue (proposed improvement, genre QOL).
- **Delivery:** L2.
- **Chain:** Runtime lock.
- **Dependencies:** AI-110 (same gesture code).
- **Model:** Sonnet.
- **Acceptance:** a double click within 0.35 s and 14 px selects only the same kind on screen and never orders. Edge scroll starts within 12 px of the canvas edge and **never** while a box drag, a right drag or a placement is active (reject case). A pointer leaving the canvas stops the scroll (recover case). Shift-queued waypoints are a separate future proposal (Simulation order queue), not in this card.

### AI-143 Skirmish start (Simulation)

- **Player-visible outcome:** under the skirmish ruleset each side starts with 300/180/120, the Hall, 3 workers and 3 blades, 1 polearm and 2 ranged, placed as in Phaser on Ashford Crossing Classic.
- **Reference evidence:** `match.ts:152-163`, `economy.ts:8`.
- **Delivery:** L1/L3.
- **Chain:** Simulation-only.
- **Dependencies:** AI-133, AI-105, AI-117b (map), and AI-091 if the computer gets ranged units.
- **Model:** Sonnet. Opus if AI-091 is folded in.
- **Acceptance:** `skirmish_start_identical_sides` mirrors bank and roster for both seats. The first-land default is byte-identical. **Reject case:** a skirmish start with a map that has no second base is refused by `Validate` with a reason. **Recover case:** a skirmish save at tick 0 restores equal.

### Split of an existing card: AI-117a and AI-117b (maps)

AI-117 exists only as a name. I propose splitting it so that most of the work runs off-chain.

- **AI-117a Map data export and loader (new files, parallel).** A Node script exports Ashford Crossing Classic (then the other five) from `src/shared/map.ts:16, :85, :198-244` to JSON: tiles, bases, deposits, bridges and coasts. A pure C# `FirstMatchMaps` loader reads it, with its own verifier. Sonnet. Acceptance: the tile counts by type and the base cells equal the Phaser map. A malformed file fails closed with a reason (reject case). Unknown tile types are refused (recover by reporting, not guessing).
- **AI-117b Map in the match (Simulation chain).** `NewMatch(setup, settings)` builds the grid from the loaded map, `Walk` uses AI-137 off first-land, and D-130-02 / AI-130h (the raid target is the real HQ start site) is folded in. Opus. Acceptance: `computer_reaches_base_every_site` (from AI-130h) on Classic. First-land is byte-identical.

## 3. Ranked top 8 to run next

The heads of both chains continue as already planned. **AI-110** is next on the Runtime lock, and **AI-093 step 3** is in progress on the Simulation chain. The list below is what to dispatch **alongside** them, and what to insert into the chains.

| Rank | Card | Chain | Why now | Can start |
|---|---|---|---|---|
| 1 | **AI-133** Skirmish v1 decision | Decision | Every card below depends on what "a full match" is. Costs no lock | Now |
| 2 | **AI-134** Pacing and match-length probe | Playtest-only | Answers the coordinator's economy question with n ≥ 3 and gives AI-133 its targets | Now, in parallel with 1 |
| 3 | **AI-127a** Attack any visible enemy building | Simulation chain: insert **right after AI-093 s3, before AI-094** | A visible regression since AI-127: right click resolves Attack and the Simulation refuses. Small (Sonnet). It is the natural counter to the raid (raze the War Barracks) | After s3 |
| 4 | **AI-129** Art fixes (existing) | Presentation | Unblocked now that AI-127 has landed. HP bars over faces and unreadable fire hurt every fight | Now |
| 5 | **AI-137** Grid pathfinding library | Simulation library, new file, parallel | The longest pole for any real map. It has no lock conflict while it stays a library | Now |
| 6 | **AI-117a** Map data export and loader | New files, parallel | Second longest pole. Pure data | Now |
| 7 | **AI-138** Balance values guard | New files, parallel | It catches drift before the roster grows (Knight, heroes, Orc kinds) | Now |
| 8 | **AI-135** Computer economy and growing waves | Simulation chain, after AI-094 and AI-105, **before AI-130b** | The single biggest feel change: an opponent that spends and escalates | After AI-133, AI-105, AI-143 |

Next after the eight: AI-143 (skirmish start, just before AI-135 in the chain), AI-117b, AI-136, then AI-039 (heroes) and the AI-130 tier chain.

**Proposed Simulation chain from now:** AI-093 s3 → **AI-127a** → AI-094 → AI-105 → (AI-091 if AI-133 Q3 says so) → **AI-143** → **AI-117b** → **AI-135** → **AI-136** → AI-039 (Simulation part) → AI-130b, c, e, d, f1, f2, i → AI-140 → AI-141.

**Runtime chain:** unchanged at the head (AI-110 → AI-093 s4 window → AI-102a/b → AI-104 → AI-106). Then AI-109 (alerts, see below) before AI-125/126, then AI-142.

## 4. Changes to existing cards

| Card | Change | Reason |
|---|---|---|
| AI-130b..i | Move **behind** AI-143, AI-117b, AI-135 and AI-136 in the Simulation chain | Tiers and research only matter in a match that lasts several minutes. Today it lasts 187 s |
| AI-091 (missiles) | Un-defer, and schedule it before any computer ranged unit (AI-143 skirmish start or the AI-135 ranged mix) | The Phaser start gives the computer 2 ranged units, so D-086-01 trigger 2 fires by design |
| AI-117 | Split into AI-117a (data, parallel) and AI-117b (Simulation integration). Fold AI-130h into AI-117b | Most of the work then runs without the lock. AI-130h only matters together with a map |
| AI-060 (invented second map) | Retire into AI-117 | Parity means porting Phaser's six maps, not designing a new one |
| AI-061 (mixed-army counterplay) | Retire into AI-141 | The same goal, now with the reference mechanism (heavy vs polearm) |
| AI-052 (two viable openings) | Re-scope to the skirmish ruleset after AI-135, with measurement through AI-134 | On first-land, the 2v2 raid at 80 s leaves only one viable opening |
| AI-078 / AI-109 | Move the alert part of AI-078 into AI-109: "Base / Army / Workers / Building under attack" (`main.ts:514-515`), tap to focus, priority to the Hall. Rank AI-109 ahead of AI-125/AI-126 in the Runtime queue | In run 2, one 10-HP Grunt razes the Hall for 88 s with no signal. The alert is the cheapest fix for the worst moment in the match |
| AI-110 | Add touch double tap and PC double click for "same kind" if AI-142 is not dispatched | Phaser parity (`battle.ts:725`). It shares the gesture code |
| AI-122 (rally point) | Keep. Schedule it right after AI-125 and cite `match.ts:380-385` | Parity gap confirmed by the coordinator (input 3). It belongs with the production sheet |
| AI-124 (formations) | Write the scope now: Line, Compact, Spread per `server/formations.ts:12`, melee in front and ranged behind, through chokepoints. Depends on AI-137 | It needs the pathfinding library. Without it, formations cannot pass bridges |
| AI-039 (heroes) | Keep in the Simulation chain right after AI-136, before the AI-130 chain | With progression off the hall counts as L3, so heroes need no tiers. War Cry and Arrow Storm are the reference's signature decisions |
| AI-021 (gameplay gate) | Re-run on the 4196 build: fog 0→2→1 and the hidden-target reject (still unverified), the 2v2 raid, and a right click on the War Barracks after AI-127a | The gate is stale (last played on `4db36f9`) |
| Parity matrix | Renumber "AI-127 Army Groups" → AI-139 and "AI-128 balance values test" → AI-138 (`parity-matrix.md:347`) | Both old numbers now belong to other cards |
| AI-094 | No change to scope. Note in the card that difficulty on first-land is felt only in the 2-3 Grunt raid; the real difficulty test is on the skirmish ruleset after AI-135 | It manages expectations for AI-096 and AI-131 |

## 5. Feel verdict

The biggest feel problem is that **the Unity match has no mid-game**. The economy itself is at parity: about 9.2 gold/s per Peasant, against about 10 live. But the player banks 5,000 gold by minute three with nothing worth buying. The computer sits on 1,700 gold and 2,300 wood and never sends more than two Grunts. The whole match is decided by a 2v2 at 90 s. If the defender loses that, a single Grunt with 10 HP spends 88 s razing the Hall while three Peasants keep mining next to it, and nothing in the game says so. The reference turns the same opening into a 10-40 minute escalation: waves of 7 every half minute, tiers, a hero at L3 and an army of 30. Polishing the HUD of a 3-minute scripted skirmish will not make it feel like Ash & Iron. The fastest route is the skirmish ruleset (start, map, pathing) plus a computer that spends and escalates. Building attacks and attack alerts are the two small fixes that make the current match fair in the meantime.

## 6. Scenarios for the playtester (repeatable, current build)

- **S1 economy (AI-134 rows 1-4):** menu → PLAY, WORKERS, right click on the gold mine; sample `bank` every 10 s up to tick 3742. Expected now: about 1.37 gold/tick for 3 Peasants and Defeat at 3742.
- **S2 wood at a pinned distance:** the same with the forest, then one Peasant at a time moved to a site 8 cells away. Report the per-trip ticks.
- **S3 the raid 2v2:** no input after the gather order. Sample every 1.5 s from tick 1500. Record which Footman engages first, the HP of both Grunts at the end of the 2v2, and the tick of the first Hall damage. Run 2 here: both Footmen dead by tick 1980, Grunt 13 alive at 10 HP, Hall at 0 on tick 3742. Repeat three times, then once with the Footmen pre-moved to (10,13).
- **S4 after AI-127a:** select both Footmen, right click on the War Barracks. Expected: Attack accepted, the building HP falls, and its loss stops replacement Grunts.

## Checkpoint

### AI-132 / RTS Gameplay Expert
- **Status:** Done (proposal).
- **Build and references used:** Unity 4196 (`fc45cf1`, which equals `c523904` + docs; wasm sha256 prefix `d8fda9f3a3fc5062`), desktop mouse, two passive runs. Phaser `src/` read-only. AI-128, AI-130, AI-097 and AI-127 reports. Live game not played (no login, no online).
- **Gate verdict:** not a gate. Feel: **revise** (no mid-game, attack on buildings missing, no alert). Economy per worker: **pass** at the rule level, and the "too fast" question goes to AI-134.
- **Top findings:**
  1. No mid-game, and a passive computer that banks unspent resources. Classification: legacy regression (scope). High. Retest: AI-134 rows 4-6 and the AI-135 fixtures.
  2. Building attacks are rejected. Legacy regression. High. Retest: AI-127a, S4.
  3. No attack alert while the Hall is razed. Legacy regression. Medium-High. Retest: AI-109 with S3.
- **Files:** `docs/team/ai-132-next-wave-proposal.md` only.
- **Exact next action:** the coordinator adds AI-133 to AI-143 (plus the AI-117a/b split) to the backlog. Then dispatch AI-133 (Architect, Opus), AI-134 (Playtester, Sonnet), AI-129, AI-137, AI-117a and AI-138 in parallel now, and insert AI-127a into the Simulation chain right after AI-093 step 3.
