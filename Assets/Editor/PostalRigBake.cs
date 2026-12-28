using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

// Geometry in original top-left canvas coordinates. The costumes have
// different sleeve seams, wrist angles, letters and hidden skirt pleats.
static class PostalRigBake {
    const string Root="Assets/Resources/PostalRig/";
    [MenuItem("Rain Post/Bake menu rigs")]
    public static void Bake(){
        Directory.CreateDirectory(Root);
        BakeSuit(false);
        BakeSuit(true);
        BakeLayer("rain",180,400,new int[]{
            310,455,321,449,335,448,347,453,357,464,361,480,356,515,406,523,
            372,613,195,579,241,499,276,504,284,493,304,475});
        BakeLayer("xmas",190,480,new int[]{
            320,556,335,540,345,534,359,533,373,540,381,552,383,569,373,604,
            424,612,398,712,212,681,255,585,294,591,296,582});
        BakeLayer("sort",176,344,new int[]{
            197,482,202,469,218,448,232,444,247,447,260,456,254,414,262,414,
            260,405,268,405,266,395,276,396,275,391,401,393,401,406,408,407,
            408,414,415,414,415,417,423,418,418,436,423,438,405,484,417,483,
            420,487,415,493,407,497,406,507,398,514,396,519,391,525,390,538,
            383,537,381,542,367,539,367,550,266,531,266,523,262,523,262,514,
            234,511,201,499,196,492});
        AssetDatabase.Refresh();
        Debug.Log("POSTAL_RIG_BAKED");
    }
    static void Save(string name,Texture2D t){
        File.WriteAllBytes(Root+name+".png",t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }
    // Scanline boundary of the cuff and gloved hand, from back seam to thumb.
    static readonly Vector3[] White={
        new Vector3(462,412,413),new Vector3(465,399,425),new Vector3(471,389,437),
        new Vector3(480,381,444),new Vector3(489,378,448),new Vector3(496,379,451),
        new Vector3(505,372,446),new Vector3(516,363,442),new Vector3(530,352,440),
        new Vector3(540,346,436),new Vector3(552,343,430),new Vector3(567,340,423)};
    static readonly Vector3[] Black={
        new Vector3(455,384,385),new Vector3(458,372,396),new Vector3(465,359,406),
        new Vector3(476,349,413),new Vector3(487,348,416),new Vector3(497,348,414),
        new Vector3(510,338,407),new Vector3(525,325,403),new Vector3(531,323,401),
        new Vector3(546,321,397),new Vector3(560,320,394)};
    static float Glove(Vector3[] edge,float x,float y){
        if(y<edge[0].x)return -10;
        for(int i=1;i<edge.Length;i++){
            Vector3 a=edge[i-1],b=edge[i];
            if(y>b.x)continue;
            var v=Vector3.Lerp(a,b,(y-a.x)/(b.x-a.x));
            return Min(x-v.y,v.z-x);
        }
        return -10;
    }
    static float Letter(bool gala,float x,float y){
        // Signed distances to the four edges, positive inside.
        return gala?
            Min(Min(y-534-(x-304)*.132f,687.5f+(x-391)*.234f-y),
                Min(x-304+(y-534)*.419f,439-x-(y-561)*.377f)):
            Min(Min(y-547-(x-306)*.139f,683+(x-458)*.15f-y),
                Min(x-306+(y-547)*.416f,484-x-(y-572)*.228f));
    }
    static Color At(Texture2D t,float x,float y)=>t.GetPixel(RoundToInt(x),1535-RoundToInt(y));
    // Continue pleats from the hem, waistcoat from the right edge and the cape
    // from its left edge. Seams overlap under the hand and envelope.
    static Color Lining(Texture2D t,bool gala,float x,float y){
        float hem=gala?688+(x-391)*.234f:683+(x-458)*.15f;
        float depth=Max(0,hem-y);
        float fold=x-depth*(gala?.39f:.50f);
        float bottom=gala?688+(fold-391)*.234f:683+(fold-458)*.15f;
        Color skirt=At(t,Max(gala?263:273,fold),bottom+5+depth*.065f);
        Color cloak=At(t,gala?320:343,Min(y,531));
        if(gala)cloak=At(t,307,Min(y,526));
        float border=gala?439-.377f*(y-561):484-.228f*(y-572);
        float inset=Max(0,border-x);
        // Extend light and shadow along the sloping fabric, avoiding the buckle and pin.
        float seamY=y-(gala?.35f:.64f)*inset;
        float sampleY=Clamp(seamY,gala?559:573,gala?613:633);
        float sampleX=(gala?439-.377f*(sampleY-561):484-.228f*(sampleY-572))+5;
        Color jacket=At(t,sampleX,sampleY);
        jacket=Color.Lerp(jacket,At(t,sampleX+4,sampleY+2),.4f);
        if(!gala){
            float crease=x+.62f*(y-570)-459;
            Color cloth=Color.Lerp(new Color(.75f,.72f,.80f),new Color(.98f,.95f,.96f),
                SmoothStep(0,1,InverseLerp(553,604,y-.3f*inset)));
            cloth=Color.Lerp(cloth,new Color(.63f,.58f,.69f),.42f*Exp(-crease*crease/12));
            jacket=Color.Lerp(cloth,jacket,InverseLerp(5,1,inset));
        }
        float edge=gala?620+(x-419)*.36f:633+(x-471)*.70f;
        Color torso=Color.Lerp(jacket,skirt,SmoothStep(0,1,InverseLerp(edge-2,edge+1,y)));
        float start=gala?426-.62f*(y-541):444-.71f*(y-540);
        Color vest=gala?At(t,420,536):At(t,455,546);
        if(!gala)vest=Color.Lerp(At(t,444,524),vest,InverseLerp(528,544,y));
        torso=Color.Lerp(vest,torso,SmoothStep(0,1,InverseLerp(start-2,start+1,x)));
        torso=Color.Lerp(torso,skirt,InverseLerp(hem-48,hem-3,y));
        Color lining=Color.Lerp(cloak,torso,InverseLerp((gala?392:430)-.95f*(y-495), (gala?396:434)-.95f*(y-495),x));
        if(y<526){
            Color cuff=Color.Lerp(At(t,gala?390:417,gala?451:458),At(t,gala?417:458,gala?474:486),
                InverseLerp(gala?388:415,gala?410:446,x));
            lining=Color.Lerp(cuff,lining,InverseLerp(487,524,y));
        }
        if(y>hem-8)lining=Color.Lerp(lining,skirt,InverseLerp(hem-8,hem,y));
        float shade=Lerp(1,.90f,InverseLerp(0,30,inset)*InverseLerp(0,35,depth));
        float alpha=1;
        if(!gala&&x<371&&y>604){
            // Negative space between cape and hem.
            float cape=620-.55f*(x-272)-y;
            float skirtEdge=y-655+.72f*(x-289);
            alpha=InverseLerp(-1,1,Max(cape,skirtEdge));
            if(skirtEdge>cape){
                float ledge=Max(0,skirtEdge);
                Color rim=Color.Lerp(new Color(.16f,.14f,.24f),new Color(.67f,.64f,.76f),InverseLerp(0,3,ledge));
                rim=Color.Lerp(rim,new Color(.14f,.12f,.22f),InverseLerp(4,14,ledge));
                lining=Color.Lerp(rim,skirt,InverseLerp(12,26,ledge));
            }
        }
        return new Color(lining.r*shade,lining.g*shade,lining.b*shade,alpha);
    }
    // Subpixel edge coverage for each costume's rigid foreground.
    internal static float Edge(int[] outline,float x,float y){
        bool inside=false;
        float distance=100;
        for(int i=0,j=outline.Length-2;i<outline.Length;j=i,i+=2){
            float ax=outline[j],ay=outline[j+1],dx=outline[i]-ax,dy=outline[i+1]-ay;
            float u=x-ax,v=y-ay;
            if((ay>y)!=(ay+dy>y)&&u<dx*v/dy)inside=!inside;
            float k=Clamp01((u*dx+v*dy)/(dx*dx+dy*dy));
            u-=k*dx;v-=k*dy;
            distance=Min(distance,u*u+v*v);
        }
        return (inside?1:-1)*Sqrt(distance);
    }
    static Color Beneath(string style,Texture2D src,int x,int y){
        if(style=="rain"){
            // Continue the diagonal shoulder strap and the gold chain.
            if(y<516)return At(src,366,Min(y,500));
            if(x<297-.68f*(y-578))return Color.clear;
            if(x<355-.65f*(y-603)){
                float chain=x+.58f*(y-600)-307;
                Color coat=At(src,327,615);
                return Color.Lerp(coat,At(src,303,606),Clamp01(2-Abs(chain)));
            }
            float boundary=406-.38f*(y-523);
            float inset=Max(0,boundary-x);
            float v=Clamp(y-.35f*inset,522,615);
            Color shirt=At(src,410-.38f*(v-523),v);
            Color shadow=At(src,384,590);
            return Color.Lerp(shirt,shadow,InverseLerp(3,15,inset));
        }
        if(style=="xmas"){
            if(y<580)return At(src,384,Min(563,y));
            float band=y+.43f*(x-246);
            if(x<300-1.18f*(y-700)){
                if(band>689&&band<711)return At(src,244,696);
                return Color.clear;
            }
            // Follow the diagonal crimson pleats beyond the seal. Blend from
            // the intact side seam into the uninterrupted fabric below.
            float depth=Max(0,424-.26f*(y-612)-x);
            float along=Clamp(y+.84f*depth,610,714);
            Color edge=At(src,429-.26f*(along-612),along);
            float u=Clamp(x-.62f*Max(0,716-y),300,406);
            Color velvet=At(src,u,717+Max(0,398-u)*.025f);
            return Color.Lerp(edge,velvet,Max(InverseLerp(2,42,depth),InverseLerp(690,712,y)));
        }
        if(x<268&&y<510)return At(src,Clamp(x,226,249),427);
        if(x<301-.48f*(y-536)&&y>508)return Color.clear;
        // Apron folds behind the stack of letters.
        float seam=x+.14f*(y-546);
        Color cloth=Color.Lerp(At(src,329,555),At(src,365,559),.5f+.4f*Sin(.083f*seam));
        return Color.Lerp(cloth,At(src,313,553),Clamp01(3-Abs(seam-314)));
    }
    static void BakeLayer(string style,int left,int top,int[] outline){
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        source.LoadImage(File.ReadAllBytes("Assets/Resources/CharacterVariants/baikan/baikan_"+style+"_standard.png"));
        if(source.width!=1024||source.height!=1536)throw new InvalidDataException(style);
        var body=new Texture2D(1024,1536,TextureFormat.RGBA32,false);
        body.SetPixels32(source.GetPixels32());
        var hand=new Texture2D(256,256,TextureFormat.RGBA32,false);
        for(int j=0;j<256;j++)for(int i=0;i<256;i++){
            int x=left+i,y=top+j;
            float d=Edge(outline,x+.5f,y+.5f);
            Color c=At(source,x,y);
            if(d>-3){
                float overlap=style=="sort"?InverseLerp(211,232,x):
                    style=="rain"?InverseLerp(453,474,y):InverseLerp(538,558,y);
                float weight=SmoothStep(0,1,InverseLerp(-2.8f,-.35f,d))*overlap;
                body.SetPixel(x,1535-y,Color.Lerp(c,Beneath(style,source,x,y),weight));
            }
            c.a*=SmoothStep(0,1,InverseLerp(-.8f,.8f,d));
            hand.SetPixel(i,255-j,c);
        }
        Save(style+"_body",body);
        Save(style+"_hand",hand);
        Object.DestroyImmediate(source);
    }
    static void BakeSuit(bool gala){
        string style=gala?"gala":"original";
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        source.LoadImage(File.ReadAllBytes("Assets/Resources/CharacterVariants/baikan/baikan_"+style+"_standard.png"));
        if(source.width!=1024||source.height!=1536)throw new InvalidDataException(style);
        var body=new Texture2D(1024,1536,TextureFormat.RGBA32,false);
        body.SetPixels32(source.GetPixels32());
        var hand=new Texture2D(256,256,TextureFormat.RGBA32,false);
        for(int j=0;j<256;j++)for(int i=0;i<256;i++){
            int x=240+i,y=440+j;
            float d=Max(Glove(gala?Black:White,x+.5f,y+.5f),Letter(gala,x+.5f,y+.5f));
            Color c=At(source,x,y);
            if(d>-3){
                Color fill=Lining(source,gala,x,y);
                float cover=SmoothStep(0,1,InverseLerp(-2.8f,-.25f,d))*InverseLerp(gala?459:466,gala?486:493,y);
                body.SetPixel(x,1535-y,Color.Lerp(c,fill,cover));
            }
            c.a*=SmoothStep(0,1,InverseLerp(-.55f,.92f,d));
            hand.SetPixel(i,255-j,c);
        }
        Save(style+"_body",body);
        Save(style+"_hand",hand);
        Object.DestroyImmediate(source);
    }
}
class PostalRigImport:AssetPostprocessor {
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/PostalRig/"))return;
        var t=(TextureImporter)assetImporter;
        t.npotScale=TextureImporterNPOTScale.None;
        t.mipmapEnabled=false;t.alphaIsTransparency=true;
        t.wrapMode=TextureWrapMode.Clamp;
        t.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
