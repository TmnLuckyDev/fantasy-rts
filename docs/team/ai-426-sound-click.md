# AI-426 Click on an accepted order (Web)

Branch `c/ai-426-sound-click`, from the local ai-004-first-unity-match, with AI-408 merged.

## Cause

Unity's Web import encodes every AudioClip as AAC. On these very short clips the codec added samples up to 8 times full scale
(one `order_ok` variant, heard as a click on every second accepted order) and took 3.5 to 6.7 dB off ten sharp ones
(button tap, hammer, sword, arrow hit), which the approved WAVs do not have.

## Fix

The cues are stored as raw data: the same WAV files, byte for byte, renamed to `.bytes` (`Resources/AshAndIron/Sound`), so no
importer or codec touches them on any platform. `FirstMatchAudio.Load` reads the 16 bit PCM and builds the clip with
`AudioClip.Create` and `SetData`. `FirstMatchSoundImport.cs` is gone; `make_sounds.py` writes `.bytes`. Cue choice, levels,
rate limits and the SOUND setting are unchanged. No limiter was added: 16 bit samples cannot exceed full scale.

## Repeatable check

    node unity/scripts/check-sound-levels.mjs <build dir or url> [--json out.json]

It serves the build, keeps every AudioBuffer the page receives, pairs each source file with one by waveform correlation and
fails on a missing cue, more than 3 dB from the file's peak, a sample over full scale or a start or end away from zero.
The `sound=1` fixture checks every cue's data and loaded clip against its file, and fails if the folder holds an imported
AudioClip again.

## Before: build `.tmp/ai-422/web2` (main a7f06ba4), 11 of 34 failing

| cue | file peak | decoded peak | dB | samples over 1.0 | verdict |
|---|---|---|---|---|---|
| alarm_1 | 0.398 | 0.397 | +0.0 | 0 | ok |
| arrow_hit_1 | 0.251 | 0.117 | -6.6 | 0 | level |
| arrow_hit_2 | 0.251 | 0.129 | -5.8 | 0 | level |
| arrow_shot_1 | 0.224 | 0.158 | -3.0 | 0 | ok |
| arrow_shot_2 | 0.224 | 0.166 | -2.6 | 0 | ok |
| built_1 | 0.316 | 0.311 | -0.1 | 0 | ok |
| collapse_1 | 0.398 | 0.415 | +0.4 | 0 | ok |
| collapse_2 | 0.398 | 0.400 | +0.0 | 0 | ok |
| death_1 | 0.282 | 0.281 | +0.0 | 0 | ok |
| death_2 | 0.282 | 0.272 | -0.3 | 0 | ok |
| death_3 | 0.282 | 0.283 | +0.0 | 0 | ok |
| defeat_1 | 0.355 | 0.353 | +0.0 | 0 | ok |
| gold_1 | 0.063 | 0.066 | +0.4 | 0 | ok |
| hammer_1 | 0.251 | 0.141 | -5.0 | 0 | level |
| hammer_2 | 0.251 | 0.116 | -6.7 | 0 | level |
| hammer_3 | 0.251 | 0.149 | -4.5 | 0 | level |
| order_no_1 | 0.282 | 0.282 | +0.0 | 0 | ok |
| order_ok_1 | 0.224 | 8.066 | +31.1 | 38 | level, over full scale |
| order_ok_2 | 0.224 | 0.225 | +0.0 | 0 | ok |
| place_1 | 0.355 | 0.279 | -2.1 | 0 | ok |
| select_dwarf_1 | 0.224 | 0.180 | -1.9 | 0 | ok |
| select_elf_1 | 0.178 | 0.178 | +0.0 | 0 | ok |
| select_human_1 | 0.224 | 0.224 | +0.0 | 0 | ok |
| select_orc_1 | 0.282 | 0.280 | -0.1 | 0 | ok |
| select_undead_1 | 0.224 | 0.223 | +0.0 | 0 | ok |
| siege_1 | 0.398 | 0.335 | -1.5 | 0 | ok |
| siege_2 | 0.398 | 0.399 | +0.0 | 0 | ok |
| sword_1 | 0.316 | 0.194 | -4.2 | 0 | level |
| sword_2 | 0.316 | 0.212 | -3.5 | 0 | level |
| sword_3 | 0.316 | 0.156 | -6.1 | 0 | level |
| trained_1 | 0.282 | 0.281 | +0.0 | 0 | ok |
| ui_tap_1 | 0.200 | 0.096 | -6.3 | 0 | level |
| ui_tap_2 | 0.200 | 0.100 | -6.0 | 0 | level |
| victory_1 | 0.398 | 0.399 | +0.0 | 0 | ok |

## After: build of 629ecf85 plus the report draft (88036eda), 0 of 34 failing

Every cue is a PCM buffer at 24000 Hz, pairs with its file at correlation 1.000, is 0.0 dB from the file's peak, has no sample
over 1.0, the file's exact length, and 0.000 at both ends (full table: `.tmp/ai-054-sound/levels-after.json`).
`SOUND_LEVELS_OK`.

## Evidence

- Full fixture on the merged tree with AI-408: `AI004_OPENING_FIXTURES_SUCCEEDED` with `sound=1`
  (`unity/Logs/ai426-fix.log`). Pins 732 of 732 identical to `.tmp/pins-current.txt`.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=19413828` (`unity/Logs/ai426-web.log`).
- `Web.data.unityweb` 10783647 bytes, SHA-256 `ba3bdd95577052aa110ae08311a6162e9bd58712cf5ca3a750c8f1ae38915506`.
  `Web.wasm.unityweb` 8491898 bytes, SHA-256 `f1d6eeac61f55af52e12894f867b06f091b5bc5f799f930615af6ea96a816e03`.
- Size against `.tmp/ai-422/web2` (a7f06ba4): data +348207 bytes (10435440 before), wasm +4668 (includes AI-408's code).
- `check-sound.mjs` on the build: context running, the PLAY NOW tap starts the tap sound.

## Not verified

- Not heard by anyone. The samples are the approved ones, but ten cues were quieter and duller in the live build than in the
  WAV file the user listened to, so in the game they are now up to 7 dB louder than what was live.
- A full match was not replayed; only the tap was counted on this build. Real phones and iOS Safari (24 kHz buffers) untested.
- Ten voices playing at once can still add up past full scale at the browser's output; no limiter.

## Exact next action

Release `unity/Builds/Web` from `.tmp/ai-054`, then listen for an accepted order and a sword fight on a phone.
