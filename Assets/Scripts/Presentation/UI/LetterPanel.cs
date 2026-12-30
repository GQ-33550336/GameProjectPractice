using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class LetterPanel : BasePanel
    {
        public LetterPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            if(game.run.HiddenEnding){
                Sheet(235,135,1130,642);
                Brush(290,174,1020,96,"雨停后的邮局",65,Gold);
                Txt(278,284,1044,55,"隐藏结局    /    晴天的明信片",26,Jade);
                Txt(316,360,968,196,"零号局长的时钟停了。柜台上，五封没有收件人的信慢慢展开。\n信纸背面拼成了一张明信片。照片里，你站在晴天的汐见市。\n\n「明天不用等雨停了。我会在第一班车到站时，来接你。」",25,Paper);
                if(Btn(580,620,440,78,"签收明天的来信","stamp",1))game.Queue(game.SignLetter);
                return;
            }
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
