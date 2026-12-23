using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
 public partial class RainGame {
    int parcel,aim;
    static readonly string[] packageArt={"box","envelope","sunny","umbrella","star"};
    void ResetFight(){parcel=aim=-1;}
    void FightKeys(){
        if(Input.GetMouseButtonDown(1)){ResetFight();return;}
        if(Input.GetKeyDown(KeyCode.Space))Act(fight.EndTurn(),"turn");
    }
    void Act(bool ok,string cue){
        if(!ok){Note(fight.Message);return;}
        Sfx(cue);ResetFight();
        if(fight.Done){finishing=true;finishAt=now+.85f;}
    }
    void PickCard(int i){
        var why=fight.CardBlock(i);
        if(why!=""){Note(why);return;}
        if(Combat.Targeted(fight.Hand[i])){parcel=-1;aim=aim==i?-1:i;Sfx("click");}
        else Act(fight.Play(i),"card");
    }
    void PickParcel(int i){
        if(aim==-1){parcel=i;Sfx("click");return;}
        Act(aim==-2?fight.UseTicket(i):fight.Play(aim,i),"inspect");
    }
    void DrawFight(){
        var f=fight;
        bool teaching=f.Turn==1&&f.Enemy==0&&!run.skip;
        bool inspect=aim!=-1;
        Sheet(30,24,374,484,.83f);
        if(f.Enemy==1)Photo("Cards/16",98,87,245,245,Gold);
        else Actor(f.Enemy==0?1:2,-35,24,500,.49f);
        Box(30,348,374,160,Night,13);
        Txt(54,353,325,49,f.EnemyName,29,Paper,Left,true);
        Txt(54,353,325,49,$"{f.EnemyHp} / {f.EnemyMax}",22,Red,Right);
        Box(54,409,325,9,Panel,4);Box(54,409,325f*f.EnemyHp/f.EnemyMax,9,Red,4);
        Icon("sword",55,437,31,Red);Txt(95,428,142,46,"攻击 "+f.Attack,24,Red,Left);
        Icon("shield",234,437,31,Jade);Txt(274,428,108,46,"盾 "+f.EnemyShield,23,Jade,Left);
        Txt(40,470,354,32,f.PhasePending?"下一轮进入第二阶段":f.Phase?"第二阶段":f.NextShield>0?"下轮额外护盾 +"+f.NextShield:"第 "+f.Turn+" 轮结束时攻击",18,Muted);
        Sheet(428,24,1046,115);
        Txt(456,32,970,47,"本轮清单     "+f.Manifest,25,Paper,Left,true);
        Icon("search",458,88,26,Gold);
        Txt(496,76,822,48,f.Clue,24,Gold,Left);
        Txt(1228,42,210,75,"第 "+f.Turn+" 轮",26,Jade,Right);
        if(Btn(1502,89,66,50,"","book"))Open(Modal.Rules);
        for(int i=0;i<3;i++){
            int slot=i,k=f.Known[i];float x=428+i*357;
            bool selected=f.Signed?f.SignedIndex==i:parcel==i;
            bool can=!f.Signed&&(!inspect||k==0);
            bool hot=can&&Hover(x,158,332,175);
            Sheet(x,158,332,175,.93f);
            if(selected||hot||inspect&&can)Border(x,158,332,175,selected?Gold:Jade,14,3);
            Obj(packageArt[k],x+12,178,114);
            Txt(x+137,175,185,42,(i+1)+" 号  "+f.Marks[i],21,Gold,Left);
            Txt(x+137,217,185,42,Combat.ItemName(k),25,Paper,Left,true);
            Txt(x+9,278,314,42,f.Signed?(selected?(f.Self?"已自己签收":"已转交对手"):"未签收"):k==0?(inspect?"点击查验":"点击选择"):Combat.ItemDesc(k),17,Muted);
            if(can&&Click(x,158,332,175))queued=()=>PickParcel(slot);
        }
        if(f.Enemy==1)for(int i=0;i<2;i++)if(f.Marks[i]!=""&&f.Marks[i]==f.Marks[i+1])Line(756+i*357,241,789+i*357,241,5,Gold);
        Sheet(428,348,1046,160);
        string hint=f.Message;
        if(inspect)hint="选择未公开的包裹进行查验  ·  右键取消";
        else if(teaching&&!f.Signed)hint="1 号没有黑信，选 2 或 3 号转交。再打两张加急投递和一张防水包装。";
        else if(hint=="")hint="每轮选一件包裹签收。黑信交给对手，补给留给自己。";
        if(f.Signed)hint+="   ·   已签收，可继续出牌或结束回合";
        Txt(437,355,1028,55,hint,21,Paper);
        if(Btn(463,424,280,60,"查验券 × "+f.Tickets,"ticket",aim==-2?2:0,f.TicketBlock()=="")){aim=aim==-2?-1:-2;parcel=-1;}
        if(Btn(785,424,295,60,"自己签收","stamp",2,parcel>=0))queued=()=>Act(fight.Sign(parcel,true),"stamp");
        if(Btn(1101,424,335,60,"转交对手","arrow",1,parcel>=0))queued=()=>Act(fight.Sign(parcel,false),"stamp");
        Sheet(30,524,1538,77);
        Icon("heart",57,547,31,Red);Txt(100,531,131,61,f.Hp+" / 50",25,Paper,Left,true);
        Icon("shield",254,547,31,Jade);Txt(296,531,126,61,"护盾 "+f.Shield,23,Jade,Left);
        Icon("bolt",446,547,31,Gold);Txt(485,531,155,61,"行动力 "+f.Ap,24,Gold,Left,true);
        Txt(642,531,342,61,(f.Protected?"黑信免伤   ":"")+"抽牌 "+f.DrawCount+"    弃牌 "+f.DiscardCount,21,Muted);
        if(Btn(1009,536,183,53,"牌组","book"))Open(Modal.Deck);
        if(Btn(1220,536,322,53,f.Signed?"结束回合  ·  空格":"请先签收","check",1,f.Signed))queued=()=>Act(fight.EndTurn(),"turn");
        int n=f.Hand.Count;
        float stride=Mathf.Min(278,1540f/Mathf.Max(n,1)),w=stride-14;
        for(int i=0;i<n;i++){
            int index=i,id=f.Hand[i];float x=807+(i-n*.5f)*stride;
            bool hot=Hover(x,612,w,269),usable=f.CardBlock(i)=="";
            float y=hot||aim==i?611:626;
            Color c=usable?(aim==i||hot?Gold:Jade):Muted;
            Box(x,y,w,251,Night,14);Border(x,y,w,251,c,14,hot||aim==i?3:1);
            Photo("Cards/"+id,x+w/2-48,y+10,96,96,c);
            Box(x+9,y+9,39,39,c,20);Txt(x+9,y+9,39,39,""+Combat.Cost(id),24,Night,Center,true);
            Txt(x+4,y+104,w-8,47,Combat.Name(id),24,Paper,Center,true);
            Txt(x+12,y+149,w-24,92,Combat.Desc(id),w<200?16:19,c);
            if(Click(x,y,w,251))queued=()=>PickCard(index);
        }
    }
 }
}
