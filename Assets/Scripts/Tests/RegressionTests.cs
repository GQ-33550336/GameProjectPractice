#if UNITY_EDITOR || RAINPOST_TESTS
using System;
using System.Linq;
using System.IO;
using UnityEngine;

namespace RainPost
{
    public static class RegressionTests
    {
        static void Check(bool result, string label)
        {
            if (!result) throw new InvalidOperationException(label);
        }

        static int Lane(Run map,int floor,Stop kind)=>
            Enumerable.Range(0,NightRoute.Width(map,floor)).Single(i=>NightRoute.Kind(map,floor,i)==kind);

        static void CheckNightBalance(){
            for(int seed=0;seed<128;seed++){
                var r=NightRoute.Start(seed,RunMode.Challenge,true);
                r.step=7;r.trip.letters=3;
                int fog=Enumerable.Range(0,2).Single(c=>NightRoute.Kind(r,8,c)==Stop.Fog);
                for(int c=0;c<NightRoute.Width(r,7);c++)
                    Check(LostLetters.Risk(r,c)==(NightRoute.Edge(r,8,c,fog)?-1:2),"fog warning");
                r.step=8;
                Check(LostLetters.Risk(r,fog)==-1&&LostLetters.Risk(r,1-fog)==2,"letter fork warning");
                r.trip.letters=1;
                Check(LostLetters.Risk(r,1-fog)==-1,"no stale warning");
                r.trip.mapRevision=5;
                Check(!r.trip.Branching&&NightRoute.Width(r,11)==1&&NightRoute.Width(r,18)==1&&NightRoute.Kind(r,12,1)==Stop.Warehouse,"v5 preserved");
                r.trip.mapRevision=4;
                Check(r.trip.LostRoute&&!r.trip.Rebalanced&&NightRoute.Width(r,2)==2,"v4 preserved");
            }
            var map=NightRoute.Start(81,RunMode.Challenge,true);
            map.step=18;
            var cafe=NightRoute.Enter(map,Lane(map,18,Stop.Phone));
            cafe.trip.money=59;
            Check(!Market.Act(cafe,Market.NightDraw)&&cafe.draw==0,"no credit");
            cafe.trip.money=120;
            Check(!Market.Act(cafe,Market.NightClean),"no curse");
            var clean=cafe.Copy();clean.deck.Insert(0,21);clean.trip.upgraded.Add(1);
            Check(Market.Act(clean,Market.NightClean)&&clean.trip.upgraded.Single()==0&&clean.deck.Count==cafe.deck.Count,"clean");
            foreach(int order in new[]{Market.NightDraw,Market.NightShield}){
                var r=cafe.Copy();
                Check(Market.Act(r,order)&&r.trip.money==60&&r.step==18,"last order");
                r=JsonUtility.FromJson<Run>(JsonUtility.ToJson(r));r.Validate(r.id,r.revision);
                Check(!Market.Act(r,order)&&Market.Act(r,2)&&r.step==19,"one paid plus free");
                var boss=BattleManager.Start(NightRoute.Enter(r,0));
                Check(boss.Hand.Count==(order==Market.NightDraw?6:5)&&boss.Shield==(order==Market.NightShield?6:0),"paid bonus");
            }
            map.step=12;map.trip.path[11]=1;
            var elite=NightRoute.Enter(map,Lane(map,12,Stop.Elite));
            var fight=BattleManager.Start(elite);
            while(!fight.Done){fight.Trip.items.Add(6);Check(fight.UseItem(0),"mirror finish");}
            var won=BattleManager.Resolve(elite,fight);
            Check(won.trip.mirrorStamp&&!won.trip.warehouseKey,"stamp reward");
            var next=new Combat(3,81,trip:won.trip);
            Check(next.Sign(0,false)&&next.EndTurn()&&next.Hand.Count==6,"stamp draw");
            var shop=NightRoute.Start(78,RunMode.Challenge,true);
            shop.step=5;
            Check(Lane(shop,5,Stop.Battle)>=0&&Lane(shop,5,Stop.Elite)>=0,"patrol choice");
            int patrol=Lane(shop,5,Stop.Elite);
            shop.trip.path[4]=patrol*2;shop.hp=35;
            var patrolRun=NightRoute.Enter(shop,patrol);
            var fight6=BattleManager.Start(patrolRun);
            Check(fight6.Shield==NightRoute.PatrolShield,"patrol opening");
            while(!fight6.Done){fight6.Trip.items.Add(6);Check(fight6.UseItem(0),"patrol finish");}
            var reward=BattleManager.Resolve(patrolRun,fight6);
            Check(reward.hp==43&&reward.shield==0&&reward.gainedHp==8,"patrol recovery");
            var repeat=patrolRun.Copy();repeat.step=10;
            repeat.trip.path[7]=Lane(repeat,7,Stop.Shop);
            int lateElite=Lane(repeat,10,Stop.Elite);
            Check(NightRoute.Enemy(repeat,10,lateElite)!=patrolRun.trip.enemy,"consecutive elite repeat");
            repeat.trip.path[7]=Lane(repeat,7,Stop.Elite);
            Check(NightRoute.Enemy(repeat,10,lateElite)!=NightRoute.Enemy(repeat,7,repeat.trip.path[7]),"full elite sequence");
            var old=shop.Copy();old.trip.mapRevision=6;
            Check(Lane(old,5,Stop.Gift)>=0,"old sixth floor");
            shop.trip.stop=Stop.Shop;shop.phase="Inside";shop.hp=47;
            Check(!Market.Act(shop,9)&&Market.Act(shop,Market.Herbs)&&shop.hp==50&&shop.trip.money==24,"prefer cheap medicine");
            shop.hp=48;
            Check(Market.Act(shop,9)&&shop.hp==50&&shop.trip.money==19,"proportional care");
            shop.step=18;
            for(int n=0;n<100;n++){
                shop.trip.revisionShop=n;
                Check(Market.Stock(shop).All(i=>i<=8||i==9||i==11||i==12),"final shelf");
            }
            shop.trip.stop=Stop.Gift;
            Check(Market.Act(shop,0)&&shop.draw==1&&shop.step==19,"final prep");
            Debug.Log("NIGHT_BALANCE_OK");
        }
        static void CheckLostRoute(){
            CheckNightBalance();
            for(int seed=0;seed<512;seed++){
                var r=NightRoute.Start(seed,RunMode.Challenge,true);
                int reachable=1;
                for(int l=0;l<20;l++){
                    int next=0,w=NightRoute.Width(r,l);
                    var row=Enumerable.Range(0,w).Select(c=>NightRoute.Kind(r,l,c)).ToArray();
                    Check(l==0||l==16||l==19?w==1:w>=2&&w<=4,"branch count "+l);
                    Check(row.Distinct().Count()==w,"duplicate stop");
                    for(int i=0;i<w;i++){
                        if(row.Any(k=>k>=Stop.Booth)&&row[i]<Stop.Booth)continue;
                        for(int p=0;p<5;p++)
                            if((reachable&(1<<p))!=0&&NightRoute.Edge(r,l,p,i))next|=1<<i;
                    }
                    Check(next!=0,"sealed path "+seed+"/"+l);
                    reachable=next;
                }
                for(int p=0;p<NightRoute.Width(r,4);p++)
                    Check(NightRoute.Edge(r,5,p,Lane(r,5,Stop.Battle)),"forced early elite");
                for(int p=0;p<2;p++)
                    Check(NightRoute.Edge(r,6,p,Lane(r,6,Stop.Library)),"early letter locked");
                // Each elite route can still collect the last letter, even when only
                // one of the two floor-15 nodes connects to the black market.
                for(int lane=0;lane<2;lane++){
                    r.step=12;r.trip.letters=15;
                    Check(LostLetters.Risk(r,lane)==-1,"elite shortcut blocks fifth letter");
                    Check(NightRoute.Edge(r,18,lane,Lane(r,18,Stop.Phone)),"last cafe unreachable");
                }
                r.step=19;
                for(int bits=0;bits<32;bits++){
                    r.trip.letters=bits;
                    Check(NightRoute.Enemy(r,19,0)==(bits==31?Journey.Postmaster:8),"final replacement");
                }
                r.trip.mapRevision=3;r.trip.letters=0;
                Check(!r.trip.LostRoute&&NightRoute.Enemy(r,19,0)==8,"old final");
            }
            var test=NightRoute.Start(51,RunMode.Challenge,true);
            test.step=19;test.trip.letters=31;
            test=NightRoute.Enter(test,0);
            var battle=BattleManager.Start(test);
            Check(battle.Hand.Count==4&&battle.EnemyShield==3,"letter penalties");
            void Blast(){battle.Trip.items.Add(6);Check(battle.UseItem(0),"hammer");}
            for(int i=0;i<7;i++)Blast();
            Check(battle.EnemyHp==72&&!battle.Done&&battle.PhasePending,"phase gate");
            battle.Sign(0,true);battle.EndTurn();
            Check(battle.Phase&&!battle.GuardSkill&&battle.SealLeft==0&&battle.EnemyShield==13&&battle.Ap==2&&battle.Attack==16,"second form");
            battle.Sign(0,false);Check(!battle.Countered,"postmaster has independent phase skills");battle.EndTurn();
            Check(battle.Injected==18&&battle.Attack==18,"sealed mail");
            while(!battle.Done)Blast();
            var letter=BattleManager.Resolve(test,battle);
            Check(letter.HiddenEnding&&JsonUtility.FromJson<Run>(JsonUtility.ToJson(letter)).HiddenEnding,"hidden ending");
            Debug.Log("LOST_ROUTE_OK");
        }
        static void CheckDetours(){
            CheckLostRoute();
            int ambush=0;
            int layouts=0;
            for(int seed=0;seed<128;seed++){
                var map=NightRoute.Start(seed,RunMode.Challenge,true);
                int fog=Enumerable.Range(0,2).Single(c=>NightRoute.Kind(map,8,c)==Stop.Fog);
                int width=NightRoute.Width(map,9);
                int mailbox=Enumerable.Range(0,width).Single(c=>NightRoute.Kind(map,9,c)==Stop.Mailbox);
                layouts|=1<<((width-3)*2+fog);
                var continued=map.Copy();
                continued.step=9;
                continued.trip.path[8]=fog;
                continued=JsonUtility.FromJson<Run>(JsonUtility.ToJson(continued));
                Check(NightRoute.Open(continued,mailbox)&&NightRoute.Enter(continued,mailbox).trip.stop==Stop.Mailbox,"fog to mailbox");
                Check(Enumerable.Range(0,width).Count(c=>NightRoute.Open(continued,c))==2,"second fog exit");
                if(seed==5){
                    continued.trip.mapRevision=2;
                    Check(NightRoute.Kind(continued,9,1)==Stop.Mailbox&&!NightRoute.Open(continued,1),"revision 2 street");
                }
                foreach(int level in new[]{1,6,8,9,15}){
                    map.step=level;
                    int col=Enumerable.Range(0,NightRoute.Width(map,level)).Single(i=>NightRoute.Kind(map,level,i)>=Stop.Booth);
                    map.trip.path[level-1]=Enumerable.Range(0,NightRoute.Width(map,level-1)).First(i=>NightRoute.Edge(map,level,i,col));
                    var r=NightRoute.Enter(map,col);
                    var old=map.Copy();old.trip.mapRevision=1;
                    Check(NightRoute.Kind(old,level,0)<Stop.Booth,"old route");
                    Check(NightRoute.Screen(r.trip.stop)==View.Station,"new station");
                    var alt=r.Copy();
                    var accepted=r.Copy();
                    Check(LostLetters.Take(accepted)&&!LostLetters.Take(accepted)&&accepted.trip.LetterCount==1,"collect once");
                    switch(level){
                        case 1:
                            Check(Market.Act(r,1)&&r.trip.newspaper&&r.trip.money==20&&r.step==2,"intel");
                            Check(Market.Act(alt,0),"booth");
                            if(alt.phase=="Inside"){ambush++;Check(alt.trip.stop==Stop.Battle&&BattleManager.Start(alt)!=null,"ambush");}
                            else Check(alt.trip.charms.Count==1,"booth prize");
                            break;
                        case 6:
                            for(int points=0;points<=3;points++){
                                var quiz=new ArchiveQuiz(NightRoute.Seed(r,level));
                                var test=r.Copy();
                                quiz.Start();quiz.Match(0);Check(quiz.Round==0,"timed");
                                quiz.Tick(12);
                                for(int i=0;i<3;i++)quiz.Match((quiz.Target+(i<points?0:1))%3);
                                Check(quiz.Collect(test)&&!quiz.Collect(test)&&test.trip.money==30+10*points&&test.deck.Count==(points==2?11:10)&&test.trip.charms.Count==(points==3?1:0),"quiz");
                            }
                            break;
                        case 8:
                            Check(!Market.Act(r,3),"no ticket");
                            r.tickets=1;Check(Market.Act(r,3)&&r.tickets==0,"fog ticket");
                            r=JsonUtility.FromJson<Run>(JsonUtility.ToJson(r));
                            Check(!Market.Act(r,3)&&!Market.Act(r,Detours.Excluded(r)),"fog persist");
                            Check(Market.Act(r,Detours.Answer(r))&&r.trip.money==75&&r.step==9,"fog correct");
                            Check(Market.Act(alt,Detours.Excluded(alt))&&alt.trip.stop==Stop.Battle&&alt.step==8,"fog ambush");
                            break;
                        case 9:
                            int card=Detours.Exchange(r);
                            Check(Market.Act(r,0)&&r.deck[0]==card&&r.deck.Count==10&&r.trip.upgraded.Single()==0,"exchange");
                            break;
                        case 15:
                            r.hp=8;Check(!Market.Act(r,0),"lethal purchase");
                            r.hp=9;Check(Market.Act(r,0)&&r.hp==1&&r.trip.charms.Count==1&&!Market.Act(r,0),"market");
                            break;
                    }
                    r.Validate(r.id,r.revision);
                }
            }
            Check(layouts==15,"both fog sides and street widths");
            var symbols=NightData.ChallengeLegend.Select(NightData.LegendIcon).ToArray();
            Check(symbols.Distinct().Count()==symbols.Length&&NightData.Icons.Distinct().Count()==NightData.Stops.Length,"distinct route icons");
            foreach(string symbol in symbols)
                Check(symbol=="telephone"||Resources.Load<Texture2D>("Icons/"+symbol)!=null,"missing icon "+symbol);
            Debug.Log("ROUTE_ICONS_OK "+symbols.Length);
            Debug.Log("FOG_MAILBOX_OK");
            Check(ambush>0&&ambush<128,"both outcomes");
            Debug.Log("DETOURS_OK");
        }
        static void StationChoices(){
            var inspect=new Combat(3,215,tickets:1,trip:new Journey());
            Check(inspect.UseTicket(0)&&inspect.Tickets==1&&inspect.Message.Contains("免费查验"),"free check label");
            Check(inspect.UseTicket(1)&&inspect.Tickets==0&&inspect.Message.Contains("查验券 -1"),"paid check label");
            var r=NightRoute.Start(215,RunMode.Challenge,true);
            var j=r.trip;
            r.phase="Inside";j.stop=Stop.Gift;
            Check(!Market.Act(r,2)&&r.step==0&&r.phase=="Inside","full health gift");
            r.hp=48;
            Check(Market.Options(r)[2]=="恢复 2 点生命"&&Market.Act(r,2)&&r.hp==50,"limited heal");
            r.phase="Inside";j.variant=1;r.tickets=3;
            Check(!Market.Act(r,2)&&r.step==1,"full ticket gift");
            r.tickets=2;
            Check(Market.Options(r)[2]=="查验券 +1"&&Market.Act(r,2)&&r.tickets==3,"limited tickets");
            r.phase="Inside";j.stop=Stop.Phone;
            Check(!Market.Act(r,0)&&!Market.Act(r,2)&&r.step==2,"full cafe");
            j.stop=Stop.Event;j.money=49;
            Check(!Market.Act(r,0)&&j.money==49&&r.step==2,"poor market");
            j.stop=Stop.Shop;j.money=500;
            var old=Market.Stock(r);
            j.charms.Add(old[3]-1);
            Check(old.SequenceEqual(Market.Stock(r)),"legacy shelf");
            Check(Market.Act(r,8)&&j.money==485,"paid restock");
            var stock=Market.Stock(r);
            Check(stock.Skip(3).Take(2).All(code=>!j.charms.Contains(code-1)),"no duplicate charms");
            Check(Market.Act(r,3)&&!Market.Act(r,3),"single purchase");
            var saved=JsonUtility.FromJson<Run>(JsonUtility.ToJson(r));
            saved.Validate(saved.id,saved.revision);
            Check(Market.Stock(saved).SequenceEqual(stock)&&!Market.Act(saved,3),"stable shelf");
            for(int n=6;n<=7;n++){
                j.charms=Enumerable.Range(8,n).ToList();
                Check(Market.Act(r,8),"restock near completion");
                var s=Market.Stock(r);
                Check(s.Distinct().Count()==8&&s.Count(c=>c<0)==n-2&&s.All(c=>c<=8||!j.charms.Contains(c-1)),"fallback cards");
            }
            j.stop=Stop.Event;
            int before=r.deck.Count;
            Check(Market.Options(r)[0].Contains("奖励牌")&&Market.Act(r,0)&&r.deck.Count==before+1,"full relic pool");
        }
        static void NightStops(){
            StationChoices();
            CheckDetours();
            var r=NightRoute.Start(214,RunMode.Challenge,true);
            r.trip.money=150;r.phase="Inside";r.hp=35;r.trip.stop=Stop.Shop;
            Check(Market.Act(r,Market.Herbs)&&r.hp==45&&!Market.Act(r,Market.Herbs),"herbs");
            Check(Market.Act(r,Market.FlowerCharm)&&r.trip.money==70&&!Market.Act(r,Market.FlowerCharm),"flower");
            r.trip.stop=Stop.Phone;
            Check(Market.Act(r,Market.BoostStart+1)&&r.trip.upgraded.Single()==1,"choose copy");
            r.phase="Inside";Check(Market.Act(r,10)&&r.trip.upgraded.Single()==0,"shift copy");
            r.phase="Inside";Check(Market.Act(r,3),"paper");
            r.phase="Inside";Check(Market.Act(r,4)&&r.trip.oldLetter&&r.hp==50,"letter");
            r=JsonUtility.FromJson<Run>(JsonUtility.ToJson(r));
            r.Validate(r.id,r.revision);
            var f=new Combat(StoryRoute.Mirror,3,Enumerable.Repeat(1,5),trip:r.trip);
            Check(f.Shield==2&&f.Attack==6&&f.EnemyHp==48&&f.Known.Count(x=>x>0)==1,"mirror stats");
            Check(Enumerable.Range(0,5).Count(f.Enhanced)==1&&f.Play(Enumerable.Range(0,5).First(f.Enhanced))&&f.EnemyHp==39,"enhanced copy");
            Check(f.Sign(0,true)&&f.EndTurn()&&f.Attack==15&&f.Shield==2&&Enumerable.Range(0,5).Count(f.Enhanced)==1,"attack echo");
            Check(f.Sign(0,true)&&f.EndTurn()&&f.Attack==6&&f.Shield==0,"echo expires");
            var guard=new Combat(StoryRoute.Mirror,6,new[]{1,2,2,2,2});
            Check(guard.Play(guard.Hand.IndexOf(1))&&guard.Play(guard.Hand.IndexOf(2))&&guard.Sign(0,true)&&guard.EndTurn()&&guard.EnemyShield==5&&guard.Attack==6,"last defense");
            var inspect=new Combat(StoryRoute.Mirror,6,Enumerable.Repeat(Catalog.Cards.Keys.First(Combat.Targeted),5));
            Check(inspect.Play(0,0)&&inspect.Sign(1,true)&&inspect.EndTurn()&&inspect.Marks.All(x=>x=="模糊邮戳"),"mirror stamps");
            Check(inspect.Sign(0,true)&&inspect.EndTurn()&&!inspect.Marks.Contains("模糊邮戳"),"clear stamps");
            Check(Enumerable.Range(0,100).Select(seed=>{
                var c=NightRoute.Start(seed,RunMode.Challenge,true);
                c.trip.path=new int[17];c.rounds=new int[17];
                return NightRoute.Enemy(c,10,Enumerable.Range(0,NightRoute.Width(c,10)).First(k=>NightRoute.Kind(c,10,k)==Stop.Elite));
            }).Distinct().Count()==3,"three elite types");
            var delivery=new ApartmentDelivery(21);
            delivery.Start();delivery.Deliver((delivery.Target+1)%12);
            Check(delivery.Seconds==40&&delivery.Wrong==1,"wrong door");
            for(int i=0;i<4;i++)Check(delivery.Deliver(delivery.Target),"room");
            Check(delivery.Finished&&delivery.Reward==44,"delivery reward");
            var late=new ApartmentDelivery(22);late.Start();late.Tick(46);
            Check(late.Finished&&!late.Deliver(late.Target)&&late.Reward==0,"timeout");
            var clock=new Combat(11,23,hp:200,trip:new Journey{max=200});
            for(int i=1;i<=6;i++){
                Check(clock.Bells==i-1,"bell count");
                if(i==4)Check(clock.Attack==9,"third bell");
                if(i==6)Check(clock.Attack==29,"sixth bell");
                Check(clock.Sign(0,true)&&clock.EndTurn(),"tower turn");
            }
            Check(clock.Attack==9,"single midnight burst");
            var slow=new Combat(11,23,trip:new Journey());
            Check(slow.Sign(0,true)&&slow.EndTurn()&&slow.Sign(slow.SlowParcel,true)&&slow.EndTurn()&&slow.Bells==1,"pause clock");
            var warehouse=new Combat(10,11,hp:150,trip:new Journey{max=150});
            Check(warehouse.Sign(3,true)&&!warehouse.EndTurn()&&!warehouse.Sign(3,false)&&warehouse.Sign(1,true)&&warehouse.EndTurn()&&warehouse.Ap==2,"warehouse watch");
            Check(warehouse.Sign(1,true)&&warehouse.Sign(3,true)&&warehouse.Shield>=5&&warehouse.EndTurn(),"warehouse key");
            Check(warehouse.Sign(3,true)&&Enumerable.Range(0,warehouse.Hand.Count).Count(i=>warehouse.HandCost(i)>Combat.Cost(warehouse.Hand[i]))==1,"wet hand");
            var route=NightRoute.Start(42,RunMode.Challenge,true);
            route.step=12;route.deck=Enumerable.Repeat(1,10).ToList();route.trip.partner=1;route.trip.items.AddRange(new[]{6,6,6});
            route.trip.path[11]=1;
            var encounter=NightRoute.Enter(route,Lane(route,12,Stop.Warehouse));
            var manager=BattleManager.Start(encounter);
            for(int i=0;i<3;i++)Check(manager.UseItem(0),"warehouse damage");
            manager.Sign(3,false);manager.Sign(0,false);
            while(!manager.Done&&manager.Hand.Contains(1)&&manager.Play(manager.Hand.IndexOf(1))){}
            Check(manager.Won,"warehouse clear");
            var payout=BattleManager.Resolve(encounter,manager);
            Check(payout.trip.warehouseKey&&payout.trip.earned==65&&payout.offers.Any(id=>id>=26&&id<=30),"warehouse rewards");
            var saved=JsonUtility.FromJson<Run>(JsonUtility.ToJson(payout));
            saved.Validate(saved.id,0);
            Check(new Combat(11,42,trip:saved.trip).Shield==5,"warehouse key");
            Debug.Log("CHALLENGE_STOPS_OK");
            Debug.Log("NIGHT_STOPS_OK");
        }
        static void NightTests(){
            for(int seed=0;seed<128;seed++){
                var story=NightRoute.Start(seed,RunMode.Story,false);
                Check(story.trip.Length==8&&story.trip.team==1&&story.phase=="Intro","story setup");
                var challenge=NightRoute.Start(seed,RunMode.Challenge,true);
                Check(challenge.trip.Length==20&&challenge.trip.team==7&&challenge.phase=="Map","challenge setup");
                Check(Lane(challenge,4,Stop.Apartment)>=0&&Lane(challenge,12,Stop.Warehouse)>=0&&
                    NightRoute.Enemy(challenge,12,Lane(challenge,12,Stop.Elite))==StoryRoute.Mirror&&NightRoute.Enemy(challenge,16,0)==11&&NightRoute.Kind(challenge,19,0)==Stop.Boss,"challenge additions");
                for(int floor=1;floor<20;floor++){
                    int prev=NightRoute.Width(challenge,floor-1),now=NightRoute.Width(challenge,floor);
                    for(int i=0;i<prev;i++)Check(Enumerable.Range(0,now).Any(j=>NightRoute.Edge(challenge,floor,i,j)),"challenge dead end");
                    for(int i=0;i<now;i++)Check(Enumerable.Range(0,prev).Any(j=>NightRoute.Edge(challenge,floor,j,i)),"challenge orphan");
                }
                var restored=JsonUtility.FromJson<Run>(JsonUtility.ToJson(challenge));
                Check(restored.trip.Planned&&Lane(restored,3,Stop.Shop)>=0,"resume new routing");
                for(int l=1;l<20;l++){
                    for(int a=0;a<NightRoute.Width(challenge,l-1);a++)
                    for(int destination=0;destination<NightRoute.Width(challenge,l);destination++){
                        if(!NightRoute.Edge(challenge,l,a,destination))continue;
                        var left=NightRoute.Kind(challenge,l-1,a);
                        var right=NightRoute.Kind(challenge,l,destination);
                        Check(right==NightRoute.Kind(restored,l,destination),"stable fork");
                        Check(left!=right||left==Stop.Battle,"repeated stop");
                        if(left==Stop.Battle&&right==Stop.Battle)
                            Check(NightRoute.Enemy(challenge,l-1,a)!=NightRoute.Enemy(challenge,l,destination),"repeated enemy");
                    }
                }
                var oldLayout=challenge.Copy();oldLayout.trip.mapRevision=0;
                Check(!oldLayout.trip.Planned&&NightRoute.Width(oldLayout,3)>=3&&NightRoute.Kind(oldLayout,16,0)==Stop.Tower,"old challenge layout");
                // Preserve all connectivity and encounter assertions for pre-expansion saves.
                challenge.trip.path=new int[17];challenge.rounds=new int[17];
                Check(NightRoute.Width(challenge,0)==1&&NightRoute.Open(challenge,0)
                    &&NightRoute.Enter(challenge,1)==null&&NightRoute.Enter(challenge,2)==null,"single challenge start");
                challenge.step=1;
                int branches=NightRoute.Width(challenge,1);
                Check(branches>=3&&branches<=5,"challenge second floor");
                for(int previous=0;previous<3;previous++){
                    challenge.trip.path[0]=previous;
                    for(int col=0;col<branches;col++)
                        Check(NightRoute.Edge(challenge,1,0,col)&&NightRoute.Open(challenge,col),"reachable second floor");
                }
                for(int l=0;l<story.trip.Length;l++){
                    story.step=l;
                    int width=NightRoute.Width(story,l);
                    Check(width==(l==2||l==5?2:1),"story width");
                    for(int k=0;k<width;k++){
                        if(l>0)Check(NightRoute.Edge(story,l,0,k),"story orphan");
                        if(l<7)Check(NightRoute.Edge(story,l+1,k,0),"story dead end");
                        Check((NightRoute.Kind(story,l,k)==Stop.Friend)==(l==1),"story recruitment");
                    }
                }
                Check(NightRoute.Enemy(story,1,0)==0&&NightRoute.Enemy(story,7,0)==2&&NightRoute.Enemy(challenge,16,0)==8,"bosses");
                var r=NightRoute.New(seed);r.phase="Map";
                int games=0,friends=0,shops=0,single=0,forks=0;
                for(int level=0;level<Journey.Floors;level++){
                    r.step=level;
                    int w=NightRoute.Width(r,level);
                    if(level>0){
                        int last=-1;
                        for(int p=0;p<NightRoute.Width(r,level-1);p++){
                            int edges=0;
                            for(int k=0;k<w;k++)if(NightRoute.Edge(r,level,p,k)){
                                Check(k>=last,"crossing");last=k;edges++;
                            }
                            if(edges==1)single++;else if(edges>1)forks++;
                        }
                    }
                    for(int k=0;k<w;k++){
                        if(level>0)Check(Enumerable.Range(0,NightRoute.Width(r,level-1)).Any(p=>NightRoute.Edge(r,level,p,k)),"orphan");
                        if(level<Journey.Floors-1)Check(Enumerable.Range(0,NightRoute.Width(r,level+1)).Any(p=>NightRoute.Edge(r,level+1,k,p)),"dead end");
                        var kind=NightRoute.Kind(r,level,k);
                        if(level==0&&k>0)continue;
                        if(level==15){
                            Check(NightRoute.Width(challenge,15)==1&&NightRoute.Kind(challenge,15,0)==Stop.Phone,"last phone");
                            Check(NightRoute.Width(challenge,16)==1&&NightRoute.Kind(challenge,16,0)==Stop.Boss&&NightRoute.Edge(challenge,16,0,0),"final boss");
                            for(int p=0;p<NightRoute.Width(challenge,14);p++)Check(NightRoute.Edge(challenge,15,p,0),"phone access");
                            continue;
                        }
                        var type=NightRoute.Kind(challenge,level,k);
                        Check(type!=Stop.Friend && (kind==Stop.Friend||kind==type) && NightRoute.Width(challenge,level)==(level==0?1:w),"challenge layout");
                        if(kind==Stop.Friend)friends++;
                        if(kind==Stop.Shop)shops++;
                        if(kind==Stop.Game)games++;
                    }
                }
                Check(single>forks&&forks>0,"branch density");
                Check(games>=4&&friends==2&&shops>=3,"route mix");
            }
            var old=NightRoute.Start(214,RunMode.Challenge,true);
            old.step=15;old.trip.path=new int[16];old.rounds=new int[16];
            old.Validate(old.id,0);
            var final=NightRoute.Enter(old,0);
            NightRoute.ExtendChallenge(final);
            Check(final.trip.Length==16&&final.trip.stop==Stop.Boss,"preserve old boss");
            NightRoute.ExtendChallenge(old);
            old.Validate(old.id,0);
            Check(NightRoute.Enter(old,0).trip.stop==Stop.Phone,"upgrade challenge");
            var run=NightRoute.Start(214,RunMode.Challenge,true);
            run.phase="Map";
            run.trip.charms.AddRange(new[]{8,10,11,12});
            run.deck=Enumerable.Repeat(1,10).ToList();
            run.trip.partner=2;run.trip.team=7;
            run.trip.items.AddRange(new[]{6,6,6});
            while(run.phase=="Map"){
                int col=Enumerable.Range(0,NightRoute.Width(run,run.step)).First(i=>NightRoute.Open(run,i));
                run=NightRoute.Enter(run,col);
                run.Validate(run.id,0);
                switch(NightRoute.Screen(run.trip.stop)){
                    case View.Fight:
                        var f=BattleManager.Start(run);
                        while(!f.Done&&f.Turn<40){
                            if(f.Enemy==8)while(!f.Done&&f.Trip.items.Count>0)f.UseItem(0);
                            if(!f.Done&&!f.Signed)f.Sign(0,false);
                            while(!f.Done&&f.Hand.Contains(1)&&f.Play(f.Hand.IndexOf(1))){}
                            if(!f.Done)f.EndTurn();
                        }
                        Check(f.Won,"night combat "+f.Enemy);
                        run=BattleManager.Resolve(run,f);
                        if(run.phase=="Choose")run=BattleManager.TakeReward(run,View.Choose,-1);
                        if(run.phase=="Relic")run=BattleManager.TakeReward(run,View.Relic,0);
                        break;
                    case View.SideRules:
                        var mini=MiniGameManager.Start(run.route,run.seed);
                        mini.Advance(34,0,-1);
                        run=MapManager.Receipt(run,mini);run.phase="Map";break;
                    case View.Station when run.trip.stop==Stop.Apartment:
                        NightRoute.Advance(run);break;
                    default:Check(Market.Act(run,run.trip.stop==Stop.Phone&&run.hp<run.trip.max?0:-1),"exit");break;
                }
                run=JsonUtility.FromJson<Run>(JsonUtility.ToJson(run));
                run.Validate(run.id,0);
            }
            Check(run.phase=="Letter"&&run.step==19,"terminal");
            var t=new Journey();
            var b=new Combat(3,214,new[]{21,23,20,22,16},trip:t);
            Check(b.Ap==2&&b.Hp==48&&b.Trip.money==27&&t.money==30&&b.UseTicket(0)&&b.Tickets==0,"curses + free");
            Check(!b.Play(b.Hand.IndexOf(21))&&b.Play(b.Hand.IndexOf(16)),"junk");
            var stock=NightRoute.New(52);
            stock.phase="Inside";stock.trip.stop=Stop.Shop;stock.trip.money=1000;
            Check(Market.Buy(stock,0)&&Market.Buy(stock,1)&&Market.Buy(stock,2),"three items");
            Check(Market.Buy(stock,8)&&!Market.Buy(stock,0),"inventory limit");
            Check(Market.Buy(stock,3)&&Market.Buy(stock,5),"charm and card");
            stock.deck.Add(24);
            Check(Market.Buy(stock,stock.deck.Count+9)&&!stock.deck.Contains(24),"cleanse");
            stock.trip.stop=Stop.Friend;stock.trip.enemy=0;
            stock.trip.items=new System.Collections.Generic.List<int>{6,6,6};
            var friend=BattleManager.Start(stock);
            while(!friend.Done&&friend.Trip.items.Count>0)friend.UseItem(0);
            Check(friend.Won&&BattleManager.Resolve(stock,friend).trip.team==3,"recruit");
            var phone=NightRoute.New(10);
            phone.phase="Inside";phone.trip.stop=Stop.Phone;phone.hp=5;
            Check(Market.Act(phone,0)&&phone.hp==20&&phone.step==1,"phone");
            NightStops();
            Debug.Log("NIGHT_ROUTE_OK");
        }
        public static void RunAll()
        {
            NightTests();
            var config = Resources.Load<GameConfig>("GameConfig");
            try
            {
                var extra = new CardData {
                    id = 101, title = "扩展测试", cost = 2, reward = true,
                    effects = new[] {
                        new EffectData {kind="Damage", amount=10},
                        new EffectData {kind="Shield", amount=4}
                    }
                };
                GameRules.Install(config.cards.Concat(new[]{extra}).ToArray(),config.enemies,config.relics,config.events);
                var battle = new Combat(1,214,new[]{101});
                Check(Catalog.Rewards.Contains(101) && battle.Play(0) && battle.Shield==4
                    && battle.EnemyHp==42 && battle.Ap==1,"composed card");
                var run = new Run {phase="Choose",offers=new[]{6,7,101}};
                run.Validate(run.id,0);
            }
            finally { GameRules.Install(config.cards,config.enemies,config.relics,config.events); }

            var r = new Run {hp=47,step=1,ev=0};
            Check(EventManager.Preview(r,true).Hp==3 && EventManager.Resolve(r,true).hp==50 && r.hp==47,"event cap");
            r.hp=4; r.ev=2;
            Check(!EventManager.Preview(r,true).Allowed,"unsafe rescue");
            r.hp=50; r.tickets=3; r.ev=0;
            Check(EventManager.Resolve(r,null).step==2,"skip full event");

            var crane=new HoistGame(0);
            Check(crane.Drop() && !crane.Drop(),"one drop per hook");
            crane.Advance(1.4,0,-1);
            Check(crane.Landed==0 && crane.Attempts==1 && crane.Score==0,"missed parcel");
            for(int i=1;i<HoistGame.Limit;i++){
                // Aim a little off centre once, then land twelve perfect drops.
                double offset=i==1?60:0;
                int frames=0;
                while(Math.Abs(crane.Hook+crane.Velocity*HoistGame.Flight-crane.Center(crane.Landed,HoistGame.Flight)-offset)>3 && frames++<3000)
                    crane.Advance(.005,0,-1);
                Check(crane.Drop(),"hook rearmed");
                crane.Advance(1.4,0,-1);
            }
            Check(crane.Finished && !crane.Drop() && crane.Landed==13 && crane.Perfect==12 && crane.Score==270,"hoist scoring");
            string[] solutions={"DRLUUR","RDLUURRRDRD","URDRRUULDRRRDDLDLUULLRDRDLUUUUR"};
            // Challenge saves must resume the same game without losing letter progress.
            var challengeGames=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<128;seed++){
                var run20=NightRoute.Start(seed,RunMode.Challenge,true);
                run20.step=2;run20.trip.letters=1;
                run20.trip.path[1]=Lane(run20,1,Stop.Booth);
                int col=Lane(run20,2,Stop.Game);
                if(!NightRoute.Open(run20,col))continue;
                var entered=NightRoute.Enter(run20,col);
                var resumedSide=JsonUtility.FromJson<Run>(JsonUtility.ToJson(entered));
                resumedSide.Validate(resumedSide.id,resumedSide.revision);
                Check(resumedSide.trip.Length==20&&resumedSide.trip.letters==1&&resumedSide.route==entered.route,"challenge side save");
                challengeGames.Add(resumedSide.route);
                run20.route=resumedSide.route;
                Check(NightRoute.Enter(run20,col).route!=resumedSide.route,"consecutive side games");
            }
            Check(challengeGames.IsSupersetOf(new[]{"Sort","Van","Depot","Hoist"}),"challenge minigame coverage");
            Debug.Log("CHALLENGE_MINIS_OK");
            int mapsSeen=0;
            var routesSeen=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<150;seed++){
                var trial=NightRoute.Start(seed,RunMode.Story,false);
                trial.phase="Map";trial.step=2;trial.trip.path[1]=0;
                var stop=NightRoute.Enter(trial,0);
                routesSeen.Add(stop.route);
                if(stop.route!="Depot")continue;
                int puzzleSeed=NightRoute.Seed(stop,stop.step);
                var single=(DepotGame)MiniGameManager.Start(stop.route,puzzleSeed);
                int map=single.Stage;
                mapsSeen|=1<<map;
                single.Reset();
                Check(single.Stage==map && ((DepotGame)MiniGameManager.Start(stop.route,puzzleSeed)).Stage==map,"stable depot map");
                foreach(char key in solutions[map]){
                    Check(single.Step(key=='R'?1:key=='L'?-1:key=='D'?9:-9),"single map step");
                    single.Advance(.3,0,-1);
                }
                single.Next();
                Check(single.Finished && single.Completed==1 && single.Grade=="S","single map finish");
            }
            Check(routesSeen.IsSupersetOf(new[]{"Van","Sort","Depot","Hoist"}) && mapsSeen==7,"random minigame coverage");
            var depot=new DepotGame();
            depot.Step(1);depot.Undo();
            Check(depot.Player==29 && !depot.CanUndo,"depot undo");
            foreach(string solution in solutions){
                foreach(char key in solution){
                    int d=key=='R'?1:key=='L'?-1:key=='D'?DepotGame.Width:-DepotGame.Width;
                    Check(depot.Step(d),"depot route "+depot.Stage);
                    depot.Advance(.25,0,-1);
                }
                Check(depot.Won && depot.Docked==2,"depot dock");
                depot.Next();
            }
            Check(depot.Finished && depot.Grade=="S","depot finish");
            var timed = new SortingGame(21);
            timed.Advance(3,0,-1);
            for(int i=1;i<=6;i++)
            {
                timed.Advance(3.99,0,-1);
                Check(!timed.waiting && timed.parcel==i && timed.Timeout==i-1,"sorting before 4s");
                timed.Advance(.01,0,timed.Target);
                Check(timed.waiting && timed.Timeout==i && timed.Correct==0,"sorting timeout at 4s");
                timed.Advance(SortingGame.FeedbackLength,0,-1);
            }
            var sort = new SortingGame(21);
            sort.Advance(3,0,-1);
            sort.Advance(.1,0,sort.Target);
            sort.Advance(0,0,sort.Target);
            Check(sort.Correct==1 && sort.Score==10,"duplicate sort input");
            sort.Advance(29.9,0,sort.Target);
            Check(sort.Finished && sort.Correct==1,"deadline");
            var drive = new PostalVanGame(42);
            drive.Advance(3,0,-1);
            double previous = 0, gap = double.MaxValue;
            for(int row=0;row<PostalVanGame.RowCount;row++)
            {
                double at=PostalVanGame.Arrival(row);
                Check(at>previous && at-previous<gap && at<30,"accelerating van");
                drive.Advance(at-previous-.001,0,-1);
                Check(drive.nextRow==row && drive.Progress(row)<1,"van before line");
                drive.Advance(.001,0,-1);
                Check(drive.nextRow==row+1 && Math.Abs(drive.Progress(row)-1)<.00001,"van at line");
                gap=at-previous;
                previous=at;
            }
            int b=0,a=0;
            for(int seed=0;seed<1000;seed++)
            {
                var van=MiniGameManager.Start("Van",seed);
                van.Advance(33,0,-1);
                if(van.Grade=="B") b++;
                if(van.Grade=="A") a++;
            }
            Check(a==31 && b==282,"original idle van distribution");

            const string oldSave = @"{""version"":3,""revision"":0,""id"":""legacy"",""phase"":""Inside"",""seed"":214,""step"":2,""hp"":47,""tickets"":1,""ev"":1,""route"":""Van"",""offers"":[],""rounds"":[2,0,0],""deck"":[1,1,1,1,2,2,2,3,4,5]}";
            var db=new PostStore(Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".sqlite"));
            db.Save("legacy",0,oldSave,true);
            var data=new DataManager(db);
            var old=data.Load();
            Check(old.route=="Van" && old.hp==47 && old.rounds[0]==2,"v3 fixture");
            var copy=old.Copy();
            copy.rounds[0]=5; copy.deck.Add(6);
            Check(old.rounds[0]==2 && old.deck.Count==10,"isolated snapshot");
            copy.revision++;
            data.Save(copy);
            data.Save(copy);
            data.Finish(copy);
            data.Start(new Run(),false);
            data.Finish(copy);
            Check(data.History().Count()==1 && data.Load().id!="legacy","idempotent finish");

            var legacyStore=new PostStore(Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".sqlite"));
            var legacyData=new DataManager(legacyStore);
            legacyData.Start(new Run(),false);
            var savedId=legacyData.Load().id;
            var signed=old.Copy();
            signed.step=5;signed.phase="Letter";
            legacyStore.Finish(signed.id,UnityEngine.JsonUtility.ToJson(signed),pending:true);
            Check(!legacyData.StoryCleared(),"unsigned old letter");
            signed.id="legacy-win";signed.win=true;
            legacyStore.Finish(signed.id,UnityEngine.JsonUtility.ToJson(signed),pending:true);
            Check(legacyData.StoryCleared()&&legacyData.StoryCleared()&&legacyData.Load().id==savedId
                &&legacyData.History().Count()==2,"v3 signature migration preserves slot and history");

            // One active checkpoint, even when a different run ends without being saved.
            string active=data.Load().id;
            var failed=NightRoute.Start(10,RunMode.Story,false);
            failed.phase="Inside";failed.hp=0;failed.step=7;
            failed.trip.stop=Stop.Boss;failed.trip.enemy=2;
            data.Finish(failed,true);
            Check(!data.StoryCleared()&&data.Load().id==active,"failed story keeps old slot locked");
            var cleared=NightRoute.Start(11,RunMode.Story,false);
            cleared.step=7;cleared.phase="Letter";cleared.revision=21;
            cleared.trip.stop=Stop.Boss;cleared.trip.enemy=2;
            data.Start(cleared,false);
            var letter=data.Load();
            Check(letter.revision==21&&!data.StoryCleared(),"pending signature");
            letter.win=true;
            data.Finish(letter);
            Check(data.StoryCleared()&&data.Load()==null,"continued victory consumes slot");
            var next=NightRoute.Start(12,RunMode.Challenge,true);
            data.Start(next,false);
            data.Finish(letter);
            Check(data.Load().id==next.id&&data.StoryCleared(),"repeated signature preserves challenge");
            var profile=data.Collection();
            profile.weapons=7;profile.skins=(1<<NightData.Outfits.Length)-1;
            profile.pity=9;
            CollectionRules.Draw(profile,new System.Random(145));
            Check(profile.stamps==9&&profile.pity==0&&profile.pages==10,"guaranteed duplicate");
            profile.revision++;
            data.SaveCollection(profile);
            var failedRun=next.Copy();failedRun.step=6;failedRun.hp=0;
            var rewards=CollectionRules.Loot(failedRun);
            Check(rewards.pages==6&&rewards.stamps==3,"loss rewards");
            var award=profile.Copy();award.pages+=rewards.pages;award.stamps+=rewards.stamps;award.revision++;
            data.Finish(failedRun,false,award);data.Finish(failedRun,false,award);
            Check(data.Collection().pages==16&&data.Collection().stamps==12&&data.Load()==null,"atomic rewards");
            Debug.Log("STORY_SLOT_OK");
        }
    }
}
#endif
