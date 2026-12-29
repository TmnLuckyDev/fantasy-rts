# AI-499 Weapons swing and soldiers fall

Branch `c/ai-499-swing-fall` (base int/batch5 `b1cbb588`). Drawing only: no rule, timing, save, online or pinned line was touched.

## What was wrong

- The painted soldiers had no swing shape. The sword and axe swing sprite ran only with `?art=classic`; painted units only leaned and stepped,
  and that movement is halved in a crowd (AI-476), so a blow looked like standing.
- A fallen body was there (death clip, 1.8 s), but the clip is a small crouch, drawn under every living unit: in a heap it was a dim smudge.
- No mark showed where a soldier had died (corpse marks exist only for a switch that is off).

## Changes (`FirstMatchCombatFx.Fall.cs` and a few lines in `FirstMatchCombatFx.cs`)

- Melee: a thin trail sweeps from the attacker toward the victim, starting when the hit lands, 0.18 s. At most 10 at once, 6 in a big fight.
  Ranged and siege keep their projectiles.
- Death: the body tips 72 degrees over 0.3 s, away from the blow (ships and siege machines do not tip), then holds and fades as before.
- A small cross in the side's colour lies on the ground, under all units: 2.5 s, then 1.5 s fade. At most 24. No mark for ships or buildings.
- Fog: nothing new for an enemy in unseen land; enemy bodies and marks hide when their land goes dark. The player's own fallen stay visible
  (their death often takes the only sight of that spot).
- Calm effects: no trail, no tipping, the mark is dimmer. Items are pooled; a rematch or load clears them.

## Checks

- `quick.sh ai-400f` with VerifySwingFall, VerifyBigFight, VerifyHits, VerifyTapArea, VerifyFightRead, on `266ed35c`:
  `ONE_TEST_OK swing_fall=1 big_fight=1 tap_drawn=1 crowd_wash=1 hits=1 tap_area=1 fight_read=1`. `cf281a15` changed only look and size
  constants after that and was not rerun. The whole fixture and pins were not run.
- Development Web build of `cf281a15`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=70831829` (two builds; the first showed the trail as
  a solid moon shape).
- Cost: in the editor one effects update takes 0.06 to 0.09 ms with both pools full (20 against 20), 0.005 ms empty.
- Browser, 20 against 20, 360x640, four 10 s runs each, alternating, on a busy machine: median 16.7 and p95 33.3 to 33.4 ms in all eight runs.
  Mean 20.4 after and 18.1 before (runs 17.8 to 23.1 against 17.7 to 19.2). **A cost is not ruled out.** The before build is AI-494's lab build,
  so the two differ in more than this card. Repeat on the joined version on an idle machine or a phone.

## Pictures (not committed, `.tmp-lab/ai499/`)

`ab-small-360.png`, `ab-small-412.png` (five against five), `ab-ho-360.png`, `ab-ho-412.png` (Human against Orc, 20 each), `ab-eu-360.png`
(Elf against Undead). Left before, right after. All frames: `shots/`, `small/`. The clock is stepped, so the two sides differ slightly in moment.

## Weak

Better, not solved. In a small fight blows and deaths are clear. In a 20 against 20 heap the trail is pale and easy to miss, many marks are
covered, and a body that has just tipped over still looks much like a living soldier. Not seen: a phone, a person watching it move, Dwarf,
heroes dying, online view, calm setting in a browser.

## Next action

Coordinator: merge the branch, run the whole fixture, and have the user or playtester watch one fight on a phone.
