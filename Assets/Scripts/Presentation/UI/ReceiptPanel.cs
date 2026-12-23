using static RainPost.DisplayText;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class ReceiptPanel : BasePanel
    {
        public ReceiptPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            pages.Heading("本次投递回执",Route(game.run)+(game.run.trip==null?"":"   /   星邮币 +"+game.run.trip.earned));
            Sheet(235,211,1130,460);
            Brush(310,278,345,260,game.run.grade,200,Gold);
            Txt(680,285,605,82,game.run.score+" 分",51,Paper,Left,true);
            Txt(680,387,645,60,game.run.stats,21,Muted,Left);
            Txt(680,478,646,77,$"实际获得   查验券 +{game.run.gainedTickets}    生命 +{game.run.gainedHp}",24,Jade,Left);
            if(Btn(630,719,340,76,"返回地图","map",1))game.Queue(game.BackToMap);
        }
    }
}
