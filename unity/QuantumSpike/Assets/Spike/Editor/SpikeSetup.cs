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

        // AI-224 (Q-2): the sim runs at our 20 Hz instead of the default 64. The session config asset is git-ignored (Resources), so the build calls this.
        // Rollback window, checksum interval and the input delay ceiling are scaled to one second of ticks (they were 64 = one second at 64 Hz).
        public static void ConfigureSim()
        {
            var c = Quantum.QuantumDeterministicSessionConfigAsset.Global; var cfg = c.Config;
            cfg.UpdateFPS = 20; cfg.RollbackWindow = 20; cfg.ChecksumInterval = 20; cfg.InputDelayMax = 20;
            c.Config = cfg;
            EditorUtility.SetDirty(c); AssetDatabase.SaveAssets();
            Debug.Log("SPIKE_SIM_CONFIG updateFps=" + c.Config.UpdateFPS + " rollbackWindow=" + c.Config.RollbackWindow + " checksumInterval=" + c.Config.ChecksumInterval);
            if (Environment.GetCommandLineArgs().Length > 0 && Array.IndexOf(Environment.GetCommandLineArgs(), "-configureSimOnly") >= 0) EditorApplication.Exit(0);
        }
    }
}
