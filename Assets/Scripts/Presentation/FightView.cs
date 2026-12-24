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
        if(f.Enemy==3){
            ImageUV(new Rect(0,0,422,359),Tex("Art/NightStops"),new Rect(.335f,.493f,.33f,.505f),Color.white);
            Box(430,333,1045,80,Fade(Black,.85f),8);
        }
        else if(f.Enemy==1)Photo("Cards/16",98,87,245,245,Gold);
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
        if(f.Enemy==3){
            Txt(441,333,1020,39,f.Forecast,22,Gold,Center,true);
            Txt(441,371,1020,38,(f.Echo==""?"":"本轮倒影 · "+f.Echo+"     ")+hint,18,Paper);
        }else Txt(437,355,1028,55,hint,21,Paper);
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
        DrawHand(f);
    }

    // Resolve a single slot against the resting fan, before lifting any card.
    // Draw right over left, so the rightmost hit wins even on a shared edge.
    static void Slot(int i,int count,out Vector2 center,out float angle){
        float half=(count-1)*.5f;
        float t=(i-half)/Mathf.Max(2,half);
        // Leave both sides free for the 380 px effect panel, even on extra draws.
        center=new Vector2(800+(i-half)*Mathf.Min(116,500f/Mathf.Max(1,count-1)),801+36*t*t);
        angle=13*t;
    }
    public static int HandSlot(int count,Vector2 point){
        if(point.y<606||point.y>=900)return -1;
        for(int i=count-1;i>=0;i--){
            Slot(i,count,out var center,out float angle);
            var d=point-center;
            float a=angle*Mathf.Deg2Rad;
            float x=d.x*Mathf.Cos(a)+d.y*Mathf.Sin(a);
            float y=d.y*Mathf.Cos(a)-d.x*Mathf.Sin(a);
            if(Mathf.Abs(x)<=90&&Mathf.Abs(y)<=150)return i;
        }
        return -1;
    }
    int raised=-1;
    void DrawHand(Combat f){
        int n=f.Hand.Count;
        int hot=Active?HandSlot(n,Mouse):-1;
        // The raised top extends beyond the original silhouette.
        if(Active&&(hot<0||n<=6)&&raised>=0&&raised<n){
            Slot(raised,n,out var c,out _);
            if(Hover(c.x-86,610,172,286))hot=raised;
        }
        raised=hot;
        for(int i=0;i<n;i++){
            if(i==hot)continue;
            Slot(i,n,out var center,out float angle);
            bool chosen=battle.aim==i;
            if(chosen)center.y-=32;
            Ink.PostalCard(f.Hand[i],center,180,angle,f.CardBlock(i)=="",chosen||f.EnhancedIndex==i);
            if(f.EnhancedIndex==i)Txt(center.x-70,center.y-145,42,41,"＋",32,Gold,Center,true);
        }
        if(hot<0)return;
        Slot(hot,n,out var pos,out _);
        int id=f.Hand[hot];
        string reason=f.CardBlock(hot);
        Ink.PostalCard(id,new Vector2(pos.x,753),172,0,true,true);
        float x=pos.x>800?46:1174;
        Sheet(x,657,380,194);
        Border(x,657,380,194,Gold,12,2);
        Txt(x+21,666,223,48,Combat.Name(id)+(hot==f.EnhancedIndex?"＋":""),27,Gold,Left,true);
        Txt(x+238,666,120,48,Combat.Cost(id)+" 行动力",20,Jade,Right);
        Line(x+20,717,x+360,717,1,Gold);
        bool enhanced=hot==f.EnhancedIndex;
        Txt(x+21,721,338,81,Combat.Desc(id)+(enhanced?"\n＋"+Combat.Bonus(id):""),enhanced?17:21,Paper,Left);
        string prompt=battle.aim==hot?"已选中 · 点击包裹查验":Combat.Targeted(id)?"点击后选择包裹":"点击出牌";
        Txt(x+21,801,338,40,reason==""?prompt:reason,18,reason==""?Jade:Red,Left);
        if(Click(0,606,1600,294))game.Queue(()=>battle.PickCard(hot));
    }
 }
}
