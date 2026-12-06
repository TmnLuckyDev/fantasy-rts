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

---

## AI-133 decisions

Owner: Game Architect (Opus). Date 2026-12-06. Branch `ai-004-first-unity-match` at `9e42831`. Decisions only: no code, backlog or checkpoint edits. AI-134 has not reported yet, so D-133-12 pins the targets it must verify.

### Recommendation

1. **Skirmish v1 is Phaser's fixed-start match on Ashford Crossing Classic.**
   - Each seat starts with 300/180/120, the Hall, 3 workers, 3 blades, 2 ranged and 1 polearm.
   - The banks are equal. The population cap is 500, with 10 per Hall plus 10 per Farm.
   - Progression is **off**, and the computer uses Phaser's own plan values (AI-135).
   - The ruleset follows from `settings.map`, so the save gets **no new field**.
   - First-land stays the fixture and tutorial lane, and its `NewMatch()` default never changes.
2. **AI-091 (`missiles`) is un-deferred** and lands before the skirmish start.
   - The start gives the computer 2 ranged units by design, so D-086-01 trigger 2 fires.
   - A blades-only computer start would be a deviation in the first second of every match.
3. **The Simulation chain from now:**
   - AI-094 (running) → AI-127a → AI-105 → AI-091 → AI-117b → AI-143 → AI-135 → AI-136 → AI-140 → AI-039 (Simulation part) → AI-130b, c, e, d, f1, f2, i → AI-141.
   - One trigger, declared now, can move AI-140 ahead of AI-135 (D-133-08).
4. **Two new IDs:**
   - **AI-144**, map presentation on the Runtime lock. The 36x26 grid is hard-coded in Runtime and Presentation today, and no card covers that.
   - **AI-145**, the C-SKIRM candidate, with a gameplay gate and a separate visual gate.
5. **PLAY** (a recommendation; the user decides it, see open question 1):
   - first-land until AI-145 passes;
   - then skirmish v1 with tiers off;
   - after AI-131 passes, tiers on.

### Evidence

- **Read:**
  - this proposal (all sections) and the [handoff](handoff.md);
  - the [AI-130 spec and AI-130a decisions](ai-130-progression-difficulty-spec.md#ai-130a-decisions);
  - [AI-102/AI-105](ai-102-save-slots-settings-decisions.md) (D-105-04..07);
  - [AI-093A](ai-093-race-seat-decisions.md) (D5-D8);
  - [AI-086](ai-086-ranged-and-orc-defense-decisions.md) (the D-086-01 triggers and the AI-091 card);
  - the [deviation register](deviation-register.md);
  - [AI-128](ai-128-live-reference-playtest.md) (all three sessions);
  - the backlog rows AI-091, AI-094, AI-105, AI-117a/b, AI-127a and AI-133..143.
- **Phaser source at HEAD (read-only):**

  | Source | Fact |
  | --- | --- |
  | `src/server/match.ts:152` | Both factions get `{ ...settings.starting }`, so the banks are equal |
  | `match.ts:158-172` | Each faction gets 3 blade, 2 ranged and 1 polearm, then 3 workers, at fixed pixel offsets from its base |
  | `match.ts:176-178` | `Match.start` forces `progression ?? true`, and draws a seed only when `randomStarts !== false` |
  | `src/shared/match-settings.ts:46-58` | The defaults are `ashford-expanded`, `randomStarts: true`, 5 workers per gold and stone site, wood uncapped, and `populationCap` 500 |
  | `src/shared/economy.ts:9, 16-17` | 300/180/120, `BASE_POPULATION` 10, `FARM_POPULATION` 10 |
  | `src/shared/map.ts:16, 20-23, 85-86` | `ashford-original` is 88x40 with fixed, mirrored bases at cell (6.5, 11.5) |
  | `src/server/computer.ts:12-16` | The plans |
  | `computer.ts:19` and `src/client/solo-runtime.ts:50` | The strategy is `seed % 5`, where the seed is `match.map.seed`. **Fixed starts therefore always give `balanced`** |
  | `computer.ts:21-28` | The build sites are relative to the Hall |
  | `computer.ts:131-133` | `advancedEconomy` adds +1 worker after 200 s at hall tier 3, which includes progression off |
  | `computer.ts:203-227` | The recruit mix, with the `choices[0]` fallback at `:226-227` |
  | `computer.ts:247-258` | The build list |
  | `computer.ts:330-359` | Home defense and waves. A wave departs when `reserve ≥ guard + 4`, and its size is `min(wave, reserve − guard)` |
- **Unity at HEAD:**
  - **The grid is 36x26 everywhere.** It is a constant in `Simulation/FirstMatchPath.cs:12`, `Simulation/FirstMatchVisibility.cs:8-9`, `Runtime/FirstMatchRuntime.cs:11` and `Runtime/AshAndIronPresentation.cs:40, 279`. A river shape is hard-coded in `Runtime/FirstMatchCombatFx.cs:524`. So a map in the match needs a Runtime and Presentation card as well as AI-117b. No card exists, so I allocate AI-144.
  - **Population.** `FirstMatchSimulation.cs:538-542`: `PopulationLimit` is 10 plus 10 per Farm, with no cap yet (AI-105 adds the cap).
  - **Pace.** `FirstMatchSimulation.cs:544`: `Pace` is 8 ticks per cell for workers and 9 for soldiers. That is 80 and 71 px/s, against Phaser's 86 for workers and 77/73 for blade/ranged (`units.ts:25, 37-38`).
  - **Orc kinds.** `FirstMatchRaces.cs:122-123`: the Orc Polearm is the **Cleaver** and the Orc Ranged is the **Spearman**. The proposal's "2 Axe Throwers" means these 2 Spearmen.
- **Not run:** no Unity batch run, no fixtures, no Phaser tests and no headless probe. Every statement about a future trace is a target or a prediction.

### D-133-01. The ruleset is derived from the map: no new field

- **Decision.**
  - `MatchSettings` (AI-105, v1) gains **no** `ruleset` field. AI-105 adds one pure reader instead:

    ```csharp
    public enum Ruleset { FirstLand, Skirmish }
    public static Ruleset RulesetOf(MatchState s) => SettingsOf(s).map == FirstLand ? Ruleset.FirstLand : Ruleset.Skirmish;
    ```

  - `FirstMatchSettings.Defaults()` stays the first-land default forever. It is the fixture lane, and `NewMatch()` == `NewMatch(new MatchSetup(), null)` keeps meaning first-land.
  - AI-143 adds `FirstMatchSettings.SkirmishDefaults()`:
    - `map = "ashford-original"`;
    - `starting = {300, 180, 120}`;
    - `populationCap = 500`;
    - `progression = false`;
    - `randomStarts = false`;
    - every other field at its AI-105 default.
- **Rationale.**
  - Phaser has no ruleset. The map sets the layout, and every Phaser map uses the same start roster.
  - A separate field could disagree with the map, for example skirmish on first-land, or first-land rules on Classic. It would then need its own Validate row and repair path, and it would add a member to the default JSON.
  - Deriving the ruleset from `map` allows no invalid combination and changes nothing in the save.
  - The `progression` flag stays a separate field, because it is an independent Phaser setting (D-130-03).
- **Reopen when** two rulesets are needed on the same map.
  - Examples: Practice lessons on Classic (Phaser `Match.practice` uses `ashford-original` with pop cap 30), or Control Points with a different start.
  - Then add `ruleset` at settings v2 with a Validate row, and keep `RulesetOf` as the only reader.

### D-133-02. Skirmish v1 content

| Item | Skirmish v1 | Phaser live default | Status |
| --- | --- | --- | --- |
| Map | Ashford Crossing Classic (`ashford-original`), 88x40, two bridges | Ashford Crossing Expanded, 176x80 | **Deviation D-133-02** |
| Starts | Fixed at Phaser `map.bases`. Seat 0 is west for either race (D-093-01) | Random | **D-133-02.** Random starts stay off (D-105-02, D-130-02) |
| Bank, both seats | 300 / 180 / 120 | Same | Parity (D-133-04) |
| Roster, each seat | Hall, 3 workers, 3 Blade, 2 Ranged and 1 Polearm, from `Kind(race, role)`. Human: Footman, Archer, Pikeman. Orc: Grunt, Spearman, Cleaver | Same (`match.ts:158-172`) | Parity. Cells per the cell rule below; AI-143 pins them |
| Population | 9 used of a limit of 10 at tick 0. 10 per Hall + 10 per Farm, cap 500 | Same | Parity |
| Progression | **Off**: the hall counts as level 3, and research time is flat | On (`Match.start`) | **Deviation D-133-03** |
| Resource sites | Map deposits, unlimited stock, **no per-site worker cap** | 5 workers per gold or stone site, wood uncapped | **Deviation D-133-02b** (extends the AI-097 cap row) |
| Mode, time limit | Classic, none | Same | Parity |
| Computer | Phaser plan values per difficulty (AI-135). Strategy from a stored seed (AI-136) | Plan values. Strategy from the random-start seed | D-133-06a, D-133-06b |
| Movement | One Unity pace (8 or 9 ticks per cell) until AI-140 | Per kind | **Deviation D-133-02c** |

**Cell rule for the roster.**
- Each unit's cell is `floor((base + offset) / 32)`, using Phaser's pixel offsets.
- The offsets are mirrored for seat 1.
- A collision is resolved by the AI-009 nearest-free-cell rule.

**Rationale.**
- **Classic, not Expanded.**
  - Phaser itself uses Classic for Practice, and so did the AI-128 B/C runs and the AI-130 headless runs. That gives us reference data.
  - It is 4x smaller. That matters for the fog and minimap textures, and for the Pixel 3 budget we cannot measure yet (AI-011 is Blocked).
  - A portrait camera pans across 88 columns, not 176.
  - Expanded becomes a data row for AI-117a once the loader exists.
- **Fixed starts.**
  - Random starts need Phaser's start-site picker ported, plus the AI-130h guard.
  - With random starts off, the first match has one pinned geometry.
- **Progression off.** See D-133-03.
- **No worker cap.**
  - The cap is AI-118 scope, including the "No nearby resource source has a free worker slot." flow.
  - The computer never exceeds 5 workers (AI-135), so the gap only helps a player who stacks one site.

**Reopen when:**
- AI-117a ports Expanded and the AI-145 performance row shows headroom. Then offer Expanded as a second map. It becomes the default only if the user decides so.
- The AI-130h guard (inside AI-117b) and a ported start-site picker exist. Then allow random starts.
- For the worker cap, see the D-133-02b row in the register.

### D-133-03. Progression in skirmish v1: off, on in v2

- **Decision.**
  - Skirmish v1 runs with `settings.progression = false`. `Resolve` already forces it to false until AI-130j (D-130-03), so nothing new is needed.
  - Skirmish v2 is the same ruleset with `progression = true`. The AI-130 chain builds it, and AI-131 (C-PROG) gates it.
  - D-130-03 said "tiers come with the skirmish start". That now means "tiers come on top of skirmish v1".
- **Rationale.**
  - Tiers are seven Simulation cards and two Runtime cards away (AI-130b..k).
  - Tiers change nothing in a match that ends at 187 s.
  - Phaser's own `progression: false` is a supported mode (`new Match()`, Practice). So v1 is a real reference mode, not an invention.
- **What AI-135 must port, with progression-off semantics:**
  - `HallLevel = 3`, so `advancedEconomy` gives +1 worker after tick 4000 on Normal and Hard.
  - `savingForTier` never fires.
  - The build list holds only kinds that Unity has: Barracks, Farm and Range. Tower, Blacksmith and Stables join when AI-130d, AI-130c and AI-141 land.
- **Reopen when** AI-131 passes both gates. Then the user decides whether skirmish defaults to tiers on (open question 1).

### D-133-04. Equal banks: the +30 gold applies to first-land only (amends D-105-01)

- **Decision.**
  - `ComputerGoldHeadStart` (+30 gold for seat 1) applies **only when `RulesetOf(s) == FirstLand`**, whatever the `starting` value.
  - Under the skirmish ruleset, both seats get exactly `starting`. That is Phaser parity (`match.ts:152`).
  - AI-105 implements the gate now. It does nothing while only first-land is supported, so AI-143 does not touch the bank rule.
- **Rationale.**
  - The +30 made up for the AI-009 computer having one fewer soldier (D-105-04). The skirmish roster is symmetric, so there is nothing to make up for.
  - D-130-06 forbids any economy bonus for the computer without a new decision.
  - This closes AI-130a open question 2 for skirmish.
- **Reopen when** a skirmish start becomes asymmetric between the seats, or when the first-land start becomes symmetric.

### D-133-05. Starting ranged units: AI-091 moves forward

- **Decision.**
  - AI-091 (`missiles`, the AI-086 card as written) runs on the Simulation chain after AI-105, and **before AI-117b and AI-143**.
  - Its step 0 is already done (`FirstMatchState.cs`, AI-093 step 0).
  - The rejected alternative was a computer start of 5 blades and 1 polearm.
- **Rationale.** Several D-086-01 triggers fire as soon as skirmish exists:
  - Trigger 2 fires on tick 0 of every skirmish. It covers a ranged kind on the computer seat, as amended by D-093-02.
  - Trigger 3 fires once AI-135 trains from a Range.
  - Trigger 1 fires as soon as AI-134 or AI-021 judges a skirmish, because both seats field Archers.
  - Trigger 4 fires on the road to large battles.
  - A computer start with blades only would trade one deviation for a bigger, visible one: the opponent's army would differ from the player's in the first second.
- **Scope.**
  - Missiles apply in **every** ruleset. One combat model avoids two `Strike` paths, and it closes D-086-01 completely.
  - AI-089 already times the arrow with the Phaser flight formula, so no Runtime change is required.
  - If the hit flash must move to the landing tick, that one line goes into the next Runtime lock window.
- **Named first-land fixture change (the AI-133 reject rule).**
  - `archer_strikes_at_range`: the kill tick moves from **154 to 160** (the last launch + 6), as computed in AI-086. This is the only first-land expected value approved here in advance.
  - AI-091 might change any other expected value, for example in `orc_defenders_archer_harass`, `archer_blocked_by_hidden_target` or an Orc-player Spearman key. If so, it stops and returns the list to the Architect. Each value needs a one-line approval before merge.
  - `AI027_ORC_MILESTONES`, `AI083_PASSIVE` and `AI080_STATS` must stay byte-identical, because the scripted lines have no ranged unit.
  - The AI-082 11-run sign-off is not invalidated, because its lines train Footmen only (the AI-086 re-run rule).
- **Model:** Opus / high.
- **Reopen when** AI-091 cannot keep the three milestone lines byte-identical. Then return with traces. Do not narrow the scope to skirmish without a decision.

### D-133-06. The computer under skirmish: Phaser plan values and a seeded strategy

**Plan values (AI-135).** Under the skirmish ruleset, the computer uses `computer.ts:12-16` exactly:

| | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Think cadence | 2 s | 1 s | 1 s |
| Worker target | 4 | 4, then 5 after 200 s | 5, then 6 after 200 s |
| First wave | 105 s (tick 2100) | 75 s (tick 1500) | 58 s (tick 1160) |
| Wave interval | 38 s | 28 s | 24 s |
| Guard | 3 | 3 | 4 |
| Wave size | 5 | 7 | 10 |

- **Strategy offsets:** rush moves the first wave by −15 s. Defensive and expansion move it by +20 s.
- **Wave rule:** a wave departs when `reserve ≥ guard + 4`. Its size is `min(wave, reserve − guard)`.
- **Home defense:** idle reserves are pulled onto an intruder within 7 cells, which matches the existing `HomeDefenseCells = 7`.
- **Hard:** it targets a visible worker first, through the AI-094 `WorkerPreference` knob.
- **D-130-06 stays the first-land mapping only.** Its scaling is 2/2/3 waves, an 80 s first raid, no interval and no workers. Under skirmish, the parity values above replace it. The D-130-06 row in the register is scoped accordingly.

**Recruit mix.**
- **Barracks:** blade, blade, polearm.
- **Range:** ranged, ranged, marksman. Unity has no marksman kind (Crossbowman or Axe Thrower), so the third slot trains Ranged. That is Phaser's own `choices[0]` fallback (`computer.ts:226-227`). It is recorded as deviation D-133-06a.
- **Heavy:** Phaser adds one heavy at army ≥ 8. That waits for AI-141.

**Strategy (AI-136). Deviation D-133-06b.**
- **Decision.**
  - Unity stores a seed per match and uses `strategy = seed % 5`, **even on fixed starts**. Phaser gives fixed starts `balanced` only.
  - The Runtime draws the seed when a new match is created, never the Simulation, and passes it into `NewMatch`.
  - The seed lives in the AI-135 computer block, **not** in `settings`. If it lived in `settings`, `SettingsOf` would copy it and PLAY AGAIN would replay the same strategy. Phaser draws a new seed for each match.
  - Fixtures pass explicit seeds.
  - A resumed save keeps its seed and strategy. An old save without one reads as `balanced`.
- **Rationale.**
  - The live default (random starts) gives strategy variety: AI-128 saw first attacks from about 90 s to never.
  - Fixed starts are already a deviation (D-133-02). Seeding the strategy brings Unity closer to the live default than `balanced` alone would.
- **Reopen when** random starts land (then follow Phaser's seed rule exactly), or AI-021 rules that rush on Classic is unfair.

**First-land computer:** the AI-009 script, D-130-06 and every milestone stay unchanged.

### D-133-07. First-land's role

- **What first-land is:** Unity's own short map, with the AI-009 start, the scripted computer and the D-130-06 scaled difficulty.
- **What it stays:**
  - the fixture lane, where every byte-identity rule is pinned;
  - the candidate for the first Practice lane (AI-107 decides);
  - a choice in Match settings, labelled "First Land (short match)".
- **What may not change its default trace:** any skirmish-only feature. That means seeded strategies, per-kind speed, computer economy, heroes and tiers-on.
- **What reaches first-land too:** features that are rules in both modes. These are building attacks (AI-127a), missiles (AI-091) and the Blacksmith, Tower and research with the flag off (D-130-03). Each one brings its own byte-identity proof.
- **Reopen when** the user retires first-land from the menu. It stays the fixture lane either way.

### D-133-08. Simulation chain order and models

There is one writer at a time on `Simulation/*` and the verifier (AI-093 D8). Each card works in a staging worktree and merges after review.

| # | Card | Model / effort | Depends on | Notes and added acceptance |
| --- | --- | --- | --- | --- |
| 1 | AI-094 | Sonnet / medium (running) | AI-093 s3 | No change. Its knobs are the first-land mapping. AI-135 reuses `WorkerPreference` |
| 2 | **AI-127a** | Opus / medium | AI-094 merged | Placed here as the coordinator asked. It is a visible regression and needs no settings. Full scope below the table |
| 3 | AI-105 (Simulation) | Sonnet / medium | AI-127a | As D-105-04..07 and D-130-03, plus `RulesetOf` (D-133-01) and the first-land-only head start (D-133-04). `Validate` still accepts only `first-land` |
| 4 | **AI-091** | Opus / high | AI-105 | D-133-05. The named fixture change is 154 → 160 |
| 5 | **AI-117b** | Opus / high | AI-117a and AI-137 merged, AI-091 | Puts the map grid into the match. Full scope below the table |
| 6 | **AI-143** | Sonnet / medium | AI-117b | The D-133-02 start, `SkirmishDefaults()`, and `Validate` accepts `ashford-original`. Prints `AI143_SKIRMISH_START` |
| 7 | **AI-135** | Opus / high | AI-143, AI-094 | D-133-03 semantics and D-133-06 values. Fixtures as in section 2, plus the gates in D-133-11. Prints `AI135_SKIRMISH_PASSIVE` |
| 8 | AI-136 | Opus / medium | AI-135 | The D-133-06 seed rule. Prints `AI136_STRATEGY` |
| 9 | AI-140 | Opus / high | AI-143 | A speed table for skirmish only; first-land pace stays 8/9. Re-pins the AI-135 and AI-136 lines once, with a stated delta. See the reorder trigger below |
| 10 | AI-039 (Simulation part) | Opus / high | AI-136 | Heroes exist **only under the skirmish ruleset** (product direction). With progression off, a hero is available at once, because the hall counts as level 3. Needs a fresh Architect brief first, because AI-035 predates the skirmish ruleset |
| 11-17 | AI-130b, c, e, d, f1, f2, i | per D-130-08 | AI-105; AI-039 for k | Unchanged inside. Moved behind cards 1-10, because tiers only matter in a match that lasts. AI-130h is folded into AI-117b. f3 stays deferred until AI-140 has landed |
| 18 | AI-141 | Sonnet, with an Opus review | AI-140, AI-135, and AI-130e if tiers are on | As in section 2 |

**AI-127a scope:**
- The player can attack any visible enemy structure, including a foundation.
- A lost producer drops its queue with no refund, and its reserved population is released.
- A lost Farm lowers the population limit.
- The AI-080 `Destroyed` and razed counts are kept.
- CallDefenders uses the existing F-076-04 radius.
- **Computer raider targeting does not change.** AI-135 owns it.
- The default trace stays byte-identical.
- **Reject case:** attacking an own or allied structure shows "That target cannot be attacked."

**AI-117b scope:**
- The map grid exists per match. Path and Visibility are sized from the map.
- `Walk` uses AI-137 everywhere except first-land.
- Deposits and bases come from the map data.
- Off first-land, the computer's build and rally sites are **relative to its Hall** (Phaser `sites`, `computer.ts:21-28`).
- It folds in AI-130h: the D-130-02 target is pinned by the fixture `computer_reaches_base_every_site` on Classic.
- **The save stores `settings.map` only.** The grid is rebuilt from the map data on load.
- The test start is the AI-009 seat roster placed at the Phaser bases. It cannot be reached from the menu.
- First-land stays byte-identical.

**Parallel work off the lock (now):**
- AI-137, AI-117a and AI-138 are running.
- Add the skirmish start values (`STARTING_RESOURCES` and the roster) to AI-138's export list.

**Pre-declared reorder of AI-140.**
- AI-134 row 2 compares income at the same walk distance.
- Suppose it shows Unity income at least 10% below Phaser, and attributes the gap to walk pace. Then AI-140 moves to position 7, before AI-135.

**Gap rule.**
- If AI-117b is blocked because AI-117a or AI-137 has not merged, the chain does **not** start AI-143 on first-land. A start on the wrong map would only produce throwaway fixtures.
- Instead the chain holds, or the coordinator pulls a self-contained AI-130 card (AI-130b) into the gap.

**Reopen the order when:**
- AI-134 triggers the AI-140 reorder above;
- AI-134 triggers the cancel case in D-133-12;
- or the user decides PLAY should have tiers on from the first skirmish (open question 1, second half). Then AI-130b..i move ahead of AI-136 and AI-140.

### D-133-09. New IDs and the Runtime side

**AI-144 Map presentation for skirmish (new).**
- **Lock:** the Runtime lock, plus the Presentation files.
- **Scope:**
  - The ground, the fog plane, the minimap and the camera bounds are sized from the match's map, not from `36x26`.
  - Classic gets terrain tiles for grass, forest, rock, water, bridge, mine and quarry. The art is original (AI-013 scope), and placeholders are allowed until AI-145.
  - The river shape at `FirstMatchCombatFx.cs:524` is read from the map data.
  - Match settings gets a map row with First Land and Ashford Crossing Classic. Classic is tagged PREVIEW until AI-145 passes. That makes skirmish reachable through the normal menu, as the master prompt requires.
- **Work allowed before the lock frees:** a mesh and texture builder that reads the AI-117a JSON, written in a new file.
- **Depends on:** AI-117a, AI-117b (API) and AI-106.
- **Model:** Sonnet / high, with an Opus review of the lock-window commit.
- **Acceptance:**
  - First-land renders pixel-identically at the AI-100 capture points.
  - Classic shows every tile kind.
  - A minimap click lands on the right cell at both map sizes.
  - **Reject case:** if a save names an unknown map id, the game shows "This map is not available in this version." and returns to the menu. The save is not deleted.

**AI-145 C-SKIRM candidate (new).**
- The freeze happens once AI-135, AI-106, AI-144 and the alert part of AI-109 have merged.
- AI-136 goes in if it is ready. That is the same rule as AI-094 in C-RACE.
- The gates are declared in advance in D-133-11.

**Runtime lock order (proposed).**
- AI-110 → AI-093 s4 window → AI-102a/b → AI-104 → AI-106 → **AI-144** → **AI-109** → AI-125/126 → AI-122 → AI-142 → AI-130j/k.
- AI-106 carries the `Start(setup, settings)` signature that PLAY needs.
- AI-109 carries "Base under attack" (section 4). It is the cheapest fix for the worst moment in a skirmish.

### D-133-10. What PLAY starts (recommendation; the user decides)

**Now, and until AI-145 passes:**
- PLAY starts first-land, unchanged.
- From AI-144 on, skirmish can be chosen in Match settings, tagged PREVIEW.

**After AI-145 passes both gates:**
- PLAY starts **skirmish v1**: Classic, fixed starts, the Phaser start, tiers off.
- Technically, this changes the **Runtime preference default** to `SkirmishDefaults()`. That default is what PLAY uses when no settings preference is stored.
- `FirstMatchSettings.Defaults()` and `NewMatch()` stay first-land (D-133-11).
- A stored preference is respected as it is. No migration is needed, because no external player has a stored preference yet (AI-050 and AI-055 have not run).
- A save keeps its own ruleset (D-105-04).

**After AI-131 passes:** the preference default also sets `progression = true`, which is Phaser's live default.

**Rationale.**
- The user's goal is a game that plays like the live one, and the live PLAY starts a 10-40 minute match that escalates. First-land ends at 187 s and cannot carry that.
- Gating the switch on AI-145 keeps PLAY on a build that has passed both a gameplay gate and a visual gate.
- Doing it in two steps means tiers do not block the switch.

**Reopen when:**
- the user answers open question 1 differently; or
- AI-145 fails a gate twice. Then return to the Architect with the run logs.

### D-133-11. Byte identity and the new baselines

**Stays byte-identical for every card in D-133-08.** This holds under `NewMatch()`, `NewMatch(setup)`, `NewMatch(setup, null)` and `NewMatch(setup, Defaults())`. It covers:
- The `AI004_OPENING_FIXTURES_SUCCEEDED` marker, with every existing key at 1. Cards only add keys.
- `AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954`.
- `AI083_PASSIVE end_tick=3742 outcome=Defeat`.
- The `AI080_STATS` lines.
- The AI-094 Easy and Hard first-land lines, once AI-094 pins them.
- The AI-084 victory band.
- **The default golden JSON**, with each new block member removed:
  - Each removed member must equal one pinned literal. This is the AI-080, AI-093, AI-105 and D-130-04 pattern.
  - The expected new members are `settings` (AI-105), `missiles` (AI-091), the computer block (AI-135) and `progression` (AI-130b).
  - **The map grid is never serialised** (see the AI-117b scope in D-133-08).

**The one named exception** is AI-091: `archer_strikes_at_range` moves from 154 to 160. Any other change to a first-land value needs a written Architect line before merge. Without that line, the reviewer fails the card.

**New pinned baselines for skirmish.**
- The verifier prints each line, and the card that introduces it pins it once.
- A later change needs the delta stated in the card's report and a one-line Architect approval.
- Silent regeneration is a review failure.

| Line | Card | Content |
| --- | --- | --- |
| `AI117_MAP` | AI-117b | `map=ashford-original w=88 h=40`, tile counts per type, the base cells, the bridge count, and a checksum over 20 pinned routes |
| `AI143_SKIRMISH_START` | AI-143 | Per seat: the bank, `used/limit` (9/10) and the roster as `id:kind@x,y` in id order. Also the sha256 prefix of `ToJson(NewMatch(setup, SkirmishDefaults()))` at tick 0, for Human vs Orc and for Orc vs Human |
| `AI135_SKIRMISH_PASSIVE` | AI-135 | One line each for Easy, Normal and Hard: `wave1=<tick>/<size> wave2= wave3= farm1= workers_max= gold_peak_after_barracks= end_tick= outcome=` |
| `AI136_STRATEGY` | AI-136 | The first-wave tick for 5 strategies × 3 difficulties |
| `AI140_SPEED` | AI-140 | Ticks to cross 10 open cells, per kind |
| `AI130_PROGRESSION_BASELINE` | AI-130i | As in D-130-07, run on `SkirmishDefaults()` with `progression = true` |

**Fixture gates for `AI135_SKIRMISH_PASSIVE`.**
- Setup: the Human seat is passive, difficulty Normal, strategy balanced, seed fixed.
- These gates are set now, before any run:
  - `wave1` departs at tick 1500, plus at most one think cycle.
  - Wave sizes never decrease.
  - Departures are at least 560 ticks apart.
  - `end_tick` lies in **[4800, 12000]** (240-600 s). If AI-134 delivers a Phaser headless median P with n ≥ 3, the band becomes [0.75 P, 1.25 P].
  - Hard's `end_tick` is lower than Normal's.
  - Easy's `end_tick` is higher than Normal's, or Easy has no Defeat by tick 12000.
  - `computer_skirmish_spends` holds: after the first Barracks is Ready, the computer's gold never stays above 600 for more than 600 ticks in a row.
- **If any gate fails,** return it to the Architect with traces. Do not retune unit stats.

**AI-145 C-SKIRM gates.** Two separate specialists judge one frozen candidate.

**Gameplay gate (AI-021, RTS Gameplay Expert).**
- **Runs:**
  - Human, Normal, passive ×3.
  - Human, Normal, played ×2. The Playtester builds a Farm, a Barracks and a Range, defends waves 1-3, then pushes.
  - Human, Hard, played ×1.
  - Orc, Normal, passive ×1.
- **Gate:** the passive runs meet the `AI135_SKIRMISH_PASSIVE` gates on the Web build, not just in the editor.
- **Verdict:** pass or revise. Each blocker names its scenario and its retest.
- **Blocker owner:** RTS Gameplay Expert.
- **Evidence:** logs sampled every 1.5 s, with the build hash and the wasm sha256.
- **Retest:** the same scripts and seeds.

**Visual gate (AI-020, Art Director).**
- **Captures:** 5 captures each at 412x915 and 360x640 portrait:
  - the start view;
  - the river and a bridge;
  - a mine with a quarry and forest;
  - a fight of 10 or more units at a bridge;
  - the minimap.
- **Pass:** every tile kind can be told apart, the bridge reads as passable, and the unit roles can be told apart at the default zoom.
- **Blocker owner:** Art Director.
- **Retest:** the same captures.

**Performance (descriptive only).**
- On a quiet desktop Web build (the AI-100 method), no frame takes over 33 ms during a 60 s fight.
- The Pixel 3 result is recorded as **unverified**, because AI-011 is Blocked. It is not a pass.

### D-133-12. Targets for AI-134 and the cancel case

AI-134 should report these numbers from the Phaser headless run on fixed-start Classic, with strategy balanced and n ≥ 3:
1. The first-wave departure tick and size on Normal. The prediction is tick 1500 and size `min(7, reserve − 3)`.
2. The passive Defeat tick for each difficulty.
3. Each side's bank float at 180 s and at 600 s.
4. Row 2: income at a pinned walk distance. This feeds the AI-140 reorder rule.

**Cancel case (adopted from the brief).**
- Suppose the Phaser headless Normal passive Defeat lies outside 240-600 s. Then this decision is reopened **before AI-135 starts**.
- AI-091, AI-117b and AI-143 do not depend on that number, so they continue.

### Business and content

- Skirmish, tiers and the computer are base gameplay. Nothing here is sold, sped up for money or skipped for money, and no ad breaks are added. So no game-marketing pass is needed.
- **Content cost:**
  - Classic terrain tiles (7 kinds) and a minimap palette (AI-144, AI-013 scope).
  - The Orc Spearman and Cleaver art (AI-095b) must be ready before AI-145, because the computer starts with those units.

### Open questions

1. **For the user (product):**
   - Once the skirmish candidate AI-145 passes, should **PLAY** start the Ashford Crossing Classic skirmish? That is the Phaser start: 300/180/120 and 9 units, with tiers off. First Land would stay as a "short match" choice in Match settings.
   - Once tiers pass AI-131, should PLAY default to tiers on, as the live game does?
   - **Recommendation: yes to both** (D-133-10).
   - If the user wants tiers on from the first skirmish, the tier chain moves ahead of AI-136 and AI-140, and the switch waits for AI-131.
2. **For AI-134 (evidence):** the D-133-12 numbers. They can trigger the AI-140 reorder or the cancel case.
3. **For AI-107 (later):** should Practice run on first-land, or on Classic with Phaser's pop cap of 30? If it runs on Classic, D-133-01 reopens (a `ruleset` field).

### Prioritized IDs

| Priority | ID | Owner | Dependencies | Acceptance check |
| --- | --- | --- | --- | --- |
| 1 | AI-127a | Game Coder (Opus / medium) | AI-094 merged | AI-127a scope in D-133-08. Default byte-identical. Playtester S4 |
| 2 | AI-105 (Simulation) | Game Coder (Sonnet / medium) | AI-127a | D-105-04..07, D-130-03, `RulesetOf`, the first-land-only head start |
| 3 | AI-091 | Game Coder (Opus / high) | AI-105 | The AI-086 card, the single named fixture change, D-086-01 closed |
| 4 | AI-117b | Game Coder (Opus / high) | AI-117a, AI-137, AI-091 | `AI117_MAP`, `computer_reaches_base_every_site`, first-land identical |
| 5 | AI-143 | Game Coder (Sonnet / medium) | AI-117b | `AI143_SKIRMISH_START`, `skirmish_start_identical_sides` |
| 6 | AI-135 | Game Coder (Opus / high) | AI-143 | The D-133-11 gates |
| 7 | AI-144 | Game Coder (Sonnet / high) | AI-106, AI-117a/b | D-133-09 |
| 8 | AI-145 | Coder (freeze), Playtester, AI-021, AI-020 | AI-135, AI-144, AI-106, AI-109 alerts | The D-133-11 gates |

### Checkpoint

### AI-133 / Game Architect
- **Status:** Done.
- **Completed:** D-133-01..12, covering:
  - the ruleset, derived from the map;
  - the skirmish v1 content, with progression off in v1;
  - equal banks;
  - AI-091 moved forward;
  - the computer's plan values and seeded strategy;
  - first-land's role;
  - the Simulation chain order, with models;
  - the new IDs AI-144 (map presentation) and AI-145 (C-SKIRM);
  - the PLAY recommendation;
  - byte identity and the new baselines;
  - the AI-134 targets.
- **Decisions and files changed:**
  - This section in `docs/team/ai-132-next-wave-proposal.md`.
  - Rows D-133-02, -02b, -02c, -03, -06a and -06b, plus the D-105-01 (amended by D-133-04) and D-130-06 (scoped by D-133-06) rows, in `docs/team/deviation-register.md`.
- **Validation and results:** doc and source reading only, as listed under Evidence. No Unity run, no fixtures and no Phaser tests.
- **Remaining work or blockers:**
  - The user answers open question 1.
  - AI-134 delivers the D-133-12 numbers.
  - The coordinator updates the backlog: the chain order, AI-091 un-deferred, the AI-105 additions, AI-144 and AI-145 added, and AI-130h folded into AI-117b.
- **Recommended effort for next assignment:** AI-127a, Opus / medium.
- **Exact next action:** when AI-094 merges, the coordinator dispatches AI-127a (Game Coder, Opus, medium) on the Simulation chain. It works in a new staging worktree from HEAD, with the AI-127a scope from D-133-08. In the same round, the coordinator puts open question 1 to the user in Danish.

---

## AI-133 re-ruling (D-133-12 cancel case)

Owner: Game Architect (Opus). Date 2026-12-06. Branch `ai-004-first-unity-match` at `f6756fc`. Input: [AI-134](ai-134-pacing-probe.md) F-134-01..03. Decisions only: no code, backlog or checkpoint edits.

### Recommendation

1. **The cancel case fired because my target was wrong, not because Unity or the skirmish design is wrong.**
   - The 240-600 s band assumed that an escalating computer lengthens a match against a passive player. Phaser shows the opposite: a passive player loses at 188.3 s (Normal), while Unity first-land loses at 187.1 s.
   - From now on, every match-length and pressure gate is **relative to a Phaser headless run on the same settings**. No absolute band is used (D-133-13).
2. **The "no mid-game" verdict holds, but its measure changes.** Match length against a passive player is equal in both runtimes, so it measures nothing. The gap is **escalation and spending against an active player**:
   - At 180 s, Phaser's computer fields 11 units and holds 240 gold.
   - Unity's computer fields 3 Grunts and holds 1650 gold.
   - AI-135's target is escalation parity on an active defense line (D-133-14).
3. **F-134-03 gets a measurement card, AI-134a, which must land before AI-135 starts.** It is not folded into AI-143 or AI-140 (D-133-15).
4. **The AI-140 reorder does not fire.** Income at the same walk distance is +3% to +5%, below the 10% line, and the gap is not attributed to walk pace (D-133-16).
5. **Everything else in D-133-01..11 stands.** That covers AI-091, AI-117b, AI-143, the chain order, byte identity and the PLAY recommendation. Only the D-133-11 gate lists and the AI-145 run list change (D-133-17).

### Evidence

- **Read:** [AI-134](ai-134-pacing-probe.md) sections 0-4.
  - Phaser was run headless with the real `Match` and `ComputerOpponent` classes, on `ashford-original` with fixed starts, strategy balanced and **progression on**, n = 3 deterministic.
  - Unity was the Web build `d8fda9f3…`, first-land Normal, n = 3.
- **Phaser source checked:**
  - `src/shared/economy.ts:22`: the Barracks costs 90 wood / 45 stone and takes 140 ticks.
  - `unity/Assets/AshAndIron/Simulation/FirstMatchEconomy.cs:62`: `BarracksBuildTicks = 140`.
  - So the F-134-03 gap is not the build time constant. Phaser readied at 211 after placing at 68 (143 ticks). Unity readied at 660-740 after placing at 465-500 (195-240 ticks). Both the placement tick and the time from placement to ready differ.
  - `computer.ts:350`: the wave size is `min(wave, reserve − guard)`, so Phaser's wave sizes can fall. The "sizes never decrease" gate in D-133-11 was therefore not a Phaser property.
- **Settings mismatch to close.** AI-134's Phaser runs used progression **on**, the live default, while skirmish v1 is progression **off** (D-133-03). With progression on, Phaser's computer builds a Blacksmith and saves for tiers (`computer.ts:137-140, 249`). The final references must come from progression-off runs.
- **Not run:** no Unity or Phaser run by me, no fixtures.

### D-133-13. Target band and the `AI135_SKIRMISH_PASSIVE` gates (supersedes the D-133-11 band)

**Reference.** R(d) is the Phaser headless result on exactly the skirmish v1 settings:
- `ashford-original`, fixed starts, strategy balanced, **`progression: false`**;
- a passive human with 3 Peasants on the nearest gold and the army idle;
- n = 3, run by AI-134a.

Until AI-134a reports, the AI-134 progression-on numbers are the **provisional** R. If AI-134a's progression-off numbers differ, they replace the provisional values, and the bands below are recomputed from them with the same formula, without a new decision.

| Difficulty | Provisional R end tick | Gate: Unity `end_tick` in [0.85 R, 1.15 R] | Provisional wave 1 (Phaser) | Provisional computer army at 180 s |
| --- | --- | --- | --- | --- |
| Easy | 3891 (194.6 s) | [3307, 4475] | 106 s, size 5 | 11 |
| Normal | 3765 (188.3 s) | [3200, 4330] | tick 1501, size 7 | 11 |
| Hard | 3220 (161.0 s) | [2737, 3703] | 58 s, size 6 | 18 at 161 s |

**Gates for `AI135_SKIRMISH_PASSIVE`** (one line per difficulty, seed fixed, strategy balanced). They are declared before any run:
1. **End tick.** `end_tick` lies in [0.85 R, 1.15 R] for its difficulty, and Hard's `end_tick` is lower than Normal's.
   - The earlier "Easy later than Normal" ordering is dropped. In the reference the margin is only 126 ticks (3%), so it would test noise.
2. **First wave.**
   - `wave1` departs no earlier than Phaser's measured departure tick, and no later than one think cycle after it (20 ticks on Normal and Hard, 40 on Easy).
   - Its size is Phaser's size ± 1.
3. **Wave count.** The number of waves that depart before `end_tick` equals Phaser's ± 1.
   - This replaces "sizes never decrease", which Phaser itself does not guarantee (`computer.ts:350`).
4. **Spending.**
   - At tick `min(3600, end_tick − 20)`, the computer's gold is ≤ 600 and its army is at least 80% of Phaser's army at the same tick.
   - `computer_skirmish_spends` (from D-133-11) is kept: after the first Barracks is Ready, the computer's gold never stays above 600 for more than 600 ticks in a row.
   - Wood and stone are **not** gated. Phaser's computer also floats about 1800 wood and 1000 stone.
5. **Failure.** If any gate fails, return it to the Architect with both traces. Do not retune unit stats or gather rates.

**Rationale.**
- Skirmish v1 uses Phaser's map, start, plan values and costs. So the right target is "what Phaser does on the same settings", not a number I choose.
- ±15% covers the known modelled differences: the single pace (D-133-02c), cell positions, no marksman (D-133-06a) and the D-130-02 target.
- If the gap is any larger, a real behaviour difference is hiding inside it.

**Reopen when:**
- AI-134a cannot run Phaser with `progression: false` without changing `src/`. Then the progression-on numbers become final, and that is recorded.
- Or the D-133-02c pace difference alone pushes the result out of ±15%. Then AI-140 moves ahead of AI-135.

### D-133-14. The "no mid-game" verdict: re-scoped to escalation against an active player

**Ruling.**
- AI-132's statement "the match ends at 80-190 s" is true for a passive player in **both** runtimes, so it is not a Unity gap.
- The part of the verdict that holds, and is confirmed by F-134-02, is this:
  - Phaser's computer spends and grows: 11 units at 180 s, waves of 7 every 28 s or more.
  - Unity's computer banks 1650/2205/1025 and raids with 2 Grunts.
- A mid-game only exists against a player who defends. Against that player, Phaser keeps raising the pressure and Unity stops after the 2v2. In AI-134's pre-moved S3, a second raid of 2 came at about 102 s and then nothing grew.
- **The target is escalation parity, not a longer match.**

**New measure: the active defense line (ADL).** It is scripted in both runtimes with normal commands only:
- 3 Peasants stay on the nearest gold, 1 on wood and 1 on stone. The Hall trains 2 more Peasants first.
- Build one Farm whenever free population is 1 or less, and one Barracks.
- Train Footmen continuously from the Barracks.
- Keep every soldier within 4 cells of the Hall, with Move and then Defend. Never attack.
- AI-134a writes and runs the Phaser version. AI-135 adds the Unity version as the fixture line `AI135_SKIRMISH_ACTIVE diff=N waves_by_12000= wave_sizes= computer_army_6000= computer_army_12000= end_tick= outcome=`.

**ADL gates (Normal; Easy and Hard descriptive):**
1. **Outcome.**
   - If Phaser survives to tick 12000 (600 s), Unity must also survive.
   - If Phaser is defeated, Unity's end tick must lie within ±15% of Phaser's.
2. **Waves.** Waves departed by tick 12000 equal Phaser's ± 1.
3. **Computer army.** At ticks 6000 and 12000, the computer's army is at least 80% of Phaser's.

**Rationale.**
- This measures exactly the gap the feel verdict describes: an opponent that keeps raising pressure while the player builds.
- It uses a line both runtimes can play, so the comparison is like for like.

**Reopen when** AI-021 (AI-145) passes the ADL numbers but still finds the match flat. The missing piece is then player sinks (tiers, heroes, Knight), not the computer. That would move the AI-130 chain or AI-039 ahead of AI-136 and AI-140.

### D-133-15. F-134-03: a new measurement card, AI-134a, before AI-135

**AI-134a. Opening-order trace, progression-off references and the ADL reference** (playtest and instrumentation).
- **Owner:** Game Playtester (Sonnet / medium).
- **Code:** no gameplay or test code change. A throwaway editor driver in a `.tmp` staging worktree is allowed.
- **Runs off-lock.** It must report **before AI-135 starts**. Three chain cards (AI-091, AI-117b, AI-143) are ahead of AI-135, so this costs no chain time.
- **Scope:**
  1. **F-134-03 trace.**
     - Replay the AI-134 row 3 policy (3 workers, Barracks + 5 Footmen, from a 45/55/20 start with 2 blades) in the Unity editor, so there is no UI latency, and in Phaser headless.
     - Log every tick for the builder: order accepted, walk start, arrival, payment, foundation placed, and construction progress per tick. Log the bank every tick.
     - Name the first step where the two traces diverge, and how many ticks that step adds.
  2. **Progression-off references.**
     - Phaser rows 5-6, with the army and bank at 180 s, per difficulty, with `progression: false` passed explicitly to `Match.configured`. Note: `Match.start` only defaults it when it is `undefined`.
     - These finalise R in D-133-13.
  3. **ADL reference.** The D-133-14 line in Phaser headless, Easy, Normal and Hard, n = 3.
  4. **Unity difficulty rows.** Unity first-land Easy and Hard rows 5-6 through the AI-094 selector, which closes AI-134's unverified rows.
- **Acceptance:**
  - Each row has n, the build or commit, and its evidence class.
  - The F-134-03 trace names the diverging step, or says "not isolated" and gives the evidence.
- **Reject case:** if a step cannot be logged without changing `src/` or `Simulation/`, it is recorded as "unverified". Rules code is not edited.

**Routing of the F-134-03 cause** (pre-declared):
- **Runtime or input flow** (for example, the worker stopping to place, or the placement tap order): a Runtime QOL card on the Runtime lock. No rules change.
- **Simulation rule that differs from Phaser** (for example, the builder walking before payment, or construction progressing only with the builder adjacent):
  - It returns to the Architect.
  - A parity fix that changes first-land values must name every re-pinned value. The likely ones are the `AI027_ORC_MILESTONES` keys `barracks_paid` and `war_barracks_ready`.
  - It would be its own Simulation card, not hidden in another.
- **Driver latency only:** close F-134-03 as "no defect".

**Why not fold it into AI-143 or AI-140:**
- The cause is unknown.
- The gap appears on first-land, where AI-143 must not change anything.
- AI-140 changes only speed, and AI-134a may show that pace is not the cause.
- Folding an unknown fix into a card with its own pinned baseline would couple two risks in one review.

**Reopen when** AI-134a attributes the gap to builder walk pace. AI-140 then takes it, and moves ahead of AI-135 under D-133-16.

### D-133-16. AI-140 reorder: does not fire

- **Ruling.** The pre-declared trigger needed income at least 10% below Phaser at the same walk distance, attributed to walk pace. AI-134 row 2 shows Unity at +3% to +5%, so the trigger does not fire. AI-140 stays at position 9 in D-133-08.
- The D-133-02c row in the register is updated to record that the trigger was evaluated.
- **Reopen when** either of these happens:
  - AI-134a attributes F-134-03 to walk pace;
  - the D-133-13 gates fail only because of the pace.

### D-133-17. What else changes

- **D-133-11:**
  - The `AI135_SKIRMISH_PASSIVE` fixture gates are replaced by D-133-13.
  - `AI135_SKIRMISH_ACTIVE` (D-133-14) joins the new baselines table under the same pin-once rule.
  - Everything else in D-133-11 is unchanged, including first-land byte identity and the single named AI-091 exception.
- **D-133-12** is closed by this re-ruling.
- **AI-145 gameplay gate run list** (replaces the D-133-11 list):
  - Human passive ×1 per difficulty, against the D-133-13 bands on the Web build.
  - Human ADL, Normal ×2, against the D-133-14 gates.
  - Human played, Normal ×2.
  - Human played, Hard ×1.
  - Orc passive, Normal ×1, against the D-133-13 Normal band.
  - Blocker owner, evidence and retest are as in D-133-11.
- **D-133-08 chain:** unchanged. AI-134a is off-lock and must report before AI-135 starts. AI-127a (running), AI-105, AI-091, AI-117b and AI-143 are unaffected.
- **D-133-10, the PLAY recommendation:** unchanged. The rationale now rests on escalation and the full Phaser start, not on passive match length.
- **First-land (D-133-07):** AI-134 confirms that first-land's passive pacing matches Phaser Classic to within 1.2 s. It stays a fair short match.

### Open questions

1. **For the user:** unchanged from D-133-10. Should PLAY start skirmish v1 once AI-145 passes, and should tiers be on by default after AI-131? My recommendation is still yes to both.
2. **For AI-134a:** the progression-off R values, the ADL reference and the F-134-03 diverging step.

### Prioritized IDs

| Priority | ID | Owner | Dependencies | Acceptance check |
| --- | --- | --- | --- | --- |
| 1 | AI-134a | Game Playtester (Sonnet / medium) | AI-134, AI-094 merged | D-133-15 scope, with n, build and evidence class per row |
| 2 | AI-135 | Game Coder (Opus / high) | AI-143, AI-134a | D-133-13 and D-133-14 gates |

### Checkpoint

### AI-133 re-ruling / Game Architect
- **Status:** Done.
- **Completed:** D-133-13..17.
  - D-133-13: gates relative to Phaser, with provisional R values.
  - D-133-14: the "no mid-game" verdict re-scoped to escalation, with the ADL measure.
  - D-133-15: AI-134a for F-134-03, plus the progression-off references.
  - D-133-16: the AI-140 trigger does not fire.
  - D-133-17: the knock-on changes.
- **Decisions and files changed:**
  - This section in `docs/team/ai-132-next-wave-proposal.md`.
  - The D-133-02c reopen cell in `docs/team/deviation-register.md`.
- **Validation and results:** doc and source reading only. No runs by me.
- **Remaining work or blockers:**
  - AI-134a must report before AI-135 starts.
  - The coordinator adds AI-134a to the backlog, and adds AI-134a as a dependency of AI-135.
- **Recommended effort for next assignment:** AI-134a, Sonnet / medium.
- **Exact next action:** the coordinator dispatches AI-134a (Game Playtester, Sonnet, medium) off-lock now, with the D-133-15 scope. AI-127a continues on the Simulation chain.

---

## AI-133 addendum: AI-134a numbers

Owner: Game Architect (Opus). Date 2026-12-06. Input: [AI-134a](ai-134-pacing-probe.md#ai-134a-opening-order-trace-progression-off-references-adl-reference-unity-easy-and-hard), commit `d21a8eb`. This addendum updates D-133-13 and D-133-14. Nothing else changes.

### 1. Final R values for D-133-13 (they replace the provisional values)

The references are Phaser headless runs with `progression: false`, Classic, fixed starts, strategy balanced, n = 3 (all identical).

| Difficulty | R (end tick) | Gate 1: `end_tick` band | Gate 2: wave 1 departure window / size | Gate 4: computer army at tick `min(3600, end_tick − 20)` |
|---|---|---|---|---|
| Easy | 4388 | [3730, 5046] | [2121, 2161] / 4-6 | ≥ 16 (80% of 20 at 180 s) |
| Normal | 3003 | [2553, 3453] | [1501, 1521] / 6-8 | ≥ 12 (80% of 14 at 150 s) |
| Hard | 2446 | [2079, 2813] | [1161, 1181] / 8-10 | ≥ 16 (80% of 20 at 122 s) |

- The army minimums are fixed numbers taken from Phaser's last reported sample. They replace "Phaser's army at the same tick", because Phaser's match has already ended at Unity's sample tick.
- The gold rule (≤ 600) and `computer_skirmish_spends` are unchanged.
- The Hard-before-Normal ordering is unchanged.
- **Gate 3 (passive wave count) is descriptive until it has a reference.** AI-134a did not report Phaser's passive wave count. AI-135 records it from the AI-134a harness before pinning, and it binds only once recorded.

### 2. ADL targets for `AI135_SKIRMISH_ACTIVE` (from AI-134a section A4)

| Gate | Normal (binding) | Easy and Hard (descriptive, same formulas) |
|---|---|---|
| Outcome | The player survives to tick 12000 | Phaser survives on both |
| Waves departed by tick 12000 | 19 ± 1, so [18, 20] | Easy 13 ± 1, Hard 22 ± 1 |
| First three departures | 1501, 2061, 2861, each + 0..20 ticks | Easy 2121/2881/3641 (+0..40), Hard 1161/1641/2121 (+0..20) |
| Computer army at 6000 / 12000 | ≥ 10 / ≥ 24 (80% of 12 / 30) | Easy ≥ 20 / ≥ 31; Hard ≥ 19 / ≥ 40 |

- AI-135 implements the ADL exactly as AI-134a section A4 describes the Phaser line, including the 20-tick recall beyond 4 cells and blades queued up to 3 deep.
- Any difference from that line is a review failure.
- If a gate fails, it comes back to the Architect with both traces.

### 3. First-land Normal at +24.6%: confirmed, it does not matter

- The coordinator's reading is correct. **D-133-13 and D-133-14 apply only when `RulesetOf(s) == Skirmish`.** First-land stays byte-identical, and `AI083_PASSIVE end_tick=3742 outcome=Defeat` stays pinned.
- First-land is a different match: a 45/55/20 start with 5 units against 4, the AI-009 script, and D-130-06 scaled waves of 2/2/3.
- So comparing it with the Phaser Classic R is not a parity test. Two earlier "matches" were coincidences:
  - the 1.2 s match against the progression-on value in AI-134;
  - Easy and Hard landing within 2% of R here.
- The difference is already covered by the D-130-06 register row (first-land scaled difficulty). It needs no new deviation.
- **Reopen when** AI-021 (in C-RACE/AI-096) rules that first-land Normal is too soft. Any change to the first-land script then needs a decision that names every re-pinned value.

### 4. Other effects

- **F-134-03 is closed as "no defect"**, under the pre-declared D-133-15 routing (driver latency only).
- The residual difference is 5 ticks at first affordability. It comes from walk pace (D-133-02c) and is far below the AI-140 trigger, so **D-133-16 stands**.
- **AI-135 is unblocked** as far as AI-133 is concerned. It still waits for AI-143 in the chain.

### Checkpoint

### AI-133 addendum / Game Architect
- **Status:** Done.
- **Completed:**
  - Final R values and gate bands.
  - Pinned values for wave 1 and the army minimums.
  - ADL targets for `AI135_SKIRMISH_ACTIVE`.
  - Confirmed the scope: the gates apply to skirmish only, and first-land is unchanged.
- **Decisions and files changed:** this section in `docs/team/ai-132-next-wave-proposal.md`. No register change.
- **Validation and results:** read AI-134a sections A0-A6. I ran nothing myself.
- **Remaining work or blockers:** the Phaser passive wave-count reference (gate 3) is recorded by AI-135 from the AI-134a harness.
- **Recommended effort for next assignment:** AI-135, Opus / high, when AI-143 has merged.
- **Exact next action:** the coordinator copies sections 1-2 of this addendum into the AI-135 brief. AI-135 starts on the Simulation chain after AI-143.
