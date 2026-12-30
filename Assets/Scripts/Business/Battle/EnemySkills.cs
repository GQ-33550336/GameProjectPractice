using System;
namespace RainPost {
    public sealed partial class Combat {
        // Same stable IDs as GameRules.Install. No rolls while inspecting a skill.
        static readonly (string name,string effect,int mail)[] Skills={
            ("恶作剧回信","你自己签收包裹后，夏弥下一轮攻击 +2。",0),
            ("连锁验票","每个偶数轮开始时，验票机获得 3 点额外护盾。",19),
            ("夜幕交接","生命降至 33 或以下后，下轮进入第二阶段。进入时获得 4 点护盾，此后攻击 +2。",0),
            ("废件回收","每塞入一份破损包裹，下一轮获得 2 点护盾。",18),
            ("破空俯冲","第一轮攻击 +2。挡住首轮攻势后，俯冲不会再次触发。",17),
            ("雨中续航","偶数轮开始时恢复 4 点生命。若实际恢复了生命，本轮攻击 +1。",16),
            ("墨迹封印","每轮起手抽牌后，若手中有异常邮件，获得 4 点护盾。",20),
            ("蓄势冲锋","每三轮发动一次冲锋。若上一轮的护盾未被打破，冲锋攻击 +3。",18),
            ("终雨裁决","生命降至 60 或以下后，下轮进入第二阶段。攻击 +5，奇数轮额外获得 3 点护盾。",0),
            ("镜面复写","下轮模仿你的最后一张牌：复制伤害或护盾，查验牌会遮住邮戳。若未出牌，倒影获得 3 点护盾。",0),
            ("双重签收","每轮从 3 件普通包裹和 1 件特殊包裹中处理两件。可以分别自收或转交。",0),
            ("午夜六响","第三响后攻击 +3，第六响额外攻击 +18。第 2、4 轮自收带钟标记的包裹可暂停一次钟响。",0),
            ("零点封缄","一阶段每三轮攻击 +3。生命最低降至 72，下轮变身并获得 8 盾。二阶段攻击 +5，若上轮自收，攻击再 +3。",0)
        };
        (string name,string effect,int mail) Skill=>Skills[Enemy];
        public string SkillName=>Trip==null?"攻击节奏":Skill.name;
        public string SkillEffect=>Trip==null?$"下一轮基础攻击 {Opponent.Turn(Turn+1).attack}，基础护盾 {Opponent.Turn(Turn+1).guard}。":Skill.effect;
        public string SkillResult {get;private set;}
        bool WillInject=>Trip!=null&&(Enemy==Journey.Postmaster?Phase&&anomalies<4:anomalies<3&&(Enemy==8?Phase:Skill.mail!=0&&Turn%2==0));
        public string SkillMail {
            get {
                if(Enemy==Journey.Postmaster)return $"第二阶段每轮结束塞入一封破损包裹（{anomalies}/4）";
                if(Trip==null||Skill.mail==0&&Enemy!=8)return "";
                string when=Enemy==8?"第二阶段每轮":"偶数轮";
                string what=Enemy==8?"随机异常邮件":Name(Skill.mail);
                return when+"结束时将"+what+"放入"+(Enemy==3?"弃牌堆":"抽牌堆")+
                    $"（{anomalies}/3）";
            }
        }
        public string SkillStatus=>Trip==null?$"第 {Turn} 轮":PhasePending?"下轮进入第二阶段":
            IsMirror&&Echo!=""?"本轮复写 · "+Echo:SkillResult;

        void ApplyEnemySkill(bool enteringPhase,bool keptShield,bool signedSelf){
            if(Tower)return;
            SkillResult="本轮未触发";
            if(Trip==null)return;
            if(Warehouse){SkillResult="本轮特殊件 · "+SpecialName;return;}
            void GuardBonus(int amount){
                EnemyShield+=amount;
                SkillResult="本轮护盾 +"+amount;
            }
            void Power(int amount){
                Attack+=amount;
                SkillResult="本轮攻击 +"+amount;
            }
            switch(Enemy){
                case 0:if(signedSelf)Power(2);break;
                case 1:if(Turn%2==0)GuardBonus(3);break;
                case 2:
                    if(enteringPhase){GuardBonus(4);SkillResult="进入第二阶段 · 护盾 +4，攻击 +2";}
                    else if(Phase)SkillResult="第二阶段 · 攻击 +2";
                    break;
                case 3:if(Injected!=0)GuardBonus(2);break;
                case 4:if(Turn==1)Power(2);break;
                case 5:
                    if(Turn%2!=0)break;
                    int heal=Math.Min(4,EnemyMax-EnemyHp);
                    if(heal>0){
                        EnemyHp+=heal;Attack++;
                        SkillResult=$"本轮恢复 {heal} 点生命，攻击 +1";
                    }else SkillResult="生命已满";
                    break;
                case 6:if(CardsInHand.Exists(id=>id>=16&&id<=25))GuardBonus(4);break;
                case 7:if(Turn%3==0&&keptShield)Power(3);break;
                case 8:
                    if(!Phase)break;
                    if(Turn%2!=0)GuardBonus(3);
                    SkillResult=Turn%2!=0?"第二阶段 · 攻击 +5，护盾 +3":"第二阶段 · 攻击 +5";
                    break;
                case Journey.Postmaster:
                    if(!Phase){
                        if(Turn%3==0)Power(3);
                        SkillResult=Turn%3==0?"零点重锤 · 攻击 +3":"封缄 · 生命下限 72";
                    }else{
                        if(enteringPhase)GuardBonus(8);
                        if(signedSelf)Power(3);
                        SkillResult=(enteringPhase?"破封 · 护盾 +8    ":"")+(signedSelf?"追缴 · 攻击 +8":"追缴 · 攻击 +5");
                    }
                    break;
                case StoryRoute.Mirror:if(Turn>1&&echoCard==0)GuardBonus(3);break;
            }
        }
    }
}
