using UnityEngine;
using static RainPost.Ink;
using Phase=RainPost.HoistGame.Phase;

namespace RainPost
{
    public sealed class HoistPanel
    {
        readonly HoistGame model;
        readonly GameManager game;
        readonly bool practice;
        const float Lift=198, Height=94;
        static float Deck(float layers) => 681-36*Mathf.Min(layers,4);
        static readonly Color Steel=Hex("476579"), Deep=Hex("102339"), Light=Hex("ffbe62"),
            Strap=Hex("f6dfad"), Paint=Hex("df9857"), Mint=Hex("78d9c2");
        public HoistPanel(GameManager game,HoistGame model,bool practice=false){
            this.game=game;this.model=model;this.practice=practice;
        }

        static void Parcel(float x,float y,int index)
        {
            float l=x-94,t=y-Height;
            Color dye=index%3==0?Paint:index%3==1?Mint:Hex("a4c6ec");
            Box(l-3,t,194,Height+2,Deep,5);
            Box(l,t+1,188,Height-3,dye,4);
            Box(l,t+Height-15,188,12,Fade(Deep,.32f));
            Box(l,t+10,188,3,Fade(Deep,.35f));
            Box(l,t+2,188,5,Fade(Paper,.4f));
            for(int i=-1;i<=1;i+=2){
                Box(x+61*i-7,t,14,Height-2,Strap);
                Box(x+61*i-7,t+Height-15,14,13,Fade(Deep,.26f));
            }
            Box(x-42,t+21,84,48,Paper,2);
            Icon("mail",x-35,t+30,32,Deep);
            Txt(x-4,t+22,42,43,(index+1).ToString("00"),21,Deep,Center,true);
        }

        void Crane()
        {
            float x=(float)model.Hook;
            Box(360,21,880,13,Deep);
            Box(360,21,880,3,Steel);
            for(int sign=-1;sign<=1;sign+=2){
                Line(x+sign*25,39,x+sign*59,100,3,Muted);
                Box(x+sign*25-9,13,18,21,Steel,5);
            }
            Box(x-50,25,100,25,Light,4);
            for(int i=-2;i<=2;i++)Line(x+16*i-4,45,x+16*i+4,30,6,Deep);
            Box(x-76,92,152,12,Steel,3);
            Box(x-8,61,16,16,model.Mode==Phase.Ready?Mint:Light,8);
            if(model.Mode==Phase.Ready){
                float d=(float)model.Velocity*.15f;
                if(Mathf.Abs(d)>8){
                    float edge=x+Mathf.Sign(d)*108;
                    Line(edge,151,edge+d,151,4,Gold);
                    for(int s=-1;s<=1;s+=2)
                        Line(edge+d,151,edge+d-Mathf.Sign(d)*8,151+s*7,3,Gold);
                }
            }
        }

        void DrawTower()
        {
            float age=(float)model.Age;
            bool impact=model.Mode==Phase.Impact;
            float rise=impact && model.LastPoints>0?1-Mathf.SmoothStep(0,1,age/.42f):0;
            float layers=model.Landed-rise;
            float deck=Deck(layers);
            float floor=deck+Height*layers;
            if(floor<900){
                Box(676,floor+12,248,230,Deep);
                Box(653,floor,294,22,Steel,4);
                for(int i=0;i<14;i++)Line(660+i*20,floor+18,668+i*20,floor+6,6,Light);
                Icon("truck",772,floor+40,56,Muted);
            }
            for(int i=Mathf.Max(0,model.Landed-4);i<model.Landed;i++)
                Parcel((float)model.Center(i+1),floor-Height*i,i);
            float aim=(float)model.Center(model.Landed);
            float y=deck-rise*Height;
            Box(aim-94,y-3,188,5,Mint,2);
            for(int s=-1;s<=1;s+=2)Box(aim+s*94-2,y-16,4,19,Mint,2);
            if(!impact){
                float f=model.Mode==Phase.Falling?age/(float)HoistGame.Flight:0;
                Parcel((float)model.ParcelX,Mathf.Lerp(Lift,deck,f*f),model.Attempts);
                return;
            }
            if(model.LastPoints==0){
                Parcel((float)model.ParcelX,deck+age*1750,model.Attempts-1);
            }else{
                for(int i=0;i<12;i++){
                    float a=i*2.4f;
                    Star(aim+Mathf.Cos(a)*(88+age*180),y+Mathf.Sin(a)*56-120*age,6,Fade(Gold,Mathf.Clamp01(1-age*1.6f)));
                }
            }
            string msg=model.LastPoints==0?"落空":(model.LastPoints>=20?"完美":"稳放")+"  +"+model.LastPoints;
            Txt(520,310-age*86,560,86,msg,45,model.LastPoints==0?Red:Gold,Center,true);
        }

        public void Draw(bool active)
        {
            Shade(0,0,445,900,Fade(Black,.88f));
            Shade(1155,0,445,900,Fade(Black,.84f),true);
            for(int i=0;i<60;i++){
                float x=(i*397)%1600;
                float y=(float)((i*93+model.Time*(490+i%5*80))%940)-30;
                Line(x,y,x-4,y+18,1,Fade(Jade,.18f));
            }
            Crane();
            DrawTower();
            Brush(65,50,297,82,"雨夜吊运",48,Paper,Left);
            Txt(70,154,260,43,"已投放",22,Muted,Left);
            Txt(68,196,275,84,model.Attempts+" / "+HoistGame.Limit,49,Gold,Left,true);
            for(int i=0;i<HoistGame.Limit;i++)Box(72+i*18,294,13,6,i<model.Attempts?Light:Steel);
            Txt(70,344,323,60,"成功堆叠    "+model.Landed+" 层",26,Paper,Left,true);
            Txt(70,410,320,46,"完美    "+model.Perfect+"     连续    "+model.Combo,22,Mint,Left);
            Txt(1264,146,265,60,"得分    "+model.Score.ToString("000"),33,Paper,Right,true);
            Txt(1264,215,265,60,"评级    "+model.Grade,30,Gold,Right,true);
            Txt(1220,314,309,173,"稳放   +10\n完美居中   +20\n连续三件   +5",24,Muted,Right);
            if(model.Finished && practice){
                Box(0,0,1600,900,Fade(Black,.85f));
                Brush(510,267,580,106,"夜班结束",60,Gold);
                Txt(421,380,758,78,model.Stats+"     "+model.Score+" 分    "+model.Grade,27,Paper);
                if(Btn(500,505,280,69,"再来一局","retry",1))game.OpenHoist();
                if(Btn(820,505,280,69,"返回主菜单","back"))game.ClosePractice();
                return;
            }
            if(practice && Shortcut(1496,14,"close","Esc")){game.ClosePractice();return;}
            Box(70,629,265,2,Fade(Gold,.54f));
            Txt(70,650,330,94,"包裹会顺着箭头横移\n看准落点，提前松钩",22,Paper,Left);
            Txt(70,756,330,54,model.Mode==Phase.Ready?"空格  /  点击投放":"",26,Gold,Left,true);
            if(active && model.Mode==Phase.Ready &&
               (Input.GetKeyDown(KeyCode.Space)||Click(0,100,1600,800)||Click(0,0,1350,100)))model.Drop();
        }
    }
}
