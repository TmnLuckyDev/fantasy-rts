# AI-400e: painted projectiles and combat effects

Branch `c/ai-400e-effects`, worktree `.tmp/ai-400e`, base `c/ai-400c-ships-units` (`4fde9306`). Python (Pillow) only; no Unity code or asset was changed, nothing was imported, no Unity or Blender run.

The runtime inventory below was read from `ai-004-first-unity-match` (`10e74f7d`), which is newer than this branch (it has AI-305 damage numbers, AI-371 tower shots and AI-410).

## 1. What is drawn today

Sizes are screen pixels at 40 px per map cell. Unit art is about 1.04 screen px per art px there.

| effect | code | how it is drawn | size | life | seat colour | used by |
| --- | --- | --- | --- | --- | --- | --- |
| Arrow | `FirstMatchCombatFx.MakeArrow`, `SpawnArrow` | 32x4 texture, thin tan line | 44x6 | flight, 0.1 to 0.6 s | no | every ranged unit of all races (spear, axe, gun included), warships, towers |
| Boulder | `MakeBoulder` | 12x12 flat grey disc, tumbles | 33x33 | flight | no | Siege Engine, Siege Cannon, Thorn Ballista, Bone Catapult |
| Tower muzzle | `SpawnMuzzle` | the hit flash at 2.2 u above the tower | 32 | 0.1 s | no | towers |
| Hit flash | `MakeFlash`, `SpawnHit` | white disc with orange glow | 15 on a unit, 40 on a building | 0.1 s | no | every landed hit |
| Hit sparks | `MakeSpark` | 4 orange diamonds flying out | 9 and 5 | 0.23 s | no | every landed hit |
| Struck body tint and push | `Pose`, `Tint` | sprite lerps 25% toward red, shakes | the unit | 0.1 to 0.22 s | - | all |
| Sword and axe swing | `MakeSword`, `MakeAxe` | rotating sprite | 56 art px | 0.24 s | no | classic art Footman and Grunt only (painted units swing in their clip) |
| Death | `SpawnDeath` | painted death clip fades; classic sprite tips over | the unit | 0.95 s | yes | all units |
| Building collapse | `SpawnDeath` | painted d2 then rubble frame; ash ellipse; 3 orange puffs | ash 88x44, puffs 19 | 0.95 s | yes (rubble) | all buildings |
| Building fire | `MakeFlame`, `UpdateFire` | 2 or 3 teardrop sprites, bobbing | 20x28 (Hall x1.25) | while under 50% HP | no | all buildings, painted too |
| Smoke pip | `UpdateFire` | tinted soft blob rising over each flame | 10 to 17 | loop 0.9 s | no | same |
| Fire puffs | `SpawnPuff` | orange soft blob (0.6x and behind units when painted) | 11 to 14 | 0.55 s, every 0.15 to 0.3 s | no | damaged buildings |
| Undead corpse | `FirstMatchCorpseView`, `FirstMatchKindArt.CorpseSprite` | 14x9 bone stain | about 23x15 | 34 s | no | matches with an Undead seat |
| Human/Orc corpse blob and bar | `SpawnDeath` | - | - | - | - | not drawn: `UndeadCorpses` is set only by a fixture |
| Carried gold, wood, stone | `FirstMatchWorkerArt.Load` | 12 px character-grid sprites | 17x16, 20x14, 17x13 | while carried | no | all workers, painted too |
| Carried tools and stowed pick | `FirstMatchWorkerArt.Tool` | same | - | - | no | classic art only |
| Damage numbers | `FirstMatchRuntime.CombatHud` | GUI text | 13+ pt | 0.7 s | no | all hits (kept as is) |
| Order ripple, edge alert arrow, order marker, selection ring, attack brackets | CombatHud, Presentation, CombatFx | generated textures | - | - | ring yes | not part of this card |
| Spells and abilities | none | **nothing is drawn**; a cast only shows the generic order marker at the caster | - | - | - | all hero and unit abilities |

Casters (Druid, Necromancer, Support) deal no damage, so no caster fires a bolt today.

What stands out in `412-6-hitting.png`: the white disc on a hit is the brightest thing on the screen and covers the struck soldier; the arrows are bare lines.

## 2. Painted set

`art/out/ai400e/fx_atlas.png` (256x320), `fx_atlas_mask.png` (same layout, R = seat colour) and `fx_atlas.json`: 42 variants, 102 frames, 77 KB in all. Script: `art/effects/paint_fx.py`.

JSON is the environment sheet shape (`draw_scale`, `pivot_px`, `variants[] {name, frames[{x,y,w,h,ox,oy}], ms[], loop}`; y from the top) plus `cell` 96. Every variant has pivot (48,48) in its virtual cell. World scale of a sprite is `1.1 * 0.943` at 40 px per unit, as for units. There is no shadow png, so `FirstMatchEnvArt.Load` cannot read it as is: a small loader is needed.

Contact sheets in `art/out/ai400e/`: `scene.png` / `scene_1x.png` (today, redrawn from the code's sizes, beside painted, with the real painted units), `catalogue.png` (every frame), `abilities.png`.

## 3. Import list

Projectiles point to +x; the pivot is the centre; `ms` 0 = still frame. Size is art px of the largest frame.

| variant | size | frames x ms | seat | use (kind) | replaces |
| --- | --- | --- | --- | --- | --- |
| arrow | 24x8 | 1 | yes | Archer, Nera | arrow |
| arrow_bone | 24x8 | 1 | yes | Bone Archer, Grave Marksman | arrow |
| arrow_leaf | 26x8 | 1 | yes | Sylvan Archer, Forest Sentinel, Aelindra | arrow |
| quarrel | 20x8 | 1 | yes | Crossbowman | arrow |
| spear | 33x9 | 1 | yes | Spearman | arrow |
| throwing_axe | 18x18 | 4 x 60 | yes | Axe Thrower | arrow |
| shot | 18x8 | 1 | - | Thunderer | arrow |
| bolt_dwarf | 21x12 | 2 x 70 | - | Runebolt Gunner, Bromm | arrow |
| bolt_orc | 21x12 | 2 x 70 | - | Vesha Emberbow | arrow |
| bolt_undead | 21x12 | 2 x 70 | - | Malachar | arrow |
| bolt_elf | 21x12 | 2 x 70 | - | Aelindra while Moonshot is open | arrow |
| bolt_human | 21x12 | 2 x 70 | - | spare (no Human shooter is magical) | - |
| cannonball | 14x14 | 1 | - | Siege Cannon; Human, Orc, Dwarf, Undead warships | boulder / arrow |
| rock | 18x17 | 4 x 70 | - | Siege Engine (Human, Orc) | boulder |
| thorn_bolt | 36x10 | 1 | yes | Thorn Ballista, Grove Warship | boulder / arrow |
| skull_shot | 15x15 | 4 x 80 | - | Bone Catapult | boulder |
| tower_stone | 12x12 | 4 x 60 | - | all five towers | arrow |
| muzzle | 14x14 | 45, 80, 100 | - | Thunderer, Siege Cannon (turned to the shot); tower release | tower flash |
| hit_spark | 20x22 | 45, 45, 60 | - | melee hit | flash + sparks |
| hit_arrow | 15x14 | 45, 60, 80 | - | arrow, quarrel, spear, axe, thorn hit | flash + sparks |
| hit_stone | 42x26 | 60, 80, 100, 110 | - | rock, tower_stone, skull hit | flash + sparks |
| hit_shell | 26x22 | 50, 70, 100, 110 | - | cannonball, shot hit | flash + sparks |
| hit_magic_{human,orc,dwarf,elf,undead} | 22x20 | 50, 60, 80 | - | bolt hit; Arrow Storm and Grave Chill targets | flash + sparks |
| fire_small | 16x22 | 6 x 90 loop | - | building under 50% / 25% HP; pivot = flame base | `MakeFlame` |
| smoke | 21x21 | 4 x 180 loop | - | over flames; code raises, grows, fades it | blob smoke pip, fire puffs |
| collapse_dust | 82x47 | 90, 110, 140, 160, 180 | - | building destroyed; pivot = ground centre | 3 orange puffs |
| corpse_bones | 26x13 | 1 | yes, see note | Undead corpses | `CorpseSprite` |
| carry_gold / wood / stone | 16x18, 22x15, 19x16 | 1 | - | worker load | `FirstMatchWorkerArt.Load` |
| ability_ring | 92x92 | 1 | tint | flat on the ground, diameter = 2 x radius: War Cry, Arrow Storm, Stoneheart Aura, Siege Command, Windstride, Mend, Raise, Grave Chill | nothing |
| mark_shield | 14x15 | 1 | yes | over the head: Shield Wall, Stoneheart Aura | nothing |
| mark_rage | 14x16 | 1 | - | War Cry, Grave Might, Siege Command | nothing |
| mark_aim | 18x18 | 1 | - | Steady Aim, Moonshot | nothing |
| mark_speed | 17x14 | 1 | - | units under Windstride | nothing |
| heal | 19x20 | 4 x 110 | - | Mend target | nothing |
| raise | 26x23 | 4 x 110 | - | Raise the Fallen, on the corpse cell | nothing |
| chill | 24x17 | 4 x 120 | - | Grave Chill targets | nothing |

### Code changes the import card needs

1. New loader `FirstMatchFxArt` (the `SpriteOf` of `FirstMatchEnvArt` without the shadow): one atlas, seat materials from the `TeamSprite` shader for variants with mask; on only when `FirstMatchAtlasArt.Enabled`, so `?art=classic` keeps the old effects.
2. `SpawnArrow`: pick the variant by `st.kind`, scale `1.1 * 0.943` (today 1.1). Spinning variants play frames; drop the `k * 540` rotation for painted art. Lower the arc a little for flat shots (bolt, shot, cannonball).
3. `SpawnHit`: it gets only the victim today. Pass the attacker kind: `Resolve` has `st.kind`; `Land` needs `kind` added to `Flight` from `MatchMissile.kind`. Replace the flash and the 4 sparks with the one impact animation; keep the one-burst-per-victim-per-tick rule (`bigAt`) and the body tint. Fixtures read `ActiveFlashes`, `FlashSprite` and `SparkSprite`, so they need updating.
4. `UpdateFire`: animate `fire_small` and `smoke` instead of scaling one sprite; remove the orange `SpawnPuff` loop for painted buildings.
5. `SpawnDeath` (building): one `collapse_dust` item instead of the 3 puffs; keep the rubble ghost.
6. `FirstMatchCorpseView` and `FirstMatchWorkerArt.Load`: return the painted sprite. `MatchCorpse` has no team, so the rag gets one neutral material. The load positions in `WorkerMotion` were tuned for classic sprites; check them.
7. Abilities are new presentation: read `s.abilities.timers` (window open = `tick < activeUntil`, radius = `Ability.Radius / 32` cells) and `s.heroes.cry`; a change of `s.heroes.ready[team]` marks War Cry or Arrow Storm cast. Presentation only, no rule change.

## Relation to AI-045

AI-045 is "selection circles, order markers, hit flashes and spell glows". This art covers **hit flashes** (all impacts) and **spell glows** (ring, marks, heal, raise, chill). It does not cover selection circles or order markers, and AI-045 stays open until the art is imported, judged in a match and given its before/after sheets at 36 px and in grayscale.

## Not verified and weak

- Nothing was seen in the game. All judgement is from composited sheets; motion, rotation and frame timing were never watched.
- The "today" panel is a redraw from the code's sizes, not a screenshot.
- Smoke and collapse dust still read as clumps of round shapes in a still frame.
- The spark at full size (20x22) is about twice the old flash core; if fights get busy, scale it to 0.8.
- Stone for tower shots follows the card; towers with visible archers might look better with `arrow`.
- The grey grayscale readability of the bolts against water and dark forest was not checked.
- Provenance row A2-0413 is a draft without Art Director approval.

## Checkpoint 2026-12-23

Status: art finished and committed on the branch; not imported. Reproduce with `python art/effects/paint_fx.py` then `python art/effects/sheet_fx.py`.

Exact next action: a Unity card imports items 1 to 6 of the code list (abilities, item 7, can be its own card) on top of current `ai-004-first-unity-match` and judges a fight in a normal match.
