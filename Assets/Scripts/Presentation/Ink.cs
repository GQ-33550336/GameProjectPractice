using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RainPost {
    // Logical canvas. Only the game clock runs in Update. The draw pass never advances play.
    public static class Ink {
        public static readonly Color Night=Hex("101530"), Panel=Hex("1b2448"), Paper=Hex("fffaf0"),
            Gold=Hex("f8dc9b"), Jade=Hex("9adff4"), Red=Hex("ff9387"), Muted=Hex("c0cce5"), Black=Hex("070c21");
        static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        public static bool Active;
        public static Vector2 Mouse;
        public static Action<string> Cue;
        public static readonly TextAnchor Left=TextAnchor.MiddleLeft, Center=TextAnchor.MiddleCenter,Right=TextAnchor.MiddleRight;
        public static Color Hex(string hex){
            Color v;
            ColorUtility.TryParseHtmlString(hex.StartsWith("#")?hex:"#"+hex,out v);
            return v;
        }
        public static Color Fade(Color c,float a){c.a=a;return c;}
        // Large scene and outfit assets are requested by the immediate UI each frame.
        // Let brief overlays reuse them and stagger disposal across frames.
        static readonly Dictionary<string,int> lastUsed=new Dictionary<string,int>();
        static int frame;
        static void TrimArt(){
            string stale=null;
            foreach(var item in lastUsed){
                if(frame-item.Value>60){stale=item.Key;break;}
            }
            if(stale==null)return;
            var texture=textures[stale];
            lastUsed.Remove(stale);
            textures.Remove(stale);
            if(lastScene==texture)lastScene=null;
            if(texture)Resources.UnloadAsset(texture);
        }
        internal static void KeepArt(string name){
            if(lastUsed.ContainsKey(name))lastUsed[name]=frame;
        }
        public static Texture2D Tex(string name){
            if(!textures.TryGetValue(name,out var t)){
                t=Resources.Load<Texture2D>(name);
                if(t&&(name=="LocalArt/Shop"||name=="LocalArt/Rail"||
                       name.StartsWith("Art/",StringComparison.Ordinal)||
                       name.StartsWith("RainPostArt/",StringComparison.Ordinal)||
                       name.StartsWith("NightRun/",StringComparison.Ordinal)||
                       name.StartsWith("PortraitFallback/",StringComparison.Ordinal)||
                       name.StartsWith("CharacterVariants/",StringComparison.Ordinal)||
                       name.StartsWith("ScenesRain/",StringComparison.Ordinal)||
                       name.StartsWith("RainPostChibi/",StringComparison.Ordinal)||
                       name.StartsWith("PostalRig/Bai/",StringComparison.Ordinal)))
                    lastUsed[name]=frame;
                textures[name]=t;
            }else KeepArt(name);
            return t;
        }

        static RectTransform root;
        static TMP_FontAsset normal, brush;
        static TextMeshProUGUI measure;
        static bool pressed;
        static int cursor;
        static readonly List<Graphic> order = new List<Graphic>();
        static readonly Dictionary<Type,Stack<Graphic>> pool = new Dictionary<Type,Stack<Graphic>>();
        static readonly Dictionary<(int,int),Sprite> shapes = new Dictionary<(int,int),Sprite>();
        static Texture2D gradient;

        public static void Setup(Transform parent)
        {
            var canvas = new GameObject("Rain Post UI",typeof(Canvas),typeof(CanvasScaler));
            canvas.transform.SetParent(parent,false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = new GameObject("Viewport",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            root.SetParent(canvas.transform,false);
            root.sizeDelta = scaler.referenceResolution;
            normal = CreateFont("Body");
            brush = CreateFont("Brush");
            brush.fallbackFontAssetTable = new List<TMP_FontAsset>{normal};
            measure = Make<TextMeshProUGUI>();
            measure.transform.SetParent(canvas.transform,false);
            measure.font = normal;
            measure.fontSize = 24;
            measure.raycastTarget = false;
            gradient = new Texture2D(256,1,TextureFormat.RGBA32,false);
            for(int n=0;n<256;n++) gradient.SetPixel(n,0,Fade(Color.white,Mathf.SmoothStep(1,0,n/255f)));
            gradient.wrapMode = TextureWrapMode.Clamp;
            gradient.Apply();
        }

        static TMP_FontAsset CreateFont(string name) => TMP_FontAsset.CreateFontAsset(
            Resources.Load<Font>("Fonts/"+name),64,6,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048);

        static RenderTexture background;
        static Texture lastScene;
        public static void Scenery(int id,bool soften){
            var art=Tex("ScenesRain/"+id);
            if(!art)return;
            Texture image=art;
            if(soften){
                if(!background)background=new RenderTexture(640,360,0);
                if(lastScene!=art||!background.IsCreated()){
                    var previous=RenderTexture.active;
                    try{Graphics.Blit(art,background);}
                    finally{RenderTexture.active=previous;}
                    lastScene=art;
                }
                image=background;
            }
            ImageUV(new Rect(0,0,1600,900),image,new Rect(0,0,1,1),Color.white);
        }
        public static void Dispose()
        {
            if(background){background.Release();UnityEngine.Object.Destroy(background);}
            lastScene=null;
            foreach(var sprite in shapes.Values){
                UnityEngine.Object.Destroy(sprite.texture);
                UnityEngine.Object.Destroy(sprite);
            }
            if(burnMaterial!=null)UnityEngine.Object.Destroy(burnMaterial);
            burnMaterial=null;
            foreach(var face in inserts.Values){face.Release();UnityEngine.Object.Destroy(face);}
            inserts.Clear();
            for(int i=0;i<mailLayers.Length;i++){
                if(mailLayers[i])UnityEngine.Object.Destroy(mailLayers[i]);
                mailLayers[i]=null;
            }
            if(strikeMaterial!=null)UnityEngine.Object.Destroy(strikeMaterial);
            strikeMaterial=null;
            if(flashMaterial!=null)UnityEngine.Object.Destroy(flashMaterial);
            flashMaterial=null;
            if(poseMaterial)UnityEngine.Object.Destroy(poseMaterial);
            poseMaterial=null;currentPose=-1;
            if(menuBody)UnityEngine.Object.Destroy(menuBody);
            menuBody=null;
            shapes.Clear();
            pool.Clear();
            order.Clear();
            lastUsed.Clear();
            textures.Clear();
            Cue = null;
            UnityEngine.Object.Destroy(gradient);
            foreach(var font in new[]{normal,brush}) if(font!=null){
                foreach(var t in font.atlasTextures) UnityEngine.Object.Destroy(t);
                UnityEngine.Object.Destroy(font.material);
                UnityEngine.Object.Destroy(font);
            }
        }

#if RAINPOST_TESTS
        public static Vector2? TestPointer;
        public static bool TestClick;
#endif
        public static void Begin()
        {
            frame++;
            cursor=0;
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            Vector2 pt=Input.mousePosition;
            Mouse=new Vector2(800+(pt.x-Screen.width*.5f)/scale,450-(pt.y-Screen.height*.5f)/scale);
            pressed=Input.GetMouseButtonDown(0);
#if RAINPOST_TESTS
            if(TestPointer.HasValue){Mouse=TestPointer.Value;pressed=TestClick;TestClick=false;}
#endif
            Active=true;
        }

        static void Release(Graphic item)
        {
            item.gameObject.SetActive(false);
            item.transform.SetAsLastSibling();
            if(!pool.TryGetValue(item.GetType(),out var stack))
                pool[item.GetType()]=stack=new Stack<Graphic>();
            stack.Push(item);
        }

        public static void End()
        {
            while(order.Count>cursor){
                int last=order.Count-1;
                Release(order[last]);
                order.RemoveAt(last);
            }
            TrimArt();
            if(inserts.Count>0)TrimMail();
        }

        static T Make<T>() where T : Graphic
        {
            var obj = new GameObject(typeof(T).Name, typeof(RectTransform));
            obj.SetActive(false);
            var graphic = obj.AddComponent<T>();
            if (graphic is TextMeshProUGUI label) label.font = normal;
            graphic.raycastTarget = false;
            obj.transform.SetParent(root, false);
            obj.SetActive(true);
            return graphic;
        }

        // Reuse the same UGUI nodes on stable screens. Preserve stacking on layout changes.
        internal static T Node<T>(Rect r,Color color,float angle=0) where T:Graphic
        {
            T item=cursor<order.Count ? order[cursor] as T : null;
            if(item==null){
                if(cursor<order.Count)Release(order[cursor]);
                if(pool.TryGetValue(typeof(T),out var stack)&&stack.Count>0){
                    item=(T)stack.Pop();
                    item.gameObject.SetActive(true);
                }else{
                    item=Make<T>();
                    item.raycastTarget=false;
                    item.transform.SetParent(root,false);
                    item.rectTransform.anchorMin=item.rectTransform.anchorMax=Vector2.up;
                }
                item.transform.SetSiblingIndex(cursor);
                if(cursor==order.Count)order.Add(item);
                else order[cursor]=item;
            }
            cursor++;
            var tr=item.rectTransform;
            tr.sizeDelta=r.size;
            tr.anchoredPosition=new Vector2(r.center.x,-r.center.y);
            tr.localRotation=Quaternion.Euler(0,0,-angle);
            item.color=ArtLight==1?color:Color.Lerp(Fade(Black,color.a),color,ArtLight);
            return item;
        }

        static void Label(Rect area,string value,int size,Color color,TextAnchor align,bool bold,TMP_FontAsset font)
        {
            if(string.IsNullOrEmpty(value))return;
            var label=Node<TextMeshProUGUI>(area,color);
            label.font=font;
            label.fontSize=size;
            label.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
            label.richText=false;
            label.alignment=align==Left?TextAlignmentOptions.Left:align==Right?TextAlignmentOptions.Right:TextAlignmentOptions.Center;
            label.text=value;
        }
        public static void Txt(float x,float y,float w,float h,string text,int size,Color c,TextAnchor align=TextAnchor.MiddleCenter,bool bold=false)
            => Label(new Rect(x,y,w,h),text,size,c,align,bold,normal);
        public static void Brush(float x,float y,float w,float h,string text,int size,Color c,TextAnchor align=TextAnchor.MiddleCenter)
            => Label(new Rect(x,y,w,h),text,size,c,align,false,brush);

        static Sprite Shape(int radius,int outline)
        {
            if(shapes.TryGetValue((radius,outline),out var sprite))return sprite;
            int n=radius*2+2;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=Mathf.Max(Mathf.Abs(x+.5f-n*.5f)-1,0);
                float dy=Mathf.Max(Mathf.Abs(y+.5f-n*.5f)-1,0);
                float depth=radius+.5f-Mathf.Sqrt(dx*dx+dy*dy);
                float alpha=Mathf.Clamp01(depth);
                if(outline>0)alpha-=Mathf.Clamp01(depth-outline);
                tex.SetPixel(x,y,Fade(Color.white,alpha));
            }
            tex.Apply();
            sprite=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*radius);
            return shapes[(radius,outline)]=sprite;
        }
        static void ShapeBox(Rect rect,Color c,float r,float thickness)
        {
            if(rect.width<=0||rect.height<=0||c.a<=0)return;
            var image=Node<Image>(rect,c);
            image.sprite=r>0?Shape(Mathf.CeilToInt(r),Mathf.RoundToInt(thickness)):null;
            image.type=r>0?Image.Type.Sliced:Image.Type.Simple;
        }
        public static void Box(float x,float y,float w,float h,Color c,float radius=0)
            => ShapeBox(new Rect(x,y,w,h),c,radius,0);
        public static void Border(float x,float y,float w,float h,Color c,float radius=8,float thickness=1.5f)
            => ShapeBox(new Rect(x,y,w,h),c,Mathf.Max(radius,thickness),thickness);
        public static void Line(float x1,float y1,float x2,float y2,float width,Color c)
        {
            float dx=x2-x1,dy=y2-y1,len=Mathf.Sqrt(dx*dx+dy*dy);
            var rect=new Rect((x1+x2-len)/2,(y1+y2-width)/2,len,width);
            var image=Node<Image>(rect,c,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
            image.sprite=null;
            image.type=Image.Type.Simple;
        }
        public static void ImageUV(Rect area,Texture texture,Rect uv,Color c,float angle=0)
        {
            if(!texture)return;
            var image=Node<RawImage>(area,c,angle);
            if(image.material!=image.defaultMaterial)image.material=null;
            image.texture=texture;
            image.uvRect=uv;
        }
        public static void Shade(float x,float y,float w,float h,Color c,bool reverse=false,bool vertical=false)
        {
            var area=vertical?new Rect(x+(w-h)/2,y+(h-w)/2,h,w):new Rect(x,y,w,h);
            ImageUV(area,gradient,new Rect(reverse?1:0,0,reverse?-1:1,1),c,vertical?90:0);
        }
        public static void Photo(string path,float x,float y,float w,float h,Color tint,ScaleMode mode=ScaleMode.ScaleAndCrop,float r=0)
        {
            var t=Tex(path);
            if(!t)return;
            float aspect=(float)t.width/t.height;
            if(mode==ScaleMode.ScaleToFit){
                float fit=Mathf.Min(w/t.width,h/t.height);
                ImageUV(new Rect(x+(w-fit*t.width)/2,y+(h-fit*t.height)/2,fit*t.width,fit*t.height),t,new Rect(0,0,1,1),tint);
            }else{
                float u=Mathf.Min(1,w/h/aspect),v=Mathf.Min(1,h/w*aspect);
                ImageUV(new Rect(x,y,w,h),t,new Rect((1-u)/2,(1-v)/2,u,v),tint);
            }
        }
        public static void Icon(string name,float x,float y,float size,Color c){
            if(name=="telephone"){
                float u=size/40;
                Box(x+3*u,y+6*u,34*u,7*u,c,3*u);
                for(int i=0;i<2;i++)Box(x+(2+27*i)*u,y+9*u,9*u,9*u,c,3*u);
                Box(x+14*u,y+12*u,12*u,9*u,c,2*u);
                Border(x+8*u,y+18*u,24*u,16*u,c,6*u,5*u);
                return;
            }
            if(!string.IsNullOrEmpty(name))Photo("Icons/"+name,x,y,size,size,c,ScaleMode.ScaleToFit);
        }
        public static void Obj(string name,float x,float y,float size,float alpha=1){
            Photo("Objects/"+name,x,y,size,size,Fade(Color.white,alpha),ScaleMode.ScaleToFit);
        }
        public static bool Hover(float x,float y,float w,float h)=>Active&&Mouse.x>=x&&Mouse.y>=y&&Mouse.x<x+w&&Mouse.y<y+h;
        public static bool ClickAnywhere=>Active&&pressed;
        public static bool Click(float x,float y,float w,float h){
            if(Hover(x,y,w,h)&&pressed){
                pressed=false;return true;
            }
            return false;
        }
        static Material flashMaterial,poseMaterial;
        static readonly Vector4[] leftEyes={new Vector4(423,210,24,.29f),new Vector4(475,206,0,.3f),new Vector4(491,171,20,.38f),new Vector4(483,219,22,.36f)};
        static readonly Vector4[] rightEyes={new Vector4(492,181,25,.39f),new Vector4(549,176,25,.28f),new Vector4(557,143,21,.29f),new Vector4(552,186,25,.47f)};
        static readonly Vector4[] mouths={new Vector4(477,240,14,.34f),new Vector4(526,232,21,.36f),new Vector4(538,200,14,.35f),new Vector4(534,242,15,.43f)};
        // Eye-local landmarks every six source pixels, from -24 through +24.
        // Each knot records lash centre, upper lash half-width, lower rim, closed height.
        static Vector4[] Profile(float[] top,float[] width,float[] lower,float[] closed){
            var knots=new Vector4[9];
            for(int i=0;i<knots.Length;i++)knots[i]=new Vector4(top[i],width[i],lower[i],closed[i]);
            return knots;
        }
        static readonly Vector4[][] lids={
            // Bai
            Profile(new float[]{0,-1,-4,-6,-7,-6,-4,0,1},new float[]{1,2,3,3,3,2.5f,2,1,1},new float[]{0,2,6,10,11,10,7,3,1},new float[]{0,1,4,6,7,6,4,1,1}),
            Profile(new float[]{1,0,-5,-7,-7,-7,-5,-3,-1},new float[]{1,1,2,2.6f,2.6f,3,3,3,1},new float[]{1,3,7,10,11,11,9,4,0},new float[]{1,2,4,6,7,6,5,2,-1}),
            // Xia Mi already has one eye closed in the original illustration.
            null,
            Profile(new float[]{0,-5,-9,-10,-11,-10,-7,-4,-2},new float[]{1,1.5f,2.1f,2.8f,3,3,3.2f,3,1},new float[]{0,6,11,13,13,13,11,6,0},new float[]{0,1,-1,-3,-4,-3,-2,-1,-2}),
            // Yayoi
            Profile(new float[]{2,2,0,-3,-4,-4,-3,0,1},new float[]{1,2,3,3,2.4f,2.5f,1.8f,1,1},new float[]{2,4,8,9,8,7,4,1,1},new float[]{2,3,5,6,6,5,3,0,1}),
            Profile(new float[]{1,-2,-4,-5,-5,-4,-3,0,1},new float[]{1,1.6f,2,2.5f,2.5f,3,3,3,2},new float[]{1,1,5,8,9,9,7,3,1},new float[]{1,1,4,5,6,6,4,1,1}),
            // Shopkeeper
            Profile(new float[]{2,1,-2,-6,-7,-6,-4,1,2},new float[]{1,2,2.8f,2,2.4f,2.4f,2.1f,1,1},new float[]{2,3,8,12,12,11,8,4,2},new float[]{2,2,5,6,7,6,4,2,2}),
            Profile(new float[]{1,-5,-7,-8,-8,-8,-6,-2,0},new float[]{1,1.7f,2,2.5f,2.5f,2.6f,3,3,1},new float[]{1,2,8,11,12,11,8,4,1},new float[]{1,2,4,6,7,6,4,2,0})
        };
        static Material menuBody;
        internal static void MenuBody(Texture2D texture,Rect rect,float alpha,Vector4 neck,Vector4 left,Vector4 right,Vector4 mouth,Vector4 motion,Vector4 face,Vector4 crop,float angle=0){
            if(!menuBody){
                menuBody=new Material(Resources.Load<Shader>("PortraitPose"));
                menuBody.SetVectorArray("_LidL",lids[0]);
                menuBody.SetVectorArray("_LidR",lids[1]);
            }
            menuBody.SetVector("_Crop",crop);
            menuBody.SetVector("_Neck",neck);
            menuBody.SetVector("_Menu",motion);
            menuBody.SetVector("_EyeL",left);
            menuBody.SetVector("_EyeR",right);
            menuBody.SetVector("_Mouth",mouth);
            menuBody.SetVector("_Expression",face);
            var image=Node<RawImage>(rect,Fade(Color.white,alpha),angle);
            image.texture=texture;
            image.uvRect=new Rect(0,0,1,1);
            image.material=menuBody;
        }
        static int currentPose=-1;
        internal static void Portrait(Texture2D texture,Rect rect,float angle,Color flash,float opacity,float fraction,int who,Vector4 pose,Vector4 face){
            if(!poseMaterial)poseMaterial=new Material(Resources.Load<Shader>("PortraitPose"));
            poseMaterial.SetVector("_Pose",pose);
            poseMaterial.SetVector("_Expression",face);
            if(currentPose!=who){
                poseMaterial.SetVector("_EyeL",leftEyes[who]);
                poseMaterial.SetVector("_EyeR",rightEyes[who]);
                poseMaterial.SetVector("_Mouth",mouths[who]);
                poseMaterial.SetVectorArray("_LidL",lids[2*who]??lids[0]);
                poseMaterial.SetVectorArray("_LidR",lids[2*who+1]);
                currentPose=who;
            }
            poseMaterial.SetColor("_Flash",flash);
            var image=Node<RawImage>(rect,Fade(Color.white,opacity),angle);
            image.texture=texture;
            image.uvRect=new Rect(0,1-fraction,1,fraction);
            image.material=poseMaterial;
        }
        public static void Opponent(Texture2D texture, Rect rect, float angle,Color flash)
        {
            if(!texture)return;
            if(flash.a<=0){
                ImageUV(rect,texture,new Rect(0,0,1,1),Color.white,angle);
                return;
            }
            if(!flashMaterial)flashMaterial=new Material(Resources.Load<Shader>("HitFlash"));
            var image=Node<RawImage>(rect,flash,angle);
            image.texture=texture;
            image.uvRect=new Rect(0,0,1,1);
            image.material=flashMaterial;
        }

        static readonly Material[] mailLayers=new Material[11];
        public static void DeliveryLayer(int index,Rect area,float rotation,Color tint,float time,float flap=0,float age=-1){
            if(!mailLayers[index])mailLayers[index]=new Material(Resources.Load<Shader>("RainDelivery"));
            var m=mailLayers[index];
            m.SetVector("_Cue",new Vector4(time,flap,age,index));
            m.SetVector("_Hue",new Vector4(tint.r,tint.g,tint.b,tint.a));
            var image=Node<RawImage>(area,Color.white,rotation);
            image.uvRect=new Rect(0,0,1,1);
            image.texture=Texture2D.whiteTexture;
            image.material=m;
        }
        public static float ArtLight=1;
        static Material strikeMaterial;
        public static void StrikeLight(float time, int style, EnemyStrike attack,Vector4 eyes)
        {
            if(!strikeMaterial)strikeMaterial=new Material(Resources.Load<Shader>("EnemyStrike"));
            strikeMaterial.SetVector("_Eyes",eyes);
            strikeMaterial.SetVector("_Strike",new Vector4(time,style,attack.ShieldBefore,attack.Damage));
            var image=Node<RawImage>(new Rect(0,0,1600,900),Color.white);
            image.texture=Texture2D.whiteTexture;
            image.uvRect=new Rect(0,0,1,1);
            image.material=strikeMaterial;
        }

        static Material burnMaterial;
        static readonly int[] mailLastUse=new int[10];
        static void TrimMail(){
            for(int i=0;i<mailLastUse.Length;i++){
                if(frame-mailLastUse[i]<=60||!inserts.TryGetValue(i+16,out var rt))continue;
                inserts.Remove(i+16);
                rt.Release();
                UnityEngine.Object.Destroy(rt);
                break;
            }
        }
        static readonly Dictionary<int,RenderTexture> inserts=new Dictionary<int,RenderTexture>();
        public static Texture CardFace(int id){
            if(id>=26&&id<=33)return Tex("RainPostArt/"+ExtraCards.ArtFileId(id));
            if(id<16||id>25)return Tex("PostalCards/"+id);
            mailLastUse[id-16]=frame;
            if(inserts.TryGetValue(id,out var face)&&face.IsCreated())return face;
            if(!face)inserts[id]=face=new RenderTexture(300,500,0){wrapMode=TextureWrapMode.Clamp};
            var atlas=Tex("PostalCards/Abnormal");
            int tile=id-16;
            // Inset the UVs to keep atlas seams out of the tilted and dissolving cards.
            var old=RenderTexture.active;
            Graphics.Blit(atlas,face,new Vector2(.194f,.49f),new Vector2((tile%5)*.2f+.003f,tile<5?.505f:.005f));
            RenderTexture.active=old;
            return face;
        }
        public static void BurningCard(int id, Vector2 center, float width, float progress)
        {
            if(!burnMaterial)burnMaterial=new Material(Resources.Load<Shader>("BurningLetter"));
            var size=new Vector2(width,width*5/3);
            var image=Node<RawImage>(new Rect(center-size/2,size),Fade(Color.white,.05f+.95f*progress));
            image.material=burnMaterial;
            image.texture=CardFace(id);
            image.uvRect=new Rect(0,0,1,1);
        }

        public static void PostalCard(int id,Vector2 center,float width,float angle,bool usable,bool highlight)
        {
            var size=new Vector2(width,width*5/3);
            var area=new Rect(center-size/2,size);
            var uv=new Rect(0,0,1,1);
            ImageUV(new Rect(area.position+new Vector2(2,6),size),Texture2D.whiteTexture,uv,Fade(Black,.65f),angle);
            var rim=highlight?Jade:id>=21&&id<=25?Hex("ef728c"):id>=16&&id<=20?Hex("be94ff"):usable?Gold:Muted;
            var frame=Node<Image>(area,rim,angle);
            frame.sprite=Shape(12,0);frame.type=Image.Type.Sliced;
            float inset=highlight?6:4;
            var face=new Rect(area.x+inset,area.y+inset,area.width-2*inset,area.height-2*inset);
            ImageUV(face,CardFace(id),uv,usable?Color.white:Hex("878799"),angle);
            float a=angle*Mathf.Deg2Rad;
            var right=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var down=new Vector2(-right.y,right.x);
            for(int i=0;i<4;i++){
                var corner=center+right*((i%2==0?-1:1)*(size.x/2-10))+down*((i<2?-1:1)*(size.y/2-10));
                Star(corner.x,corner.y,7,rim);
            }
        }
        public static void Star(float x,float y,float radius,Color tint){
            ImageUV(new Rect(x-radius/2,y-radius/2,radius,radius),Texture2D.whiteTexture,new Rect(0,0,1,1),tint,45);
            Line(x,y-radius,x,y+radius,1.6f,tint);
            Line(x-radius,y,x+radius,y,1.6f,tint);
        }
        public static bool Ornament(string name,float x,float y,float w,float h){
            var t=Tex("LocalArt/"+name);
            if(!t)return false;
            ImageUV(new Rect(x,y,w,h),t,new Rect(0,0,1,1),Color.white);
            return true;
        }
        public static bool Shortcut(float x,float y,string icon,string key,KeyCode code=KeyCode.None){
            bool hot=Hover(x,y,74,75);
            Icon(icon,x+17,y+4,41,Black);
            Icon(icon,x+15,y+1,41,hot?Gold:Paper);
            Icon(icon,x+16,y+1,41,hot?Gold:Paper);
            Box(x+13,y+48,48,24,Fade(Black,.78f),6);
            Txt(x+13,y+47,48,24,key,16,hot?Gold:Paper);
            if(!Click(x,y,74,75)&&!(Active&&code!=KeyCode.None&&Input.GetKeyDown(code)))return false;
            Active=false;
            Cue?.Invoke("click");
            return true;
        }
        public static bool Btn(float x,float y,float w,float h,string text,string icon="",int mode=0,bool enabled=true,int size=23){
            bool hot=enabled&&Hover(x,y,w,h);
            Color bg=mode==1?Gold:mode==2?Jade:mode==3?Red:Hex("253465");
            Color fg=mode!=0?Night:Paper;
            if(!enabled){ bg=Hex("252d47"); fg=Hex("9ca8c4");}
            if(hot){bg=Color.Lerp(bg,mode==0?Jade:Color.white,mode==0?.23f:.25f);}
            bool ornate=enabled&&mode==1&&w>=260&&h>=58&&
                Ornament(hot?"choice_hover_background":"choice_idle_background",x,y,w,h);
            if(ornate)fg=hot?Paper:Gold;
            else{
                Box(x,y,w,h,Fade(bg,.92f),4);
                Border(x,y,w,h,hot?Paper:Fade(Paper,.38f),4,hot?2:1);
                if(enabled&&w>145)Star(x+10,y+h/2,5,fg);
            }
            float pad=string.IsNullOrEmpty(icon)?0:size+10;
            if(pad>0){
                float tw=string.IsNullOrEmpty(text)?0:measure.GetPreferredValues(text).x * size / 24f;
                Icon(icon,x+(w-tw-pad)*.5f+(tw==0?5:0),y+(h-size)*.5f,size,fg);
            }
            Txt(x+pad,y-1,w-pad,h,text,size,fg,Center,true);
            if(enabled&&Click(x,y,w,h)){Cue?.Invoke("click");return true;}
            return false;
        }
        public static void Sheet(float x,float y,float w,float h,float opacity=.97f){
            Box(x,y,w,h,Fade(Panel,opacity),6);
            Shade(x,y,w,h,Fade(Black,.52f),true,true);
            Border(x,y,w,h,Fade(Gold,.48f),6,1);
            Star(x+2,y+2,6,Gold);
            Star(x+w-2,y+h-2,6,Gold);
        }
    }
}
