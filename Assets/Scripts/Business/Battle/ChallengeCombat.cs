using System;
namespace RainPost {
    public sealed partial class Combat {
        public bool Warehouse=>Enemy==10;
        public bool Tower=>Enemy==11;
        public int FirstParcel {get;private set;}=-1;
        public bool FirstSelf {get;private set;}
        public bool Handled(int slot)=>slot==FirstParcel||slot==SignedIndex;
        public int Bells {get;private set;}
        public int SlowParcel {get;private set;}=-1;
        public bool Delayed {get;private set;}
        const int MidnightAttack=18;
        int pendingAp,wet=-1;
        int Special=>(Turn-1)%4;
        static readonly string[] ParcelNames={"破损怀表","生锈钥匙","受潮的信","空白信件"};
        public string SpecialName=>ParcelNames[Special];
        public string SpecialText=>ParcelEffects[Special];
        static readonly string[] ParcelEffects={"自收下轮行动力 −1，转交敌攻 −3","自收获得 5 盾，转交敌盾 +5","自收随机牌费用 +1，转交敌攻 −2","没有效果"};
        public int HandCost(int index)=>Cost(Hand[index])+(wet==index?1:0);
        void ChallengeRound(){
            FirstParcel=-1;wet=-1;
            if(Warehouse){Ap=Math.Max(0,Ap-pendingAp);pendingAp=0;}
            if(!Tower)return;
            Delayed=false;
            SlowParcel=Turn==2||Turn==4?Roll(93,3):-1;
            if(Bells>=3)Attack+=3;
            if(Bells==5)Attack+=MidnightAttack;
            SkillResult=Bells==5?"本轮第六响 · 已计入额外 18 点攻击":Bells>=3?"钟声强化 · 攻击 +3":"已响 "+Bells+" 次";
        }
        void SpecialDelivery(bool self){
            switch(Special){
                case 0:if(self)pendingAp=1;else Attack=Math.Max(0,Attack-3);break;
                case 1:if(self)Guard(5);else EnemyShield+=5;break;
                case 2:
                    if(!self)Attack=Math.Max(0,Attack-2);
                    else if(Hand.Count>0)wet=Roll(94,Hand.Count);
                    break;
            }
            Message=SpecialName+(self?" · 自己签收":" · 转交对手");
        }
        void RecordDelivery(int slot,bool self){
            if(Warehouse&&FirstParcel<0){FirstParcel=slot;FirstSelf=self;}
            if(Tower&&self&&slot==SlowParcel)Delayed=true;
        }
        void RemoveWetSlot(int index){
            if(index==wet)wet=-1;
            else if(index<wet)wet--;
        }
    }
}
