using System;
namespace RainPost
{
    public static class MapManager
    {
        public static int Enemy(int step) => step == 0 ? 0 : step == 3 ? 1 : 2;
        public static Run Enter(Run current, int preview)
        {
            var next = current.Copy();
            next.phase = "Inside";
            if (next.step == 2 && !next.Flower) next.route = preview == 3 ? "Van" : "Sort";
            return next;
        }

        public static Run Receipt(Run current, IMiniGame side)
        {
            var r = current.Copy();
            r.grade=side.Grade;r.score=side.Score;r.stats=side.Stats;r.phase="Receipt";if(r.trip==null)r.step=3;else{r.step++;NightRoute.Payout(r,r.grade=="S"?40:r.grade=="A"?30:r.grade=="B"?20:10);}
            r.gainedHp=Math.Min((r.trip?.max??50)-r.hp,r.grade=="S"?6:r.grade=="A"?4:0);
            r.gainedTickets=Math.Min(3-r.tickets,r.grade=="S"?2:r.grade=="C"?0:1);
            r.hp+=r.gainedHp;r.tickets+=r.gainedTickets;
            return r;
        }
    }

}
