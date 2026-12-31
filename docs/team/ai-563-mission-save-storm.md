# AI-563 ? Saving at any moment of a mission

**Status** Headless verification passed. Unity gate pending. **Owner** Codex. **Base** `e645c386`, local `codex/gathered` with `int/batch7` already present. Runtime `4435414b`, fixtures and recovery messages `616c4e80`.

The campaign slot was cleared as soon as the result was recorded, even during closing dialogue. Cinematic dialogue restarted at the beginning of a scene, page position lived only in the HUD, and incompatible or malformed saves could be misidentified or reach the HUD.

Campaign saves now preserve dialogue line and page, including a skipped or completed scene. Victory and defeat remain resumable until the player acknowledges the result. Progress recording still retries. Save loading validates mission identity, map and dialogue references, distinguishes unsupported versions, and reports recovery from an earlier save. Backups stay within the same mission.

**Measured** MissionLab on Windows 10 and .NET 5 (SDK 5.0.401), using the production file store with substitute JSON. All 24 Easy, Normal and Hard pairs ended in Victory with the same tick and hash. The 15,819 reloads included 15,425 tenth-tick checkpoints from tick zero, each outcome tick, 247 dialogue checkpoints including 39 closing lines or scenes, nine crossing runs including live ferry passengers, twelve construction runs and a fallen-hero check in every pair. A separate Hard Delve defeat at tick 2,044 matched at `75742f89ce0ebdf5`.

| Mission | Easy end hash | Normal end hash | Hard end hash |
| --- | --- | --- | --- |
| c1-01 | `d3b9c9ed1ed0d0fe` | `4015bd793b5dc2ab` | `2d311bfa959be081` |
| c1-02 | `ed692e219fced20d` | `83817550c8a8c11f` | `00eb0fa402c7b3f2` |
| c1-03 | `fa26692bf5a4ec3b` | `60fe843f3dae8104` | `3ce9781635193190` |
| c1-04 | `6acfc0787e29c510` | `388191396f9d7fcf` | `61b7004d35a4c76c` |
| c1-05 | `715986fa63578ef7` | `d1156847a8724029` | `6b53cb4d1efa3b24` |
| c1-06 | `305e5acb22c4eceb` | `ec8f277adcc73018` | `d16fbdb52cad5aaa` |
| c1-07 | `36d761f66740b9f9` | `ace2ac2d9b0a156a` | `cdb9dba7a7b26b9e` |
| c1-08 | `381e2751bba15f68` | `807e3e3edfe4eccc` | `3a2c451910e805f3` |

Empty, malformed and unsupported-version files returned clear messages. Wrong-map and wrong-mission cases were refused, and same-mission backup recovery passed. The existing campaign save and opening-mission fixtures passed. The WebGL storage branch compiled with .NET stand-ins. No expected match hash moved in the paired runs or was edited.

Unity 6000.6.5f1 still needs the full editor fixture and the WebGL player at a mobile viewport, using actual Unity JSON and storage. Confirm that backgrounding during closing dialogue resumes on the same line and page, that the result remains available, and that recovery messages fit.

**Next action** The coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on this branch.
