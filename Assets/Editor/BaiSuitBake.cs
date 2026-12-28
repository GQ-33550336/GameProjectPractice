using UnityEngine;
using UnityEditor;
using RainPost;
using System.IO;
using static UnityEngine.Mathf;
using static BaiBake;

static class BaiSuitBake {
    // Outlines follow the jaw, scarf, hanging curl, sleeve, stationery and fingers.
    sealed class Cut {
        public int[] head,curl,sleeve,paper,finger;
        public int left,top,chin,neck;
        public Cut(int x,int y,int bottom,int n,int[] h,int[] c,int[] s,int[] p,int[] f){
            left=x;top=y;chin=bottom;neck=n;
            head=h;curl=c;sleeve=s;paper=p;finger=f;
        }
    }
    static Cut Contours(string id){
        switch(id){
            case "gala":return new Cut(240,440,238,483,
                new[]{275,0,610,0,610,148,559,191,532,210,511,206,511,198,497,216,475,239,438,226,415,218,379,231,352,250,275,250},
                new[]{369,191,390,185,412,211,431,235,442,254,441,275,430,291,414,288,425,283,429,271,420,251,394,229},
                new[]{335,436,350,420,389,403,428,392,443,427,442,469,433,491,412,506,373,488,343,470},
                new[]{304,535,439,562,391,688,255,652},
                new[]{352,529,373,531,368,565,363,577,356,583,348,582,348,573,351,554});
            case "rain":return new Cut(180,400,283,490,
                new[]{184,0,730,0,730,231,658,234,624,230,601,213,571,232,557,244,514,252,514,236,494,263,472,283,429,274,399,267,381,276,373,295,346,299,335,299,324,306,267,306,184,291},
                new[]{374,243,392,235,421,266,434,291,435,311,427,330,402,347,416,333,425,311,416,285,393,272},
                new[]{288,462,289,443,302,426,324,400,355,390,388,405,396,437,386,487,370,516,322,504,285,493},
                new[]{241,500,406,523,371,614,195,579},
                new[]{302,487,324,490,321,511,316,523,308,530,300,530,298,524,301,511});
            case "xmas":return new Cut(190,480,268,491,
                new[]{193,0,621,0,621,171,559,224,541,245,514,251,514,236,496,256,483,269,432,253,395,255,376,262,356,274,333,281,313,298,193,284},
                new[]{383,221,401,214,424,246,450,269,465,297,466,320,457,335,438,331,449,330,455,320,447,298,425,270,407,262},
                new[]{322,483,345,461,359,429,364,409,389,416,427,435,427,480,431,523,402,551,377,579,322,562,315,521,326,512},
                new[]{255,586,424,612,397,713,212,681},
                new[]{325,575,347,577,344,598,339,612,332,621,322,620,320,615,324,603});
            case "sort":return new Cut(176,344,237,449,
                new[]{226,0,587,0,587,146,527,190,512,200,510,216,495,222,480,218,478,187,463,211,442,237,399,226,378,219,350,241,303,268,226,267},
                new[]{342,199,357,189,380,220,394,249,397,270,389,293,372,296,383,287,384,270,375,247,357,225},
                new[]{193,458,207,435,206,406,239,399,248,382,270,363,285,350,308,366,309,390,278,424,266,462,253,512,232,521,203,501},
                new[]{254,414,262,414,260,405,268,405,266,395,276,396,275,391,401,393,401,406,408,407,408,414,415,414,415,417,423,418,418,436,423,438,405,484,390,538,383,537,381,542,367,539,367,550,266,531,266,523,262,523,262,514,261,460},
                new[]{281,482,298,473,317,478,344,463,365,464,385,462,392,463,390,470,383,475,354,478,376,484,416,483,420,487,415,493,407,497,406,507,398,514,396,519,391,525,360,532,324,523,311,525,296,529,282,518,278,501});
            default:throw new InvalidDataException(id);
        }
    }
    static readonly int[] parcel={694,283,828,267,954,280,942,416,902,425,873,442,822,459,776,458,747,477,733,471,694,455,727,428,694,418};
    static readonly int[] support={598,494,605,468,619,454,656,451,723,438,739,470,667,507,617,527,608,522};
    static float D(int[] line,int x,int y)=>PostalRigBake.Edge(line,x+.5f,y+.5f);
    static Color Sample(Color32[] pixels,int x,int y)=>pixels[(1535-y)*1024+x];
    static Color Mask(Color c,float d){c.a*=Clamp01(.5f+d);return c;}
    [MenuItem("Rain Post/Bake Bai costumes")]
    public static void Bake(){
        PostalRigBake.Bake();
        foreach(var suit in BaiSuit.All)Export(suit);
        AssetDatabase.Refresh();
        Debug.Log("BAKED Bai costumes");
    }
    public static void TestBuild(){BaiBake.Export();Bake();DeliveryBuild.Smoke();}
    static void Export(BaiSuit suit){
        BeginLayout();
        string id=suit.name;
        Cut cut=Contours(id);
        string dir=id+"/";
        Directory.CreateDirectory("Assets/Resources/PostalRig/Bai/"+dir);
        var art=Load("Assets/Resources/CharacterVariants/baikan/baikan_"+id+"_standard.png");
        var clean=Load(PostalRigBake.Root+id+"_body.png");
        var hand=new Texture2D(2,2);
        hand.LoadImage(File.ReadAllBytes(PostalRigBake.Root+id+"_hand.png"));
        var moving=hand.GetPixels32();
        Object.DestroyImmediate(hand);
        Color Art(int x,int y)=>Sample(art,x,y);
        Color Glove(int x,int y){
            x-=cut.left;y-=cut.top;
            return x<0||x>=256||y<0||y>=256?Color.clear:moving[(255-y)*256+x];
        }
        bool sorting=suit.Sorting;
        int bend=(int)suit.elbow.y;
        int wrist=(int)suit.wrist.y;
        // Fill behind the moving silhouette by continuing nearby collar, fabric
        // and hair samples. The earlier cleaned torso supplies the hidden waist.
        Color Body(int x,int y){
            Color c=Sample(clean,x,y);
            if(y<356&&x<735){
                if(D(cut.head,x,y)>-.5f){
                    // Overlap the stationary collar below the rotating head.
                    if(y>cut.chin-24&&x<cut.neck-30&&x>(id=="xmas"?382:id=="rain"?358:330)&&D(cut.head,x,y)<9){
                        int sy=y;
                        while(sy<cut.chin+22&&D(cut.head,x,sy)>-1)sy++;
                        return Art(x,sy+2);
                    }
                    if(y>cut.chin-40&&Abs(x-cut.neck)<27)return Art(x,cut.chin+3);
                    if(y>cut.chin-31&&x>cut.neck+24&&x<cut.neck+62)return Art(x,cut.chin+1);
                    if(y>cut.chin-15&&x>cut.neck-75&&x<cut.neck-24)return Art(x,cut.chin+1);
                    return Color.clear;
                }
                if(y>cut.chin-7&&D(cut.curl,x,y)>-1){
                    int from=id=="gala"?408:id=="rain"?394:id=="xmas"?429:405;
                    c=Art(from,y);
                }
            }
            if(!sorting&&y>bend-34&&y<wrist+92&&x>268&&x<448){
                float edge=D(cut.sleeve,x,y);
                float w=InverseLerp(bend-34,bend-9,y);
                float panel=Clamp01((edge+2)/2);
                if(id=="xmas"){
                    // The fur hem curves behind the embroidered cuff.
                    float h=y-.14f*(x-381);
                    float d=x+.19f*(y-542);
                    panel=Max(panel,InverseLerp(402,390,d)*InverseLerp(292,313,x)*InverseLerp(587,570,y));
                    Color velvet=Color.Lerp(Art(434,475),Art(433,538),InverseLerp(475,552,y));
                    Color trim=Color.Lerp(Art(410,561),Art(399,568),InverseLerp(549,577,h));
                    Color lining=Color.Lerp(velvet,trim,InverseLerp(547,550,h));
                    if(h>577)lining=Color.Lerp(lining,Art(391,581),InverseLerp(577,580,h));
                    if(x<376&&h>575)lining=Color.Lerp(lining,Color.clear,InverseLerp(575,579,h));
                    c=Color.Lerp(c,lining,w*panel);
                }else if(id=="rain"){
                    float seam=x+.46f*(y-506);
                    float coat=InverseLerp(408,399,seam)*InverseLerp(329,344,seam)*InverseLerp(467,498,y);
                    panel=Max(panel,coat);
                    Color navy=Color.Lerp(Art(386,479),Art(384,501),InverseLerp(350,390,seam));
                    navy=Color.Lerp(navy,Art(391,467),.73f*Exp(-Pow((seam-376)/3,2)));
                    navy=Color.Lerp(navy,Art(373,457),.65f*Exp(-Pow((seam-382)/1.7f,2)));
                    c=Color.Lerp(c,navy,w*panel*InverseLerp(560,531,y));
                }else{
                    float seam=x+.48f*(y-495);
                    panel=Max(panel,InverseLerp(440,408,seam)*InverseLerp(330,348,seam));
                    Color navy=Color.Lerp(Art(445,460),Art(425,522),InverseLerp(446,527,y));
                    Color cloth=Color.Lerp(Art(311,505),navy,InverseLerp(359,365,seam));
                    c=Color.Lerp(c,cloth,w*panel*InverseLerp(563,536,y));
                }
            }
            if(sorting&&x>298&&x<410&&y>=494&&y<564){
                int sy=Max(y,557);
                float amount=InverseLerp(410,395,x)*InverseLerp(298,316,x)*InverseLerp(564,532,y);
                c=Color.Lerp(c,Art(x,sy),amount);
            }
            if(sorting&&x>190&&x<270&&y>430&&y<528){
                if(y>501&&x>216&&x<261)c=Art(x,Min(522,y+12));
            }
            if(sorting&&x>585&&y>255&&y<536){
                if(D(parcel,x,y)>-.5f){
                    if(y<339||x>935)return Color.clear;
                    return Art(686,Min(y,413));
                }
                if(D(support,x,y)>-.5f&&x>609)return Art(x,Max(y,530));
            }
            return c;
        }
        Save(dir+"Head",0,0,1024,1536,(x,y)=>y>306||x>734?Color.clear:Mask(Art(x,y),D(cut.head,x,y)));
        Save(dir+"Lock",320,176,160,192,(x,y)=>Mask(Art(x,y),D(cut.curl,x,y)));
        Save(dir+"Hair",736,144,288,624,(x,y)=>y<752?Body(x,y):Color.clear);
        Save(dir+"Hem",0,576,1024,960,(x,y)=>x>=738&&y<750?Color.clear:Body(x,y));
        Save(dir+"Body",0,144,752,448,(x,y)=>x>=738?Color.clear:Body(x,y));
        Save(dir+"Upper",176,336,288,256,(x,y)=>Mask(Art(x,y),D(cut.sleeve,x,y)));
        Save(dir+"Cuff",176,336,288,256,(x,y)=>Mask(Glove(x,y),sorting?306-x:wrist+14-y));
        Save(dir+"Palm",176,336,288,304,(x,y)=>{
            Color g=Glove(x,y);
            if(sorting)return Mask(g,Min(x-244,Min(319-x,y-458)));
            float d=D(cut.paper,x,y);
            if(d>-1&&d<9&&Abs(x-suit.grip.x)<29&&y<suit.grip.y+22)
                return Mask(Glove(x,y-12),9-d);
            float width=id=="rain"?49:id=="xmas"?46:41;
            return Mask(g,Min(width-Abs(x-suit.grip.x),Min(y-wrist+10,-d)));
        });
        Save(dir+"Letter",176,336,288,400,(x,y)=>{
            float edge=D(cut.paper,x,y);
            if(edge<-.6f)return Color.clear;
            Color c=Art(x,y);
            if(sorting){
                if(y>456&&D(cut.finger,x,y)>-2)c=Art(306,442);
            }else if(D(cut.finger,x,y)>-3)c=Art(x+25,y+4);
            return Mask(c,edge);
        });
        Save(dir+"Thumb",176,336,288,304,(x,y)=>Mask(Art(x,y),D(cut.finger,x,y)));
        if(sorting){
            Save(dir+"Reach",576,416,176,128,(x,y)=>Mask(Art(x,y),D(support,x,y)));
            Save(dir+"Parcel",688,256,288,240,(x,y)=>Mask(Art(x,y),D(parcel,x,y)));
        }
        FinishLayout(dir);
    }
}
