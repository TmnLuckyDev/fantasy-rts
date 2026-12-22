# AI-353b-design: computer last-seen memory (design only)

Role: Game Architect. Design only: no code, no Unity run. Date 2026-12-22. Offline sim only; the computer is not in Quantum and must not be.

## Recommendation

Give the skirmish computer a **sector memory of the player's army**, not a per-unit memory.

- The map is cut into coarse sectors, 6x6 cells each (first-land 36x26 gives 6x5 = 30 sectors).
- Each sector stores the last seen defence strength, the tick it was last seen, and a count of seen player structures.
- Memory is written only from what the computer sees live now. It never reads the player's fog, so it never cheats.
- Waves, target choice and scouting read an aged value: `remembered = strength * max(0, MemoryTicks - age) / MemoryTicks`, integer math.
- Persist it in one new optional save section that is hashed only when non-empty.

This keeps AI-350 gating, AI-352 retreat and AI-363 unchanged in shape. `SeenDefence` is replaced by "live sight plus decayed memory", and the timer fallback (`HoldTicks`) stays.

## Verified facts

- The computer does **not** cheat on strength.
  - `TeamSees` (`FirstMatchSimulation.cs:1326`) routes a computer seat to `FirstMatchVisibility.Sees`: live sight, a pure function of state.
  - A human seat reads persisted fog (`humanVisibility`, or `fog1` in AI-222 two-seat mode).
  - `SeenDefence` (`FirstMatchComputer.cs`, AI-350) sums `Strength` (hp x damage) of live-seen enemy combat units and Ready towers. Its own comment says "no memory, no bonus".
- Two spots still use full knowledge: `SiteFree` (placement) and the `Scout` helper for Elf, Dwarf and Undead. That helper walks to the player's public start cell. Both are outside this design.
- The computer's `Maneuver` always raids `terrain.Base(PlayerTeam)`. There is no target choice today.
- State available on the Hall is exhausted:
  - `work` is nextAssault.
  - `cargo` is the recruit count.
  - `cargoType` is the strategy.
  - `movement` is the wave departure strength (AI-352).
  - `queued` is the training queue.
  Memory of 30+ sectors does not fit in the Hall. A new section is needed.
- Save and hash pattern to copy: `MatchTwoSeats` (AI-222).
  - `MatchState` gets an optional versioned section with default version 0, and JsonUtility leaves it default in old saves.
  - `MatchHash` adds it **only when active** (`if (Human1(s)) ...`), so every earlier hash is unchanged.
  - Every other section (rally, corpses and so on) hashes its version unconditionally, so do not copy that pattern.
- `MatchSaveStore.IsValid` checks only core fields and `MapSaveValid`. A new section needs its own length check there.
- Public consts of `FirstMatchComputer` are exported to `rules-export.json`. Keep the new consts **private**, as AI-352 did.

## Design

### 1. What to remember

Per area, not per unit. A per-unit table needs ids, hits iteration order, and grows toward 100 vs 100. A sector grid is fixed size.

Section `MatchComputerMemory`, stored as flat `int[]` with stride 3 per sector, in sector index order:

| Field | Meaning |
|---|---|
| `defence` | last seen sum of `Strength` of player combat units and Ready towers in the sector, clamped to 2^30 |
| `seenAt` | tick of the last sight of that sector, 0 = never |
| `structures` | last seen count of player non-wall buildings, which gives soft targets |

- Also `scoutId`, an int (0 = none), for card 353e.
- Update, at each computer think and only for the skirmish ruleset:
  1. Sectors the computer sees now are **overwritten**, including with 0 defence when it sees the sector empty. This is how "they left" is learned.
  2. Unseen sectors keep their stored value.
  3. A sector counts as seen when a computer unit or building has it in sight. Reuse the `Sees` call with a probe unit at the sector centre, as `FirstMatchCorpses.Sees` does. About 30 sectors at 20 Hz is cheap.
- Binning is `(y / 6) * sectorsPerRow + x / 6`. Sums are commutative, so unit iteration order cannot change a result.
- Decay is **on read**, never written back, so stored ints change only on sight. This keeps the hash stable and makes the stored form simple to verify.

### 2. How memory feeds decisions

- **Wave gating (353c).**
  - `SeenDefence` becomes `RememberedDefence = sum over sectors of (seen now ? live : aged stored)`.
  - Everything else in the AI-350 gate stays: `mine * 100 <= defence * Margin` holds the wave, until `NextAssault + HoldTicks`.
  - Effect: when the player army walks out of sight, a wave no longer launches immediately because the seen defence dropped to 0. It waits on the aged memory until the memory fades, or until the HoldTicks fallback.
- **Target choice (353d).**
  - Today the raid target is always the player base.
  - New rule: among sectors with `structures > 0`, pick the lowest aged `defence`, ties by lower sector index.
  - Use it as the raid target only if its aged defence is at most `SoftPercent` of the base sector's. Otherwise keep the base.
  - Siege and tower logic stays on the base, so towers still hold the wave.
- **Scouting (353e).**
  - Trigger: the wave is within `ScoutLeadTicks` of due, and the stalest sector on the base approach is older than `StaleTicks`.
  - Send one idle reserve unit, the lowest id of the cheapest role, by plain `Move` to that sector centre.
  - Record its id in `scoutId`. It returns to the rally cell when it arrives or after a timeout, and is a reserve again.
  - The Elf, Dwarf and Undead `Scout` helper is left alone.

### 3. Difficulty knobs

All values are proposals. Ticks are 20 Hz. 353f tunes them with the fixtures below.

| Knob | Easy | Normal | Hard |
|---|---|---|---|
| `MemoryTicks` (full decay) | 600 (30 s) | 1800 (90 s) | 3600 (3 min) |
| Soft-target choice | off | on, `SoftPercent` 60 | on, `SoftPercent` 75 |
| `ScoutEvery`, minimum gap between scouts | never | 2400 | 1200 |
| `StaleTicks` | n/a | 1200 | 800 |

Easy gets memory by the same code with a short `MemoryTicks`, so it behaves as today plus a little. No difficulty gets information the player's fog hides.

### 4. Save format decision

New optional section, the smallest safe shape:

```
public MatchComputerMemory computerMemory = new MatchComputerMemory(); // AI-353b: version 0 = empty
[Serializable] class MatchComputerMemory { int version; int[] sectors = new int[0]; int scoutId; }
```

- Default: version 0 and empty arrays. Old saves have no key, and JsonUtility leaves the default, so they load unchanged.
- The version becomes 1 **lazily**, on the first non-zero write. A skirmish match where the computer never sees a player unit therefore stays at version 0.
- `MatchHash`: add `if (m.version != 0) { Add(version); Ints(sectors); Add(scoutId); }`, placed after the twoSeats block.
  - The hash of every match with an empty memory is bit-identical to today.
  - `first-land` and AI-009 never write memory (ruleset gate), so they are unchanged.
- `IsValid`: when version != 0, require `sectors.Length` to be a multiple of 3 and equal to 3 x the sector count of the saved map, and all values >= 0. Otherwise treat the section as invalid, as `MapSaveValid` does for map data.
- **Expected pin movement (state this, do not hide it).** Skirmish fixtures where the computer sees player units will gain a non-zero section. Their state hashes change once, in card 353c, which is when records start. 353b alone moves nothing.
- Do not store memory in Hall fields or encode it into existing int fields.

### 5. Determinism

- Integer only: no float, no time, no random. Decay is `stored * (MemoryTicks - age) / MemoryTicks` in `long`.
- Fixed array and index order. The only collections walked are `s.units` and `s.buildings`, in list order, and only to add into a sector slot (commutative). Tie-breaks are always the lower sector index.
- No `Dictionary` or `HashSet` iteration in rules.
- Scout choice is the lowest unit id.
- The computer thinks at the existing cadence; memory writes happen inside `Think`, never in presentation.
- Presentation and Runtime never read or write the section, except save and load.
- Proof gate in 353f: two runs give equal hash at tick N, and a save at tick N/2 then load then run to N gives the same hash.

### 6. Campaign reuse

Yes. The memory is a plain per-seat state with a pure read API (`Remembered(s, sector)`, `StalestSector`, `WeakestStructureSector`). It has no skirmish-specific content.

- A scripted campaign enemy can use it as skirmish does: the script asks "is the remembered defence at the gate below my force", or "scout the stalest sector".
- A story beat can **seed** memory at tick 0 through the same save format. That is an authored reveal ("the commander knows your outpost") that stays deterministic and visible in the hash.
- Today it is seat 1 only. `sectors` is indexed per seat in a future version (version 2 adds a seat prefix), so more AI seats in a campaign need no change to version 1 saves.
- Online PvP is untouched: the section stays version 0, and in two-seat mode (`Human1`) no computer thinks.

## Risks and open decisions

- Pin churn: in 353c, one re-baseline of skirmish computer pins. Batch with the AI-363 re-baseline if it lands first. Open: the coordinator picks the order.
- Waves launching later on a faded memory could make the computer too passive. The HoldTicks fallback bounds it, and 353f checks the first wave tick against today's.
- Sector size 6 is a guess. Maps larger than 36x26 raise the sector count, and the save length depends on the map, so the length check uses the map size.
- A raid pointed at a soft target may stall short of the base if the soft target dies. The raid then needs a retarget to the base. Verify in 353d.
- Open: should a failed wave (AI-352 retreat) raise the remembered defence of the sector it fought in? Proposed no for v1.

## Cards

Each is at most one fixture-run budget, one executing agent, simulation only. The ruleset gate stays Skirmish. Ticks X and Y are set by the executing agent from a measured baseline and recorded in the card report.

| ID | Card | Depends | Gate (measurable) |
|---|---|---|---|
| AI-353b | Save section and hash only | none | Old save loads unchanged (version 0). A hand-built version-1 section round-trips and its hash is stable and differs from empty. Full pin run: **zero** pin changes. `IsValid` rejects a wrong length. |
| AI-353c | Record from live sight, decay on read, gate waves on memory | 353b | Fixture "walk-out": the player army is seen, then leaves sight. On Normal the wave does not launch before the memory has faded below the margin, or before HoldTicks. The same scenario on the old gate launched earlier (record both ticks). Easy forgets after 600 ticks. Skirmish pins re-baselined once, listed in the report. |
| AI-353d | Soft-target raid choice | 353c | Fixture "two flanks": a strong defence on the base sector and a weak remembered structure sector. The computer raids the weaker sector by tick Y (raid targetX/Y inside it). With equal defence it keeps the base. Easy never picks soft targets. |
| AI-353e | Scouting when memory is stale | 353c | Fixture "stale approach": on Normal, a reserve unit is on a Move to the stalest sector within `ScoutLeadTicks` of the wave, and `scoutId` is set. It returns, and no second scout leaves before `ScoutEvery`. Easy never scouts. |
| AI-353f | Difficulty tuning and determinism proof | 353d, 353e | Table in section 3 either confirmed or changed with measured reasons. Two-run and save-load hash equality (section 5). First-wave tick per difficulty within an agreed band of the AI-350 baseline. Replay and Quantum rules-export diff clean (no new public consts). |
| AI-353g (later, with the campaign) | Seed memory from a script | campaign card | A script seeds a sector. The seeded value shows in the hash and survives save and load. |

Order: b, c, then d and e in either order (one writer at a time for `FirstMatchComputer.cs`), then f.

## Handoff

### AI-353b / Game Architect
- Status: Done (design only; AI-353b-design). The implementation cards b..g are open.
- Completed: located the computer's sight source (live, no cheat), the hash and save patterns, and wrote the design plus the card split.
- Decisions and files changed: sector memory (6x6 cells, defence, seenAt, structures), decay on read, new optional `computerMemory` section hashed only when non-empty. Added `docs/team/ai-353b-computer-memory-design.md`. No code changed.
- Validation and results: read-only inspection of `FirstMatchComputer.cs`, `FirstMatchSimulation.cs` (TeamSees), `MatchHash.cs`, `FirstMatchTwoSeats.cs`, `MatchSaveStore.cs`. No fixture or Unity run.
- Remaining work or blockers: cards 353b..g. The coordinator updates `backlog.md` and `checkpoint.md`. Order against AI-363 is open.
- Recommended effort for next assignment: medium for 353b (save and hash), high for 353c (gate and re-baseline).
- Exact next action: dispatch AI-353b (section, `IsValid`, hash-when-non-zero, round-trip fixture) as a single writer.
