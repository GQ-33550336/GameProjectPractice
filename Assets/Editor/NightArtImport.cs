using UnityEditor;
using UnityEngine;


// Keep the source art intact. Treat only near-white pixels linked to an edge as paper.
class NightArtImport : AssetPostprocessor {
    public override uint GetVersion()=>3;
    bool Match => assetPath.StartsWith("Assets/Resources/NightRun/");
    void OnPreprocessTexture(){
        if(!Match)return;
        var t=(TextureImporter)assetImporter;
        t.isReadable=false;
        t.wrapMode=TextureWrapMode.Clamp;
         // The existing RGB originals need an alpha channel before postprocessing.
        t.alphaSource=TextureImporterAlphaSource.FromGrayScale;
        t.alphaIsTransparency=false;
        t.npotScale=TextureImporterNPOTScale.None;
        t.maxTextureSize=1024;
        t.textureCompression=TextureImporterCompression.CompressedHQ;
    }
    void OnPostprocessTexture(Texture2D texture){
        if(Match)RainPost.NightPortrait.Cutout(texture);
    }
}
