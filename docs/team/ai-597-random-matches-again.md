# AI-597 Random matches on today's rules

**In progress** · Owner Codex · Base `ai-004-first-unity-match` at `bd64382b` · No dependencies.

The lab accepts workers on their own structures. Focused checks pass for overlap, wall passage, and ordering an idle worker out of a farm inside a closed ring of friendly walls. The first 1,200-seed sweep passed with all ten signature skills attempted successfully on both seats. The lab now also uses standard kits and issues learn and cast orders. A focused Hall 1 match buys back the fallen hero through the random player's usual order and verifies it returns with its learned skill. Release build passed with .NET SDK 5.0.401.

**Next action** Run `dotnet run --project unity/Tools/RandomMatchLab -c Release` through all 1,200 standard-kit seeds and record the coverage and replay totals.
