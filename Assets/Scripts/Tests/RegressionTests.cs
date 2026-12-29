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
                return NightRoute.Enemy(c,10,Enumerable.Range(0,NightRoute.Width(c,10)).First(k=>NightRoute.Kind(c,10,k)==Stop.Elite));
            }).Distinct().Count()==3,"three elite types");
            Debug.Log("NIGHT_STOPS_OK");
        }
        static void NightTests(){
            for(int seed=0;seed<128;seed++){
                var story=NightRoute.Start(seed,RunMode.Story,false);
                Check(story.trip.Length==8&&story.trip.team==1&&story.phase=="Intro","story setup");
                var challenge=NightRoute.Start(seed,RunMode.Challenge,true);
                Check(challenge.trip.Length==17&&challenge.trip.team==7&&challenge.phase=="Map","challenge setup");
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
                    default:Check(Market.Act(run,run.trip.stop==Stop.Phone&&run.hp<run.trip.max?0:-1),"exit");break;
                }
                run=JsonUtility.FromJson<Run>(JsonUtility.ToJson(run));
                run.Validate(run.id,0);
            }
            Check(run.phase=="Letter"&&run.step==16,"terminal");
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
