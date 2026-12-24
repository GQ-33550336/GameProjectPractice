using System.Collections.Generic;

namespace RainPost
{
    public static class BattleManager
    {
        public static Combat Start(Run run) =>
            new Combat(run.Mirror?3:MapManager.Enemy(run.step), run.seed, run.deck, run.hp, run.tickets,
                       run.relic, run.shield, run.draw, run.ap, run.upgrade, run.cafe==3, (run.sold&16)!=0);

        public static Run Resolve(Run current, Combat fight)
        {
            var r = current.Copy();
            r.hp=fight.Hp;r.tickets=fight.Tickets;r.shield=r.ap=r.draw=0;
            if(fight.Enemy==3){
                r.mirrorRounds=fight.Turn;
                if(fight.Won){r.mirrorDone=true;r.phase="Map";}
                return r;
            }
            r.rounds[fight.Enemy]=fight.Turn;
            if(!fight.Won) return r;
            if(r.step==0&&r.expanded)r.stamps=3;
            if(r.step==4){r.phase="Letter";r.step=5;return r;}
            var random=new System.Random(unchecked(r.seed^((r.step+1)*59999)));
            var pool=new List<int>(Catalog.Rewards);
            r.offers=new int[3];
            for(int i=0;i<3;i++){int j=random.Next(pool.Count);r.offers[i]=pool[j];pool.RemoveAt(j);}
            r.phase="Choose";return r;
        }

        public static Run TakeReward(Run current, View view, int choice)
        {
            var r = current.Copy();
            if(view==View.Choose){
                if(choice>=0)r.deck.Add(r.offers[choice]);
                r.offers=new int[0];
                if(r.step==0){r.step=1;r.phase="Map";}else r.phase="Relic";
            }else{r.relic=choice+1;r.step=4;r.phase="Map";}
            return r;
        }
    }
}
