# AI-524: campaign page, briefing and end of mission

Branch `c/ai-524-campaign-page` (with AI-523 and AI-525 merged). 2026-12-29.

## What the player gets

- **CAMPAIGN** on the main menu, where the heading "Game lobby" stood. PLAY is unchanged.
- **Campaign page:** "The Bells of the March", eight missions as a road, stars, locks, "Coming later". The next mission is marked; the big button opens it, or resumes the saved one.
- **Briefing:** speaker lines with portraits (hero art, else an initial), goals, Easy/Normal/Hard (Easy at first, then the last choice), START, or RESUME and START OVER. A changed or damaged save gives the reason and START AGAIN.
- **End:** Victory or Defeat, the stars the mission can give and what each is for, closing lines, NEXT MISSION / TRY AGAIN / CAMPAIGN. No medals, no skirmish result.
- A running mission saves only to its own slot. The result is recorded once.

Code: `Runtime/FirstMatchFlow.Campaign.cs` (text, layouts, drawing, runtime hook). Small edits in `FirstMatchFlow.cs`, `FirstMatchSetupScreen.cs`, `FirstMatchRuntime.cs`, and in AI-525's `StartMission` (keeps the difficulty, saves at once).

Developer test mission (development builds only): `?campaigndev=win`, `=lose` or `=plain` (no optional goal). It stands as mission 1 until a real `c1-01` exists.

## Verification

- Fixtures, one run on the final code: `ONE_TEST_OK campaign_page=1 mission_hud=1 campaign_save=1 mission_core=1 medals=1 small_screens=1 pages_fit=1 comfort=1`, exit 0. No full fixture run.
- Development Web build of `f030c3ea`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=70959212`.
- Headless Chromium, touch, DPR 2, at 320x568, 360x640 and 412x915: campaign pages fit; leave, reload, RESUME works; a skirmish save survives; victory, defeat and a one-star mission record correctly.
- `?mission525=1`, army selected: MORE is hidden; the dialogue box sits under the small map, clear of the army.
- Pictures: `C:\projects\Ash and Iron\.tmp\ai-524-shots` (not in git).

## Weak and open

- After the build, two small changes to AI-525's `FirstMatchRuntime.Campaign.cs`, **not seen in a build**: slack in the goal line width (it wrapped to two rows at 320 and 360), and the talk and goal watch now start in `ShowMission`, so a slow first frame should not skip the first briefing line (on first load of the dev mission no box showed; cause read from code, not proven).
- AI-527 (`c/ai-527-mission-rules`, 58c63d67) is not merged: the briefing does not show the mission's hero skills.
- Difficulty changes nothing in a mission without a computer player (AI-526).
- Only mission 1 has page text. Oda's portrait is an initial.
- The closing lines on the end page may repeat AI-537's closing talk.
- Changed or damaged saves checked in the fixture only. No real phone, large text or landscape.
- At 320 the "Hold a number below" hint covers part of the field above Deselect (existing hint).

## Checkpoint 2026-12-30, second part (head 7ac139fb)

- Done, in code: int/batch6, AI-527 and mission 1 (3efad637) merged; hero and skills on the briefing; briefing lines from the mission; difficulty and picks passed at the start and on restart; first-visit title fit; narrow resource bar without words. The developer test mission (`?campaigndev`) is removed: mission 1 is real.
- Not verified: no passing fixture run on this head (the last two runs ended without a result while another Unity was starting on this worktree), no build, nothing seen, mission 1 not played.
- Next: `quick.sh ai-404 'VerifyCampaignPage(k); VerifyRealSharpness(k)'`, then one Web build and play mission 1 from the menu at 320x568 and 360x640.
