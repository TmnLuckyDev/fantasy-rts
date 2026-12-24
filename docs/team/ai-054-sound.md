# AI-054 Sound and options

Branch `c/ai-054-sound`, from origin/main b01a4e35. Status: code and fixtures done; no Web build yet, sound not yet tried in a browser.

**Nobody has listened to these sounds.** The agent cannot hear. Levels, clicks and clipping were checked by numbers and by a
waveform and spectrogram sheet. Whether they sound good is for the user to judge: `.tmp/ai-054-sound/all-sounds.wav`
(times in `all-sounds.txt` beside it, sheet in `sheet.png`), all in the main checkout.

## Sounds

`unity/Tools/sound/make_sounds.py` (Python standard library only; no samples, no downloads; seeded noise, so the output is
reproducible) writes 34 mono 16 bit 24 kHz WAVs, 13.5 s in all, into `Resources/AshAndIron/Sound`. No voices. The script
fails on a clipped sample, a peak over -6 dBFS, a first or last sample that is not zero, a large sample step or a DC offset.
Unity compresses them in the build (`Editor/FirstMatchSoundImport.cs`).

    python unity/Tools/sound/make_sounds.py --preview .tmp/ai-054-sound

## Playback

- `FirstMatchSoundRules` (pure): cue table, gap per cue, priority, at most 8 battle starts a second, 10 voices, volume by
  distance from the screen centre (full within one camera size, silent from 2.2), saved level.
- `FirstMatchAudio`: the 10 AudioSources. Nothing is allocated when a sound starts.
- Battle and appearance cues come from `FirstMatchCombatFx` (strike, arrow launch and landing, siege, kill, collapse,
  foundation, finished building, new unit), behind the same fog rule as the effects.
- `FirstMatchRuntime.Sound.cs`: order accepted and refused (the existing counters), selection tone per race, button taps (the
  press a button consumed), hammering (nearest visible builder at its site), own gold delivery (very quiet), attack alarm for a
  new alert that is off screen, victory and defeat. Works offline and online. The simulation is untouched.
- `FirstMatchAudio.jslib` resumes the browser's audio context on a gesture.

## Setting

The MATCH SETTINGS button row has a SOUND button (SOUND NORMAL, OFF, LOW; default NORMAL; one tap from the default mutes).
It applies and saves at once (device preference, `PlayerPrefs ai.sound`), independent of the match settings' SAVE and CLOSE.
It is a button and not a row because a row of its own pushes the buttons off a 360x640 phone with safe-area insets (the
48 dp fixture caught it). It is reachable from the menu only, not from the in-match MENU sheet.

## Weak points

- A unit that appears for another reason than training (ferry unload, summoned skeleton) also plays "trained".
- Online, the gold cue is silent (the view carries no gathered total).
- A tap on a button and the accepted order both sound.

## Evidence


- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy` passed on the merge with AI-405 (adbbb56b, `unity/Logs/merged.log`,
  20:47): `AI004_OPENING_FIXTURES_SUCCEEDED` with `sound=1` (also `RunSound` for this card alone).
- Pins: 689 lines against `.tmp/pins-current.txt`, one differs: `AI302B_ATLAS_LOADED kind=dwarf_hall atlas=640x780` against
  `640x888`. That is AI-399's new art, which was not yet merged in that run. AI-054 changes no pins.
- Sound script: `CHECK_OK`, 34 files, 13.53 s, 650934 source bytes; peaks -8 to -24 dBFS, no clipped samples, silent edges.
- After that run: the alarm now uses the banner's `OnScreen` test (8d06f14a) and AI-399 was merged (8337e60e). Neither has
  been compiled or run.

## Not verified

- No Web build (the coordinator builds the release). The `#if UNITY_WEBGL` call and `FirstMatchAudio.jslib` (dependency
  `$WEBAudio`) have never been compiled or linked for the Web.
- Size added to the release (target under 400 KB) is not measured.
- Audio context unlock and sound starts in a browser. `unity/scripts/check-sound.mjs` was written for it and never run.
- Real phones, iOS Safari and its silent switch.
- Nobody has heard anything.

## Check in the browser

1. Fresh load, tap PLAY NOW: every later tap on a button gives a short blip (the first one may be silent while audio unlocks).
2. Select a worker (race tone), order it to gold (two rising notes), tap rock or water with a unit selected (low double buzz).
3. Place a building (wooden thud), wait while the worker builds (hammer about twice a second), finished (three rising notes).
4. Train a unit (two horn notes).
5. Fight: sword, arrow, death, collapse; quieter when panned away, silent for fights the fog hides.
6. Pan away from the base while it is hit: alarm; no alarm while the hit is on screen.
7. Menu, MATCH SETTINGS: SOUND NORMAL cycles to OFF, LOW; OFF is silent; the choice survives a reload.
8. Phone 360x640: the four buttons of the bottom row fit and read.

Automated: `node unity/scripts/check-sound.mjs <url> <out-dir>` prints the context state and the lengths of started sounds.

## Exact next action

Build the Web player from `c/ai-054-sound` (8337e60e or later), run `check-sound.mjs` against it, compare
`Web.data.unityweb` with the previous release, and let the user listen to `.tmp/ai-054-sound/all-sounds.wav`.
