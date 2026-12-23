using UnityEditor;
using UnityEngine;

// AI-302b: import settings for the baked Wave 2 atlases (Art/Wave2/**): point filter, no mipmaps, not readable, clamp, uncompressed RGBA32
// on every platform (the 32-colour palette bands under DXT5; VRAM numbers for Crunch and ASTC are in the phase 2 results). The mask is data, so sRGB off.
// AI-407: on WebGL a team mask that only uses red is R8, any other mask whose values are all 4-bit steps (multiples of 17) is RGBA4444; both hold the
// same pixels as RGBA32 and the shader reads rgb only. A mask with other values stays RGBA32.
public sealed class Wave2AtlasImporter : AssetPostprocessor
{
    public override uint GetVersion() => 407; // reimport textures already in a Library

    static TextureImporterFormat MaskFormat(string path)
    {
        var png = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!png.LoadImage(System.IO.File.ReadAllBytes(path))) return TextureImporterFormat.RGBA32;
            bool red = true, nibbles = true;
            foreach (var p in png.GetPixels32()) { if (p.g != 0 || p.b != 0) red = false; if (p.r % 17 != 0 || p.g % 17 != 0 || p.b % 17 != 0) nibbles = false; }
            return red ? TextureImporterFormat.R8 : nibbles ? TextureImporterFormat.RGBA16 : TextureImporterFormat.RGBA32;
        }
        finally { Object.DestroyImmediate(png); }
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Art/Wave2/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default; t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = !assetPath.Contains("_mask"); t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = !assetPath.Contains("_mask");
        t.mipmapEnabled = false; t.isReadable = false; t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None;
        t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.Uncompressed; t.crunchedCompression = false;
        var p = new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 2048, format = assetPath.EndsWith("_mask.png") ? MaskFormat(assetPath) : TextureImporterFormat.RGBA32, textureCompression = TextureImporterCompression.Uncompressed };
        t.SetPlatformTextureSettings(p);
    }

    [MenuItem("Ash and Iron/Art/Classic art in play mode")]
    static void Toggle() { var key = AshAndIron.Game.FirstMatchAtlasArt.ClassicPref; var on = !EditorPrefs.GetBool(key, false); EditorPrefs.SetBool(key, on); Debug.Log("AI402 editor play mode art: " + (on ? "classic" : "painted") + " (applies at the next play)"); }
}
