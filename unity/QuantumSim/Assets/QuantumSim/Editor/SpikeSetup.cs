// AI-218 Q-1 spike: local SDK import helper (batchmode). The SDK itself is never committed.
using System;
using UnityEditor;
using UnityEngine;

namespace AshAndIron.QuantumSpike.Editor
{
    public static class SpikeSetup
    {
        // The SDK import moved to Assets/QuantumBootstrap/Editor/SdkImport.cs (AI-231): it must compile before the SDK exists.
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
