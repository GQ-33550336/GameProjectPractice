using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    // Visuals are sampled from gameplay time. No animation callback applies damage.
    static class StrikeView
    {
        static readonly string[] Titles = { "骤雨回旋", "越站警报", "无主黑信", "终局邮戳" };
        static readonly string[] NightTitles={"废铁冲撞","血羽疾掠","迷途投递","禁页侵蚀","黑骑突袭","伞下追缉","镜雨回声"};
        static string StrikeTitle(Combat f,int style){
            if(f.Enemy==StoryRoute.ClassicMirror)return "倒影回响";
            if(f.Enemy<3)return Titles[style];
            if(f.Enemy==8&&f.Phase)return "终夜暴雨";
            int index=f.Enemy-3;
            return index<NightTitles.Length?NightTitles[index]:f.EnemyName;
        }
        static readonly Vector2 Target = new Vector2(800,672);
        public static float Progress(float t,float start,float end) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        public static Vector2 Motion(int enemy,float t)
        {
            float age=t-EnemyStrike.Impact;
            float push=Progress(t,.31f,.60f)-Progress(t,.74f,1.13f);
            float pull=Progress(t,0,.27f)-Progress(t,.27f,.47f);
            float jolt=age<0?0:Mathf.Exp(-age*15);
            float x=enemy==0?32*pull-43*push:0;
            float y=enemy==2?-22*pull:13*pull;
            return new Vector2(x+jolt*11*Mathf.Sin(age*137),y+jolt*7*Mathf.Cos(age*109));
        }

        public static void Draw(Combat f,EnemyStrike strike,float t,Vector4 eyes)
        {
            int style=f.Enemy==2&&f.Phase?3:f.Enemy;
            if(f.Enemy>=3)style=f.Enemy==8&&f.Phase?3:f.Enemy==3||f.Enemy==7||f.Enemy==8?0:2;
            float age=t-EnemyStrike.Impact;
            float fade=Progress(t,0,.14f)*(1-Progress(t,.94f,EnemyStrike.Duration));
            Color tint=style==0?Jade:style==2?Hex("cc9aff"):Red;
            float launch=Progress(t,.39f,EnemyStrike.Impact);

            if(age<0)
            {
                if(style==0) Droplets(launch,t,fade);
                if(style>=2) Letters(launch,t,style==3?10:6,tint,fade);
                if(style==1)
                {
                    float glare=12+Mathf.Sin(t*32)*5+launch*13;
                    Star(eyes.x,eyes.y,glare,Fade(Red,fade));
                    Star(eyes.z,eyes.w,glare,Fade(Red,fade));
                }
            }
            StrikeLight(t,style,strike,eyes);
            if(age>=0) Impact(strike,age,fade);
            else
            {
                float y=795+13*(1-fade);
                Brush(550,y,500,90,StrikeTitle(f,style),54,Fade(Paper,fade));
                Line(570,y+46,669,y+46,1,Fade(tint,fade));
                Line(931,y+46,1030,y+46,1,Fade(tint,fade));
                Star(669,y+46,7,Fade(tint,fade));
                Star(931,y+46,7,Fade(tint,fade));
            }
        }

        static void Droplets(float u,float t,float fade)
        {
            Vector2 center=Vector2.Lerp(new Vector2(1082,340),Target,u);
            float angle=Mathf.Lerp(.9f,-.32f,u);
            Vector2 right=new Vector2(Mathf.Cos(angle),-Mathf.Sin(angle));
            Vector2 down=new Vector2(-right.y,right.x);
            for(int i=0;i<46;i++)
            {
                float v=Mathf.Sin(i*2.46f);
                float w=90+455*u;
                float h=Mathf.Repeat(i*.618f+t*2,1);
                Vector2 p=center+right*(v*w)-down*(v*v*w*.42f+h*(80+u*140));
                Vector2 tail=p-down*(8+24*h);
                Line(p.x,p.y,tail.x,tail.y,1+i%3,Fade(Jade,fade*(1-h)));
                if(i%4==0)Star(p.x,p.y,6,Fade(Paper,fade*(1-h)));
            }
        }

        static void Letters(float u,float t,int count,Color tint,float fade)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*2*Mathf.PI/count+t*1.3f+u*.64f;
                Vector2 dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Vector2 center=Vector2.Lerp(new Vector2(800,548),Target,u);
                Vector2 p=center+Vector2.Scale(dir,new Vector2(1,.72f))*(298*(1-u)+24);
                Vector2 tail=p+dir*(36+u*150);
                Line(p.x,p.y,tail.x,tail.y,2,Fade(tint,.72f*fade));
                float size=(.65f+.35f*fade)*(1-u*.65f);
                float angle=a*Mathf.Rad2Deg+90;
                void Letter(float w,float h,Color color)
                {
                    var s=new Vector2(w,h)*size;
                    ImageUV(new Rect(p-s/2,s),Texture2D.whiteTexture,new Rect(0,0,1,1),Fade(color,fade),angle);
                }
                Letter(81,51,tint);
                Letter(77,47,Black);
                for(int side=-1;side<=1;side+=2)
                {
                    Vector2 corner=p+(dir*23+new Vector2(-dir.y,dir.x)*side*38)*size;
                    Line(corner.x,corner.y,p.x,p.y,2,Fade(tint,fade));
                }
                Star(p.x,p.y,9*size,Fade(Gold,fade));
            }
        }

        static void Impact(EnemyStrike strike,float age,float fade)
        {
            bool blocked=strike.Damage==0;
            Color tint=blocked?Jade:Red;
            float pulse=1-Progress(age,0,.27f);
            Shade(0,490,1600,410,Fade(tint,pulse*.35f),true,true);
            Shade(0,0,280,900,Fade(tint,pulse*.24f));
            Shade(1320,0,280,900,Fade(tint,pulse*.24f),true);
            if(strike.Broken)
            {
                for(int i=0;i<24;i++)
                {
                    float a=i*2.4f;
                    Vector2 dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var p=Target+dir*(128+age*(235+i%6*84))+Vector2.up*(age*age*610);
                    ImageUV(new Rect(p.x,p.y,6+i%4,17+i%5*3),Texture2D.whiteTexture,
                        new Rect(0,0,1,1),Fade(Jade,fade*.85f),i*37+age*505);
                }
            }
            float y=608-81*Progress(age,0,.46f);
            string main=blocked?"完全格挡":"-"+strike.Damage;
            int size=blocked?51:76;
            Brush(564,y+3,476,96,main,size,Fade(Black,fade));
            Brush(562,y,476,96,main,size,Fade(blocked?Jade:Paper,fade));
            string detail=strike.Absorbed>0?(strike.Broken?"护盾耗尽":"护盾格挡")+"  ·  抵挡 "+strike.Absorbed:"受到攻击";
            Txt(582,y+96,436,38,detail,23,Fade(strike.Absorbed>0?Jade:tint,fade),Center,true);
        }
    }
}
