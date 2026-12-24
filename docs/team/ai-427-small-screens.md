# AI-427 and AI-431: small screens and what the maps show

Branch `c/ai-427-small-screens` (worktree `.tmp/ai-424`). Base e31276fc plus 446b82df (cherry-picked as f8f5d652).

## Scope after the user's playtest
- AI-431 (first): the enemy base is not marked before it is scouted; the maps show explored land in colours.
- AI-427 point 1 (floating minimap at 360x640) and point 4 (units of one kind merging).
- Points 2 (wall text) and 3 (building behind a taller one) went to the build-flow card. Their code is commit **fab3db27**, reverted here by 600ea987. It was not compiled or run in Unity (the compile errors found later in the kept code do not tell whether it builds).

## What changed
- `FirstMatchGoal.EnemyFound`: the seat has explored the enemy headquarters' cell (from its own fog grid, so it is in the save and per seat online; the map start stands in where a session does not list the headquarters).
  - Before that: no red mark on any map, no goal arrow, and the goal line reads "Find and destroy the X" (two lines when long). The headquarters HP bar already needed sight.
  - When it is found the goal line and arrow show once more.
- `FirstMatchMiniMap`: one texture per map, terrain colour in sight, the same at 62 % when explored, slate mist when unexplored. Repainted only when the fog changes. Deposits, own units, seen enemies and the camera frame are drawn on top as before.
- **Decision for the user:** gold mines and quarries are still shown on the mist (map facts for both seats). They hint at where bases tend to be; the enemy's start has a mine beside it like every base.
- While Move or Attack Move is armed, the floating minimap widens to the land's width in the map's aspect (at most 180 layout units high). The goal line, the headquarters bar and the alert arrow move clear of it. It stays 0.8 s after the order so the ping is seen.
- Idle units of one kind on cells above each other are drawn 0.3 cells left and right in turn. Cells, orders and pins of the simulation are untouched; taps read the drawn spot.

## Evidence
