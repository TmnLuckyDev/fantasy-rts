using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AshAndIron.ScaleLab;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace AshAndIron.ScaleLab.Editor
{
    /// <summary>AI-151 lab setup and Web build. Batch: -executeMethod AshAndIron.ScaleLab.Editor.ScaleLabBuild.BuildWeb</summary>
    public static class ScaleLabBuild
    {
        const string SettingsDir = "Assets/ScaleLab/Settings";
        const string UrpPath = SettingsDir + "/ScaleLab_URP.asset";
        const string RendererPath = SettingsDir + "/ScaleLab_URP_Renderer.asset";
        const string ScenePath = "Assets/ScaleLab/ScaleLab.unity";
        const string OutputPath = "Builds/Web";
        const string BuildInfoPath = "Assets/ScaleLab/Resources/scalelab-build.txt";

        public static readonly string[] Shaders =
        {
            "AshAndIron/Scale/Terrain", "AshAndIron/Scale/VatUnit", "AshAndIron/Scale/Overlay", "AshAndIron/Scale/SelfTest"
        };

        [MenuItem("Ash and Iron/Scale Lab/Setup")]
        public static void Setup()
        {
            Directory.CreateDirectory(SettingsDir);
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            if (urp == null)
            {
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(data, RendererPath);
                urp = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(urp, UrpPath);
            }
            // ai-150 2.4 U1: no depth or opaque texture, no HDR, MSAA off, no shadows, no additional lights, render scale from the HUD.
            var so = new SerializedObject(urp);
            Set(so, "m_RequireDepthTexture", false); Set(so, "m_RequireOpaqueTexture", false); Set(so, "m_SupportsHDR", false);
            SetInt(so, "m_MSAA", 1); SetFloat(so, "m_RenderScale", 1f);
            Set(so, "m_MainLightShadowsSupported", false); Set(so, "m_AdditionalLightShadowsSupported", false);
            SetInt(so, "m_AdditionalLightsRenderingMode", 0); Set(so, "m_SupportsLightCookies", false);
            SetFloat(so, "m_ShadowDistance", 0f); Set(so, "m_UseSRPBatcher", true); Set(so, "m_SoftShadowsSupported", false);
            SetInt(so, "m_ColorGradingMode", 0); SetInt(so, "m_ColorGradingLutSize", 16);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            var names = QualitySettings.names;
            var current = QualitySettings.GetQualityLevel();
            for (var i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
                QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
                QualitySettings.vSyncCount = 0;
            }
            QualitySettings.SetQualityLevel(current, false);

            // Keep instancing variants and the lab shaders in the build.
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var strip = gs.FindProperty("m_InstancingStripping"); if (strip != null) strip.intValue = 2; // Keep All
            var included = gs.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in Shaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                var found = false;
                for (var i = 0; i < included.arraySize; i++) if (included.GetArrayElementAtIndex(i).objectReferenceValue == shader) found = true;
                if (found) continue;
                included.InsertArrayElementAtIndex(included.arraySize);
                included.GetArrayElementAtIndex(included.arraySize - 1).objectReferenceValue = shader;
            }
            gs.ApplyModifiedPropertiesWithoutUndo();

            // Scene: one camera and the lab object (the lab builds the terrain and army at runtime).
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                new GameObject("ScaleLab").AddComponent<ScaleLabApp>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Ash and Iron";
            PlayerSettings.productName = "Ash & Iron Scale Lab";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.WebGL.template = "PROJECT:ScaleLab";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.WebGL.maximumMemorySize = 512;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.runInBackground = false;
            EditorUserBuildSettings.development = false;
            AssetDatabase.SaveAssets();
            Debug.Log($"AI151_SETUP pipeline={GraphicsSettings.defaultRenderPipeline?.name} quality={names.Length} buildProfile={DescribeBuildProfileApi()}");
        }

        /// <summary>Records whether 6000.6 Build Profiles can carry graphics and player overrides (ai-150 S1 question).</summary>
        static string DescribeBuildProfileApi()
        {
            var t = Type.GetType("UnityEditor.Build.Profile.BuildProfile, UnityEditor.CoreModule");
            if (t == null) return "absent";
            var members = t.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Select(m => m.Name).Where(n => n.IndexOf("graphics", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("player", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("quality", StringComparison.OrdinalIgnoreCase) >= 0)
                .Distinct().OrderBy(n => n);
            return "present[" + string.Join(",", members) + "]";
        }

        public static void BuildWeb()
        {
            Setup();
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new InvalidOperationException("Could not switch the active build target to WebGL.");
            Setup(); // re-apply after the target switch so the shader list sees the WebGL shaders
            foreach (var name in Shaders)
            {
                var shader = Shader.Find(name);
                if (shader != null && ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Lab shader has compile errors: " + name);
            }
            File.WriteAllText(BuildInfoPath, $"sha={Git("rev-parse HEAD")}\ndirty={(Git("status --porcelain -- .").Length > 0 ? 1 : 0)}\nbuilt={DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}\n");
            AssetDatabase.ImportAsset(BuildInfoPath);
            var root = Directory.GetParent(Application.dataPath)!.FullName;
            var output = Path.GetFullPath(Path.Combine(root, OutputPath));
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.WebGL, options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Scale lab WebGL build failed: " + report.summary.result);
            Debug.Log($"AI151_WEBGL_BUILD_SUCCEEDED path={OutputPath} bytes={report.summary.totalSize}");
        }

        static string Git(string args)
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo("git", args)
                {
                    WorkingDirectory = Directory.GetParent(Application.dataPath)!.FullName, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true
                });
                var s = p!.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(); return s;
            }
            catch (Exception e) { return "git-error:" + e.GetType().Name; }
        }

        static void Set(SerializedObject so, string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; else Debug.LogWarning("URP field missing: " + name); }
        static void SetInt(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; else Debug.LogWarning("URP field missing: " + name); }
        static void SetFloat(SerializedObject so, string name, float v) { var p = so.FindProperty(name); if (p != null) p.floatValue = v; else Debug.LogWarning("URP field missing: " + name); }
    }
}
