using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class RewardPanel : BasePanel
    {
        public RewardPanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            bool gift=game.view==View.Relic;
            var j=game.run.trip;
            if(j!=null&&!gift){
                bool joined=j.stop==Stop.Friend&&(j.mode==RunMode.Legacy||!game.ChallengeUnlocked);
                pages.Heading(joined?NightData.Partners[j.enemy==0?1:2]+" 加入队伍":"投递成功",
                    "星邮币 +"+j.earned+"    /    选择一张牌或跳过"+(joined?"    ·    地图中可切换同行伙伴":""));
            }else pages.Heading(gift?"末班车的赠礼":"投递成功","选择一件带往下一站   /   "+(gift?"道具立即装备":"卡牌加入本局牌组，也可以跳过"));
            for(int i=0;i<3;i++){
                float x=160+i*440;bool sel=game.choice==i;int id=gift?i+1:game.run.offers[i];
                float height=gift?400:444;
                Sheet(x,225,390,height);
                Border(x,225,390,height,sel?Gold:Hover(x,225,390,height)?Jade:Muted,16,sel?5:1);
                if(gift){
                    Obj(Catalog.Relics[id].art,x+115,259,160);
                    Txt(x,445,390,50,Catalog.Relics[id].title,26,Paper,Center,true);
                    Txt(x+33,495,324,100,Catalog.Relics[id].description,22,Muted);
                }else{
                    PostalCard(id,new Vector2(x+195,387),172,0,true,sel);
                    var badge=sel?Gold:Jade;
                    Box(x+27,253,66,44,badge,12);
                    Txt(x+27,253,66,44,Combat.Cost(id)+" 费",21,Night,Center,true);
                    Txt(x,538,390,43,Combat.Name(id),25,Gold,Center,true);
                    Txt(x+24,580,342,76,Combat.Desc(id),21,Paper);
                }
                if(Click(x,225,390,height)){actions.ChooseReward(i);}
            }
            if(Btn(640,707,320,73,"确认选择","check",1,game.choice>=0))game.Queue(game.TakeChoice);
            if(!gift&&Btn(1000,707,198,73,"跳过","skip")){actions.SkipReward();}
        }
    }
}
