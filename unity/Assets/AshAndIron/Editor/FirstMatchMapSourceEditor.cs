using UnityEditor;

// AI-219: batch and edit-mode runs do not fire RuntimeInitializeOnLoadMethod, so install the same Resources reader on domain load.
[InitializeOnLoad]
static class FirstMatchMapSourceEditor
{
    static FirstMatchMapSourceEditor() => AshAndIron.Game.FirstMatchMapSource.Install();
}
