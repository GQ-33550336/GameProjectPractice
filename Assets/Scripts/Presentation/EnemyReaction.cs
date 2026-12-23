using System.Collections.Generic;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    sealed class EnemyReaction
    {
        sealed class Hit
        {
            public float time;
            public int damage, absorbed, side;
            public bool broken, sounded;
        }
        readonly List<Hit> hits = new List<Hit>();
        int direction=1;
        public Vector2 Offset { get; private set; }
        public float Tilt { get; private set; }
        public Color Flash { get; private set; }
        public float Trail { get; private set; }

        public void Reset()
        {
            hits.Clear();
            direction=1;
        }

        public void Queue(float time,int damage,int absorbed,bool broken)
        {
            hits.Add(new Hit {time=time, damage=damage, absorbed=absorbed, broken=broken, side=direction});
            direction=-direction;
        }

        public void Sample(GameManager game)
        {
            Offset=Vector2.zero;
            Tilt=Trail=0;
            Flash=Color.clear;
            for(int i=hits.Count-1;i>=0;i--)
            {
                Hit h=hits[i];
                float a=game.now-h.time;
                if(a>.61f){hits.RemoveAt(i);continue;}
                Trail+=h.damage*(1-StrikeView.Progress(a,.05f,.34f));
                if(a<0)continue;
                if(!h.sounded){
                    game.Sfx(h.damage==0?"block":"hit");
                    if(h.broken)game.Sfx("shatter");
                    h.sounded=true;
                }
                float force=h.damage==0?.43f:Mathf.Clamp(.8f+h.damage*.05f,1,1.6f);
                float kick=Mathf.Sin(a*28)*Mathf.Exp(-a*11)*force;
                Offset+=new Vector2(h.side*43*kick,-23*kick);
                Tilt+=h.side*4.8f*kick;
                float light=(1-StrikeView.Progress(a,.015f,.16f))*(h.damage>0?.65f:.42f);
                if(light>Flash.a)Flash=Fade(h.damage==0?Jade:Hex("fff3da"),light);
            }
        }

        public void Draw(float now)
        {
            foreach(var h in hits)
            {
                float age=now-h.time;
                if(age<0)continue;
                float life=1-StrikeView.Progress(age,.30f,.61f);
                float burst=1-StrikeView.Progress(age,0,.28f);
                Color color=h.damage>0?Gold:Jade;
                var origin=new Vector2(800,354);
                if(burst>0){
                    if(h.absorbed>0){
                        float r=80+56*(1-burst);
                        for(int j=0;j<6;j++){
                            float a=(j+.5f)*Mathf.PI/3,b=a+Mathf.PI/3;
                            Vector2 start=origin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                            Vector2 end=origin+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r;
                            if(h.broken){
                                Vector2 gap=(start+end-2*origin)*(.25f*(1-burst));
                                start+=gap;
                                end+=gap;
                            }
                            Line(start.x,start.y,end.x,end.y,4,Fade(Jade,burst));
                        }
                    }
                    for(int j=0;j<22;j++){
                        float angle=j*2.4f+age*h.side;
                        Vector2 dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*.72f);
                        float reach=68+Mathf.Sqrt(age)*(157+41*(j%7));
                        var a=origin+dir*reach;
                        var b=a-dir*(12+35*burst);
                        Line(a.x,a.y,b.x,b.y,2+j%3,Fade(j%3==0?Paper:color,burst));
                    }
                    if(h.damage>0){
                        Vector2 slash=new Vector2(193*h.side,-94)*(1.3f-burst*.45f);
                        Vector2 a=origin-slash,b=origin+slash;
                        Line(a.x,a.y,b.x,b.y,18*burst,Fade(Red,.55f*burst));
                        Line(a.x,a.y,b.x,b.y,6*burst,Fade(Paper,burst));
                    }
                    Star(800,354,52*burst,Fade(Paper,burst));
                }
                float x=800+h.side*275;
                float y=310-92*StrikeView.Progress(age,0,.53f);
                string text=h.damage>0?"-"+h.damage:"格挡";
                int size=Mathf.RoundToInt((h.damage>0?74:48)+13*burst);
                Brush(x-133,y+4,270,100,text,size,Fade(Black,life));
                Brush(x-135,y,270,100,text,size,Fade(color,life));
                if(h.absorbed>0){
                    string detail=(h.broken?"破盾":"护盾")+"  -"+h.absorbed;
                    Box(x-74,y+94,148,36,Fade(Night,.86f*life),6);
                    Txt(x-74,y+94,148,36,detail,21,Fade(Jade,life),Center,true);
                }
            }
        }
    }
}
