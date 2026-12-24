using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
 public sealed partial class FightView {
    // Layout and drawer adapted from companions-random-map f58767f.
    readonly EnemyReaction reaction=new EnemyReaction();
    readonly CardFlight flights=new CardFlight();
    bool expanded,wasSigned;
    int lastAim=-1,lastRound;
    float slide,lastFrame;
    void ResetDisplay(View screen){
        raised=lastAim=-1;
        expanded=wasSigned=false;
        slide=0;
        lastRound=0;
        lastFrame=game.now;
        reaction.Reset();
        flights.Clear();
    }
    void LaunchCard(int id,int index,int count,bool offensive){
        Slot(index,count,out var origin,out _);
        origin.y=753;
        flights.Launch(id,origin,offensive?new Vector2(800,354):new Vector2(89,209),offensive?Gold:Jade,game.now);
    }
    public void DrawFight(){
        var f=game.fight;
        if(lastRound!=f.Turn||f.Signed&&!wasSigned)expanded=false;
        if(battle.aim!=-1&&battle.aim!=lastAim)expanded=true;
        lastRound=f.Turn;
        wasSigned=f.Signed;
        lastAim=battle.aim;
        float dt=Mathf.Max(0,game.now-lastFrame);
        lastFrame=game.now;
        slide=Mathf.MoveTowards(slide,expanded?1:0,dt*6);
        reaction.Sample(game);
        DrawOpponent(f);
        DrawStatus(f);
        DrawMail(f);
        DrawHand(f);
        flights.Draw(game.now);
        reaction.Draw(game.now);
    }

    void DrawOpponent(Combat f){
        var center=new Vector2(800,365+5*Mathf.Sin(game.now*2.5f))+reaction.Offset;
        bool machine=f.Enemy==1;
        float width=machine?436:f.Enemy==3?532:720;
        var size=new Vector2(width,machine?436:472);
        OpponentArt(pages.OpponentArt(f.Enemy),center,size,reaction.Tilt,reaction.Flash);
        Shade(0,393,1600,507,Fade(Black,.91f),true,true);
        Shade(0,465,1600,194,Fade(Black,.64f),true,true);
        Box(0,659,1600,241,Fade(Black,.64f));
        Shade(0,0,1600,164,Fade(Black,.93f),false,true);
        Brush(530,7,540,66,f.EnemyName,47,Paper);
        Txt(942,21,135,45,$"{f.EnemyHp} / {f.EnemyMax}",21,Paper,Right,true);
        Box(530,77,540,9,Night,4);
        if(reaction.Trail>0)
            Box(530,77,540f*Mathf.Min(1,(f.EnemyHp+reaction.Trail)/f.EnemyMax),9,Gold,4);
        Box(530,77,540f*f.EnemyHp/f.EnemyMax,9,Red,4);
        Star(524,81,8,Gold);
        Star(1076,81,8,Gold);
        Icon("sword",554,101,25,Red);
        Txt(587,91,106,43,"攻击 "+f.Attack,20,Red,Left,true);
        Icon("shield",700,101,24,Jade);
        Txt(733,91,110,43,"盾 "+f.EnemyShield,20,Jade,Left,true);
        string intent=f.NextShield>0?(f.Phase?"第二阶段 · ":"")+"下轮额外护盾 +"+f.NextShield:
            f.PhasePending?"下一轮进入第二阶段":f.Phase?"第二阶段":"第 "+f.Turn+" 轮结束时攻击";
        Txt(821,91,249,43,intent,18,Paper,Right);


        string hint=f.Message;
        if(battle.aim!=-1)hint="选择未公开的包裹进行查验  ·  右键取消";
        else if(f.Enemy==0&&f.Turn==1&&!game.run.skip&&!f.Signed)
            hint=(expanded?"":"按 P 展开包裹，")+"选 2 或 3 号转交，再打两张加急投递和一张防水包装。";
        else if(hint=="")hint=expanded?"选一件包裹，自己签收或转交对手。":"展开右侧包裹，选一件自己签收或转交。";
        if(f.Signed)hint+="   ·   已签收，可继续出牌或结束回合";
        Txt(420,566,760,72,hint,20,Paper);
    }
    void DrawStatus(Combat f)
    {
        Shade(0,0,514,900,Fade(Black,.87f));
        Icon("moon",54,45,31,Gold);
        Txt(99,33,300,54,"第 "+f.Turn+" 轮",29,Gold,Left,true);
        Line(55,105,396,105,1,Fade(Gold,.64f));Star(396,105,6,Gold);
        Icon("heart",57,164,27,Red);
        Txt(97,151,143,53,f.Hp+" / "+f.MaxHp,24,Paper,Left,true);
        Icon("shield",230,164,27,Jade);
        Txt(269,151,149,53,"护盾 "+f.Shield,22,Jade,Left);
        Box(57,208,326,7,Panel,3);

        Box(57,208,326f*f.Hp/f.MaxHp,7,Red,3);
        Icon("bolt",55,245,30,Gold);
        Txt(98,232,170,53,"行动力 "+f.Ap,23,Gold,Left,true);
        for(int i=0;i<Mathf.Min(f.Ap,7);i++)Star(235+i*23,259,9,Gold);
        Txt(56,291,364,47,"抽牌 "+f.DrawCount+"    弃牌 "+f.DiscardCount+(f.Protected?"    黑信免伤":""),19,Muted,Left);
        Line(55,363,395,363,1,Fade(Gold,.54f));
        if(f.Enemy==3){
            Icon("eye",55,392,27,Gold);
            Txt(96,381,310,48,"倒影街区",23,Gold,Left,true);
            Txt(56,432,357,52,f.Forecast,19,Paper,Left);
            Txt(56,485,357,58,f.Echo==""?"攻击、护盾或查验将在下轮生效":"本轮 · "+f.Echo,18,Jade,Left);
        }
        if(Shortcut(1316,14,"book","B",KeyCode.B))game.Open(Modal.Deck);
        if(Shortcut(1406,14,"info","F1",KeyCode.F1))game.Open(Modal.Rules);

        if(Btn(1240,555,310,56,f.Signed?"结束回合  ·  空格":"请先签收","check",1,f.Signed))
            game.Queue(battle.EndTurn);
    }

    void DrawMail(Combat f)
    {
        bool inspect=battle.aim!=-1;
        float x=1188+414*(1-Mathf.SmoothStep(0,1,slide));
        float tab=Mathf.Min(1362,x);
        if(slide>0){
            Sheet(x,111,390,430,.97f);
            DrawParcels(f,x,inspect,slide>=1 && expanded);
        }
        if(!expanded && slide==0){
            bool hot=Hover(tab,243,238,146);
            Shade(tab-78,232,316,170,Fade(Night,.98f),true);
            Line(tab,244,1600,244,1,Gold);
            Line(tab,388,1600,388,1,Gold);
            Star(tab,244,7,Gold);Star(tab,388,7,Gold);
            Icon("mail",tab+22,277,54,hot?Paper:Gold);
            Txt(tab+91,262,142,49,f.Signed?"已签收":"待签收",26,hot?Paper:Gold,Left,true);
            Txt(tab+91,310,140,36,"查验券 × "+f.Tickets,18,Paper,Left);
            Txt(tab,348,238,32,"展开包裹   ·   P",17,Paper);
        }
        bool toggle=Active&&Input.GetKeyDown(KeyCode.P);
        if(slide==0&&!expanded) toggle|=Click(tab,243,238,146);
        if(slide==1&&expanded) toggle|=Click(x,111,390,58);
        if(toggle){
            expanded=!expanded;
            game.Sfx("click");
        }
    }

    void DrawParcels(Combat f,float x,bool inspect,bool ready)
    {
        Txt(x+20,115,240,47,"邮件包裹",23,Gold,Left,true);
        Txt(x+237,115,133,47,"收起  ·  P",18,Hover(x,111,390,58)?Gold:Paper,Right);

        Txt(x+18,155,354,30,"清单   "+f.Manifest.Replace("　","  "),17,Paper,Left);
        Txt(x+18,183,354,31,"线索   "+f.Clue,17,Jade,Left);
        for(int i=0;i<3;i++){
            int slot=i,k=f.Known[i];
            float y=218+68*i;
            bool selected=f.Signed?f.SignedIndex==i:battle.parcel==i;
            bool can=ready&&!f.Signed&&(!inspect||k==0);
            bool hot=can&&Hover(x+14,y,362,62);
            Box(x+14,y,362,62,hot?Hex("364777"):Night,5);
            if(selected||hot||inspect&&can)Border(x+14,y,362,62,selected?Gold:Jade,5,2);
            Obj(packageArt[k],x+21,y+5,50);
            Txt(x+86,y+1,172,36,(i+1)+" 号  "+f.Marks[i],17,Gold,Left);
            Txt(x+228,y+1,139,36,Combat.ItemName(k),18,Paper,Right,true);
            string status=f.Signed?(selected?(f.Self?"已自己签收":"已转交对手"):"未签收"):
                k==0?(inspect?"点击查验":selected?"已选择":"点击选择"):Combat.ItemDesc(k);
            Txt(x+84,y+29,280,30,status,15,Muted,Left);
            if(i>0&&f.Marks[i]=="车站联单"&&f.Marks[i-1]==f.Marks[i])
                Line(x+48,y-14,x+48,y+6,4,Gold);
            if(can&&Click(x+14,y,362,62))game.Queue(()=>battle.PickParcel(slot));

        }
        if(Btn(x+14,424,362,44,"查验券 × "+f.Tickets,"ticket",battle.aim==-2?2:0,ready&&f.TicketBlock()=="",18))
            battle.Ticket();
        bool sign=ready&&battle.parcel>=0;
        if(Btn(x+14,478,174,47,"自己签收","stamp",2,sign,18))game.Queue(()=>battle.Sign(true));
        if(Btn(x+200,478,176,47,"转交对手","arrow",1,sign,18))game.Queue(()=>battle.Sign(false));
    }

 }
}
