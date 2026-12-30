using UnityEngine;
using static RainPost.Ink;
using static RainPost.NightData;
using System.Linq;
namespace RainPost {
    public sealed partial class NightPanel:BasePanel {
        int selected,member,removePage,removeSlot=-1;
        bool removing,party,boosting,letter;
        Run R=>game.run;
        int confirmedLane=-1;
        Journey J=>R.trip;
        public NightPanel(PostViews pages):base(pages){
            game.UI.OverlayChanged+=m=>{if(m==Modal.RouteMap)Locate();else dragging=false;};
            game.UI.ScreenChanged+=s=>{
                confirmedLane=-1;
                archive=null;apartment=null;party=removing=boosting=letter=false;removePage=0;removeSlot=-1;
                if(R?.trip==null)return;
                Locate();
                member=J.partner;

                selected=Enumerable.Range(0,NightRoute.Width(R,R.step)).FirstOrDefault(i=>NightRoute.Open(R,i));
                if(R.phase=="Map"&&J.LostRoute&&LostLetters.Risk(R,selected)>=0){
                    for(int i=0;i<NightRoute.Width(R,R.step);i++)
                        if(NightRoute.Open(R,i)&&LostLetters.Risk(R,i)<0){selected=i;break;}
                }
            };
        }
        float X(int l,int col){
            int n=NightRoute.Width(R,l);
            if(J.mode==RunMode.Story)return n==1?550+64*Mathf.Sin(l*1.6f):350+col*400;
            if(J.LostRoute){
                int key=NightRoute.Seed(R,310+l);
                float Wave(int k)=>Mathf.Sin((key%997)*.13f+k*11.37f+l*5.7f);
                if(n==1)return 554+Wave(1)*135;
                float left=224+Wave(2)*76,right=894+Wave(3)*72;
                if(n==4){left=185+Wave(2)*31;right=926+Wave(3)*34;}
                return Mathf.Lerp(left,right,col/(n-1f))+(col==0||col==n-1?0:Wave(5+col)*(n==4?19:68));
            }
            return n==1?560:153+col*814f/(n-1)+17*Mathf.Sin(l*7.3f+col*4.4f+R.seed%101);
        }
        const int Rows=5;
        const float Gap=154;
        float offset,target,startY,startOffset;
        bool dragging,slider,moved;
        int pending=-1;
        // Receipt and post-level dialogue already point to the next unplayed row.
        int Current=>R.step>0&&(R.phase=="Receipt"||R.phase=="Map"&&game.modal==Modal.RouteMap)?R.step-1:R.step;
        int Limit=>Mathf.Max(0,J.Length-Rows);
        float Y(int level)=>806-(level-offset)*Gap;
        int Taken(int level)=>level==0&&J.mode==RunMode.Challenge?0:J.path[level];
        void Locate(){
            dragging=false;pending=-1;
            offset=target=Mathf.Clamp(Current-1,0,Limit);
        }
        void Scroll(){
            float thumb=680f*Rows/J.Length,range=680-thumb;
            if(Active){
                float wheel=Input.mouseScrollDelta.y;
                if(Input.GetKeyDown(KeyCode.UpArrow))wheel=1;
                if(Input.GetKeyDown(KeyCode.DownArrow))wheel=-1;
                if(wheel!=0)target=Mathf.Clamp(target+Mathf.Sign(wheel)*Mathf.Clamp(Mathf.Abs(wheel),1,3),0,Limit);
                if(Click(0,100,1080,800)){
                    dragging=true;slider=Mouse.x>=1010;moved=false;pending=-1;
                    startY=Mouse.y;startOffset=offset;
                    if(slider){
                        float center=838-thumb/2-range*offset/Limit;
                        if(Mathf.Abs(center-startY)>thumb/2)
                            startOffset=Limit*(838-thumb/2-startY)/range;
                    }else if(R.phase=="Map"&&game.modal==Modal.None&&Mathf.Abs(Mouse.y-Y(Current))<=48){
                        for(int i=0;i<NightRoute.Width(R,Current);i++)
                            if(NightRoute.Open(R,i)&&Mathf.Abs(Mouse.x-X(Current,i))<=48)pending=i;
                    }
                }
                if(dragging){
                    float delta=Mouse.y-startY;
                    moved|=Mathf.Abs(delta)>6;
                    if(slider||moved)
                        offset=target=Mathf.Clamp(startOffset+delta*(slider?-Limit/range:1/Gap),0,Limit);
                    if(!Input.GetMouseButton(0)){
                        if(!moved&&pending>=0){confirmedLane=-1;selected=pending;game.Sfx("select");}
                        dragging=false;target=Mathf.Round(target);
                    }
                }
                if(!dragging)offset=Mathf.MoveTowards(offset,target,Time.unscaledDeltaTime*12);
            }else dragging=false;
            Box(1038,158,4,680,Fade(Muted,.32f),2);
            Box(1035,838-thumb-range*offset/Limit,10,thumb,dragging&&slider?Gold:Jade,5);
            // Keep the current floor visible on the track even when browsing another section.
            float mark=838-680f*(Current+.5f)/J.Length;
            Line(1024,mark,1056,mark,3,Gold);
            Star(1040,mark,10,Gold);
        }
        void PathLine(Vector2 a,Vector2 b,Color color,bool lit){
            var delta=b-a;
            int dots=Mathf.CeilToInt(delta.magnitude/14);
            for(int i=0;i<dots;i++){
                var p=a+delta*(i+.1f)/dots;
                if(p.y<116||p.y>884)continue;
                var q=a+delta*(i+.72f)/dots;
                Line(p.x,p.y,q.x,q.y,lit?4:2,color);
            }
        }
        public void DrawMap(bool preview=false){
            if(preview){
                Box(0,0,1600,900,Night);
                Brush(66,14,500,74,"本局地图",45,Paper,Left);
                Txt(534,19,536,64,"已暂停    /    仅供查看",21,Jade);
            }else{
                pages.RunBar();
                if(Shortcut(1315,14,"info","F1",KeyCode.F1))game.Open(Modal.Rules);
                if(party){Party();return;}
            }
            Box(0,100,1080,800,Fade(Black,.26f));
            Scroll();
            int bottom=Mathf.FloorToInt(offset),top=Mathf.Min(J.Length,bottom+Rows+1);
            int here=Current,col=preview?Taken(here):selected;
            bool challenge=J.mode==RunMode.Challenge;
            int hoverLevel=-1,hoverCol=-1;
            for(int l=Mathf.Max(1,bottom);l<top;l++){
                for(int i=0;i<NightRoute.Width(R,l-1);i++)
                for(int k=0;k<NightRoute.Width(R,l);k++){
                    if(!NightRoute.Edge(R,l,i,k))continue;
                    bool walked=l<here||preview&&l==here;
                    bool past=walked&&i==Taken(l-1)&&k==Taken(l);
                    bool next=l==here+1&&i==col||!preview&&l==here&&i==Taken(l-1)&&k==col;
                    PathLine(new Vector2(X(l-1,i),Y(l-1)),new Vector2(X(l,k),Y(l)),
                        past?Jade:next?Gold:Fade(Paper,walked?.16f:.48f),past||next);
                }
            }
            for(int l=bottom;l<top;l++){
                float y=Y(l);
                if(y<155||y>844)continue;
                if(l==here){
                    Box(6,y-31,62,62,Gold,10);
                    Txt(6,y-30,62,28,"当前",17,Night,Center,true);
                    Txt(6,y-5,62,34,(l+1).ToString("00"),23,Night,Center,true);
                }else Txt(6,y-20,62,40,(l+1).ToString("00"),19,Muted);
                for(int i=0;i<NightRoute.Width(R,l);i++){
                    Stop kind=NightRoute.Kind(R,l,i);
                    bool open=!preview&&l==here&&NightRoute.Open(R,i),chosen=l==here&&i==col;
                    bool visited=l<here&&Taken(l)==i;
                    float x=X(l,i);
                    Color c=chosen?Gold:visited?Jade:open?Paper:l<=here?Fade(Muted,.38f):Muted;
                    bool hot=(open||challenge)&&Hover(x-48,y-48,96,96);
                    if(hot&&challenge&&!dragging){hoverLevel=l;hoverCol=i;}
                    if(hot)c=Jade;
                    float radius=chosen?40:hot?38:34;
                    Box(x-radius,y-radius,2*radius,2*radius,chosen?Gold:Night,radius);
                    Border(x-radius,y-radius,2*radius,2*radius,c,radius,open||visited?3:1);
                    if(chosen){
                        float ring=46+2*Mathf.Sin(game.now*3);
                        Border(x-ring,y-ring,ring*2,ring*2,Fade(Gold,.65f),ring,1);
                        Star(x-ring,y,6,Gold);Star(x+ring,y,6,Gold);
                    }
                    Icon(NodeIcon(l,i),x-21,y-21,42,chosen?Night:c);
                    if(challenge&&(kind==Stop.Elite||kind==Stop.Warehouse)){
                        Box(x-39,y-39,24,24,Night,12);
                        Star(x-27,y-27,10,l<here&&!visited?c:Gold);
                    }
                    if(J.LostRoute&&kind>=Stop.Booth&&!visited&&l>=here)
                        Icon("mail",x-41,y-42,26,Gold);
                    if(visited)Icon("check",x+20,y-42,24,Jade);
                    if(challenge&&y<=819){
                        float labelX=Mathf.Clamp(x-85,74,859);
                        Box(labelX,y+49,170,31,Fade(Night,.9f),7);
                        Txt(labelX,y+49,170,31,NodeName(l,i),17,chosen?Gold:visited?Jade:open||hot?Paper:Muted,Center,chosen);
                    }
                }
            }
            if(hoverLevel>=0){
                float tx=Mathf.Clamp(X(hoverLevel,hoverCol)-218,75,581);
                float y=Y(hoverLevel);
                float ty=y<260?y+85:y-139;
                Sheet(tx,ty,436,88);
                Txt(tx+12,ty+5,412,34,$"第 {hoverLevel+1} 层  ·  "+NodeName(hoverLevel,hoverCol),19,Gold,Center,true);
                Txt(tx+10,ty+38,416,43,StopHint(hoverLevel,hoverCol),17,Paper);
            }
            Shade(1040,97,560,803,Fade(Black,.93f),true);
            Brush(1090,119,460,72,DisplayText.Mode(R),54,Paper);
            if(challenge&&Mathf.Abs(Y(here)-500)>365){
                if(Btn(1175,193,290,47,"返回当前层","back",0,true,19))Locate();
            }else Txt(1080,198,482,39,challenge?"悬停查看详情    /    滚轮浏览路线":"滚轮或拖动浏览    /    青色为已走路线",19,Muted);
            Txt(1090,247,460,54,$"第 {here+1} 层    /    共 {J.Length} 层",23,Jade);
            if(preview){
                var legend=MapLegend(J);
                int count=challenge?legend.Length:12;
                for(int i=0;i<count;i++){
                    int entry=challenge?legend[i]:i;
                    float x=1106+i%2*231,y=303+i/2*(challenge?35:56);
                    Icon(LegendIcon(entry),x,y,31,Gold);
                    Txt(x+43,y-2,181,35,LegendTitle(entry),19,Paper,Left);
                }
                Txt(1090,696,460,42,challenge?"金星标记精英    /    金线指示去向":"金色为当前站点及下一层去向",19,Gold);
                if(Shortcut(1496,14,"close","Esc")||Btn(1140,758,360,68,"返回关卡    Tab","back",1)||Active&&Input.GetKeyDown(KeyCode.Tab))game.Escape();
                return;
            }
            if(challenge)RouteChoice();
            else{
            var s=NightRoute.Kind(R,R.step,selected);
            Border(1261,345,118,118,Fade(Gold,.6f),59,1);
            Icon(Icons[(int)s],1285,369,70,Gold);
            Star(1261,404,7,Gold);Star(1379,404,7,Gold);
            Txt(1072,457,496,37,Stops[(int)s],23,Gold,Center,true);
            }
            int risk=J.LostRoute?LostLetters.Risk(R,selected):-1;
            if(risk>=0){
                Txt(1050,498,540,36,"将错过《"+LostLetters.Titles[risk]+"》 · 隐藏结局关闭",18,Gold,Center,true);
                if(confirmedLane==selected){
                    if(Btn(1095,540,205,56,"重选路线","back",0,true,20))confirmedLane=-1;
                    if(Btn(1315,540,230,56,"确认继续","arrow",1,true,20))game.Queue(()=>game.Travel(selected));
                }else if(Btn(1140,540,360,56,"仍走这条路","arrow",1))confirmedLane=selected;
            }else if(Btn(1140,526,360,73,"出 发","arrow",1))game.Queue(()=>game.Travel(selected));
            if(J.LostRoute){
                string text=J.Sealed?"五封信已集齐 · 终点已改变":LostLetters.Missed(R)?"本局已错过信件 · 普通终点":"金信标记可收集地点";
                Txt(1060,603,520,43,$"遗失信件  {J.LetterCount} / 5    ·    "+text,18,Gold);
            }
            else Line(1118,628,1522,628,1,Gold);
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
            if(Btn(868,585,436,66,"打开背包","package",2))game.Open(Modal.Inventory);
            Txt(713,658,756,42,$"遗物  {OverlayPanel.RelicCount(R)}     ·     补给  {J.items.Count} / 3",20,Paper);
            if(Btn(945,734,294,52,"返回路线","back"))party=false;
        }
        void Visit(int i)=>game.Queue(()=>game.Visit(i));
        public override void Draw(){
            pages.RunBar();
            if(J.stop==Stop.Apartment){DrawApartment();return;}
            if(J.stop>=Stop.Booth){DrawDetour();return;}
            if(removing||boosting){EditDeck();return;}
            if(J.stop==Stop.Phone){Cafe();return;}
            if(J.stop==Stop.Shop){Shop();return;}
            var names=new[]{"神秘的无人邮包","黑市邮差","夜间加急订单"};
            Obj(J.stop==Stop.Gift?"box":"letter",198,250,394);
            Sheet(637,162,852,600);
            Brush(657,213,812,82,J.stop==Stop.Event?names[J.variant]:Stops[(int)J.stop],55,Gold);
            string[] choices=Market.Options(R);
            for(int i=0;i<choices.Length;i++){
                string reason=Market.Blocked(R,i);
                string label=reason!=null&&reason!=choices[i]?choices[i]+"  ·  "+reason:choices[i];
                if(Btn(723,331+104*i,681,74,label,"",0,reason==null,22))Visit(i);
            }
            if(J.stop==Stop.Gift&&Btn(902,655,314,56,"放弃奖励","arrow"))Visit(-1);
        }
        void Counter(bool flower){
            Shade(0,94,1570,810,Fade(Black,.65f));
            if(flower)ImageUV(new Rect(0,94,550,806),Tex("Art/Florist"),new Rect(0,.175f,1,.825f),Color.white);
            else ImageUV(new Rect(0,94,550,806),Tex("Art/NightStops"),new Rect(.668f,.135f,.331f,.865f),Color.white);
            Shade(355,94,200,806,Black,true);
            Shade(0,560,556,340,Black,true,true);
            Brush(20,660,517,94,flower?"深夜花店":"雨夜咖啡馆",56,Paper);
            Txt(27,754,502,89,flower?"“有些信放得太久，会长出花来。\n你想带哪一封走？”":"“你的影子刚来过。\n她坐在这里，点了两杯热可可。”",22,Paper);
            Sheet(570,113,969,754,.93f);
        }
        void Cafe(){
            Counter(false);
            string letterGain=R.hp>=J.max?"收下旧信（生命已满）":"收下旧信，恢复 "+Market.HealGain(R,5)+" 点生命";
            if(letter){
                Brush(616,176,876,85,"没写地址的信",51,Gold,Left);
                Txt(626,286,847,286,"“每年这个时候，总有个邮差进来，点两杯热可可。\n她把其中一杯留给窗子里的自己。”\n\n店长从旧报纸里抽出一封信。信封上没有地址，\n只有你小时候写的那句话。\n\n「等雨停了，记得回来接我。」",26,Paper,Left);
                if(Btn(626,688,218,66,"返回","back"))letter=false;
                if(Btn(879,688,590,66,letterGain,"letter",1))Visit(4);
                return;
            }
            Brush(622,142,870,72,"歇一会儿吧",43,Gold,Left);
            Txt(1120,152,355,50,Market.LastCafe(R)?"免费选一项 · 下方可先加购":"本次到访可选一项",21,Muted,Right);
            string[] names={"热可可","整理邮包","翻阅报纸","和店长聊聊","寄回旧信","联系邮局"};
            string[] details={R.hp>=J.max?"休息可恢复生命":"恢复 "+Market.HealGain(R,Market.RestHp(R))+" 点生命","强化一张卡牌，持续至本局结束","下一场战斗首轮额外查验一件包裹",J.oldLetter?"已听过店长的故事":"听故事，"+letterGain,"免费移除一张牌，至少保留五张",R.tickets>=3?"最多持有 3 张查验券":"获得 "+Market.TicketGain(R)+" 张查验券，上限 3 张"};
            bool[] can={R.hp<J.max,R.deck.Where((id,k)=>Catalog.CanBoost(id)&&!J.upgraded.Contains(k)).Any(),!J.newspaper,!J.oldLetter,R.deck.Count>5,R.tickets<3};
            string[] disabled={"生命已满","无可强化","已读报","已收信","仅剩五张","券已满"};
            for(int i=0;i<6;i++){
                int y=238+i*84;
                Line(618,y-7,1490,y-7,1,Fade(Gold,.32f));
                Txt(625,y,174,62,names[i],24,Gold,Left,true);
                Txt(810,y,482,62,details[i],20,Paper,Left);
                if(!Btn(1305,y+4,177,54,can[i]?(i==1||i==4?"选牌":i==3?"听故事":"选择"):disabled[i],"",0,can[i],20))continue;
                if(i==1)boosting=true;
                else if(i==3)letter=true;
                else if(i==4)removing=true;
                else Visit(i==0?0:i==2?3:2);
            }
            if(Market.LastCafe(R)){
                int curse=Market.CurseSlot(R);
                bool paid=J.sold!=0,canPay=!paid&&J.money>=Market.NightPrice;
                string status=paid?"已加购 · 仍可选一项免费服务":"先加购一项 "+Market.NightPrice+" 星邮币 · 选免费服务后离店";
                Txt(618,730,845,45,status,19,paid?Jade:Gold,Left);
                if(Btn(618,780,190,51,"首轮护盾 +6","",0,canPay,18))Visit(Market.NightShield);
                if(Btn(818,780,190,51,"首轮多抽 1 张","",0,canPay,18))Visit(Market.NightDraw);
                if(Btn(1018,780,238,51,curse<0?"无诅咒牌":"移除 "+Combat.Name(R.deck[curse]),"",0,canPay&&curse>=0&&R.deck.Count>5,18))Visit(Market.NightClean);
                if(Btn(1266,780,215,51,"继续赶路","arrow",1,true,19))Visit(-1);
            }else if(Btn(1110,761,370,67,"继续赶路","arrow",1))Visit(-1);
        }
        void EditDeck(){
            const int perPage=6;
            int count=R.deck.Count,pagesCount=(count+perPage-1)/perPage;
            bool free=J.stop==Stop.Phone;
            Box(0,94,1600,806,Fade(Black,.80f));
            Brush(83,111,620,75,boosting?"整理邮包":free?"整理邮件":"移除卡牌",49,Gold,Left);
            Txt(700,129,811,42,boosting?"每次强化一张，同名牌分开计算":"选择一张牌移出本局牌组    /    至少保留 5 张    /    当前 "+count+" 张",21,Paper,Right);
            for(int i=0;i<perPage;i++){
                int k=i+removePage*perPage;
                if(k>=count)break;
                int id=R.deck[k],price=Market.RemovalCost(R,id);
                float x=80+i%3*486,y=204+i/3*269;
                bool hot=Hover(x,y,466,250);
                bool plus=J.upgraded.Contains(k);
                if((!boosting||!plus&&Catalog.CanBoost(id))&&Click(x,y,466,250)){removeSlot=k;game.Sfx("select");}
                bool sel=k==removeSlot;
                Box(x,y,466,250,sel?Hex("253660"):hot?Hex("1e2d50"):Night,12);
                Border(x,y,466,250,sel?Gold:hot?Jade:Fade(Muted,.50f),12,sel?3:1);
                PostalCard(id,new Vector2(x+85,y+124),126,0,true,sel);
                Txt(x+169,y+18,274,44,Combat.Name(id)+(plus?"＋":""),25,Paper,Left,true);
                Txt(x+170,y+63,270,33,Catalog.Curse(id)?"诅咒":id==17||id==20?"无法打出":Combat.Cost(id)+" 费",19,Catalog.Curse(id)?Red:Jade,Left);
                Line(x+170,y+105,x+440,y+105,1,Fade(Muted,.4f));
                Txt(x+170,y+110,273,83,Combat.Desc(id),20,Paper,Left);
                string detail=boosting?(plus?"已强化":!Catalog.CanBoost(id)?"此牌无法强化":Combat.Bonus(id)):free?"免费移除":"移除 · "+price+" 星邮币";
                Txt(x+170,y+196,246,36,detail,18,J.money<price?Red:Gold,Left);
                if(sel)Icon("check",x+406,y+198,27,Gold);
            }
            if(Btn(80,776,183,62,"上一页","",0,removePage>0)){removePage--;removeSlot=-1;}
            Txt(265,776,152,62,(removePage+1)+" / "+pagesCount,21,Paper);
            if(Btn(420,776,183,62,"下一页","",0,removePage+1<pagesCount)){removePage++;removeSlot=-1;}
            if(Btn(910,776,214,62,"返回","back")){removing=boosting=false;removePage=0;removeSlot=-1;}
            bool ready=removeSlot>=0&&removeSlot<count;
            bool poor=ready&&J.money<Market.RemovalCost(R,R.deck[removeSlot]);
            if(boosting){
                if(Btn(1152,776,366,62,"确认强化","star",1,ready))Visit(Market.BoostStart+removeSlot);
            }else if(Btn(1152,776,366,62,count<=5?"至少保留 5 张":poor?"星邮币不足":"确认移除","discard",1,ready&&!poor&&count>5))
                Visit(removeSlot+10);
        }
        void Shop(){
            Counter(true);
            Txt(636,137,400,44,"今 夜 花 信    /    背包 "+J.items.Count+" · 3",23,Gold,Left);
            int fee=Market.RefreshPrice(R);
            if(Btn(1257,136,237,49,"刷新   "+fee,"rotate",0,J.money>=fee,19))Visit(8);
            var stock=Market.Stock(R);
            string desc="悬停查看详情，点击购买    ·    遗物持续到本次冒险结束";
            for(int i=0;i<8;i++){
                float x=624+i%4*222,y=208+i/4*206;
                int code=stock[i],price=Market.Price(R,code);
                bool sold=(J.sold&(1<<i))!=0||code>8&&J.charms.Contains(code-1);
                bool full=code>0&&code<=8&&J.items.Count>=3;
                bool hot=Hover(x,y,211,196);
                Box(x,y,211,196,hot?Hex("354469"):Fade(Night,.82f),6);
                if(hot){Border(x,y,211,196,Gold);desc=Market.Title(code)+"    /    "+Market.Detail(code);}
                if(hot&&!sold)desc+=full?"  ·  背包已满":price>J.money?"  ·  星邮币不足":"";
                if(code<0)PostalCard(-code,new Vector2(x+105,y+56),62,0,true,false);
                else StockArt.Draw(code-1,x+57,y+9);
                Txt(x,y+109,211,38,Market.Title(code),20,Paper);
                Txt(x,y+146,211,36,sold?"已售罄":full?"背包已满":(code<0?Combat.Cost(-code)+"费":code>8?"遗物":"补给")+"  ·  "+price+(code<0?"星邮币":""),19,sold||full?Muted:price>J.money?Red:Gold);
                if(!sold&&!full&&price<=J.money&&Click(x,y,211,196))Visit(i);
            }
            Txt(620,625,888,65,desc,21,Jade);
            int herbs=Market.MedicinePrice(R,true),care=Market.MedicinePrice(R,false);
            if(Btn(628,692,359,47,J.herbsSold?"花草药包 · 已售罄":R.hp>=J.max?"花草药包 · 生命已满":"花草药包  +"+Market.HealGain(R,10)+" 生命 · "+herbs,"",0,!J.herbsSold&&herbs>0&&J.money>=herbs,18))Visit(Market.Herbs);
            if(Btn(1003,692,480,47,J.flowerCharm?"勿忘我花符 · 已拥有":"勿忘我花符  每战前两轮各 +2 盾 · "+Market.CharmPrice,"",0,!J.flowerCharm&&J.money>=Market.CharmPrice,18))Visit(Market.FlowerCharm);
            if(Btn(628,749,247,61,R.hp>=J.max?"生命已满":Market.PreferHerbs(R)?"药包即可回满":"恢复 "+Market.HealGain(R,15)+" 生命 · "+care,"",0,care>0&&!Market.PreferHerbs(R)&&J.money>=care,19))Visit(9);
            if(Btn(897,749,236,61,R.deck.Count>5?"移除卡牌":"仅剩五张","discard",0,R.deck.Count>5,20))removing=true;
            if(Btn(1170,745,313,69,"离开花店","arrow",1))Visit(-1);
        }
    }
}
