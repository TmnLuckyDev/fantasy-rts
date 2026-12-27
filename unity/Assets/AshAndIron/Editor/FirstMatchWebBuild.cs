using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FirstMatchWebBuild
{
    const string ScenePath = "Assets/Scenes/FirstMatch.unity";
    const string OutputPath = "Builds/Web";

    public static void BuildWeb()
    {
        var root = Directory.GetParent(Application.dataPath)?.FullName
            ?? throw new InvalidOperationException("Could not resolve project root.");
        if (!File.Exists(Path.Combine(root, ScenePath)))
            throw new FileNotFoundException("Generate the first-match scene first.", ScenePath);
        if (Array.Find(EditorBuildSettings.scenes, s => s.enabled && s.path == ScenePath) == null)
            throw new InvalidOperationException("First-match scene is not enabled in build settings.");

        ConfigurePlayer();
        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            throw new InvalidOperationException("Could not switch the active build target to WebGL.");

        var output = Path.GetFullPath(Path.Combine(root, OutputPath));
        Directory.CreateDirectory(output);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = Environment.GetEnvironmentVariable("ASH_DEV_BUILD") == "1" ? BuildOptions.Development : BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("First-match WebGL build failed: " + report.summary.result);
        Debug.Log($"AI018_WEBGL_BUILD_SUCCEEDED path={OutputPath} bytes={report.summary.totalSize}");
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Ash and Iron";
        PlayerSettings.productName = "Ash & Iron";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.defaultWebScreenWidth = 420;
        PlayerSettings.defaultWebScreenHeight = 740;
        PlayerSettings.WebGL.template = "PROJECT:AshIron";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli; // AI-461: about 3 MB less than gzip; the files stay .unityweb
        PlayerSettings.WebGL.decompressionFallback = true; // AI-292: runs on a plain static host without Content-Encoding headers
        EditorUserBuildSettings.development = Environment.GetEnvironmentVariable("ASH_DEV_BUILD") == "1"; // AI-312d: capture builds set ASH_DEV_BUILD=1 so the ?bshow showcase works; a release build refuses it
        ApplySizeSettings();

        var standard = Shader.Find("Standard")
            ?? throw new InvalidOperationException("Unity Standard shader was not found in the editor.");
        var sprite = Shader.Find("Sprites/Default")
            ?? throw new InvalidOperationException("Unity sprite shader was not found in the editor.");
        var transparent = Shader.Find("Unlit/Transparent")
            ?? throw new InvalidOperationException("Unity transparent shader was not found in the editor.");
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (settings.Length == 0) throw new InvalidOperationException("Could not load GraphicsSettings.asset.");
        var serialized = new SerializedObject(settings[0]);
        var included = serialized.FindProperty("m_AlwaysIncludedShaders");
        if (included == null || !included.isArray)
            throw new InvalidOperationException("GraphicsSettings has no always-included shader list.");
        Include(included, standard);
        Include(included, sprite);
        Include(included, transparent);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    // AI-290: size settings applied on every Web build (experiment switch AI290_OFF=strip,size,exc,lto to skip one for measurements).
    static void ApplySizeSettings()
    {
        var off = "," + (Environment.GetEnvironmentVariable("AI290_OFF") ?? "") + ",";
        var web = NamedBuildTarget.WebGL;
        if (!off.Contains(",strip,")) PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.High);
        if (!off.Contains(",size,")) PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);
        if (!off.Contains(",exc,")) PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        // AI-461: link-time optimised for download size (a Library setting, not ProjectSettings); a much slower link step.
        // Both values are set: the Library setting would otherwise remain from the previous build.
        UnityEditor.WebGL.UserBuildSettings.codeOptimization = off.Contains(",lto,") ? UnityEditor.WebGL.WasmCodeOptimization.DiskSize : UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;
        // AI-290b (user approved 2026-12-21): no "Made with Unity" splash; the page goes straight to the lobby.
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
    }

    static void Include(SerializedProperty included, Shader shader)
    {
        for (var i = 0; i < included.arraySize; i++)
            if (included.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
        included.InsertArrayElementAtIndex(included.arraySize);
        included.GetArrayElementAtIndex(included.arraySize - 1).objectReferenceValue = shader;
    }
}
