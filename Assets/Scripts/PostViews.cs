using System;
using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
 public sealed class PostViews {
    readonly GameManager game;
    readonly Texture2D[] cast;
    int dialog, historyPage;
    public PostViews(GameManager game, Texture2D[] cast){
        this.game=game;
        this.cast=cast;
        game.ScreenChanged += _ => { dialog=0; historyPage=0; };
    }
        static readonly string[] Stations={"便利店","街角避雨棚","分岔路口","无人车站","雨幕剧场","雨幕剧场"};
        static string Clock(float seconds)=>$"{(int)seconds/60:00}:{(int)seconds%60:00}";
        static string Route(Run r)=>r.route=="Van"?"失控的邮车":r.route=="Sort"?"午夜分拣中心":"未选择支线";
        static string Node(Run r)=>r.step==2&&!string.IsNullOrEmpty(r.route)?Route(r):Stations[r.step];
        static string MiniScore(Run r)=>string.IsNullOrEmpty(r.grade)?"未挑战":r.grade+" 级  ·  "+r.score+" 分";

    static readonly string[] places={"便利店","街角避雨棚","午夜分拣中心","失控的邮车","无人车站","雨幕剧场"};
    static readonly string[] art={"store","rain","box","van","station","theater"};
    static readonly string[] tasks={"夏弥拦在柜台前。邮戳能帮你找到黑信。","在街角稍作停留，选择一种补给。","看面单，按 A / S / D 或点击窗口分拣。","用 A / D 或方向键变道，收件并避开路障。","验票机正在失控。留意护盾和下一次重击。","弥生在舞台上等着你。半血后留意新的清单。"};
    static readonly string[] spoils={"胜利后从三张牌中选一张，可跳过","四个随机事件之一  ·  选择后立即生效","30 秒  ·  最多获得 2 张查验券，恢复 6 点生命","30 秒  ·  最多获得 2 张查验券，恢复 6 点生命","胜利后选牌，再从三件道具中选一件","战胜弥生，签收最后一封信"};
    public void Actor(int who,float x,float y,float w,float fraction=1,float alpha=1){
        if(cast==null||who>=cast.Length)return;

        ImageUV(new Rect(x,y,w,w*1.5f*fraction),cast[who],new Rect(0,1-fraction,1,fraction),Fade(Color.white,alpha));

    }
    public void Background(){

        bool main=game.view==View.Home||game.view==View.Intro;
        Box(0,0,1600,900,Black);
        if(main){
            ImageUV(new Rect(295,0,1305,900),Tex("Art/Office"),new Rect(0,.224f,1,.493f),Color.white);
            Box(0,0,1600,900,Fade(Night,.23f));
            Box(0,0,296,900,Hex("071724"));
            Shade(293,0,830,900,Hex("071724"));
            Shade(0,0,1600,280,Fade(Black,.72f),false,true);
        }else{
            string bg=game.view==View.Event?"Bus":game.view==View.Letter?"Stage":game.view==View.Fight&&game.fight!=null?
                game.fight.Enemy==0?"Shop":game.fight.Enemy==1?"Rail":"Stage":"City";
            Photo("Art/"+bg,0,0,1600,900,Color.white);
            Box(0,0,1600,900,Fade(Night,game.view==View.Map?.48f:game.view==View.Fight?.76f:.67f));
        }
        if(game.view==View.Home||game.view==View.Intro||game.view==View.Event||game.view==View.Map||game.view==View.SideRules||game.view==View.History){
            for(int i=0;i<185;i++){
                float f=Mathf.Repeat(i*.46171f,1);
                float y=Mathf.Repeat(i*137.7f+game.now*(325+f*534),1000)-50;
                float x=Mathf.Repeat(i*217.5f-y*.143f,1640)-15;
                float len=5+f*18;
                Line(x,y,x-len*.143f,y+len,.6f+f,Fade(Hex("a7e5f5"),.04f+.14f*f));
            }
        }
        Shade(0,520,1600,380,Fade(Black,.78f),true,true);
        if(game.view==View.Home)Actor(0,735+3*Mathf.Sin(game.now*.7f),89+4*Mathf.Cos(game.now*1.4f),850);
    }
    public void Menu(){
        Shade(0,740,1600,160,Fade(Black,.8f),true,true);
        Icon("mail",113,109,30,Gold);
        Txt(158,101,550,42,"汐 见 市   /   午 夜 邮 局",20,Gold,Left,true);
        Line(430,124,646,124,1,Fade(Gold,.5f));
        Brush(95,153,735,148,"雨停前请签收",111,Paper,Left);
        Txt(115,304,700,42,"一封没有地址的信，等你送到雨幕剧场。",25,Paper,Left);
        if(Btn(115,414,352,73,"开始投递","mail",1,true,27))game.Queue(game.StartRequested);
        string cont=game.available==null?"继续游戏":"继续  ·  "+(game.available.phase=="Intro"?"午夜邮局":Node(game.available));
        if(Btn(115,505,352,67,cont,"continue",0,game.available!=null))game.Queue(()=>game.Resume(game.available));
        if(Btn(115,590,168,61,"投递记录","history",0,true,20))game.Queue(game.ShowHistory);
        if(Btn(299,590,168,61,"玩法说明","book",0,true,20))game.Open(Modal.Rules);
        if(game.loadError!="")Txt(115,663,540,76,game.broken?"存档无法读取。新开时会先保留备份。":"读取失败，点击“开始投递”重试。",19,Red,Left);
        if(Btn(1418,38,62,58,"",game.muted?"mute":"sound",0,true,25))game.ToggleMute();
        if(Btn(1499,38,62,58,"","exit",0,true,25))Application.Quit();
        if(Click(105,792,300,78))game.Open(Modal.Credits);
        Txt(115,815,540,38,"制作与素材   /   DEMO   v0.3",17,Hover(105,792,300,78)?Gold:Muted,Left);
        Txt(1105,815,404,38,"M  音效     ·     Alt + Enter  全屏",17,Paper,Right);
    }
    public void Story(){
        Actor(0,755,50+4*Mathf.Sin(1.5f*game.now),750);
        Brush(105,165,700,120,"午夜邮局",89,Paper,Left);
        Txt(113,296,690,88,"汐见市的第一班夜班。\n雨停前，把这封没有地址的信送到雨幕剧场。",26,Paper,Left);
        Sheet(99,578,1402,227);
        Txt(149,599,445,47,"白栞  /  夜班局长",22,Gold,Left,true);
        string[] lines={"清单写着两封坏消息，一封好消息。你想让谁先拆？","邮戳上的线索一定是真的。每轮三件，只选一件签收。","先去便利店找夏弥。别忘了，你也可以把有用的包裹留给自己。"};
        Txt(149,653,1110,65,lines[dialog],29,Paper,Left);
        if(Btn(1193,712,255,63,dialog==2?"打开路线图":"下一句","arrow",1)){
            if(dialog==2)game.Queue(()=>game.ExitIntro(false));else dialog++;
        }
        if(Btn(145,724,222,48,"跳过对白和教学","skip",0,true,18))game.Queue(()=>game.ExitIntro(true));
    }
    public void Heading(string main,string sub){
        Brush(80,48,1100,91,main,66,Paper,Left);
        Txt(87,142,1300,45,sub,23,Muted,Left);
    }
    public void RunBar(){
        Box(48,24,1425,56,Fade(Black,.83f),12);
        Icon("heart",73,39,26,Red);Txt(112,24,120,56,game.run.hp+" / 50",21,Paper,Left,true);
        Icon("ticket",257,39,26,Gold);Txt(294,24,168,56,"查验券  "+game.run.tickets+" / 3",20,Paper,Left);
        Txt(490,24,210,56,"道具  ·  "+Catalog.Relics[game.run.relic].title,20,Muted,Left);
        string bonus=game.run.draw>0?"首轮抽牌 +1":game.run.ap>0?"首轮行动力 +1":game.run.shield>0?"首轮护盾 +5":"";
        Txt(688,24,210,56,bonus,19,Jade,Left);
        Txt(916,24,300,56,"已投递  "+game.run.step+" / 5     ·     "+Clock(game.elapsed),20,Paper);
        if(Btn(1261,29,204,46,"牌组  "+game.run.deck.Count,"book",0,true,19))game.Open(Modal.Deck);
    }
    public void Map(){
        RunBar();
        Brush(84,102,596,96,"汐见市投递线",66,Paper,Left);
        Txt(90,196,950,37,game.run.step==2?"请选择一条支线。按下出发后无法改道。":"点击亮起的站点查看详情，确认后出发。",21,Paper,Left);
        int active=game.run.step>=3?game.run.step+1:game.run.step;
        int focus=game.run.step==2?game.preview:active;
        int[] xx={164,413,780,780,1133,1419}, yy={414,414,304,510,414,414};
        int[,] rails={{0,1},{1,2},{1,3},{2,4},{3,4},{4,5}};
        for(int i=0;i<6;i++){
            int a=rails[i,0],b=rails[i,1];
            bool opened=b<=active||game.run.step==2&&b==3;
            bool branch=(game.run.route=="Van"||game.run.step==2&&focus==3)?(a==2||b==2):(a==3||b==3);
            Line(xx[a],yy[a],xx[b],yy[b],12,Fade(Black,.80f));
            Line(xx[a],yy[a],xx[b],yy[b],5,opened&&!branch?Jade:Hex("557184"));
        }
        for(int i=0;i<6;i++){
            bool lit=i==active||(game.run.step==2&&i==3),sel=i==focus;
            bool visited=i<active&&!(i==2&&game.run.route=="Van"||i==3&&game.run.route=="Sort");
            float x=xx[i],y=yy[i],s=sel?137:106;
            bool hot=lit&&Hover(x-110,y-77,220,168);
            Color edge=sel?Gold:lit?Paper:visited?Jade:Hex("718794");
            if(sel)Box(x-84,y-84,168,168,Fade(Gold,.12f+.055f*Mathf.Sin(3*game.now)),84);
            Box(x-s/2,y-s/2,s,s,hot?Hex("235465"):Panel,s/2);
            Border(x-s/2,y-s/2,s,s,edge,s/2,sel?4:2);
            float z=s*.71f;
            Obj(art[i],x-z/2,y-z/2,z,lit||visited?1:.54f);
            if(!lit)Icon(visited?"check":"lock",x+36,y-65,23,edge);
            Box(x-103,y+61,206,45,Fade(Black,.92f),8);
            Txt(x-103,y+61,206,45,places[i],21,edge,Center,true);
            if(lit&&Click(x-110,y-77,220,168)){game.PreviewRoute(i);game.Sfx("select");}
        }
        Sheet(80,645,1440,196);
        Obj(art[focus],113,683,112);
        Txt(261,664,860,50,places[focus],30,Gold,Left,true);
        Txt(261,716,925,42,tasks[focus],23,Paper,Left);
        Txt(261,767,920,42,spoils[focus],20,Jade,Left);
        if(Btn(1194,704,263,77,"出发","arrow",1,true,27))game.Queue(game.GoOut);
    }

    static string Describe(EventOutcome result){
        var option=result.Option;
        string text=option.label;
        if(option.hp!=0)text+=$"  {result.Hp:+0;-0;0} 生命";
        if(option.tickets!=0)text+=$"  +{result.Tickets} 券";
        if(option.shield>0)text+=$"  首轮 +{option.shield} 盾";
        if(option.draw>0)text+=$"  首轮多抽 {option.draw} 张";
        if(option.ap>0)text+=$"  首轮行动力 +{option.ap}";
        return text;
    }
    public void EventPage(){
        RunBar();var entry=Catalog.Events[game.run.ev];
        Sheet(230,155,1140,605);
        Obj("rain",730,186,140);
        Brush(250,330,1100,85,entry.title,62,Paper);
        Txt(330,430,940,90,entry.description,25,Muted);
        var a=EventManager.Preview(game.run,true);
        var b=EventManager.Preview(game.run,false);
        bool l=a.Allowed, h=b.Allowed;
        if(Btn(305,564,475,82,Describe(a),"",1,l))game.Queue(()=>game.EventPick(true));
        if(Btn(820,564,475,82,Describe(b),"",2,h))game.Queue(()=>game.EventPick(false));
        if(!l&&!h&&Btn(650,663,300,55,"继续赶路"))game.Queue(()=>game.EventPick(null));
        else Txt(300,672,1000,40,"收益不超过上限    /    首轮加成保留至无人车站",18,Muted);
    }
    public void Reward(){
        bool gift=game.view==View.Relic;
        Heading(gift?"末班车的赠礼":"投递成功","选择一件带往下一站   /   "+(gift?"道具立即装备":"卡牌加入本局牌组，也可以跳过"));
        for(int i=0;i<3;i++){
            float x=160+i*440;bool sel=game.choice==i;int id=gift?i+1:game.run.offers[i];
            Sheet(x,225,390,400);
            Border(x,225,390,400,sel?Gold:Hover(x,225,390,400)?Jade:Muted,16,sel?5:1);
            if(gift)Obj(Catalog.Relics[id].art,x+115,259,160);
            else Photo("Cards/"+id,x+120,265,150,150,Gold);
            Txt(x,445,390,50,gift?Catalog.Relics[id].title:Combat.Name(id)+"   /   "+Combat.Cost(id)+" 费",26,Paper,Center,true);
            Txt(x+33,495,324,100,gift?Catalog.Relics[id].description:Combat.Desc(id),22,Muted);
            if(Click(x,225,390,400)){game.Select(i);game.Sfx("select");}
        }
        if(Btn(640,707,320,73,"确认选择","check",1,game.choice>=0))game.Queue(game.TakeChoice);
        if(!gift&&Btn(1000,707,198,73,"跳过","skip")){game.Select(-1);game.Queue(game.TakeChoice);}
    }
    public void SideRules(){
        bool van=game.run.route=="Van";
        Heading(Route(game.run),"限时 30 秒   /   开始前倒数 3 秒   /   Esc 暂停");
        Sheet(130,220,1340,410);
        Obj(van?"van":"box",196,280,265);
        Txt(515,259,895,65,van?"左右方向键或 A / D，每次移动一条车道":"看收件区。盖了退回章，改看寄件区！",30,Gold,Left,true);
        Txt(515,341,888,145,van?"普通件 +10，金件 +20，每连收 3 件再加 5 分。\n路障 -10，走空道或撞路障都会断连。\n首件在中间，按住按键不会连续移动。":"住宅区 A 按 A，商业区 B 按 S，车站 C 按 D，也可点击窗口。\n例如收件 B、寄件 C，盖有退回章时按 D。\n普通件 +10，退回件 +15，错件 -5，每连对 5 件再加 10 分。",22,Paper,Left);
        Txt(515,496,900,80,(van?"B 50   /   A 100   /   S 180":"B 80   /   A 155   /   S 220")+"     ·     低分也能继续\nB 得 1 券，A 得 1 券回 4 血，S 得 2 券回 6 血",21,Jade,Left);
        if(Btn(605,700,390,80,"准备好了","play",1))game.Queue(game.StartSide);
    }
    public void Receipt(){
        Heading("本次投递回执",Route(game.run));
        Sheet(235,211,1130,460);
        Brush(310,278,345,260,game.run.grade,200,Gold);
        Txt(680,285,605,82,game.run.score+" 分",51,Paper,Left,true);
        Txt(680,387,645,60,game.run.stats,21,Muted,Left);
        Txt(680,478,646,77,$"实际获得   查验券 +{game.run.gainedTickets}    生命 +{game.run.gainedHp}",24,Jade,Left);
        if(Btn(630,719,340,76,"返回地图","map",1))game.Queue(game.BackToMap);
    }
    public void Letter(){
        Actor(2,105,61,656);
        Sheet(711,151,773,598);
        Obj("letter",1013,201,156);
        Txt(745,373,715,72,"“你一路都在替别人找收件人。”",26,Muted);
        Brush(730,459,740,117,"收件人：我自己",72,Gold);
        if(Btn(937,613,310,78,"最后一次签收","stamp",1))game.Queue(game.SignLetter);
    }
    string Summary(Run r)=>$"{Stations[r.step]}   ·   {r.step}/5 站   ·   生命 {r.hp}   ·   {Route(r)}   {MiniScore(r)}   ·   {Clock(r.seconds)}";
    public void Result(){
        Sheet(190,136,1220,621);
        Obj(game.run.win?"letter":"rain",728,165,144);
        Brush(200,315,1200,130,game.run.win?"雨停了，信送到了":"投递中断",81,Gold);
        Txt(250,466,1100,55,Summary(game.run),23,Paper);
        Txt(260,536,1080,47,"三战回合    "+string.Join("  /  ",game.run.rounds)+"      ·      "+game.run.when,20,Muted);
        if(Btn(404,632,245,70,"重新开始","retry",1))game.Queue(game.Fresh);
        if(Btn(677,632,245,70,"投递记录","history"))game.Queue(game.ShowHistory);
        if(Btn(950,632,245,70,"主菜单","home"))game.Queue(game.Home);
    }
    public void History(){
        Heading("投递记录","最近 100 局    /    "+(historyPage+1)+" 页");
        Sheet(90,211,1420,499);
        if(game.history.Count==0)Txt(190,350,1220,150,"还没有完成的投递。",27,Muted);
        for(int i=0;i<6&&i+6*historyPage<game.history.Count;i++){
            var r=game.history[i+6*historyPage];float y=222+80*i;
            Txt(126,y,144,70,r.win?"已签收":"中断",23,r.win?Jade:Red,Left,true);
            Txt(270,y,250,70,r.when,20,Muted,Left);
            Txt(530,y,946,70,Summary(r),20,Paper,Left);
        }
        if(Btn(92,750,220,66,"返回","back"))game.Queue(game.Home);
        if(Btn(1100,750,190,66,"上一页","",0,historyPage>0))historyPage--;
        if(Btn(1310,750,190,66,"下一页","",0,6*(historyPage+1)<game.history.Count))historyPage++;
    }
    public void Overlay(){
        Box(0,0,1600,900,Fade(Black,.82f));
        Sheet(285,94,1030,710);
        string title="",body="";
        switch(game.modal){
            case Modal.Pause:
                Brush(300,135,1000,110,"暂停投递",66,Paper);
                if(Btn(570,281,460,66,"继续游戏","play",1))game.Escape();
                if(Btn(570,366,460,66,"玩法说明","book"))game.Open(Modal.Rules);
                if(Btn(570,451,460,66,"本局牌组","draw"))game.Open(Modal.Deck);
                if(Btn(570,536,460,66,game.muted?"开启声音":"关闭声音",game.muted?"mute":"sound"))game.ToggleMute();
                if(Btn(570,621,460,66,"返回主菜单","home"))game.Open(Modal.QuitRun);
                return;
            case Modal.Rules:
                title="投递指南"; body="每轮抽 5 张牌，获得 3 点行动力。点击手牌即可出牌。\n从三件包裹中选择一件，决定自己签收或转交对手，然后结束回合。\n可先出牌，也能先签收。提前击败对手立即获胜。\n\n医院邮戳排除黑信，漏雨标签排除明信片。联单两件中恰有一封黑信。\n先点查验牌或券，再点未知包裹。选目标时可右键取消。\n\n黑信造成 8 点伤害，明信片恢复 6 点生命。\n雨伞自收得 7 盾，转交给对手下轮加 7 盾。护盾每轮清空。\n星光邮票自收行动力 +1，转交使对手本轮攻击 +4。\n\nEsc 暂停    ·    M 切换声音    ·    Alt + Enter 切换全屏";break;
            case Modal.Deck:
                title="本局牌组";foreach(int i in Catalog.Cards.Keys){int n=game.run.deck.FindAll(v=>v==i).Count;if(n>0)body+=Combat.Name(i)+" ×"+n+"    /    "+Combat.Cost(i)+" 费     "+Combat.Desc(i)+"\n";}
                if(game.run.relic>0)body+="\n"+Catalog.Relics[game.run.relic].title+"    "+Catalog.Relics[game.run.relic].description;break;
            case Modal.Credits:title="午夜邮局  /  制作与素材";body="角色立绘    GQ-33550336 / GameProjectPractice\n场景摄影    Unsplash\n卡牌图案    Game-icons.net  ·  Lorc / Delapouite / Sbed\n界面与物件    Lucide  ·  Microsoft Fluent Emoji\n中文字体    马善政毛笔楷书  ·  Noto Sans SC\n交互音效    Kenney\n\n完整署名、素材链接和许可收录于游戏目录 Notices。";break;
            case Modal.Problem:title="存档读写遇到问题";body=game.error+"\n\n"+(game.retry==null?"请检查文件和磁盘后重试。":"本次操作未确认，请重试保存。");break;
            case Modal.QuitRun:title="返回主菜单？";body="关卡进行中退出，下次从本关入口重开。\n已确定的路线、事件与奖励选择会保留。";break;
            case Modal.Replace:title="开始新的投递？";body=game.broken?"旧档无法读取，将先备份再新建。":"未完成的进度会被覆盖，历史成绩仍然保留。";break;
        }
        Brush(334,130,930,90,title,54,Gold);
        Txt(357,235,890,420,body,21,Paper,Left);
        if(game.modal==Modal.QuitRun||game.modal==Modal.Replace){
            if(Btn(490,686,275,66,"取消"))game.Escape();
            if(Btn(830,686,275,66,"确认","check",1))game.Queue(game.modal==Modal.Replace?(Action)game.Fresh:game.ReturnHome);
        }else if(game.modal==Modal.Problem){
            if(Btn(632,686,335,66,game.retry==null?"返回主菜单":"重试保存","retry",1))game.Queue(game.retry??game.Home);
        }else if(Btn(632,686,335,66,"返回","back",1))game.Escape();
    }
 }
}
