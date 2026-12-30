using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
    // Canvas landmarks are in the illustrated 1024 x 1536 space, y pointing down.
    sealed class MenuPortrait {
        sealed class Rig {
            public readonly BaiSkeleton bones;
            public readonly Vector4 neck,left,right,mouth;
            public Rig(string name,Vector4 n,Vector4 l,Vector4 r,Vector4 m){
                neck=n;left=l;right=r;mouth=m;
                if(name=="original")bones=new BaiSkeleton();
                else foreach(var suit in BaiSuit.All){
                    if(suit.name==name){bones=new BaiSkeleton(suit);break;}
                }
                if(bones!=null&&bones.Ready)return;
                bones=null;
                Debug.LogWarning("Missing skeletal portrait for "+name+". Using standard portrait.");
            }
        }
        readonly GameManager game;
        Rig rig;
        BaiSkeleton skeleton;
        Texture2D art;
        int outfit=int.MinValue;
        float elapsed,hello,blinkAt,nextGesture,previousTime;
        int lastFrame=-2,location=-1;
        bool queued;
        readonly System.Random timing=new System.Random();
        public MenuPortrait(GameManager g){game=g;}
        public void Reset(){outfit=int.MinValue;rig=null;skeleton=null;art=null;}
        static Rig Bind(int id){
            if(id<0)return new Rig("original",
                new Vector4(493,282,608,244),new Vector4(423,210,24,.29f),new Vector4(492,181,25,.39f),
                new Vector4(477,240,14,.34f));
            if(NightData.Costumes[id]=="gala")return new Rig("gala",
                new Vector4(483,251,594,220),new Vector4(419,182,22,.26f),new Vector4(482,155,23,.42f),
                new Vector4(465,212,13,.40f));
            switch(NightData.Costumes[id]){
                case "rain":return new Rig("rain",
                    new Vector4(477,291,559,245),new Vector4(413,229,22,.29f),new Vector4(475,199,22,.42f),
                    new Vector4(462,255,12,.40f));
                case "xmas":return new Rig("xmas",
                    new Vector4(488,272,554,233),new Vector4(422,209,23,.38f),new Vector4(488,181,24,.34f),
                    new Vector4(472,239,9,.33f));
                case "sort":return new Rig("sort",
                    new Vector4(446,242,527,205),new Vector4(375,176,24,.24f),new Vector4(442,144,25,.45f),
                    new Vector4(430,206,14,.41f));
            }
            return null;
        }
        static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static float Blink(float t)=>Ease(t,0,.076f)*(1-Ease(t,.11f,.226f));
        public void Draw(int id,PostViews views,float x,float y,float width,float alpha,bool preview=false,bool story=false,bool listen=false){
            int context=preview?1:story?2:0;
            bool restart=context!=location||lastFrame<Time.frameCount-1;
            location=context;lastFrame=Time.frameCount;
            if(id!=outfit||!art||(skeleton!=null&&!skeleton.Ready)){
                outfit=id;rig=Bind(id);
                skeleton=rig?.bones;
                art=skeleton?.Head;
                restart=true;
            }
            if(skeleton==null)art=views.Variant(0,id);
            if(!art)return;
            var rect=new Rect(x,y,width,skeleton!=null?width*1.5f:width*art.height/art.width);
            // Story dialogues and the wardrobe suspend the gameplay clock.
            if(restart){
                elapsed=0;hello=-20;nextGesture=.26f;blinkAt=2.35f;queued=false;
            }else if(preview||story&&game.modal==Modal.None){
                elapsed+=Mathf.Min(Time.unscaledDeltaTime,.075f);
            }else elapsed+=Mathf.Clamp(game.now-previousTime,0,.075f);
            previousTime=game.now;
            float t=elapsed;
            bool interactive=preview||game.modal==Modal.None&&(game.view==View.Home||game.view==View.Map);
            if(!story&&interactive&&Click(x+width*.19f,y+15,width*.55f,width*.79f)){
                queued=true;
                game.Sfx("select");
            }
            if(!listen&&(queued||t>=nextGesture)&&t-hello>=1.85f){
                hello=t;queued=false;
                nextGesture=t+(story?8.4f:5.7f);
                if(blinkAt>=t&&blinkAt<t+.65f)blinkAt=t+2.4f;
            }
            float age=t-hello;
            float greet=Ease(age,.08f,.61f)*(1-Ease(age,.90f,1.64f));
            float breath=Mathf.Sin(t*1.29f+.22f*Mathf.Sin(t*.83f));
            if(skeleton==null){
                rect.y-=3.1f*breath;
                rect.x+=1.8f*Mathf.Sin(.91f*t);
                rect.y-=4*greet;
                ImageUV(rect,art,new Rect(0,0,1,1),Fade(Color.white,alpha));
                return;
            }
            if(t>blinkAt+.25f){
                float delay=timing.Next(10)==0?.39f:2.7f+(float)timing.NextDouble()*2.9f;
                blinkAt=Mathf.Max(blinkAt+delay,t+.11f);
                if(age<.65f)blinkAt=Mathf.Max(blinkAt,t+1.2f);
            }
            float shut=Mathf.Max(Blink(t-blinkAt),Blink(age-.25f));
            skeleton.Pose(t,age,breath,rig.neck);
            skeleton.Draw(rect,alpha,rig.neck,rig.left,rig.right,rig.mouth,new Vector4(shut,shut,greet,greet));
        }
    }
}
