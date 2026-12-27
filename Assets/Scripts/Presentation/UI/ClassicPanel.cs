using System;
using System.Linq;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class ClassicPanel : BasePanel
    {
        int mode, selected, seed;
        int[] stock;
        bool Shop => game.view==View.Flower;
        public ClassicPanel(PostViews pages):base(pages){
            game.UI.ScreenChanged+=screen=>{mode=selected=0;};
        }
        public override void Draw(){
            Box(0,0,1600,900,Fade(Black,.8f));
            if(Shop)Photo("Art/City",0,0,640,900,Fade(Color.white,.46f));
            else ImageUV(new Rect(0,0,640,900),Tex("Art/NightStops"),
                new Rect(.668f,.17f,.331f,.83f),Fade(Color.white,.42f));
            Shade(290,0,352,900,Black,true);
            float width=Shop?692:622;
            ImageUV(new Rect(273-width/2,104,width,width*1.5f),Tex(Shop?"Art/RainFlorist":"Art/RainCafe"),
                new Rect(0,0,1,1),Color.white);
            Shade(0,530,621,286,Black,true,true);
            Box(0,816,621,84,Black);
            Box(0,0,1600,89,Fade(Black,.8f));
            pages.RunBar();
            Brush(42,676,465,87,Shop?"深夜花店":"雨夜咖啡馆",59,Paper,Left);
            Txt(49,769,419,81,Shop?"“有些信放得太久，会长出花来。\n你想带哪一封走？”":"“你的影子刚来过。\n她坐在这里，点了两杯热可可。”",22,Paper,Left);
            if(mode==1){Deck();return;}
            if(Shop)Florist();else Coffee();
        }
        void Florist(){
            var r=game.run;
            if(stock==null||seed!=r.seed){seed=r.seed;stock=GameManager.Stock(seed);}
            Txt(565,105,680,60,"今日花信   /   每件限购一次",28,Paper,Left,true);
            Icon("stamp",1305,118,35,Gold);
            Txt(1350,105,190,60,"邮票  ×  "+r.stamps,28,Gold,Left,true);
            for(int i=0;i<3;i++){
                int slot=i,id=stock[i];float x=563+i*330;
                Sheet(x,180,310,373);
                PostalCard(id,new Vector2(x+155,282),106,0,(r.sold&(1<<i))==0,false);
                Txt(x+5,378,300,36,Combat.Name(id)+"   ·   "+Combat.Cost(id)+" 费",22,Gold,Center,true);
                Txt(x+15,417,280,66,Combat.Desc(id),18,Paper);
                BuyButton(x,489,slot);
                Sheet(x,571,310,158);
                Txt(x,580,310,40,new[]{"花草药包","勿忘我花符","寄回旧信"}[i],23,Paper,Center,true);
                Txt(x,621,310,34,new[]{"恢复 10 点生命","此后每战前两轮各加 2 盾","本局移除一张牌"}[i],18,Muted);
                BuyButton(x,666,slot+3);
            }
            Txt(566,773,633,68,r.stamps==0?"邮票已用完，带上花信继续出发。":"离店后无法返回，剩余邮票本局无其他用途。",21,Muted,Left);
            if(Btn(1240,774,290,65,"离开花店","arrow",1))game.Queue(game.LeaveShop);
        }
        void BuyButton(float x,float y,int slot){
            bool sold=(game.run.sold&(1<<slot))!=0;
            string text=sold?"已兑换":slot==3&&game.run.hp==50?"生命已满":(slot==5?"选牌":"兑换")+"   ·   "+GameManager.Price(slot)+" 枚邮票";
            if(Btn(x+19,y,272,48,text,"",2,game.CanBuy(slot),20)){
                if(slot==5){mode=1;selected=0;}
                else game.Queue(()=>game.Buy(slot));
            }
        }
        void Coffee(){
            if(mode==2){
                Brush(600,184,895,97,"没写地址的信",55,Gold,Left);
                Txt(608,300,862,256,"“每年这个时候，总有个邮差进来，点两杯热可可。\n她把其中一杯留给窗子里的自己。”\n\n店长从旧报纸里抽出一封信。信封上没有地址，\n只有你小时候写的那句话。\n\n「等雨停了，记得回来接我。」",26,Paper,Left);
                if(Btn(600,680,230,64,"再想想","back"))mode=0;
                if(Btn(901,680,550,64,"收下旧信，恢复 5 点生命","mail",1))game.Queue(()=>game.Rest(4));
                return;
            }
            Txt(589,121,906,72,"雨停之前   /   只能选择一项服务",29,Gold,Left,true);
            string[] names={"热可可","整理邮包","翻阅报纸","和店长聊聊"};
            string[] icons={"heart","plus","book","mail"};
            string[] descriptions={"恢复 15 点生命，最多恢复到 50。","挑选一张牌强化，效果持续至本局结束。","剧场首轮额外公开一件包裹，可与放大镜叠加。","听一段旧闻，恢复 5 点生命，解锁终章对白。"};
            for(int i=0;i<4;i++){
                int service=i+1;float y=213+i*149;
                Sheet(582,y,934,126);
                Icon(icons[i],610,y+40,44,Jade);
                Txt(685,y+13,565,47,names[i],26,Paper,Left,true);
                Txt(685,y+61,565,48,descriptions[i],20,Muted,Left);
                bool full=i==0&&game.run.hp==50;
                if(Btn(1283,y+31,199,62,full?"生命已满":i==1?"选择卡牌":i==3?"听故事":"确认选择","",1,!full,22)){
                    if(i==1)mode=1;
                    else if(i==3)mode=2;
                    else game.Queue(()=>game.Rest(service));
                }
            }
        }
        void Deck(){
            Txt(576,104,956,71,Shop?"寄回旧信   /   移出一张，花费 2 枚邮票":"整理邮包   /   只强化一张，同名牌分开计算",26,Gold,Left,true);
            int i=0;
            foreach(int id in game.run.deck.Distinct().OrderBy(k=>k)){
                float x=578+i%2*488,y=186+i/2*94;i++;
                bool active=id==selected;
                Box(x,y,465,82,active?Hex("344563"):Panel,8);
                if(active||Hover(x,y,465,82))Border(x,y,465,82,Gold);
                Photo("PostalCards/"+id,x+11,y+5,43,72,Color.white);
                Txt(x+71,y+3,381,37,Combat.Name(id)+" ×"+game.run.deck.Count(v=>v==id)+"   ·   "+Combat.Cost(id)+" 费",21,Paper,Left,true);
                Txt(x+71,y+37,381,42,Shop?Combat.Desc(id):Combat.Bonus(id),17,Jade,Left);
                if(Click(x,y,465,82))selected=id;
            }
            if(Btn(583,777,240,63,"返回","back"))mode=0;
            int card=selected;
            string label=card==0?"请先选择":(Shop?"移出  ":"强化  ")+Combat.Name(card);
            if(Btn(1082,777,441,63,label,"check",1,card!=0))game.Queue(()=>{if(Shop)game.Buy(5,card);else game.Rest(2,card);});
        }
    }
}
