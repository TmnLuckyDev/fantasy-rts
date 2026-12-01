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

    public static void BuildAndroidDevelopment()
    {
        var root=Directory.GetParent(Application.dataPath)?.FullName??throw new InvalidOperationException("Could not resolve project root.");
        if(!File.Exists(Path.Combine(root,ScenePath)))
            throw new FileNotFoundException("Generate the first-match scene first.",ScenePath);
        var scene=Array.Find(EditorBuildSettings.scenes,s=>s.enabled&&s.path==ScenePath);
        if(scene==null)throw new InvalidOperationException("First-match scene is not enabled in build settings.");
        ConfigurePlayer();
        if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))
            throw new InvalidOperationException("Could not switch the active build target to Android.");
        var output=Path.GetFullPath(Path.Combine(root,ApkPath));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.Development
        });
        if(report.summary.result!=BuildResult.Succeeded)
            throw new InvalidOperationException("First-match Android build failed: "+report.summary.result);
        Debug.Log($"AI004_ANDROID_BUILD_SUCCEEDED path={ApkPath} bytes={report.summary.totalSize}");
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName="Ash and Iron";
        PlayerSettings.productName="Ash & Iron";
        PlayerSettings.bundleVersion="0.1.0";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=false;
        PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,ApplicationId);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel31;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.development=true;
    }
}
