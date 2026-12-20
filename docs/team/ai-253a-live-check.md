# AI-253a live check: two-client room-code match (public build)

Date 2026-12-20. Layer: Unity Web desktop Chromium, two separate contexts, 412x915, DPR 1, mouse clicks at the on-screen button centres (no fixture calls). URL https://ash-and-iron-unity.onrender.com/ (Photon config loaded by the page itself). Playwright Chromium headless, Windows 10.0.19045. Source SHA and wasm hash of the Render build not recorded (build is not frozen locally). Classification: actual-played.

Driver: `.tmp/drive-253a-live.mjs` (copy in `.tmp/ai-253a-live/drive.mjs`; derived from `two-clients-253a.mjs`, geometry from `unity/scripts/menu-geometry.mjs`). Evidence: `.tmp/ai-253a-live/` (screenshots A-*/B-*, `main-summary.json`, `A-main-console.txt`, `B-main-console.txt`, `run.txt`). Room code 5R8NM.

## Results

| Check | Result | Notes |
|---|---|---|
| Room UI reachable (PLAY ONLINE -> CREATE ROOM) | PASS | Code `5R8NM` shown on screen (A-3-room-waiting.png), matches the console `AI253A_ROOM_CODE`. |
| COPY puts code on clipboard | PASS | clipboard === code. |
| B joins with code via the on-screen keypad | PASS | Typed 5 keys then GO; both reach phase Lobby. |
| Both READY -> both reach match | PASS | A slot 0 (human), B slot 1 (orc); both `AI253A_LAUNCH ok=1`, same code, map first-land. |
| Same start state | PASS (visual + sim) | Both show 3 workers + own base; resources identical at start; first checksums equal. Race/opponent mapping consistent (A human vs orc, B orc vs human). |
| Worker gather order and group Move from A visible on B and vice versa | PARTIAL / UNVERIFIED visually | Orders were issued on both clients (AI087_TAP GOLD/STONE logged on each; workers moved to mines in screenshots). I did not pan B's camera to A's base, so no screenshot shows A's order effect on B's screen. Indirect evidence: 49 common sim checksums (ticks 60..3000) identical on A and B, 0 differing, 0 CHECKSUM_ERROR, which would break if either client's commands were not applied on the other. |
| No desync / console errors over ~2 min | PASS | 132 s played; 0 console errors / pageerrors on A and B (only WebGL ReadPixels perf warnings, filtered as known noise). |

## Timings (log clock per client)

- Create click to room code visible: about 2 s (A: LOBBY open 11.7 s, code 13.7 s); room Waiting at 16.8 s (about 5 s after create).
- B joined: A saw phase Lobby at 32.2 s (includes my scripted wait/typing of about 12 s on B; join itself is under 3 s after GO in the logs).
- READY (A 35.6 s) to Running: A 40.9 s, about 5.3 s. B Launch at 42.5 s on its own clock, about 1.6 s after A's.
- Create to both in match, wall-clock: about 31 s total including about 13 s of scripted B navigation and typing. Machine-only part (create+join+ready handshake) is about 12 s.

## Findings

1. (Low, unverified) Resources on A read GOLD 180 / STONE 60 in `A-orders-given.png` but GOLD 780 / STONE 460 at end of play, with no obvious purchase refund in between. Possibly a build placed and cancelled by my scripted blind taps ((72,883) etc. are Army/slot buttons); not investigated. Repro: rerun driver, compare `A-orders-*.png` with `A-play-end.png`.
2. (Low) Asymmetric start: A shows Army (2) and POP 5/10, B shows Army (1) and POP 4/10 at end. Races differ (human vs orc) so may be by design (GR-04?), but check against the race table.
3. (Info) Public page was fully playable with no AppId handling by the client side; no issues in the Photon connection (region eu).

## iPhone Safari concerns (source/screenshot only, not run on WebKit or device)

- Top HUD buttons (MENU/BASE) sit at y=0 with the resource strip flush against the top edge. On iPhone with notch/Dynamic Island the safe-area inset matters; headless Chromium has none, so safe-area handling is Unverified here.
- Bottom command bar (Army/Workers buttons) ends about 8 px above the bottom edge; the iOS home indicator and Safari bottom toolbar could overlap it (env(safe-area-inset-bottom) not testable here).
- Resource labels are cramped: the STONE label is clipped at the edge of its box ("STONE" cut) at 412 px width; font about 14 px with two-line labels. Hint text ("Click a unit, or pick a group.") says "Click", not touch wording.
- Not tested: iOS clipboard (COPY uses navigator.clipboard; Safari needs a user gesture, which the tap provides, but permission behavior is unverified), keypad key sizes on small iPhones (keys are at least 48 px by geometry code).

## Pending / unverified

- Visual cross-client check of each other's orders (pan camera or use minimap zoom) and attack feedback.
- WebKit/iPhone, Pixel 3, performance, safe-area.
- Build SHA and wasm hash of the Render deployment.

## Next action

Run a short follow-up where A orders a group Move and B pans to A's base (or screenshots the minimap crop) to close the visual cross-visibility check, then reverse roles.
