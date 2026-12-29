using static RainPost.DisplayText;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class SideRulesPanel : BasePanel
    {
        public SideRulesPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            bool van=game.run.route=="Van";
            pages.Heading(Route(game.run),"限时 30 秒   /   开始前倒数 3 秒   /   Esc 暂停");
            Sheet(130,220,1340,410);
            Obj(van?"van":"box",196,280,265);
            Txt(515,259,895,65,van?"左右方向键或 A / D，每次移动一条车道":"每件限时 4 秒。普通件看收件区，退回件看寄件区。",30,Gold,Left,true);
            Txt(515,341,888,145,van?"普通件 +10，金件 +20，每连收 3 件再加 5 分。\n路障 -10，走空道或撞路障都会断连。\n首件在中间，车速逐渐加快。每次变道需重新按键。":"按面单首字母点击地点。A 住宅区按 A，B 商业区按 S，C 车站按 D。\n例如收件 B、寄件 C，盖有退回章时按 D。\n普通件 +10，退回件 +15，错件 -5，每连对 5 件再加 10 分。",22,Paper,Left);
            Txt(515,496,900,80,(van?"B 50   /   A 100   /   S 180":"B 80   /   A 155   /   S 220")+"     ·     低分也能继续\nB 得 1 券，A 得 1 券回 4 血，S 得 2 券回 6 血",21,Jade,Left);
            if(Btn(605,700,390,80,"准备好了","play",1))game.Queue(game.StartSide);
        }
    }
}
