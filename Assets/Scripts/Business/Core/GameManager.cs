using System;
using System.IO;
using System.Collections.Generic;
namespace RainPost {
    public interface IAudioService
    {
        public void Play(string cue);
        public void SetMuted(bool value);
    }

    public sealed partial class GameManager
    {
        public readonly BattlePresenter battle;
        public UIState UI { get; } = new UIState();
        public GameState State { get; } = new GameState();
        public SceneManager Scenes { get; } = new SceneManager();
        readonly TimeManager clock = new TimeManager();
        public View view => UI.Screen;
        public Modal modal => UI.Overlay;
        public Run run => State.Current;
        public Run available { get; private set; }
        public Combat fight { get; private set; }
        public IMiniGame side { get; private set; }
        readonly DataManager data;
        readonly IAudioService sound;
        public readonly List<Run> history=new List<Run>();
        public string error="",loadError="",toast="";
        public bool broken,muted;
        public CollectionData Collection {get;private set;}=new CollectionData();
        public DrawAward[] DrawResults {get;private set;}=Array.Empty<DrawAward>();
        public bool PresentingDraw {get;private set;}
        public void SkipDelivery()=>PresentingDraw=false;
#if RAINPOST_TESTS
        readonly Random draws=new Random(16);
#else
        readonly Random draws=new Random();
#endif
        public bool Unlocked(int i)=>i==0||ChallengeUnlocked;
        void ApplyCollection(CollectionData next,DrawAward[] results=null){
            next.revision++;
            try{data.SaveCollection(next);}
            catch(Exception e){Problem(e,()=>ApplyCollection(next,results));return;}
            Collection=next;
            if(results!=null){DrawResults=results;PresentingDraw=true;}
            if(modal==Modal.Problem)UI.SetOverlay(results==null?Modal.Characters:Modal.Draw);
            Sfx(results==null?"stamp":"bonus");
        }
        public void Draw(int count,int who=0){
            if(PresentingDraw||modal!=Modal.Draw||Running||(count!=1&&count!=10)||Collection.stamps<count)return;
            var next=Collection.Copy();
            var results=new DrawAward[count];
            for(int i=0;i<count;i++)results[i]=CollectionRules.Draw(next,draws,who);
            ApplyCollection(next,results);
        }
        public void Dress(int who,int id){
            if(modal!=Modal.Characters||Running||who<0||who>2||id < -1||id>=NightData.Outfits.Length)return;
            if(id>=0&&(id%3!=who||!Collection.OwnsSkin(id)))return;
            var next=Collection.Copy();
            for(int n=who;n<NightData.Outfits.Length;n+=3)next.wearing&=~(1<<n);
            if(id>=0)next.wearing|=1<<id;
            ApplyCollection(next);
        }
        public void Improve(int i,bool skin){
            if(modal!=Modal.Characters||Running||i<0||i>2||!Unlocked(i))return;
            if(skin){Dress(i,Collection.Dressed(i)?-1:i);return;}
            var next=Collection.Copy();
            {
                int cost=CollectionRules.Cost(next.levels[i]);
                if(next.levels[i]>=CollectionRules.MaxLevel||next.pages<cost)return;
                next.pages-=cost;next.levels[i]++;
            }
            ApplyCollection(next);
        }
        public bool PendingSave { get; private set; }
        public bool ChallengeUnlocked { get; private set; }
        public bool finishing => clock.Finishing;
        public float now => clock.Now;
        public float toastEnd => clock.ToastEnd;
        public int preview => UI.Preview;
        public int choice => UI.Choice;
        public void PreviewRoute(int index) { if (view==View.Map && run.step==2 && !run.Flower && (index==2||index==3)) UI.Preview=index; }
        public void Select(int index) { if (index>=-1 && index<3) UI.Choice=index; }
        public Action retry { get; private set; }
        Action queued;
        public bool Busy => queued != null;
        public void Queue(Action command) { if (!Busy) queued = command; }
        public GameManager(DataManager data, IAudioService sound, bool muted, bool showTitle=false)
        {
            this.data = data;
            this.sound = sound;
            this.muted = muted;
            battle = new BattlePresenter(this);
            sound.SetMuted(muted);
            if(showTitle)Go(View.Title);else Home();
        }

        public void DelayResult(float extra=0) => clock.DelayResult(extra);
        public event Action<bool> MuteChanged;
        public void Sfx(string id)=>sound.Play(id);
        public void ToggleMute(){muted=!muted;sound.SetMuted(muted);MuteChanged?.Invoke(muted);}
        public bool Running=>run!=null&&view!=View.Home&&view!=View.History&&view!=View.End;
        void Go(View next){
            retry=null;
            clock.HideToast();
            if(next!=View.Fight)fight=null;
            if(next!=View.Side)side=null;
            UI.Show(next, run?.step == 2 ? 2 : 0);
        }
        public void Home(){
            PendingSave=false;ChallengeUnlocked=false;
            State.Publish(null);available=null;broken=false;loadError="";clock.ClearResult();
            Go(View.Home);
            try{
                Collection=data.Collection();
                ChallengeUnlocked=data.StoryCleared();
                available = data.Load();
                if(ChallengeUnlocked && available?.trip?.mode==RunMode.Story)available.trip.team=7;
            }catch(Exception ex){broken=ex is InvalidDataException||ex is ArgumentException;loadError=ex.Message;}
        }
        public void ShowHistory(){
            history.Clear();
            try{history.AddRange(data.History());Go(View.History);}
            catch(Exception e){Problem(e,null);}
        }
        public void StartRequested(){
            if(Running)return;
            if(loadError!=""&&!broken){Home();return;}
            UI.SetOverlay(Modal.Modes);
        }
        public void StartMode(RunMode mode){
            if(Running||!NightRoute.CanStart(mode,ChallengeUnlocked))return;
            var r=NightRoute.Start(Guid.NewGuid().GetHashCode()&int.MaxValue,mode,ChallengeUnlocked);
            PendingSave=true;
            Resume(r);
            Sfx("open");
        }
#if UNITY_EDITOR || RAINPOST_TESTS
        // Only the compatibility suite creates v3/v4 saves.
        public void StartRun(bool expanded){
            int seed=Guid.NewGuid().GetHashCode()&int.MaxValue;
            var r=expanded?NightRoute.New(seed):new Run {seed=seed,ev=new System.Random(seed^183).Next(Catalog.Events.Count)};
            try { data.Start(r,broken); }
            catch(Exception ex) { Problem(ex,null); return; }
            Resume(r);
            Sfx("open");
        }
#endif
        public void Resume(Run r){
            if(r==null||r.expanded||r.trip?.mode==RunMode.Challenge&&!ChallengeUnlocked)return;
            NightRoute.ExtendChallenge(r);
            if(r.trip!=null)r.trip.collection=Collection;
            clock.ClearResult();
            State.Publish(r);
            var screen = Scenes.Resolve(r);
            if (screen == View.Fight) fight = BattleManager.Start(r);
            Go(screen);
            if(screen==View.Fight&&fight.Done)DelayResult();
        }
        void Problem(Exception ex,Action next){
            error=ex.Message;retry=next;UI.SetOverlay(Modal.Problem);

        }
        public void Note(string text,float duration=2){toast=text;clock.ShowToast(duration);}
        // Every change is staged on a copy. Publish only after a successful commit.
        void Commit(Run next,Action after=null){
            if(next.id!=run.id||next.revision!=run.revision)return;
            next.revision++;
            Action save=null;
            save=()=>{
                try{
                    if(PendingSave)next.Validate(next.id,next.revision);
                    else data.Save(next);
                }
                catch(Exception ex){Problem(ex,save);return;}
                if(after==null)Resume(next);
                else { State.Publish(next); after(); }
            };
            save();
        }
        public void ToMap(Run r){r.phase="Map";Commit(r);}
        public void Travel(int col){
            var r=NightRoute.Enter(run,col);
            if(r!=null){Commit(r);Sfx("open");}
        }
        public void Equip(int partner){
            if(view!=View.Map||partner<0||partner>2||(run.trip.team&(1<<partner))==0)return;
            var r=run.Copy();r.trip.partner=partner;Commit(r);Sfx("select");
        }
        public void Visit(int slot){
            var r=run.Copy();
            if(view!=View.Station||!Market.Act(r,slot)){Note("条件不满足，请检查余额、背包和当前状态");return;}
            string msg=r.deck.Count>run.deck.Count?"获得 "+Combat.Name(r.deck[r.deck.Count-1]):"";
            if(r.trip.charms.Count>run.trip.charms.Count)msg+="  获得 "+NightData.Names[r.trip.charms[r.trip.charms.Count-1]];
            if(run.trip.stop==Stop.Phone&&slot< -1)msg=slot==Market.NightClean?"已移除诅咒牌":slot==Market.NightShield?"终战首轮护盾 +6":"终战首轮多抽一张";
            if(run.trip.stop==Stop.Mailbox&&slot>=0)msg="换得 "+Combat.Name(r.deck[slot])+"＋";
            if(run.trip.stop==Stop.Booth&&slot==1)msg="已获得情报，下场战斗首轮额外查验一件";
            if(run.trip.stop==Stop.Fog&&slot==3)msg="已排除一个错误地址";
            if(run.trip.stop>=Stop.Booth&&r.trip.stop==Stop.Battle)msg="遭遇伏击！";
            Commit(r);Sfx("stamp");
            if(msg!=""&&run==r)Note(msg);
        }
        public void GoOut(){
            var r=MapManager.Enter(run,preview);
            Commit(r);Sfx("open");
        }
        public IMiniGame Practice {get;private set;}
        public void OpenHoist(){
            if(view==View.Home && modal==Modal.None)
                Practice=new HoistGame(Environment.TickCount){OnCue=SideCue};
        }
        public void OpenPractice(){
            if(view==View.Home && modal==Modal.None)
                Practice=new DepotGame { OnCue=SideCue };
        }
        public void ClosePractice()=>Practice=null;
        void SideCue(int n)=>Sfx(n==0?"tick":n==2?"bonus":n>0?"good":"miss");
        public void StartSide()=>EnterSide(MiniGameManager.Start(run.route,run.trip==null?run.seed:NightRoute.Seed(run,run.step)));
        void EnterSide(IMiniGame model){
            side=model;
            side.OnCue=SideCue;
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
        public void ReturnHome(){
            if(!PendingSave){Commit(run.Copy(),Home);return;}
            var checkpoint=run.Copy();
            Action save=null;
            save=()=>{
                try{data.Start(checkpoint,broken);}
                catch(Exception ex){Problem(ex,save);return;}
                Home();
            };
            save();
        }
        public void SignLetter(){
            if(view==View.Letter)Finish(run.Copy(),true);
        }
        public void FinishCombat(){
            clock.ClearResult();
            var result = BattleManager.Resolve(run, fight);
            if (!fight.Won) { Finish(result, false); return; }
            if (result.phase == "Letter") { Commit(result); Sfx("open"); return; }
            Sfx("win");
            Commit(result);
        }
        public void TakeChoice(){
            if(view!=View.Choose && (view!=View.Relic || choice<0))return;
            var next = BattleManager.TakeReward(run, view, choice);
            Sfx("stamp");
            Commit(next);
        }
        void Finish(Run r,bool win){
            r.win=win;r.when=DateTime.Now.ToString("yyyy.MM.dd  HH:mm");
            var loot=CollectionRules.Loot(r);
            CollectionData next=null;
            if(loot.pages>0){
                next=Collection.Copy();
                next.pages+=loot.pages;next.stamps+=loot.stamps;next.revision++;
            }
            Action finish=null;
            finish=()=>{
                try{data.Finish(r,PendingSave,next);}
                catch(Exception ex){Problem(ex,finish);return;}
                if(next!=null)Collection=next;
                ChallengeUnlocked|=r.StoryClear;
                if(!PendingSave)available=null;
                PendingSave=false;
                State.Publish(r);Go(View.End);Sfx(win?"win":"lose");
            };
            finish();
        }
        public void OnApplicationFocus(bool focused){
            if(!focused&&modal==Modal.None&&(view==View.Side||view==View.Fight)&&!finishing)UI.SetOverlay(Modal.Pause);
        }
        public void Tick(float dt, bool escape, bool mute, int move, int button, bool cancel, bool endTurn)
        {
            if(queued!=null){var a=queued;queued=null;a();return;}
            if(escape){Escape();return;}
            if(mute)ToggleMute();
            if(!clock.Advance(dt, modal!=Modal.None))return;
            Practice?.Advance(dt,0,-1);
            if(view==View.Side){side.Advance(dt,move,button);if(side.Finished)PaySide();}
            if(view==View.Fight){
                if(finishing){if(clock.ResultDue)FinishCombat();}
                else if(battle.Strike!=null)battle.AdvanceStrike();
                else if(cancel)battle.ResetFight();
                else if(endTurn)battle.EndTurn();
            }
        }
        public void Escape(){
            if(finishing)return;
            if(PresentingDraw){SkipDelivery();return;}
            if(modal==Modal.Rules||modal==Modal.Credits||modal==Modal.Deck){UI.SetOverlay(UI.Previous);return;}
            if(modal==Modal.Redirect){battle.Confirm(false);return;}
            if(modal==Modal.QuitRun){UI.SetOverlay(Modal.Pause);return;}
            if(modal==Modal.Problem){if(retry==null)Home();return;}
            if(modal!=Modal.None){UI.SetOverlay(Modal.None);return;}
            if(view==View.History||view==View.End){Home();return;}
            if(view==View.Home && Practice!=null){ClosePractice();return;}
            if(view==View.Home)Open(Modal.Settings);
            else if(Running)UI.SetOverlay(Modal.Pause);
        }
        public void Open(Modal m){
            if(m==Modal.Draw){DrawResults=Array.Empty<DrawAward>();PresentingDraw=false;}
            UI.SetOverlay(m,!(modal==Modal.Deck&&m==Modal.Rules));
        }
    }
}
