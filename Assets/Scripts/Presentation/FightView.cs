using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
 public sealed partial class FightView {
    readonly GameManager game;
    readonly PostViews pages;
    BattlePresenter battle => game.battle;
    static readonly string[] packageArt={"box","envelope","sunny","umbrella","star"};
    readonly EnemyReaction reaction=new EnemyReaction();
    Vector4 eyes;
    readonly CardFlight flights = new CardFlight();
    bool expanded, wasSigned;
    float attackTime => battle.Strike==null ? -1 : game.now-battle.Strike.Start;
    float dealTime => game.now-battle.LastDeal;
    int lastAim=-1,lastRound;
    float unsealedAt;
    float slide, lastFrame;

    public FightView(GameManager game, PostViews pages)
    {
        this.game=game;
        this.pages=pages;
        game.UI.ScreenChanged += _ => {
            unsealedAt=-1;
            lastPulse=0;pulseAt=-10;expanded=wasSigned=false;
            raised=lastAim=-1;
            slide=0;
            lastFrame=game.now;
            flights.Clear();
            reaction.Reset();
        };
        battle.EnemyHit+=reaction.Queue;
        battle.CardPlayed += (id,index,count,enemy) => {
            Slot(index,count,out var origin,out _);
            origin.y=753;
            var target=enemy?new Vector2(800,354):new Vector2(89,209);
            flights.Launch(id,origin,target,enemy?Gold:Jade,game.now);
        };
    }

    public void DrawFight()
    {
        var f=game.fight;
        if(lastRound!=f.Turn)expanded=false;
        lastRound=f.Turn;
        if(battle.aim!=-1 && battle.aim!=lastAim)expanded=true;
        if(f.Signed&&!wasSigned)expanded=false;
        wasSigned=f.Signed;
        lastAim=battle.aim;
        float dt=Mathf.Max(0,game.now-lastFrame);
        lastFrame=game.now;
        slide=Mathf.MoveTowards(slide,expanded?1:0,dt*6);
        bool interactive=Active;
        if(battle.Strike!=null || battle.ChangingPhase){
            Active=false;
            expanded=false;
        }
        if(attackTime>=0)Box(0,0,1600,900,Fade(Black,.56f*StrikeView.Progress(attackTime,0,.27f)*
            (1-StrikeView.Progress(attackTime,.83f,EnemyStrike.Duration))));
        reaction.Sample(game);
        DrawOpponent(f);
        DrawStatus(f);
        if(f.Trip!=null)Companion(f);
        DrawMail(f);
        DrawHand(f);
        flights.Draw(game.now);
        reaction.Draw(game.now);
        if(attackTime>=0)StrikeView.Draw(f,battle.Strike,attackTime,eyes);
        if(battle.ChangingPhase)DrawPhaseChange(f);
        else if(NameHovered(f))DrawEnemySkill(f);
        Active=interactive;
    }

    static bool NameHovered(Combat f)=>Hover(800-f.EnemyName.Length*24-47,7,f.EnemyName.Length*48+61,66);
    static void DrawEnemySkill(Combat f){
        string mail=f.SkillMail;
        float h=mail.Length>0?262:212;
        Box(486,149,628,h,Fade(Black,.48f),14);
        Sheet(486,142,628,h,1);
        Icon("star",518,167,26,Gold);
        Txt(560,151,530,54,f.SkillName,28,Gold,Left,true);
        Line(518,206,1082,206,1,Fade(Gold,.45f));
        Txt(518,213,564,88,f.SkillEffect,21,Paper,Left);
        if(mail.Length>0)Txt(518,298,564,54,mail,18,Muted,Left);
        Txt(518,142+h-51,564,40,f.SkillStatus,19,Jade,Left,true);
    }

    void DrawPhaseChange(Combat f)
    {
        float age=battle.PhaseAge;
        float open=StrikeView.Progress(age,0,.26f)*(1-StrikeView.Progress(age,1.42f,BattlePresenter.PhaseDuration));
        Color accent=Fade(f.Enemy==2?Gold:Red,open);
        Box(0,0,1600,900,Fade(Black,.55f*open));
        for(int i=0;i<36;i++){
            float y=(i*173+age*(540+80*(i%5)))%1050-120;
            float x=(i*311)%1740-y*.22f;
            Line(x,y,x-18,y+82,2,Fade(accent,.28f*open));
        }
        Box(0,450-109*open,1600,218*open,Fade(Night,.92f*open));
        for(int side=-1;side<=1;side+=2){
            float y=450+side*105*open;
            Line(800-540*open,y,800+540*open,y,2,accent);
            Star(800+side*540*open,y,10,accent);
        }
        Txt(400,357,800,40,"第  二  阶  段",25,accent,Center,true);
        Brush(400,397,800,86,f.Enemy==Journey.Postmaster?"零点封缄":f.Enemy==2?"终局邮戳":"终夜暴雨",66,Fade(Paper,open));
        Txt(400,490,800,46,f.Enemy==Journey.Postmaster?"破封获得 8 盾  ·  上轮自收则追加 3 点攻击":$"攻击 +{f.PhaseAttack}   ·   {f.PhaseSkillName}   ·   "+(f.GuardSkill?"转交破印":"自收解围"),24,accent,Center,true);
    }

    void DrawOpponent(Combat f)
    {
        float t=attackTime;
        Vector2 offset=StrikeView.Motion(f.Enemy,t);
        float zoom=1+.108f*(StrikeView.Progress(t,.30f,.65f)-StrikeView.Progress(t,.74f,1.13f))
            -.032f*(StrikeView.Progress(t,0,.25f)-StrikeView.Progress(t,.25f,.44f));
        if(battle.ChangingPhase)zoom+=.12f*Mathf.Sin(Mathf.PI*battle.PhaseAge/BattlePresenter.PhaseDuration);
        offset+=reaction.Offset;
        bool machine=f.Enemy==1;
        float width=(machine?436:746)*zoom;
        float height=machine?width:width*pages.EnemyArt(f.Enemy).height/pages.EnemyArt(f.Enemy).width;
        if(f.Enemy>=3){
            var art=pages.EnemyArt(f.Enemy);
            height=(f.Enemy==Journey.Postmaster?492:f.Enemy==8?500:446)*zoom;
            width=height*art.width/art.height;
            offset.y+=Mathf.Sin(game.now*2.5f)*5;
        }
        if(machine)offset.y+=Mathf.Sin(game.now*2.7f)*5;
        var center=new Vector2(800,machine?365:f.Enemy>=3?370:112+height*.5f)+offset;
        var rect=new Rect(center.x-width*.5f,center.y-height*.5f,width,height);
        if(f.Enemy==StoryRoute.Mirror){
            // Mirror the equipped companion without changing the aspect ratio.
            var image=pages.EnemyArt(f.Enemy);
            float h=895*zoom,w=h*image.width/image.height;
            ImageUV(new Rect(center.x-w/2,center.y-216,w,h),image,new Rect(1,0,-1,1),
                Color.Lerp(Hex("878bca"),Color.white,reaction.Flash.a),reaction.Tilt);
            Shade(382,427,836,211,Black,true,true);
        }else Opponent(pages.EnemyArt(f.Enemy),rect,reaction.Tilt,reaction.Flash);
        if(f.Enemy==Journey.Postmaster&&f.Phase){
            if(unsealedAt<0)unsealedAt=game.now;
            float age=game.now-unsealedAt;
            if(age<.85f){
                float u=StrikeView.Progress(age,0,.85f);
                for(int i=0;i<12;i++){
                    float a=i*Mathf.PI/6+u*.75f;
                    var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var p=center+dir*(65+240*u);
                    var end=p-dir*(16+45*u);
                    Line(p.x,p.y,end.x,end.y,4,Fade(Red,1-u));
                    Star(p.x,p.y,11,Fade(Gold,1-u));
                }
                Brush(565,487,470,76,"破封 · 末日追缴",40,Fade(Gold,1-u));
            }
        }
        if(f.Warehouse)WarehouseParcels(f,rect);
        if(machine){
            // Lens centers in the 1254 px source, transformed with the portrait.
            Vector2 Eye(float x,float y){
                float a=reaction.Tilt*Mathf.Deg2Rad;
                var d=new Vector2(x-627,y-627)*(width/1254f);
                return center+new Vector2(d.x*Mathf.Cos(a)-d.y*Mathf.Sin(a),d.x*Mathf.Sin(a)+d.y*Mathf.Cos(a));
            }
            Vector2 l=Eye(519,418),r=Eye(737,412);
            eyes=new Vector4(l.x,l.y,r.x,r.y);
        }
        Shade(0,393,1600,507,Fade(Black,.91f),true,true);
        Shade(0,465,1600,194,Fade(Black,.64f),true,true);
        Box(0,659,1600,241,Fade(Black,.64f));
        Shade(0,0,1600,164,Fade(Black,.93f),false,true);
        bool inspecting=NameHovered(f);
        Brush(530,7,540,66,f.EnemyName,47,inspecting?Gold:Paper);
        Icon("info",800-f.EnemyName.Length*24-41,29,23,inspecting?Gold:Muted);
        Txt(942,21,135,45,$"{f.EnemyHp} / {f.EnemyMax}",21,Paper,Right,true);
        Box(530,77,540,9,Night,4);
        if(reaction.Trail>0)
            Box(530,77,540f*Mathf.Min(1,(f.EnemyHp+reaction.Trail)/f.EnemyMax),9,Gold,4);
        Box(530,77,540f*f.EnemyHp/f.EnemyMax,9,Red,4);
        if(f.PhaseThreshold>0 && !f.Phase)
            Star(530+540f*f.PhaseThreshold/f.EnemyMax,81,10,Gold);
        if((f.PhasePending||f.Phase)&&!f.Done){
            bool broken=f.GuardSkill && f.SealLeft==0;
            Color accent=f.PhasePending?Gold:(f.Countered||broken)?Jade:Red;
            Box(410,23,147,45,Fade(Night,.96f),6);
            Txt(410,23,147,45,f.PhasePending?"即将转阶段":"第二阶段",23,accent,Center,true);
            if(battle.Strike==null && !battle.ChangingPhase){
                string skill=f.PhasePending?"下轮进入第二阶段  ·  攻击 +"+f.PhaseAttack:
                    f.Enemy==Journey.Postmaster?f.SkillStatus:f.PhaseSkillName+"   ·   "+(f.Countered?"已化解":broken?"已击破":f.GuardSkill?
                        $"技能护盾 {f.SealLeft}"+(f.Signed?"":"，转交可破除"):
                        $"攻击 +{Combat.PursuitAttack}"+(f.Signed?"":"，自收可解除"));
                Box(495,509,610,54,Fade(Night,.94f),6);
                Line(495,562,1105,562,2,accent);
                Txt(495,509,610,54,skill,24,accent,Center,true);
            }
        }
        Star(524,81,8,Gold);
        Star(1076,81,8,Gold);
        Icon("sword",554,101,25,Red);
        Txt(587,91,106,43,"攻击 "+f.Attack,20,Red,Left,true);
        Icon("shield",700,101,24,Jade);
        Txt(733,91,110,43,"盾 "+f.EnemyShield,20,Jade,Left,true);
        string intent=f.NextShield>0?"下轮额外护盾 +"+f.NextShield:"第 "+f.Turn+" 轮结束时攻击";
        Txt(821,91,249,43,intent,18,Paper,Right);
        if(f.Bleed+f.Ripostes+f.Thorns>0){
            Box(598,137,404,37,Fade(Black,.85f),8);
            Txt(598,137,404,37,$"流血 {f.Bleed}     反弹 {f.Ripostes}     倒刺 {f.Thorns}",18,Gold);
        }

        if(battle.Strike!=null || battle.ChangingPhase)return;
        string hint=f.Message;
        if((f.Enemy==8||f.Enemy==Journey.Postmaster)&&f.Phase)Shade(398,116,778,463,Fade(Red,.1f+.05f*Mathf.Sin(game.now*4)));
        if(battle.aim!=-1)hint="选择未公开的包裹进行查验  ·  右键取消";
        else if(f.Turn==1&&f.Tutorial&&f.ReadsMail&&!game.run.skip&&!f.Signed&&!f.Inspected&&f.Ap>=3)
            hint=(expanded?"":"展开右侧包裹，")+"选 2 或 3 号转交。再打两张加急投递和一张防水包装。";
        else if(hint=="")hint=f.Warehouse?"从四件中选两件签收，特殊件可直接查看效果。":"每轮选一件包裹签收。黑信交给对手，补给留给自己。";
        if(f.Signed)hint+="   ·   已签收，可继续出牌或结束回合";
        if(f.Enemy==StoryRoute.Mirror){
            Box(446,511,708,86,Fade(Black,.91f),10);
            Txt(450,513,700,42,f.Forecast,22,Gold,Center,true);
            Txt(450,552,700,39,hint,18,Paper);
        }else Txt(420,machine||f.Enemy>=3||f.PhasePending||f.Phase?573:531,760,72,hint,20,Paper);
    }

    int lastPulse;
    float pulseAt=-10;
    void Companion(Combat f){
        var j=f.Trip;
        if(lastPulse!=f.Pulse){pulseAt=game.now;lastPulse=f.Pulse;}
        float age=game.now-pulseAt;
        float jump=age<.55f?Mathf.Sin(age*5.71f)*30:0;
        if(f.Won)jump=25*Mathf.Abs(Mathf.Sin(game.now*12));
        float shake=battle.Strike?.Damage>0?8*Mathf.Sin(game.now*44):0;
        int outfit=game.Collection?.Equipped(j.partner)??-1;
        string custom="RainPostChibi/"+outfit;
        Photo(outfit>=0&&Tex(custom)?custom:"NightRun/P"+j.partner,30+shake,591+4*Mathf.Sin(game.now*3)-jump,197,277,Color.white,ScaleMode.ScaleToFit);
        Txt(204,725,195,46,NightData.Partners[j.partner],24,Gold);
        string ability=j.partner==0?"读取清单与线索\n免费查验剩余 "+f.ChecksLeft+" 次":
            j.partner==2?"剩余改签 "+f.Redirects+" 次":CollectionRules.Power(game.Collection,j.partner);
        Txt(193,766,221,76,ability,17,Paper);
        Txt(222,38,183,45,"星邮币  "+j.money,18,Gold);
        if(age<.6f)for(int i=0;i<8;i++){
            float t=Mathf.Clamp01((age-i*.023f)*2.4f);
            Star(Mathf.Lerp(131,j.partner==1?800:211,t),Mathf.Lerp(690,j.partner==1?370:180,t)-110*Mathf.Sin(t*Mathf.PI),7,Jade);
        }
        if(f.Injected!=0&&attackTime>=EnemyStrike.Impact){
            float t=StrikeView.Progress(attackTime,EnemyStrike.Impact,1.29f);
            PostalCard(f.Injected,Vector2.Lerp(new Vector2(800,360),new Vector2(180,309),t),117-48*t,0,false,false);
        }
        for(int i=0;i<j.items.Count;i++){
            int slot=i,id=j.items[i];
            if(Btn(40+i*128,395,123,47,NightData.Names[id],"",0,true,16))game.Queue(()=>battle.Item(slot));
            if(Hover(40+i*128,395,123,47))Txt(50,452,355,45,NightData.Effects[id],19,Gold);
        }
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
        if(battle.Strike!=null&&battle.Strike.Resolved){
            float trailing=Mathf.Lerp(battle.Strike.HealthBefore,f.Hp,
                StrikeView.Progress(attackTime-EnemyStrike.Impact,.06f,.42f));
            Box(57,208,326f*trailing/f.MaxHp,7,Gold,3);
        }
        Box(57,208,326f*f.Hp/f.MaxHp,7,Red,3);
        Icon("bolt",55,245,30,Gold);
        Txt(98,232,170,53,"行动力 "+f.Ap,23,Gold,Left,true);
        for(int i=0;i<Mathf.Min(f.Ap,7);i++)Star(235+i*23,259,9,Gold);
        Txt(56,291,364,47,"抽牌 "+f.DrawCount+"    弃牌 "+f.DiscardCount+(f.Protected?"    黑信免伤":""),19,Muted,Left);
        Line(55,363,395,363,1,Fade(Gold,.54f));
        if(Shortcut(1316,14,"book","B",KeyCode.B))game.Open(Modal.Deck);
        if(Shortcut(1406,14,"info","F1",KeyCode.F1))game.Open(Modal.Rules);
        if(battle.Strike!=null)return;
        if(f.Tower||f.Warehouse)ChallengeInfo(f);
        if(f.Signed&&!f.Done&&slide==0){
            int loss=f.EndTurnLoss;
            bool lethal=loss>=f.Hp;
            string risk=lethal?"结束回合将落败":loss==0?"本轮结算不扣血":"本轮结算  生命 −"+loss;
            Box(1240,509,310,40,Fade(Black,.82f),6);
            Txt(1240,509,310,40,risk,19,loss>0?Red:Jade,Center,true);
        }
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
            Txt(tab+91,262,142,49,f.Signed?"已签收":f.Warehouse?(f.FirstParcel<0?"签收 0/2":"签收 1/2"):"待签收",26,hot?Paper:Gold,Left,true);
            Txt(tab+91,310,140,36,f.FreeCheck?"免费 "+f.ChecksLeft+" · 券 "+f.Tickets:"查验券 × "+f.Tickets,18,Paper,Left);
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
        Txt(x+20,115,240,47,f.Warehouse?"仓库  ·  四选二":"邮件包裹",23,Gold,Left,true);
        Txt(x+237,115,133,47,"收起  ·  P",18,Hover(x,111,390,58)?Gold:Paper,Right);
        if(f.ReadsMail){
            Txt(x+18,155,354,30,"清单   "+f.Manifest.Replace("　","  "),17,Paper,Left);
            Txt(x+18,183,354,31,"线索   "+f.Clue,17,Jade,Left);
        }else Txt(x+16,157,358,55,"清单未公开   ·   使用查验券或卡牌查验",17,Muted);
        for(int i=0;i<(f.Warehouse?4:3);i++){
            bool special=i==3,handled=f.Handled(i);
            int slot=i,k=special?0:f.Known[i];
            float y=218+(f.Warehouse?51:68)*i,h=f.Warehouse?48:62;
            bool selected=handled||battle.parcel==i;
            bool can=ready&&!f.Signed&&!handled&&(!inspect||!special&&k==0);
            bool hot=can&&Hover(x+14,y,362,h);
            Box(x+14,y,362,h,hot?Hex("364777"):Night,5);
            if(selected||hot||inspect&&can)Border(x+14,y,362,h,handled?Muted:selected?Gold:Jade,5,2);
            if(f.SlowParcel==i)Icon("clock",x+25,y+9,42,Gold);
            else Obj(special?"postbox":packageArt[k],x+21,y+4,h-8);
            float tx=f.Warehouse?x+69:x+86;
            Txt(tx,y,182,h*.54f,(i+1)+" 号  "+(special?f.SpecialName:f.Marks[i]),17,Gold,Left);
            Txt(x+228,y,139,h*.54f,special?"特殊件":Combat.ItemName(k),17,Paper,Right,true);
            string status=handled?((i==f.FirstParcel?f.FirstSelf:f.Self)?"已自己签收":"已转交对手"):f.Signed?"未签收":
                special?f.SpecialText:k==0?(inspect?"点击查验":selected?"已选择":"点击选择"):Combat.ItemDesc(k);
            Txt(tx,y+h*.48f,300,h*.5f,status,15,special?Jade:Muted,Left);
            if(can&&Click(x+14,y,362,h))game.Queue(()=>battle.PickParcel(slot));
            if(f.Enemy==1&&i>0&&f.Marks[i]=="车站联单"&&f.Marks[i-1]==f.Marks[i])
                Line(x+48,y-14,x+48,y+6,4,Gold);
        }
        if(Btn(x+14,424,362,44,f.FreeCheck?"免费查验 × "+f.ChecksLeft+"    查验券 × "+f.Tickets:"查验券 × "+f.Tickets,"ticket",battle.aim==-2?2:0,ready&&f.TicketBlock()=="",18))
            battle.Ticket();
        bool sign=ready&&!f.Signed&&battle.parcel>=0;
        if(Btn(x+14,478,174,47,"自己签收","stamp",2,sign,18))game.Queue(()=>battle.Sign(true));
        if(Btn(x+200,478,176,47,"转交对手","arrow",1,sign,18))game.Queue(()=>battle.Sign(false));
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
    // Keep the action cost visible in the exposed corner of the fan.
    static void CostBadge(Combat f,int index,Vector2 center,float width,float angle){
        int id=f.Hand[index],cost=f.HandCost(index);
        bool locked=id==17||id>=20&&id<=25;
        float a=angle*Mathf.Deg2Rad;
        float dx=24-width*.5f,dy=25-width*5/6;
        float x=center.x+dx*Mathf.Cos(a)-dy*Mathf.Sin(a);
        float y=center.y+dx*Mathf.Sin(a)+dy*Mathf.Cos(a);
        var tint=locked?Muted:cost>f.Ap?Red:cost==0?Jade:Gold;
        Box(x-19,y-19,38,38,Night,19);
        Border(x-19,y-19,38,38,tint,19,2);
        Txt(x-19,y-19,38,38,locked?"×":cost.ToString(),22,tint,Center,true);
    }
    int raised=-1;
    void DrawHand(Combat f){
        int n=f.Hand.Count;
        bool dealing=dealTime<.30f;
        int hot=Active&&!dealing?HandSlot(n,Mouse):-1;
        // The raised top extends beyond the original silhouette.
        if(Active&&!dealing&&(hot<0||n<=6)&&raised>=0&&raised<n){
            Slot(raised,n,out var c,out _);
            if(Hover(c.x-86,610,172,286))hot=raised;
        }
        raised=hot;
        for(int i=0;i<n;i++){
            if(i==hot)continue;
            Slot(i,n,out var center,out float angle);
            bool chosen=battle.aim==i;
            if(chosen)center.y-=32;
            if(attackTime>=0)center.y+=270*StrikeView.Progress(attackTime,0,.24f);
            if(dealing){
                float delay=.11f*i/Mathf.Max(1,n-1);
                float entering=1-StrikeView.Progress(dealTime,delay,delay+.18f);
                center.y+=280*entering;
                angle+=12*entering;
            }
            Ink.PostalCard(f.Hand[i],center,180,angle,f.CardBlock(i)=="",chosen);
            CostBadge(f,i,center,180,angle);
            if(f.Enhanced(i)){
                Box(center.x-20,center.y-139,40,39,Jade,19);
                Txt(center.x-20,center.y-139,40,39,"＋",25,Night,Center,true);
            }
        }
        if(hot<0)return;
        Slot(hot,n,out var pos,out _);
        int id=f.Hand[hot];
        string reason=f.CardBlock(hot);
        Ink.PostalCard(id,new Vector2(pos.x,753),172,0,reason=="",true);
        CostBadge(f,hot,new Vector2(pos.x,753),172,0);
        float x=pos.x>800?46:1174;
        Sheet(x,657,380,194);
        Border(x,657,380,194,Gold,12,2);
        Txt(x+21,666,223,48,Combat.Name(id)+(f.Enhanced(hot)?"＋":""),27,Gold,Left,true);
        Txt(x+238,666,120,48,id>=21&&id<=25?"诅咒":id==17||id==20?"异常邮件":f.HandCost(hot)+" 行动力",20,Jade,Right);
        Line(x+20,717,x+360,717,1,Gold);
        Txt(x+21,721,338,81,Combat.Desc(id)+(f.Enhanced(hot)?" · "+Combat.Bonus(id):""),19,Paper,Left);
        string prompt=battle.aim==hot?"已选中 · 点击包裹查验":Combat.Targeted(id)?"点击后选择包裹":"点击出牌";
        if(id==28)prompt="当前伤害 "+f.BurstPreview(hot)+" 点（抵盾前）";
        Txt(x+21,801,338,40,reason==""?prompt:reason,18,reason==""?Jade:Red,Left);
        if(Click(0,606,1600,294))game.Queue(()=>battle.PickCard(hot));
    }
 }
}
