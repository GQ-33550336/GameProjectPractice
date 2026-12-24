using static RainPost.DisplayText;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class MainMenuPanel : BasePanel
    {
        public MainMenuPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            Shade(0,730,1600,170,Black,true,true);
            Icon("mail",110,107,30,Gold);
            Txt(155,100,520,42,"汐 见 市     /     午 夜 邮 局",20,Gold,Left,true);
            Line(428,121,594,121,1,Gold);
            Star(601,121,9,Gold);
            Brush(87,140,507,167,"雨停前",147,Paper,Left);
            Brush(280,270,490,156,"请签收",136,Gold,Left);
            Star(548,226,15,Gold);
            Star(577,210,5,Paper);
            Txt(116,437,700,42,"一封没有地址的信，等你送到雨幕剧场。",23,Paper,Left);
            if(Btn(104,548,431,74,"新 的 游 戏","",1,true,28))game.Queue(game.StartRequested);
            bool resume=game.available!=null;
            Txt(106,641,428,50,"继续上一次的游戏",24,!resume?Muted:Hover(106,636,428,96)?Gold:Paper);
            if(resume){
                Txt(106,693,428,35,Checkpoint(game.available)+"   ·   "+Clock(game.available.seconds),18,Jade);
                if(Click(106,636,428,96))game.Queue(()=>game.Resume(game.available));
            }
            if(game.loadError!="")Txt(115,704,540,76,game.broken?"存档无法读取。保存新进度时会先备份。":"读取失败，点击“新的游戏”重试。",19,Red,Left);
            if(Shortcut(1074,24,"drama","角色"))game.Open(Modal.Characters);
            if(Shortcut(1158,24,"package","背包"))game.Open(Modal.Bag);
            if(Shortcut(1242,24,"star","抽卡"))game.Open(Modal.Draw);
            if(Shortcut(1326,24,"history","H",KeyCode.H))game.Queue(game.ShowHistory);
            if(Shortcut(1410,24,"book","F1",KeyCode.F1))game.Open(Modal.Rules);
            if(Shortcut(1494,24,"gear","设置"))game.Open(Modal.Settings);
            if(Click(105,792,300,78))game.Open(Modal.Credits);
            Txt(115,815,540,38,"制作与素材   /   DEMO   v0.3",17,Hover(105,792,300,78)?Gold:Muted,Left);
            Txt(1040,815,475,38,"H  投递记录     F1  玩法说明     Alt + Enter  全屏",17,Paper,Right);
        }
    }
}
