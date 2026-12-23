# AI-054 Sound and options

Branch `c/ai-054-sound`, from origin/main b01a4e35. Status: built, evidence below.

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

