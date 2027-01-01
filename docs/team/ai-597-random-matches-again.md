# AI-597 Random matches on today's rules

**In progress** · Owner Codex · Base `ai-004-first-unity-match` at `bd64382b` · No dependencies.

The lab accepts workers on their own structures. Its focused checks pass for wall placement under a friendly worker, crossing a friendly wall, and ordering an idle worker out of a farm inside a closed ring of friendly walls. The random players try to buy fallen starting heroes back at their Hall and record successful purchases and casts. Release build passed with .NET SDK 5.0.401.

**Next action** Run `dotnet run --project unity/Tools/RandomMatchLab -c Release` through all 1,200 seeds and record the coverage and replay totals.
