# AI-562 | The whole campaign in a row

**Status** Offline acceptance passed. Codex owns AI-562. Implementation and fixture are in `c359f652` on `codex/ai-562-campaign-in-a-row`, based on `codex/gathered` at `e645c386`, which already includes `int/batch7`.

**What was wrong or missing** The campaign had isolated mission and save fixtures. It had no ordered run that brought both heroes' records through all eight missions. Restart and Try Again read the latest briefing preferences, so restarting a resumed attempt could silently replace its difficulty or equipped skills.

**What changed** Both restart paths now use the attempted mission's difficulty and kit, with XP and learned skills drawn from the campaign record for a fresh start. New briefing launches still use the chosen preferences. One fixture drives all eight missions through `FirstMatchCampaign` with public gameplay commands. It reloads mission starts and results through the mission save slot and reloads the campaign record after each outcome. It injects hero and Town Hall losses to exercise defeat and retry, and reads an older record with missing hero fields and a rank-1 skill ID.

**Measured** Windows, .NET SDK 5.0.401, Release. MissionLab `--campaign-row` passed with `campaign_row=1`. The fixture recorded 24 first wins, 12 earlier-mission replays and 6 defeats. It checked the next mission and every lock, XP floors and limits including authored level grants, and preservation of best stars, XP and skills through weaker replays. In all three rows, Aldren learned Rallying Horn rank 2 in mission 5 and retained it through Nera's mission into missions 7 and 8. Final XP was 360 for Aldren and 240 for Nera. Stars from missions 1 to 8 were 3/3/3/3/1/1/1/3 on Easy and Normal, and 3/3/3/3/1/3/3/3 on Hard. These routes exercised one- and three-star wins. The focused Editor fixture and Runtime also compiled as separate assemblies against Unity 6000.6.5f1 references with zero errors and reference and harness warnings.

**Hashes** All 24 victory hashes matched their saved copies and the full run before the restart fix. No expected match hash was edited. A rebuilt attempt now matches its own original opening hash after menu preferences change. The existing pinned Unity gate is pending.

**Unity gate** In Unity 6000.6.5f1, portrait WebGL, verify the real PlayerPrefs round trip, briefing and result navigation, and that Restart and Try Again after Resume retain the attempt's difficulty and equipped skills. MissionLab substitutes .NET JSON for Unity's serializer and uses scripted map knowledge.

**Exact next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `codex/ai-562-campaign-in-a-row`.
