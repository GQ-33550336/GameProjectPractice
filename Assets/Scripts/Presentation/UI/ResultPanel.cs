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
            var loot=CollectionRules.Loot(game.run);
            if(loot.pages>0)Txt(250,424,1100,42,$"带回邮局     成长书页 +{loot.pages}      招募邮票 +{loot.stamps}",21,Gold);
            Txt(250,466,1100,55,Summary(game.run),23,Paper);
            if(game.run.StoryClear)Txt(260,536,1080,47,"永久解锁    /    夏弥、弥生与挑战模式",24,Jade);
            else Txt(260,536,1080,47,(game.run.expanded?"四战回合    "+string.Join("  /  ",new[]{game.run.rounds[0],game.run.rounds[1],game.run.mirrorRounds,game.run.rounds[2]}):game.run.trip==null?"三战回合    "+string.Join("  /  ",game.run.rounds):"同行  "+NightData.Partners[game.run.trip.partner])+"      ·      "+game.run.when,20,Muted);
            if(game.run.StoryClear){
                if(Btn(404,632,245,70,"进入挑战","arrow",1))game.Queue(()=>game.StartMode(RunMode.Challenge));
            }else if(Btn(404,632,245,70,"新的游戏","retry",1))game.Queue(game.StartRequested);
            if(Btn(677,632,245,70,"投递记录","history"))game.Queue(game.ShowHistory);
            if(Btn(950,632,245,70,"主菜单","home"))game.Queue(game.Home);
        }
    }
}
