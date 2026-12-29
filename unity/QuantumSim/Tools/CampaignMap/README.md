# Make a campaign map

One text file is the map. Copy `maps/c1-millbrook.txt`, change `id` (it must start `c1-`) and `name`, draw, then run from the repository root (needs .NET SDK 5, takes a few seconds):

```powershell
dotnet run -c Release --project unity/QuantumSim/Tools/CampaignMap -- unity/QuantumSim/Tools/CampaignMap/maps/c1-name.txt --png preview.png
```

It writes `Maps/Resources/AshAndIronMaps/<id>.map.txt` (never edit that by hand) and the preview picture. `--check` writes nothing and fails if the map file is older than the drawing.

**Drawing.** Between `map` and `end`, one line per row: the row number (y, 0 at the bottom, north up), then one letter per cell. `.` grass, `r` road or bare earth, `f` forest, `w` water, `b` bridge, `k` rock, `m` gold mine, `q` quarry, `x` grass nobody can walk on. Each side 24 to 128.

**Lines above the drawing** (x from the left, y from the bottom, `#` starts a comment):

- `start human x y`, `start orc x y`: both are required.
- `place name x y`: where units stand or go. Names starting `sea` must be water.
- `area name x y width height`: a rectangle for a mission trigger, from its lower left cell.
- `prop kind x y [mirror] [solid]`: scenery, at its lower left cell. The tool lists the kinds if you misspell one. Houses, the tower, the standing stone and whole fences close their cells; `solid` closes the cell of anything else (a hedge).
- `ships yes`: then at least two `sea` places, which must share one water.
- `allow x y width height`: a dead end or closed-off ground you mean.

**The tool refuses:** a place soldiers cannot reach, or only through a gap one cell wide; an area nobody can enter; less room than 12 units at a start; open ground nobody can get to; a one-way nook or a pocket with a narrow mouth; scenery on a road or deposit. It warns about straight forest edges of 8 cells or more. It prints each place's walk in seconds (Footman pace). It cannot judge whether a map is good: look at it in the game.

**In the game.** `FirstMatchMaps.Get("c1-name").Map` has `TryPlace("name", out p)` and `TryArea("name", out a)` (`a.Contains(x, y)`). To look at a map in a development Web build: `?c1map=c1-name`, plus `&at=x,y` to move the camera and `&seen=all` to lift the fog.
