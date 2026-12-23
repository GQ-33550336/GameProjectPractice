using System;
using System.IO;
using System.Collections.Generic;
namespace RainPost {
        public enum View {Home,Intro,Map,Fight,Choose,Relic,Event,SideRules,Side,Receipt,Letter,End,History}
        public enum Modal {None,Pause,Rules,QuitRun,Replace,Problem,Deck,Credits}
    public interface IAudioService
    {
        public void Play(string cue);
        public void SetMuted(bool value);
        public void Tick(float dt, bool ending, bool paused);
    }

    public sealed class GameManager
    {
        public readonly BattlePresenter battle;
        public event Action<View> ScreenChanged;
        public View view { get; private set; }
        public Modal modal { get; private set; }
        Modal previous;
        public Run run { get; private set; }
        public Run available { get; private set; }
        public Combat fight { get; private set; }
        public IMiniGame side { get; private set; }
        readonly DataManager data;
        readonly IAudioService sound;
        public readonly List<Run> history=new List<Run>();
        public string error="",loadError="",toast="";
        public bool broken,muted,finishing;
        public float now,toastEnd;
        public float elapsed { get; private set; }
        float finishAt;
        public int preview { get; private set; }
        public int choice { get; private set; } = -1;
        public void PreviewRoute(int index) { if (view==View.Map && run.step==2 && (index==2||index==3)) preview=index; }
        public void Select(int index) { if (index>=-1 && index<3) choice=index; }
        public Action retry { get; private set; }
        Action queued;
        public bool Busy => queued != null;
        public void Queue(Action command) { if (!Busy) queued = command; }
        public GameManager(DataManager data, IAudioService sound, bool muted)
        {
            this.data = data;
            this.sound = sound;
            this.muted = muted;
            battle = new BattlePresenter(this);
            sound.SetMuted(muted);
            Home();
        }

        public void DelayResult() { finishing = true; finishAt = now + .85f; }
        public event Action<bool> MuteChanged;
        public void Sfx(string id)=>sound.Play(id);
        public void ToggleMute(){muted=!muted;sound.SetMuted(muted);MuteChanged?.Invoke(muted);}
        public bool Running=>run!=null&&view!=View.Home&&view!=View.History&&view!=View.End;
        void Go(View next){
            view=next;modal=Modal.None;choice=-1;toastEnd=-1;
            preview=run!=null&&run.step==2?2:0;
            if(next!=View.Fight)fight=null;
            if(next!=View.Side)side=null;
            ScreenChanged?.Invoke(next);
        }
        public void Home(){
            run=null;available=null;broken=false;loadError="";finishing=false;
            Go(View.Home);
            try{
                available = data.Load();
            }catch(Exception ex){broken=ex is InvalidDataException||ex is ArgumentException;loadError=ex.Message;}
        }
        public void ShowHistory(){
            history.Clear();
            try{history.AddRange(data.History());Go(View.History);}
            catch(Exception e){Problem(e,null);}
        }
        public void StartRequested(){
            if(available!=null||broken)modal=Modal.Replace;
            else if(loadError!="")Home();
            else Fresh();
        }
        public void Fresh(){
            int seed=Guid.NewGuid().GetHashCode()&int.MaxValue;
            var r=new Run {seed=seed,ev=new System.Random(seed^183).Next(Catalog.Events.Count)};
            Action start=null;
            start=()=>{
                try{
                    data.Start(r,broken);
                    Resume(r);Sfx("open");
                }catch(Exception ex){Problem(ex,null);}
            };
            start();
        }
        public void Resume(Run r){
            run=r;elapsed=r.seconds;finishing=false;
            switch(r.phase){
                case "Intro":Go(View.Intro);break;
                case "Inside":Inside();break;
                case "Choose":Go(View.Choose);break;
                case "Relic":Go(View.Relic);break;
                case "Receipt":Go(View.Receipt);break;
                case "Letter":Go(View.Letter);break;
                default:Go(View.Map);break;
            }
        }
        void Problem(Exception ex,Action next){
            error=ex.Message;retry=next;modal=Modal.Problem;

        }
        public void Note(string text,float duration=2){toast=text;toastEnd=now+duration;}
        // Every change is staged on a copy. Publish only after a successful commit.
        void Commit(Run next,Action after=null){
            if(next.id!=run.id||next.revision!=run.revision)return;
            next.revision++;next.seconds=elapsed;
            Action save=null;
            save=()=>{
                try{data.Save(next);}
                catch(Exception ex){Problem(ex,save);return;}
                run=next;modal=Modal.None;
                if(after==null)Resume(next);else after();
            };
            save();
        }
        public void ToMap(Run r){r.phase="Map";Commit(r);}
        public void GoOut(){
            var r=MapManager.Enter(run,preview);
            Commit(r);Sfx("open");
        }
        void Inside(){
            if(run.step==1){Go(View.Event);return;}
            if(run.step==2){Go(View.SideRules);return;}
            int enemy=MapManager.Enemy(run.step);
            fight=new Combat(enemy,run.seed,run.deck,run.hp,run.tickets,run.relic,run.shield,run.draw,run.ap);
            Go(View.Fight);battle.ResetFight();
        }
        public void StartSide(){
            side=MiniGameManager.Start(run.route,run.seed);
            side.OnCue=n=>Sfx(n==0?"tick":n==2?"bonus":n>0?"good":"miss");
            Go(View.Side);
        }
        public void PaySide(){
            Sfx("bonus");
            Commit(MapManager.Receipt(run,side));
        }
        public void EventPick(bool? left) => ToMap(EventManager.Resolve(run,left));
        public void ExitIntro(bool skip){
            var copy=run.Copy();
            copy.skip=skip;
            ToMap(copy);
        }
        public void BackToMap() => ToMap(run.Copy());
        public void ReturnHome() => Commit(run.Copy(),Home);
        public void SignLetter() => Finish(run.Copy(),true);
        public void FinishCombat(){
            finishing=false;
            var r=run.Copy();
            r.hp=fight.Hp;r.tickets=fight.Tickets;r.shield=r.ap=r.draw=0;
            r.rounds[fight.Enemy]=fight.Turn;
            if(!fight.Won){Finish(r,false);return;}
            if(r.step==4){r.phase="Letter";r.step=5;Commit(r);Sfx("open");return;}
            var random=new System.Random(unchecked(r.seed^((r.step+1)*59999)));
            var pool=new List<int>(Catalog.Rewards);
            r.offers=new int[3];
            for(int i=0;i<3;i++){int j=random.Next(pool.Count);r.offers[i]=pool[j];pool.RemoveAt(j);}
            r.phase="Choose";Sfx("win");Commit(r);
        }
        public void TakeChoice(){
            if(view!=View.Choose && (view!=View.Relic || choice<0))return;
            var r=run.Copy();
            if(view==View.Choose){
                if(choice>=0)r.deck.Add(r.offers[choice]);
                r.offers=new int[0];
                if(r.step==0){r.step=1;r.phase="Map";}else r.phase="Relic";
            }else{r.relic=choice+1;r.step=4;r.phase="Map";}
            Sfx("stamp");Commit(r);
        }
        void Finish(Run r,bool win){
            r.win=win;r.seconds=elapsed;r.when=DateTime.Now.ToString("yyyy.MM.dd  HH:mm");
            Action finish=null;
            finish=()=>{
                try{data.Finish(r);}
                catch(Exception ex){Problem(ex,finish);return;}
                run=r;available=null;Go(View.End);Sfx(win?"win":"lose");
            };
            finish();
        }
        public void OnApplicationFocus(bool focused){
            if(!focused&&modal==Modal.None&&(view==View.Side||view==View.Fight)&&!finishing)modal=Modal.Pause;
        }
        public void Tick(float dt, bool escape, bool mute, int move, int button, bool cancel, bool endTurn)
        {
            sound.Tick(dt,view==View.End&&run.win,modal!=Modal.None);
            if(queued!=null){var a=queued;queued=null;a();return;}
            if(escape){Escape();return;}
            if(mute)ToggleMute();
            if(modal!=Modal.None)return;
            now+=dt;
            if(Running)elapsed+=dt;
            if(view==View.Side){side.Advance(dt,move,button);if(side.Finished)PaySide();}
            if(view==View.Fight){
                if(finishing){if(now>=finishAt)FinishCombat();}
                else if(cancel)battle.ResetFight();
                else if(endTurn)battle.EndTurn();
            }
        }
        public void Escape(){
            if(finishing)return;
            if(modal==Modal.Rules||modal==Modal.Credits||modal==Modal.Deck){modal=previous;return;}
            if(modal==Modal.QuitRun){modal=Modal.Pause;return;}
            if(modal==Modal.Problem){if(retry==null)Home();return;}
            if(modal!=Modal.None){modal=Modal.None;return;}
            if(view==View.History||view==View.End){Home();return;}
            if(Running)modal=Modal.Pause;
        }
        public void Open(Modal m){previous=modal;modal=m;}
    }
}
