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

---

## AI-130a decisions

Owner: Game Architect (Opus). Date 2026-12-06. Branch `ai-004-first-unity-match` at `5f92099`. Decisions only: no code, backlog or checkpoint edits.

### Recommendation

1. **Progression is a ruleset flag that follows Phaser's own semantics.** The flag is `settings.progression`, a field of the AI-105 `MatchSettings` block. It mirrors Phaser `MatchSettings.progression`.
   - **Off** is the first-land default. Off is exactly Phaser `progression: false`: the hall counts as level 3, there is no hall upgrade, and research uses flat base time.
   - The Blacksmith, the Guard Tower and research exist **in both modes**, as they do in Phaser.
   - **On** turns on hall levels 1-3, tier gates and scaled research time. It is offered with the skirmish start of 300/180/120.
2. **State goes in a new versioned `progression` block** after `settings`. A missing block means "no progress". A missing `settings` block means "flag off". So every old save loads as "off, nothing researched".
3. **Tick order.** Jobs complete in a new progression phase. It runs after `tick++` and before the unit loop. Times and effects use integer tables. This is a recorded deviation from Phaser's per-entity order.
4. **Difficulty.**
   - "No economy bonus" is adopted as parity.
   - "Hard prefers visible workers" becomes the **fourth AI-094 knob**. AI-094 also takes the no-bonus fixture. AI-130g is retired into AI-094.
5. **The corner probe is not ported.** This is recorded as a bug fix, not parity (D-130-02). AI-130h is the guard and ships with AI-117.
6. **Hall label: "Level N/3".** This is confirmed and is a bug fix (D-130-01).
7. **Order.**
   - One Simulation writer runs serially, in parallel with the Runtime lock chain: AI-093 s2, s3, AI-094, AI-105, then AI-130b, c, e, d, f1, f2 and i.
   - AI-130j and k are Runtime cards. They queue after AI-104 and AI-106.
   - I recommend moving AI-093 step 2 and the Simulation part of AI-105 **out of the Runtime lock queue**. Since step 0 (`4b63046`), both are Simulation-only by their own scope.

### Evidence

- Read: this spec (sections 1-3), [AI-035](ai-035-hero-rule-decisions.md) decision 2 and P-2, [AI-093A](ai-093-race-seat-decisions.md) D2, D7 and D8, [AI-088](ai-088-match-setup-race-animations.md) (AI-094), [AI-102/AI-105](ai-102-save-slots-settings-decisions.md) D-105-04..06, [AI-080](ai-080-match-stats.md), and the [deviation register](deviation-register.md).
- Phaser code checked at HEAD:
  - `match.ts:1056-1067`: the hall upgrade is refused when progression is off.
  - `match.ts:1101-1118`: `startUpgrade`. Research runs with progression off: the tier is checked against `hallLevel()`, which is 3; the cost scales; the time is flat `rule.ticks`.
  - `match.ts:178`: `Match.start` forces progression on.
  - `match-settings.ts:25, 83-84`: optional boolean.
  - No client file reads `progression`, so Phaser has no toggle in its UI.
- Unity code checked at HEAD:
  - `Simulation/FirstMatchSimulation.cs:335-368`: the `Step` order. Think, `tick++`, then the unit loop, which includes combat. Then removals and `ProductionTick`, then fog and outcome.
  - `:11`: `RaidStartTick = 1600`.
  - `:670-681`: `RaidTarget`.
  - `FirstMatchRaces.cs:136`: `MaxHp(kind)` is per kind only.
  - `Simulation/FirstMatchState.cs` exists (AI-093 step 0, `4b63046`). The AI-093 step 1 race table is in (`8691f63`).
- Not run: no Unity batch run, no fixtures, no Phaser tests. Statements about future traces are predictions.

### D-130-01. Hall label "Level N/3" (bug fix)

- Unity shows the hall level as "Level N/3". Phaser's "N/5" comes from `MAX_UPGRADE_LEVEL` (`main.ts:717`) and is a display defect.
- Other counters keep their caps: research shows "Lv N/5", and Dwarf Fortress shows "1/1".
- When progression is off, Unity shows **no** hall level line. Phaser sends `hallLevel` only when progression is on (`match.ts:2098`).
- **Reopen when** Phaser's hall gains levels 4-5.

### D-130-02. The computer attacks the real base (bug fix, not parity)

- Unity does **not** port Phaser's `enemyBase` corner probe (`computer.ts:59-74`).
- Under random starts or new maps (AI-117), the computer's raid destination is the **start site of the player's headquarters**. This is a fact about the start, not live unit state.
  - It is the same knowledge Phaser's computer has on fixed starts.
  - It is the same "every cell known" pathing rule as AI-093 D4.
  - Raiders still acquire targets only through their own sight, and the HQ strike still needs `CanSee` (AI-027).
- **Rationale.** The user's goal (AI-128 gap 1) is that difficulty changes real pressure. Porting the probe would make Normal and Hard never attack on most random starts (6/10 Expanded seeds).
- A scout-then-attack model was considered. It would add a computer scout, memory of the last seen HQ, and a timeout path. It gives nothing the player can feel at Unity's army size.
- **Reopen when:**
  - AI-021 judges the raid as "omniscient". If so, switch to scout-first and pin a maximum delay.
  - Or Phaser fixes `computer.ts`. Then re-check that the two behaviours agree.

### D-130-03. Ruleset flag (amends AI-035 decision 2 and DV-2)

**Decision.**

```csharp
// MatchSettings (AI-105), added at version 1 before AI-105 lands, so no settings version bump:
public bool progression;   // false = Phaser progression:false (hall counts as 3, flat research time). Default false.
```

| Ruleset | `settings.progression` | Start bank (seat 0) | Hall | Blacksmith, Tower, research | Range |
| --- | --- | --- | --- | --- | --- |
| First-land default (`Defaults()`) | false | 45/55/20 | Counts as 3, no upgrade button | Available; research time is flat base ticks; all 5 levels allowed | Ungated (AI-081 unchanged) |
| Skirmish (tiers) | true | 300/180/120 | 1 → 3 by upgrade | Gated per section 1.3; research time scaled | Gated at hall 2 |

**Why the flag follows Phaser's semantics** (Blacksmith, Tower and research available when off) instead of hiding them behind the flag:
- This is what Phaser `progression: false`, `new Match()` and Practice do.
- First-land gains research and towers as soon as AI-130c/d/f land, without waiting for the tier chain or the UI for it.
- The default trace stays byte-identical: neither the computer nor any scripted line builds these.

**Reconciling with AI-035.**
- DV-2 ("skirmish hall constant 3") is amended. The hall is constant 3 **if and only if `settings.progression` is false**.
- The AI-039 (HE-02) fixture 5 still holds, because it runs with progression off.
- With progression on, the hero tier-3 gate applies (AI-130k).
- AI-035 P-2 recommended "no tiers until HE-08". The user's parity direction ([render reference](ai-128-live-reference-playtest.md)) supersedes that recommendation.

**Fit with AI-105.**
- `Supported("progression")` is **false** until AI-130j lands. The settings row shows "TOWN HALL TIERS · LATER", and `Resolve` forces the value to false. Add one Validate row: `progression` = true → "Town Hall tiers arrive in a later update."
- From AI-130j on, the row is a supported OFF/ON toggle. Switching it ON while `starting` equals the first-land default sets `starting` to 300/180/120. Switching it OFF while `starting` equals 300/180/120 restores 45/55/20. Custom values are never touched.
- No validation couples the flag to the bank. AI-130i must keep raiding at low banks, so a poor start cannot stall the computer.
- `SettingsOf(s)` carries the flag. PLAY AGAIN and the Resume card therefore keep it.
- The Resume card adds "· Tiers" when the flag is on.

**Rules that stay fixed.**
- The first-land default stays off. Normal byte-identity and the AI-081 Archer fixtures apply to the off ruleset only.
- Progression-on gets its own pinned baselines (D-130-07).
- D-105-01 (the computer's +30 gold) also applies to the skirmish start for now. See open question 2.

**Reopen when:**
- The C-PROG candidate (AI-131) passes AI-021. The user then decides whether "Play" defaults to the skirmish ruleset, which is Phaser's live default.
- Or AI-021 finds that first-land towers trivialise the 2-blade raid. Then gate the Tower behind the flag on first-land and record it as a deviation.

### D-130-04. The `progression` save block

```csharp
[Serializable] public sealed class ResearchJob { public int building; public string kind; public int left, total; }
[Serializable] public sealed class MatchProgression
{
    public int version;                        // FirstMatchProgression.Version = 1; 0 = missing (pre-AI-130b save)
    public int[] hall = { 1, 1 };              // by team, 1..3. Stored even when off; HallLevel() returns 3 when settings.progression is false
    public int[] hallLeft = { 0, 0 };          // by team; 0 = no hall job
    public int[] hallTotal = { 0, 0 };         // by team; the job length, kept for the "Upgrading NN%" line
    public int[] research = new int[12];       // [team * 6 + kind], 0..5; kind order weapons, armor, precision, vitality, range, speed (economy.ts:41-47)
    public List<ResearchJob> jobs = new List<ResearchJob>(); // ordered by building id; kind is the lower-case Phaser id
}
// MatchState, after settings:  public MatchProgression progression = new MatchProgression(); // AI-130b
```

- **Flat arrays, no jagged arrays.** JsonUtility cannot serialise `int[][]`. Kind ids are strings, not enums, following AI-093 D2. Fortress gets no slot, because Unity has no Dwarf. It would come as version 2.
- **No field is added to `MatchUnit`** (spec 3.2).

**`FirstMatchProgression.Ensure(s)`** is pure and never throws. It runs in `NewMatch`, at the top of `Step` next to the other `Ensure` calls, and inside every reader.

| Case | Result |
| --- | --- |
| `version` 0 (missing), flag off | Version 1, halls 1, no jobs, research 0. This is every old save: no `settings` gives `Defaults()`, so the flag is off and the hall counts as 3. |
| `version` 0 (missing), flag on | Damaged, because a flag-on save is always written with the block. Same repair as the last row: reset, and `settings.progression` set to false. **A missing block always reads as off.** |
| Version 1 with well-formed fields | Kept unchanged |
| Array null or the wrong length | That field is reset to its default |
| `hall` outside 1..3 | Clamped |
| `research` outside 0..5 | Clamped |
| `hallLeft` outside 0..`hallTotal`, or `hallTotal` ≤ 0 while `hallLeft` > 0 | That team's job is dropped. No refund. |
| A job whose building is missing, not Ready or of the wrong role; an unknown `kind`; `left` outside 1..`total`; a duplicate building; or the same kind twice for one team | The job is dropped. No refund (Phaser loses a job with its building). |
| `version` greater than 1 (from a newer build) | Treated as damaged: reset to the version-0 result, **and** `settings.progression` is set to false, so the match keeps playing without locking anything. The repair is logged in the notice. |

- **The flag and the block are separate on purpose.** The flag is the ruleset (`settings`), and the block is progress. Research progress exists even when the flag is off. There is one reader for each: `Enabled(s) = SettingsOf(s).progression` and `HallLevel(s, team) = Enabled(s) ? progression.hall[team] : 3`.
- **Default JSON changes, following the AI-080, AI-093 and AI-105 precedent.** `MatchSaveStore` and `revision = 1` do not change. JsonUtility writes the block even when it is empty. The rule for golden compares:
  - `ToJson(NewMatch())` with the `"progression":{…}` member removed equals the golden JSON from the parent commit.
  - The removed member equals one literal string pinned in `progression_default_identical`.
  - No golden is regenerated without that literal.
- An older build ignores the key. That is the same accepted forward compatibility as AI-080.
- **Reopen when:** Fortress or Dwarf arrives (version 2), or online authority needs a Phaser-shaped checkpoint (per-entity `level`, `upgradeJob`).

### D-130-05. Tick order and integer tables

**New phase in `Step`.** `FirstMatchProgression.Tick(s)` goes immediately after `s.tick++` and before the unit loop.

1. **Hall jobs, team 0 then team 1.**
   - `hallLeft--`. At 0: `hall++`, `hallTotal = 0`, and a notice for the player seat.
   - Skip the job if the team's headquarters is dead. The match is ending anyway.
2. **Research jobs, in ascending building id.**
   - Drop the job if its building is gone or not Ready.
   - Otherwise `left--`. At 0: the level goes up by 1 and the job is removed.
   - Vitality at completion adds +12 to `hp` of every living unit of that team except workers and scouts, in ascending unit id. Maximum HP is derived (below), so there is no clamp.

**Timing.**
- An order accepted between steps at state tick `t` completes in the step that produces tick `t + total`.
- The new level applies to every strike in that same step, and to every order issued afterwards.
- `hall_upgrade_costs_ticks` and `research_save_restore` pin the exact completion ticks.

**Integers only.**
- **Cost:** `((base + 1) / 2) * 3^(L-1)` for each resource.
- **Time with the flag on:** `(baseTicks * (100 + 35 * (L - 1)) + 99) / 100`.
- **Time with the flag off:** `baseTicks`. This is Phaser `rule.ticks` (`match.ts:1115`).
- The fixture pins all 30 cost and tick pairs from section 1.4, plus the flat-time row.

**Effects.** Each effect is read through one function per stat that takes the state and the unit:
- `Damage`: +2 × Weapons for every attacker, +2 × Precision for ranged units.
- `Armor`: +1 × Armor for non-workers.
- `MaxHp(s, u)`: the table value + 12 × Vitality for units that are not workers or scouts.
- `Range`: +12 × Range for ranged units and towers.
- Damage still floors at 1.
- The Runtime HP bar must call `MaxHp(s, u)`. That one Runtime line goes into AI-130j.

**Rationale.** Phaser completes jobs inside its per-entity loop, so whether a unit gets the bonus in the completion tick depends on insertion order. A fixed phase is deterministic, easy to pin, and costs nothing when no job runs.

**Recorded deviation D-130-05a in the register:** completion phase order.

**Speed research (spec open question 4): deferred.**
- f3 is not scheduled. The Speed button is drawn disabled with the reason "Arrives in a later update."
- Unity has one combat pace and no per-unit speed (AI-093 D3), so +5% needs an integer sub-step movement accumulator first.
- The `research` array keeps the speed slot, so adding f3 later does not change the save shape.
- **Recorded deviation D-130-05b.**
- **Reopen when** per-unit or per-race move speed lands.

### D-130-06. Difficulty

**No economy bonus at any difficulty: parity, adopted.**
- The computer's bank changes only through gathering, spending and refunds.
- AI-094 gets the fixture `difficulty_no_bank_bonus`: in passive runs on Easy, Normal and Hard, every change to `bank[3..5]` matches a gather delivery, a spend or a refund on the same tick.
- Nobody may add a gold trickle or a cost discount for any difficulty without a new Architect decision.

**"Hard prefers visible workers": yes, as the fourth AI-094 knob.**
- `RaidTarget` with `WorkerPreference(s) = true` (Hard only) picks targets in this order:
  1. A combat unit within 3 cells (unchanged).
  2. Otherwise, the nearest **worker** the raider can see (`CanSee`, live sight), with ties going to the lower id. This applies at any route stage.
  3. Otherwise, the HQ, under the existing rule.
- Easy and Normal skip step 2, so Normal stays byte-identical.
- AI-094 has not started, so folding the knob in costs one branch and no extra evidence run. The D8 Hard smoke run covers it. **AI-130g is retired into AI-094.**
- Fixture `difficulty_hard_targets_workers` (from AI-130g): with a Peasant and no combat unit within 3 cells, a Hard raider strikes the Peasant, and a Normal raider walks on.
- **Reopen when** AI-021 finds Hard worker-sniping unfair at Unity's army size.

**Knob mapping onto Unity's scripted computer.** This adds the fourth knob to D7 and changes nothing else.

| Phaser knob (`computer.ts:12-16`) | Easy / Normal / Hard (Phaser) | Unity | Status |
| --- | --- | --- | --- |
| `cadence` | 2 / 1 / 1 s | Think every 40 / 20 / 20 ticks. This also halves Easy's home-defence response, which is Phaser-faithful. | D7 |
| `first` | 105 / 75 / 58 s (2100 / 1500 / 1160 ticks) | `RaidStartTick` 2240 / **1600** / 1240. Normal's first raid departs at milestone 1601 (80.05 s), which is 5 s after Phaser's 75 s departure. | D7. The 5 s gap is kept so that Normal stays byte-identical (D-130-06 in the register). |
| `wave` | 5 / 7 / 10 | 2 / 2 / 3 raiders | D7, scaled to Unity's army of 3-4 blades |
| `guard` | 3 / 3 / 4 | Blade target (guard + wave) 3 / 3 / 4 | D7 |
| `interval` | 38 / 28 / 24 s | Not adopted. The next pair goes once both raiders are dead (AI-009). | D7 |
| `workers` | 4 / 4 / 5 | Not adopted. The Unity computer trains no workers. | Deferred to a computer-economy card (AI-093 D7) |
| Hard worker target (`:351-352`) | Hard only | `WorkerPreference` Hard only | **New, AI-094** |
| Hard farms at ≤ 3 free pop, production depth 2, "counter" mix | Hard only | Not modelled. The computer builds no Farm and no Range (D-093-02). | Deferred with AI-091 and computer economy |
| Economy bonus | none | none | Parity, fixture in AI-094 |

- **Reopen the whole mapping when** AI-091 (computer ranged units) or a computer-economy card lands, or when AI-021 rules on difficulty feel on C-RACE.

### D-130-07. Baselines and evidence

- **Flag off: byte-identical.** Every existing key, `AI027_ORC_MILESTONES`, `AI083_PASSIVE`, `AI080_STATS` and the AI-081 Archer fixtures stay unchanged for every AI-130 card. Each card proves this in its own report.
- **Flag on: a new pinned line.** AI-130i prints `AI130_PROGRESSION_BASELINE` for Easy, Normal and Hard passive runs on the skirmish start. It records the computer's hall L2 tick, hall L3 tick, Weapons L1 tick, Armor L1 tick, first raid tick and passive outcome tick.
- **Pre-declared gates for that line, set before any run:**
  - The first raid departs no later than the D7 first-wave tick + 400 on every difficulty. This is the no-freeze rule: tiers must not delay the raid by more than 20 s.
  - The computer reaches hall L2 on every difficulty.
  - The passive player loses on Normal and Hard before tick 6000.
  - If any gate fails, it is returned to the Architect with traces. Do not retune stats.

### D-130-08. Card order, owners and locks

**Simulation chain.** One writer at a time on `FirstMatchSimulation.cs`, `FirstMatchTroops.cs`, `FirstMatchRaces.cs` and the verifier (AI-093 D8). Each card works in a staging worktree and merges after review, in parallel with the Runtime chain.

| # | Card | Model / effort | Lock | Depends on | Acceptance additions to the spec |
| --- | --- | --- | --- | --- | --- |
| 1 | AI-093 s2 | Opus / high | **Simulation-only** since `4b63046`; recommend moving it out of the Runtime queue | s1 (done) | As in AI-093A |
| 2 | AI-093 s3 | Opus / medium | Simulation-only | s2 | As in AI-093A |
| 3 | AI-094 | Sonnet / medium | Simulation-only | s3 | D7, plus `WorkerPreference`, `difficulty_hard_targets_workers`, `difficulty_no_bank_bonus`, and the mutation "Normal gets worker preference", which `difficulty_normal_identical` must catch |
| 4 | AI-105 (Simulation part) | Sonnet / medium | Simulation-only. The `Start(setup, settings)` signature in `Runtime/FirstMatchSetup.cs` moves to AI-106. | s2 | As in AI-102, plus the `progression` bool, its Validate row and `Resolve` forcing false |
| 5 | AI-130b | Opus / high (save format) | Simulation-only | AI-105 | Spec fixtures plus D-130-04 Ensure rows. Mutation: a missing block with the flag on keeps the flag on (it must turn off). |
| 6 | AI-130c | Sonnet / medium | Simulation-only | AI-130b | Blacksmith (Human) / War Forge (Orc) (`protocol.ts:48, :53`): one race-table row per race; buildable with the flag off. |
| 7 | AI-130e | Opus / high | Simulation-only | AI-130c | Spec fixtures for L1→L2. The L2→L3 prerequisite check (Range and Tower complete) is by role; its completion fixture moves to AI-130d. |
| 8 | AI-130d | Opus / medium (first static attacker) | Simulation-only | AI-130e | Spec fixtures plus the L2→L3 completion fixture and `tower_target_tiebreak` (nearest, then lower id). Buildable with the flag off. |
| 9 | AI-130f1 | Opus / high | Simulation-only | AI-130c, e | Weapons, Armor, Vitality; D-130-05 phase; `research_flat_time_off`; Vitality in id order |
| 10 | AI-130f2 | Sonnet / medium | Simulation-only | f1, d | Precision, Range (Archer, Spearman, Tower) |
| 11 | AI-130i | Opus / high | Simulation-only | f1, AI-094 | D-130-07 baseline and gates. Runs only when the flag is on. |
| — | AI-130f3 | — | — | — | Deferred (D-130-05b) |
| — | AI-130g | — | — | — | Retired into AI-094 |
| later | AI-130h | Opus / medium | Simulation-only | AI-117 | Spec fixture. The target is the start site of the player's HQ (D-130-02). |

**Runtime chain** (the existing lock, unchanged at the head): AI-092, AI-127, AI-110, then the AI-093 s4 lock-window commit together with the AI-092 one-line flip to `NewMatch(setup)` once s2 and s3 have merged, then AI-102a/b, AI-104, then:

| # | Card | Model / effort | Lock | Depends on |
| --- | --- | --- | --- | --- |
| R1 | AI-106 (settings screen, with the `Start(setup, settings)` signature) | Sonnet / medium | Runtime | AI-105, AI-104 |
| R2 | AI-130j | Sonnet / high | Runtime | AI-130e, f1, AI-125 (production sheet), AI-106 (it turns the tiers row to supported) |
| R3 | AI-130k | Sonnet / low | Runtime | AI-039 (heroes), AI-130e |

- AI-130j may ship research buttons for first-land (flag off) before the tier UI, if AI-125 lands first.
- **AI-131, C-PROG candidate (new ID).**
  - Owners: Game Coder (freeze), Game Playtester, AI-021, AI-020.
  - Depends on: AI-130i, j, f2.
  - Contents: 3 Human skirmish matches with tiers on, on Normal, plus 1 on Hard.
  - Record the player's and the computer's hall L2 and L3 ticks, the research done, the first raid tick and the outcome.
  - **Gameplay gate (AI-021):** the tier chain is readable and Hard pressure is felt. Blocker owner: RTS Gameplay Expert. Evidence: the run logs. Retest: the same runs.
  - **Visual gate (AI-020):** the hall sheet and the locked build, train and research buttons at 412x915 and 360x640, with all reason text readable without hover. Blocker owner: Art Director. Evidence: 4 captures. Retest: the same captures.

### Open questions

1. **Product (user):** should "Play" default to the skirmish ruleset (tiers on, 300/180/120) once AI-131 passes? That is Phaser's live default. My recommendation is yes, after AI-131.
2. **Balance:** should the skirmish start keep D-105-01 (computer +30 gold)? Phaser gives both sides the same bank. Decide with the AI-130i baseline. If the computer reaches L2 later than the player's scripted line, drop the +30.
3. **Scope:** Stables and Harbor (L3 unlocks), tower upgrades L2-5 and walls have no card. They are missing features tracked in the parity matrix, not deviations. Card them after AI-131.
4. **Business:** tiers and research are gameplay. They must never be sold, sped up for money or skipped for money. No game-marketing pass is needed. Content cost: Blacksmith and Tower art for 2 races, plus 6 research icons and 1 hall-upgrade icon (AI-013 scope; placeholders are allowed until AI-131).

### Checkpoint

### AI-130a / Game Architect
- Status: Done
- Completed: D-130-01..08 decided: hall label, corner probe, the ruleset flag with the AI-035 and AI-105 fit, the save block, tick order and integer tables, difficulty (no bonus, a fourth knob, the knob map), baselines, and card order with models and locks. AI-131 (C-PROG) allocated.
- Decisions and files changed: this section in `docs/team/ai-130-progression-difficulty-spec.md`. Rows D-130-01, -02, -03, -03b, -05a, -05b, -06 and the amended DV-2 row in `docs/team/deviation-register.md`.
- Validation and results: doc and code reading only (listed under Evidence). No Unity run, no tests.
- Remaining work or blockers: the coordinator updates the backlog. That means retiring AI-130g into AI-094, adding AI-131, adding the `progression` bool to the AI-105 brief, and deciding whether to move AI-093 s2 and the AI-105 Simulation part off the Runtime lock queue. Open questions 1-2 are for the user and AI-130i.
- Recommended effort for next assignment: AI-093 s2 Opus / high.
- Exact next action: the coordinator moves AI-093 step 2 to the Simulation chain and dispatches the Game Coder (Opus, high) on it in a new staging worktree from HEAD, using the AI-093A step 2 brief as written. In the same round, the coordinator appends the D-130-06 knob and fixtures to the AI-094 brief and the `progression` bool to the AI-105 brief.

---

## D-094 reach ruling

Owner: Game Architect (Opus). Date 2026-12-06. HEAD `311a6d1`. Input: [AI-094 finding](ai-094-difficulty.md#finding-for-game-architect-worker-preference-vs-orc-grunts). Decision only, no code.

### Recommendation

- **It is a parity bug.** It comes from cell quantization: Unity places units on whole cells, while Phaser positions are continuous.
- **The fix is one integer rule in `FirstMatchCombat.InReach`.** For an attacker with range > 0, an orthogonally adjacent cell is always in reach.
- Grunt and Peasant stats stay as they are.
- The fix lands as the **first, separate commit of AI-127a**. Only `AI094_HARD` and the AI-094 Grunt reject fixture may change. Every other pinned line must stay byte-identical.

### Evidence (code read at HEAD; nothing run)

**Phaser**
- `match.ts:1903-1905` `fight` strikes when `squaredDistance ≤ (attackRange + target.radius)²`. That is center-to-center, in continuous px.
- `match.ts:1579` A pursuer is steered to `attackRange + target.radius − 4` from the target.
- For a Grunt against a worker, `units.ts:25, :47` give 23 + 8 = 31. The Grunt stands at 27 px, which is inside both 31 px and the collision sum of 9 + 8 = 17. **So Phaser Grunts can strike workers.**

**Unity**
- `FirstMatchCombat.InReach` compares `(dx² + dy²) × 32²` with `(range + radius)²`. With units on whole cells, the nearest legal position to a target is 32 units away.
- Any pair whose range + radius < 32 therefore can never strike.
- `AutoTarget` (`FirstMatchSimulation.cs:735`) does include workers. Only the reach check blocks the strike.

**Pairs affected today.** Only blade range 23 (Grunt) against radius-8 units: Peasant, Peon and Scout, giving 31. The Footman (24 + 8 = 32) is exactly at the limit. AI-138a plans Scout radius 7, and with that, Footman against Scout (24 + 7 = 31) would break too. Diagonal neighbours (45.25 units) are unaffected by this rule.

### D-094-01. Melee reach floor of one cell

```csharp
// FirstMatchCombat.InReach, after `if (range <= 0) return false;`
long reach = Math.Max(range + Radius(targetKind), UnitsPerCell);   // D-094-01: an orthogonal neighbour is always in reach
```

| Option | Verdict |
| --- | --- |
| **Reach floor of `UnitsPerCell` (chosen)** | Restores what Phaser allows: it can always close to `reach − 4` px. It is one line, integer-only, and needs no stat change. It changes no pair whose reach is already ≥ 32. It also covers AI-138a (Scout radius 7). |
| Grunt range 24 | Rejected. It breaks the Phaser Orc row (`units.ts:47`), `races_orc_rows` and `races_table_matches_legacy`, and erases the deliberate race difference. |
| Peasant/Peon radius 9 | Rejected. It breaks the Phaser radius and moves `Separation` ranking and placement clearance for every worker. |

**Consequences for AI-094 code**
- `CanEverStrike` stays as a general guard. After the fix it is true for every melee attacker against a unit on open ground.
- The pinned Grunt-against-Peasant **reject** fixture is flipped into `reach_floor_grunt_hits_peasant`.
- The Hard worker preference becomes active for an Orc computer, as AI-130a D-130-06 intended.

**Deviation.** This is recorded as D-094-01 in the register. It is a quantization rule that restores parity, not a balance change.

**Reopen when** Unity moves to sub-cell or continuous positions (AI-137 successor or AI-031). The floor then goes, and the Phaser formula applies directly.

### Pinned lines

**May change, and must be explained by a Grunt striking a radius-8 unit:**
- `AI094_HARD`, because the Orc-computer Hard worker preference becomes active. Re-pin it, and record the old and new values in the report.
- The AI-094 Grunt-against-Peasant reject fixture, which flips (see above).

**Must stay byte-identical:**
- Every other key.
- `AI027_ORC_MILESTONES`, with the 260/1601/1954 milestones.
- `AI083_PASSIVE` (Defeat at 3742).
- Both `AI080` lines.
- `AI093_STATE_MOVE`, `races_default_identity`, `AI093_ORC_PLAYER_PASSIVE` and `AI093_HUMAN_COMPUTER`.
- `AI094_EASY` and `AI094_HARD_HUMAN_COMPUTER`.

Prediction: in these lines, Normal raiders target only through `RaidTarget`, which picks combat units or the HQ. Player workers never stand next to an idle or Guard Grunt.

**If any of those lines changes:** stop. Return to the Architect with the first diverging tick and the strike that caused it. Do not tune stats.

**AI-084 and AI-096:** if the default lines are identical, AI-093 D8 means the AI-082 11-run sign-off is not invalidated. The C-RACE Hard smoke run covers the new Hard behaviour.

### Fixtures (in the AI-127a commit 1)

- `reach_floor_grunt_hits_peasant`: a Grunt orthogonally adjacent to a Peasant strikes on its first ready tick. Damage is 15 − 0 = 15. Repeat for a Grunt against a Peon (mirror) and a Grunt against a Scout.
- `reach_floor_diagonal_unchanged`: a Grunt diagonally adjacent to a Peasant does not strike.
- `reach_floor_no_change_at_32`: a table of every existing attacker against every target kind. For every pair whose range + radius ≥ 32 and every distance from 0 to 6 cells, `InReach` is the same as the pre-fix formula. Generate the table on the parent commit and paste it in.
- `difficulty_hard_orc_targets_peasant`: in a Hard Orc-computer passive run, a raider strikes a Peasant before the HQ.
- **Mutations:**
  - The floor is applied to range-0 kinds, so workers would strike. `InReach` must stay false, caught by a new row in the table fixture.
  - The floor is 45, so diagonals would count. Caught by `reach_floor_diagonal_unchanged`.

### Card and order

- **Home: AI-127a.** It is next on the Simulation chain and already owns target and reach rules.
- **Commit 1:** D-094-01 with the fixtures above and the `AI094_HARD` re-pin.
- **Commit 2:** the building-attack work. Structures have radius ≥ 21, so the floor never binds for them, but the two commits keep the trace evidence separate.
- **Model and effort:** as AI-127a.
- AI-138a (Scout radius 7) follows and relies on the floor. Its "check whether any pinned trace changes" now has to show that Footman against Scout still strikes.

### Checkpoint

### AI-094 reach ruling / Game Architect
- Status: Done
- Completed: ruled D-094-01. It is a parity bug from quantization, fixed with a one-cell reach floor in `InReach`. Named the lines that may change and the lines that must not, the fixtures and mutations, and the home in AI-127a commit 1.
- Decisions and files changed: this section, plus the D-094-01 row in `deviation-register.md`.
- Validation and results: read Phaser `match.ts:1579, 1903-1905` and `units.ts:25, 37, 47`, and Unity `FirstMatchCombat.InReach`, `AutoTarget`, `CanEverStrike` and `RaidTarget`. Nothing run.
- Remaining work or blockers: the coordinator appends this to the AI-127a brief before dispatch, or as a follow-up if AI-127a is already dispatched.
- Recommended effort for next assignment: AI-127a at its planned effort. This adds about 1 line plus 4 fixtures.
- Exact next action: the coordinator adds "commit 1 = D-094-01" (this section) to the AI-127a brief and dispatches AI-127a.
