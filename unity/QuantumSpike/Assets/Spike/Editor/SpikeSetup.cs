// AI-218 Q-1 spike: local SDK import helper (batchmode). The SDK itself is never committed.
using System;
using UnityEditor;
using UnityEngine;

namespace AshAndIron.QuantumSpike.Editor
{
    public static class SpikeSetup
    {
        // -executeMethod AshAndIron.QuantumSpike.Editor.SpikeSetup.ImportSdk -sdkPackage <path>
        public static void ImportSdk()
        {
            string path = null;
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++) if (args[i] == "-sdkPackage") path = args[i + 1];
            if (string.IsNullOrEmpty(path)) { Debug.LogError("SPIKE_IMPORT_FAILED missing -sdkPackage"); EditorApplication.Exit(2); return; }
            AssetDatabase.importPackageCompleted += n => { Debug.Log("SPIKE_IMPORT_DONE " + n); EditorApplication.Exit(0); };
            AssetDatabase.importPackageFailed += (n, e) => { Debug.LogError("SPIKE_IMPORT_FAILED " + n + " " + e); EditorApplication.Exit(3); };
            AssetDatabase.importPackageCancelled += n => { Debug.LogError("SPIKE_IMPORT_CANCELLED " + n); EditorApplication.Exit(4); };
            AssetDatabase.ImportPackage(path, false);
        }
    }
}
