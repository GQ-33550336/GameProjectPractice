namespace RainPost
{
    public sealed class BattlePresenter
    {
        readonly GameManager game;
        Combat fight => game.fight;
        public EnemyStrike Strike { get; private set; }
        public float LastDeal { get; private set; } = float.NegativeInfinity;
        public const float PhaseDuration = 1.75f;
        public float PhaseAge => game.now - phaseStart;
        public bool ChangingPhase => PhaseAge < PhaseDuration;
        float phaseStart = float.NegativeInfinity;
        float readyAt, nextImpact;
        Combat observed;
        public event System.Action<float,int,int,bool> EnemyHit;
        void OnHit(int damage,int absorbed,bool broken)
        {
            float impact=System.Math.Max(game.now,nextImpact);
            nextImpact=impact+.135f;
            readyAt=System.Math.Max(readyAt,impact+.23f);
            EnemyHit?.Invoke(impact,damage,absorbed,broken);
        }
        public BattlePresenter(GameManager game)
        {
            this.game = game;
            game.UI.ScreenChanged += _ => {
                Strike = null;
                phaseStart = float.NegativeInfinity;
                readyAt = nextImpact = 0;
                if(observed!=null)observed.EnemyHit-=OnHit;
                observed=fight;
                if(observed!=null)observed.EnemyHit+=OnHit;
                LastDeal = float.NegativeInfinity;
            };
        }

        public void EndTurn()
        {
            if (ChangingPhase || Strike != null || fight.Done) return;
            if (!fight.Signed) { game.Note("还差一份签收"); return; }
            ResetFight();
            Strike = new EnemyStrike(fight, System.Math.Max(game.now, readyAt));
        }

        internal void AdvanceStrike()
        {
            var strike = Strike;
            float time = game.now - strike.Start;
            if (time < 0) return;
            if (!strike.Started)
            {
                strike.Started = true;
                game.Sfx("charge" + (fight.Enemy<3?fight.Enemy:fight.Enemy%2*2));
            }
            if (!strike.Resolved && time >= EnemyStrike.Impact)
            {
                strike.Resolve(fight);
                if(fight.Tower&&!fight.Delayed)game.Sfx("bonus");
                game.Sfx(strike.Damage == 0 ? "block" : "hit");
                if (strike.Broken) game.Sfx("shatter");
            }
            if (time < EnemyStrike.Duration) return;
            Strike = null;
            if (fight.Done) { game.FinishCombat(); return; }
            bool previousPhase = fight.Phase;
            fight.DealNextTurn();
            if(fight.Done){game.DelayResult();return;}
            if (!previousPhase && fight.Phase)
            {
                phaseStart = game.now;
                LastDeal = phaseStart + PhaseDuration - .3f;
                game.Sfx("shatter");
                return;
            }
            LastDeal = game.now;
            game.Sfx("turn");
        }
        public bool OriginalSelf {get;private set;}
        public void Sign(bool self) {
            if(Strike!=null||fight.Done||fight.Signed)return;
            if(fight.Redirects>0&&parcel>=0&&parcel<3&&fight.Known[parcel]==0){
                OriginalSelf=self;game.Open(Modal.Redirect);return;
            }
            Act(fight.Sign(parcel,self),"stamp");
        }
        public void Confirm(bool change){
            if(game.modal!=Modal.Redirect)return;
            game.UI.SetOverlay(Modal.None);
            if(change)fight.Redirect();
            Act(fight.Sign(parcel,OriginalSelf^change),"stamp");
        }
        public void Item(int slot){if(Strike==null&&!fight.Done)Act(fight.UseItem(slot),"bonus");}
        public void Ticket() { if(Strike!=null)return; aim = aim == -2 ? -1 : -2; parcel = -1; }
    public int parcel { get => game.UI.Parcel; private set => game.UI.Parcel=value; }
    public int aim { get => game.UI.Aim; private set => game.UI.Aim=value; }

    public void ResetFight(){parcel=aim=-1;}
    public void Act(bool ok,string cue){
        if(!ok){game.Note(fight.Message);return;}
        game.Sfx(cue);ResetFight();
        if(fight.Done){game.DelayResult(System.Math.Max(0,readyAt-game.now-.5f));}
    }
    // Notify only after a successful play. Selecting an inspection target costs nothing.
    public event System.Action<int,int,int,bool> CardPlayed;
    void Play(int index,int target,string cue){
        int count=fight.Hand.Count;
        if(index<0 || index>=count)return;
        int id=fight.Hand[index];
        int before=fight.EnemyHp+fight.EnemyShield;
        // Sparks from a played card reach the opponent at 610 ms. Black mail hits immediately.
        float previous=nextImpact;
        nextImpact=System.Math.Max(previous,game.now+.61f);
        bool ok=fight.Play(index,target);
        if(before==fight.EnemyHp+fight.EnemyShield)nextImpact=previous;
        if(ok)readyAt=System.Math.Max(readyAt,game.now+.61f);
        if(ok)CardPlayed?.Invoke(id,index,count,fight.EnemyHp+fight.EnemyShield<before);
        Act(ok,cue);
    }
    public void PickCard(int i){
        if(Strike!=null)return;
        var why=fight.CardBlock(i);
        if(why!=""){game.Note(why);return;}
        if(Combat.Targeted(fight.Hand[i])){parcel=-1;aim=aim==i?-1:i;game.Sfx("click");}
        else Play(i,-1,"card");
    }
    public void PickParcel(int i){
        if(Strike!=null)return;
        if(aim==-1){parcel=i;game.Sfx("click");return;}
        if(aim==-2)Act(fight.UseTicket(i),"inspect");
        else Play(aim,i,"inspect");
    }
    }
}
