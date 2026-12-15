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
    }
}
