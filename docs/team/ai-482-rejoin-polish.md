# AI-482 · Rejoin polish

**Owner** Game Coder · **Base** `38917640` · **Branch** `c/ai-482-rejoin-polish` · 2026-12-27. No rules or hash change; the waiting time stays 60 s. Room version stays `ai481-1`: the two clients agree on nothing new (room options come from the creator, the new end reasons are local).

## What changed

- **User IDs.** `PublishUserId` only copies each player's UserID to the other players. Rejoin uses the server's own check of the ID on joining (`CheckUserOnJoin`, always set by this client SDK: `Realtime.Common.cs`, `RoomOptionToOpParameters`). The [UserIDs page](https://doc.photonengine.com/realtime/v5/matchmaking/userids-and-friends) lists publishing as a separate, optional choice. The first room published the IDs (the SDK's default matchmaking options set it); the rematch room did not. Both rooms now come from `RoomOptionsFor`, with publishing off.
- **Lobby seat.** Rooms are created with `PlayerTtl = 0`. The host raises it to 60 s when both are ready, before the session starts (`HoldSeats`).
- **Order controls.** While reconnecting or syncing: command card, IDLE, SELECT, unit panel, groups, rally, train strip, SEND IDLE and SURRENDER are grey and dead; world taps, boxes and keys give no order; an armed order, placement or open sheet is put away. Pan, zoom, maps, BASE, MENU, RESUME and LEAVE MATCH work.
- **Too late.** Headline `MATCH MISSED`, outcome still a draw (no medal, no best time, no rematch). The room says the seat is gone: "You were away too long. The match went on without you." Only the clock says so (70 s or more): "You were away too long to get back in. The result is not known here." Shorter gaps keep the old text.
- **Header line** (extra item). The label shortens to `vs Orc · 10:00` or `Orc 10:00` when the minimap leaves too little room.

## Evidence

`VerifyMatchRejoin`: `online_rejoin=1`. `VerifyOnlineMenu`: `online_menu=1` (locked controls on both seats, both new texts, header at 320x568, 360x640, 412x915, both text sizes, three map shapes, five races, up to 99:59).

Web build of `7afcaca6` (code `cd6d77a8`): `unity/Builds/Web`, wasm `498f1958...`, data `ec6f80fa...` (SHA-256), not opened in a browser. The build that was there is copied to `unity/Builds/Web-ai481`. The full fixture and the pins were not run.

## Live cases (coordinator)

- `reload`, `reloadRematch`: as before. These prove the server honours the raised `PlayerTtl`; if the returner is told the match is over, `HoldSeats` is the cause.
- `cut20`, `closeBoth`: as before. In the `cut14s` picture of B the order controls are grey.
- `cut90`: change `lateHasNoResult` from `Draw/connection_lost` to `Draw/away` (or `Draw/missed`).
- New: guest closes the tab in the lobby, host shows waiting within about 10 s and a third client can join. Host closes, guest reads "The host left." within about 10 s.

## Not verified, and weak

- No Photon connection here: the `PlayerTtl` raise, the lobby release and the ID privacy are untested live.
- The grey look was not seen on screen; the fixture checks behaviour only.
- A cold start more than 90 s after leaving still shows the plain menu with no message (the record has expired).
- IDs are still not authenticated (AI-481 weakness), and the first room is still listed as visible, as before.
