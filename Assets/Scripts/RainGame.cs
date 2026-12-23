using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
    [Serializable]
    public class Run {
        public int version=3,revision,seed,step,hp=50,tickets,relic,ev,shield,draw,ap,score,gainedHp,gainedTickets;
        public int[] offers=new int[0],rounds=new int[3];
        public List<int> deck=new List<int>(Combat.StarterDeck);
        public string id=Guid.NewGuid().ToString("N"),phase="Intro",route="",grade="",stats="",when="";
        public bool skip,win;
        public float seconds;
        public Run Copy()=>JsonUtility.FromJson<Run>(JsonUtility.ToJson(this));
        public void Validate(string key,int rev) {
            if(version!=3||id!=key||revision!=rev||step<0||step>5||hp<1||hp>50||tickets<0||tickets>3
               ||deck==null||deck.Count<10||deck.Count>12||deck.Exists(i=>i<1||i>15)||ev<0||ev>3||relic<0||relic>3
               ||rounds==null||rounds.Length!=3||!new HashSet<string>{"Intro","Map","Inside","Choose","Relic","Letter","Receipt"}.Contains(phase)
               ||phase=="Choose"&&(offers==null||offers.Length!=3||Array.Exists(offers,a=>a<6||a>15))
               ||step==5&&phase!="Letter"||step>=3&&route!="Sort"&&route!="Van")
                throw new InvalidDataException("存档格式异常或版本不兼容。");
            var test=new List<int>(deck);
            foreach(int card in Combat.StarterDeck)if(!test.Remove(card))throw new InvalidDataException("存档的牌组不完整。");
        }
    }
    public partial class RainGame:MonoBehaviour {
        enum View {Home,Intro,Map,Fight,Choose,Relic,Event,SideRules,Side,Receipt,Letter,End,History}
        enum Modal {None,Pause,Rules,QuitRun,Replace,Problem,Deck,Credits}
        View view;
        Modal modal,previous;
        Run run,available;
        Combat fight;
        SideGame side;
        PostStore store;
        PostAudio sound;
        List<Run> history=new List<Run>();
        string dbPath,error="",loadError="",toast="";
        bool broken,muted,helpInPause,finishing;
        float now,entered,elapsed,toastEnd,finishAt;
        int preview,dialog,choice=-1,historyPage;
        Action retry,queued;
        static readonly string[] Stations={"便利店","街角避雨棚","分岔路口","无人车站","雨幕剧场","雨幕剧场"};
        static readonly string[] Relics={"无","旧雨衣","黄铜放大镜","末班车票"};
        static readonly string[] Gifts={"","每轮开始时，获得 2 点护盾。","每轮自动查验一件包裹，触发查验效果。","战斗前两轮各多 1 点行动力。"};
        static readonly string[] RelicArt={"","coat","glass","ticket"};
        static string Clock(float seconds)=>$"{(int)seconds/60:00}:{(int)seconds%60:00}";
        static string Route(Run r)=>r.route=="Van"?"失控的邮车":r.route=="Sort"?"午夜分拣中心":"未选择支线";
        static string Node(Run r)=>r.step==2&&!string.IsNullOrEmpty(r.route)?Route(r):Stations[r.step];
        static string MiniScore(Run r)=>string.IsNullOrEmpty(r.grade)?"未挑战":r.grade+" 级  ·  "+r.score+" 分";
        void Awake(){
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            dbPath=Path.Combine(Application.persistentDataPath,"delivery-v3.sqlite");
            ConfigureTesting();
            store=new PostStore(dbPath);
            sound=new PostAudio(gameObject);
            muted=PlayerPrefs.GetInt("Mute",0)==1; sound.SetMuted(muted);
            Cue=sound.Play;
            Home();
            StartTests();
        }
        partial void ConfigureTesting();
        partial void StartTests();
        void OnDestroy(){sound?.Dispose();Cue=null;}
        void Sfx(string id)=>sound.Play(id);
        void ToggleMute(){muted=!muted;sound.SetMuted(muted);PlayerPrefs.SetInt("Mute",muted?1:0);PlayerPrefs.Save();}
        bool Running=>run!=null&&view!=View.Home&&view!=View.History&&view!=View.End;
        void Go(View next){
            view=next;modal=Modal.None;entered=now;choice=-1;dialog=0;toastEnd=-1;
            preview=run!=null&&run.step==2?2:0;
            if(next!=View.Fight)fight=null;
            if(next!=View.Side)side=null;
        }
        void Home(){
            run=null;available=null;broken=false;loadError="";finishing=false;
            Go(View.Home);
            try{
                if(store.Read(out string json,out var id,out int rev)){
                    var saved=JsonUtility.FromJson<Run>(json);
                    if(saved==null)throw new InvalidDataException("无法读取当前进度。");
                    saved.Validate(id,rev);available=saved;
                }
            }catch(Exception ex){broken=ex is InvalidDataException||ex is ArgumentException;loadError=ex.Message;}
        }
        void ShowHistory(){
            history.Clear();historyPage=0;
            try{foreach(var json in store.ListHistory(100)){var r=JsonUtility.FromJson<Run>(json);if(r!=null&&r.step>=0&&r.step<=5)history.Add(r);}Go(View.History);}
            catch(Exception e){Problem(e,null);}
        }
        void StartRequested(){
            if(available!=null||broken)modal=Modal.Replace;
            else if(loadError!="")Home();
            else Fresh();
        }
        void Fresh(){
            int seed=Guid.NewGuid().GetHashCode()&int.MaxValue;
            var r=new Run {seed=seed,ev=new System.Random(seed^183).Next(4)};
            Action start=null;
            start=()=>{
                try{
                    if(broken)store.Recover(r.id,0,JsonUtility.ToJson(r));
                    else store.Save(r.id,0,JsonUtility.ToJson(r),true);
                    Resume(r);Sfx("open");
                }catch(Exception ex){Problem(ex,null);}
            };
            start();
        }
        void Resume(Run r){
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
            Debug.LogWarning("邮局记录："+error);
        }
        void Note(string text,float duration=2){toast=text;toastEnd=now+duration;}
        // Every change is staged on a copy. Publish only after a successful commit.
        void Commit(Run next,Action after=null){
            if(next.id!=run.id||next.revision!=run.revision)return;
            next.revision++;next.seconds=elapsed;
            Action save=null;
            save=()=>{
                try{next.Validate(next.id,next.revision);store.Save(next.id,next.revision,JsonUtility.ToJson(next));}
                catch(Exception ex){Problem(ex,save);return;}
                run=next;modal=Modal.None;
                if(after==null)Resume(next);else after();
            };
            save();
        }
        void ToMap(Run r){r.phase="Map";Commit(r);}
        void GoOut(){
            var r=run.Copy();r.phase="Inside";
            if(r.step==2)r.route=preview==3?"Van":"Sort";
            Commit(r);Sfx("open");
        }
        void Inside(){
            if(run.step==1){Go(View.Event);return;}
            if(run.step==2){Go(View.SideRules);return;}
            int enemy=run.step==0?0:run.step==3?1:2;
            fight=new Combat(enemy,run.seed,run.deck,run.hp,run.tickets,run.relic,run.shield,run.draw,run.ap);
            Go(View.Fight);ResetFight();
        }
        void StartSide(){
            side=new SideGame(run.route=="Van",run.seed^15453);
            side.OnCue=n=>Sfx(n==0?"tick":n==2?"bonus":n>0?"good":"miss");
            Go(View.Side);
        }
        void PaySide(){
            var r=run.Copy();
            r.grade=side.Grade;r.score=side.Score;r.stats=side.Stats;r.phase="Receipt";r.step=3;
            r.gainedHp=Math.Min(50-r.hp,r.grade=="S"?6:r.grade=="A"?4:0);
            r.gainedTickets=Math.Min(3-r.tickets,r.grade=="S"?2:r.grade=="C"?0:1);
            r.hp+=r.gainedHp;r.tickets+=r.gainedTickets;
            Sfx("bonus");Commit(r);
        }
        void FinishCombat(){
            finishing=false;
            var r=run.Copy();
            r.hp=fight.Hp;r.tickets=fight.Tickets;r.shield=r.ap=r.draw=0;
            r.rounds[fight.Enemy]=fight.Turn;
            if(!fight.Won){Finish(r,false);return;}
            if(r.step==4){r.phase="Letter";r.step=5;Commit(r);Sfx("open");return;}
            var random=new System.Random(unchecked(r.seed^((r.step+1)*59999)));
            var pool=new List<int>();for(int i=6;i<=15;i++)pool.Add(i);
            r.offers=new int[3];
            for(int i=0;i<3;i++){int j=random.Next(pool.Count);r.offers[i]=pool[j];pool.RemoveAt(j);}
            r.phase="Choose";Sfx("win");Commit(r);
        }
        void TakeChoice(){
            if(view!=View.Choose&&view!=View.Relic)return;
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
                try{store.Finish(r.id,JsonUtility.ToJson(r),r.revision);}
                catch(Exception ex){Problem(ex,finish);return;}
                run=r;available=null;Go(View.End);Sfx(win?"win":"lose");
            };
            finish();
        }
        void OnApplicationFocus(bool focused){
            if(!focused&&modal==Modal.None&&(view==View.Side||view==View.Fight)&&!finishing)modal=Modal.Pause;
        }
        void Update(){
            float dt=Time.unscaledDeltaTime;
            sound.Tick(dt,view==View.End&&run.win,modal!=Modal.None);
            if(queued!=null){var a=queued;queued=null;a();return;}
            if(Input.GetKeyDown(KeyCode.Escape)){Escape();return;}
            if(Input.GetKeyDown(KeyCode.M))ToggleMute();
            if(modal!=Modal.None)return;
            now+=dt;
            if(Running)elapsed+=dt;
            if(view==View.Side){side.Tick(dt);if(side.Finished)PaySide();}
            if(view==View.Fight){
                if(finishing){if(now>=finishAt)FinishCombat();}
                else FightKeys();
            }
        }
        void Escape(){
            if(finishing)return;
            if(modal==Modal.Rules||modal==Modal.Credits||modal==Modal.Deck){modal=previous;return;}
            if(modal==Modal.QuitRun){modal=Modal.Pause;return;}
            if(modal==Modal.Problem){if(retry==null)Home();return;}
            if(modal!=Modal.None){modal=Modal.None;return;}
            if(view==View.History||view==View.End){Home();return;}
            if(Running)modal=Modal.Pause;
        }
        void Open(Modal m){previous=modal;modal=m;}
#if RAINPOST_TESTS
        int paints;
#endif
        void OnGUI(){
#if RAINPOST_TESTS
            if(Event.current.type==EventType.Repaint)paints++;
#endif
            if(Event.current.type==EventType.Layout)return;
            var m=GUI.matrix;var color=GUI.color;
            Begin();
            var overlay=modal;
            Active=overlay==Modal.None&&!finishing&&queued==null;
            Background();
            switch(view){
                case View.Home:Menu();break;
                case View.Intro:Story();break;
                case View.Map:Map();break;
                case View.Fight:DrawFight();break;
                case View.Event:EventPage();break;
                case View.Choose:case View.Relic:Reward();break;
                case View.SideRules:SideRules();break;
                case View.Side:side.Draw(Active);break;
                case View.Receipt:Receipt();break;
                case View.Letter:Letter();break;
                case View.End:Result();break;
                case View.History:History();break;
            }
            if(Running&&Btn(1502,24,66,56,"","pause",0,true,27))modal=Modal.Pause;
            if(toastEnd>now&&modal==Modal.None){
                float w=Mathf.Min(1100,60+toast.Length*24);
                Box(800-w/2,97,w,52,Fade(Black,.98f),12);
                Txt(800-w/2,97,w,52,toast,21,Gold);
            }
            if(overlay!=Modal.None){Active=queued==null;Overlay();}
            GUI.color=color;GUI.matrix=m;
        }
    }
}
