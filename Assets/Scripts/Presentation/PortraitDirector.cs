using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
    // Expressions are sampled from the paused gameplay clock and never advance gameplay.
    sealed class PortraitDirector {
        readonly GameManager game;
        float greeting=-20,entry,lastHurt=-20;
        int line=-1;
        public PortraitDirector(GameManager game){
            this.game=game;
            game.UI.ScreenChanged+=screen=>{
                greeting=lastHurt=-20;entry=game.now;line=-1;
            };
        }
        static float Pulse(float age,float length,float edge){
            return Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(age,length-age)/edge));
        }
        public void Draw(int who,Texture2D art,Rect rect,float angle,Color flash,float alpha=1,float fraction=1,bool rigged=true){
            float now=game.now,t=now-entry;
            if(game.view==View.Home&&game.modal==Modal.None&&Mouse.y>105&&Click(rect.x+180,rect.y+18,rect.width*.58f,610)){
                greeting=now;game.Sfx("select");
            }
            if(game.view==View.Intro&&line!=game.UI.Dialog){line=game.UI.Dialog;greeting=now;}
            if(flash.a>.1f)lastHurt=now;
            float cycle=Mathf.Repeat(t+who*.57f,9.8f);
            float blink=Mathf.Max(Pulse(cycle-2.12f,.21f,.075f),Pulse(cycle-5.63f,.22f,.08f),
                Pulse(cycle-5.96f,.17f,.065f),Pulse(cycle-8.89f,.22f,.08f));
            float hurt=Pulse(now-lastHurt+.06f,.37f,.09f);
            float age=now-greeting;
            float hello=Pulse(age,1.7f,.34f);
            float warmth=0,smile=0,wink=0;
            switch(game.view){
                case View.Home:
                    hello=Mathf.Max(hello,Pulse(cycle-.42f,2.1f,.6f));
                    wink=Pulse(age-.18f,.64f,.145f);
                    smile=hello;warmth=hello;
                    break;
                case View.Intro:
                    smile=line==1?-1:line==2?1:Pulse(age,1,.24f);
                    warmth=line==2?1:0;
                    wink=line==2?Pulse(age-.15f,.61f,.12f):0;
                    break;
                case View.Map:
                case View.Letter:
                    hello=Pulse(cycle-.6f,1.9f,.42f);
                    warmth=hello;smile=who==1?0:hello;
                    break;
                case View.Station:
                    hello=Pulse(t,1.66f,.32f);
                    smile=hello;warmth=hello;
                    break;
                case View.Fight:
                    smile=-Mathf.Max(hurt,game.battle.Strike!=null||game.fight.Phase?1:0);
                    break;
            }
            float eyes=Mathf.Max(hurt,game.view==View.Fight&&game.battle.Strike!=null?0:blink);
            eyes=Mathf.Max(eyes,.22f*warmth);
            // The other eye narrows slightly during a wink. Avoid snapping back to a full stare.
            float other=Mathf.Lerp(eyes,Mathf.Max(hurt,.12f*warmth),wink);
            var face=new Vector4(Mathf.Max(eyes,wink),other,smile,warmth);
            if(rigged){
                Portrait(art,rect,angle,flash,alpha,fraction,who,new Vector4(t,who,hello,hurt),face);
            }else{
                rect.x+=4*Mathf.Sin(1.24f*t);
                rect.y+=4*Mathf.Sin(1.87f*t)-hello*15;
                ImageUV(rect,art,new Rect(0,1-fraction,1,fraction),Fade(Color.white,alpha),angle+hello*1.6f);
            }
            if(game.view==View.Home&&age>=0&&age<1.4f){
                for(int k=0;k<7;k++){
                    float u=Mathf.Clamp01(age-k*.06f);
                    Star(rect.x+290+Mathf.Cos(k*2.4f)*(48+56*u),rect.y+502-u*145+42*Mathf.Sin(k*2.4f),
                        10*Mathf.Sin(u*Mathf.PI),Fade(Gold,1-u));
                }
            }
        }
    }
}
