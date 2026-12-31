# AI-584 | Gull Narrows and Ring the Bells

**Status** In progress. Owner Codex. The local gathered base, `17384a3f`, includes AI-558 and AI-559. The mission changes landed in `912a14cd`; this checkpoint records the resumed verification.

The Narrows release had three timed lines that delayed the result. Its shore posts now play differently, and the release uses the captives camera and three lines that point to Ironbreak. Ring the Bells calls back to the spared workers and lit beacon with supplies, brings back the friends at Hall II, and closes with Tam, Gorak and Aldren at the bell. The campaign page totals earned stars after Victory. Campaign progress is stored within campaign mode.

**Evidence so far** Windows, .NET SDK 5.0.401, offline simulation at 20 ticks per second. Release build clean. `--finale-fixtures` printed `mission_seven=1 mission_eight=1`. Seed 15 Normal director runs won at 89.7 s and 227.1 s, with maximum gaps of 20.4 s and 28.0 s between dialogue, kills, building completions or recruits. Hard Mission 7 seed 3 won with Last Stand activated. The campaign record round trip returned `CAMPAIGN_OK stars=12 callbacks=2` with a Unity JSON stand-in. All 108,009 ordinary match trace lines matched the baseline. Mission 7 finished the seed sweep. Mission 8 is still running.

**Unity gate** In Unity 6000.6.5f1, check portrait WebGL crossing and unload, the post and shrine silhouettes, both closing cameras, the bell light and single chime, closing save/reload and Skip, and the campaign page after victory. No Unity target was built in this worktree.

**Next action** Complete the before-and-after Mission 8 sweeps and record their outcome, elapsed time, living hero, losses and observed hashes.
