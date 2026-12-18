// AI-231: batch entry of the local-mode probe. Run (no -quit): -executeMethod AshAndIron.QuantumSpike.Editor.LocalModeProbeEntry.Run -localProbe
using UnityEditor;
using UnityEditor.SceneManagement;

namespace AshAndIron.QuantumSpike.Editor
{
    public static class LocalModeProbeEntry
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/QuantumUser/Scenes/QuantumGameScene.unity");
            EditorApplication.isPlaying = true;
        }
    }
}
