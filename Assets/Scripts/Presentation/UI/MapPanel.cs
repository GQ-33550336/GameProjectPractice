using static RainPost.SceneData;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class MapPanel : BasePanel
    {
        readonly MapPresenter map;
        public MapPanel(PostViews pages) : base(pages) => map = new MapPresenter(game);

        public override void Draw(){
            pages.RunBar();
            Brush(84,102,596,96,"汐见市投递线",66,Paper,Left);
            Txt(90,196,950,37,map.Branch?"请选择一条支线。按下出发后无法改道。":"点击亮起的站点查看详情，确认后出发。",21,Paper,Left);
            int focus=map.Focus;
            int[] xx=game.run.expanded?new[]{116,311,701,701,896,1481,506,1091,1286}:new[]{164,413,780,780,1133,1419};
            int[] yy={414,414,304,510,414,414,414,414,414};
            int[,] rails=game.run.expanded?new int[,]{{0,1},{1,6},{6,2},{6,3},{2,4},{3,4},{4,7},{7,8},{8,5}}:new int[,]{{0,1},{1,2},{1,3},{2,4},{3,4},{4,5}};
            for(int i=0;i<rails.GetLength(0);i++){
                int a=rails[i,0],b=rails[i,1];
                bool highlighted=map.Highlight(a,b);
                Line(xx[a],yy[a],xx[b],yy[b],5,Fade(Black,.80f));
                Line(xx[a],yy[a],xx[b],yy[b],2,highlighted?Gold:Muted);
                Star((xx[a]+xx[b])/2f,(yy[a]+yy[b])/2f,8,highlighted?Gold:Muted);
            }
            for(int i=0;i<xx.Length;i++){
                bool lit=map.Selectable(i),sel=i==focus;
                bool visited=map.Visited(i);
                float x=xx[i],y=yy[i],s=sel?137:106;
                bool hot=lit&&Hover(x-110,y-77,220,168);
                Color edge=sel?Gold:lit?Paper:visited?Jade:Hex("b1beda");
                float r=sel?60:46;
                Box(x-r,y-r,r*2,r*2,hot?Hex("394470"):Night,r);
                Border(x-r,y-r,r*2,r*2,edge,r,2);
                float d=r+8+(sel?3*Mathf.Sin(3*game.now):0);
                if(sel||lit){
                    Border(x-d,y-d,d*2,d*2,Fade(edge,.48f),r+4,1);
                    Star(x,y-d,12,edge);
                    Star(x+d,y,7,edge);
                    Star(x-d,y,7,edge);
                }
                float z=s*.48f;
                Icon(art[i],x-z/2,y-z/2,z,edge);
                if(!lit)Icon(visited?"check":"lock",x+36,y-65,23,edge);

                Txt(x-103,y+67,206,45,places[i],21,edge,Center,true);
                if(lit&&Click(x-110,y-77,220,168)){map.Select(i);}
            }
            Shade(0,623,1600,277,Black,true,true);
            Line(84,650,1500,650,1,Fade(Gold,.65f));Star(84,650,8,Gold);Star(1500,650,8,Gold);
            Icon(art[focus],125,695,92,Gold);
            Txt(261,664,860,50,places[focus],30,Gold,Left,true);
            Txt(261,716,925,42,tasks[focus],23,Paper,Left);
            Txt(261,767,920,42,spoils[focus],19,Jade,Left);
            if(Btn(1194,704,263,77,"出发","arrow",1,true,27))game.Queue(game.GoOut);
        }
    }
}
