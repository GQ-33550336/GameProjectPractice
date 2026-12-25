using System;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed partial class OverlayPanel : BasePanel
    {
        bool legend;
        public OverlayPanel(PostViews pages) : base(pages) {
            game.UI.OverlayChanged+=m=>{
                if(m==Modal.Draw)details=false;
                if(m==Modal.Rules)legend=game.view==View.Map&&game.run?.trip!=null;
            };
        }

        static readonly string[] Notes={
            "战胜对手，获得星邮币并选牌","挑战强敌，首次获胜可选遗物","挑战胜利后招募同行伙伴",
            "完成分拣或驾驶，按评级领补给","选购花符、卡牌和补给","休息、强化卡牌或阅读旧报纸",
            "打开邮包，挑选一份奖励","作出选择，承担风险或获得收益","击败最终对手，完成投递"
        };
        void Legend(){
            for(int i=0;i<Notes.Length;i++){
                float x=341+i%3*313,y=231+i/3*137;
                Box(x+4,y+6,56,56,Night,28);
                Border(x+4,y+6,56,56,Gold,28);
                Icon(NightData.Icons[i],x+14,y+16,36,Gold);
                Txt(x+77,y+8,209,48,NightData.Stops[i],23,Paper,Left,true);
                Txt(x+3,y+68,302,45,Notes[i],17,Muted,Left);
                Line(x,y+122,x+282,y+122,1,Fade(Gold,.24f));
            }
            Txt(335,636,930,38,"滚轮或拖动浏览全图，青色为已走路线。关卡中按 Tab 查看地图，Esc 返回。",19,Jade);
        }

        void Modes(){
            Brush(320,122,960,92,"选择投递路线",56,Gold);
            Line(800,250,800,592,1,Fade(Gold,.42f));
            Star(800,247,6,Gold);Star(800,596,6,Gold);
            bool open=game.ChallengeUnlocked;
            Obj("letter",498,232,132);
            Obj("umbrella",970,232,132,open?1:.48f);
            Brush(345,364,438,84,"剧情模式",49,Paper);
            Brush(817,364,438,84,"挑战模式",49,open?Paper:Muted);
            Txt(345,454,438,43,"8 层    ·    两处分岔    ·    雨幕剧场",20,Jade);
            Txt(817,454,438,43,"17 层    ·    随机路线    ·    雨幕处刑者",20,open?Jade:Muted);
            Txt(345,500,438,49,open?"与伙伴重走雨夜的投递路":"第 2 关遇见夏弥，终点迎战弥生",19,Paper);
            Txt(817,500,438,49,open?"任选一位伙伴，挑战新的雨夜":"完成剧情的最后一次签收后开启",19,Paper);
            if(Btn(393,565,342,66,"开始剧情","mail",1))game.Queue(()=>game.StartMode(RunMode.Story));
            if(Btn(865,565,342,66,open?"开始挑战":"尚未解锁","sword",open?1:0,open))
                game.Queue(()=>game.StartMode(RunMode.Challenge));
            Txt(337,649,926,44,open?"夏弥和弥生已永久加入，可在地图中切换同行伙伴。":"首次通关剧情，永久解锁夏弥、弥生和挑战模式。",19,Gold);
            if(Btn(671,704,258,53,"返回","back"))game.Escape();
        }

        void QuitPrompt(){
            bool pending=game.PendingSave,replace=game.available!=null||game.broken;
            Brush(320,153,960,92,pending?"保留本次进度？":"返回主菜单？",55,Gold);
            Obj("letter",731,264,138);
            Txt(338,414,924,59,DisplayText.Checkpoint(game.run),26,Jade);
            string hint=game.broken?"保留时会先备份无法读取的旧存档。":game.available!=null?
                "保留后将覆盖原进度（"+DisplayText.Checkpoint(game.available)+"）。":"保留后可在主菜单继续本次游戏。";
            Txt(332,489,936,49,pending?hint:"当前进度将自动保存。",23,Paper);
            Txt(332,546,936,47,"未完成的战斗或小游戏会从本关入口重新开始。",20,Muted);
            if(pending){
                if(Btn(361,657,220,65,"取消"))game.Escape();
                if(Btn(607,657,246,65,"不保留"))game.Queue(game.Home);
                if(Btn(879,657,357,65,replace?"保留并覆盖":"保留进度","check",1))game.Queue(game.ReturnHome);
            }else{
                if(Btn(490,657,275,65,"取消"))game.Escape();
                if(Btn(830,657,275,65,"保存并返回","check",1))game.Queue(game.ReturnHome);
            }
        }

        int deckPage;
        public override void Draw(){
            switch(game.modal){
                case Modal.Characters:Characters();return;
                case Modal.Draw:Recruit();return;
                case Modal.Bag:Bag();return;
            }
            Box(0,0,1600,900,Fade(Black,.82f));
            Sheet(285,94,1030,710);
            string title="",body="";
            switch(game.modal){
                case Modal.Settings:Settings();return;

                case Modal.Redirect:Redirect();return;
                case Modal.Pause:
                    Brush(300,135,1000,110,"暂停投递",66,Paper);
                    if(Btn(570,281,460,66,"继续游戏","play",1))game.Escape();
                    if(Btn(570,366,460,66,"玩法说明","book"))game.Open(Modal.Rules);
                    if(Btn(570,451,460,66,"本局牌组","draw"))game.Open(Modal.Deck);
                    if(Btn(570,536,460,66,game.muted?"开启声音":"关闭声音",game.muted?"mute":"sound"))game.ToggleMute();
                    if(Btn(570,621,460,66,"返回主菜单","home"))game.Open(Modal.QuitRun);
                    return;
                case Modal.Rules:
                    if(legend){title="地图图鉴";Legend();break;}
                    title="投递指南"; body="每轮抽 5 张牌，获得 3 点行动力。悬停查看费用与效果，点击出牌。\n从三件包裹中选择一件，决定自己签收或转交对手，然后结束回合。\n可先出牌，也能先签收。提前击败对手立即获胜。\n\n白栞同行时可在右侧包裹栏阅读清单与线索。夏弥强化黑信，弥生可改签。\n先点查验牌或券，再点未知包裹。选目标时可右键取消。\n\n黑信造成 8 点伤害，明信片恢复 6 点生命。\n雨伞自收得 7 盾，转交给对手下轮加 7 盾。护盾每轮清空。\n星光邮票自收行动力 +1，转交使对手本轮攻击 +4。\n\nTab 地图    ·    Esc 暂停    ·    M 切换声音    ·    Alt + Enter 切换全屏";break;
                case Modal.Deck:
                    title="本局牌组";var entries=new System.Collections.Generic.List<string>();foreach(int i in Catalog.Cards.Keys){int n=game.run.deck.FindAll(v=>v==i).Count;if(n>0)entries.Add(Combat.Name(i)+" ×"+n+"    /    "+Combat.Cost(i)+" 费     "+Combat.Desc(i));}
                    if(game.run.relic>0)entries.Add(Catalog.Relics[game.run.relic].title+"    "+Catalog.Relics[game.run.relic].description);
                    if(game.run.trip!=null)foreach(int charm in game.run.trip.charms)entries.Add(NightData.Names[charm]+"    "+NightData.Effects[charm]);
                    var trip=game.run.trip;
                    if(trip!=null){
                        if(trip.flowerCharm)entries.Add("勿忘我花符    每场战斗前两轮各获得 2 点护盾");
                        if(trip.newspaper)entries.Add("旧报纸    下一战首轮额外查验一件包裹");
                        if(trip.oldLetter)entries.Add("没写地址的信    「等雨停了，记得回来接我。」");
                        foreach(int slot in trip.upgraded){
                            int id=game.run.deck[slot];
                            entries.Add(Combat.Name(id)+"＋    一张已强化    /    "+Combat.Bonus(id));
                        }
                    }
                    deckPage=Mathf.Min(deckPage,(entries.Count-1)/9);
                    for(int k=deckPage*9;k<Mathf.Min(entries.Count,deckPage*9+9);k++)body+=entries[k]+"\n";
                    if(entries.Count>9){
                        if(Btn(369,694,202,52,"上一页","",0,deckPage>0))deckPage--;
                        if(Btn(1033,694,202,52,"下一页","",0,(deckPage+1)*9<entries.Count))deckPage++;
                    }
                    break;
                case Modal.Credits:title="午夜邮局  /  制作与素材";body="角色立绘    GQ-33550336 / GameProjectPractice\n星夜界面    Otoke Neko  /  @otokeneko\n夜景背景    Neon Hazard\n场景摄影    Unsplash\n竖版卡画    AI 辅助绘制    /    图标    Game-icons.net  ·  Lorc / Delapouite / Sbed\n界面与物件    Lucide  ·  Microsoft Fluent Emoji\n中文字体    马善政毛笔楷书  ·  Noto Sans SC\n交互音效    Kenney\n\n完整署名、素材链接和许可收录于游戏目录 Notices。";break;
                case Modal.Problem:title="存档读写遇到问题";body=game.error+"\n\n"+(game.retry==null?"请检查文件和磁盘后重试。":"本次操作未确认，请重试保存。");break;
                case Modal.Modes:Modes();return;
                case Modal.QuitRun:QuitPrompt();return;
            }
            Brush(334,130,930,90,title,54,Gold);
            Txt(357,235,890,420,body,21,Paper,Left);
            if(game.modal==Modal.Rules){
                if(Btn(467,698,314,61,legend?"战斗指南":"地图图鉴","book"))legend=!legend;
                if(Btn(819,698,314,61,"返回","back",1))game.Escape();
            }else if(game.modal==Modal.Problem){
                if(Btn(632,686,335,66,game.retry==null?"返回主菜单":"重试保存","retry",1))game.Queue(game.retry??game.Home);
            }else if(Btn(632,686,335,66,"返回","back",1))game.Escape();
        }
    }
}
