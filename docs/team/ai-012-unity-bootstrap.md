# AI-012: Unity project bootstrap

**Owner:** Game Coder  
**Editor:** Unity 6000.6.5f1 (`3ff58d469c8a`)  
**Target:** Android development APK, portrait, ARM64, minimum Android 12 / API 31  
**Status:** Done; scaffold, batch compile, development APK and static APK inspection passed

## Milestone checkpoint: reproducible scaffold

The new Unity project is isolated under `unity/`; the existing Phaser/Capacitor application remains unchanged. The versioned project currently contains:

- a minimal package graph: built-in Android JNI and 3D physics modules, plus Android JNI's built-in JSON dependency in the generated lock file;
- a real `Assets/Scenes/Smoke.unity` startup scene with a camera, directional light, rendered cube and compiled rotation behaviour;
- `SmokeBuild.PrepareProject` and `SmokeBuild.BuildAndroidDevelopment` entry points in versioned editor code;
- registered startup scene and Android settings persisted to `ProjectSettings`;
- project-local ignore rules for `Library`, `Logs`, `Temp`, `UserSettings`, local builds and IDE output.

Persisted Android choices are application ID `com.ashandiron.unity.smoke.dev` (distinct from Capacitor's `com.ashandiron.game`), portrait only, IL2CPP, ARM64 only, minimum SDK 31, automatic installed target SDK, and development-build output at `unity/Builds/Android/AshAndIron-Smoke-Development.apk`.

### Scaffold validation

The project was created and prepared without a visible editor window:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' `
  -batchmode -nographics -quit `
  -createProject 'C:\projects\Ash and Iron\unity' `
  -logFile 'C:\projects\Ash and Iron\unity\Logs\bootstrap-create.log'

& 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' `
  -batchmode -nographics -quit `
  -projectPath 'C:\projects\Ash and Iron\unity' `
  -executeMethod SmokeBuild.PrepareProject `
  -logFile 'C:\projects\Ash and Iron\unity\Logs\prepare.log'
```

Actual result: both invocations returned successfully. The prepare log contains `AI012_PREPARE_SUCCEEDED scene=Assets/Scenes/Smoke.unity`, no C# compiler error, and Unity's return code 0. `ProjectVersion.txt` pins 6000.6.5f1; `EditorBuildSettings.asset` enables only the smoke scene. Approximately 72.9 GiB remained free on `C:` before the Android build.

A final clean-cache check copied only `Assets`, `Packages`, and `ProjectSettings` to a uniquely named temporary directory and opened it with `-batchmode -nographics -quit`. Unity restored the minimal package graph, imported the project, compiled both C# assemblies, and exited with return code 0. This verifies that the checked-in inputs do not depend on the repository's ignored `Library` cache.

## Android development build

The first repository build was launched headlessly and allowed to progress through Bee/IL2CPP and Gradle:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' `
  -batchmode -nographics -quit `
  -projectPath 'C:\projects\Ash and Iron\unity' `
  -executeMethod SmokeBuild.BuildAndroidDevelopment `
  -logFile 'C:\projects\Ash and Iron\unity\Logs\android-smoke-build.log'
```

The build progressed normally through Android SDK/NDK/JDK detection, C# compilation, IL2CPP/Bee generation and Gradle `assembleDebug`. It completed in about five minutes with `AI012_ANDROID_BUILD_SUCCEEDED` and Unity return code 0. No Gradle intervention was needed.

Generated output (intentionally ignored):

- `unity/Builds/Android/AshAndIron-Smoke-Development.apk`
- size: `25,884,168` bytes on disk (non-empty; Unity reported `146,076,770` uncompressed build bytes)
- SHA-256: `A876B001BC38EE6A7E44A73F07A9D00FE8979B4533927C89E1C154E245886BC6`

Static inspection used the bundled Android build-tools `aapt.exe` plus archive listing:

```powershell
& $aapt dump badging $apk
& $aapt dump xmltree $apk AndroidManifest.xml
tar -tf $apk | Select-String '^lib/'
```

Verified APK facts:

| Property | Actual evidence |
| --- | --- |
| Package/version | `com.ashandiron.unity.smoke.dev`, version name `0.0.1`, code `1` |
| SDK | minimum 31 (Android 12 baseline), target/compile 36 from the installed SDK |
| Orientation | manifest `screenOrientation=1` (portrait) and required `android.hardware.screen.portrait` feature |
| ABI | `native-code: 'arm64-v8a'`; archive contains only `lib/arm64-v8a/*`, including `libil2cpp.so` and `libunity.so` |
| Entrypoint | launchable `com.unity3d.player.UnityPlayerGameActivity` |

No APK was installed or launched. ADB independently reported zero connected devices, so physical rendering, touch, lifecycle and performance remain AI-011 work. Static scene evidence establishes that the versioned scene contains a camera, light, mesh renderer and compiled rotating behaviour; it does not replace a device visual test.

## Final checkpoint

- **Completed:** reproducible Unity 6000.6.5f1 project, checked-in smoke scene and behaviour, minimal package lock, Android settings, repeatable build entry point, successful ARM64 development APK and manifest/archive validation.
- **Files:** all implementation is under `unity/`; this report is `docs/team/ai-012-unity-bootstrap.md`. Phaser/Capacitor files were not changed.
- **Local state:** Unity caches, logs, IDE artifacts and APK outputs are ignored. About 72.1 GiB remained free on `C:` after the build.
- **Limitations:** no device or emulator launch; Windows cannot validate the installed iOS module with Xcode.
- **Exact next action:** AI-004 adds the fixed AI-009 gameplay slice to this project while preserving the build command; once an APK exists, AI-011 installs it on the agreed Pixel 3 / Android 12 device and runs the mobile acceptance matrix.

The normal build consumes the existing registered scene and does not regenerate or overwrite it. `PrepareProject` remains an explicit recovery/scaffold command only. On a fresh clone, create the ignored `unity/Logs` directory before passing a relative log path.
