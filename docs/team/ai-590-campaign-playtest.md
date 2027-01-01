# AI-590 Campaign phone playtest

In progress. Owner Codex. Based on origin/main at c4cb2f5a. Unity verification is owned by the coordinator.

1. Lower buttons. The Web card re-hit-tested the current slots on release and required the same button and an in-bounds point. Start Attack near the edge, move four pixels over it, and release, or move the slot between press and release. The old release rejects the tap. Native touch and additional lower controls also used IMGUI hot-control identity across draws. The lower bars now capture the painted button and its original bounds, show press feedback, accept a nearby release and consume it once. Group holds and mixed-unit portraits keep their gesture handlers and accept the same small release tolerance. The command model supplies early input geometry before the first repaint. The fixture replays a redraw, a slipped release, a duplicate release and cancellation.

2. SELECT. The toggle was only cleared by another control press. A tap that adds a unit or a nonempty box now exits after committing the selection on touch and desktop. Empty gestures keep SELECT on. The prompt describes the new behavior and expired SELECT guidance is cleared on success. The fixture checks the completion rule.

3. Messages. Combat notices and toasts chose positions over the land, while dialogue independently chose a gap below goals and the minimap. A single slot beside Menu and Base now shows refusals, attack alerts, goal news, other feedback or paged talk. Interrupted news and dialogue only age while visible. The fixture covers the requested dimensions, text sizes and sharpness settings with and without Base.

4. Skills. Locked and cooling shared a dim background and the locked icon still had its original colours. Locked skills now show greyscale art, the campaign padlock, a dim name and a full level label on the HUD, skill sheet and briefing. Cooldown shows seconds, ready has a bright edge, and the gold SKILL + remains. A locked tap displays a short unlock message. The fixture checks the text, cast eligibility, greyscale art and briefing point limit.

Checks. LayoutLab passed 3,936,576 timed calls with zero geometry failures or repeatable timing failures. The four Timed fixtures are registered in RunOpeningEconomy. Unity 6000.6.5f1 compilation, fixture output and expected match hashes remain for the coordinator. Verify the WebGL phone build and desktop mouse, two-line dialogue paging in both text sizes, and the three skill faces in Unity.

Next action is to run FirstMatchFixtureVerifier.RunOpeningEconomy in the project Unity editor.
