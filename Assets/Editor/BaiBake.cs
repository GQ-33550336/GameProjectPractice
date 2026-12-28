using System.IO;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

// All contours are measured in the original drawing, from the top left.
static class BaiBake {
    const string Folder="Assets/Resources/PostalRig/Bai/";
    static readonly int[] sleeve={371,462,381,444,403,427,442,411,472,400,478,427,478,474,472,501,441,525,382,495,372,489};
    static readonly int[] glove={380,498,379,484,387,471,401,463,417,462,434,469,446,480,452,502,445,516,441,523,442,539,429,565,345,555,350,540};
    static readonly int[] paper={306,547,484,572,458,683,261,653};
    static readonly int[] thumb={381,536,403,539,402,556,398,572,392,581,385,585,379,584,374,579,377,566};
    static readonly int[] head={285,0,614,0,614,188,573,228,551,237,543,263,520,258,519,229,507,246,486,271,456,263,430,252,404,267,384,273,359,295,285,295};
    static readonly int[] lockHair={380,231,400,214,411,230,430,249,452,278,460,302,459,316,450,322,435,313,445,310,431,289,408,275,392,258};
    static Color32[] source,plate;
    static Color At(int x,int y)=>source[(1535-y)*1024+x];
    static float D(int[] p,int x,int y)=>PostalRigBake.Edge(p,x+.5f,y+.5f);
    static Color Mask(Color c,float edge){c.a*=Clamp01(edge+.5f);return c;}
    static int Tail(int y)=>y<420?650+(y-420)/3:y<520?650+(y-420)*85/100:735;
    static Color Body(int x,int y){
        Color c=At(x,y);
        if(y>390&&y<699&&x>243&&x<501){
            float hole=Max(D(sleeve,x,y),Max(D(glove,x,y),D(paper,x,y)));
            // Align the clean plate's belt to the original buckle. Continue the
            // plain shirt panel across the extra row of buttons in the plate.
            int py=y+RoundToInt(Clamp01((y-456)/32f)*Clamp01((570-y)/35f)*(10-.064f*(x-430)));
            int px=x;
            if(py<518&&x>464)px=464+RoundToInt((x-464)*.13f);
            float fill=Clamp01((hole+6)/4);
            if(y>=490&&y<=542&&x<=470)fill=Max(fill,Clamp01((470-x)/14f)*Clamp01((y-490)/8f)*Clamp01((542-y)/8f)*Clamp01((x-406)/10f));
            c=Color.Lerp(c,plate[(1535-py)*1024+px],fill);
        }
        if(x<616&&y<324){
            float cut=D(head,x,y);
            if(cut>-.5f){
                // Continue the neck beneath the jaw and the hair behind the ear.
                if(x>=466&&x<=518&&y>211)return At(x,273);
                if(x>=518&&y>207&&x<563)return At(x,264);
                if(x>=392&&x<466&&y>244)return At(x,273);
                return Color.clear;
            }
            if(D(lockHair,x,y)>-2&&x>401&&y>259)c=At(426,Clamp(y+8,289,311));
        }
        return c;
    }
    static RainPost.BaiLayout layout;
    internal static void BeginLayout(){layout=new RainPost.BaiLayout();}
    internal static void FinishLayout(string dir){
        File.WriteAllText(Folder+dir+"Layout.json",JsonUtility.ToJson(layout,true));
        layout=null;
    }
    internal static void Save(string name,int left,int top,int w,int h,System.Func<int,int,Color> draw){
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            pixels[(h-1-y)*w+x]=draw(left+x,top+y);
        // Preserve the seam coverage of large panels. The smaller moving pieces
        // can drop transparent rows without changing their original joint positions.
        string key=Path.GetFileName(name);
        int x0=0,y0=0,x1=w,y1=h;
        if(key!="Body"&&key!="Hem"&&key!="Hair"){
            x0=w;y0=h;x1=y1=0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                if(pixels[(h-1-y)*w+x].a==0)continue;
                x0=Min(x0,x);y0=Min(y0,y);x1=Max(x1,x+1);y1=Max(y1,y+1);
            }
            if(x1<=x0||y1<=y0)throw new InvalidDataException(name+" is empty");
            // Four pixels of texture bleed, aligned with the arm's four-pixel grid.
            x0=Max(0,(x0-4)&~3);y0=Max(0,(y0-4)&~3);
            x1=Min(w,(x1+7)&~3);y1=Min(h,(y1+7)&~3);
        }
        int width=x1-x0,height=y1-y0;
        var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);
        var cropped=new Color32[width*height];
        for(int i=0;i<height;i++)
            System.Array.Copy(pixels,(h-y1+i)*w+x0,cropped,i*width,width);
        tex.SetPixels32(cropped);tex.Apply();
        layout.pieces.Add(new RainPost.BaiLayout.Piece{name=name,x=left+x0,y=top+y0,width=width,height=height});
        File.WriteAllBytes(Folder+name+".png",tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
    internal static Color32[] Load(string path){
        var tex=new Texture2D(2,2);
        if(!tex.LoadImage(File.ReadAllBytes(path))||tex.width!=1024||tex.height!=1536)
            throw new InvalidDataException(path);
        var p=tex.GetPixels32();Object.DestroyImmediate(tex);return p;
    }
    public static void TestBuild(){Export();DeliveryBuild.Smoke();}
    [MenuItem("Rain Post/Bake Bai skeleton")]
    public static void Export(){
        Directory.CreateDirectory(Folder);
        BeginLayout();
        source=Load("Assets/Resources/CharacterVariants/baikan/baikan_original_standard.png");
        plate=Load("Tools/BaiBones/behind.png");
        Save("Hair",512,192,512,512,(x,y)=>y>=215&&x>=Tail(y)-2?At(x,y):Color.clear);
        Save("Hem",0,576,1024,960,(x,y)=>y<704&&x>=Tail(y)?Color.clear:Body(x,y));
        Save("Body",0,192,768,400,(x,y)=>y>=215&&x>=Tail(y)?Color.clear:Body(x,y));
        Save("Head",0,0,1024,1536,(x,y)=>x<280||x>616||y>299?Color.clear:Mask(At(x,y),D(head,x,y)));
        Save("Lock",368,208,112,128,(x,y)=>Mask(At(x,y),D(lockHair,x,y)));
        Save("Upper",352,384,144,160,(x,y)=>Mask(At(x,y),D(sleeve,x,y)));
        Save("Cuff",352,448,112,96,(x,y)=>Mask(At(x,y),Min(D(glove,x,y),520-y)));
        Save("Palm",336,480,128,112,(x,y)=>{
            float d=D(paper,x,y);
            if(d>-2&&y>541)return Mask(At(x,RoundToInt(540+.14f*(x-306))),Min(563+.14f*(x-306)-y,Min(x-347,428-x)));
            return Mask(At(x,y),Min(D(glove,x,y),y-494));
        });
        Save("Letter",248,536,248,160,(x,y)=>{
            Color c=At(x,y);
            if(x>=368&&x<408&&y<589&&D(thumb,x,y)>-5)c=At(x-32,y-4);
            return Mask(c,D(paper,x,y));
        });
        Save("Thumb",368,528,48,64,(x,y)=>Mask(At(x,y),D(thumb,x,y)));
        FinishLayout("");
        source=plate=null;
        AssetDatabase.Refresh();
        Debug.Log("BAKED Bai");
    }
}
