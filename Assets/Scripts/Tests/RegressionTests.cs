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

        public static void RunAll()
        {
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

            var sort = new SortingGame(21);
            sort.Advance(3,0,-1);
            sort.Advance(.1,0,sort.Target);
            sort.Advance(0,0,sort.Target);
            Check(sort.Correct==1 && sort.Score==10,"duplicate sort input");
            sort.Advance(29.9,0,sort.Target);
            Check(sort.Finished && sort.Correct==1,"deadline");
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
        }
    }
}
#endif
