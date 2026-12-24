using UnityEngine;
using static RainPost.Ink;
using static RainPost.NightData;
using System.Linq;
namespace RainPost {
    public sealed class NightPanel:BasePanel {
        int selected,member,removePage;
        bool removing,party;
        Run R=>game.run;
        Journey J=>R.trip;
        public NightPanel(PostViews pages):base(pages){
            game.UI.ScreenChanged+=s=>{
                party=removing=false;removePage=0;
                if(R?.trip==null)return;
                member=J.partner;

                selected=Enumerable.Range(0,NightRoute.Width(R,R.step)).FirstOrDefault(i=>NightRoute.Open(R,i));
            };
        }
        float X(int l,int col){
            int n=NightRoute.Width(R,l);
            if(J.mode==RunMode.Story)return n==1?550+64*Mathf.Sin(l*1.6f):350+col*400;
            return n==1?560:153+col*814f/(n-1)+17*Mathf.Sin(l*7.3f+col*4.4f+R.seed%101);
        }
        float Y(int l){
            int remaining=NightRoute.Horizon(R)-R.step;
            float spacing=remaining>=5?134:Mathf.Min(212,536f/Mathf.Max(1,remaining-1));
            return 531+((remaining-1)*.5f-(l-R.step))*spacing;
        }
        void Curtain(){
            float t=game.now;
            Shade(0,94,1080,113,Fade(Hex("253d62"),.94f),false,true);
            for(int i=0;i<107;i++){
                float x=42+Mathf.Repeat(i*317.3f,1000);
                float p=Mathf.Repeat(i*.618f+t*(.5f+.1f*(i%5)),1);
                float y=97+68*p;
                Line(x,y,x-10,y+29+i%16,1+i%2,Fade(Jade,.42f*Mathf.Sin(p*Mathf.PI)));
            }
            for(int i=0;i<3;i++){
                float prev=197;
                for(int k=1;k<=36;k++){
                    float next=197+6*Mathf.Sin(t*.8f+k*.37f+i)+3*i;
                    Line(30*k-30,prev,30*k,next,2,Fade(Jade,.26f));prev=next;
                }
            }
            Box(359,119,362,50,Fade(Night,.86f),24);
            Icon("rain",390,130,26,Jade);
            Txt(418,119,282,50,"雨幕深处   ·   尚未探明",20,Paper);
        }
        void PathLine(Vector2 a,Vector2 b,bool hot){
            var delta=b-a;
            int dots=Mathf.CeilToInt(delta.magnitude/14);
            for(int i=0;i<dots;i++){
                var p=a+delta*(i+.1f)/dots;
                var q=a+delta*(i+.72f)/dots;
                Line(p.x,p.y,q.x,q.y,hot?4:2,hot?Gold:Fade(Paper,.56f));
            }
        }
        public void DrawMap(){
            pages.RunBar();
            if(party){Party();return;}
            int bottom=R.step,top=NightRoute.Horizon(R);
            Box(0,100,1080,800,Fade(Black,.26f));
            if(top<J.Length)Curtain();
            for(int l=bottom+1;l<top;l++){
                for(int i=0;i<NightRoute.Width(R,l-1);i++)
                for(int k=0;k<NightRoute.Width(R,l);k++){
                    if(!NightRoute.Edge(R,l,i,k))continue;
                    PathLine(new Vector2(X(l-1,i),Y(l-1)),new Vector2(X(l,k),Y(l)),l==bottom+1&&i==selected);
                }
            }
            for(int l=bottom;l<top;l++){
                Txt(10,Y(l)-20,44,40,(l+1).ToString("00"),19,l==R.step?Gold:Muted);
                for(int i=0;i<NightRoute.Width(R,l);i++){
                    Stop kind=NightRoute.Kind(R,l,i);
                    bool open=l==R.step&&NightRoute.Open(R,i),chosen=open&&i==selected;
                    float x=X(l,i),y=Y(l);
                    Color c=chosen?Gold:open?Paper:l==bottom?Fade(Muted,.38f):Muted;
                    bool hot=open&&Hover(x-48,y-48,96,96);
                    if(hot)c=Jade;
                    float radius=chosen?40:hot?38:34;
                    Box(x-radius,y-radius,2*radius,2*radius,chosen?Gold:Night,radius);
                    Border(x-radius,y-radius,2*radius,2*radius,c,radius,open?3:1);
                    if(chosen){
                        float ring=46+2*Mathf.Sin(game.now*3);
                        Border(x-ring,y-ring,ring*2,ring*2,Fade(Gold,.65f),ring,1);
                        Star(x-ring,y,6,Gold);Star(x+ring,y,6,Gold);
                    }
                    Icon(Icons[(int)kind],x-21,y-21,42,chosen?Night:c);
                    if(open&&Click(x-48,y-48,96,96)){selected=i;game.Sfx("select");}
                }
            }
            Shade(1040,97,560,803,Fade(Black,.93f),true);
            Brush(1090,119,460,72,DisplayText.Mode(R),54,Paper);
            Txt(1080,198,482,39,"选择亮起的站点    /    金色虚线为去向",19,Muted);
            Txt(1090,247,460,54,$"第 {bottom+1} 层    ·    可见至第 {top} 层",23,Jade);
            var s=NightRoute.Kind(R,R.step,selected);
            Border(1261,307,118,118,Fade(Gold,.6f),59,1);
            Icon(Icons[(int)s],1285,331,70,Gold);
            Star(1261,366,7,Gold);Star(1379,366,7,Gold);
            if(Btn(1172,449,296,50,"地图图鉴   F1","book",0,true,20)||(Active&&Input.GetKeyDown(KeyCode.F1)))
                game.Open(Modal.Rules);
            if(Btn(1140,526,360,73,"出 发","arrow",1))game.Queue(()=>game.Travel(selected));
            Line(1118,628,1522,628,1,Gold);
            Photo("NightRun/P"+J.partner,1105,655,141,189,Color.white,ScaleMode.ScaleToFit);
            Txt(1250,661,295,42,"同行  /  "+Partners[J.partner],24,Gold);
            Txt(1238,709,315,40,CollectionRules.Power(game.Collection,J.partner),18,Paper);
            if(Btn(1260,771,268,54,"伙伴与行囊","star",0,true,20))party=true;
        }
        void Party(){
            pages.Actor(member==0?0:member,12,118,683);
            Sheet(670,133,840,675);
            for(int i=0;i<3;i++){
                float x=724+i*252;
                bool unlocked=(J.team&(1<<i))!=0;
                Photo("NightRun/P"+i,x,154,218,184,unlocked?Color.white:Color.black,ScaleMode.ScaleToFit);
                if(Btn(x,353,218,49,Partners[i]+(i==J.partner?" · 同行":""),"",i==member?2:0))member=i;
            }
            bool can=(J.team&(1<<member))!=0;
            Txt(715,426,750,55,CollectionRules.Power(game.Collection,member),26,Gold);
            if(Btn(868,485,436,55,can?(member==J.partner?"正在同行":"设为同行伙伴"):J.mode==RunMode.Story?(member==1?"剧情第 2 关获胜后加入":"通关剧情后永久解锁"):"第 "+(member==1?6:11)+" 层挑战胜利后解锁","",1,can&&member!=J.partner))game.Queue(()=>game.Equip(member));
            Txt(713,562,756,64,"背包   /   "+string.Join("    ",J.items.Select(i=>Names[i])),20,Paper);
            Txt(713,625,756,97,"遗物   /   "+string.Join("    ",J.charms.Select(i=>Names[i]))+"   "+Catalog.Relics[R.relic].title,20,Jade);
            if(Btn(945,734,294,52,"返回路线","back"))party=false;
        }
        void Visit(int i)=>game.Queue(()=>game.Visit(i));
        public override void Draw(){
            pages.RunBar();
            if(removing){Remove();return;}
            if(J.stop==Stop.Shop){Shop();return;}
            var names=new[]{"神秘的无人邮包","黑市邮差","夜间加急订单"};
            Obj(J.stop==Stop.Phone?"postbox":J.stop==Stop.Gift?"box":"letter",198,250,394);
            Sheet(637,162,852,600);
            Brush(657,213,812,82,J.stop==Stop.Event?names[J.variant]:Stops[(int)J.stop],55,Gold);
            string[] choices=Market.Options(R);
            for(int i=0;i<choices.Length;i++)
                if(Btn(723,331+104*i,681,74,choices[i],"",0,true,22)){
                    if(J.stop==Stop.Phone&&i==1)removing=true;
                    else Visit(i);
                }
            if(Btn(902,655,314,56,"继续赶路","arrow"))Visit(-1);
        }
        void Remove(){
            Sheet(207,127,1186,693);
            bool free=J.stop==Stop.Phone;
            Brush(270,150,1060,80,free?"整理邮件":"移除卡牌",49,Gold);
            Txt(280,230,1040,43,"点击移除一张，至少保留五张牌"+(free?"":"    /    诅咒 40，普通卡 50 星邮币"),20,Muted);
            for(int i=0;i<15;i++){
                int k=i+removePage*15;if(k>=R.deck.Count)break;
                if(Btn(267+i%3*362,300+i/3*72,338,56,Combat.Name(R.deck[k]),"",R.deck[k]>=21?3:0,R.deck.Count>5,20))Visit(k+10);
            }
            if(Btn(272,708,233,60,"上一页","",0,removePage>0))removePage--;
            if(Btn(675,708,250,60,"返回","back"))removing=false;
            if(Btn(1090,708,233,60,"下一页","",0,(removePage+1)*15<R.deck.Count))removePage++;
        }
        void Shop(){
            Shade(0,94,1570,810,Fade(Black,.65f));
            pages.portraits.Draw(3,Tex("NightRun/Keeper"),new Rect(-64,136,747,1121),0,Color.clear);
            Shade(0,634,715,266,Fade(Black,.9f),true,true);
            Box(0,720,586,180,Fade(Black,.65f));
            Brush(27,735,537,91,"雨夜杂货铺",61,Paper);
            Txt(29,826,536,45,"「 今晚想带点什么上路？ 」",21,Gold);
            Sheet(592,111,944,750,.91f);
            Txt(636,137,400,44,"今 夜 到 货    /    背包 "+J.items.Count+" · 3",23,Gold,Left);
            if(Btn(1257,136,237,49,"刷新   "+(15+J.revisionShop*5),"rotate",0,true,19))Visit(8);
            var stock=Market.Stock(R);
            string desc="悬停查看详情，点击购买    ·    遗物持续到本次冒险结束";
            for(int i=0;i<8;i++){
                float x=624+i%4*222,y=208+i/4*206;
                int code=stock[i],price=Market.Price(R,code);
                bool sold=(J.sold&(1<<i))!=0||code>8&&J.charms.Contains(code-1);
                bool hot=Hover(x,y,211,196);
                Box(x,y,211,196,hot?Hex("354469"):Fade(Night,.82f),6);
                if(hot){Border(x,y,211,196,Gold);desc=Market.Title(code)+"    /    "+Market.Detail(code);}
                if(code<0)PostalCard(-code,new Vector2(x+105,y+56),62,0,true,false);
                else StockArt.Draw(code-1,x+57,y+9);
                Txt(x,y+109,211,38,Market.Title(code),20,Paper);
                Txt(x,y+146,211,36,sold?"已售罄":(code<0?"卡牌":code>8?"遗物":"补给")+"  ·  "+price,19,sold?Muted:price>J.money?Red:Gold);
                if(!sold&&Click(x,y,211,196))Visit(i);
            }
            Txt(620,625,888,65,desc,21,Jade);
            Line(630,704,1492,704,1,Fade(Gold,.5f));
            if(Btn(628,749,247,61,"恢复 15 生命 · 35","",0,true,19))Visit(9);
            if(Btn(897,749,236,61,"移除卡牌","discard",0,true,20))removing=true;
            if(Btn(1170,745,313,69,"离开商店","arrow",1))Visit(-1);
        }
    }
}
