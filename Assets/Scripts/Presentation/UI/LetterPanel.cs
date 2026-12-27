using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class LetterPanel : BasePanel
    {
        public LetterPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            pages.Actor(game.run.trip?.mode==RunMode.Story?1:2,105,61,656);
            Sheet(711,151,773,598);
            Obj("letter",1013,201,156);
            Txt(745,373,715,72,(game.run.cafe==4||game.run.trip?.oldLetter==true)?"“原来，那位每晚寄信的人就是我。”":game.run.trip?.mode==RunMode.Story?"寄件人    /    夏弥":"“你一路都在替别人找收件人。”",26,Muted);
            Brush(730,459,740,117,"收件人：我自己",72,Gold);
            if((game.run.version==3||game.run.trip?.mode==RunMode.Story)&&!game.ChallengeUnlocked)
                Txt(735,563,724,40,"签收后，夏弥、弥生和挑战模式将永久解锁。",20,Jade);
            if(Btn(937,613,310,78,"最后一次签收","stamp",1))game.Queue(game.SignLetter);
        }
    }
}
