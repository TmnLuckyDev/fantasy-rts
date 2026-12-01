# Ash & Iron Unity bootstrap

Open this directory with Unity `6000.6.5f1`.

Install that editor with **Android Build Support**, including Unity's bundled Android SDK, NDK, and OpenJDK components. The command below assumes the repository root is the current PowerShell location and resolves the Unity project explicitly.

The versioned `Assets/Editor/SmokeBuild.cs` entry point prepares the portrait ARM64 Android settings and builds a development smoke APK to:

`Builds/Android/AshAndIron-Smoke-Development.apk`

From PowerShell:

```powershell
$unityProject = (Resolve-Path '.\unity').Path
New-Item -ItemType Directory -Force (Join-Path $unityProject 'Logs') | Out-Null
& 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' `
  -batchmode -nographics -quit `
  -projectPath $unityProject `
  -executeMethod SmokeBuild.BuildAndroidDevelopment `
  -logFile (Join-Path $unityProject 'Logs\smoke-build.log')
```

`Builds/`, `Library/`, `Logs/`, `Temp/`, and per-user settings are intentionally ignored. The Phaser/Capacitor application remains at the repository root and is independent of this project.
