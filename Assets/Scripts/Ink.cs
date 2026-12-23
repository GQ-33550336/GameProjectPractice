using System;
using System.Collections.Generic;
using UnityEngine;

namespace RainPost {
    // Logical canvas. Only the game clock runs in Update. The draw pass never advances play.
    public static class Ink {
        public static readonly Color Night=Hex("091b2c"), Panel=Hex("102c40"), Paper=Hex("fff1d5"),
            Gold=Hex("f9c67c"), Jade=Hex("75decb"), Red=Hex("ff826a"), Muted=Hex("b3c9d0"), Black=Hex("06131e");
        static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        static readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
        static Font normal,brush;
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
        public static Texture2D Tex(string name){
            if(!textures.TryGetValue(name,out var t)) textures[name]=t=Resources.Load<Texture2D>(name);
            return t;
        }
        public static void Begin(){
            if(normal==null){
                normal=Resources.Load<Font>("Fonts/Body");
                brush=Resources.Load<Font>("Fonts/Brush");
                styles.Clear();
            }
            float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            Vector2 off=new Vector2((Screen.width-s*1600)*.5f,(Screen.height-s*900)*.5f);
            Mouse=(Event.current.mousePosition-off)/s;
            GUI.matrix=Matrix4x4.TRS(off,Quaternion.identity,new Vector3(s,s,1));
            Active=true;
        }
        public static GUIStyle Label(int size,TextAnchor a,bool bold=false,bool title=false){
            int id=size*100+(int)a+(bold?10:0)+(title?20:0);
            if(!styles.TryGetValue(id,out var st)){
                styles[id]=st=new GUIStyle(){font=title?brush:normal,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,
                    alignment=a,wordWrap=true,richText=false,clipping=TextClipping.Clip};
            }
            return st;
        }
        public static void Txt(float x,float y,float w,float h,string text,int size,Color c,TextAnchor align=TextAnchor.MiddleCenter,bool bold=false){
            if(string.IsNullOrEmpty(text)|| Event.current.type!=EventType.Repaint)return;
            var st=Label(size,align,bold);st.normal.textColor=c;
            GUI.Label(new Rect(x,y,w,h),text,st);
        }
        public static void Brush(float x,float y,float w,float h,string text,int size,Color c,TextAnchor align=TextAnchor.MiddleCenter){
            if(Event.current.type!=EventType.Repaint)return;
            var st=Label(size,align,false,true);st.normal.textColor=c;
            GUI.Label(new Rect(x,y,w,h),text,st);
        }
        public static void Box(float x,float y,float w,float h,Color c,float radius=0){
            if(w<=0||h<=0||c.a<=0||Event.current.type!=EventType.Repaint)return;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
        }
        public static void Line(float x1,float y1,float x2,float y2,float width,Color c){
            if(Event.current.type!=EventType.Repaint)return;
            float dx=x2-x1,dy=y2-y1;
            Matrix4x4 m=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dy,dx)*Mathf.Rad2Deg,new Vector2(x1,y1));
            Box(x1,y1-width/2,Mathf.Sqrt(dx*dx+dy*dy),width,c);
            GUI.matrix=m;
        }
        public static void Border(float x,float y,float w,float h,Color c,float radius=8,float thickness=1.5f){
            if(Event.current.type==EventType.Repaint)
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,thickness,radius);
        }
        public static void Photo(string path,float x,float y,float w,float h,Color tint,ScaleMode mode=ScaleMode.ScaleAndCrop,float r=0){
            if(Event.current.type!=EventType.Repaint)return;
            var t=Tex(path); if(t!=null)GUI.DrawTexture(new Rect(x,y,w,h),t,mode,true,0,tint,0,r);
        }
        public static void Icon(string name,float x,float y,float size,Color c){
            if(!string.IsNullOrEmpty(name))Photo("Icons/"+name,x,y,size,size,c,ScaleMode.ScaleToFit);
        }
        public static void Obj(string name,float x,float y,float size,float alpha=1){
            Photo("Objects/"+name,x,y,size,size,Fade(Color.white,alpha),ScaleMode.ScaleToFit);
        }
        public static bool Hover(float x,float y,float w,float h)=>Active&&Mouse.x>=x&&Mouse.y>=y&&Mouse.x<x+w&&Mouse.y<y+h;
        public static bool Click(float x,float y,float w,float h){
            if(Hover(x,y,w,h)&&Event.current.type==EventType.MouseDown&&Event.current.button==0){
                Event.current.Use();return true;
            }
            return false;
        }
        public static bool Btn(float x,float y,float w,float h,string text,string icon="",int mode=0,bool enabled=true,int size=23){
            bool hot=enabled&&Hover(x,y,w,h);
            Color bg=mode==1?Gold:mode==2?Jade:mode==3?Red:Hex("193e50");
            Color fg=mode!=0?Night:Paper;
            if(!enabled){ bg=Hex("243b47"); fg=Hex("80939b");}
            if(hot){bg=Color.Lerp(bg,mode==0?Jade:Color.white,mode==0?.23f:.25f);}
            Box(x,y+3,w,h,Fade(Black,.48f),10);
            Box(x,y,w,h,bg,10);Border(x,y,w,h,hot?Paper:Fade(Paper,mode==0?.24f:.14f),10,hot?2:1);
            float pad=string.IsNullOrEmpty(icon)?0:size+10;
            if(pad>0){
                float tw=string.IsNullOrEmpty(text)?0:Label(size,Center,true).CalcSize(new GUIContent(text)).x;
                Icon(icon,x+(w-tw-pad)*.5f+(tw==0?5:0),y+(h-size)*.5f,size,fg);
            }
            Txt(x+pad,y-1,w-pad,h,text,size,fg,Center,true);
            if(enabled&&Click(x,y,w,h)){Cue?.Invoke("click");return true;}
            return false;
        }
        public static void Sheet(float x,float y,float w,float h,float opacity=.97f){
            Box(x,y+6,w,h,Fade(Black,.35f),16);
            Box(x,y,w,h,Fade(Panel,opacity),16);
            Border(x,y,w,h,Fade(Muted,.32f),16,1.3f);
        }
        // Soft dusk gradients, drawn once as reusable GPU textures.
        static Texture2D grad;
        public static void Shade(float x,float y,float w,float h,Color c,bool reverse=false,bool vertical=false){
            if(Event.current.type!=EventType.Repaint)return;
            if(grad==null){
                grad=new Texture2D(256,1,TextureFormat.RGBA32,false);
                for(int i=0;i<256;i++)grad.SetPixel(i,0,new Color(1,1,1,Mathf.SmoothStep(1,0,i/255f)));
                grad.wrapMode=TextureWrapMode.Clamp;grad.Apply();
            }
            var m=GUI.matrix;
            if(vertical){GUIUtility.RotateAroundPivot(90,new Vector2(x,y));float t=h;h=w;w=t;y-=h;}
            var old=GUI.color;GUI.color=old*c;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),grad,new Rect(reverse?1:0,0,reverse?-1:1,1));
            GUI.color=old; GUI.matrix=m;
        }
    }
}
