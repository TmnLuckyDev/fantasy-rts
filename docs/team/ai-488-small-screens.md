# AI-488: small screens show everything

Branch `c/ai-488-small-screens` from 3a130d8b, worktree `.tmp/ai-416`. Layout only: no rules, state hash or online code. Not pushed.

## Fixed

- Short wide window (740x360, 844x390, 915x412, 640x360; mouse, since touch phones show "Rotate your phone"): the lobby stands in two columns. Settings, comfort, how to play, end screen, medals, hero pick, confirm, online, recruit list and the match MENU get the same width in CSS px as on a phone, and two columns where the height is too small. A window that already fitted (1280x720, every portrait size) is laid out as before.
- 320 px and large text: the chosen-race check mark sits on the icon's corner; "Game lobby", "YOUR HERO", PLAY ONLINE, the save line, the online intro, settings labels, COMFORT, MENU items, WORKERS, LAST ATTACK and "Fires at nearby enemies" are whole.
- +5 in RECRUIT stands 2 units inside its row.
- F6: a race card no longer shows the hall for a moment before the soldier.

## Review findings on today's code

- F3: already works (AI-475): a tap on an open row recruits one, a hero asks first. A locked row shows its reason.
- F4: already fixed: the hero buttons say "One hero at a time".
- F5: already fixed: only RESUME.
- F6: still possible in code, fixed.
- F7: not changed. The words now stand in the message place above DESELECT and only while the attack is off screen.

## Checks

- New `VerifySmallScreens` part (`pages_fit=1`): every page at 320x568, 360x640, 412x915, 740x360, 844x390, 915x412, 640x360 and 1280x720, normal and large text.
- Web build of e3bd047e (19365994 bytes), looked at in headless Chrome: before and after sheets for the four sizes in `.tmp-lab/ai488/sheet-b-*.png`, `sheet-bl-*.png` (large), `sheet-a-*.png`, `sheet-al-*.png` (large). Browser layer with mouse/touch emulation, no physical phone.
- The last change (COMFORT button width, dc38b0f9) came after that build and was not seen in a browser.
- quick.sh on dc38b0f9: all 31 fixture methods that touch the changed layouts print ONE_TEST_OK, no failure (`unity/Logs/one.log`, includes `small_screens=1 pages_fit=1`, `recruit_sheet=1`, `comfort=1`, `medals=1`, `online_menu=1`, `hud_polish=1`, `calm_hud=1`).
- The whole fixture and the pins were not run (coordinator runs them on the joined version).

## Weak or not done

- The match HUD itself in a short wide window is as before: its rows are under 48 px high at 740x360, and the build list covers the top bar and has no description strip there.
- 412x915 new player: the lobby has tall race cards and no title, the same as before this card.
- At 320 px in large text the three lines of a hero button ("One hero / at a time") stand very close.
- The room page of PLAY ONLINE was not opened (no online match); only its layout is checked.
- No physical phone, no Android, no safe-area insets in the browser.

## Next action

Coordinator: join with AI-136 and AI-301i, run the whole fixture, compare pins.
