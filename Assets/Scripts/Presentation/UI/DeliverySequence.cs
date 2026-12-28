using UnityEngine;
using static RainPost.Ink;
using static RainPost.NightData;

namespace RainPost {
    public sealed partial class OverlayPanel {
        const float Land=3.18f,OpenAt=3.55f,Reveal=4.55f;
        int rewardIndex,lead;
        bool skippedFlight;
        internal bool DeliveryMusic => game.modal == Modal.Draw && game.PresentingDraw &&
            shown == game.DrawResults && !skippedFlight && DeliveryTime - revealStart < 6.7f;
        float itemStart;
        static readonly Color BlueMail=Hex("55baff"),PurpleMail=Hex("c47aff"),GoldMail=Hex("ffbd46");
        static Color Rarity(int id)=>id>=5?GoldMail:id>=2?PurpleMail:BlueMail;
        static float Ease(float value)=>Mathf.SmoothStep(0,1,value);
#if RAINPOST_TESTS
        public static float CaptureClock=-1;
        static float DeliveryTime=>CaptureClock<0?Time.unscaledTime:CaptureClock;
#else
        static float DeliveryTime=>Time.unscaledTime;
#endif
        bool Delivery(DrawAward[] awards){
            float now=DeliveryTime,t=now-revealStart;
            float age=now-itemStart;
            if(rewardIndex<0?t>=Reveal:age>=Duration(awards[rewardIndex])){
                if(++rewardIndex>=awards.Length){game.SkipDelivery();Active=false;return false;}
                age=0;itemStart=now;
                game.Sfx(awards[rewardIndex].item==0?"select":"bonus");
            }
            if(rewardIndex<0)Flight(awards,t);
            else ShowReward(awards[rewardIndex],t,age,awards.Length);

            bool hot=Hover(1350,30,202,58);
            Box(1350,30,202,58,Fade(Black,hot?.93f:.62f),29);
            Txt(1353,30,159,58,"跳过    Esc",21,hot?Gold:Paper);
            Icon("skip",1500,48,23,hot?Gold:Paper);
            if(Click(1350,30,202,58))game.SkipDelivery();
            else if(ClickAnywhere||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)){
                if(rewardIndex<0){skippedFlight=true;revealStart=now-Reveal;}
                else if(awards[rewardIndex].item>=5&&age<PortraitReady)itemStart=now-PortraitReady;
                else if(age<.39f)itemStart=now-.42f;
                else itemStart=now-3;
            }
            return true;
        }
        static float Duration(DrawAward award)=>award.item>=5?2.15f:award.item>=2?1.65f:1.1f;
        void Flight(DrawAward[] awards,float t){
            Color best=Rarity(awards[lead].item);
            DeliveryLayer(0,new Rect(0,0,1600,900),0,best,t);
            int count=awards.Length==1?3:awards.Length;
            for(int i=1;i<count;i++){
                int slot=(lead+i)%awards.Length;
                float p=Mathf.Clamp01((t-.08f*i)/2.85f);
                float side=i%2==0?1:-1;
                float x=800+side*(145+(i*137%545))+76*Mathf.Sin(p*6+i*7);
                float y=-115+890*p+41*Mathf.Sin(3*i+p*8);
                float size=(38+i*9)*(.52f+.7f*p);
                Color hue=Rarity(awards[slot].item);
                float opacity=(1-Ease((t-2.6f)/.61f))*(awards.Length==1?.48f:.89f);
                if(opacity>0)Envelope(i,x,y,size,28*Mathf.Sin(i*2+p*9),Fade(hue,opacity),t,0);
            }
            float u=Mathf.Clamp01(t/Land),settle=1-Ease((t-2.25f)/.93f);
            float cx=800+(230*Mathf.Sin(6*u-1.14f)+74*Mathf.Sin(12*u))*settle;
            float cy=-95+u*660+56*Mathf.Sin(u*6.28f)*settle;
            float tilt=settle*(24*Mathf.Sin(t*3.3f)-9);
            float flap=Ease((t-OpenAt)/.64f);
            float w=58+342*Ease(u)+90*flap;
            for(int i=0;i<35;i++){
                float f=Mathf.Repeat(t*1.12f+i*.618f,1);
                float x=cx+Mathf.Sin(i*17.42f+f*3)*(w*.49f+f*89);
                float y=cy-58-f*(310+90*flap);
                Star(x,y,(i%6==0?10:4)*(1-f),Fade(best,(1-f)*.85f));
            }
            Envelope(10,cx,cy,w,tilt,best,t,flap);
            if(t>Land){
                float splash=t-Land;
                for(int i=0;i<30;i++){
                    float x=800+(i%2==0?1:-1)*(82+splash*(110+i%7*54));
                    float y=683-splash*(170+i%8*36)+460*splash*splash;
                    if(y<=684)Star(x,y,3+i%5,Fade(best,.92f));
                }
            }
            float burst=Ease((t-3.91f)/.60f);
            if(burst>0){
                float y=453-130*burst;
                for(int i=0;i<32;i++){
                    float a=i*2.4f;
                    float dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                    float length=burst*(380+i%7*90);
                    Line(800,y,800+dx*length,y+dy*length,1+i%5,Fade(best,.6f*burst));
                }
                Star(800,y,126*burst,Paper);
                Box(0,0,1600,900,Fade(Paper,burst*burst));
            }
        }
        static void Envelope(int layer,float x,float y,float w,float tilt,Color hue,float t,float flap){
            DeliveryLayer(layer,new Rect(x-w*1.125f,y-w*.9f,w*2.25f,w*1.8f),tilt,hue,t,flap);
        }
        const float PortraitHold=.43f,PortraitReady=.68f;
        void RevealPortrait(int who,float light){
            var art=pages.Skin(who);
            // Keep the same top-anchored framing throughout the reveal.
            float width=730f,height=width*art.height/art.width;
            ImageUV(new Rect(800-width*.5f,52,width,height),art,new Rect(0,0,1,1),
                Color.Lerp(new Color(.025f,.022f,.06f),Color.white,light));
        }
        void ShowReward(DrawAward award,float t,float age,int count){
            int id=award.item;
            Color accent=Rarity(id);
            bool character=id>=5;
            float light=character?Ease(Mathf.InverseLerp(PortraitHold,PortraitReady,age)):Ease((age-.17f)/.17f);
            DeliveryLayer(0,new Rect(0,0,1600,900),0,accent,t,0,age);
            for(int i=0;i<54;i++){
                float angle=i*2.4f;
                float r=(190+Mathf.Repeat(i*175f+age*135,535))*Ease(age*5+.31f);
                Star(800+Mathf.Cos(angle)*r,405+Mathf.Sin(angle)*r,2+i%7,Fade(accent,.8f));
            }
            if(character)RevealPortrait(id-5,light);
            else{
                float size=350+102*(1-Ease(age*3.6f));
                ArtLight=light;
                ItemArt(id,800-size*.5f,393-size*.5f,size);
                ArtLight=1;
            }
            Shade(0,565,1600,335,Fade(Black,.98f),true,true);
            float offset=39*(1-light);
            string kind=id==0?"成长材料":Partners[(id-2)%3]+"   /   "+Categories[Category(id)];
            Txt(370,594+offset,860,45,kind,23,Fade(accent,light),Center,true);
            Brush(275,636+offset,1050,98,NameOf(id),71,Fade(Paper,light));
            string desc=id==0?"成长书页 × 3":award.duplicate?"重复获得，已转化为 10 书页":id>=5?"获得新时装":Traits[id-2];
            Txt(390,743+offset,820,41,desc,22,Fade(Paper,light));
            Txt(500,821,600,40,"点击继续     "+(rewardIndex+1)+" / "+count,19,Muted);
            for(int i=0;i<count;i++)Star(800+(i-(count-1)*.5f)*34,799,7,i<=rewardIndex?accent:Fade(Paper,.35f));
            if(!character)Box(0,0,1600,900,Fade(Paper,(rewardIndex==0?.95f:.31f)*(1-Ease(age/.16f))));
        }
    }
}
