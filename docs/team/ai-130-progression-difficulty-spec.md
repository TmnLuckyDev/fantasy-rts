# AI-130 Phaser reference spec: progression and difficulty

Owner: Ash & Iron Expert (Opus). Date: 2026-12-06. Input: [AI-128 live playtest](ai-128-live-reference-playtest.md) gaps 1 and 8, [AI-093 decisions](ai-093-race-seat-decisions.md) (D7 difficulty), [AI-088 / AI-094](ai-088-match-setup-race-animations.md), [AI-035](ai-035-hero-rule-decisions.md) decision 2, [deviation register](deviation-register.md).

**Reference build.** Phaser source `src/` at `7494d15` (last change to `src/`), checkout HEAD `9224cbe`. Unity at the same HEAD.

**Evidence types used here.**
- **Observed play** means the AI-128 live run (ash-and-iron.onrender.com, captures `d14`, `d32`, `d41`-`d47`, `d73`, `d80`). I did not play the live site for this card.
- **Headless run** means I ran the real Phaser `Match` and `ComputerOpponent` classes in Node 24 with an idle human side (script in section 2.6). This is the same code the solo worker runs (`solo-runtime.ts:48-50`), but it is not observed play.
- **Code** means reading `src/` with file:line references.

---

## 0. Corrections to the AI-128 gap text

1. **The Town Hall has 3 levels, not 5.** The upgrade order is refused at level 3 or higher (`match.ts:1059`). Only `hallUpgrades[2]` and `[3]` exist (`economy.ts:177-180`). The upgrade sheet says "Level 3 · Maximum level" (`main.ts:1786-1789`). The "5" that the playtester saw (capture `d47`: "Level 2/5") is a **Phaser display defect**. The selection line prints `Level ${level}/${MAX_UPGRADE_LEVEL}` for every entity that has a level, including the hall (`main.ts:717`). `MAX_UPGRADE_LEVEL = 5` (`economy.ts:66`) is the cap for research, walls and towers. Unity should show "Level 2/3" (a fix, not parity).
2. **Live Hard "kills an undefended base in about 1:41" is luck of the start site, not a property of Hard.** The same targeting defect that stops Normal also stops Hard on most random starts (section 2.5). Hard on Classic never attacked in 2 of 3 headless seeds.
3. **"Normal never attacked in 36 minutes" is a target-finding defect, not a threshold or pathing problem** (section 2.5; high confidence).

---

## 1. Tiers and research

### 1.1 When progression is on

- `MatchSettings.progression` is optional (`match-settings.ts:25`, parsed at `:83-84`).
- `Match.start` forces it on for every solo and online match: `progression: settings.progression ?? true` (`match.ts:176-178`).
- With progression off, `hallLevel()` returns 3 for both sides (`match.ts:869-871`). This applies to `new Match()`, every test that does not opt in, and Practice (`match.ts:181-182` builds settings without `progression`).
- Research time is flat with progression off (`match.ts:1115`).
- Unity today equals "progression off". That is the AI-035 decision 2: the skirmish ruleset fixes the hall at level 3.
- The hall level is a property of each side's headquarters entity (`level`, `match.ts:871`). It is saved with the entity in the checkpoint (test `tests/idea-bank.test.ts:9-35`).

### 1.2 Town Hall levels

| Step | Cost | Time | Prerequisites (complete, owned) | Source |
| --- | --- | --- | --- | --- |
| Start | n/a | n/a | n/a | `level` missing → 1 (`match.ts:871`) |
| L1 → L2 | 240 gold, 150 wood, 70 stone | 480 ticks = 24 s | Barracks **and** Blacksmith | `economy.ts:178` |
| L2 → L3 | 480 gold, 280 wood, 150 stone | 880 ticks = 44 s | Archery Range **and** Guard Tower | `economy.ts:179` |
| L3 | n/a | n/a | Maximum; further orders are refused | `match.ts:1059` |

Rules (`match.ts:1056-1067`, `:1091-1095`):
- Only one upgrade runs at a time per hall (`structureJob`). The full cost is paid at the start, and there is no cancel or refund path.
- A prerequisite counts only when it is finished (`!unit.buildDuration`). It is not consumed, and losing it later does not lower the level.
- The hall keeps training while it upgrades. Training does not check `structureJob` (`match.ts:1176-1185`).
- On completion the level goes up by 1. The hall's HP does not change: the early return at `match.ts:1095` skips the HP code for anything that is not a wall or tower.
- **Tick order.** The job counts down in the per-entity loop, in entity insertion order (`match.ts:1488-1490`). The new level therefore applies from the next order or check.
- The rules are the same for every race. Only the names differ (`protocol.ts:43-75`, for example Great Hall, Mountain Hall, Ancient Grove, Necropolis).

### 1.3 What each level unlocks

Tiers come from `buildingTier` (`economy.ts:182-184`), `unitTier` (`:186`) and `researchTier` (`:187`). The production tables are `economy.ts:101-107` and the race overrides are `race-rules.ts:266-284`.

| Level | Buildings | Units (and where they are trained) | Research |
| --- | --- | --- | --- |
| 1 | Barracks, Farm, Stone Wall, Blacksmith, Settlement | Peasant, Scout (hall); Footman, Pikeman (Barracks) | Level 1 of the six Blacksmith upgrades |
| 2 | Archery Range, Guard Tower | Archer, Crossbowman (Range) | Levels 2-3 |
| 3 | Stables (`elite`), Harbor (`port`) | Knight and Siege Engine (Stables); Transport Ship and Warship (Harbor); **heroes** Aldren and Nera (hall, `unitTier` 3) | Levels 4-5; Dwarf Fortress Engineering (Foundry) |

Per-race differences (a tier follows the building that trains the unit):
- **Undead.** The Crypt (Barracks) also trains the Bone Archer, so the race has **ranged at L1**. The Bone Arsenal (Range) trains only the Grave Marksman, at L2. The Dark Sanctum (Blacksmith) trains the Necromancer (`support`) at **L1** (`race-rules.ts:281`).
- **Elf.** The Moon Sanctuary (`elite`) trains Grove Warden, Druid and Thorn Ballista, at L3 (`race-rules.ts:276`).
- **Human, Orc, Dwarf.** The `elite` building trains `heavy` and `siege` (`race-rules.ts:267-271`).
- **Dwarf only.** Fortress Engineering, +12% wall and tower HP. It is a single level at the Foundry (`elite`, tier 3) (`economy.ts:48, :67, :79`, `match.ts:1106`).
- Walls and towers upgrade L2-L5 **without a hall gate** (`match.ts:1068-1075`). Costs and times are in `economy.ts:80-83`, and bulk upgrades cost +20% (`:34-36`). A tower can only be built at L2.

Building costs (`economy.ts:21-31`):

| Building | Cost | Ticks |
| --- | --- | --- |
| Blacksmith | 105 wood, 65 stone | 150 |
| Archery Range | 100 wood, 40 stone | 155 |
| Guard Tower | 55 wood, 85 stone | 145 |
| Stables | 135 wood, 100 stone | 180 |
| Harbor | 145 wood, 80 stone | 170 |

Stats (`units.ts:27-32`):
- Smithy: 620 HP, armor 4, radius 24.
- Tower: 460 HP, 20 damage, armor 3, range 170, cooldown 20.
- Elite building: 690 HP.

Heroes (`economy.ts:97-98`): 460 gold, 80 wood, 480 ticks, 1 population. There is one active or queued hero per side (`match.ts:1177-1180`).

### 1.4 Blacksmith research

Rules (`match.ts:1101-1118`, `economy.ts:41-49, 66-79, 187-189`):
- A smithy runs **one job at a time**.
- The same upgrade kind cannot be in progress in two buildings of one side. Different kinds can run in parallel in different smithies.
- The next level is "completed levels + 1". You cannot queue level 2 while level 1 is still running.
- The full cost is paid at the start, and there is no cancel path.
- **Cost of level L:** `ceil(base/2) × 3^(L-1)` for each resource. Fortress is the exception: it pays the flat base cost.
- **Time of level L:** `ceil(baseTicks × (1 + 0.35 × (L-1)))`.
- **Hall gate:** L1 needs hall 1, L2-L3 need hall 2, L4-L5 need hall 3.
- **Effects stack linearly** with the number of completed levels:

| Upgrade | Effect per level | Who it affects | Applied at |
| --- | --- | --- | --- |
| Weapons | +2 damage | Every unit that attacks | `match.ts:1951` |
| Armor | +1 armor | Units except workers | `match.ts:1953` |
| Precision | +2 damage | Ranged units and warships | `match.ts:1952` |
| Vitality | +12 max HP and +12 HP | Living and future units, except workers and scouts | `match.ts:1123-1128`, `:284` |
| Range | +12 range | Ranged units, warships and towers | `economy.ts:58` |
| Speed | +5% move speed, multiplicative float | All units | `match.ts:1895` |

Damage always floors at 1 (`match.ts:1925`).

Values, computed by calling `researchCost`, `researchTicks` and `researchTier` directly. These agree with the live capture `d32`: Weapons 85g 23w, 12 s.

| Upgrade | L1 | L2 | L3 | L4 | L5 |
| --- | --- | --- | --- | --- | --- |
| Weapons +2 dmg | 85g 23w · 240t | 255g 69w · 324t | 765g 207w · 408t | 2295g 621w · 492t | 6885g 1863w · 576t |
| Armor +1 | 65g 30s · 220t | 195g 90s · 297t | 585g 270s · 374t | 1755g 810s · 451t | 5265g 2430s · 528t |
| Precision +2 dmg | 78g 38w · 250t | 234g 114w · 338t | 702g 342w · 425t | 2106g 1026w · 513t | 6318g 3078w · 600t |
| Vitality +12 HP | 73g 28s · 250t | 219g 84s · 338t | 657g 252s · 425t | 1971g 756s · 513t | 5913g 2268s · 600t |
| Range +12 | 85g 45w · 270t | 255g 135w · 365t | 765g 405w · 459t | 2295g 1215w · 554t | 6885g 3645w · 648t |
| Speed +5% | 83g 33w · 250t | 249g 99w · 338t | 747g 297w · 425t | 2241g 891w · 513t | 6723g 2673w · 600t |
| Fortress (Dwarf, Foundry) | 150g 115s · 280t | n/a | n/a | n/a | n/a |
| Hall needed | 1 | 2 | 2 | 3 | 3 |

**Integer formula for Unity.** `ticks = ceil(baseTicks × (100 + 35 × (L-1)) / 100)` in integers reproduces all 30 Phaser values above. I checked by hand against the float results. Pin the table in a fixture; do not port the float expression.

### 1.5 What the player sees when something is locked

All from code. The AI-128 captures `d14`, `d41` and `d47` confirm the build list and the hall sheet.

**Hall Upgrade button**
- It appears only when progression is on, the headquarters is selected and the match has no result (`main.ts:649-650`).
- Its tooltip reads "Level N", "Level N · Upgrading NN%" or "Level 3 (max)" (`main.ts:655-660`).

**Hall upgrade sheet** (`index.html:247-254`, `main.ts:1776-1812`)
- Title: "Upgrade Town Hall" (race name).
- Summary: "Level 1 → 2 · 24s", with " · Upgrading NN%" while running.
- Cost: "240 gold · 150 wood · 70 stone".
- Requirements: "Requires Barracks (ready) · Blacksmith (missing)".
- Shortage line: "Not enough gold, wood".
- Unlocks: "Unlocks Archery Range · Guard Tower · Archer · Crossbowman · Weapons 2/3 · …". For L3 it lists research as "Weapons 4/5".
- **Confirm upgrade** is disabled when the game is paused, an upgrade is running, resources are short, or a prerequisite is not ready (`main.ts:1811`).
- At level 3 the sheet shows only "Level 3 · Maximum level".
- The server refuses invalid upgrades **silently**: `return false` with no feedback (`match.ts:1059-1062`). The disabled button is the only feedback.

**Build menu** (`main.ts:974-988`, `:847-861`)
- Entries are sorted by tier.
- A locked entry is disabled and carries the inline hint "Requires Town Hall Level 2". Shortages add "Missing 40 wood".
- If a locked build gets through anyway, the order is rejected with "Requires Town Hall Level N." (`main.ts:751`, `match.ts:759`, `:854`).

**Research buttons** (`main.ts:840-861`, `:904-920`)
- Title: "Weapons +2 damage · Lv 0 → 1".
- Detail: "+0 → +2 · 85 gold · 23 wood · 12s".
- Locked: "Requires Town Hall Level 2".
- In the global Upgrades tab without a smithy: "Requires Blacksmith".
- At the cap: "Weapons +2 damage · Max level 5" and "Fully researched".
- Server rejection text: "Requires Town Hall Level N." (`match.ts:1110`).

**Heroes**
- The hall's train buttons are disabled with the hint "Requires Town Hall Level 3" (tier through `choiceRules`, `main.ts:1004-1006`).
- The global Recruit row says "Requires Town Hall 3" (`global-production.ts:99`).
- The server says "Upgrade your Town Hall to level 3 to recruit a hero." (`match.ts:1176`).
- The guide says "Headquarters level 3" (`game-guide.ts:44`).

### 1.6 Unity today, and the classification of differences

Unity code: `FirstMatchRaces.cs:6, :22, :80-111`; `FirstMatchSimulation.cs:77-106`.

Unity has:
- Town Hall, Barracks, Archery Range and Farm only.
- No hall level, no Blacksmith, Tower, Stables, Harbor, Settlement or Wall.
- No research and no heroes.
- An Archery Range that can be built at once (AI-081).

| Item | Class |
| --- | --- |
| Hall tiers, Blacksmith, research, gating | **Missing feature.** It is legacy parity for the skirmish ruleset, but it contradicts AI-035 decision 2 (fixed level 3). It needs an Architect decision; see AI-130a. |
| Range ungated in first-land | **Deliberate, keep.** First-land plays as "progression off" (= Phaser Practice and `new Match()`). |
| "Level 2/5" on the hall | **Phaser defect, do not port.** Show "Level 2/3". |
| Silent server refusal of the hall upgrade | **Keep the rule.** The touch UI must show the reason line inline, because touch has no hover tooltips. Phaser already does this through the sheet text. |
| Float speed and float research time | **Port as integers** with pinned tables. |

---

## 2. Difficulty

### 2.1 The knob table

`computer.ts:12-16`:

| Knob | Easy | Normal | Hard | Effect |
| --- | --- | --- | --- | --- |
| `cadence` (s) | 2 | 1 | 1 | `think` runs only every cadence × 20 ticks (`:121`). Easy reacts half as often for everything: workers, building, defense and waves. |
| `workers` | 4 | 4 | 5 | Worker target (`:132-136`) |
| `first` (s) | 105 | 75 | 58 | First earliest wave (`:56`) |
| `interval` (s) | 38 | 28 | 24 | Earliest next wave after one is sent (`:359`) |
| `guard` | 3 | 3 | 4 | Reserve that stays home (`:341`) |
| `wave` | 5 | 7 | 10 | Units sent per wave (`:344, :350`) |

### 2.2 Economy

- **There are no resource bonuses at any difficulty.** `match.ts` never reads the difficulty. The computer issues normal `match.command` orders, which are validated like the player's, and it sees through its own fog (`match.view`, `match.ts:2073-2113`).
- **Worker target** (`computer.ts:131-133`): `workers + 1` for Undead, `+1` "advanced economy" (not Easy, hall 3 and tick ≥ 200 s), and `+2` for the `expansion` strategy (not Easy).
- **Farms:** Hard builds a farm when free population ≤ 3; Easy and Normal wait until it is ≤ 1 (`:246`).
- **Production depth:** Hard keeps up to 2 runs queued per production building; the others keep 1 (`:205`).
- **Tiers:** the computer upgrades the hall at every difficulty.
  - `savingForTier` holds while the hall is below 3, no upgrade runs and the next prerequisites are complete (`:137-140`).
  - While `savingForTier` holds, the computer trains **no army and starts no research** (`:175`, `:190`).
- **Blacksmith:** under progression it is second in the build list for every difficulty (`:249`). Line `:258` (not Easy, ≥ 100 s) matters only with progression off.
- **Research:** only Weapons L1 and Armor L1 (`:174-180`, `!includes(kind)`). Dwarves also get Fortress (`:181-185`). Difficulty does not change this.
- **Hero:** Vanguard (Pathfinder for `counter`) once the army is at least 8 and there are at least 4 workers (`:187-189`). The order fails silently below hall 3.
- **Headless result.** Hall L2 at 47 s and L3 at 111-140 s on every difficulty and seed I ran. Rush often never reaches L3. These are pinned observations of the current code, not design values.

### 2.3 Attack timing and thresholds

`maneuver`, `computer.ts:319-361`:

- **Earliest first wave = `first` + strategy modifier**:
  - The modifier is `rush` −15 s, `defensive` / `expansion` +20 s, otherwise 0 (`:55-56`).
  - Strategy = `seed % 5` (`:19`, `solo-runtime.ts:50`). Fixed starts (no seed) give `balanced`.
  - Resulting times in seconds:

    | Strategy | Easy | Normal | Hard |
    | --- | --- | --- | --- |
    | rush | 90 | 60 | 43 |
    | balanced / counter | 105 | 75 | 58 |
    | defensive / expansion | 125 | 95 | 78 |

  - Headless runs match these exactly. Easy rounds up to its 2-second cadence, for example 125 → 126.
- **Undead** may go 12 s early (`:342`).
- **A wave is sent only if** `reserve ≥ guard + 4` (`:343`). Reserve = army that is not attacking, not a scout and not a ship.
  - Guard: Dwarf +2, Undead −1 (`:341`).
- **Size:** `min(wave (+3 Undead) (+towers if ≥ 2), reserve − guard)` (`:344, :350`).
- **Tower check:** with 2 or more finished enemy towers within 12 tiles of the believed enemy base and no siege ready, the computer waits for `guard + wave + 2 × towers` (`:345-348`). Dwarves and tower cases put siege first (`:349`).
- **Next wave** no earlier than `tick + interval` (`:359`).
- Units sent stay in `attacking` until they die (`:320, :358`). **They are never retasked.**
- **Home defense** has priority over waves: any visible enemy non-worker within 7 tiles of home pulls every idle reserve unit more than 3 tiles from it onto it (`:330-338`).

### 2.4 Army composition and targeting

**Composition** (`trainArmy`, `computer.ts:203-235`)
- Barracks cycle: blade, blade, polearm (Human and Orc, `:30-34`). Range cycle: ranged, ranged, marksman.
- Ranged when ranged × 3 < army (×2 for Elf; ×4 when `counter` or Hard sees an enemy heavy).
- One heavy once the army is ≥ 8.
- Elf and Undead keep supports. Siege when Dwarf or ≥ 2 enemy towers.
- **Hard always plays "counter"**: polearms against a visible heavy, and the ranged ratio above (`:208-209, :224`).

**Targeting** (`:351-357`). The wave is an `advance` (attack-move) to the first of:
1. **A visible enemy worker.** Only with Hard or the `rush` strategy.
2. **A visible enemy headquarters.**
3. A control site (Control mode, or after 120 s when the strategy is not rush and sites exist).
4. **`enemyBase`**, the believed base.

`advance` auto-acquires enemies within `max(180 px, reach + 30)` (`match.ts:1534-1535`).

**`enemyBase`** (`computer.ts:59-74`)
- Fixed starts: the true enemy base.
- Random starts (any map with a seed): the walkable cell nearest the **standard** Ashford base of the other side (`ashfordMap(map.id).bases`), which is the fixed corner `(6.5, 11.5)` tiles for the human side.
- The comment says "Random starts must be scouted". But only Elf, or a naval landing, trains a scout (`:144-146`).

### 2.5 Why Normal never attacked on the expanded map

**Cause: target finding** (`computer.ts:59-74`, `:353-357`).

- Random starts are on by default (`match-settings.ts:51`). `Match.start` gives every solo match a random seed (`match.ts:177`). The player's base is then placed on a random site anywhere in the west 38% of the map (`map.ts:198-219`, `:235-244`).
- The computer's wave target is:
  - a **visible** HQ, because `view` drops what fog hides (`match.ts:2110`), and the computer has no memory of a seen base;
  - otherwise the fixed corner probe.
- Orc trains no scout, so in practice the target is the corner.
- The wave walks to the corner, auto-acquires nothing within 180 px, and idles there forever. Every later wave does the same.
- It attacks only if the player's base happens to be on or near the straight route to the corner.

**Not a threshold problem.** The first wave left at exactly its planned tick in every run, and the army grows into the hundreds.

**Not a pathing problem.** 70-75% of the computer army stands within 8 tiles of the probe at the end of the runs that never attacked.

**Evidence (headless runs).** Idle human side, Orc computer, progression on, default settings. Each row is one seed; `firstWave` is when the first wave left.

| Map / difficulty | Seed | Strategy | Player base (tiles) | Probe distance (tiles) | First wave | First hit on player | Army at end | Army near probe |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Expanded / Normal | none (fixed starts) | balanced | 6.5, 11.5 | 0 | 75 s | 153.8 s | n/a | n/a |
| Expanded / Normal | 23770 | balanced | 60.5, 27.5 | 56.3 | 75 s | **never (10 min)** | 161 | 114 |
| Expanded / Normal | 31689 | expansion | 57.5, 27.5 | 53.5 | 95 s | **never** | 209 | 118 |
| Expanded / Normal | 39608, 47527, 55446, 79203 | various | x 51-66 | 48-62 | on plan | **never** | about 160 | about 110 |
| Expanded / Normal | 7932, 15851, 63365, 71284 | various | x 60-66, y 24-27 | 55-62 | on plan | 82-121 s (base lies on the route) | n/a | n/a |
| Classic / Hard | 15851 | rush | 6.5, 12.5 | 1 | 43 s | 77 s, Defeat at 119 s | n/a | n/a |
| Classic / Hard | 7932 / 23770 | defensive / balanced | 8.5, 30.5 / 28.5, 6.5 | 19 / 23 | 78 / 58 s | **never (6 min)** | 109 / 143 | most |
| Classic / Normal | 7932 / 23770 | defensive / balanced | 19 / 23 tiles away | n/a | 95 / 75 s | **never** | 83 / 116 | 60 / 70 |
| Classic / Easy | 15851 | rush | probe distance 1 | n/a | 90 s | 124 s, Defeat at 183 s | n/a | n/a |

Expanded Normal: 6 of 10 seeds never attacked in 10 minutes. The live observation (`d73`: "495 trained, 487 survived", HQ undefended) fits this exactly. The live Hard Defeat at 1:41 on Classic fits a start next to the probe (compare seed 15851: hit at 77 s, Defeat at 119 s).

**Confidence: high** for the mechanism (code plus reproduction). Medium that it caused the specific live match, because the live seed is unknown.

**Unity classification.** This is a **Phaser defect, do not port**. The user's expectation (AI-128 gap 1) is that difficulty changes real pressure. Unity first-land has fixed seats and a scripted route to the real hall (`FirstMatchSimulation.cs:683-692`), so it does not have the defect today. It must not gain it when random starts and maps arrive (AI-117); see card AI-130h.

### 2.6 Repeatable scenario

**Headless** (the same classes as the solo worker). Save as `sim.ts` outside the repo and run:

```
node --disable-warning=ExperimentalWarning sim.ts <map> <difficulty> <seed|none> <minutes>
```

```ts
import { ComputerOpponent, computerStrategyFor } from 'file:///C:/projects/Ash%20and%20Iron/src/server/computer.ts'
import { Match, TICK_HZ } from 'file:///C:/projects/Ash%20and%20Iron/src/server/match.ts'
import { defaultMatchSettings } from 'file:///C:/projects/Ash%20and%20Iron/src/shared/match-settings.ts'
const [map, difficulty, seedArg, minutes] = process.argv.slice(2)
const match = Match.configured({ ...defaultMatchSettings(map as any), progression: true }, seedArg === 'none' ? undefined : Number(seedArg))
const ai = new ComputerOpponent('orc', match.map, difficulty as any, computerStrategyFor(match.map.seed))
let hit = -1
while (!match.result && match.tick < Number(minutes) * 60 * TICK_HZ) {
  ai.think(match); match.step()
  if (hit < 0 && match.snapshot(true).effects.some((e: any) => e.kind === 'hit' && e.faction === 'orc')) hit = match.tick
}
console.log(map, difficulty, match.map.seed, (ai as any).enemyBase, match.map.bases.human, hit / TICK_HZ, match.result)
```

Expected: `ashford-expanded normal 23770 10` prints hit `-0.05` (never), with the probe at about (208, 368) px against a player base at about (1936, 880) px. `ashford-expanded normal none 4` hits at about 153.8 s.

**Played** (for the playtester): `npm run dev`, Customize solo, Normal, Ashford Expanded, Match settings default (random starts on). Do not build. Expected: no attack. Turn random starts off and repeat: the first wave arrives at about 2:30.

### 2.7 Mapping onto Unity's scripted computer

**Unity today** (`FirstMatchSimulation.cs:11, :339, :793-819, :670-692`)
- Think runs every 20 ticks.
- One barracks, up to 3 blades, one Guard.
- At state tick ≥ 1600 (milestone 1601), once no raider lives, the two lowest-id idle blades raid.
- The route is fixed (x 24 → 9 on row 13). The raiders strike combat units within 3 cells, then the HQ once seen.
- Workers are never trained.

**Proposal: keep D7 as decided** (`ai-093-race-seat-decisions.md` D7, card AI-094). It is the right first cut. Its knobs are cadence 40/20/20, first-wave tick 2240/1600/1240, wave 2/2/3, blade target 3/3/4. Normal stays byte-identical because Normal equals today's constants. Additions from this reading:

1. **No economy bonus at any difficulty.** This is parity: Phaser has none (section 2.2). Record it in AI-094 so nobody adds a gold trickle for Hard.
2. **Hard prefers visible workers** (`computer.ts:351-352`). This is the fourth real difference Phaser players feel ("Hard goes for my peasants"). In Unity it maps to one branch in `RaidTarget` for Hard: when no combat unit is within 3 cells, also accept a visible worker before the HQ. Normal is unaffected, so it stays byte-identical. D7 lists only three knobs, so this **needs an Architect yes/no**. It is proposed as AI-130g, not slipped into AI-094.
3. **Wave interval** (28 s and so on): keep the D7 rule "next pair after both raiders die". The Unity army is too small for overlapping waves.
4. **Easy cadence 40** also halves the speed of Unity's home-defense response. That is Phaser-faithful (Easy reacts every 2 s), and AI-094's `difficulty_passive` fixture should pin it.

**Where Normal byte-identity becomes impossible**
- **(a) A computer that uses tiers.** Phaser's computer builds a Blacksmith and saves for the hall. While saving it trains no army (`computer.ts:137-140, :190`). Any Unity computer with that behaviour changes the Normal trace (barracks timing, blade count, raid tick 1601).
  - **Rule:** byte-identity holds only for a match **with progression off** (first-land, today's default).
  - A match with progression on gets a new, separately pinned "Normal (progression)" baseline.
- **(b) The first-land start (45/55/20, D-093-03) cannot pay for an L2 upgrade** (240/150/70) plus a Blacksmith (105 wood / 65 stone) in a meaningful time.
  - Progression should be enabled only together with the skirmish ruleset start (300/180/120, AI-105/AI-117).
  - Otherwise the Unity computer would stall in `savingForTier` and never raid. A Unity version of the same "never attacks" symptom.
- **(c) Gating the Range at L2 in first-land** would break the AI-081 Archer flows and fixtures. This is a further reason to keep first-land at progression off.

---

## 3. Proposed Unity cards

**Ordering principles**
- Every Simulation card is byte-identical for the default setup (Human, Normal, progression off).
- Every card carries its own fixture keys.
- There is one Simulation writer at a time, per the AI-093 D8 rule.

**Save state**
- All new state goes in **one optional, versioned block** on `MatchState`: `progression`, using the AI-080 `stats` and AI-093 `seats` pattern.
- A missing block means "off". That loads every existing save unchanged.

| ID | Kind | Scope | Fixtures (measurable) | Depends on |
| --- | --- | --- | --- | --- |
| **AI-130a** | Decision (Architect) | Amend AI-035 decision 2. The progression rules are a **ruleset flag**, off for first-land and on only with the skirmish ruleset (300/180/120). Confirm the block layout below, the tick-order rule (section 3.2), and yes/no on "Hard prefers workers". | A written decision and deviation entries: D-130-01 "Hall shows N/3", D-130-02 "Computer target is the real base" | none |
| **AI-130b** | Simulation | `progression` block: `version`, `enabled`, `hall[2]` (1-3), `hallJob[2]` (`left`, `total`), `research[2][6]` levels, `researchJobs` keyed by building id (`kind`, `left`, `total`). Add `FirstMatchProgression.Ensure(s)` (pure, never throws) and `HallLevel(s, team)`, which returns **3 when disabled**. No rule reads it yet. | `progression_default_identical`: all existing keys and the 258/1601/1954 milestones unchanged. `progression_ensure_repairs`: a missing block gives off; out-of-range values are clamped; an unknown version is reset to off. `progression_old_save_loads`: an AI-080-era save restores and equals the straight run. | AI-130a, AI-093 step 2 (`seats`), AI-105 (`settings`) |
| **AI-130c** | Simulation | Blacksmith building per race (Blacksmith / War Forge). Values: 105 wood, 65 stone, 150 ticks, 620 HP, armor 4, footprint `round(24 × 0.78) = 19`. Tier 1. Uses the existing `TryBuild`. | Build accepted and paid; wrong race refused; HP and footprint pinned. `smithy_default_identical`: the computer does not build it. | AI-130b |
| **AI-130d** | Simulation | Guard Tower per race (Guard Tower / Watch Tower). Values: 55 wood, 85 stone, 145 ticks, 460 HP, 20 damage, range 170, cooldown 20, tier 2. Static attacker with no pursuit. This is Unity's **first attacking structure**, so its targeting tie-break by id needs pinning. | Tower kills a Grunt standing still in range in N strikes (pinned); never moves; refused at hall 1 with "Requires Town Hall Level 2." | AI-130b, AI-130e |
| **AI-130e** | Simulation | Hall upgrade order: L1→2 needs Barracks + Blacksmith complete (240/150/70, 480 t); L2→3 needs Range + Tower (480/280/150, 880 t). Pay at start, one job, no cancel, keeps training, refused at 3 with no state change. Tier gates in `TryBuild` and in training (Range at L2, Tower at L2, hero at L3). Gates apply only when enabled. | `hall_upgrade_costs_ticks`: exact spend and completion tick. `hall_upgrade_refused_without_prereqs`: no spend; a foundation does not count. `hall_gate_texts`: exact strings "Requires Town Hall Level 2." and "Upgrade your Town Hall to level 3 to recruit a hero.". `hall_save_restore`: save at start, mid-job and the completion tick equals the straight run. `hall_disabled_level3`: with the block off, a Range is buildable at once. | AI-130b, AI-130c |
| **AI-130f** | Simulation | Research, in three slices. **f1:** Weapons, Armor, Vitality (melee-relevant). **f2:** Precision, Range (Archer and Tower). **f3:** Speed, which needs an integer movement accumulator; may be deferred. Cost `ceil(base/2) × 3^(L-1)`, integer time formula from 1.4, hall gate 1/2/2/3/3, one job per smithy, one kind per side, linear stacking, damage floor 1. Vitality adds +12 HP to living non-worker units at completion, in id order. | `research_table`: all 18 (f1+f2) cost/tick pairs from 1.4 pinned. `research_stacking`: Footman damage on a Grunt with Weapons 0..3 and Armor 0..3 pinned. `research_vitality_live_units`. `research_gate_texts`. `research_save_restore` mid-job. `research_same_kind_refused`. | AI-130c, AI-130e |
| **AI-130g** | Simulation | Difficulty extras, after AI-094: (1) Hard `RaidTarget` accepts a visible worker before the HQ (if AI-130a says yes); (2) no-economy-bonus guard. | `difficulty_hard_targets_workers`: with a Peasant and a Footman visible, Hard raiders hit the Peasant first and Normal does not. `difficulty_normal_identical` still green. `difficulty_no_bank_bonus`: the computer bank changes only by gathering and spending. | AI-094, AI-130a |
| **AI-130h** | Simulation | Computer target-finding guard, for when random starts or other maps arrive (AI-117). The computer raids the **real** enemy base location: the fixed seat today, otherwise a scout or the last seen HQ. Never Phaser's corner probe. | `computer_reaches_base_every_site`: for every start site of every map, a passive Hard run hits the player HQ before a pinned tick (Phaser fails 6/10 on Expanded). | AI-117 |
| **AI-130i** | Simulation | Computer uses tiers, progression on only: builds a Blacksmith, upgrades the hall when prerequisites are met, researches Weapons L1 and Armor L1, keeps raiding (no full army freeze; see 2.7a). | `computer_progression_baseline`: pinned ticks for L2, L3 and the first raid per difficulty (Phaser reference: L2 about 47 s, L3 about 111-140 s, first wave on plan). The progression-off traces are unchanged. | AI-130e, AI-130f, AI-094 |
| **AI-130j** | Runtime/UI | Hall Upgrade button and sheet (summary "Level 1 → 2 · 24s", cost, "Requires X (ready) · Y (missing)", shortage, Unlocks list, Confirm disabled with the reason visible). Selection line "Level N/3". Locked build, train and research buttons are disabled with an inline reason ("Requires Town Hall Level 2", "Requires Blacksmith", "Max level 5" / "Fully researched"). 48 dp targets and 14 px text. | Runtime fixture per string. At 412x915 and 360x640, all sheet text is visible without hover. No Simulation write except through `Issue`/`TryBuild`. | AI-130e, AI-130f, AI-125 (production sheet) |
| **AI-130k** | Runtime/UI | Heroes button gated at L3 ("Requires Town Hall Level 3"). Only when Unity has heroes. | Locked at L1 and L2, enabled at L3. | Unity hero card (HE-02 successor), AI-130e |

### 3.1 Determinism risks

- **Float in Phaser.** Speed is a float multiplier (`match.ts:1895`) and research time uses a float (`economy.ts:188-189`). Use integer formulas and pin the tables. Never use `float` in Simulation.
- **Iteration order.** Phaser completes hall upgrades and research inside the per-entity loop (`match.ts:1490`, `:1525-1526`). Whether a unit with a lower id gets a new bonus in the same tick depends on insertion order.
  - Unity must define a phase instead: **progression jobs complete in the production phase, before combat**, so a completed upgrade applies to every strike in the same tick.
  - This is a deliberate, recorded difference. It is the tick-order item for AI-130a.
- **Vitality on completion** changes `hp` on many units. Apply it in id order, before combat, and clamp nothing (Phaser adds +12 to both `hp` and `maxHp`).
- **Tower targeting** (AI-130d): the first static attacker. Its target choice needs an id tie-break, and its cooldown must be in the existing `cooldown` field.
- **Computer `savingForTier`** (AI-130i) changes the raid timing. Never enable it while progression is off.

### 3.2 Save-format risks

- **Use one optional block, `progression`, with a `version`.** A missing block means off. Do not add fields to `MatchUnit` for hall level or jobs: every unit would serialise them, and that breaks byte-identity of the default state JSON.
- **JsonUtility writes every field.** Adding the block changes the serialised default state even when it is off. Follow the AI-080 `stats` precedent for golden compares: they either exclude the block or regenerate once, with the reason recorded.
- **Research jobs are keyed by building id.** On restore, a job whose building no longer exists is dropped without a refund (Phaser loses it with the building).
- **Hall level survives HQ loss trivially,** because the match ends.

### 3.3 Open questions for the Architect (AI-130a)

1. Is progression a ruleset flag, off for first-land? I recommend yes.
2. Should completion happen in the production phase, before combat? I recommend yes.
3. Should Hard prefer workers? I recommend yes, as AI-130g.
4. Speed research: an integer accumulator now, or defer f3?

---

## Checkpoint

- **Assignment:** AI-130. **Status:** Done (spec).
- **Changed files:** `docs/team/ai-130-progression-difficulty-spec.md` only.
- **Work done:** full tier, unlock, research and locked-UI reference with file:line; the difficulty knob table; the root cause of "Normal never attacks" reproduced headlessly; a Unity mapping under D7; 11 ordered cards.
- **Tests run:** headless Phaser simulations: 10 seeds on Expanded Normal, 8 runs on Classic Easy/Normal/Hard, 1 fixed-start run. Research and structure tables computed from the `economy.ts` functions. No browser play, no live site.
- **Open issues:**
  - The AI-130a decisions.
  - The AI-128 gap 8 text should say L1-3.
  - The Phaser defects (corner probe, "Level N/5") are not for Unity to fix in `src/`; they are reported here only.
- **Exact next action:** the coordinator sends section 3.3 to the Game Architect as AI-130a, and corrects AI-128 gap 8 to "Town Hall L1-3" in the backlog.
