// AI-231: SDK import entry for Tools/bootstrap.ps1. It lives outside Assets/QuantumSim, without an asmdef, so it compiles while the Photon SDK is absent
// (bootstrap hides Assets/QuantumSim during the import). The SDK itself is never committed.
// -executeMethod AshAndIron.QuantumBootstrap.SdkImport.Run -sdkPackage <path to unitypackage>   (do not pass -quit)
// Importing the SDK recompiles and reloads the domain, which drops event handlers, so completion is detected by polling after the reload
// (SessionState survives it): done when the SDK folder exists and Unity has been neither compiling nor updating for a few seconds.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AshAndIron.QuantumBootstrap
{
    [InitializeOnLoad]
    public static class SdkImport
    {
        const string Flag = "AshAndIron.SdkImport.Started";
        static double idleSince = -1;

        static SdkImport()
        {
            if (SessionState.GetBool(Flag, false)) EditorApplication.update += Poll;
        }

        public static void Run()
        {
            string path = null;
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++) if (args[i] == "-sdkPackage") path = args[i + 1];
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) { Debug.LogError("SPIKE_IMPORT_FAILED missing or unreadable -sdkPackage"); EditorApplication.Exit(2); return; }
            SessionState.SetBool(Flag, true);
            EditorApplication.update += Poll;
            AssetDatabase.importPackageFailed += (n, e) => { Debug.LogError("SPIKE_IMPORT_FAILED " + n + " " + e); EditorApplication.Exit(3); };
            AssetDatabase.importPackageCancelled += n => { Debug.LogError("SPIKE_IMPORT_CANCELLED " + n); EditorApplication.Exit(4); };
            AssetDatabase.ImportPackage(path, false);
        }

        static void Poll()
        {
            if (!Directory.Exists("Assets/Photon/Quantum/Editor") || EditorApplication.isCompiling || EditorApplication.isUpdating) { idleSince = -1; return; }
            if (idleSince < 0) { idleSince = EditorApplication.timeSinceStartup; return; }
            if (EditorApplication.timeSinceStartup - idleSince < 8) return;
            Debug.Log("SPIKE_IMPORT_DONE");
            SessionState.SetBool(Flag, false);
            EditorApplication.Exit(0);
        }
    }
}
