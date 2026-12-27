using System;
namespace RainPost {
    public sealed partial class Combat {
        public Journey Trip { get; private set; }
        public int Pulse { get; private set; }
        public int Injected { get; private set; }
        CollectionData Stats=>Trip?.collection;
        public bool ReadsMail=>Trip==null||Trip.partner==0;
        public int ChecksLeft=>Trip?.partner==0?CollectionRules.Checks(Stats)-checksUsed:0;
        public bool FreeCheck=>ChecksLeft>0;
        public int Redirects=>Trip?.partner==2?CollectionRules.Changes(Stats)-changesUsed:0;
        public int Preview(int slot)=>Redirects>0&&slot>=0&&slot<3?hidden[slot]:0;
        internal void Redirect(){
            changesUsed++;Pulse++;
            Guard(CollectionRules.ChangeShield(Stats));
        }
        // Adapted from 张浚瀚's eight-stop route (450edb3).
        readonly System.Collections.Generic.List<bool> enhanced=new System.Collections.Generic.List<bool>();
        public bool Enhanced(int i)=>enhanced[i];
        public static string Bonus(int id){
            if(Targeted(id))return "额外查验一件未知包裹";
            if(Card(id).Has("Draw"))return "额外抽 1 张牌";
            if(Card(id).Has("Heal"))return "额外恢复 3 点生命";
            return Defensive(id)?"额外获得 3 点护盾":"额外造成 3 点伤害";
        }
        static bool Defensive(int id)=>Card(id).Has("Shield")||Card(id).Has("Protect")||Card(id).Has("Seal");
        void InspectExtra(){
            int other=Known.IndexOf(0);
            if(other>=0)Inspect(other);
        }
        void Enhance(int id){
            if(Targeted(id))InspectExtra();
            else if(Card(id).Has("Draw"))Draw(1);
            else if(Card(id).Has("Heal"))Heal(3);
            else if(Defensive(id))Guard(3);
            else HitEnemy(3);
        }
        public bool IsMirror=>Enemy==StoryRoute.Mirror||Enemy==StoryRoute.ClassicMirror;
        public string Echo {get;private set;}="";
        int echoCard,echoAttack,echoShield;
        public string Forecast=>echoCard==0?"倒影会模仿本轮最后一张牌":
            "下轮 · "+Name(echoCard)+" → "+(Targeted(echoCard)?"遮住邮戳":echoAttack>0?"攻击 +"+echoAttack:echoShield>0?"护盾 +"+echoShield:"无反应");
        void RecordEcho(int id,int damage,int guard){
            echoCard=id;
            echoAttack=Targeted(id)?0:Math.Max(0,damage);
            echoShield=Targeted(id)||damage>0?0:Math.Max(0,guard);
        }
        void ApplyEcho(){
            Echo="";
            if(!IsMirror||echoCard==0)return;
            Echo=Forecast.Substring("下轮 · ".Length);
            Attack+=echoAttack;EnemyShield+=echoShield;
            if(Targeted(echoCard)){
                if(ReadsMail)Clue="邮戳被冲淡，请用查验牌或券";
                for(int i=0;i<3;i++)Labels[i]="模糊邮戳";
            }
            echoCard=0;
        }
        int checksUsed,changesUsed;
        bool radio,ink,debt,heavy,attacked,playing;
        int anomalies;
        void RoundPowers(){
            if(Trip==null)return;
            if(Trip.flowerCharm&&Turn<=2)Shield+=2;
            radio=Trip.charms.Contains(11);
            ink=heavy=attacked=false;
            if(Trip.partner==2&&Stats?.OwnsWeapon(2)==true){Shield+=6;Pulse++;}
            if(Trip.partner==0&&Stats?.OwnsWeapon(0)==true){Ap++;Pulse++;}
            if(Turn==1){
                if(Trip.charms.Contains(8))Ap++;
                if(Trip.charms.Contains(10))Shield+=8;
            }
            if(Enemy==5&&Turn%2==0)EnemyHp=Math.Min(EnemyMax,EnemyHp+4);
        }
        void OnDraw(int id){
            if(Trip==null)return;
            if(id==20&&!ink){Ap=Math.Max(0,Ap-1);ink=true;}
            if(id==22)Hp=Math.Max(0,Hp-2);
            if(id==23&&!debt){Trip.money=Math.Max(0,Trip.money-3);debt=true;}
            if(id==25&&!attacked)heavy=true;
        }
        void EndPowers(){
            if(Trip==null)return;
            foreach(int id in Hand){
                if(id==18)HitPlayer(3);
                if(id==19)Shield=Math.Max(0,Shield-4);
                if(id==24)Hp=Math.Max(0,Hp-4);
            }
            Injected=0;
            if(anomalies>=3||Turn%2!=0&&!(Enemy==8&&Phase))return;
            switch(Enemy){
                case 1:Injected=19;break;
                case 3:Injected=18;break;
                case 4:Injected=17;break;
                case 5:Injected=16;break;
                case 6:Injected=20;break;
                case 7:Injected=18;break;
                case 8:if(Phase)Injected=16+Roll(8,5);break;
            }
            if(Injected!=0){
                anomalies++;
                if(Enemy==3)discard.Add(Injected);else draw.Add(Injected);
            }
        }
        public bool UseItem(int slot){
            if(Trip==null||Done||slot<0||slot>=Trip.items.Count)return false;
            int id=Trip.items[slot];
            if((id==0||id==7)&&Hp==MaxHp)return Reject("生命已满");
            switch(id){
                case 0:Heal(10);break;
                case 1:Guard(15);break;
                case 2:Ap+=2;break;
                case 3:
                    int target=Known.IndexOf(0);
                    if(Signed||target<0)return Reject("没有可查验的包裹");
                    Inspect(target);break;
                case 4:
                    if(DrawCount+DiscardCount==0)return Reject("没有可抽取的牌");
                    Draw(2);break;
                case 5:
                    int i=CardsInHand.FindIndex(x=>x>=16&&x<=25);
                    if(i<0)return Reject("手中没有异常邮件");
                    enhanced.RemoveAt(i);CardsInHand.RemoveAt(i);ExileCount++;break;
                case 6:HitEnemy(18);break;
                case 7:Heal(20);break;
                default:return false;
            }
            Trip.items.RemoveAt(slot);
            Message=NightData.Names[id]+" · "+NightData.Effects[id];return true;
        }
    }
}
