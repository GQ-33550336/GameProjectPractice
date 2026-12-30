using System.Collections.Generic;

namespace RainPost
{
    public static class BattleManager
    {
        public static Combat Start(Run run) =>
            run.trip!=null?new Combat(run.trip.enemy,NightRoute.Seed(run,run.step),run.deck,run.hp,run.tickets,run.relic,run.shield,run.draw,run.ap,run.trip):
            new Combat(MapManager.Enemy(run.step), run.seed, run.deck, run.hp, run.tickets,
                       run.relic, run.shield, run.draw, run.ap);

        public static Run Resolve(Run current, Combat fight)
        {
            var r = current.Copy();
            r.hp=fight.Hp;r.tickets=fight.Tickets;r.shield=r.ap=r.draw=0;
            if(r.trip!=null)r.trip=fight.Trip.Copy();
            r.rounds[r.trip!=null?r.step:fight.Enemy]=fight.Turn;
            if(!fight.Won) return r;
            if(r.trip!=null){
                NightRoute.Win(r,fight);
                if(r.trip.stop==Stop.Boss){r.phase="Letter";return r;}
            }else if(r.step==4){r.phase="Letter";r.step=5;return r;}
            var random=new System.Random(unchecked(r.seed^((r.step+1)*59999)));
            var pool=new List<int>(Catalog.Rewards);
            r.offers=new int[3];
            for(int i=0;i<3;i++){int j=random.Next(pool.Count);r.offers[i]=pool[j];pool.RemoveAt(j);}
            if(r.trip?.stop==Stop.Warehouse&&!System.Array.Exists(r.offers,id=>id>=26&&id<=30))
                r.offers[0]=random.Next(26,31);
            r.phase="Choose";return r;
        }

        public static Run TakeReward(Run current, View view, int choice)
        {
            var r = current.Copy();
            if(view==View.Choose){
                if(choice>=0)r.deck.Add(r.offers[choice]);
                r.offers=new int[0];
                if(r.trip!=null){
                    if((r.trip.stop==Stop.Elite||r.trip.stop==Stop.Warehouse)&&r.relic==0)r.phase="Relic";
                    else NightRoute.Advance(r);
                }else if(r.step==0){r.step=1;r.phase="Map";}else r.phase="Relic";
            }else{r.relic=choice+1;if(r.trip!=null)NightRoute.Advance(r);else r.step=4;r.phase="Map";}
            return r;
        }
    }
}
