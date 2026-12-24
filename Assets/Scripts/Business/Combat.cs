using System;
using System.Collections.Generic;

namespace RainPost
{
    /// <summary>
    /// One battle. The map owns the permanent deck and commits the final HP and
    /// tickets once. Only a successful command changes gameplay state.
    /// </summary>
    public sealed class Combat : BattleState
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

        public string EnemyName => Opponent.title;
        public int EnemyMax => Opponent.hp;

        public int MaxHp => 50;

        public bool Won => EnemyHp == 0;
        public bool Done => Won || Hp == 0;

        public bool Signed => SignedIndex >= 0;

        public int DrawCount => draw.Count;
        public int DiscardCount => discard.Count;

        readonly int seed;
        readonly Stream deckStream;
        readonly List<int> draw, discard = new List<int>(12);
        int[] hidden;
        int phaseTurns;
        readonly bool newspaper, charm;
        // A negative ID is the one upgraded copy in the private piles.
        // Hand IDs remain positive for the UI and effect catalog.
        public int EnhancedIndex { get; private set; } = -1;
        public int LastCard { get; private set; }
        public string Echo { get; private set; } = "";
        public static string Bonus(int id){
            if(Targeted(id))return "额外查验一件未知包裹";
            if(Card(id).Has("Draw"))return "额外抽 1 张牌";
            if(Card(id).Has("Heal"))return "额外恢复 3 点生命";
            return Card(id).Has("Shield")||Card(id).Has("Protect")||Card(id).Has("Seal")
                ?"额外获得 3 点护盾":"额外造成 3 点伤害";
        }
        void Enhance(int id){
            if(Targeted(id)){int other=Known.IndexOf(0);if(other>=0)Inspect(other);}
            else if(Card(id).Has("Draw"))Draw(1);
            else if(Card(id).Has("Heal"))Heal(3);
            else if(Card(id).Has("Shield")||Card(id).Has("Protect")||Card(id).Has("Seal"))Guard(3);
            else HitEnemy(3);
        }
        int echoPower;
        string echoType="";
        public string Forecast => LastCard==0?"倒影会模仿本轮最后一张牌":"下轮 · "+EchoAction;
        string EchoAction => Name(LastCard)+" → "+(echoType=="查验"?"遮住邮戳":echoPower==0?"无反应":echoType+" +"+echoPower);
        void ApplyEcho(){
            if(Enemy!=3||LastCard==0)return;
            Echo=EchoAction;
            if(echoType=="攻击")Attack+=echoPower;
            if(echoType=="护盾")EnemyShield+=echoPower;
            if(echoType=="查验"){
                Clue="邮戳被雨水冲淡，本轮可用查验牌或券";
                for(int i=0;i<3;i++)Labels[i]="模糊邮戳";
            }
            LastCard=0;
        }

        public Combat(int enemy, int seed, IEnumerable<int> deck = null, int hp = 50, int tickets = 0,
                      int relic = 0, int bonusShield = 0, int bonusDraw = 0, int bonusAp = 0,
                      int upgrade = 0, bool newspaper = false, bool charm = false)
        {
            if (enemy < 0 || enemy >= RainPost.Catalog.Enemies.Count) throw new ArgumentOutOfRangeException(nameof(enemy));
            if (hp <= 0 || hp > MaxHp) throw new ArgumentOutOfRangeException(nameof(hp));
            if (tickets < 0 || tickets > 3) throw new ArgumentOutOfRangeException(nameof(tickets));
            if (relic < 0 || relic >= RainPost.Catalog.Relics.Count) throw new ArgumentOutOfRangeException(nameof(relic));
            this.newspaper=newspaper;this.charm=charm;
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
            if (Opponent.tutorial)
                foreach (int id in TeachingHand)
                    if (!draw.Remove(id)) throw new ArgumentException("教学缺少起始牌", nameof(deck));
            if(upgrade>0){
                int index=draw.IndexOf(upgrade);
                if(index<0)throw new ArgumentException("未找到强化卡牌");
                draw[index]=-upgrade;
            }
            deckStream.Shuffle(draw);
            if (Opponent.tutorial)
                for (int i = TeachingHand.Length - 1; i >= 0; i--) draw.Add(TeachingHand[i]);
            BeginTurn(bonusShield, bonusDraw, bonusAp);
        }

        void BeginTurn(int bonusShield = 0, int bonusDraw = 0, int bonusAp = 0)
        {
            Turn++;
            var intent = Opponent.Turn(Turn);
            if (PhasePending) { Phase = true; PhasePending = false; }
            SignedIndex = -1;
            Self = Protected = Inspected = false;
            Shield = bonusShield + Equipment.shield + (charm&&Turn<=2?2:0);
            Ap = 3 + bonusAp + (Turn <= Equipment.turns ? Equipment.ap : 0);
            EnemyShield = intent.guard + NextShield;
            NextShield = 0;
            Attack = intent.attack + (Phase ? Opponent.extraAttack : 0);
            Draw(5 + bonusDraw);
            DealParcels();
            if (Equipment.inspect) Inspect(Roll(5, 3));
            if(newspaper && Turn==1)Inspect(Known.IndexOf(0));
            Echo="";
            ApplyEcho();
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
                if(draw[last]<0)EnhancedIndex=CardsInHand.Count;
                CardsInHand.Add(Math.Abs(draw[last]));
                draw.RemoveAt(last);
            }
        }

        // Empty string = legal. These queries never change the game.
        public string CardBlock(int handIndex)
        {
            if (Done) return "对决已结束";
            if (handIndex < 0 || handIndex >= Hand.Count) return "请选择手牌";
            int id = Hand[handIndex];
            if (Signed && (Targeted(id) || Card(id).Has("Protect"))) return "本轮已签收";
            if (Card(id).requiresForward && (!Signed || Self)) return "需要先转交包裹";
            if (Targeted(id) && Known.IndexOf(0) < 0) return "包裹已全部公开";
            if (Ap < Cost(id)) return "行动力不足";
            return "";
        }

        public string TicketBlock()
        {
            if (Done) return "对决已结束";
            if (Signed) return "本轮已签收";
            if (Tickets == 0) return "没有查验券";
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
            Tickets--;
            Inspect(target);
            Message = $"查验券 · {target + 1} 号是{ItemName(Known[target])}";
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
            bool plus=EnhancedIndex==handIndex;
            if(plus)EnhancedIndex=-1;
            else if(EnhancedIndex>handIndex)EnhancedIndex--;
            CardsInHand.RemoveAt(handIndex);
            Ap -= Cost(id);
            int oldHp = Hp, oldShield = Shield, oldHand = Hand.Count;
            int oldEnemy = EnemyHp + EnemyShield;
            CardEffects.Execute(Card(id), this, target);
            if(plus&&!Done)Enhance(id);
            if(Enemy==3){
                LastCard=id;
                int damage=oldEnemy-EnemyHp-EnemyShield;
                echoType=Targeted(id)?"查验":damage>0?"攻击":"护盾";
                echoPower=damage>0?damage:Shield-oldShield;
            }
            if (Card(id).exhaust) ExileCount++;
            else discard.Add(plus?-id:id);

            string feedback;
            if (Targeted(id)) feedback = $"{target + 1} 号是{ItemName(Known[target])}，护盾 +{Shield - oldShield}";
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
            if (target < 0 || target > 2) return Reject("请先选择一个包裹");
            Self = self;
            SignedIndex = target;
            int item = Revealed[target] = hidden[target];
            bool refused = self && item == Black && Protected;
            int oldHp = self ? Hp : EnemyHp;
            Protected = false;
            switch (item)
            {
                case Black:
                    if (!self) HitEnemy(8);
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
            if (refused) result = "拒绝签收抵消了伤害";
            if (item == Postcard)
            {
                int healed = (self ? Hp : EnemyHp) - oldHp;
                result = (self ? "自己" : "对手") + (healed == 0 ? "生命已满" : $"恢复 {healed} 点生命");
            }
            Message = ItemName(item) + " · " + result;
            return true;
        }

        public bool EndTurn()
        {
            if (Done) return Reject("对决已结束");
            if (!Signed) return Reject("还差一份签收");
            for(int i=0;i<Hand.Count;i++)discard.Add(i==EnhancedIndex?-Hand[i]:Hand[i]);
            EnhancedIndex=-1;
            CardsInHand.Clear();
            int before = Hp;
            HitPlayer(Attack);
            Message = Hp == before ? "护盾挡住了攻击" : $"受到攻击 · 生命 -{before - Hp}";
            if (!Done) BeginTurn();
            return true;
        }

        void HitPlayer(int amount)
        {
            int absorbed = Math.Min(Shield, amount);
            Shield -= absorbed;
            Hp = Math.Max(0, Hp - (amount - absorbed));
        }

        internal void Guard(int amount) => Shield += amount;
        internal void Protect(int amount) { Guard(amount); Protected = true; }
        internal void Heal(int amount) => Hp = Math.Min(MaxHp, Hp + amount);

        internal void HitEnemy(int amount)
        {
            int absorbed = Math.Min(EnemyShield, amount);
            EnemyShield -= absorbed;
            EnemyHp = Math.Max(0, EnemyHp - (amount - absorbed));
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
            bool teaching = Opponent.tutorial && Turn == 1;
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
