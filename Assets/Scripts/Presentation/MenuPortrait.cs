using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
    // Canvas landmarks are in the illustrated 1024 x 1536 space, y pointing down.
    sealed class MenuPortrait {
        sealed class Rig {
            public readonly Texture2D body,hand;
            public readonly BaiSkeleton bones;
            public readonly Vector2 elbow,wrist,center;
            public readonly bool sorting;
            public readonly float lidProfile;
            public readonly Vector4 neck,left,right,mouth;
            public readonly float lift,counter;
            public Rig(string name,Vector2 e,Vector2 w,Vector4 n,Vector4 l,Vector4 r,Vector4 m,float a,float c,int leftEdge=240,int top=440){
                center=new Vector2(leftEdge+128,top+128);
                sorting=name=="sort";
                lidProfile=name=="xmas"?2:1;
                elbow=e;wrist=w;neck=n;left=l;right=r;mouth=m;lift=a;counter=c;
                if(name=="original")bones=new BaiSkeleton();
                else foreach(var suit in BaiSuit.All){
                    if(suit.name==name){bones=new BaiSkeleton(suit);break;}
                }
                if(bones!=null&&bones.Ready)return;
                bones=null;
                Debug.LogWarning("Missing skeletal portrait for "+name+". Using legacy layers.");
                body=Tex("PostalRig/"+name+"_body");
                hand=Tex("PostalRig/"+name+"_hand");
                if(!body||!hand)Debug.LogWarning("Missing PostalRig layers for "+name+". Using standard portrait.");
            }
        }
        readonly GameManager game;
        Rig rig;
        BaiSkeleton skeleton;
        Texture2D art;
        int outfit=int.MinValue;
        float start,hello,blinkAt;
        readonly System.Random timing=new System.Random();
        public MenuPortrait(GameManager g){game=g;}
        public void Reset(){outfit=int.MinValue;}
        static Rig Bind(int id){
            if(id<0)return new Rig("original",new Vector2(421,478),new Vector2(397,515),
                new Vector4(493,282,608,244),new Vector4(423,210,24,.29f),new Vector4(492,181,25,.39f),
                new Vector4(477,240,14,.34f),24,-12);
            if(NightData.Costumes[id]=="gala")return new Rig("gala",new Vector2(382,472),new Vector2(363,508),
                new Vector4(483,251,594,220),new Vector4(419,182,22,.26f),new Vector4(482,155,23,.42f),
                new Vector4(465,212,13,.40f),18,-7);
            switch(NightData.Costumes[id]){
                case "rain":return new Rig("rain",new Vector2(335,461),new Vector2(323,484),
                    new Vector4(477,291,559,245),new Vector4(413,229,22,.29f),new Vector4(475,199,22,.42f),
                    new Vector4(462,255,12,.40f),17,-8,180,400);
                case "xmas":return new Rig("xmas",new Vector2(355,547),new Vector2(340,572),
                    new Vector4(488,272,554,233),new Vector4(422,209,23,.38f),new Vector4(488,181,24,.34f),
                    new Vector4(472,239,9,.33f),18,-9,190,480);
                case "sort":return new Rig("sort",new Vector2(210,486),new Vector2(282,494),
                    new Vector4(446,242,527,205),new Vector4(375,176,24,.24f),new Vector4(442,144,25,.45f),
                    new Vector4(430,206,14,.41f),-6,2,176,344);
            }
            return null;
        }
        static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static float Blink(float t)=>Ease(t,0,.076f)*(1-Ease(t,.11f,.226f));
        static Vector2 Rotate(Vector2 v,float degrees){
            float a=degrees*Mathf.Deg2Rad,s=Mathf.Sin(a),c=Mathf.Cos(a);
            return new Vector2(c*v.x-s*v.y,s*v.x+c*v.y);
        }
        public void Draw(int id,PostViews views,float x,float y,float width,float alpha){
            float now=game.now;
            if(id!=outfit){
                outfit=id;rig=Bind(id);
                skeleton=rig?.bones;
                art=skeleton!=null?skeleton.Head:rig!=null&&rig.body&&rig.hand?rig.body:views.Variant(0,id);
                start=now;hello=-20;blinkAt=2.1f;
            }
            if(!art)return;
            var rect=new Rect(x,y,width,width*art.height/art.width);
            float t=now-start;
            if(game.modal==Modal.None&&Mouse.y>105&&Click(rect.x+180,rect.y+18,rect.width*.58f,610)&&now-hello>=1.72f){
                hello=now;
                // Avoid a prolonged closure when the greeting meets an idle blink.
                if(blinkAt>=t&&blinkAt<t+.61f)blinkAt=t+2.4f;
                game.Sfx("select");
            }
            float age=now-hello;
            float greet=Ease(age,.08f,.61f)*(1-Ease(age,.90f,1.64f));
            float breath=Mathf.Sin(t*1.29f+.22f*Mathf.Sin(t*.83f));
            var bindRect=rect;
            rect.y-=3.1f*breath;
            rect.x+=1.8f*Mathf.Sin(.91f*t);
            if(skeleton==null&&(rig==null||!rig.body||!rig.hand)){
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
            if(skeleton!=null){
                skeleton.Pose(t,age,breath,rig.neck);
                skeleton.Draw(bindRect,alpha,rig.neck,rig.left,rig.right,rig.mouth,new Vector4(shut,shut,greet,greet));
                return;
            }
            // Start the glance before the arm moves and settle after the wrist.
            float glance=Ease(age,.01f,.42f)*(1-Ease(age,1.02f,1.70f));
            float tilt=.011f*breath+(rig.sorting?-.036f:.048f)*glance;
            float breeze=.67f+.33f*Mathf.Cos(t*.73f);
            float tail=breeze*(.019f*Mathf.Sin(t*1.35f-.66f)+.013f*Mathf.Sin(t*.89f))+
                .022f*Ease(age,.20f,.75f)*(1-Ease(age,1.04f,1.71f));
            MenuBody(rig.body,rect,alpha,rig.neck,rig.left,rig.right,rig.mouth,
                new Vector4(rig.lidProfile,tilt,tail,rig.sorting?1:0),new Vector4(shut,shut,greet,greet));
            // Two rigid links. Keep the paper in the hand's coordinate frame.
            float forearm=rig.lift*greet-Mathf.Sign(rig.lift)*1.2f*Ease(age,0,.09f)*(1-Ease(age,.09f,.25f));
            float angle=forearm+rig.counter*Ease(age,.13f,.65f)*(1-Ease(age,.94f,1.65f));
            Vector2 joint=rig.elbow+Rotate(rig.wrist-rig.elbow,forearm);
            // Keep the cuff seated inside the sleeve during wrist follow-through.
            Vector2 seat=rig.elbow+Rotate(rig.wrist-rig.elbow,angle);
            joint=Vector2.Lerp(joint,seat,.42f);
            Vector2 center=joint+Rotate(rig.center-rig.wrist,angle);
            float scale=rect.width/1024;
            var hand=new Rect(0,0,256*scale,256*scale);
            hand.center=rect.position+center*scale;
            ImageUV(hand,rig.hand,new Rect(0,0,1,1),Fade(Color.white,alpha),angle);
            if(age<1.35f)for(int k=0;k<5;k++){
                float u=Mathf.Clamp01((age-.21f-k*.07f)/.84f);
                Star(hand.center.x+Mathf.Cos(k*2.4f)*(64+53*u),hand.center.y+35-u*107+47*Mathf.Sin(k*2.4f),
                    9*Mathf.Sin(u*Mathf.PI),Fade(Gold,(1-u)*alpha));
            }
        }
    }
}
