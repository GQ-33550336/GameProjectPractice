using static RainPost.DisplayText;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class MainMenuPanel : BasePanel
    {
        public MainMenuPanel(PostViews pages) : base(pages) { }

        public void Title(){
            float t=game.now;
            Color ink=Hex("1d3037"),blue=Hex("628b98");
            Box(-2,-2,1604,904,Hex("fafbf6"));
            Shade(0,0,1600,430,Fade(Hex("c8e2e7"),.43f),false,true);
            Shade(0,575,1600,325,Fade(Hex("b7d6db"),.56f),true,true);
            for(int i=0;i<72;i++){
                float p=Mathf.Repeat(i*.618f+t*(.11f+.021f*(i%5)),1);
                float x=Mathf.Repeat(119*i+52-64*p,1600);
                float y=900*p;
                float opacity=.19f*Mathf.Sin(p*Mathf.PI)*Mathf.Clamp01((Mathf.Abs(x-800)-230)/380);
                Line(x,y,x-2,y+28+i%17,1,Fade(blue,opacity));
            }
            // Two fine wavelets under the ink lettering.
            for(int ring=0;ring<2;ring++){
                float phase=Mathf.Repeat(t*.19f+ring*.5f,1);
                float radius=98+220*phase;
                for(int i=0;i<80;i++){
                    float a=i*Mathf.PI/40,b=(i+1)*Mathf.PI/40;
                    Line(800+radius*Mathf.Cos(a),505+radius*.069f*Mathf.Sin(a),
                         800+radius*Mathf.Cos(b),505+radius*.069f*Mathf.Sin(b),1.3f,
                         Fade(blue,.48f*Mathf.Sin(phase*Mathf.PI)));
                }
            }
            Brush(476,237,648,256,"雨停前",198,ink);
            Line(1062,207,1062,290,1.3f,ink);
            Star(1062,250,16,ink);
            Star(503,432,9,blue);
            Star(521,453,4,blue);
            Star(800,502,6,blue);
            Color prompt=Fade(ink,.72f+.23f*Mathf.Cos(t*2.1f));
            Txt(500,682,600,62,"点击任意位置开始游戏",25,prompt);
            Txt(680,751,240,38,"V"+Application.version,18,ink);
            Line(568,713,645,713,1,blue);Star(649,713,4,blue);
            Line(955,713,1032,713,1,blue);Star(951,713,4,blue);
            if(ClickAnywhere||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)){
                game.Sfx("open");game.Queue(game.Home);
            }
        }

        IMiniGame practice;
        System.Action<bool> practicePanel;
        public override void Draw(){
            if(practice!=game.Practice){
                practice=game.Practice;
                practicePanel=null;
                if(practice is DepotGame depot)practicePanel=new DepotPanel(game,depot,true).Draw;
                if(practice is HoistGame hoist)practicePanel=new HoistPanel(game,hoist,true).Draw;
            }
            if(practicePanel!=null){practicePanel(Active);return;}
            Shade(0,730,1600,170,Black,true,true);
            if(Btn(104,548,431,74,"新 的 游 戏","",1,true,28))game.Queue(game.StartRequested);
            bool resume=game.available!=null&&!game.available.expanded;
            Txt(106,641,428,50,"继续上一次的游戏",24,!resume?Muted:Hover(106,636,428,96)?Gold:Paper);
            if(resume){
                Txt(106,693,428,35,Checkpoint(game.available),18,Jade);
                if(Click(106,636,428,96))game.Queue(()=>game.Resume(game.available));
            }
            if(game.available?.expanded==true)Txt(106,693,428,35,"旧路线已停用，原存档仍保留",18,Muted);
            if(game.loadError!="")Txt(115,704,540,76,game.broken?"存档无法读取。保存新进度时会先备份。":"读取失败，点击“新的游戏”重试。",19,Red,Left);
            if(Shortcut(906,24,"bolt","F4",KeyCode.F4))game.OpenHoist();
            if(Shortcut(990,24,"truck","F2",KeyCode.F2))game.OpenPractice();
            if(Shortcut(1074,24,"drama","C",KeyCode.C))game.Open(Modal.Characters);
            if(Shortcut(1158,24,"package","B",KeyCode.B))game.Open(Modal.Bag);
            if(Shortcut(1242,24,"star","F3",KeyCode.F3))game.Open(Modal.Draw);
            if(Shortcut(1326,24,"history","H",KeyCode.H))game.Queue(game.ShowHistory);
            if(Shortcut(1410,24,"book","F1",KeyCode.F1))game.Open(Modal.Rules);
            if(Shortcut(1494,24,"gear","Esc"))game.Open(Modal.Settings);
            if(Click(105,792,300,78))game.Open(Modal.Credits);
            Txt(115,815,540,38,"制作与素材",17,Hover(105,792,300,78)?Gold:Muted,Left);
        }
    }
}
