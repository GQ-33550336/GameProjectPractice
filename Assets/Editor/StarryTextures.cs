using UnityEditor;
using UnityEngine;

// Keep moon, stars and painted borders at their original aspect ratio.
sealed class StarryTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/LocalArt/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
    }
}
