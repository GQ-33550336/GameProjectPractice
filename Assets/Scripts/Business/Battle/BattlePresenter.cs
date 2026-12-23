namespace RainPost
{
    public sealed class BattlePresenter
    {
        readonly GameManager game;
        Combat fight => game.fight;
        public BattlePresenter(GameManager game) { this.game = game; ResetFight(); }
        public void EndTurn() => Act(fight.EndTurn(),"turn");
        public void Sign(bool self) => Act(fight.Sign(parcel,self),"stamp");
        public void Ticket() { aim = aim == -2 ? -1 : -2; parcel = -1; }
    public int parcel { get => game.UI.Parcel; private set => game.UI.Parcel=value; }
    public int aim { get => game.UI.Aim; private set => game.UI.Aim=value; }

    public void ResetFight(){parcel=aim=-1;}
    public void Act(bool ok,string cue){
        if(!ok){game.Note(fight.Message);return;}
        game.Sfx(cue);ResetFight();
        if(fight.Done){game.DelayResult();}
    }
    // Notify only after a successful play. Selecting an inspection target costs nothing.
    public event System.Action<int,int,int,bool> CardPlayed;
    void Play(int index,int target,string cue){
        int count=fight.Hand.Count;
        if(index<0 || index>=count)return;
        int id=fight.Hand[index];
        int before=fight.EnemyHp+fight.EnemyShield;
        bool ok=fight.Play(index,target);
        if(ok)CardPlayed?.Invoke(id,index,count,fight.EnemyHp+fight.EnemyShield<before);
        Act(ok,cue);
    }
    public void PickCard(int i){
        var why=fight.CardBlock(i);
        if(why!=""){game.Note(why);return;}
        if(Combat.Targeted(fight.Hand[i])){parcel=-1;aim=aim==i?-1:i;game.Sfx("click");}
        else Play(i,-1,"card");
    }
    public void PickParcel(int i){
        if(aim==-1){parcel=i;game.Sfx("click");return;}
        if(aim==-2)Act(fight.UseTicket(i),"inspect");
        else Play(aim,i,"inspect");
    }
    }
}
