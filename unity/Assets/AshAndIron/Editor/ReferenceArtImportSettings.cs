using UnityEditor;

public sealed class ReferenceArtImportSettings : AssetPostprocessor
{
    const string Root = "Assets/AshAndIron/Resources/AshAndIron/ReferenceArt/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root, System.StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = UnityEngine.FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = assetPath.EndsWith("meadow.png", System.StringComparison.Ordinal)
            ? UnityEngine.TextureWrapMode.Repeat
            : UnityEngine.TextureWrapMode.Clamp;
    }
}
