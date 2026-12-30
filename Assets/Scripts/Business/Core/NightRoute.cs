using System;
using System.Linq;
using System.Collections.Generic;
namespace RainPost {
    public static class NightRoute {
        public static Run New(int seed)=>new Run{version=4,seed=seed,trip=new Journey(),rounds=new int[Journey.Floors]};
        public static bool CanStart(RunMode mode,bool cleared)=>
            mode==RunMode.Story || (mode==RunMode.Challenge && cleared);
        public static Run Start(int seed,RunMode mode,bool cleared){
            if(!CanStart(mode,cleared))
                throw new InvalidOperationException("通关剧情后才能开始挑战。");
            var r=New(seed);
            r.version=5;
            r.trip.mode=mode;
            if(cleared)r.trip.team=7;
            if(mode==RunMode.Challenge){r.trip.mapRevision=Journey.LatestMapRevision;Array.Resize(ref r.trip.path,Journey.ExtendedFloors);Array.Resize(ref r.rounds,Journey.ExtendedFloors);r.phase="Map";r.skip=true;}
            return r;
        }
        // Keep the original combat seed for a saved final battle already in progress.
        public static void ExtendChallenge(Run r){
            if(r.trip?.mode!=RunMode.Challenge||r.trip.Length!=Journey.Floors)return;
            if(r.step==Journey.Floors-1&&r.phase!="Map"&&r.phase!="Receipt")return;
            Array.Resize(ref r.trip.path,Journey.ChallengeFloors);
            Array.Resize(ref r.rounds,Journey.ChallengeFloors);
        }
        public static int Seed(Run r,int level)=>unchecked(r.seed^(level+17)*739391);
        // Insert new stops without moving nodes under existing saves.
        static int BaseFloor(int level)=>level-(level>4?1:0)-(level>12?1:0)-(level>16?1:0);
        public static int Width(Run r,int level){
            if(r.trip.Planned)return ChallengeMap.Width(r,level);
            if(r.trip.mode==RunMode.Story)return StoryRoute.Width(level);
            if(r.trip.Extended){
                if(level==4||level==11||level==16)return 1;
                if(level==12)return 2;
                level=BaseFloor(level);
            }
            return level>=Journey.Floors-1?1:level==0?(r.trip.mode==RunMode.Challenge?1:3):3+new Random(Seed(r,level)).Next(3);
        }
        public static bool Edge(Run r,int level,int from,int to){
            if(level==0)return true;
            int a=Width(r,level-1),b=Width(r,level);
            if(from<0||from>=a||to<0||to>=b)return false;
            if(r.trip.LostRoute)return ChallengeMap.Linked(r,level,a,b,from,to);
            if(r.trip.Planned)return ChallengeMap.Edge(a,b,from,to);
            if(a==1||b==1)return true;
            // Map the wider row onto the narrower row monotonically, covering both.
            // One diagonal across a boundary creates a fork without crossing lanes.
            int n=Math.Max(a,b),m=Math.Min(a,b);
            int u=a>=b?from:to,v=a>=b?to:from;
            var rng=new Random(Seed(r,level)^0x50f17);
            int bias=rng.Next(n-1);
            int Lane(int i)=>(i*(m-1)+bias)/(n-1);
            if(v==Lane(u))return true;
            int boundary=rng.Next(m-1);
            if(rng.Next(2)==0)
                return u+1<n&&Lane(u)==boundary&&Lane(u+1)==boundary+1&&v==boundary+1;
            return u>0&&Lane(u)==boundary+1&&Lane(u-1)==boundary&&v==boundary;
        }
        public static bool Open(Run r,int col)=>r.phase=="Map"&&col>=0&&col<Width(r,r.step)&&
            // Older challenge saves can still hold first-floor columns 1 or 2.
            (r.step==0||Edge(r,r.step,r.step==1&&r.trip.mode==RunMode.Challenge?0:r.trip.path[r.step-1],col));
        public static Stop Kind(Run r,int level,int col){
            if(r.trip.Planned)return ChallengeMap.Kind(r,level,col);
            if(r.trip.mode==RunMode.Story)return StoryRoute.Node(level,col).stop;
            if(level==r.trip.Length-1)return Stop.Boss;
            int w=Width(r,level);
            if(r.trip.Extended){
                if(level==4)return Stop.Apartment;
                if(level==11)return Stop.Phone;
                if(level==12)return col==0?Stop.Elite:Stop.Warehouse;
                if(level==16)return Stop.Tower;
                level=BaseFloor(level);
            }
            if(level==Journey.Floors-1)return Stop.Phone;
            var rng=new Random(Seed(r,level));
            int slot=(col+rng.Next(w))%w;
            if(level==Journey.Floors-2)return slot%2==0?Stop.Phone:Stop.Gift;
            if(level==0)return Stop.Battle;
            if(slot==0){
                if(level==5||level==10)return r.trip.mode==RunMode.Legacy?Stop.Friend:
                    level==5?Stop.Battle:Stop.Elite;
                if(level==3||level==8||level==12)return Stop.Shop;
                if(level==6||level==11)return Stop.Phone;
                return Stop.Game;
            }
            if(slot==1&&level%3==1)return Stop.Gift;
            if(slot==2&&level%3==2)return Stop.Game;
            if(level<3)return Stop.Battle;
            int n=new Random(Seed(r,level)+col*7919).Next(100);
            return n<10?Stop.Game:n<24?Stop.Event:n<30?Stop.Phone:n<36?Stop.Gift:
                level>=6&&level%3!=2&&n<36+(level>=11?45:20)?Stop.Elite:Stop.Battle;
        }
        public static int Enemy(Run r,int level,int col){
            if(r.trip.mode==RunMode.Story)return StoryRoute.Node(level,col).enemy;
            // The courier gate uses a different enemy pool from the following patrol.
            if(r.trip.Branching&&level==4&&Kind(r,level,col)==Stop.Battle)return 1;
            if(r.trip.Planned&&(level==5||Kind(r,level,col)==Stop.Elite||level==1&&Kind(r,level,col)==Stop.Battle))
                return ChallengeMap.Enemy(r,level,col);
            var rng=new Random(Seed(r,level)+col*317);
            switch(Kind(r,level,col)){
                case Stop.Warehouse:return 10;
                case Stop.Tower:return 11;
                case Stop.Boss:return r.trip.Sealed?Journey.Postmaster:8;
                case Stop.Friend:return level==5?0:2;
                case Stop.Elite:if(r.trip.Extended&&level==12)return StoryRoute.Mirror;return r.trip.mode==RunMode.Challenge&&rng.Next(3)==0?StoryRoute.Mirror:rng.Next(6,8);
                default:return level>=3&&rng.Next(4)==0?1:rng.Next(3,6);
            }
        }
        public static Run Enter(Run current,int col){
            if(!Open(current,col))return null;
            var r=current.Copy();var j=r.trip;
            j.path[r.step]=col;j.stop=Kind(r,r.step,col);
            if(PatrolElite(r))r.shield+=PatrolShield;
            j.latePatrol=j.Rebalanced&&r.step>=10&&j.stop==Stop.Battle;
            j.sold=j.revisionShop=j.earned=0;j.herbsSold=false;
            if(j.stop==Stop.Shop)Market.Restock(r);
            j.enemy=Enemy(r,r.step,col);
            var rng=new Random(Seed(r,r.step)+col);
            j.variant=rng.Next(3);
            r.ev=rng.Next(Catalog.Events.Count);
            if(j.stop==Stop.Event&&rng.Next(2)==1)j.variant=3;
            // A bounty paid after the last fight cannot fund the run.
            if(j.PatrolFork&&j.stop==Stop.Event&&r.step>=17&&(j.variant==2||r.step==18&&j.variant==0))j.variant=3;
            if(j.stop==Stop.Game){
                var games=MiniGameManager.Routes.Where(x=>x!=r.route).ToArray();
                if(games.Length>0)r.route=games[rng.Next(games.Length)];
                if(j.mode==RunMode.Story)r.route=r.step==2?"Sort":"Van";
            }
            r.phase="Inside";return r;
        }
        public static void Advance(Run r){r.step++;r.phase="Map";}
        public static View Screen(Stop s){
            switch(s){
                case Stop.Game:return View.SideRules;
                case Stop.Booth:case Stop.Fog:case Stop.Library:case Stop.Mailbox:case Stop.BlackMarket:
                case Stop.Shop:case Stop.Phone:case Stop.Event:case Stop.Gift:case Stop.Apartment:return View.Station;
                default:return View.Fight;
            }
        }
        public static void Payout(Run r,int amount){r.trip.earned=amount;r.trip.money+=amount;}
        public static void Recover(Run r,int amount)=>r.hp=Math.Min(r.trip.max,r.hp+amount);
        public const int PatrolShield=6,PatrolHeal=8;
        public static bool PatrolElite(Run r)=>r.trip.PatrolFork&&r.step==5&&r.trip.stop==Stop.Elite;
        public static void Win(Run r,Combat f){
            var j=r.trip;
            if(j.stop==Stop.Friend)j.team|=f.Enemy==0?2:4;
            var rng=new Random(Seed(r,r.step));
            Payout(r,(j.stop==Stop.Warehouse?65:j.stop==Stop.Tower?45:j.stop==Stop.Elite?rng.Next(35,51):j.stop==Stop.Friend?30:rng.Next(15,26))+(j.charms.Contains(9)?5:0)+j.bonus);
            if(j.stop==Stop.Warehouse)j.warehouseKey=true;
            if(j.Rebalanced&&j.stop==Stop.Elite&&j.enemy==StoryRoute.Mirror)j.mirrorStamp=true;
            j.bonus=0;j.newspaper=false;
            if(PatrolElite(r)){
                r.gainedHp=Market.HealGain(r,PatrolHeal);
                Recover(r,r.gainedHp);
            }
            if(j.charms.Contains(12))Recover(r,3);
        }
    }

    public static class Market {
        public const int Herbs=-2,FlowerCharm=-3,BoostStart=10000;
        public const int HerbsPrice=20,CharmPrice=60;
        // Positive codes are items (offset by one), negative codes are cards.
        // Snapshot ownership only when rolling a shelf. A purchase must not
        // move unsold items. Old saves default to the original unfiltered roll.
        internal static void Restock(Run r){
            var j=r.trip;
            j.sold=0;
            j.ownedAtRestock=0;
            foreach(int id in j.charms)j.ownedAtRestock|=1<<(id-8);
        }
        static bool FinalPrep(Run r)=>r.trip.PatrolFork&&r.step==r.trip.Length-2;
        // Only first-turn bonuses and damage reduction can still help in the last battle.
        static bool UsefulRelic(Run r,int id)=>!FinalPrep(r)||id==8||id==10||id==11;
        static int[] PrizePool(Run r)=>Enumerable.Range(8,7).Except(r.trip.charms).Where(id=>UsefulRelic(r,id)).ToArray();
        public static int[] Stock(Run r){
            var rng=new Random(NightRoute.Seed(r,r.step)+r.trip.revisionShop*501);
            var supply=Enumerable.Range(1,8).OrderBy(i=>rng.Next()).Take(3).ToArray();
            var relics=Enumerable.Range(9,7).OrderBy(i=>rng.Next())
                .Where(i=>UsefulRelic(r,i-1)&&(r.trip.ownedAtRestock&(1<<(i-9)))==0).Take(2).ToArray();
            var cards=Catalog.Rewards.OrderBy(i=>rng.Next()).Take(5-relics.Length).Select(i=>-i);
            return supply.Concat(relics).Concat(cards).ToArray();
        }
        public static string Title(int code)=>code<0?Combat.Name(-code):NightData.Names[code-1];
        public static string Detail(int code)=>code<0?Combat.Desc(-code):NightData.Effects[code-1];
        public static int Price(Run r,int code)=>(int)Math.Ceiling((code<0?45:NightData.Prices[code-1])*(r.trip.charms.Contains(13)?.85:1));
        public static int RemovalCost(Run r,int card)=>r.trip.stop==Stop.Phone?0:Catalog.Curse(card)?40:50;
        public static bool Remove(Run r,int i,int cost){
            if(i<0||i>=r.deck.Count||r.deck.Count<=5||r.trip.money<cost)return false;
            r.trip.money-=cost;r.deck.RemoveAt(i);
            var boosted=r.trip.upgraded;
            boosted.Remove(i);
            for(int n=0;n<boosted.Count;n++)if(boosted[n]>i)boosted[n]--;
            return true;
        }
        public static int HealGain(Run r,int amount)=>Math.Max(0,Math.Min(amount,r.trip.max-r.hp));
        public static int MedicinePrice(Run r,bool herbs){
            int cap=herbs?10:15;
            return ((herbs?HerbsPrice:35)*HealGain(r,cap)+cap-1)/cap;
        }
        public static bool PreferHerbs(Run r)=>!r.trip.herbsSold&&HealGain(r,15)<=10;
        public static int TicketGain(Run r)=>Math.Max(0,Math.Min(2,3-r.tickets));
        public static int RefreshPrice(Run r)=>15+r.trip.revisionShop*5;
        public static bool Buy(Run r,int slot){
            var j=r.trip;
            if(slot==Herbs){
                int fee=MedicinePrice(r,true);
                if(j.herbsSold||j.money<fee||fee==0)return false;
                j.money-=fee;j.herbsSold=true;NightRoute.Recover(r,10);return true;
            }
            if(slot==FlowerCharm){
                if(j.flowerCharm||j.money<CharmPrice)return false;
                j.money-=CharmPrice;j.flowerCharm=true;return true;
            }
            if(slot==8){
                int fee=RefreshPrice(r);
                if(j.money<fee)return false;
                j.money-=fee;j.revisionShop++;Restock(r);return true;
            }
            if(slot==9){
                int fee=MedicinePrice(r,false);
                if(PreferHerbs(r)||j.money<fee||fee==0)return false;
                j.money-=fee;NightRoute.Recover(r,15);return true;
            }
            if(slot>=10){
                int i=slot-10;
                return i<r.deck.Count&&Remove(r,i,RemovalCost(r,r.deck[i]));
            }
            if(slot<0||(j.sold&(1<<slot))!=0)return false;
            int code=Stock(r)[slot],price=Price(r,code);
            if(j.money<price)return false;
            if(code<0)r.deck.Add(-code);
            else if(code<=8){
                if(j.items.Count>=3)return false;
                j.items.Add(code-1);
            }else{
                if(j.charms.Contains(code-1))return false;
                j.charms.Add(code-1);
            }
            j.money-=price;j.sold|=1<<slot;return true;
        }
        public static int RestHp(Run r)=>(int)Math.Ceiling(r.trip.max*.30)+(r.trip.charms.Contains(14)?10:0);
        public static string[] Options(Run r){
            var j=r.trip;
            string prize=PrizePool(r).Length==0?"随机奖励牌":"随机未拥有的遗物";
            if(j.stop==Stop.Gift)return new[]{FinalPrep(r)?"终战首轮多抽 1 张牌":"星邮币 +"+(40+10*j.variant),"生命上限及生命 +5",
                j.variant==0?(r.hp>=j.max?"生命已满":"恢复 "+HealGain(r,10)+" 点生命"):
                j.variant==1?(r.tickets>=3?"查验券已满":"查验券 +"+TicketGain(r)):prize};
            if(j.variant==0)return new[]{"打开包裹    星邮币 +80，获得诅咒","消耗一张查验券    星邮币 +35","绕开包裹"};
            if(j.variant==1)return new[]{"支付 50 星邮币    "+prize,"获得诅咒    "+prize,"离开"};
            return new[]{"下一战对手生命 +20%    胜利额外获得 60 星邮币","放弃订单"};
        }
        public static string Blocked(Run r,int slot){
            var j=r.trip;
            if(j.stop==Stop.Gift&&slot==2){
                if(j.variant==0&&HealGain(r,10)==0)return "生命已满";
                if(j.variant==1&&TicketGain(r)==0)return "查验券已满";
            }
            if(j.stop==Stop.Event){
                if(j.variant==0&&slot==1&&r.tickets==0)return "缺少查验券";
                if(j.variant==1&&slot==0&&j.money<50)return "星邮币不足";
                if(j.variant==2&&slot==0&&j.bonus!=0)return "已有加急订单";
            }
            if(j.stop==Stop.Phone){
                if(slot==0&&HealGain(r,RestHp(r))==0)return "生命已满";
                if(slot==2&&TicketGain(r)==0)return "查验券已满";
            }
            return null;
        }
        public const int NightShield=-4,NightDraw=-5,NightClean=-6,NightPrice=60;
        public static bool LastCafe(Run r)=>r.trip.Rebalanced&&r.step==r.trip.Length-2&&r.trip.stop==Stop.Phone;
        public static int CurseSlot(Run r)=>r.deck.FindIndex(id=>Catalog.Curse(id));
        static bool Order(Run r,int slot){
            var j=r.trip;
            if(!LastCafe(r)||j.sold!=0||j.money<NightPrice)return false;
            if(slot==NightShield)r.shield+=6;
            else if(slot==NightDraw)r.draw++;
            else if(slot!=NightClean||!Remove(r,CurseSlot(r),0))return false;
            j.sold=1;j.money-=NightPrice;
            return true;
        }
        public static bool Act(Run r,int slot){
            var j=r.trip;
            if(r.phase!="Inside"||NightRoute.Screen(j.stop)!=View.Station)return false;
            if(j.stop==Stop.Apartment)return false;
            if(j.stop==Stop.Phone&&slot< -1)return Order(r,slot);
            if(slot==-1){NightRoute.Advance(r);return true;}
            if(j.stop>=Stop.Booth)return Detours.Act(r,slot);
            if(j.stop==Stop.Shop)return Buy(r,slot);
            if(Blocked(r,slot)!=null)return false;
            var rng=new Random(NightRoute.Seed(r,r.step));
            void Prize(){
                var pool=PrizePool(r);
                if(pool.Length>0)j.charms.Add(pool[rng.Next(pool.Length)]);
                else r.deck.Add(Catalog.Rewards.OrderBy(x=>rng.Next()).First());
            }
            if(slot>=BoostStart&&j.stop==Stop.Phone){
                int index=slot-BoostStart;
                if(index>=r.deck.Count||!Catalog.CanBoost(r.deck[index])||j.upgraded.Contains(index))return false;
                j.upgraded.Add(index);
            }else if(slot==3&&j.stop==Stop.Phone){
                if(j.newspaper)return false;
                j.newspaper=true;
            }else if(slot==4&&j.stop==Stop.Phone){
                if(j.oldLetter)return false;
                j.oldLetter=true;NightRoute.Recover(r,5);
            }else if(slot>=10&&j.stop==Stop.Phone){
                if(!Remove(r,slot-10,0))return false;
            }else if(j.stop==Stop.Phone){
                if(slot==0)NightRoute.Recover(r,RestHp(r));
                else if(slot==2)r.tickets=Math.Min(3,r.tickets+2);
                else return false;
            }else if(slot<0||slot>=Options(r).Length)return false;
            else if(j.stop==Stop.Gift){
                if(slot==0&&FinalPrep(r))r.draw++;
                else if(slot==0)NightRoute.Payout(r,40+10*j.variant);
                else if(slot==1){j.max+=5;r.hp+=5;}
                else if(j.variant==0)NightRoute.Recover(r,10);
                else if(j.variant==1)r.tickets=Math.Min(3,r.tickets+2);
                else Prize();
            }else if(j.variant==0){
                if(slot==0){NightRoute.Payout(r,80);r.deck.Add(rng.Next(21,26));}
                if(slot==1){r.tickets--;NightRoute.Payout(r,35);}
            }else if(j.variant==1&&slot<2){
                if(slot==0)j.money-=50;
                else r.deck.Add(rng.Next(21,26));
                Prize();
            }else if(j.variant==2&&slot==0)j.bonus=60;
            NightRoute.Advance(r);return true;
        }
    }
}
