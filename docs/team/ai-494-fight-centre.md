# AI-494 Who is who in the centre of a fight

Branch `c/ai-494-fight-centre` (base `bcffc05c`), code in `f300a57e`. Drawing only: no rule, hash, save, input or online change.

## What made the centre unreadable

| Cause | Evidence (staged 20 against 20, 360x640) | Done |
| --- | --- | --- |
| Enemy bodies show their own colours (hide, green skin, bone), so half the heap has no side | Orc and Undead columns in the base pictures | Wash |
| A hit flash cuts pale shapes out of the heap, own or enemy, often see-through looking | pale archer and Grunt in the base pictures | Weaker |
| Bodies covering each other, long spears and bows crossing them | all pictures | Not solved (positions and art) |
| Health bars, damage numbers, fallen soldiers | switching each off changed little | Left |

## Changes

- In a crowd the enemy's whole body leans to its own seat colour (`FirstMatchFightRead.Wash`, up to 55 percent, eased with the crowd density).
  A duel is drawn as before. Off with the CLEAR colours setting, which has its own tint.
- The hit flash in a crowd is 0.1 (was 0.25, and 0.36 at the edge of a heap); any crowd counts.

Tried and dropped: side-coloured ground pools (hidden under the heap, muddy at the front), a side-coloured rim on enemies (not visible on
red bodies), a stronger wash of 75 percent (big Grunts became dark lumps).

## Result

**Better, not solved.** The enemy reads as one red or purple mass against blue or teal, so where each side stands is visible; gain is largest
for Orc and Undead, small in the mirror match (already red). Single soldiers in the middle are still hard to pick out. My score for telling
sides apart in the centre: 4 to 5.5 of 10.

## Pictures (not committed, `.tmp-lab/ai494/`)

`ab-ho-360.png`, `ab-ho-412.png` (Human against Orc), `ab-eu-*` (Elf against Undead), `ab-hh-*` (mirror). Left is before, right after; three
moments. Raw frames in `shots2/`, candidates in `s2-ho.png`, `s2-eu.png`. They come from a development build with URL switches
(`lab.diff`) at flash 0.08, not from the final code (0.1). The clock is paused, but hit moments differ a little between loads.

## Checks

- C# compile of runtime and editor code (csc with Unity's response files): exit 0.
- **No fixture run.** The queue gave no slot for `VerifyBigFight`, `VerifyHits`, `VerifyTapArea`, `VerifyFightRead`. `big_fight` has one new
  check, key `crowd_wash=1`, never run. No pin change expected except that key in the marker.
- No build of the final code.
- Frame time, browser, 40 fighting units, lab build, three alternated pairs: median 16.7 ms in all six, mean 16.67 to 16.74 off and 16.74 to
  17.31 on. Capped by the screen rate, so it only shows no large cost.
- Taps, fog: no geometry or visibility code changed; only the colour of units already drawn.

## Not verified

The fixtures; a phone; a person watching it move; online view; Dwarf; other seat colours as enemy; CLEAR colours in a browser.

## Next action

Run `.tmp/coordinator/quick.sh ai-400f 'VerifyBigFight(k); VerifyHits(k); VerifyFightRead'` or the whole fixture on the joined version.
