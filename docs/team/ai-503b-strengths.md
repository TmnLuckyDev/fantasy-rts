# AI-503b · Mild soldier strengths

**In progress.** Owner Codex. Based on AI-503 at `8cdb047b` and its CounterLab. Windows x64, .NET SDK 5.0.401 Release, four simulation workers. Unity 6000.6.5f1 editor and mobile gates are coordinator work.

The opening-noise pilot uses two independent sets of 12 scripted openings per race pair, with both seats for every opening. Both sets use AI-503’s zero-bonus control. The lab builds with zero warnings and errors. The sweep separates guard versus close, close versus shooters, and shooters versus guard, and keeps both shipping simulations at the inherited rules while measuring.

**Next action.** Finish the `noise-a` and `noise-b` shards, then run `node round2-summary.mjs noise noise-a noise-b` from CounterLab.
