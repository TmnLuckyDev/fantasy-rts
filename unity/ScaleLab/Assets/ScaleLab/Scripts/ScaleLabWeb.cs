using System;
using System.IO;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace AshAndIron.ScaleLab
{
    /// <summary>Export paths (ai-150 2.5): SEND (POST to the dev server), COPY, SHOW, SAVE. In the editor every path writes a file under Logs/reports.</summary>
    public static class ScaleLabWeb
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ScaleLab_Post(string url, string body);
        [DllImport("__Internal")] static extern void ScaleLab_Copy(string body);
        [DllImport("__Internal")] static extern void ScaleLab_Show(string body);
        [DllImport("__Internal")] static extern void ScaleLab_Save(string name, string body);
        [DllImport("__Internal")] static extern string ScaleLab_TakeStatus();
        [DllImport("__Internal")] static extern string ScaleLab_Info();
        [DllImport("__Internal")] static extern double ScaleLab_Now();
        [DllImport("__Internal")] static extern int ScaleLab_HeapBytes();
        [DllImport("__Internal")] static extern int ScaleLab_HiddenEvents();
#endif
        static string editorStatus;

        public static void Send(string json)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ScaleLab_Post("scalelab/report", json);
#else
            editorStatus = "SEND (editor) " + WriteEditor("send", json);
#endif
        }

        public static void Copy(string json)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ScaleLab_Copy(json);
#else
            GUIUtility.systemCopyBuffer = json; editorStatus = "COPY ok (editor)";
#endif
        }

        public static void Show(string json)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ScaleLab_Show(json);
#else
            editorStatus = "SHOW (editor) " + WriteEditor("show", json);
#endif
        }

        public static void Save(string name, string json)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ScaleLab_Save(name, json);
#else
            editorStatus = "SAVE (editor) " + WriteEditor("save", json);
#endif
        }

        /// <summary>Status of the last asynchronous export, or null. Polled at 4 Hz.</summary>
        public static string TakeStatus()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return ScaleLab_TakeStatus();
#else
            var s = editorStatus; editorStatus = null; return s;
#endif
        }

        /// <summary>Browser facts as a JSON object string (UA, DPR, GPU renderer, heap, rAF median, visibility events, battery).</summary>
        public static string Info()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return ScaleLab_Info();
#else
            return "{\"ua\":\"Unity Editor " + Application.unityVersion + "\",\"editor\":true}";
#endif
        }

        /// <summary>performance.now() in ms on Web; realtime in the editor.</summary>
        public static double NowMs()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return ScaleLab_Now();
#else
            return Time.realtimeSinceStartupAsDouble * 1000.0;
#endif
        }

        public static long HeapBytes()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return (uint)ScaleLab_HeapBytes();
#else
            return 0;
#endif
        }

        public static int HiddenEvents()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return ScaleLab_HiddenEvents();
#else
            return 0;
#endif
        }

        static string WriteEditor(string kind, string json)
        {
            var dir = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Logs", "reports");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"{DateTime.UtcNow:yyyyMMddTHHmmssZ}-{kind}.json");
            File.WriteAllText(path, json);
            return path;
        }
    }
}
