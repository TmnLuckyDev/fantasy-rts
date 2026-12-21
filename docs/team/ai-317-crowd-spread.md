# AI-317 crowd spread (presentation only)

- 2026-12-21 checkpoint. Status: In Progress. Branch c/ai-317-crowd-spread, worktree .tmp/ai-317.
- Done: FirstMatchMotion.Crowd (ring offset keyed on unit id, eased about 150 ms, walking units fade to zero), view position and TryGetRendered (pick, fx) follow the spread, `?spread=0` dev toggle. Fixture RunOpeningEconomy passed (AI004_OPENING_FIXTURES_SUCCEEDED).
- Next: diff pins vs .tmp/pins-current.txt, ASH_DEV_BUILD=1 web build, serve 4258, check-web --mobile, before (?spread=0) and after captures.

- 2026-12-22 checkpoint. Status: Done except the 6-Footmen capture. Merged origin/main 330c2a3 (AI-308) into the branch: compiled, RunOpeningEconomy passed incl. tap_pick_body=1, 574/574 pins in .tmp/pins-current.txt matched. Dev Web build (ASH_DEV_BUILD=1) served on 4258, check-web --mobile PASS. Screens: unity/Logs/ai317-shots/{before,after} (before = ?spread=0). BodyAt reads the drawn sprite bounds, so pick follows the spread with no change.
