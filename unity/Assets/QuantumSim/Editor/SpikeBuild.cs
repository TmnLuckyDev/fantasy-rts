// AI-218 Q-1 spike: local-only configuration (AppId from a file outside the repo) and Windows build.
using System;
using System.IO;
using Quantum;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AshAndIron.QuantumSpike.Editor
{
    public static class SpikeBuild
    {
        const string AppIdFile = @"C:\projects\_sdk\quantum-appid.txt";

        // Writes the AppId into the git-ignored PhotonServerSettings asset. Never logs the value.
        public static void Configure()
        {
            var appId = File.ReadAllText(AppIdFile).Trim();
            var s = PhotonServerSettings.Global;
            s.AppSettings.AppIdQuantum = appId;
            s.AppSettings.FixedRegion = "eu";
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            Debug.Log("SPIKE_CONFIGURED appIdLength=" + appId.Length + " region=eu");
        }

        public static void BuildWindows()
        {
            Configure();
            SpikeSetup.ConfigureSim();
            var scene = "Assets/QuantumUser/Scenes/QuantumGameScene.unity";
            var dir = Environment.GetEnvironmentVariable("SPIKE_BUILD_DIR") ?? "Builds/Win";
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, UnityEditor.ScriptingImplementation.Mono2x);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene }, target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(dir, "QuantumSpike.exe"), options = BuildOptions.Development
            });
            Debug.Log("SPIKE_BUILD " + r.summary.result + " bytes=" + r.summary.totalSize);
            EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        // AI-226 (Q-3): WebGL player (IL2CPP, release Quantum DLLs, Photon switches to WebSockets on its own). Config comes from the page URL query (?spikeRoom=...&spikeSeconds=...&spikeScale=...).
        public static void BuildWebGL()
        {
            Configure(); SpikeSetup.ConfigureSim();
            var dir = Environment.GetEnvironmentVariable("SPIKE_BUILD_DIR") ?? "Builds/Web";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // plain files, any static server
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.SetStackTraceLogType(UnityEngine.LogType.Log, StackTraceLogType.None); PlayerSettings.SetStackTraceLogType(UnityEngine.LogType.Warning, StackTraceLogType.None);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/QuantumUser/Scenes/QuantumGameScene.unity" }, target = BuildTarget.WebGL, locationPathName = dir, options = BuildOptions.None });
            Debug.Log("SPIKE_WEBGL_BUILD " + r.summary.result + " bytes=" + r.summary.totalSize + " errors=" + r.summary.totalErrors);
            EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        // AI-226 (Q-3): Android APK (IL2CPP, arm64 for devices plus x86_64 for an emulator). Start with: adb shell am start -n <package>/com.unity3d.player.UnityPlayerGameActivity -e unity "-spikeRoom r -spikeSeconds 120"
        public static void BuildAndroid()
        {
            Configure(); SpikeSetup.ConfigureSim();
            var dir = Environment.GetEnvironmentVariable("SPIKE_BUILD_DIR") ?? "Builds/Android";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.ashiron.quantumspike");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.buildAppBundle = false;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/QuantumUser/Scenes/QuantumGameScene.unity" }, target = BuildTarget.Android, locationPathName = Path.Combine(dir, "QuantumSpike.apk"), options = BuildOptions.None });
            Debug.Log("SPIKE_ANDROID_BUILD " + r.summary.result + " bytes=" + r.summary.totalSize + " errors=" + r.summary.totalErrors);
            EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
