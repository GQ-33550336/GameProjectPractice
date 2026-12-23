using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class RewardPanel : BasePanel
    {
        public RewardPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            bool gift=game.view==View.Relic;
            pages.Heading(gift?"末班车的赠礼":"投递成功","选择一件带往下一站   /   "+(gift?"道具立即装备":"卡牌加入本局牌组，也可以跳过"));
            for(int i=0;i<3;i++){
                float x=160+i*440;bool sel=game.choice==i;int id=gift?i+1:game.run.offers[i];
                Sheet(x,225,390,400);
                Border(x,225,390,400,sel?Gold:Hover(x,225,390,400)?Jade:Muted,16,sel?5:1);
                if(gift)Obj(Catalog.Relics[id].art,x+115,259,160);
                else Photo("Cards/"+id,x+120,265,150,150,Gold);
                Txt(x,445,390,50,gift?Catalog.Relics[id].title:Combat.Name(id)+"   /   "+Combat.Cost(id)+" 费",26,Paper,Center,true);
                Txt(x+33,495,324,100,gift?Catalog.Relics[id].description:Combat.Desc(id),22,Muted);
                if(Click(x,225,390,400)){actions.ChooseReward(i);}
            }
            if(Btn(640,707,320,73,"确认选择","check",1,game.choice>=0))game.Queue(game.TakeChoice);
            if(!gift&&Btn(1000,707,198,73,"跳过","skip")){actions.SkipReward();}
        }
    }
}
