# AI-469 Big fights read better

Branch `c/ai-469-big-fights`. Drawing only: no rules, Quantum, saves, checksums, selection or tap rules. Not pushed, not released.

## Verdict

**Better, not solved.** Own and enemy are now told apart at a glance, also in grayscale, each body shows somewhat more, and the own hero is
found. A 20 against 20 fight is still a dense heap: single archers at the back and single hurt units are not easy to pick out.

## Ideas

| Idea | Result | Why |
| --- | --- | --- |
| A. Smaller bodies in a crowd (down to 82 percent, eased over 0.5 s) | Kept | Visible share of each body 67 to 74 percent. Modest in pictures. Hero, ships, workers and buildings keep their size. |
| B. Light seat outline on own units in a crowd (shader, 2 texels) | Kept | Clearest gain, most of all Elf against Undead. A shape and value cue that survives grayscale. Enemy keeps the dark outline and its ember ring. Busy where many own units overlap. |
| B. Seat-colour ground ring for own units | Not tried | Ground rings are hidden under the heap (that is what the enemy ring shows). |
| C. Hero sorted one cell nearer, one gold mark while it fights | Kept | Hero visible 74 to 94 percent (Human), 64 to 90 (Elf). |
| C. Thinner, narrower bars in a crowd | Dropped | Bars cover about 1 percent of the bodies; no visible difference. Bars already sit above bodies and show only on hurt units. |
| D. Smaller impacts, smaller and weaker fallen bodies | Dropped | No measurable difference, hardly visible. Impacts and numbers already shrink since AI-455. Projectiles were not changed. |
| Own idea: enemy bodies a shade darker in a crowd (76 percent) | Kept | Grayscale contrast; small by itself, adds to the outline. |

## Numbers

Software picture in the editor (lab only, `.tmp-lab/ai469/Tmp469.cs`): staged 20 against 20 with a hero each, ticks 50 to 240 every 10th,
unit bodies and bars only, no buildings. Contrast is (own - enemy) / (own + enemy) of the mean grayscale value of the visible body pixels.

| | Human against Orc, before / after | Elf against Undead, before / after |
| --- | --- | --- |
| Visible share of each body | 67.5 / 74.4 percent | 66.8 / 74.7 percent |
| Bodies at least half visible | 71.5 / 75.6 percent | 76.4 / 80.9 percent |
| Own hero visible | 74.3 / 93.9 percent | 63.7 / 90.3 percent |
| Grayscale contrast | -0.054 / +0.137 | +0.026 / +0.236 |

Frame cost (`RunFightCost`, 100 fighting units, three alternated pairs, this desktop with other work running): median 3.84 ms before,
4.03 ms after; the fastest runs 3.55 and 3.65. 40 units: median 1.91 and 2.07. The spread between equal runs is larger than the difference, so
it is at most about 0.2 ms here and not proven to be zero. The GPU cost of the outline (four more texture reads on own units in a crowd) is not
measured. The first version cost 0.7 ms (neighbour count every frame, atlas lookups); it now counts every 4th frame and asks once per unit.

## How it works

- `FirstMatchMotion.Density`: other fighters inside 1.3 x 1.5 cells, eased 0 to 1; a duel is 0.
- Touch area: `FirstMatchTapPick.Grow` gives the smaller drawing its full-size rect again. A visible pixel under the finger still wins.
- Outline: `TeamSprite` `_Rim`, on above density 0.3 and off below 0.08.
- The raised hero moves along the view axis only (orthographic camera), so it stays on its spot on screen; the tap tie-break follows.
- `?art=classic`: nothing changes (all of it needs the painted unit).

## Verification

- `RunOpeningEconomy` on `HEAD`: `AI004_OPENING_FIXTURES_SUCCEEDED` with `big_fight=1` and `fight_read=1`; pins 1046 of 1046, none changed
  (the four raw differences are load times in `AI302B_ATLAS_LOADED`, which the baseline masks). `uncalled.py`: only
  `VerifyAi095UnknownKindFallback`, not from this card.
- Web build of the final code: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=19208533`; `Web.wasm.unityweb` SHA-256
  `200acfc473b3874f900f818d16846f925d8c439eb177a876cfe575c484837bd7`, `Web.data.unityweb`
  `aba5daa7591601702f5d4bb16c893cab9b56a7e0d9b88b68a8e4d89d117062a3`. Three builds used. Agent worktree build: never release from it.
- `?art=classic`: a staged 20 against 20 shows no outline, mark or size change (`classic/`).

## Not verified

Phone or GPU frame time; a person watching the fight move (eased sizes, outline switching on, hero passing in front); taps by finger in a
real crowd (only the rect math has a fixture); online view; Dwarf; own colours other than blue and teal (Orc, Dwarf and Undead as own side).

## Weak points

- Outlines of overlapping own units merge into a light mesh, and thin weapons get the outline too.
- The raised hero can cover the soldier in front of it, and may draw over a building edge less than one cell in front.
- The enemy shade lowers the enemy's own detail a little.
- A crowd of only own units at an enemy building also gets the outline, where no side needs telling apart.
- The large pale shapes of flashing and fallen Undead still cover much of a heap.

## Pictures

`.tmp-lab/ai469/` (not committed), 360x640 at device scale 2: `before-after.png`, `before-after-far.png`, `before-after-gray.png`,
`before-after-other.png` (duel and buildings); all frames in `before/` and `after/`; `fight.mjs` stages them. "Before" is the experiment
build with every change switched off, which draws as `main` does.

## Next action

game-playtester watches Human against Orc and Elf against Undead 20 against 20 on a phone (serve this worktree's `unity/Builds/Web` with
`node unity/scripts/serve-web.mjs 4293`) and says whether the own outline is calm enough in motion.
