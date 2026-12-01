using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FirstMatchSceneSetup
{
    [MenuItem("Ash & Iron/Create First Match Scene")]
    public static void Create()
    {
        const string path = "Assets/Scenes/FirstMatch.unity";
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var entry = new GameObject("First Match Runtime Entry");
        entry.AddComponent<AshAndIron.Game.FirstMatchRuntime>();
        EditorSceneManager.SaveScene(scene, path);
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(path, true),
            new EditorBuildSettingsScene("Assets/Scenes/Smoke.unity", true)
        };
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("AI004_FIRST_MATCH_SCENE_CREATED " + path);
    }
}
