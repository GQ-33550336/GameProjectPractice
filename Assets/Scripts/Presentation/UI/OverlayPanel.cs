using System;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed partial class OverlayPanel : BasePanel
    {

        public OverlayPanel(PostViews pages) : base(pages) {
            game.UI.OverlayChanged+=m=>{
                if(m==Modal.Characters)
                    for(int i=0;i<previewSuit.Length;i++)previewSuit[i]=C.Equipped(i);
                if(m==Modal.Draw)details=false;
                if(m==Modal.Inventory)LoadInventory();
                if(m==Modal.Rules){
                    RulesTab=PendingRulesTab??(game.view==View.Map&&game.run?.trip!=null?1:0);
                    PendingRulesTab=null;
                    draggingCodexScrollbar=false;
                }
                if(m==Modal.Deck){DeckPage=0;selectedDeck=-1;}
            };
        }

        static readonly string[] Notes={
            "战胜对手，获得星邮币并选牌","挑战强敌，首次获胜可选遗物","挑战胜利后招募同行伙伴",
            "完成分拣或驾驶，按评级领补给","选购花符、卡牌和补给","休息、强化卡牌或阅读旧报纸",
            "打开邮包，挑选一份奖励","作出选择，承担风险或获得收益","击败最终对手，完成投递",
            "限时推理，投递到正确房间","四件选两件，胜利获得铜钥","自收钟表件，推迟第六响"
        };
        static readonly string[] DetourNotes={
            "冒险接听或购买情报","核对地址，走错会遇袭","记忆并匹配三封信件","用旧牌换取强化牌","支付生命换取遗物"
        };
        void Legend(){
            if(game.run?.trip?.mode==RunMode.Challenge){
                var legend=NightData.MapLegend(game.run.trip);
                for(int i=0;i<legend.Length;i++){
                    int entry=legend[i];
                    float x=341+i%3*313,y=212+i/3*63;
                    Icon(NightData.LegendIcon(entry),x,y+9,39,Gold);
                    string note=entry<Notes.Length?Notes[entry]:DetourNotes[entry-Notes.Length];
                    Txt(x+51,y,251,30,NightData.LegendTitle(entry),20,Paper,Left,true);
                    Txt(x+51,y+28,254,27,note,16,Muted,Left);
                    Line(x,y+59,x+286,y+59,1,Fade(Gold,.24f));
                }
                Txt(335,657,930,35,"金星标记精英战斗    /    悬停查看节点详情    /    关卡中按 Tab 查看路线",18,Jade);
                return;
            }
            for(int i=0;i<Notes.Length;i++){
                float x=341+i%3*313,y=224+i/3*103;
                Box(x+4,y+6,56,56,Night,28);
                Border(x+4,y+6,56,56,Gold,28);
                Icon(NightData.Icons[i],x+14,y+16,36,Gold);
                Txt(x+77,y+8,209,48,NightData.Stops[i],23,Paper,Left,true);
                Txt(x+3,y+56,302,40,Notes[i],17,Muted,Left);
                Line(x,y+98,x+282,y+98,1,Fade(Gold,.24f));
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
            Txt(817,454,438,43,"20 层    ·    随机路线    ·    雨幕处刑者",20,open?Jade:Muted);
            Txt(345,500,438,49,open?"与伙伴重走雨夜的投递路":"第 2 关遇见夏弥，终点迎战弥生",19,Paper);
            Txt(817,500,438,49,open?"任选一位伙伴，挑战新的雨夜":"完成剧情的最后一次签收后开启",19,Paper);
            if(Btn(393,565,342,66,"开始剧情","mail",1))game.Queue(()=>game.StartMode(RunMode.Story));
            if(Btn(865,565,342,66,open?"开始挑战":"尚未解锁","sword",open?1:0,open))
                game.Queue(()=>game.StartMode(RunMode.Challenge));
            Txt(337,649,926,44,open?"夏弥和弥生已永久加入，可在地图中切换同行伙伴。":"首次通关剧情，永久解锁夏弥、弥生和挑战模式。",19,Gold);
            if(Btn(643,704,314,53,"返回","back"))game.Escape();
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


        public override void Draw(){
            switch(game.modal){
                case Modal.Rules:DrawRules();return;
                case Modal.Deck:DrawDeck();return;
                case Modal.Characters:Characters();return;
                case Modal.Draw:Recruit();return;
                case Modal.Bag:Bag();return;
                case Modal.Inventory:DrawInventory();return;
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
                case Modal.Credits:title="午夜邮局  /  制作与素材";body="角色立绘    GQ-33550336 / GameProjectPractice\n星夜界面    Otoke Neko  /  @otokeneko\n夜景背景    Neon Hazard\n场景摄影    Unsplash\n竖版卡画    AI 辅助绘制    /    图标    Game-icons.net  ·  Lorc / Delapouite / Sbed\n界面与物件    Lucide  ·  Microsoft Fluent Emoji\n中文字体    马善政毛笔楷书  ·  Noto Sans SC\n交互音效    Kenney\n\n完整署名、素材链接和许可收录于游戏目录 Notices。";break;
                case Modal.Problem:title="存档读写遇到问题";body=game.error+"\n\n"+(game.retry==null?"请检查文件和磁盘后重试。":"本次操作未确认，请重试保存。");break;
                case Modal.Modes:Modes();return;
                case Modal.QuitRun:QuitPrompt();return;
            }
            Brush(334,130,930,90,title,54,Gold);
            Txt(357,235,890,420,body,21,Paper,Left);
            if(game.modal==Modal.Problem){
                if(Btn(632,686,335,66,game.retry==null?"返回主菜单":"重试保存","retry",1))game.Queue(game.retry??game.Home);
            }else if(Btn(632,686,335,66,"返回","back",1))game.Escape();
        }
    }
}
