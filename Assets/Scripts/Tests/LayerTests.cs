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
            public void Finish(string id, string json, int revision) => throw new Exception();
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
            game.Fresh();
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
            Check(game.modal == Modal.Pause && game.elapsed == 1 && game.now == 1, "paused clock");
            game.Escape();
            game.Tick(2,false,false,0,-1,false,false);
            Check(game.elapsed == 3 && game.now == 3, "resume clock");
            var scene = new RainPost.SceneManager();
            scene.RegisterStation(7, View.Event);
            Check(scene.Resolve(new Run { phase="Inside", step=7 }) == View.Event, "station extension");
            UnityEngine.Debug.Log("LAYERS_OK");
        }
    }
}
#endif
