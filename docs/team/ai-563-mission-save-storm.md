# AI-563 ? Saving at any moment of a mission

**Status** In progress. **Owner** Codex. **Base** `e645c386` from local `codex/gathered`, which already contains `int/batch7`.

The campaign slot was cleared as soon as the result was recorded, so closing dialogue and the result could disappear on reload. Cinematic dialogue restarted at the beginning of a scene, and text pagination was held only in the HUD. A save from an unsupported version could appear damaged, and malformed dialogue data could reach the HUD.

Campaign saves now keep dialogue position and terminal state until the player acknowledges the result. Result recording still retries independently. Save validation checks the mission map and dialogue references, shows distinct messages for unsupported versions, and limits backup rotation and recovery to the same mission.

MissionLab builds with .NET SDK 5.0.401 on Windows and uses the production file store with a substitute for Unity JSON. The full eight-mission, three-difficulty run is in progress. No expected match hashes have been edited.

Unity 6000.6.5f1 still needs to show actual JSON and player-storage recovery on the mobile build, including the closing dialogue, result, and campaign progress after backgrounding.

**Next action** Collect the completed `MissionLab --save-storm` result and record the per-difficulty comparisons.
