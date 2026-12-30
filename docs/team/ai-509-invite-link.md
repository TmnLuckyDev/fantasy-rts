# AI-509: invite a friend with a link

Branch `c/ai-509-invite-link` on `int/batch5`. Status: done, checked locally (2026-12-29). Not on any public site.

## What the player gets
- Host's room page: the button beside the code is now SHARE LINK on a phone (the phone's share sheet) and COPY LINK elsewhere (then "LINK COPIED"). The code stays on screen. A refused share copies the link. A guest still has COPY.
- Link: `<origin><path>#room=ABCDE`. The query (art choice, developer options) is left out.
- Opening it: "Join your friend", the code, JOIN and MAIN MENU. Nothing joins without a tap. The unfinished-match offer (AI-481) comes first. A dead code gives the normal message with MAIN MENU and EDIT CODE. A malformed one gives the empty keypad and a short note.
- The fragment is removed on JOIN, on MAIN MENU and for a malformed link, so a reload does not try again. A saved offline match is not touched.
- Only exactly `#room=` plus five characters of the room alphabet is read.

No change to rules, room setup, versions or protocol. Cherry-picked `3849f033` (online rooms could not start in the base).

## Code
`FirstMatchFlow.Invite.cs` (new), `FirstMatchFlow.Online.cs`, `FirstMatchFlow.cs`, `FirstMatchOnlineScreen.cs`, `AshClipboard.jslib`, fixture `VerifyInviteLink`. The share runs from Unity's click, a frame after the touch, inside the browser's activation time (as COPY does).

## Checks
- Fixtures (`quick.sh`): `ONE_TEST_OK invite_link=1 online_lobby=1 private_rooms=1`. The lobby check's waiting sentence now reads "Send them the link or the code."
- Web build after the cherry-pick: `AI018_WEBGL_BUILD_SUCCEEDED bytes=19383604`, served on 127.0.0.1:4291.
- Chromium, CDP touch events, 320x568, 360x640, 412x915: good, bad and BACK links; fragment gone after each; dead code message. Stubbed `navigator.share` got title, "Play Ash & Iron with me. Room <code>." and the link, with user activation; without share, and after a refused share, the clipboard held the link.
- Three rooms: host shared, friend opened that link, tapped JOIN, both READY, match launched on both (checksums equal at ticks 60 to 180 as read). A third player on the same link got "That room is full." All closed.
- Pictures: `.tmp-lab/ai509/sheet-rooms.png`, `sheet-320x568.png` (first build), `320x568-link-good.png` (final).

## Weak or not verified
- No real phone and no iOS Safari: the share sheet was stubbed. If a browser refuses both share and copy, the button says NOT COPIED and the code is still there to read.
- A link pasted into a tab that already shows the game does nothing until a reload (only the fragment changes).
- After a reload the link page is gone for good once JOIN was tapped, as asked; the friend taps the link again.
- At 320 wide the older menu buttons are about 43 CSS px (the HUD's 56-unit cap); only the new page was lifted to 48. EDIT CODE and CANCEL on the room page are the old ones.
- `unity/scripts/menu-geometry.mjs` places taps wrongly at 320 wide for the same reason (not changed here).
- Full fixture, pins and world parity were not run.
