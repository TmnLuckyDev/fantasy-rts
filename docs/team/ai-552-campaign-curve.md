# AI-552 Campaign difficulty curve

**In progress.** Owner Codex. Base `72debab6` (`codex/gathered`). The campaign registry on this base has three playable missions. Chapters 4–8 require integration before an eight-chapter sequence can be verified.

The MissionLab harness uses the game's campaign start, record, and star calculation. It logs each attempt with hero XP, learned skills, units lost and skill use. The single-seed smoke run covered all three missions, difficulties and player profiles on Windows with .NET SDK 5.0.401. Mission 3 carried Aldren's level and learned Shoulder Charge from mission 1 after the intervening Nera mission. A 30-seed baseline is in progress, writing `.tmp-ai-552/before.csv`.

**Exact next action.** Summarize the completed baseline CSV by mission, difficulty, and player before tuning the mission data.
