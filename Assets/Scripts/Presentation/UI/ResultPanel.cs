using static RainPost.DisplayText;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class ResultPanel : BasePanel
    {
        public ResultPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            Sheet(190,136,1220,621);
            Obj(game.run.win?"letter":"rain",728,165,144);
            Brush(200,315,1200,130,game.run.win?"雨停了，信送到了":"投递中断",81,Gold);
            Txt(250,466,1100,55,Summary(game.run),23,Paper);
            Txt(260,536,1080,47,"战斗回合    "+string.Join("  /  ",game.run.expanded?new[]{game.run.rounds[0],game.run.rounds[1],game.run.mirrorRounds,game.run.rounds[2]}:game.run.rounds)+"      ·      "+game.run.when,20,Muted);
            if(Btn(404,632,245,70,"重新开始","retry",1))game.Queue(game.Fresh);
            if(Btn(677,632,245,70,"投递记录","history"))game.Queue(game.ShowHistory);
            if(Btn(950,632,245,70,"主菜单","home"))game.Queue(game.Home);
        }
    }
}
