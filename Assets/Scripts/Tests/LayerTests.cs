#if UNITY_EDITOR || RAINPOST_TESTS
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace RainPost
{
    static class LayerTests
    {
        sealed class SilentAudio : IAudioService
        {
            public void Tick(float dt, bool ending, bool paused) { }
            public void SetMuted(bool value) { }
            public void Play(string cue) { }
        }

        sealed class Repository : ISaveRepository
        {
            public bool Fail;
            public int Writes;
            public bool Read(out string json, out string id, out int revision)
            {
                json = id = null;
                revision = 0;
                return false;
            }
            public void Save(string id, int revision, string json, bool newGame = false)
            {
                if (Fail) throw new IOException("Test disk failure");
                Writes++;
            }
            public void Recover(string id, int revision, string json) => throw new Exception();
            public int Finishes;
            public CollectionData ReadCollection()=>new CollectionData();
            public void SaveCollection(CollectionData value){ }
            public void Finish(string id, string json, int revision, bool pending, bool storyClear, CollectionData rewards) => Finishes++;
            public bool StoryCleared()=>false;
            public List<string> ListHistory(int limit) => new List<string>();
        }

        static void Check(bool pass, string name)
        {
            if (!pass) throw new InvalidOperationException("Layer test: " + name);
        }

        public static void RunAll()
        {
            var night=new GameManager(new DataManager(new Repository()),new SilentAudio(),false);
            night.Resume(new Run{expanded=true,step=2,phase="Inside",stamps=5,hp=47});
            night.Buy(3);night.Buy(3);
            Check(night.run.hp==50&&night.run.stamps==4,"shop health and limit");
            night.Buy(0);night.Buy(4);
            Check(night.run.stamps==2&&night.run.deck.Count==11,"insufficient stamps");
            night.Resume(new Run{expanded=true,step=4,route="Sort",flowerDone=true,mirrorDone=true,phase="Inside",hp=38});
            night.Rest(1);night.Rest(2,1);
            Check(night.run.hp==50&&night.run.cafe==1&&night.run.upgrade==0,"cafe one choice");
            var data = typeof(Run).Assembly;
            var business = typeof(GameManager).Assembly;
            var presentation = typeof(UIManager).Assembly;
            Check(data != business && business != presentation && presentation != data, "assemblies");
            Check(!data.GetReferencedAssemblies().Any(a => a.Name.StartsWith("RainPost.")), "data dependencies");
            Check(!business.GetReferencedAssemblies().Any(a => a.Name == presentation.GetName().Name
                || a.Name.StartsWith("UnityEngine")), "business dependencies");

            var repository = new Repository();
            var game = new GameManager(new DataManager(repository), new SilentAudio(), false);
            var actions = new PagePresenter(game);
            var screens = new List<View>();
            var overlays = new List<Modal>();
            game.UI.ScreenChanged += screens.Add;
            game.UI.OverlayChanged += overlays.Add;
            var commits = new List<int>();
            game.State.Changed += () => commits.Add(repository.Writes);
            game.StartRun(false);
            actions.NextLine(3);
            Check(game.UI.Dialog == 1 && game.view == View.Intro, "dialog");
            var before = game.run;
            repository.Fail = true;
            game.ExitIntro(true);
            Check(game.run == before && !before.skip && commits.SequenceEqual(new[]{1})
                && game.modal == Modal.Problem && screens.Count == 1, "failed save not published");
            repository.Fail = false;
            game.retry();
            Check(game.run.skip && game.run.revision == 1 && game.UI.Dialog == 0
                && commits.SequenceEqual(new[]{1,2}) && screens.SequenceEqual(new[]{View.Intro,View.Map})
                && overlays.SequenceEqual(new[]{Modal.Problem,Modal.None}), "retry publishes once");

            game.Tick(1,false,false,0,-1,false,false);
            game.Escape();
            game.Open(Modal.Deck);
            game.Tick(12,false,false,0,-1,false,false);
            game.Escape();
            Check(game.modal == Modal.Pause && game.now == 1, "paused clock");
            game.Escape();
            game.Tick(2,false,false,0,-1,false,false);
            Check(game.now == 3, "resume clock");
            var staged=new GameManager(new DataManager(repository),new SilentAudio(),false);
            staged.StartMode(RunMode.Story);
            staged.ExitIntro(false);
            Check(repository.Writes==2&&staged.PendingSave,"staged checkpoints");
            repository.Fail=true;
            staged.ReturnHome();
            Check(staged.modal==Modal.Problem&&staged.PendingSave&&repository.Writes==2,"replacement failure");
            repository.Fail=false;
            staged.retry();
            Check(!staged.PendingSave&&staged.view==View.Home&&repository.Writes==3,"replacement retry");
            var scene = new RainPost.SceneManager();
            scene.RegisterStation(7, View.Event);
            Check(scene.Resolve(new Run { phase="Inside", step=7 }) == View.Event, "station extension");
            TestStrike(game, 0, 50);
            TestStrike(game, 5, 50);
            TestStrike(game, 8, 50);
            TestStrike(game, 11, 50);
            TestStrike(game, 0, 3);
            Check(repository.Finishes==1 && game.run.hp==0 && !game.run.win,"single fatal result");
            TestEnemyHit(game);
            UnityEngine.Debug.Log("STRIKE_OK");
            UnityEngine.Debug.Log("LAYERS_OK");
        }

        static void TestEnemyHit(GameManager game)
        {
            var results=new List<(int hp,int shield,bool broken)>();
            void Observe(float at,int hp,int shield,bool broken) => results.Add((hp,shield,broken));
            game.battle.EnemyHit+=Observe;
            game.Resume(new Run {phase="Inside",seed=214});
            game.battle.PickCard(2);
            game.battle.PickCard(-1);
            Check(results.Count==0,"no reaction to defense or rejected card");
            game.battle.PickParcel(1);
            game.battle.Sign(false);
            Check(results.Single()==(8,0,false),"black letter hit");
            results.Clear();
            game.Resume(new Run {phase="Inside",step=3,seed=214,deck=new List<int>{1}});
            game.battle.PickCard(0);
            Check(results.Single()==(0,6,true),"shield only");
            results.Clear();
            game.Resume(new Run {phase="Inside",step=3,seed=214,deck=new List<int>{7}});
            game.battle.PickCard(0);
            Check(results.Count==2 && results[0]==(1,6,true) && results[1]==(11,0,false),"double strike");
            game.battle.EnemyHit-=Observe;
            UnityEngine.Debug.Log("REACTION_OK");
        }

        static void TestStrike(GameManager game,int shield,int hp)
        {
            void Step(float dt,bool space=false) => game.Tick(dt,false,false,0,-1,false,space);
            game.Resume(new Run { phase="Inside",seed=214,shield=shield,hp=hp });
            var f=game.fight;
            Step(0,true);
            Check(game.battle.Strike==null,"unsigned turn");
            Check(f.Sign(1,false),"sign");
            Step(0,true);
            var strike=game.battle.Strike;
            Check(strike.Start>game.now,"let black letter recoil play before counterattack");
            Step(strike.Start-game.now);
            Step(.4f,true);
            game.Escape();
            Step(5);
            game.Escape();
            game.battle.PickCard(0);
            Check(f.Hp==hp && f.Shield==shield && f.Hand.Count==5 && !strike.Resolved,"windup/pause");
            Step(.34f,true);
            int damage=Math.Min(hp,Math.Max(0,8-shield));
            Check(strike.Resolved && strike.Absorbed==Math.Min(8,shield) &&
                strike.Damage==damage && f.Turn==1 && f.Hp==hp-damage,"impact");
            Step(.2f,true);
            Check(f.Hp==hp-damage && f.Turn==1,"single hit");
            Step(.5f,true);
            Check(game.battle.Strike==null && (f.Done ? game.view==View.End && f.Turn==1 :
                f.Turn==2 && !f.Signed && f.Hand.Count==5),"recover");
        }
    }
}
#endif
