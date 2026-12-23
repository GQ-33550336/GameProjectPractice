using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
 public sealed class FightView {
    readonly GameManager game;
    readonly PostViews pages;
    BattlePresenter battle => game.battle;
    static readonly string[] packageArt={"box","envelope","sunny","umbrella","star"};
    public FightView(GameManager game, PostViews pages) { this.game=game; this.pages=pages; }
    public void DrawFight(){
        var f=game.fight;
        bool teaching=f.Turn==1&&f.Enemy==0&&!game.run.skip;
        bool inspect=battle.aim!=-1;
        Shade(0,0,479,525,Fade(Night,.64f));
        if(f.Enemy==1)Photo("Cards/16",98,87,245,245,Gold);
        else pages.Actor(f.Enemy==0?1:2,-61,5,555,.52f);
        Shade(0,249,422,110,Night,true,true);
        Box(0,359,422,158,Night);
        Txt(54,353,325,49,f.EnemyName,29,Paper,Left,true);
        Txt(54,353,325,49,$"{f.EnemyHp} / {f.EnemyMax}",22,Red,Right);
        Box(54,409,325,9,Panel,4);Box(54,409,325f*f.EnemyHp/f.EnemyMax,9,Red,4);
        Icon("sword",55,437,31,Red);Txt(95,428,142,46,"攻击 "+f.Attack,24,Red,Left);
        Icon("shield",234,437,31,Jade);Txt(274,428,108,46,"盾 "+f.EnemyShield,23,Jade,Left);
        Txt(40,470,354,32,f.NextShield>0?(f.Phase?"第二阶段 · ":"")+"下轮额外护盾 +"+f.NextShield:f.PhasePending?"下一轮进入第二阶段":f.Phase?"第二阶段":"第 "+f.Turn+" 轮结束时攻击",18,Muted);
        Shade(420,0,1090,148,Fade(Black,.89f));
        Line(454,135,1438,135,1,Gold);Star(1438,135,8,Gold);
        Txt(456,32,970,47,"本轮清单     "+f.Manifest,25,Paper,Left,true);
        Icon("search",458,88,26,Gold);
        Txt(496,76,822,48,f.Clue,24,Gold,Left);
        Txt(1228,42,210,75,"第 "+f.Turn+" 轮",26,Jade,Right);
        if(Shortcut(1496,98,"book","F1",KeyCode.F1))game.Open(Modal.Rules);
        for(int i=0;i<3;i++){
            int slot=i,k=f.Known[i];float x=428+i*357;
            bool selected=f.Signed?f.SignedIndex==i:battle.parcel==i;
            bool can=!f.Signed&&(!inspect||k==0);
            bool hot=can&&Hover(x,158,332,175);
            Sheet(x,158,332,175,.93f);
            if(selected||hot||inspect&&can)Border(x,158,332,175,selected?Gold:Jade,6,3);
            Obj(packageArt[k],x+12,178,114);
            Txt(x+137,175,185,42,(i+1)+" 号  "+f.Marks[i],21,Gold,Left);
            Txt(x+137,217,185,42,Combat.ItemName(k),25,Paper,Left,true);
            Txt(x+9,278,314,42,f.Signed?(selected?(f.Self?"已自己签收":"已转交对手"):"未签收"):k==0?(inspect?"点击查验":"点击选择"):Combat.ItemDesc(k),17,Muted);
            if(can&&Click(x,158,332,175))game.Queue(()=>battle.PickParcel(slot));
        }
        if(f.Enemy==1)for(int i=0;i<2;i++)if(f.Marks[i]!=""&&f.Marks[i]==f.Marks[i+1])Line(756+i*357,241,789+i*357,241,5,Gold);
        Shade(416,331,1075,182,Fade(Black,.92f),true,true);
        string hint=f.Message;
        if(inspect)hint="选择未公开的包裹进行查验  ·  右键取消";
        else if(teaching&&!f.Signed)hint="1 号没有黑信，选 2 或 3 号转交。再打两张加急投递和一张防水包装。";
        else if(hint=="")hint="每轮选一件包裹签收。黑信交给对手，补给留给自己。";
        if(f.Signed)hint+="   ·   已签收，可继续出牌或结束回合";
        Txt(437,355,1028,55,hint,21,Paper);
        if(Btn(463,424,280,60,"查验券 × "+f.Tickets,"ticket",battle.aim==-2?2:0,f.TicketBlock()=="")){battle.Ticket();}
        if(Btn(785,424,295,60,"自己签收","stamp",2,battle.parcel>=0))game.Queue(()=>battle.Sign(true));
        if(Btn(1101,424,335,60,"转交对手","arrow",1,battle.parcel>=0))game.Queue(()=>battle.Sign(false));
        Box(0,521,1600,85,Fade(Black,.92f));
        Line(48,521,1552,521,1,Gold);
        Icon("heart",57,547,31,Red);Txt(100,531,131,61,f.Hp+" / 50",25,Paper,Left,true);
        Icon("shield",254,547,31,Jade);Txt(296,531,126,61,"护盾 "+f.Shield,23,Jade,Left);
        Icon("bolt",446,547,31,Gold);Txt(485,531,155,61,"行动力 "+f.Ap,24,Gold,Left,true);
        Txt(642,531,342,61,(f.Protected?"黑信免伤   ":"")+"抽牌 "+f.DrawCount+"    弃牌 "+f.DiscardCount,21,Muted);
        if(Btn(1009,536,183,53,"牌组  B","book")||Active&&Input.GetKeyDown(KeyCode.B)&&game.modal==Modal.None)game.Open(Modal.Deck);
        if(Btn(1220,536,322,53,f.Signed?"结束回合  ·  空格":"请先签收","check",1,f.Signed))game.Queue(battle.EndTurn);
        int n=f.Hand.Count;
        float stride=Mathf.Min(278,1540f/Mathf.Max(n,1)),w=stride-14;
        for(int i=0;i<n;i++){
            int index=i,id=f.Hand[i];float x=807+(i-n*.5f)*stride;
            bool hot=Hover(x,612,w,269),usable=f.CardBlock(i)=="";
            float y=hot||battle.aim==i?611:626;
            Color c=usable?(battle.aim==i||hot?Gold:Jade):Muted;
            Box(x,y,w,251,Night,6);
            Photo("LocalArt/main_menu",x,y,w,251,Color.white);
            Shade(x,y,w,128,Fade(usable?Hex("3758a1"):Panel,.85f),false,true);
            Border(x,y,w,251,c,6,hot||battle.aim==i?3:1);
            Line(x+16,y+152,x+w-16,y+152,1,Fade(c,.65f));
            Star(x+w/2,y+152,7,c);
            Photo("Cards/"+id,x+w/2-48,y+10,96,96,c);
            Box(x+9,y+9,39,39,c,20);Txt(x+9,y+9,39,39,""+Combat.Cost(id),24,Night,Center,true);
            Txt(x+4,y+104,w-8,47,Combat.Name(id),24,Paper,Center,true);
            string description=Combat.Desc(id);
            int split=description.IndexOf('，');
            if(split>0&&description.Length*19>w-32)
                description=description.Substring(0,split)+"\n"+description.Substring(split+1);
            Txt(x+10,y+149,w-20,92,description,w<200?16:19,c);
            if(Click(x,y,w,251))game.Queue(()=>battle.PickCard(index));
        }
    }
 }
}
