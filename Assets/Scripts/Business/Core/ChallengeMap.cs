using static RainPost.Stop;

namespace RainPost {
    // New journeys only. Keep the older procedural layouts reproducible on resume.
    internal static class ChallengeMap {
        static readonly Stop[][] Rows={
            new[]{Battle},
            new[]{Battle,Event,Gift},
            new[]{Gift,Game},
            new[]{Shop},
            new[]{Apartment},
            new[]{Battle,Battle,Battle},
            new[]{Game,Event},
            new[]{Elite,Phone,Shop},
            new[]{Battle,Event},
            new[]{Gift,Shop,Game},
            new[]{Battle,Elite},
            new[]{Phone},
            new[]{Elite,Warehouse},
            new[]{Game,Shop,Gift},
            new[]{Battle,Elite},
            new[]{Event,Phone,Shop},
            new[]{Tower},
            new[]{Gift,Shop,Game},
            new[]{Phone},
            new[]{Boss}
        };
        static readonly Stop[] LongStreet={Gift,Shop,Game,Shop};
        static readonly Stop[] LateStreet={Shop,Event,Game};
        // Stable, allocation-free picks. Adjacent seeds should yield different plans.
        static int Pick(Run run,int key,int count){
            uint x=unchecked((uint)NightRoute.Seed(run,key));
            x^=x>>16;x=unchecked(x*0x7feb352dU);x^=x>>15;
            return (int)(x%(uint)count);
        }
        // Each array is a distinct pool for a single row. Row choices depend only on the save seed.
        static readonly Stop[][][] Streets={
            new[]{Rows[0]},
            new[]{new[]{Battle,Booth,Gift},new[]{Booth,Battle},new[]{Battle,Gift,Booth,Phone}},
            new[]{new[]{Game,Event}},
            new[]{Rows[3],new[]{Shop,Gift}},
            new[]{Rows[4],new[]{Apartment,Event}},
            new[]{new[]{Battle,Shop,Gift},new[]{Battle,Gift},new[]{Shop,Battle}},
            new[]{new[]{Library,Game},new[]{Event,Library,Game}},
            new[]{Rows[7]},
            new[]{new[]{Battle,Fog}},
            new[]{new[]{Gift,Shop,Mailbox},new[]{Gift,Shop,Mailbox,Game}},
            new[]{Rows[10],new[]{Battle,Event,Elite}},
            new[]{Rows[11]},new[]{Rows[12]},
            new[]{Rows[13],new[]{Gift,Game,Event,Shop},new[]{Shop,Event}},
            new[]{Rows[14]},
            new[]{new[]{Shop,BlackMarket,Phone},new[]{Event,BlackMarket,Shop},new[]{Phone,BlackMarket}},
            new[]{Rows[16]},
            new[]{Rows[17],LateStreet,new[]{Event,Gift},new[]{Game,Shop,Gift,Event}},
            new[]{Rows[18]},new[]{Rows[19]}
        };
        static readonly Stop[] EarlyFork={Game,Event,Phone};
        // Two lanes meet at the middle of each three-way fork, without a forced stop.
        static readonly Stop[] ApartmentFork={Apartment,Event,Battle};
        static readonly Stop[][] RestForks={
            new[]{Shop,Phone,Game},new[]{Gift,Phone,Event},new[]{Event,Phone,Shop}
        };
        // Both elite exits reach a shared middle lane, then either approach to the black market.
        static readonly Stop[][] AfterElite={
            Rows[13],LateStreet,new[]{Event,Game,Gift},new[]{Shop,Gift,Event}
        };
        // Pair the last two rows so every lane can reach the cafe or a different service.
        static readonly Stop[][] AfterTower={
            new[]{Game,Event},new[]{Shop,Event},new[]{Gift,Game},new[]{Gift,Event}
        };
        static readonly Stop[][] BeforeBoss={
            new[]{Shop,Phone,Gift},new[]{Game,Phone,Gift},new[]{Shop,Phone,Event},new[]{Shop,Phone,Game}
        };
        static Stop[] Row(Run r,int floor){
            if(r.trip.Branching){
                switch(floor){
                    case 3:return Streets[3][1];
                    case 4:return ApartmentFork;
                    case 5:return r.trip.PatrolFork||Pick(r,330,3)==0?Rows[10]:Streets[5][1+Pick(r,125,2)];
                    case 11:return RestForks[Pick(r,332,RestForks.Length)];
                    case 13:return AfterElite[Pick(r,335,AfterElite.Length)];
                    case 17:return AfterTower[Pick(r,333,AfterTower.Length)];
                    case 18:return BeforeBoss[Pick(r,333,AfterTower.Length)];
                }
            }
            if(r.trip.LostRoute){
                if(r.trip.Rebalanced){
                    if(floor==2&&Row(r,1).Length<=3)return EarlyFork;
                    if(floor==5&&Pick(r,330,3)==0)return Rows[10];
                    if(floor==10)return Rows[10];
                    if(floor==13&&Pick(r,331,2)==0)return Streets[13][2];
                }
                // Rejoin both lanes once before the library, so taking the booth
                // never locks a player out of the remaining four letters.
                if(floor==4&&Row(r,3).Length>1)return Rows[4];
                var choices=Streets[floor];
                return choices[Pick(r,120+floor,choices.Length)];
            }
            if(floor==9&&Pick(r,60,2)==1)return LongStreet;
            if(floor==17&&Pick(r,61,2)==1)return LateStreet;
            return Rows[floor];
        }
        public static int Width(Run r,int level)=>Row(r,level).Length;
        public static Stop Kind(Run r,int level,int column){
            var row=Row(r,level);
            // The first fork is mirrored as a unit to avoid back-to-back gifts.
            if(row.Length==1||(!r.trip.Branching&&(level==12||level==4||level==3)))return row[column];
            if(r.trip.Branching&&level==4)column=(column+Pick(r,334,row.Length))%row.Length;
            int key=level==2?1:level;
            // Mirror floors 9 and 10 together so the fog and mailbox share a lane
            // on both three- and four-stop streets. Preserve old saves' orientation.
            if(level==9&&r.trip.mapRevision>=3)key=8;
            if(Pick(r,key,2)!=0)column=row.Length-1-column;
            if(level==17)column=(column+Pick(r,62,row.Length))%row.Length;
            if(r.trip.LostRoute){
                if(level==1||level==5||level==7||level==13||level==17)
                    column=(column+Pick(r,180+level,row.Length))%row.Length;
                return row[column];
            }
            Stop kind=row[column];
            if(r.trip.HasDetours){
                if(level==1&&kind==Event)return Booth;
                if(level==6&&kind==Event)return Library;
                if(level==8&&kind==Event)return Fog;
                if(level==9&&kind==Game)return Mailbox;
                if(level==9&&row==LongStreet&&column==3)return Game;
                if(level==13&&kind==Gift&&Row(r,17)!=LateStreet)return Event;
                if(level==15&&kind==Event)return BlackMarket;
            }
            return kind;
        }
        public static bool Linked(Run r,int level,int a,int b,int from,int to){
            if(a==1||b==1)return true;
            if(r.trip.PatrolFork){
                // The outer lane offers an optional elite. Every approach keeps a normal fight.
                if(level==5)return Kind(r,level,to)==Battle||from==to*(a-1);
                // Both exits can continue the letter quest, even on a two-stop library row.
                if(level==6&&b==2)return from==to||Kind(r,level,to)==Library;
            }
            if(level==9)return Edge(a,b,from,to);
            // Overlap adjacent lanes, then join one pair at each shared boundary.
            int left=from*b,right=(from+1)*b,lo=to*a,hi=(to+1)*a;
            if(left<hi&&lo<right)return true;
            if(right==lo||left==hi){
                int boundary=right==lo?right:left;
                return (right==lo)==(Pick(r,240+level*17+boundary,2)==0);
            }
            return false;
        }
        public static bool Edge(int a,int b,int from,int to){
            // Each inner lane bridges adjacent outer lanes. All edges are monotone.
            if(a==1||b==1)return true;
            int wide=a>b?from:to,narrow=a>b?to:from;
            if(a+b==5)return wide==narrow||wide==narrow+1;
            return wide/2==narrow;
        }
        public static int Enemy(Run r,int level,int col){
            if(level==5&&(!r.trip.Rebalanced||Kind(r,level,col)!=Elite))return 3+(col+Pick(r,50,3))%3;
            if(level==1)return 3+(NightRoute.Enemy(r,0,0)-3+1+Pick(r,51,2))%3;
            // Reserve the mirror encounter for the explicit fork on floor 13.
            if(level==12)return StoryRoute.Mirror;
            // If the player skipped the eighth-floor elite, alternate with the sixth instead.
            bool alternate=level==10||level==5;
            if(r.trip.PatrolFork&&level==10&&r.step>=10&&
               Kind(r,5,r.trip.path[5])==Elite&&Kind(r,7,r.trip.path[7])!=Elite)
                alternate=false;
            return 6+((Pick(r,52,2)+(alternate?1:0))%2);
        }
    }
}
