using UnityEngine;
using static RainPost.Ink;
using static RainPost.NightData;

namespace RainPost {
    public sealed partial class OverlayPanel {
        int hero;
        CollectionData C=>game.Collection;
        static readonly string[] Stories={
            "午夜邮局的夜班局长。她能从模糊的戳印辨出寄信地。",
            "守在便利店门前的少女。比起按时送达，她更喜欢给收件人一点惊喜。",
            "雨幕剧场的主人。只要帷幕还没落下，她就能改写信封上的名字。"
        };
        static readonly string[] Traits={"每轮行动力 +1","转交黑信额外 +6 伤害","每轮开始获得 6 护盾"};
        void Title(string name){
            Brush(340,120,920,81,name,53,Gold);
            Line(350,212,1250,212,1,Fade(Gold,.5f));
            Star(800,212,6,Gold);
        }
        void Back(){
            if(Btn(660,708,280,56,"返回","back"))game.Escape();
        }
        void Characters(){
            for(int i=0;i<3;i++){
                if(Btn(358+i*302,141,276,54,Partners[i],game.Unlocked(i)?"":"lock",hero==i?1:0))hero=i;
            }
            int h=hero,level=C.levels[h],cost=CollectionRules.Cost(level);
            bool unlocked=game.Unlocked(h);
            var art=pages.Art(h);
            float w=Mathf.Min(342,505f*art.width/art.height);
            ImageUV(new Rect(508-w/2,219,w,w*art.height/art.width),art,new Rect(0,0,1,1),Color.white);
            Brush(710,213,234,76,Partners[h],49,Gold,Left);
            Txt(926,225,310,52,unlocked?$"等级  {level} / 5     书页  {C.pages}":"剧情通关后永久加入",20,Jade,Right);
            Txt(710,285,526,72,Stories[h],20,Paper,Left);
            Line(710,364,1236,364,1,Fade(Gold,.45f));
            Txt(710,371,525,47,Skills[h],24,Gold,Left,true);
            string detail=h==0?$"每轮查看清单和线索。每战免费查验 {CollectionRules.Checks(C)} 次。"+(level==1?"升至 2 级后，免费查验还会获得 2 护盾。":$"每次免费查验获得 {CollectionRules.Guard(C)} 护盾。"):
                h==1?$"把黑信转交给对手时，额外造成 {CollectionRules.Damage(C)} 点伤害并抽 1 张牌。":
                $"签收未知包裹时可在揭晓后更改收件人。每战 {CollectionRules.Changes(C)} 次。"+(level==1?"升至 2 级后，改签获得 2 护盾。":$"改签获得 {CollectionRules.ChangeShield(C)} 护盾。");
            Txt(710,415,530,72,detail,20,Paper,Left);
            Txt(710,498,535,42,"专武   /   "+Weapons[h]+(C.OwnsWeapon(h)?"    已装备":"    未获得"),21,C.OwnsWeapon(h)?Gold:Muted,Left);
            Txt(710,541,525,38,Traits[h],19,Jade,Left);
            Txt(710,591,530,48,"时装   /   "+Outfits[h]+(!C.OwnsSkin(h)?"    未获得":pages.Skin(h)?"":"    立绘待补，暂用原画"),18,Paper,Left);
            if(Btn(708,652,252,55,level==5?"已满级":"升级  ·  "+cost+" 书页","plus",1,unlocked&&level<5&&C.pages>=cost,19))
                game.Queue(()=>game.Improve(h,false));
            if(Btn(974,652,262,55,C.Dressed(h)?"切回原画":"装备时装","coat",0,unlocked&&C.OwnsSkin(h),19))
                game.Queue(()=>game.Improve(h,true));
            if(Btn(393,728,230,48,"返回","back"))game.Escape();
        }
        void Bag(){
            Title("邮局背包");
            Obj("letter",379,244,80);Obj("ticket",850,244,80);
            Txt(477,248,330,70,"成长书页   × "+C.pages,26,Paper,Left);
            Txt(947,248,310,70,"招募邮票   × "+C.stamps,26,Paper,Left);
            Txt(340,335,920,46,"每完成一层带回 1 书页，每两层带回 1 邮票。通关额外获得 5 书页和 3 邮票。",19,Jade);
            for(int i=0;i<3;i++){
                float y=398+83*i;
                Line(365,y,1235,y,1,Fade(Gold,.3f));
                Txt(375,y,200,80,Partners[i]+"   Lv."+C.levels[i],22,Gold,Left);
                Txt(577,y,320,80,Weapons[i]+(C.OwnsWeapon(i)?"  ·  已获得":"  ·  未获得"),19,C.OwnsWeapon(i)?Paper:Muted);
                Txt(915,y,310,80,Outfits[i]+(C.OwnsSkin(i)?"  ·  已获得":"  ·  未获得"),19,C.OwnsSkin(i)?Paper:Muted);
            }
            Txt(340,646,920,44,"胜利或失败时结算，放弃新局不结算。可在角色页升级和更换时装。",19,Muted);
            Back();
        }
        float revealStart;
        string[] shown;
        void Recruit(){
            Title("星夜邮递");
            Txt(355,229,890,44,$"招募邮票  × {C.stamps}       /       最多再抽 {10-C.pity} 次获得专武或时装",22,Jade);
            var results=game.DrawResults;
            if(results!=shown){shown=results;revealStart=Time.unscaledTime;}
            float age=Time.unscaledTime-revealStart;
            if(results.Length<=1){
                for(int i=0;i<3;i++){
                    if(results.Length==1&&i!=1)continue;
                    float x=456+i*270;
                    if(results.Length==0)Photo("NightRun/P"+i,x,283,148,157,Color.white,ScaleMode.ScaleToFit);
                    else{
                        float wave=Mathf.Sin(Mathf.Clamp01(age*2)*Mathf.PI);
                        Obj("letter",x,283-15*wave,148);
                        for(int s=0;s<12;s++){
                            float a=s*Mathf.PI/6;
                            Star(x+74+134*Mathf.Cos(a),351+70*Mathf.Sin(a),wave*7,Gold);
                        }
                    }
                    Txt(x-126,437,400,48,results.Length==1?results[0]:Partners[i]+"  ·  "+Weapons[i],22,Gold);
                }
            }else{
                for(int i=0;i<results.Length;i++){
                    float x=370+i%2*444,y=281+i/2*43;
                    bool rare=!results[i].StartsWith("成长");
                    Color tone=rare?Gold:Muted;
                    float t=Mathf.SmoothStep(0,1,(age-i*.065f)*5);
                    if(t<1)Icon("mail",x+144,y+4,31,Fade(Gold,1-t));
                    if(t==0)continue;
                    if(rare)Box(x-8,y+1,422,40,Fade(Gold,.13f*t),3);
                    Icon(rare?(results[i].StartsWith("专武")?"sword":"coat"):"book",x,y+9,22,Fade(tone,t));
                    Txt(x+35+15*(1-t),y,402,41,results[i],19,Fade(tone,t),Left);
                }
            }
            Txt(340,506,920,40,"成长书页 ×3   80%       专武   12%       时装   8%       保底时专武与时装比例为 6 比 4",18,Paper);
            Txt(330,546,940,42,"重复专武或时装转为 10 书页。时装立绘待补。抽到物品不会提前解锁角色。",18,Muted);
            if(Btn(448,611,325,65,"单抽   ·   1 邮票","ticket",0,C.stamps>=1))game.Queue(()=>game.Draw(1));
            if(Btn(827,611,325,65,"十连   ·   10 邮票","star",1,C.stamps>=10))game.Queue(()=>game.Draw(10));
            Back();
        }
        void Redirect(){
            Title("命运改签");
            int item=game.fight.Preview(game.battle.parcel);
            bool self=game.battle.OriginalSelf;
            Photo("NightRun/P2",688,238,224,204,Color.white,ScaleMode.ScaleToFit);
            Txt(335,448,930,58,Combat.ItemName(item)+"    /    "+Combat.ItemDesc(item),24,Paper);
            Txt(335,518,930,46,"剩余 "+game.fight.Redirects+" 次   ·   维持原选择不消耗次数",20,Jade);
            if(Btn(422,621,354,66,self?"维持自己签收":"维持转交对手","stamp"))game.Queue(()=>game.battle.Confirm(false));
            if(Btn(824,621,354,66,self?"改签给对手":"改为自己签收","rotate",1))game.Queue(()=>game.battle.Confirm(true));
        }
        void Resolution(int width,bool full){
            PlayerPrefs.SetInt("PostWidth",width);PlayerPrefs.SetInt("PostFull",full?1:0);PlayerPrefs.Save();
            Screen.SetResolution(width,width*9/16,full);
        }
        void Settings(){
            Title("系统设置");
            int vol=Mathf.RoundToInt(AudioListener.volume*100);
            Txt(398,248,305,61,"主音量     "+vol+"%",24,Paper,Left);
            if(Btn(600,256,58,47,"0","",0,true,18)){
                AudioListener.volume=0;
                PlayerPrefs.SetInt("PostVolume",0);PlayerPrefs.Save();
            }
            for(int i=1;i<=10;i++){
                float x=672+(i-1)*41;
                Box(x,264,28,32,i*10<=vol&&!game.muted?Gold:Hex("3d4766"),4);
                if(Click(x,250,41,58)){
                    AudioListener.volume=i*.1f;
                    PlayerPrefs.SetInt("PostVolume",i*10);PlayerPrefs.Save();
                    if(game.muted&&i>0)game.ToggleMute();
                    game.Sfx("click");
                }
            }
            if(Btn(1100,252,110,52,game.muted?"开音":"静音","",0,true,19))game.ToggleMute();
            Txt(398,338,500,58,"分辨率     "+Screen.width+" × "+Screen.height,23,Paper,Left);
            if(Btn(972,337,242,54,Screen.fullScreen?"切换窗口":"切换全屏"))
                Resolution(PlayerPrefs.GetInt("PostWidth",1280),!Screen.fullScreen);
            for(int i=0;i<3;i++){
                int width=1280+i*320;
                if(Btn(389+i*284,421,255,56,width+" × "+width*9/16,"",Screen.width==width?2:0))
                    Resolution(width,Screen.fullScreen);
            }
            Line(390,526,1210,526,1,Fade(Gold,.42f));
            if(Btn(625,583,350,66,"退出游戏","exit",3))Application.Quit();
            Back();
        }
    }
}
