using System;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class OverlayPanel : BasePanel
    {
        bool legend;
        public OverlayPanel(PostViews pages) : base(pages) {
            game.UI.OverlayChanged+=m=>{
                if(m==Modal.Rules)legend=game.view==View.Map&&game.run?.trip!=null;
            };
        }

        static readonly string[] Notes={
            "战胜对手，获得星邮币并选牌","挑战强敌，首次获胜可选遗物","挑战胜利后招募同行伙伴",
            "完成分拣或驾驶，按评级领补给","购买物品、卡牌或移除诅咒","回血、整理牌组或补充查验券",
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
            Txt(335,636,930,38,"金色为已选站点，白色可选。每前进一层，雨幕便揭开下一段路线。",19,Jade);
        }

        int deckPage;
        public override void Draw(){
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
                    if(legend){title="地图图鉴";Legend();break;}
                    title="投递指南"; body="每轮抽 5 张牌，获得 3 点行动力。悬停查看费用与效果，点击出牌。\n从三件包裹中选择一件，决定自己签收或转交对手，然后结束回合。\n可先出牌，也能先签收。提前击败对手立即获胜。\n\n医院邮戳排除黑信，漏雨标签排除明信片。联单两件中恰有一封黑信。\n先点查验牌或券，再点未知包裹。选目标时可右键取消。\n\n黑信造成 8 点伤害，明信片恢复 6 点生命。\n雨伞自收得 7 盾，转交给对手下轮加 7 盾。护盾每轮清空。\n星光邮票自收行动力 +1，转交使对手本轮攻击 +4。\n\nEsc 暂停    ·    M 切换声音    ·    Alt + Enter 切换全屏";break;
                case Modal.Deck:
                    title="本局牌组";var entries=new System.Collections.Generic.List<string>();foreach(int i in Catalog.Cards.Keys){int n=game.run.deck.FindAll(v=>v==i).Count;if(n>0)entries.Add(Combat.Name(i)+" ×"+n+"    /    "+Combat.Cost(i)+" 费     "+Combat.Desc(i));}
                    if(game.run.relic>0)entries.Add(Catalog.Relics[game.run.relic].title+"    "+Catalog.Relics[game.run.relic].description);
                    if(game.run.trip!=null)foreach(int charm in game.run.trip.charms)entries.Add(NightData.Names[charm]+"    "+NightData.Effects[charm]);
                    deckPage=Mathf.Min(deckPage,(entries.Count-1)/9);
                    for(int k=deckPage*9;k<Mathf.Min(entries.Count,deckPage*9+9);k++)body+=entries[k]+"\n";
                    if(entries.Count>9){
                        if(Btn(369,694,202,52,"上一页","",0,deckPage>0))deckPage--;
                        if(Btn(1033,694,202,52,"下一页","",0,(deckPage+1)*9<entries.Count))deckPage++;
                    }
                    break;
                case Modal.Credits:title="午夜邮局  /  制作与素材";body="角色立绘    GQ-33550336 / GameProjectPractice\n星夜界面    Otoke Neko  /  @otokeneko\n夜景背景    Neon Hazard\n场景摄影    Unsplash\n竖版卡画    AI 辅助绘制    /    图标    Game-icons.net  ·  Lorc / Delapouite / Sbed\n界面与物件    Lucide  ·  Microsoft Fluent Emoji\n中文字体    马善政毛笔楷书  ·  Noto Sans SC\n交互音效    Kenney\n\n完整署名、素材链接和许可收录于游戏目录 Notices。";break;
                case Modal.Problem:title="存档读写遇到问题";body=game.error+"\n\n"+(game.retry==null?"请检查文件和磁盘后重试。":"本次操作未确认，请重试保存。");break;
                case Modal.QuitRun:title="返回主菜单？";body="关卡进行中退出，下次从本关入口重开。\n已确定的路线、事件与奖励选择会保留。";break;
                case Modal.Replace:title="开始新的投递？";body=game.broken?"旧档无法读取，将先备份再新建。":"未完成的进度会被覆盖，历史成绩仍然保留。";break;
            }
            Brush(334,130,930,90,title,54,Gold);
            Txt(357,235,890,420,body,21,Paper,Left);
            if(game.modal==Modal.Rules){
                if(Btn(467,698,314,61,legend?"战斗指南":"地图图鉴","book"))legend=!legend;
                if(Btn(819,698,314,61,"返回","back",1))game.Escape();
            }else if(game.modal==Modal.QuitRun||game.modal==Modal.Replace){
                if(Btn(490,686,275,66,"取消"))game.Escape();
                if(Btn(830,686,275,66,"确认","check",1))game.Queue(game.modal==Modal.Replace?(Action)game.Fresh:game.ReturnHome);
            }else if(game.modal==Modal.Problem){
                if(Btn(632,686,335,66,game.retry==null?"返回主菜单":"重试保存","retry",1))game.Queue(game.retry??game.Home);
            }else if(Btn(632,686,335,66,"返回","back",1))game.Escape();
        }
    }
}
