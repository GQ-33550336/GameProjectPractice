using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

// Keep the source art intact. Treat only near-white pixels linked to an edge as paper.
class NightArtImport : AssetPostprocessor {
    public override uint GetVersion()=>2;
    bool Match => assetPath.StartsWith("Assets/Resources/NightRun/");
    void OnPreprocessTexture(){
        if(!Match)return;
        var t=(TextureImporter)assetImporter;
        t.isReadable=true;
        t.alphaSource=TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency=true;
        t.npotScale=TextureImporterNPOTScale.None;
        t.maxTextureSize=1024;
        t.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
