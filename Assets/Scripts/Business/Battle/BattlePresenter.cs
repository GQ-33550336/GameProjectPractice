namespace RainPost
{
    public sealed class BattlePresenter
    {
        readonly GameManager game;
        Combat fight => game.fight;
        public BattlePresenter(GameManager game) { this.game = game; ResetFight(); }
        public void EndTurn() => Act(fight.EndTurn(),"turn");
        public event System.Action<int,int,int,bool> CardPlayed;
        public event System.Action<float,int,int,bool> EnemyHit;
        void ReportHit(int hp,int shield,float delay=0){
            int lost=hp-fight.EnemyHp,blocked=shield-fight.EnemyShield;
            if(lost>0||blocked>0)
                EnemyHit?.Invoke(game.now+delay,lost,blocked,shield>0&&fight.EnemyShield==0);
        }
        public void Sign(bool self){
            int hp=fight.EnemyHp,shield=fight.EnemyShield;
            bool ok=fight.Sign(parcel,self);
            if(ok)ReportHit(hp,shield);
            Act(ok,"stamp");
        }
        void Play(int i,int target,string cue){
            int hp=fight.EnemyHp,shield=fight.EnemyShield,count=fight.Hand.Count;
            if(i<0||i>=count)return;
            int id=fight.Hand[i];
            bool ok=fight.Play(i,target);
            if(ok){
                CardPlayed?.Invoke(id,i,count,fight.EnemyHp+fight.EnemyShield<hp+shield);
                ReportHit(hp,shield,.54f);
            }
            Act(ok,cue);
        }
        public void Ticket() { aim = aim == -2 ? -1 : -2; parcel = -1; }
    public int parcel { get => game.UI.Parcel; private set => game.UI.Parcel=value; }
    public int aim { get => game.UI.Aim; private set => game.UI.Aim=value; }

    public void ResetFight(){parcel=aim=-1;}
    public void Act(bool ok,string cue){
        if(!ok){game.Note(fight.Message);return;}
        game.Sfx(cue);ResetFight();
        if(fight.Done){game.DelayResult();}
    }
    public void PickCard(int i){
        var why=fight.CardBlock(i);
        if(why!=""){game.Note(why);return;}
        if(Combat.Targeted(fight.Hand[i])){parcel=-1;aim=aim==i?-1:i;game.Sfx("click");}
        else Play(i,-1,"card");
    }
    public void PickParcel(int i){
        if(aim==-1){parcel=i;game.Sfx("click");return;}
        if(aim==-2)Act(fight.UseTicket(i),"inspect");else Play(aim,i,"inspect");
    }
    }
}
