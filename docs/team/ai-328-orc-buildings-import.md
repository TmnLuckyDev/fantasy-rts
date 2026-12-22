# AI-328 Orc building atlas import (technique D)

## Checkpoint 2026-12-22 (Game Coder)
- Status: Done, committed on c/ai-328-orc-buildings-import (not pushed). Presentation only, behind `?art=atlas`.
- Art: art/out/ai316 (c/ai-316-orc-buildings 2753621) -> unity/Assets/AshAndIron/Art/Wave2/Orc/Buildings/Resources/orc_<name>_{atlas.png,atlas_mask.png,atlas.json,shadow.png} (28 files), metas cloned from the Human building importer settings with new GUIDs. Each atlas carries idle, c1-c3, d1, d2 and rubble clips (all states used the same way as the Human set). mask_p8 and checks not imported.
- Kind mapping (Orc ids are Orc-only, so HasBuilding requires an Orc seat for them): hall = Great Hall, barracks = War Barracks, farm = Boar Farm, tower = Watch Tower, range = Hunting Grounds, smithy = War Forge, den = Ogre Den. Every Orc building kind has an atlas except the shared Wall and Settlement and the War Port (no art in AI-316, default art); every atlas has a kind.
- Seat colour: FirstMatchSeatColour (Orc = Vermilion). Occlusion: Get() writes stencil 1 for every BuildingAtlases key, so the Orc buildings occlude like the Human ones; verified in the capture (units behind the Great Hall show the seat silhouette).
- ?bshow: now race-aware (any race Hall, kinds by Role); `?bshow=1&seat=orc,human` shows the six Orc buildings plus the Ogre Den, `bshow=2` the construction and damage states.
- Validation: RunOpeningEconomy exit 0, AI004_OPENING_FIXTURES_SUCCEEDED printed (no new rule, no new key); pins 587 lines, 0 diff vs .tmp/pins-current.txt. Dev web build AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=59259303; served on 4256 (stopped); check-web.mjs --mobile `?art=atlas` PASS in 15857 ms. Provisional until the commit SHA is frozen.
- Captures (412x915, dpr 2) in unity/Logs/ai328-shots/: bshow-orc, bshow-orc-states, orc-base, orc-silhouette (`?seat=orc,human&cshow=1`), orc-base-default (default art for comparison). Script: unity/scripts/shot-orc-buildings.mjs.
- Weak spots: the Orc building scale reuses the Human BuildingScale (.71); the Great Hall and Barracks read large next to the Ogre/Grunt. Wall, Settlement and War Port stay default art. No per-building footprint check was done beyond the showcase.
- Next action: art-director / game-playtester review of the captures on port 4256 build (restart serve-web from .tmp/ai-328), then merge.
