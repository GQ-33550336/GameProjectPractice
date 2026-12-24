using System.Collections.Generic;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    // Uses the paused gameplay clock. Each cast retains its original position even on redraw.
    sealed class CardFlight
    {
        struct Cast
        {
            public int id;
            public float start;
            public Vector2 source, target;
            public Color tint;
        }
        readonly List<Cast> casts = new List<Cast>();
        static readonly Vector2 CenterPoint = new Vector2(800,396);
        public void Clear() => casts.Clear();

        public void Launch(int id, Vector2 source, Vector2 target, Color tint, float now)
        {
            casts.Add(new Cast {id=id, start=now, source=source, target=target, tint=tint});
        }

        public void Draw(float now)
        {
            for(int i=casts.Count-1;i>=0;i--)
            {
                var c=casts[i];
                float t=now-c.start;
                if(t>=.84f){casts.RemoveAt(i);continue;}
                float u=Mathf.Clamp01(t/.235f);
                float ease=1-(1-u)*(1-u)*(1-u);
                Vector2 center=Vector2.Lerp(c.source,CenterPoint,ease);
                center.y-=48*Mathf.Sin(u*Mathf.PI);
                float width=172+46*ease+9*Mathf.Sin(u*Mathf.PI);
                float burn=Mathf.Clamp01((t-.285f)/.315f);
                if(burn<1)
                {
                    if(u<1) PostalCard(c.id,center,width,(c.source.x-800)*.045f*(1-u),true,true);
                    else BurningCard(c.id,center,width,burn);
                }
                if(t<.29f)continue;

                // Falling char flakes and sparks peel off the moving bottom-to-top burn front.
                for(int k=0;k<68;k++)
                {
                    float row=k/68f;
                    float age=t-.32f-row*.222f;
                    if(age<=0||age>.23f)continue;
                    float a=age/.23f;
                    float x=800+Mathf.Sin(k*38.57f)*101+Mathf.Sin(k*6.7f)*a*50;
                    float y=570-row*348+Mathf.Sin(k*13.3f)*16;
                    bool ash=k%3==0;
                    y+=ash?72*a*a:-92*a;
                    float size=(ash?8:5)*(1-a)+1;
                    var color=ash?Hex("655969"):k%2==0?Gold:Hex("ff8941");
                    ImageUV(new Rect(x,y,size,size*.74f),Texture2D.whiteTexture,new Rect(0,0,1,1),
                            Fade(color,1-a),a*250+k*47);
                }
                for(int k=0;k<14;k++)
                {
                    float v=(t-.37f-k*.012f)/.237f;
                    if(v<0||v>1)continue;
                    Vector2 origin=CenterPoint+new Vector2(Mathf.Sin(k*4.89f)*93,141-k*21);
                    Vector2 arc=new Vector2(Mathf.Cos(k*3.73f)*103,-65-68*Mathf.Sin(k*5.72f));
                    Vector2 Point(float z)=>Vector2.Lerp(origin,c.target,z*z)+arc*Mathf.Sin(z*Mathf.PI);
                    var pos=Point(v);
                    var tail=Point(Mathf.Max(0,v-.068f));
                    Line(tail.x,tail.y,pos.x,pos.y,2,Fade(c.tint,.7f));
                    Box(pos.x-10,pos.y-10,20,20,Fade(c.tint,.22f),10);
                    Box(pos.x-5,pos.y-5,10,10,Fade(c.tint,.59f),5);
                    Box(pos.x-3,pos.y-3,6,6,Paper,3);
                }
                if(t>.61f)
                {
                    float a=(t-.61f)/.23f;
                    float x=c.target.x,y=c.target.y,r=15+59*a;
                    Border(x-r,y-r,r*2,r*2,Fade(c.tint,1-a),Mathf.Round(r/6)*6,2);
                    Star(x,y,26*(1-a),Fade(Paper,1-a));
                }
            }
        }
    }
}
