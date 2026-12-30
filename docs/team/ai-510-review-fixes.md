# AI-510: the six findings of review 29b (2026-12-29)

Branch `c/ai-510-review-fixes`, from int/batch6 (dfd4be5b). All six were checked in the code and were right.

## Fixes
1. **Muster (AI-497).** For a player's seat a cell is judged by its own units and buildings (with their walking targets) and by the enemies it sees now (`TeamSees`, the same rule as for hidden targets; only where they stand). This covers the free-cell test, "behind a building", "soldier beside" and the older settle rule, which revealed the same: an unseen enemy unit, its walking target or building moved a player's unit away. A worker sent onto an unseen enemy building was retargeted at once. The default rally itself reads terrain only. The computer's army is unchanged.
2. **Start log (AI-489).** Confirmed: after boot nothing drained a launch's frame counter. It is now off unless the build is a development build or the page has `?startlog=1`, and ends six drawn frames after orders are taken (at most 600).
3. **Full muster area.** The search widens (16, then 32 cells; nearest free cell). With nothing free the soldier stays by the door.
4. **Counter (AI-136).** Every think under attack sets the wave to 200 ticks ahead, so the delay starts when the attacker has left. A wave that was already due is delayed by those 200 ticks too. Balanced does not pass through this.
5. **AUTO text (AI-502).** With keep training on, the health line of a damaged building ends before the AUTO column and uses a shorter wording if needed.
6. **Small map (AI-496).** Behaviour kept, comment corrected. A part window never shrinks. The whole map closes in again after a zoom back; if it stayed, one pinch out would take away the larger explored view for the rest of the match.

## Checks
- Regressions, `muster_seen=1` (in `VerifySpawnAndSpread`) and the Counter lines in `computer_styles`: both fail on the old rules and pass on the new (dotnet harness).
- `quick.sh`, one run, before the last merge: `ONE_TEST_OK spawn_spread=1 spawn_place=1 muster_seen=1 army_rally=1 keep_training=1 match_start=1 small_map=1 computer_styles=1`.
- World parity, same tree: `WORLD_PARITY_OK scripts=85` (84 plus `p1-muster-unseen`). In that script the soldiers move the same with and without the unseen worker until one of them can see it.
- Scripted matches (guardlab), before and after on dfd4be5b: all 25 results identical (Easy late, Easy, Normal, Normal passive, Hard). Counter is not in that lab; the `AI136_STYLES` line is the same before and after (dotnet harness).
- After merging int/batch6 (with AI-503 guards): `qc.sh` 0 errors, the dotnet harness keys green.

## Weak and not verified
- Not run after the merge: Unity fixture and world parity. Not run at all: the whole fixture, pins, goldens, online.
- No build and no picture for finding 5. The health line beside AUTO is compiled, not seen at 320 px.
- Expected pins: traces where a player trains soldiers near enemies they cannot see; otherwise none. `muster_seen=1` is new in the marker.
- A player's worker routes still use hostile walls it has not seen (old pathing, not changed here).
- Past the 8 cell muster area the choice is by distance only, so a soldier can end behind a building.
- A Counter computer that is raided again and again within 200 ticks keeps putting its wave off.
