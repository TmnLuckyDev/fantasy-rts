using UnityEditor;
using UnityEngine;

// AI-302b: import settings for the baked Wave 2 atlases (Art/Wave2/**): point filter, no mipmaps, not readable, clamp, uncompressed RGBA32
// on every platform (the 32-colour palette bands under DXT5; VRAM numbers for Crunch and ASTC are in the phase 2 results). The mask is data, so sRGB off.
public sealed class Wave2AtlasImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Art/Wave2/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default; t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = !assetPath.Contains("_mask"); t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = !assetPath.Contains("_mask");
        t.mipmapEnabled = false; t.isReadable = false; t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None;
        t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.Uncompressed; t.crunchedCompression = false;
        var p = new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.RGBA32, textureCompression = TextureImporterCompression.Uncompressed };
        t.SetPlatformTextureSettings(p);
    }

    [MenuItem("Ash and Iron/Art/Classic art in play mode")]
    static void Toggle() { var key = AshAndIron.Game.FirstMatchAtlasArt.ClassicPref; var on = !EditorPrefs.GetBool(key, false); EditorPrefs.SetBool(key, on); Debug.Log("AI402 editor play mode art: " + (on ? "classic" : "painted") + " (applies at the next play)"); }
}
