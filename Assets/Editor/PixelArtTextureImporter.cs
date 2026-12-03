using UnityEditor;
using UnityEngine;

/// <summary>
/// Import rules for the character art. The runner images are high-resolution pixel art that is
/// drawn much smaller on screen, so they need:
///  - Point filtering (crisp pixel edges, no blur),
///  - mipmaps (otherwise heavy minification makes the sprite shimmer and lose outline pixels while moving),
///  - no compression (ETC/ASTC blocks smear pixel art on Android).
/// </summary>
public class PixelArtTextureImporter : AssetPostprocessor
{
    private static bool IsCharacterArt(string path)
    {
        path = path.Replace('\\', '/');
        return path.StartsWith("Assets/Characters/") || path.StartsWith("Assets/Resources/Characters/");
    }

    private void OnPreprocessTexture()
    {
        if (!IsCharacterArt(assetPath)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = true;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        // The walk atlases are cut into frames at runtime by CharacterAnimator.
        if (assetPath.Replace('\\', '/').StartsWith("Assets/Resources/Characters/"))
            importer.spriteImportMode = SpriteImportMode.Single;
    }
}
