using System;
using System.IO;
using AshAndIron.Smoke;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SmokeBuild
{
    private const string ScenePath = "Assets/Scenes/Smoke.unity";
    private const string RelativeApkPath = "Builds/Android/AshAndIron-Smoke-Development.apk";
    private const string ApplicationId = "com.ashandiron.unity.smoke.dev";

    public static void PrepareProject()
    {
        ConfigurePlayer();
        CreateSmokeScene();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("AI012_PREPARE_SUCCEEDED scene=" + ScenePath);
    }

    public static void BuildAndroidDevelopment()
    {
        ConfigurePlayer();
        if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName
                ?? throw new InvalidOperationException("Could not resolve the Unity project root."), ScenePath)))
            throw new FileNotFoundException("The versioned smoke scene is missing. Run SmokeBuild.PrepareProject to regenerate it.", ScenePath);

        var registeredScene = Array.Find(EditorBuildSettings.scenes, candidate =>
            candidate.enabled && string.Equals(candidate.path, ScenePath, StringComparison.Ordinal));
        if (registeredScene == null)
            throw new InvalidOperationException("The versioned smoke scene is not enabled in EditorBuildSettings.");

        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            throw new InvalidOperationException("Could not switch the active build target to Android.");

        var projectRoot = Directory.GetParent(Application.dataPath)?.FullName
            ?? throw new InvalidOperationException("Could not resolve the Unity project root.");
        var outputPath = Path.GetFullPath(Path.Combine(projectRoot, RelativeApkPath));
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)
            ?? throw new InvalidOperationException("Could not resolve the APK output directory."));

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.Development
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Android smoke build failed: " + report.summary.result);

        Debug.Log($"AI012_ANDROID_BUILD_SUCCEEDED path={RelativeApkPath} bytes={report.summary.totalSize}");
    }

    private static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Ash and Iron";
        PlayerSettings.productName = "Ash & Iron Unity Smoke";
        PlayerSettings.bundleVersion = "0.0.1";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, ApplicationId);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel31;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.development = true;
    }

    private static void CreateSmokeScene()
    {
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 0.6f, -5f), Quaternion.identity);
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.055f, 0.075f, 0.095f);

        var lightObject = new GameObject("Key Light");
        lightObject.transform.rotation = Quaternion.Euler(35f, -35f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Ash and Iron Smoke Cube";
        cube.transform.rotation = Quaternion.Euler(20f, 35f, 0f);
        cube.AddComponent<SmokeSpinner>();
        var renderer = cube.GetComponent<Renderer>();
        var shader = Shader.Find("Standard") ?? throw new InvalidOperationException("Built-in Standard shader not found.");
        renderer.sharedMaterial = new Material(shader) { color = new Color(0.72f, 0.29f, 0.12f) };

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save smoke scene at " + ScenePath);
    }
}
