# AI-197 Art review, milestone 13 (2026-12-14)

Reviewer: Art Director. Build: M13 on http://localhost:4220/ (frozen `.tmp/playtest13-20261214`), Playwright Pixel 7 touch, 412x915, normal gameplay zoom (ortho 12.8). Not committed.

## Capture method and limits
Source PNGs for these kinds do not exist; the art is procedural in `FirstMatchKindArt.cs`. To see them in the real renderer at real zoom I injected a modified save (extra team-0 units of every kind next to the Town Hall) into the page's own IndexedDB PlayerPrefs and resumed. Drivers: `.tmp/ai197/inject2.mjs` (injection by same-session reload), `.tmp/ai197/pp.mjs`. Injected hp is arbitrary, so the flames and `HP 300 / 165` seen on buildings and panels are an artifact of the injection, not defects.

Screenshots (all `.tmp/ai197/`): `a1.jpg` (units, 4 rows), `a3.jpg` (buildings plus units), `a4.jpg`/`a5.jpg` (ships and buildings), `sel-aldren.jpg` (hero selected, HUD with full button card), `sel-siege.jpg`, `sel-knight.jpg`, `m0.jpg` (crowded pile).

Not obtained (unverified): team-1 (red) versions of Knight/Crossbowman/Siege/Stables/Harbor/Settlement/ships (the minimap jump did not land on the enemy base; owner colour of those kinds is read only from the blue captures plus the fixed-race orc kinds), real water placement for Harbor/War Port/ships, walk/attack frames, grayscale pass done by eye only, performance, audio.

## Verdicts per criterion
- Silhouette and role: revise (Crossbowman vs Archer, Nera/Vesha cloak box, Knight vs Aldren).
- Team colour readability: pass for buildings and large units (blue roofs/tabards, red roofs/cloaks); revise for Axe Thrower and Ogre (red is shorts only, small area) and ships/Siege (single small blue tab).
- Scale versus existing units/buildings: pass overall, revise Siege Engine and Barracks vs Stables.
- Style consistency (hand-painted pixel look, dark outline, warm highlights): pass; Settlement and Stables slightly softer/lower contrast than the Hall.
- Bottom HUD vs art style: revise (see HUD section).
- Crowded fight occlusion: unverified (`m0.jpg` shows a pile only; heroes and Ogre dominate smaller units).

## Findings by kind
1. Crossbowman (`crossbow`, Blade frames): at gameplay zoom it is a blue hooded archer with a bow, almost the same silhouette and palette as Archer (top-left of `a1.jpg`). The defining feature, a horizontal crossbow, is lost. Make the weapon a horizontal stock held across the chest, add a quiver/pavise or a visible helmet plume, and shift to a different upper-body value than Archer so they separate in grayscale.
2. Nera and Vesha (`nera`, `vesha`): the cloak is a full rectangle with a bright gold outline, so the figure reads as a framed board or banner and the body and bow vanish. Taper the cloak (wider at the hem, narrow at shoulders), break the rectangle with a diagonal hem and bow/quiver silhouette outside it, and keep the gold hero glow to the feet and head only, not a full box.
3. Knight vs Aldren (`knight`, `aldren`): same silver plate and blue tabard; only the crown and outline separate them. Give Aldren a distinct profile feature (tall plume, cape trailing sideways, banner or warden staff) and keep the Knight helmet plain. Gorak versus Ogre has the same issue but is better because of the horned crown.
4. Axe Thrower (`axethrower`): the red appears only on the sash and a headband (about 4 px), so ownership is weak and it reads brown. Add a red cloth shoulder/loin area of at least 8 px height. Ogre has the same issue (red only on shorts): add a red war-paint or shoulder cloth.
5. Siege Engine (`siege`): small relative to the Ogre/heroes and its team tab is a 2 px blue patch. Enlarge the sprite about 20 percent (it should read as a heavy unit), and add a team-coloured banner plus shield on the frame.
6. Stables (`stables`): the horse-head signage is about 6 px and the roof blue is dark, so it looks like a generic house next to Barracks. Add a visible fence/paddock and a larger horse silhouette on the gable. Barracks looks smaller than Stables and Harbor; check footprint ratios so tier-2 buildings are not larger than the HQ-adjacent barracks.
7. Ogre Den: strongest read (skull mouth, red roof); no change except confirm the red roof stays when owner is the blue-team player (it is fixed-race art, so owner is only distinguishable by race; see note below).
8. Harbor/War Port: read well as docks (Harbor with crane/mast, War Port with palisade spikes and skull). Shown on land only here; verify on water that the waterline shadow sits on the shore edge.
9. Settlement: reads as a house with crates and a flag, clear but visually weaker than other buildings (no tower, low roof). Add a taller watch post or banner pole so it is findable from the minimap distance. Its team colour follows owner (verified blue only).
10. Transport Ship / Warship: clear sails and rams, nice scale. Warship team colour is a row of small blue shields, which may vanish in a fight; add a coloured sail stripe. Both look good against grass here; check them against dark water.
11. Heroes' gold glow plus selection ring: selection ring (gold, under Aldren in `sel-aldren.jpg`) is clear but covers the feet; acceptable.

Note on ownership: orc-kind painted sprites keep red clothing even when owned by team 0 (they use `FixedRace`), and human kinds keep blue. In Human vs Orc this equals team colour, but a mirror or ally match would not show ownership. Mark as a design risk; add a small team-colour tab (banner/ring) independent of race if mirror matches are planned.

## Bottom HUD vs art style
- Gold rule: the top bar's heavy orange-gold frame and the bottom panel's thin gold hairline do not match; the top reads as a different material. Match stroke weight (2 px gold, darker inner line) on both.
- Button tiers: Retreat and Stop have red-tinted fill, Attack bold white, Move and Attack Move dimmer grey text, War Cry/Board white. The tiering is only text brightness, so Move looks disabled. Use consistent label brightness and tier by fill/trim (primary gold trim, danger red trim, neutral dark).
- Unit panel: the name line (`SIEGE ENGINE #103`, `ALDREN THE WARDEN`) touches the top border of its box and is smaller than HP; the DMG line is smaller still (about 12 sp equivalent). Raise it to the 14 sp minimum, give the name a 4 px top margin.
- Flat dark rectangles with 1 px gold trim sit next to rich painted sprites; add a subtle inner bevel or stone/leather texture to buttons, and a small icon on primary orders, to bring them to the same painted level. Top-bar message area is a large empty block; reduce height or use it for the order hint.
- Resource row: legible, good contrast; keep.

## Ranked fix requests
1. `FirstMatchKindArt.cs` `Crossbowman`: new horizontal-crossbow silhouette and different value from Archer. (Blocker for role recognition.)
2. `FirstMatchKindArt.cs` `Nera`, `Vesha`: taper the cloak, remove the full-body gold box. (Blocker; they look like signs.)
3. `FirstMatchKindArt.cs` `AxeThrower`, `Ogre`, `Siege`, `Warship`: enlarge team-colour areas to at least 8 px, readable in grayscale. (Blocker for ownership by colour alone.)
4. `FirstMatchHud.cs` / `FirstMatchCommandCard.cs`: unify label brightness, fix the unit-panel name clipping and 14 sp minimum, match the gold rule weight top and bottom. (Polish blocker for HUD hierarchy.)
5. `FirstMatchKindArt.cs` `Aldren`/`Knight` and `Stables`/`Settlement`: differentiate hero from Knight by profile; make Stables and Settlement more identifiable. (Optional.)

Optional: add an owner tab independent of race for mirror matches; give buttons a bevel or texture.

## Retests
After fixes: capture 412x915 with team-1 copies of every kind, a grayscale crop of the unit rows, one 4-unit fight, Harbor/War Port/ships on real water, and the HUD with a hero selected. Use `.tmp/ai197/inject2.mjs` (fix the enemy-camp camera jump first, tap the minimap near x 1000-1050, y 1980 in a 1082x2402 shot) to repeat the injected comparison.
