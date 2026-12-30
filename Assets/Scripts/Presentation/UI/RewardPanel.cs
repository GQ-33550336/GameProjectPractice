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
                    "星邮币 +"+j.earned+(NightRoute.PatrolElite(game.run)?"   ·   巡逻补给，生命 +"+game.run.gainedHp:j.stop==Stop.Warehouse?"   ·   获得仓库铜钥，每场战斗首轮护盾 +5":j.stop==Stop.Elite&&j.enemy==StoryRoute.Mirror&&j.mirrorStamp?"   ·   回声邮戳，每战第二轮多抽一张":"")+"    /    选择一张牌或跳过"+(joined?"    ·    地图中可切换同行伙伴":""));
            }else pages.Heading(gift?"末班车的赠礼":"投递成功",gift?"悬停查看遗物效果，点击选中，确认后装备":"选择一件带往下一站   /   卡牌加入本局牌组，也可以跳过");
            for(int i=0;i<3;i++){
                float x=160+i*440;bool sel=game.choice==i;int id=gift?i+1:game.run.offers[i];
                float height=gift?400:444;
                Sheet(x,225,390,height);
                bool hot=Hover(x,225,390,height);
                Border(x,225,390,height,sel?Gold:hot?Jade:Muted,16,sel?5:gift&&hot?3:1);
                if(gift){
                    Obj(Catalog.Relics[id].art,x+115,273,160);
                    Txt(x,445,390,50,Catalog.Relics[id].title,26,sel?Gold:Paper,Center,true);
                    if(hot||sel){
                        var accent=sel?Gold:Jade;
                        Box(x+18,503,354,100,Fade(accent,.10f),10);
                        Txt(x+30,503,330,100,Catalog.Relics[id].description,22,accent);
                    }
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
