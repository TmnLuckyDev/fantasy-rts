using UnityEditor;
using UnityEngine;

// AI-054: the generated cues are short mono effects: compressed in the build, decoded once on load. Their levels are set by
// unity/Tools/sound/make_sounds.py, so the importer must not normalise them.
public sealed class FirstMatchSoundImport : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/AshAndIron/Resources/AshAndIron/Sound/")) return;
        var importer = (AudioImporter)assetImporter;
        importer.forceToMono = false; importer.loadInBackground = false;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = .4f;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        settings.preloadAudioData = true;
        importer.defaultSampleSettings = settings;
    }
}
