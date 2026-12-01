# AI-008: Unity mobile toolchain preflight

**Checked:** 2026-12-01 on Windows 10.0.19045  
**Status:** Editor and bundled Android toolchain are ready for project bootstrap; a complete Android APK is not yet proven.

## Scope and isolation

The tracked checkout contained no Unity project when this preflight began. The preflight used a uniquely named throwaway project under `%TEMP%`. The installed editor and modules were used as configured, with the existing Unity Hub process left running.

## Results

| Check | Expected | Actual |
| --- | --- | --- |
| Editor | Unity 6000.6.5f1 exists | Pass: executable file version `6000.6.5.4191629`; engine log reports `6000.6.5f1 (3ff58d469c8a)` |
| Modules | Android required; iOS/WebGL inventory | Pass: `AndroidPlayer`, `iOSSupport`, `WebGLSupport`, and Windows standalone playback engines present |
| License / batch mode | Headless editor can obtain an entitlement and exit 0 | Pass: log reports Unity Personal, assigned/unlimited entitlement, successful resolution, `Batchmode quit successfully invoked`, and return code 0 |
| Android SDK | Unity recognizes a local SDK and build tools | Pass: platforms `android-34`, `android-36`, `android-37.0`; build-tools `36.0.0`; platform-tools/ADB `37.0.1`; command-line tools `16.0` |
| Android NDK | Unity recognizes bundled NDK | Pass: `27.2.12479018` (`r27c`) |
| Java/Gradle | Bundled supported JDK and Gradle detected | Pass: Temurin OpenJDK `17.0.18`; Unity build log selected Gradle `9.3.1` and Android Gradle Plugin `9.1.1` |
| Device visibility | ADB can enumerate devices without deploying | Pass for tooling; `adb devices -l` started the daemon and returned no attached devices |
| Emulator visibility | Enumerate only; do not launch | No bundled emulator executable and therefore no bundled AVDs to enumerate |
| Android development APK | Minimal dummy scene reaches an APK | Incomplete within timebox: compilation, platform switch, SDK/NDK detection, player generation, and Gradle `assembleDebug` launch succeeded, but no APK existed after 310 seconds. The owned build process tree was stopped at the timebox. No final Gradle error was logged. |

The first smoke-build invocation exposed a probe-script compatibility mistake (`NamedBuildTarget` namespace missing). The throwaway script was corrected to use `BuildTargetGroup.Android`; the second invocation passed C# compilation and reached Gradle. This was probe code only and does not identify a toolchain defect.

## Commands/checks used

Paths below use the installed editor root directly and do not depend on user PATH configuration.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
$android = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$probeProject = Join-Path $env:TEMP ('AshIron-AI008-' + [guid]::NewGuid().ToString('N'))

Get-Item $editor
Get-ChildItem 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data\PlaybackEngines' -Directory
Test-Path "$env:ProgramData\Unity\Unity_lic.ulf"

& "$android\SDK\platform-tools\adb.exe" version
& "$android\OpenJDK\bin\java.exe" -version
Get-ChildItem "$android\SDK\platforms" -Directory
Get-ChildItem "$android\SDK\build-tools" -Directory
Get-Content "$android\NDK\source.properties"
$env:JAVA_HOME = "$android\OpenJDK" # process-local only
& "$android\SDK\cmdline-tools\16.0\bin\sdkmanager.bat" --version
& "$android\SDK\platform-tools\adb.exe" devices -l
Test-Path "$android\SDK\emulator\emulator.exe"

& $editor -batchmode -nographics -quit `
  -createProject $probeProject `
  -logFile '<temp>-create.log'

& $editor -batchmode -nographics -quit `
  -projectPath $probeProject `
  -executeMethod AI008Build.BuildAndroid `
  -logFile '<temp>-android-2.log'
```

The throwaway `AI008Build.BuildAndroid` method created one empty scene, switched to `BuildTarget.Android`, selected a development build, set a disposable application identifier, and requested `Build/AI008-smoke.apk`. It did not install or run the application.

## Readiness and exact next action for AI-012

AI-012 creates the repository Unity project with editor version `6000.6.5f1` and Android as its first target. The editor license, Android module, SDK, NDK, JDK, and Gradle discovery gates are green. Physical-device and complete-build gates remain open.

After the minimal tracked project and scene exist, AI-012 runs a headless Android **Development Build** to a repo-ignored output with a longer first-build allowance. Require Unity return code 0 and a non-empty APK. If the build stalls, retain the full Unity and Gradle logs and inspect dependency resolution before changing toolchains. AI-011 owns the later Pixel 3 install and physical acceptance.

## Checkpoint

Preflight is complete. Bootstrap is unblocked with two explicit follow-ups: prove the first APK to completion and attach/authorize the agreed physical Android device. iOS support is installed, but an iOS build remains a macOS/Xcode gate and was not attempted on Windows.
