# AI-143: skirmish start (Simulation)

Scope: `Simulation/*` and `Editor/FirstMatchFixtureVerifier.cs`. No Runtime, Presentation or Hud file changed. Base `cee1558`.

## What changed

- **`NewMatch(setup, settings)` starts the skirmish** when `Resolve(settings).map` is a known map that loads (today `ashford-original`). It follows Phaser `match.ts:152-172`:
  - each seat gets the Hall, 3 workers, 3 Blades, 2 Ranged and 1 Polearm, from `Kind(race, role)`;
  - the bank is `settings.starting` for both seats (300/180/120 with `SkirmishDefaults`, no computer head start, D-133-04);
  - population used is 9 of 10 for both seats;
  - the seats sit at the map's fixed bases (seat 0 west for either race, D-093-01).
- **Cell rule (D-133-02):** `floor((base point + pixel offset * direction) / 32)`, base point = `cell * 32 + 16`, direction +1 west and -1 east, pixel offsets from `match.ts:158-172`. A taken or blocked cell resolves to the nearest free open cell (ties by y then x). On Classic no cell collides.
- **Ids:** the AI-009 ids stay (Hall 1/7, workers 2-4/8-10, Blades 5,6/11), because `ThinkOrcs` reads the computer workers 8, 9, 10 by id. The new units take 12-15 (player) and 16-20 (computer); `nextId` is 21. The units list is sorted by id.
- **`FirstMatchSettings`:**
  - `Validate` accepts a known map that loads and has two separate start bases on open ground, via `FirstMatchMaps.StartError`. Reasons: `UnknownMap` ("Choose First Land or Ashford Crossing Classic."), "That map could not be loaded.", `NeedsTwoBases`.
  - `Resolve` keeps a known map id. `NewMatch` resets it to first-land (with the first-land head start) if the data does not load.
  - `SkirmishDefaults` is unchanged and now validates.
- **`NewMatchOnMap` is unchanged** and keeps the AI-009 roster at the map bases (see D-143-01).

## Pinned pairs (first-land unchanged)

The parent (`cee1558`, `.tmp/ai143-parent-20261210`) and the candidate were both run. The 247 non-marker `AI*` lines (excluding `AI137_NAV_BUDGET`) are byte-identical. The candidate adds exactly two lines, `AI143_SKIRMISH_START` and `AI143_SKIRMISH_RUN`. The marker is the parent's 368 keys in the same order plus 5 new ones (373, all 1).

## New keys

| Key | Proof |
|---|---|
| `skirmish_start_roster` | Pinned cells and kinds for both seats (Human and Orc player), ids unique, one unit per cell, all on open ground, bank 300/180/120 both, used 9/9, limit 10, nextId 21, fog 3520, computer has 2 Ranged, computer worker ids 8-10 |
| `skirmish_start_identical_sides` | Both races x Easy/Normal/Hard: equal banks, equal role counts (3 workers, 3 Blades, 1 Polearm, 2 Ranged, 1 Hall), equal pop, each east unit within one cell of the point mirror of its west unit |
| `skirmish_validate` | `SkirmishDefaults` and a custom bank and cap validate and start with equal banks. Reject: unknown map, null map (reason + field `map`), sites, random starts, tiers. No second base: the parser refuses a missing base; `StartError` refuses both bases on one cell and a null map. An unknown map starts first-land byte for byte |
| `skirmish_save_restore` | The tick-0 skirmish restores equal. Saves at 1, 400, 1600, 2000 resume to the 2400-tick Hard run byte for byte. The save names the map, holds no grid. A 3000-tick Orc-player run keeps every unit on open ground |
| `skirmish_first_land_unchanged` | `NewMatch()`, `NewMatch(setup, null)` and `NewMatch(setup, Defaults())` equal byte for byte; the AI-009 roster, 45/55/20 + 30 head start, used 5/4 and nextId 12 are asserted; custom first-land settings stay first-land; `NewMatchOnMap` keeps the AI-009 roster (`AI117B_START`) |

## Existing assertions edited (not pinned lines; keys stay green)

- `settings_invalid_rejected_text`: the two `map` rows now expect "Choose First Land or Ashford Crossing Classic.".
- `settings_skirmish_defaults`: `SkirmishDefaults` validates, and `Resolve` keeps the map.
- `settings_head_start_first_land_only`: `NewMatch` with `SkirmishDefaults` gives equal banks 300/180/120.
- `map_match_start`: `Validate` accepts the map, and `Resolve` keeps it.

## Proposed deviations

- **D-143-01 (needs ruling): `NewMatchOnMap` keeps the AI-009 roster.** The 117b follow-up said to put the Phaser roster on that path. Doing so changes `AI117B_START` and moves the `AI117B_RAID` ticks (and the walk, gather and defend fixtures built on those cells and ids). That is a re-pin and needs Opus and an Architect ruling. Instead the Phaser roster is the `NewMatch(setup, settings)` map path, the normal settings path the brief asks for. `NewMatchOnMap` remains the fixture start for the 117b keys. AI-135 should either retire it or re-pin the 117b raid fixtures on the skirmish start.
- **D-143-02: ids.** The Phaser ids are spawn order (Hall, Blades, Ranged, Polearm, workers). Unity keeps its AI-009 ids for the original units (see above). The ids are not visible to the player.
- **D-143-03: `Supported("map")` is still false.** The menu (AI-106) must not read it as "startable". Use `Validate(...)`.

## Observations for AI-135

The Normal computer in a passive 3000-tick skirmish ends with bank 1110/2680/1525 and 20 units (the same as at the start): it still plays the AI-009 plan, so it hoards. That is AI-135's work.

## Runtime sites for AI-144 / AI-106 (not edited)

- `Runtime/MatchSaveStore.IsValid` does not check `settings.map` or coordinates against the map size. It loads a skirmish save, but a Runtime without the AI-144 map drawing cannot show it.
- All AI-117b site list entries still apply (36x26 constants, fog reads, presentation props). A skirmish match now reaches them as soon as the menu passes `SkirmishDefaults()` to `NewMatch`.
- The HUD wrapper cells `CheckpointBarracksX/Y` and `CheckpointFarmX/Y` (9,9 and 9,16) are first-land; on the map, place by tap only. On Classic they fall on open ground but are far from the base.
- Menu (AI-106): offer the map, pass `SkirmishDefaults()` through `NewMatch(setup, settings)`, validate with `FirstMatchSettings.Validate`, show `FirstMatchSettings.MapName`.

## Checkpoint 2026-12-10 (Game Coder, Sonnet)

- **Status:** Done in staging `ai143-staging`; green.
- **Run:** `Start-Process -Wait` on `FirstMatchFixtureVerifier.RunOpeningEconomy` in `.tmp/ai143-unity-20261210`: exit 0, `Exiting batchmode successfully`, 0 `Fixture failed`, 0 `error CS`, 373 keys = 1. No Web or Android build (Simulation only).
- **Exact next action:** AI-144 (Runtime map drawing with the site list above), then AI-106 offers the skirmish. AI-135 re-pins the computer on this start.
