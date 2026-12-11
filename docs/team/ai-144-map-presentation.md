# AI-144: map presentation and skirmish start from the menu

Owner: Game Coder. Base 0e0f947 (AI-135). Staging `.tmp/ai144-unity-20261211`, branch `ai144-staging`.

## What the player gets

- The menu's opponent row is split: "VS ORC/HUMAN" (fixed) and a MAP toggle (First Land / Ashford Classic). Tapping toggles; the choice is stored (`AshAndIron.Setup.Map`) and only a map that `FirstMatchSettings.Validate` accepts can be chosen or loaded.
- First Land plays the settings preference exactly as before. Ashford plays `NewMatch(setup, SkirmishDefaults())` on that map (300/180/120 both sides), with the chosen race and difficulty.
- PLAY AGAIN replays the ended match's own settings and moves the menu choice to that map. RESUME uses the save's own settings.
- The Classic map draws at 88x40: ground, a terrain colour layer (water, road, bridge, forest floor, rock, ore), rock/forest/mine/quarry props from the tile data, and a fog plane at the map size. The camera opens on the player's Hall and its target is clamped to the grid. The minimap keeps the map aspect and shows the terrain.
- Fog uses `FirstMatchTerrain.EnsureFog/RecomputeFog/Fog` at every site (Runtime, Pointer, CombatFx, Telemetry, fog texture).
- Placement is by tap on the (map-sized) ground; the 9,9 / 9,16 wrappers are not used by the Runtime.
- `MatchSaveStore.IsValid` accepts a map save when the map loads and every unit and building is inside its grid. First Land and pre-settings saves are unchanged.

## Fixtures

Two new keys: `map_menu_skirmish_start` (toggle, start equals `NewMatch(setup, SkirmishDefaults())`, 360x640 layout, 88x40 ground/fog/props, First Land 36x26 kept) and `map_save_valid`. Three existing source pins were updated for the renamed fog reads and `StartSettings`.

## Known gaps

- On Ashford the settings screen's custom cap and gold are not used (`SkirmishDefaults()`).
- `FirstMatchDensityFixture` stays First Land only.
- HUD action costs are still hardcoded.
- No browser playtest or capture series (test budget).
