using static RainPost.DisplayText;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class HistoryPanel : BasePanel
    {
        public HistoryPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            pages.Heading("投递记录","最近 100 局    /    "+(game.UI.HistoryPage+1)+" 页");
            Sheet(90,211,1420,499);
            if(game.history.Count==0)Txt(190,350,1220,150,"还没有完成的投递。",27,Muted);
            for(int i=0;i<PagePresenter.PageSize&&i+PagePresenter.PageSize*game.UI.HistoryPage<game.history.Count;i++){
                var r=game.history[i+PagePresenter.PageSize*game.UI.HistoryPage];float y=222+80*i;
                Txt(126,y,144,70,r.win?(r.HiddenEnding?"晴天明信片":"已签收"):"中断",23,r.win?Jade:Red,Left,true);
                Txt(270,y,250,70,r.when,20,Muted,Left);
                Txt(530,y,946,70,Summary(r),20,Paper,Left);
            }
            if(Btn(92,750,220,66,"返回","back"))game.Queue(game.Home);
            if(Btn(1100,750,190,66,"上一页","",0,actions.CanTurn(-1)))actions.Turn(-1);
            if(Btn(1310,750,190,66,"下一页","",0,actions.CanTurn(1)))actions.Turn(1);
        }
    }
}
