using UnityEngine;
using static RainPost.Ink;
using static RainPost.DepotGame;

namespace RainPost
{
    public sealed class DepotPanel
    {
        readonly DepotGame depot;
        readonly GameManager game;
        readonly bool practice;
        readonly string courier;
        bool confirm;
        const float LeftEdge=60, Top=130, Pitch=106, Row=96;
        static readonly Color FloorA=Hex("253949"), FloorB=Hex("2a4151"), Steel=Hex("486173"),
            Depth=Hex("0c1928"), Wood=Hex("bf8050"), Amber=Hex("ffbd62"), Teal=Hex("64e1d5");
        static readonly string[] Names={"入库单","换轨灯","交错的回廊"};
        static readonly int[] Directions={-Width,-1,Width,1};
        static float X(int p)=>LeftEdge+(p%Width)*Pitch;
        static float Y(int p)=>Top+(p/Width)*Row;

        public DepotPanel(GameManager owner,DepotGame model,bool practice=false)
        {
            game=owner;depot=model;this.practice=practice;
            int partner=practice?0:game.run.trip?.partner??0;
            int outfit=game.Collection?.Equipped(partner)??-1;
            string art="RainPostChibi/"+outfit;
            courier=outfit>=0 && Tex(art)?art:"NightRun/P"+partner;
        }

        void DrawTile(int p)
        {
            float x=X(p),y=Y(p);
            char cell=depot.Tile(p);
            if(cell=='#'){
                Box(x+1,y+2,104,94,Depth,4);
                Box(x+2,y-7,102,89,Steel,4);
                Box(x+4,y-4,98,84,FloorA,3);
                Box(x+10,y+2,86,72,Depth,2);
                for(int j=0;j<3;j++)Box(x+17,y+13+20*j,72,13,FloorA,2);
                Box(x+39,y+37,28,5,Steel);
                return;
            }
            Box(x+1,y+1,104,94,(p%2==0?FloorA:FloorB),3);
            Box(x+6,y+6,6,3,Steel);
            Box(x+94,y+87,6,3,Steel);
            if(cell=='*'){
                Color c=depot.HasBox(p)&&depot.Slide<=0?Teal:Amber;
                Box(x+5,y+4,96,88,Fade(c,.17f),6);
                Border(x+5,y+4,96,88,c,5,3);
                Icon("mail",x+27,y+21,52,c);
            }
            if(cell=='+'){
                Box(x+14,y+10,78,76,Depth,12);
                Border(x+15,y+10,76,75,Jade,10,2);
                Icon("rotate",x+29,y+23,48,Jade);
            }
            if(cell=='X'||cell=='O'){
                Box(x+9,y+20,88,58,Depth,6);
                Border(x+11,y+22,84,54,Jade,5,2);
                bool up=depot.Raised(p);
                float h=up?28:0;
                if(up)Box(x+10,y+42,86,31,Steel,4);
                Box(x+10,y+31-h,86,38,up?Amber:FloorA,3);
                for(int i=0;i<4;i++)Line(x+17+i*19,y+61-h,x+29+i*19,y+39-h,7,up?Depth:Jade);
            }
        }

        void DrawCrate(int p)
        {
            float x=X(p),y=Y(p);
            bool moving=depot.Slide>0 && p==depot.SlidingTo;
            if(moving){
                float t=(float)(depot.Slide/.24);
                x=Mathf.Lerp(x,X(depot.SlidingFrom),t*t);
                y=Mathf.Lerp(y,Y(depot.SlidingFrom),t*t);
            }
            bool docked=depot.Tile(p)=='*'&&!moving;
            Box(x+11,y+15,84,77,Fade(Black,.6f),7);
            Box(x+14,y+8,78,75,docked?Teal:Hex("80523b"),5);
            Box(x+14,y-1,78,67,docked?Hex("227573"):Wood,4);
            Border(x+18,y+3,70,59,Fade(Gold,.6f),3,2);
            Box(x+45,y,16,65,docked?Fade(Teal,.25f):Gold);
            Box(x+45,y+66,16,15,docked?Teal:Wood);
            Box(x+28,y+15,50,36,Paper,2);
            Icon(docked?"check":"package",x+36,y+16,34,Depth);
        }

        void Controls(bool active)
        {
            int move=0;
            foreach(int d in Directions){
                int p=depot.Player+d;
                if(depot.Tile(p)=='#'||depot.Raised(p))continue;
                float x=X(p),y=Y(p);
                if(active && Hover(x,y,Pitch,Row))Border(x+3,y+2,100,92,Paper,4,3);
                if(active && Click(x,y,Pitch,Row))move=d;
            }
            if(!active)return;
            if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow))move=-Width;
            if(Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow))move=Width;
            if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))move=-1;
            if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))move=1;
            if(move!=0 && depot.Slide<=0 && !depot.Step(move))game.Sfx("miss");
            if(Btn(1080,614,194,62,"撤销  Z","back",0,depot.CanUndo,21)||Input.GetKeyDown(KeyCode.Z))depot.Undo();
            if(Btn(1288,614,194,62,"重置  R","retry",0,true,21)||Input.GetKeyDown(KeyCode.R))depot.Reset();
            if(Btn(1080,710,402,66,practice?"返回主菜单":"放弃本关","exit",0,depot.Slide<=0)){
                if(practice)game.ClosePractice();else confirm=true;
            }
        }

        public void Draw(bool active)
        {
            Shade(1000,0,600,900,Fade(Depth,.98f),true);
            Brush(62,26,312,77,"雨夜货栈",51,Paper,Left);
            Txt(373,40,480,54,practice?$"第 {depot.Stage+1} 间   /   {Names[depot.Stage]}":Names[depot.Stage],25,Gold,Left);
            Txt(782,40,231,54,practice?"自由练习":"夜班委托",22,Jade,Right);
            Box(52,118,970,700,Depth,6);
            Border(52,118,970,700,Steel,6,2);
            for(int i=0;i<Width*Height;i++)DrawTile(i);
            DrawCrate(depot.Crate(0));DrawCrate(depot.Crate(1));
            float x=X(depot.Player),y=Y(depot.Player);
            Box(x+21,y+69,64,18,Fade(Black,.6f),9);
            Photo(courier,x-1,y-21,108,112,Color.white,ScaleMode.ScaleToFit);
            Txt(60,827,954,46,"W A S D  /  方向键移动     ·     也可点击相邻格     ·     迎着货箱走即可推动",21,Paper);
            Txt(1080,131,402,51,"货箱归位",31,Paper,Left,true);
            Txt(1333,121,149,65,depot.Docked+" / 2",40,Gold,Right,true);
            Box(1080,198,402,2,Fade(Paper,.4f));
            Txt(1080,212,402,55,"累计推动   "+depot.Pushes+" 次",23,Muted,Left);
            Icon("mail",1080,296,45,Amber);
            Txt(1143,277,370,82,"推到金色收货位\n入位后货箱锁定",23,Paper,Left);
            Icon("arrow",1080,395,45,Gold);
            Txt(1143,376,370,82,"货箱滑行至遇阻\n利用墙壁或另一只箱子",22,Paper,Left);
            Icon(depot.Stage==0?"clock":"rotate",1080,494,45,Jade);
            Txt(1143,475,370,82,depot.Jammed?"货箱压住了挡板\n移开货箱后再踩开关":depot.Stage==0?"不限时，可随时撤销\n"+(practice?"完成一间提升一级评价":"本图归位即可过关"):"踩蓝色开关切换挡板\n黄色挡路，蓝色可通行",22,Jade,Left);
            if(!confirm && (!depot.Won || depot.Slide>0)){
                Controls(active);return;
            }
            Box(0,0,1600,900,Fade(Black,.78f));
            Box(455,288,690,324,Depth,7);
            Border(455,288,690,324,Gold,7,2);
            bool last=depot.Completed==depot.Total;
            Brush(465,315,670,86,confirm?"放弃本关并以 C 级结算？":last?"全部签收":"本间已签收",45,Gold);
            Txt(465,405,670,52,depot.Stats+"    评级 "+depot.Grade,23,Paper);
            if(confirm){
                if(Btn(510,494,275,68,"继续解谜"))confirm=false;
                if(Btn(815,494,275,68,"确认结算","check",1))depot.Settle();
            }else if(Btn(625,494,350,68,last?(practice?"返回主菜单":"领取回执"):"下一间","check",1)){
                if(last&&practice)game.ClosePractice();else depot.Next();
            }
        }
    }
}
