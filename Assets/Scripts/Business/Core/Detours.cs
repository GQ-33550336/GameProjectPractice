using System;
using System.Linq;

namespace RainPost {
    public static class Detours {
        static Random Roll(Run r)=>new Random(NightRoute.Seed(r,r.step)^0x76459);
        public static int[] Relics(Run r){
            var ids=r.trip.PatrolFork&&r.trip.stop==Stop.BlackMarket
                ?new[]{11,8,12,10,14,13,9}:new[]{11,8,12,10,9,13,14};
            return ids.Except(r.trip.charms).Take(3).ToArray();
        }
        public static int Exchange(Run r){
            var cards=Catalog.Rewards.Where(Catalog.CanBoost).ToArray();
            return cards[Roll(r).Next(cards.Length)];
        }
        public static int Answer(Run r)=>Roll(r).Next(3);
        public static int Excluded(Run r)=>(Answer(r)+1+r.trip.variant%2)%3;
        static readonly string[] Streets={"月见巷","海鸥街","青石路","灯塔街","白桦巷"};
        public static string Clue(Run r){
            int n=NightRoute.Seed(r,81)&127;
            return Streets[n%5]+"    /    "+(n%2==0?"双号":"单号")+"    /    "+(n%3==0?"蓝灯":"暖灯");
        }
        public static string Address(Run r,int slot){
            int n=NightRoute.Seed(r,81)&127;
            int error=(slot-Answer(r)+3)%3;
            int mismatch=error==0?-1:(error+n)%3;
            return Streets[(n+(mismatch==0?1:0))%5]+"  "+(12+n%20+slot*4+(mismatch==1?1:0))+" 号  "+((n%3==0)^(mismatch==2)?"蓝灯":"暖灯");
        }
        public static int RelicPrize(Run r){
            var pool=Relics(r);
            return pool.Length==0?-1:pool[new Random(NightRoute.Seed(r,91)).Next(pool.Length)];
        }
        public static void Prize(Run r){
            int id=RelicPrize(r);
            if(id<0)r.deck.Add(Exchange(r));
            else r.trip.charms.Add(id);
        }
        static bool Ambush(Run r){
            r.trip.stop=Stop.Battle;
            if(r.step==1)r.trip.enemy=3+(NightRoute.Enemy(r,0,0)-3+1)%3;
            return true;
        }
        public static bool Act(Run r,int slot){
            var j=r.trip;
            switch(j.stop){
                case Stop.Booth:
                    if(slot==0){
                        if(Roll(r).Next(2)==0)return Ambush(r);
                        Prize(r);
                    }else if(slot==1&&j.money>=10&&!j.newspaper){
                        j.money-=10;j.newspaper=true;
                    }else return false;
                    break;
                case Stop.Fog:
                    if(slot==3&&r.tickets>0&&j.sold==0){
                        r.tickets--;j.sold=1;return true;
                    }
                    if(slot<0||slot>2||j.sold!=0&&slot==Excluded(r))return false;
                    if(slot!=Answer(r))return Ambush(r);
                    NightRoute.Payout(r,45);
                    break;
                case Stop.Mailbox:
                    if(slot<0||slot>=r.deck.Count)return false;
                    int card=Exchange(r);
                    if(r.deck[slot]==card&&j.upgraded.Contains(slot))return false;
                    r.deck[slot]=card;
                    if(!j.upgraded.Contains(slot))j.upgraded.Add(slot);
                    break;
                case Stop.BlackMarket:
                    var pool=Relics(r);
                    if(slot<0||slot>=pool.Length||r.hp<=8)return false;
                    r.hp-=8;j.charms.Add(pool[slot]);
                    break;
                default:return false;
            }
            NightRoute.Advance(r);return true;
        }
    }

    public sealed class ArchiveQuiz {
        static readonly string[] Letters={"蓝色信封","烫金请柬","海岸明信片","银边家书","猫爪便笺","红蜡密信"};
        static readonly string[] Homes={"月见巷 17 号","白塔路 2 号","星川街 61 号","南岸路 8 号","旧港街 39 号","雨声巷 12 号"};
        static readonly string[] People={"小满","初夏","冬野","阿澄","晚晴","安禾"};
        readonly string[] letters,homes;
        readonly int[] order;
        public readonly int Seed;
        public int Round{get;private set;}
        public int Score{get;private set;}
        public float Seconds{get;private set;}=12;
        public bool Started{get;private set;}
        public bool Finished=>Round==3;
        public ArchiveQuiz(int seed){
            Seed=seed;
            var rng=new Random(seed);
            letters=Letters.OrderBy(x=>rng.Next()).Take(3).ToArray();
            var names=People.OrderBy(x=>rng.Next()).Take(3).ToArray();
            homes=Homes.OrderBy(x=>rng.Next()).Take(3).Select((x,i)=>names[i]+"    "+x).ToArray();
            order=Enumerable.Range(0,3).OrderBy(x=>rng.Next()).ToArray();
        }
        public string Letter(int i)=>letters[i];
        public string Recipient(int i)=>homes[i];
        public int Target=>order[Round];
        public void Start()=>Started=true;
        public void Tick(float dt){if(Started)Seconds=Math.Max(0,Seconds-Math.Max(0,dt));}
        public void Match(int slot){
            if(!Started||Seconds>0||Finished||slot<0||slot>=3)return;
            if(slot==Target)Score++;
            Round++;
        }
        public bool Collect(Run r){
            if(!Finished||r.phase!="Inside"||r.trip.stop!=Stop.Library||Seed!=NightRoute.Seed(r,r.step))return false;
            NightRoute.Payout(r,10*Score);
            if(Score==3)Detours.Prize(r);
            else if(Score==2)r.deck.Add(Detours.Exchange(r));
            NightRoute.Advance(r);return true;
        }
    }
    public sealed partial class GameManager {
        public void FileLetters(ArchiveQuiz quiz){
            var r=run.Copy();
            if(view!=View.Station||!quiz.Collect(r))return;
            Commit(r);Sfx("bonus");
        }
    }
}