using System;
using System.Collections.Generic;

namespace RainPost
{
    /// <summary>
    /// One battle. The map owns the permanent deck and commits the final HP and
    /// tickets once. Only a successful command changes gameplay state.
    /// </summary>
    public sealed partial class Combat : BattleState
    {
        // Enemy IDs: 0 = 夏弥, 1 = 失控验票机, 2 = 弥生. The other IDs start at 1.
        public const int Black = 1, Postcard = 2, Umbrella = 3, Star = 4;
        public const int Coat = 1, Glass = 2, Pass = 3;
        public static int[] StarterDeck => RainPost.Catalog.StarterDeck;
        static readonly int[] TeachingHand = { 1,1,2,3,5 };
        EnemyData Opponent => RainPost.Catalog.Enemies[Enemy];
        RelicData Equipment => RainPost.Catalog.Relics[Relic];
        static CardData Card(int id) => RainPost.Catalog.Cards[id];

        static readonly string[] Items = { "未公开", "黑色信封", "晴天明信片", "遗失的雨伞", "星光邮票" };
        static readonly string[] Effects = {
            "先查验，或根据清单与线索推断", "收件人受到 8 点伤害", "收件人恢复 6 点生命",
            "自收立即获得 7 盾，转交使对手下轮多 7 盾", "自收本轮行动力 +1，转交使对手本轮攻击 +4"
        };

        public static string Name(int id) => Card(id).title;
        public static string Desc(int id) => Card(id).description;
        public static int Cost(int id) => Card(id).cost;
        public static bool Targeted(int id) => Card(id).Has("Inspect");
        public static string ItemName(int item) => Items[item];
        public static string ItemDesc(int item) => Effects[item];
        public static string ItemDesc(int item, bool self)
        {
            switch (item)
            {
                case Black: return self ? "自己受 8 点伤害" : "对手受 8 点伤害";
                case Postcard: return self ? "自己恢复 6 点生命" : "对手恢复 6 点生命";
                case Umbrella: return self ? "立即获得 7 点护盾" : "对手下轮护盾 +7";
                case Star: return self ? "本轮行动力 +1" : "对手本轮攻击 +4";
                default: return Effects[0];
            }
        }

        public bool Tutorial => Trip==null?Opponent.tutorial:Trip.mode==RunMode.Story&&Enemy==StoryRoute.Bin;
        public string EnemyName => Opponent.title;
        bool LatePatrol=>Trip?.Rebalanced==true&&Trip.stop==Stop.Battle&&Trip.latePatrol;
        bool GuardedDepot=>Trip?.Rebalanced==true&&Warehouse;
        public int EnemyMax => Opponent.hp+(GuardedDepot?8:LatePatrol?6:0)+(Trip?.bonus>0?(Opponent.hp+4)/5:0);

        public int MaxHp => Trip?.max??50;

        public bool Won => EnemyHp == 0;
        public bool Done => Won || Hp == 0;

        public bool Signed => SignedIndex >= 0 && (!Warehouse||SignedIndex!=FirstParcel);

        public int DrawCount => draw.Count;
        public int DiscardCount => discard.Count;

        readonly int seed;
        readonly Stream deckStream;
        readonly List<int> draw, discard = new List<int>(12);
        int[] hidden;
        int phaseTurns;
        public int PhaseThreshold => Opponent.threshold;
        public int PhaseAttack => Opponent.extraAttack;
        bool CounterPhase => Phase && (Enemy == 2 || Enemy == 8);
        public bool GuardSkill => CounterPhase && (phaseTurns % 2 == 1) == (Enemy == 2);
        public bool Countered => CounterPhase && Signed && Self != GuardSkill;
        public string PhaseSkillName => Enemy == 2
            ? (GuardSkill ? "封缄之印" : "催命回执")
            : (GuardSkill ? "雨幕铁壁" : "雷霆追缉");
        public const int SealGuard = 4, PursuitAttack = 3;
        // Track the temporary layer separately so breaking it cannot strip ordinary armor.
        public int SealLeft { get; private set; }

        public Combat(int enemy, int seed, IEnumerable<int> deck = null, int hp = 50, int tickets = 0,
                      int relic = 0, int bonusShield = 0, int bonusDraw = 0, int bonusAp = 0, Journey trip=null)
        {
            Trip=trip?.Copy();
            if (enemy < 0 || enemy >= RainPost.Catalog.Enemies.Count) throw new ArgumentOutOfRangeException(nameof(enemy));
            if (hp <= 0 || hp > MaxHp) throw new ArgumentOutOfRangeException(nameof(hp));
            if (tickets < 0 || tickets > 3) throw new ArgumentOutOfRangeException(nameof(tickets));
            if (relic < 0 || relic >= RainPost.Catalog.Relics.Count) throw new ArgumentOutOfRangeException(nameof(relic));
            Enemy = enemy;
            EnemyHp = EnemyMax;
            Hp = hp;
            Tickets = tickets;
            Relic = relic;
            this.seed = seed;
            deckStream = new Stream(seed, enemy, 4);
            draw = new List<int>(deck ?? StarterDeck);
            foreach (int id in draw)
                if (!RainPost.Catalog.Cards.ContainsKey(id)) throw new ArgumentException("无效的卡牌编号", nameof(deck));

            // Remove all five copies BEFORE shuffling the remainder. Skipping
            // the tutorial only changes the UI, never the first hand.
            if (Tutorial)
                foreach (int id in TeachingHand)
                    if (!draw.Remove(id)) throw new ArgumentException("教学缺少起始牌", nameof(deck));
            // Within draw/discard only, a negative ID marks one upgraded copy.
            if(Trip!=null&&!Tutorial)
                foreach(int slot in Trip.upgraded)draw[slot]=-draw[slot];
            if(Trip?.HasLetter(0)==true)draw.Add(17);
            deckStream.Shuffle(draw);
            if (Tutorial)
                for (int i = TeachingHand.Length - 1; i >= 0; i--) draw.Add(TeachingHand[i]);
            BeginTurn(bonusShield, bonusDraw, bonusAp);
        }

        void BeginTurn(int bonusShield = 0, int bonusDraw = 0, int bonusAp = 0)
        {
            Turn++;
            var intent = Opponent.Turn(Turn);
            bool enteringPhase=PhasePending, keptShield=EnemyShield>0, signedSelf=Self;
            if (PhasePending) { Phase = true; PhasePending = false; }
            SignedIndex = -1;
            Self = Protected = Inspected = false;
            Shield = bonusShield + Equipment.shield;
            Ap = 3 + bonusAp + (Turn <= Equipment.turns ? Equipment.ap : 0);
            EnemyShield = intent.guard + NextShield;
            NextShield = 0;
            Attack = intent.attack + (Phase ? Opponent.extraAttack : 0);
            if(GuardedDepot||LatePatrol)Attack++;
            ChallengeRound();
            RoundPowers();
            if(Trip?.HasLetter(1)==true&&Turn==2)Ap=Math.Max(0,Ap-1);
            if(Trip?.HasLetter(2)==true&&Turn==1)EnemyShield+=3;
            if(Trip?.HasLetter(4)==true&&Turn>=3)Attack++;
            Draw(5 + bonusDraw + (Turn==2&&Trip?.mirrorStamp==true?1:0) - (Trip?.HasLetter(3)==true&&Turn==1?1:0));
            DealParcels();
            SealLeft = GuardSkill ? SealGuard : 0;
            EnemyShield += SealLeft;
            if (CounterPhase && !GuardSkill) Attack += PursuitAttack;
            if (Equipment.inspect) Inspect(Roll(5, 3));
            if(Turn==1&&Trip?.newspaper==true)InspectExtra();
            ApplyEnemySkill(enteringPhase,keptShield,signedSelf);
            ApplyEcho();
            if(Turn>1 && Bleed>0 && !Done){
                int loss=Math.Min(EnemyHp-PhaseFloor,Bleed);
                EnemyHp-=loss;
                Bleed=Math.Max(0,Bleed-2);
                EnemyHit?.Invoke(loss,0,false);
                if(!Phase && Opponent.threshold>0 && EnemyHp<=Opponent.threshold)PhasePending=!Done;
                Message="流血造成 "+loss+" 点伤害";
            }
        }

        internal void Draw(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (draw.Count == 0)
                {
                    if (discard.Count == 0) return;
                    draw.AddRange(discard);
                    discard.Clear();
                    deckStream.Shuffle(draw);
                }
                int last = draw.Count - 1;
                int card=draw[last];
                enhanced.Add(card<0);
                CardsInHand.Add(Math.Abs(card));
                OnDraw(Math.Abs(card));
                draw.RemoveAt(last);
            }
        }

        // Empty string = legal. These queries never change the game.
        public string CardBlock(int handIndex)
        {
            if (Done) return "对决已结束";
            if (handIndex < 0 || handIndex >= Hand.Count) return "请选择手牌";
            int id = Hand[handIndex];
            if(id==17||id>=20&&id<=25)return "异常邮件无法打出";
            if (Signed && (Targeted(id) || Card(id).Has("Protect"))) return "本轮已签收";
            if (Card(id).requiresForward && (!Signed || Self)) return "需要先转交包裹";
            if (Targeted(id) && Known.IndexOf(0) < 0) return "包裹已全部公开";
            if (Ap < HandCost(handIndex)) return "行动力不足";
            return "";
        }

        public string TicketBlock()
        {
            if (Done) return "对决已结束";
            if (Signed) return "本轮已签收";
            if (Tickets == 0&&!FreeCheck) return "没有查验券";
            if (Known.IndexOf(0) < 0) return "包裹已全部公开";
            return "";
        }

        public string TargetBlock(int target)
        {
            if (Done) return "对决已结束";
            if (Signed) return "本轮已签收";
            if (target < 0 || target > 2) return "请选择待查验的包裹";
            return Known[target] == 0 ? "" : "这件包裹已公开";
        }

        bool Reject(string reason) { Message = reason; return false; }
        internal void Inspect(int target) { Revealed[target] = hidden[target]; Inspected = true; }

        public bool UseTicket(int target)
        {
            string error = TicketBlock();
            if (error.Length == 0) error = TargetBlock(target);
            if (error.Length != 0) return Reject(error);
            bool free=FreeCheck;
            if(free){checksUsed++;Guard(CollectionRules.Guard(Stats));Pulse++;}else Tickets--;
            Inspect(target);
            string source=free?"免费查验":"查验券 -1";
            Message = $"{source} · {target + 1} 号是{ItemName(Known[target])}";
            return true;
        }

        public bool Play(int handIndex, int target = -1)
        {
            string error = CardBlock(handIndex);
            if (error.Length != 0) return Reject(error);
            int id = Hand[handIndex];
            if (Targeted(id))
            {
                error = TargetBlock(target);
                if (error.Length != 0) return Reject(error);
            }
            // Validate the target before payment, and keep the played card
            // out of the discard pile until its draw effect is fully resolved.
            bool plus=Enhanced(handIndex);
            Ap-=HandCost(handIndex);
            RemoveWetSlot(handIndex);
            enhanced.RemoveAt(handIndex);
            CardsInHand.RemoveAt(handIndex);
            int oldHp = Hp, oldShield = Shield, oldHand = Hand.Count;
            int oldEnemy = EnemyHp + EnemyShield;
            playing=true;
            CardEffects.Execute(Card(id), this, target);
            if(plus&&!Done)Enhance(id);
            playing=false;
            if(IsMirror)RecordEcho(id,oldEnemy-EnemyHp-EnemyShield,Shield-oldShield);
            if (Card(id).exhaust) ExileCount++;
            else discard.Add(plus?-id:id);

            string feedback;
            if(id>=16&&id<=25)feedback="异常邮件已清理";
            else if(id>=26&&id<=33)feedback=Card(id).Has("Bleed")?"流血 "+Bleed+" 层":
                Card(id).Has("Thorns")?"护盾 +"+(Shield-oldShield)+" / 倒刺 "+Thorns+" 层":
                Card(id).Has("Riposte")?"护盾 +"+(Shield-oldShield)+" / 反弹 "+Ripostes+" 次":
                "引爆伤害 "+(oldEnemy-EnemyHp-EnemyShield);
            else if (Targeted(id)) feedback = $"{target + 1} 号是{ItemName(Known[target])}，护盾 +{Shield - oldShield}";
            else if (Card(id).Has("Protect")) feedback = $"护盾 +{Shield-oldShield}，自收黑信免伤";
            else if (Card(id).Has("Draw")) feedback = $"抽到 {Hand.Count - oldHand} 张牌";
            else if (Card(id).Has("Heal")) feedback = $"生命 +{Hp - oldHp}";
            else if (Shield > oldShield) feedback = $"护盾 +{Shield - oldShield}";
            else feedback = $"造成 {oldEnemy - EnemyHp - EnemyShield} 点伤害";
            Message = Name(id) + (plus?"＋":"") + " · " + feedback;
            return true;
        }

        public bool Sign(int target, bool self)
        {
            if (Done) return Reject("对决已结束");
            if (Signed) return Reject("本轮已签收");
            if(target<0||target>(Warehouse?3:2)||Handled(target))return Reject("请选择未签收的包裹");
            RecordDelivery(target,self);
            Self = self;
            SignedIndex = target;
            if(target==3){SpecialDelivery(self);return true;}
            if (Countered)
            {
                if (GuardSkill) EnemyShield -= SealLeft;
                else Attack -= PursuitAttack;
                SealLeft = 0;
            }
            int item = Revealed[target] = hidden[target];
            bool refused = self && item == Black && Protected;
            int oldHp = self ? Hp : EnemyHp;
            Protected = false;
            switch (item)
            {
                case Black:
                    if (!self && Trip?.partner==1){
                        HitEnemy(8+CollectionRules.Damage(Stats));Pulse++;
                        if(!Done)Draw(1);
                    }
                    else if (!self) HitEnemy(8);
                    else if (!refused) HitPlayer(8);
                    break;
                case Postcard:
                    if (self) Hp = Math.Min(MaxHp, Hp + 6);
                    else EnemyHp = Math.Min(EnemyMax, EnemyHp + 6);
                    break;
                case Umbrella:
                    if (self) Shield += 7;
                    else NextShield += 7;
                    break;
                case Star:
                    if (self) Ap++;
                    else Attack += 4;
                    break;
            }
            string result = ItemDesc(item, self);
            if(item==Black&&!self&&Trip?.partner==1)result="恶作剧快递 · 伤害 "+(8+CollectionRules.Damage(Stats))+(Done?"":"，抽 1 张");
            if (refused) result = "拒绝签收抵消了伤害";
            if (item == Postcard)
            {
                int healed = (self ? Hp : EnemyHp) - oldHp;
                result = (self ? "自己" : "对手") + (healed == 0 ? "生命已满" : $"恢复 {healed} 点生命");
            }
            Message = ItemName(item) + " · " + result;
            return true;
        }

        // Simulations use the same two steps as the interactive turn, without waiting.
        public bool EndTurn()
        {
            if (!ResolveStrike()) return false;
            DealNextTurn();
            return true;
        }

        internal void DealNextTurn()
        {
            if (!Done) BeginTurn();
        }

        internal bool ResolveStrike()
        {
            if (Done) return Reject("对决已结束");
            if (!Signed) return Reject("还差一份签收");
            var result=EndOfRound();
            if(Tower&&!Delayed)Bells++;
            InjectMail();
            for(int i=0;i<Hand.Count;i++)discard.Add(Enhanced(i)?-Hand[i]:Hand[i]);
            enhanced.Clear();
            CardsInHand.Clear();
            int loss=Hp-result.hp;
            Hp=result.hp;Shield=result.shield;radio=result.radio;
            if(result.riposte)Ripostes--;
            if(result.thorns)Thorns--;
            int reflected=(result.riposte?ripostePower:0)+(result.thorns?thornPower:0);
            if(reflected>0&&Hp>0)HitEnemy(reflected);
            Message=loss>0?$"回合结束 · 生命 -{loss}":result.riposte?"雨棚抵消了伤害":"护盾挡住了攻击";
            if(reflected>0&&Hp>0)Message+=" · 反伤 "+reflected+" 点";
            return true;
        }

        // Forecast and resolution share arithmetic. No hidden parcel, deck or RNG access.
        struct Defense {
            public int hp,shield;
            public bool radio,riposte,thorns;
            public int Penetration(int amount){
                int blocked=Math.Min(shield,amount);
                shield-=blocked;
                int loss=amount-blocked;
                if(loss>0&&radio){radio=false;loss=Math.Max(0,loss-2);}
                return loss;
            }
        }
        Defense EndOfRound(){
            var d=new Defense{hp=Hp,shield=Shield,radio=radio};
            if(Trip!=null){
                for(int i=0;i<Hand.Count;i++){
                    switch(Hand[i]){
                        case 18:d.hp-=d.Penetration(3);break;
                        case 19:d.shield=Math.Max(0,d.shield-4);break;
                        case 24:d.hp-=4;break;
                    }
                }
            }
            if(d.hp<=0){d.hp=0;return d;}
            int hit=d.Penetration(Attack);
            if(hit>0&&Ripostes>0){
                d.riposte=true;
                hit=Math.Max(0,hit-7);
            }
            d.hp=Math.Max(0,d.hp-hit);
            d.thorns=hit>0&&d.hp>0&&Thorns>0;
            return d;
        }
        public int EndTurnLoss=>Done?0:Hp-EndOfRound().hp;

        public int Bleed {get;private set;}
        public int Ripostes {get;private set;}
        public int Thorns {get;private set;}
        int ripostePower,thornPower;
        internal void AddBleed(int n)=>Bleed+=n;
        const int BurstBase=5;
        public int BurstPreview(int slot)=>Math.Max(0,BurstBase+Bleed*Card(28).effects[0].amount-
            (heavy&&!attacked?3:0))+(Enhanced(slot)?3:0);
        internal void Burst(int n){
            int damage=BurstBase+Bleed*n;
            Bleed=0;
            if(damage>0)HitEnemy(damage);
        }
        internal void ArmRiposte(int n){
            ripostePower=Ripostes==0?n:Math.Max(n,ripostePower);
            Ripostes++;
        }
        internal void ArmThorns(int n){
            thornPower=Thorns==0?n:Math.Max(n,thornPower);
            Thorns+=2;
        }
        void HitPlayer(int amount)
        {
            var d=new Defense{hp=Hp,shield=Shield,radio=radio};
            Hp=Math.Max(0,Hp-d.Penetration(amount));
            Shield=d.shield;radio=d.radio;
        }

        internal void Guard(int amount) => Shield += amount;
        internal void Protect(int amount) { Guard(amount); Protected = true; }
        internal void Heal(int amount) => Hp = Math.Min(MaxHp, Hp + amount);

        // Emit one result per hit, including each part of a multi-hit card.
        internal event Action<int,int,bool> EnemyHit;
        // A burst or bleed tick cannot skip the second form.
        int PhaseFloor=>Enemy==Journey.Postmaster&&!Phase?Opponent.threshold:0;
        internal void HitEnemy(int amount)
        {
            if(playing&&!attacked){
                attacked=true;
                if(heavy)amount=Math.Max(0,amount-3);
            }
            int before=EnemyHp;
            int absorbed = Math.Min(EnemyShield, amount);
            EnemyShield -= absorbed;
            SealLeft = Math.Max(0, SealLeft - absorbed);
            EnemyHp = Math.Max(PhaseFloor, EnemyHp - (amount - absorbed));
            if(before>EnemyHp || absorbed>0)
                EnemyHit?.Invoke(before-EnemyHp,absorbed,absorbed>0 && EnemyShield==0);
            // Latch the first crossing even if a postcard heals her this turn.
            if (Opponent.threshold > 0 && !Phase && EnemyHp <= Opponent.threshold) PhasePending = !Done;
        }

        // A manifest contains only public information. The hidden orders and
        // meaningful stamps are enumerated once for each of the six manifests.
        static readonly int[][] Manifests = {
            new[] { Black, Black, Postcard }, new[] { Black, Postcard, Umbrella },
            new[] { Black, Umbrella, Star }, new[] { Black, Black, Umbrella },
            new[] { Black, Postcard, Star }, new[] { Black, Black, Star }
        };
        static readonly int[][] Orders = {
            new[] {0,1,2}, new[] {0,2,1}, new[] {1,0,2},
            new[] {1,2,0}, new[] {2,0,1}, new[] {2,1,0}
        };
        internal sealed class Arrangement
        {
            internal readonly int[] Items;
            internal readonly List<int> Stamps = new List<int>();
            internal Arrangement(int[] items) { Items = items; }
        }
        internal static readonly Arrangement[][] Catalog = BuildCatalog();

        // 0..2 = hospital, 3..5 = rain, 6..7 = left endpoint of a pair.
        static bool TrueStamp(int[] p, int stamp)
        {
            if (stamp < 3) return p[stamp] != Black;
            if (stamp < 6) return p[stamp - 3] != Postcard;
            return (p[stamp - 6] == Black) != (p[stamp - 5] == Black);
        }

        static Arrangement[][] BuildCatalog()
        {
            var catalog = new Arrangement[Manifests.Length][];
            for (int m = 0; m < Manifests.Length; m++)
            {
                int[] list = Manifests[m];
                var rows = new List<Arrangement>();
                foreach (int[] order in Orders)
                {
                    int a = list[order[0]], b = list[order[1]], c = list[order[2]];
                    if (!rows.Exists(r => r.Items[0] == a && r.Items[1] == b && r.Items[2] == c))
                        rows.Add(new Arrangement(new[] { a, b, c }));
                }
                for (int stamp = 0; stamp < 8; stamp++)
                {
                    // If every order fits a stamp, that stamp reveals nothing.
                    if (rows.TrueForAll(r => TrueStamp(r.Items, stamp))) continue;
                    foreach (var row in rows)
                        if (TrueStamp(row.Items, stamp)) row.Stamps.Add(stamp);
                }
                catalog[m] = rows.ToArray();
            }
            return catalog;
        }

        void DealParcels()
        {
            Array.Clear(Revealed, 0, 3);
            for (int i = 0; i < 3; i++) Labels[i] = "普通包装";
            int m;
            bool teaching = ReadsMail && Tutorial && Turn == 1;
            if (teaching) m = 0;
            else if (Phase) m = Opponent.secondPhase[phaseTurns++ % Opponent.secondPhase.Length];
            else m = Opponent.Manifest(Roll(1, Opponent.manifests.Length));

            Contents = Array.AsReadOnly(Manifests[m]);
            Manifest = Contents[0] == Contents[1]
                ? ItemName(Contents[0]) + " ×2　" + ItemName(Contents[2]) + " ×1"
                : ItemName(Contents[0]) + "　" + ItemName(Contents[1]) + "　" + ItemName(Contents[2]);

            int stamp = 0;
            if (teaching) hidden = new[] { Postcard, Black, Black };
            else
            {
                Arrangement[] rows = Catalog[m];
                Arrangement row = rows[Roll(2, rows.Length)];
                hidden = row.Items;
                stamp = row.Stamps[Roll(3, row.Stamps.Count)];
            }
            if(!ReadsMail){Manifest=Clue="";Contents=Array.Empty<int>();return;}
            if (stamp < 3)
            {
                Labels[stamp] = "医院邮戳";
                Clue = $"{stamp + 1} 号没有黑色信封";
            }
            else if (stamp < 6)
            {
                Labels[stamp - 3] = "漏雨标签";
                Clue = $"{stamp - 2} 号没有晴天明信片";
            }
            else
            {
                int first = stamp - 6;
                Labels[first] = Labels[first + 1] = "车站联单";
                Clue = $"{first + 1}、{first + 2} 号中恰有一封黑信";
            }
        }

        // Use the v0.3 planning simulator's keyed streams. Additional inspections
        // or cosmetic randomness must never re-roll a later turn's parcels.
        int Roll(int purpose, int count) => new Stream(seed, Enemy, Turn - 1, purpose).Next(count);

        sealed class Stream
        {
            uint state;
            public Stream(int seed, params int[] path)
            {
                unchecked
                {
                    state = (uint)seed;
                    foreach (int key in path)
                    {
                        state = (state ^ (uint)key) * 0x45d9f3bu;
                        state = (state ^ (state >> 16)) * 0x45d9f3bu;
                        state ^= state >> 16;
                    }
                }
            }
            public int Next(int limit)
            {
                unchecked
                {
                    uint t = state += 0x6d2b79f5u;
                    t = (t ^ (t >> 15)) * (t | 1u);
                    t ^= t + (t ^ (t >> 7)) * (t | 61u);
                    return (int)(((ulong)(t ^ (t >> 14)) * (uint)limit) >> 32);
                }
            }
            public void Shuffle(List<int> cards)
            {
                for (int i = cards.Count - 1; i > 0; i--)
                {
                    int j = Next(i + 1);
                    int card = cards[i];
                    cards[i] = cards[j];
                    cards[j] = card;
                }
            }
        }
    }
}
