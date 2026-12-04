using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FirstMatchBuild
{
    const string ScenePath = "Assets/Scenes/FirstMatch.unity";
    const string ApkPath = "Builds/Android/AshAndIron-FirstMatch-Development.apk";
    const string ApplicationId = "com.ashandiron.unity.firstmatch.dev";
    // AI-025: release-like acceptance build (AI-024 1.1): non-Development, only the AI025_TELEMETRY define added.
    const string ReleaseApkPath = "Builds/Android/AshAndIron-FirstMatch-Release.apk";
    const string ReleaseApplicationId = "com.ashandiron.unity.firstmatch.release";

    public static void BuildAndroidDevelopment()
    {
        BuildAndroid(true);
    }

    public static void BuildAndroidRelease()
    {
        BuildAndroid(false);
    }

    static void BuildAndroid(bool development)
    {
        var root=Directory.GetParent(Application.dataPath)?.FullName??throw new InvalidOperationException("Could not resolve project root.");
        if(!File.Exists(Path.Combine(root,ScenePath)))
            throw new FileNotFoundException("Generate the first-match scene first.",ScenePath);
        var scene=Array.Find(EditorBuildSettings.scenes,s=>s.enabled&&s.path==ScenePath);
        if(scene==null)throw new InvalidOperationException("First-match scene is not enabled in build settings.");
        ConfigurePlayer(development);
        if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))
            throw new InvalidOperationException("Could not switch the active build target to Android.");
        var apkPath=development?ApkPath:ReleaseApkPath;
        var output=Path.GetFullPath(Path.Combine(root,apkPath));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.Android,options=development?BuildOptions.Development:BuildOptions.None,
            extraScriptingDefines=development?new string[0]:new[]{"AI025_TELEMETRY"}
        });
        if(report.summary.result!=BuildResult.Succeeded)
            throw new InvalidOperationException("First-match Android build failed: "+report.summary.result);
        Debug.Log(development
            ?$"AI004_ANDROID_BUILD_SUCCEEDED path={ApkPath} bytes={report.summary.totalSize}"
            :$"AI025_ANDROID_RELEASE_BUILD_SUCCEEDED path={ReleaseApkPath} bytes={report.summary.totalSize} package={ReleaseApplicationId} development=0 telemetry=1");
    }

    static void ConfigurePlayer(bool development)
    {
        PlayerSettings.companyName="Ash and Iron";
        PlayerSettings.productName="Ash & Iron";
        PlayerSettings.bundleVersion="0.1.0";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=false;
        PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,development?ApplicationId:ReleaseApplicationId);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel31;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.development=development;
    }
}
