# AI-572 · Race table after soldier strengths

**In progress.** Owner Codex. Depends on AI-553 and the approved AI-503 strengths. Base `1f8d208e`. AI-052 measured only Ashford Classic, with 24 matches per cross-race pair, and its CSV had no building breakdown.

The Windows .NET SDK 5.0.401 Release build passed with zero warnings and errors. The new headless lab is running all 25 ordered pairs on Ashford Classic and Pinewatch Vale, with 24 mirrored openings in both seats for each ordered pair. It records outcomes, ticks, completed structures, trained troops and final state hashes. The run also tests a lab-only bot policy that skips production buildings its planned troops cannot use.

**Unity gate.** The coordinator runs the existing Unity 6000.6.5f1 editor fixtures and verifies the approved strengths in play.

**Next action.** Collect the four race-table shard CSVs and verify 48 standard rows per ordered pair per map.
