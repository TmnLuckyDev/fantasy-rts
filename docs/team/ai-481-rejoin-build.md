# AI-481 · Rejoin an online match: built, not yet run online

**Status** In Progress (code and one fixture method done; no live room run). Branch `c/ai-481-rejoin`, on `300c979e`. Room version `ai481-1`.
Commits: `e1a0e1b4` storage and seat rules, `ec6226fe` driver, `6593e5e9` screens. No push, no merge. About 390 product lines.

## What the player sees
- Cold start after a reload: "Unfinished match" with REJOIN MATCH and NO THANKS, then RECONNECTING, SYNCING, the field.
- Living page that loses the connection: the banner RECONNECTING / SYNCING; MENU offers LEAVE MATCH after a few seconds; NO RESULT if it fails.
- The other player plays on: "Opponent reconnecting (N s)"; at 0, VICTORY (opponent left). Surrender and leave end at once.

## How it works
Record in PlayerPrefs `ash.rejoin` (only the design's fields), written once verified ticks advance, every 5 s, cleared at result, leave, decline.
Rooms have a 60 s PlayerTtl (rematch too), EmptyRoomTtl 0. A leave now sends OpLeaveRoom first. Return = `RejoinRoomAsync` with the same UserId/ClientId,
new runner from the other client's snapshot, up to 70 s. Orders are refused until synced. The stayer keeps one 60 s deadline until the peer writes `back`
(synced), then marks `forfeit` if it runs out. Lobby counts and READY ignore inactive players.

## Checks
`quick.sh ai-400d VerifyMatchRejoin`: `ONE_TEST_OK online_rejoin=1` (record, storage, the presence table). The whole fixture was not run (AI-480 numbers).
Build: development (`ASH_DEV_BUILD=1`) of `6593e5e9` in `unity/Builds/Web`, `AI018_WEBGL_BUILD_SUCCEEDED bytes=70295034`.
SHA-256 `Web.wasm` a498e6d9f17c1cae2c86ba3f8aa3d2b23628b095023babb948bc75248c8caf0c, `Web.data` 97504f22158f8a2194b15f403629bafa6c79e5291d95acfa595cc33ae0a6a47e.
One local headless load: the main menu draws, no page errors.

## Two-browser cases (coordinator)
`node .tmp/coordinator/rejoin.mjs <url> <out> <case>` against this build served with the online setting (`serve-cand.mjs`). One JSON object; `ok` = all checks true.

| Case | Does | Expects |
| --- | --- | --- |
| reload | reloads B, taps REJOIN | offer shown; `AI481_REJOINED` with slot 1; A sees the banner and it goes; same checksums after; no result on either side, none 60 s later |
| cut20 | holds B's sockets 20 s | B logs RECONNECTING then rejoins; A banner comes and goes; same checksums; no result |
| cut90 | holds B 90 s | A: no result at 45 s, `Victory/opponent_left` at 60 s or later; B: `Draw/connection_lost`, no rejoin |
| closeBoth | both pages away 25 s, both tap REJOIN | both "No result", no outcome, no rejoin; no offer after BACK TO MENU and reload |
| reloadRematch | surrender, rematch, then as reload | as reload, slot 0, checksums of round 1 |

## Weak points
- **Impersonation:** client-chosen UserId only, no authority. The opening room also publishes UserIds (Photon `PublishUserId`), so the opponent can read the
  id that is also the ClientId and take that seat while it is empty. Turning that off for the opening room is a small follow-up. Friend matches only.
- A player too late sees NO RESULT, not a defeat. Both away: the first to return gets NO RESULT even if the other is seconds behind.
- Closing a tab in the lobby holds that place for 60 s, so the room reads as full to another friend.
- While reconnecting the HUD still takes taps; the orders are refused, the controls are not greyed out.
- Rejoin has its own connect code (not `ReconnectToRoomAsync`), with a fresh client each try.

## Not verified
Everything with two seats: rejoin into a closed room (`IsOpen=false`), the snapshot, inactive flags and properties, leave-before-disconnect,
whether a reload skips Unity's OnDestroy (if not, the record is cleared and `reload` fails at `offerShown`), a real phone lock, the screens by eye.

**Next action** Coordinator: run the five cases of `rejoin.mjs` against `unity/Builds/Web`.
