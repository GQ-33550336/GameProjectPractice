using System;
using System.Collections.Generic;

namespace RainPost
{
    /// <summary>
    /// One battle. The map owns the permanent deck and commits the final HP and
    /// tickets once. Only a successful command changes gameplay state.
    /// </summary>
    public sealed class Combat
    {
        // Enemy IDs: 0 = 夏弥, 1 = 失控验票机, 2 = 弥生. The other IDs start at 1.
        public const int Black = 1, Postcard = 2, Umbrella = 3, Star = 4;
        public const int Coat = 1, Glass = 2, Pass = 3;
        public static int[] StarterDeck => new[] { 1,1,1,1,2,2,2,3,4,5 };
        static readonly int[] TeachingHand = { 1,1,2,3,5 };
        static readonly string[] Enemies = { "夏弥", "失控验票机", "弥生" };
        static readonly int[] EnemyLife = { 32, 46, 66 };
        static readonly int[,] Attacks = { {8,6,10}, {8,14,10}, {11,9,16} };
        static readonly int[,] Guards = { {0,0,0}, {6,0,4}, {0,6,0} };

        static readonly string[] Names = {
            "", "加急投递", "防水包装", "透视邮戳", "拒绝签收", "补寄",
            "超重包裹", "双份快件", "雨棚", "沿途补给", "分拣加班",
            "已读回执", "防拆封条", "夜间派送", "透明信袋", "雨停之前"
        };
        static readonly int[] Costs = { 0,1,1,1,1,0,2,2,2,1,1,1,1,0,2,3 };
        static readonly string[] Descriptions = {
            "",
            "造成 6 点伤害",
            "获得 5 点护盾",
            "查验一件包裹，获得 2 点护盾",
            "获得 3 点护盾，本轮自收黑信免伤",
            "抽 1 张牌，本场移出",
            "造成 15 点伤害",
            "连击两次各 7 点。出牌时对手有盾，第二击改为 11 点",
            "获得 13 点护盾",
            "恢复 4 点生命，本场移出",
            "抽 2 张牌",
            "造成 5 点伤害，本轮已查验则改为 10 点",
            "获得 4 点护盾，本轮已自己签收则改为 9 点",
            "本轮已转交包裹时，造成 4 点伤害",
            "查验一件包裹，获得 8 点护盾",
            "造成 18 点伤害，生命不高于 15 时改为 26 点"
        };
        static readonly string[] Items = { "未公开", "黑色信封", "晴天明信片", "遗失的雨伞", "星光邮票" };
        static readonly string[] Effects = {
            "先查验，或根据清单与线索推断", "收件人受到 8 点伤害", "收件人恢复 6 点生命",
            "自收立即获得 7 盾，转交使对手下轮多 7 盾", "自收本轮行动力 +1，转交使对手本轮攻击 +4"
        };

        public static string Name(int id) => Names[id];
        public static string Desc(int id) => Descriptions[id];
        public static int Cost(int id) => Costs[id];
        public static bool Targeted(int id) => id == 3 || id == 14;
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

        public int Enemy { get; }
        public string EnemyName => Enemies[Enemy];
        public int EnemyMax => EnemyLife[Enemy];
        public int EnemyHp { get; private set; }
        public int EnemyShield { get; private set; }
        public int NextShield { get; private set; }
        public int Attack { get; private set; }
        public int Relic { get; }
        public int MaxHp => 50;
        public int Hp { get; private set; }
        public int Shield { get; private set; }
        public int Ap { get; private set; }
        public int Tickets { get; private set; }
        public int Turn { get; private set; }
        public bool Won => EnemyHp == 0;
        public bool Done => Won || Hp == 0;
        public bool Phase { get; private set; }
        public bool PhasePending { get; private set; }
        public int SignedIndex { get; private set; }
        public bool Signed => SignedIndex >= 0;
        public bool Self { get; private set; }
        public bool Inspected { get; private set; }
        public bool Protected { get; private set; }
        public string Manifest { get; private set; }
        public string Clue { get; private set; }
        public string Message { get; private set; } = "";
        public int DrawCount => draw.Count;
        public int DiscardCount => discard.Count;
        public int ExileCount { get; private set; }

        // Exposed for rendering. Contents is the sorted manifest, NEVER the hidden layout.
        public int[] Contents { get; private set; }
        public int[] Known { get; } = new int[3];
        public string[] Marks { get; } = new string[3];
        public List<int> Hand { get; } = new List<int>(12);

        readonly int seed;
        readonly Stream deckStream;
        readonly List<int> draw, discard = new List<int>(12);
        int[] hidden;
        int phaseTurns;

        public Combat(int enemy, int seed, IEnumerable<int> deck = null, int hp = 50, int tickets = 0,
                      int relic = 0, int bonusShield = 0, int bonusDraw = 0, int bonusAp = 0)
        {
            if (enemy < 0 || enemy >= Enemies.Length) throw new ArgumentOutOfRangeException(nameof(enemy));
            if (hp <= 0 || hp > MaxHp) throw new ArgumentOutOfRangeException(nameof(hp));
            if (tickets < 0 || tickets > 3) throw new ArgumentOutOfRangeException(nameof(tickets));
            if (relic < 0 || relic > Pass) throw new ArgumentOutOfRangeException(nameof(relic));
            Enemy = enemy;
            EnemyHp = EnemyMax;
            Hp = hp;
            Tickets = tickets;
            Relic = relic;
            this.seed = seed;
            deckStream = new Stream(seed, enemy, 4);
            draw = new List<int>(deck ?? StarterDeck);
            foreach (int id in draw)
                if (id < 1 || id >= Names.Length) throw new ArgumentException("无效的卡牌编号", nameof(deck));

            // Remove all five copies BEFORE shuffling the remainder. Skipping
            // the tutorial only changes the UI, never the first hand.
            if (enemy == 0)
                foreach (int id in TeachingHand)
                    if (!draw.Remove(id)) throw new ArgumentException("教学缺少起始牌", nameof(deck));
            deckStream.Shuffle(draw);
            if (enemy == 0)
                for (int i = TeachingHand.Length - 1; i >= 0; i--) draw.Add(TeachingHand[i]);
            BeginTurn(bonusShield, bonusDraw, bonusAp);
        }

        void BeginTurn(int bonusShield = 0, int bonusDraw = 0, int bonusAp = 0)
        {
            Turn++;
            int step = (Turn - 1) % 3;
            if (PhasePending) { Phase = true; PhasePending = false; }
            SignedIndex = -1;
            Self = Protected = Inspected = false;
            Shield = bonusShield + (Relic == Coat ? 2 : 0);
            Ap = 3 + bonusAp + (Relic == Pass && Turn <= 2 ? 1 : 0);
            EnemyShield = Guards[Enemy,step] + NextShield;
            NextShield = 0;
            Attack = Attacks[Enemy,step] + (Phase ? 2 : 0);
            Draw(5 + bonusDraw);
            DealParcels();
            if (Relic == Glass) Inspect(Roll(5, 3));
        }

        void Draw(int count)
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
                Hand.Add(draw[last]);
                draw.RemoveAt(last);
            }
        }

        // Empty string = legal. These queries never change the game.
        public string CardBlock(int handIndex)
        {
            if (Done) return "对决已结束";
            if (handIndex < 0 || handIndex >= Hand.Count) return "请选择手牌";
            int id = Hand[handIndex];
            if (Signed && (Targeted(id) || id == 4)) return "本轮已签收";
            if (id == 13 && (!Signed || Self)) return "需要先转交包裹";
            if (Targeted(id) && Array.IndexOf(Known, 0) < 0) return "包裹已全部公开";
            if (Ap < Cost(id)) return "行动力不足";
            return "";
        }

        public string TicketBlock()
        {
            if (Done) return "对决已结束";
            if (Signed) return "本轮已签收";
            if (Tickets == 0) return "没有查验券";
            if (Array.IndexOf(Known, 0) < 0) return "包裹已全部公开";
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
        void Inspect(int target) { Known[target] = hidden[target]; Inspected = true; }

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
            Hand.RemoveAt(handIndex);
            Ap -= Cost(id);
            int oldHp = Hp, oldShield = Shield, oldHand = Hand.Count;
            int oldEnemy = EnemyHp + EnemyShield;
            switch (id)
            {
                case 1: HitEnemy(6); break;
                case 2: Shield += 5; break;
                case 3: case 14: Inspect(target); Shield += id == 3 ? 2 : 8; break;
                case 4: Shield += 3; Protected = true; break;
                case 5: Draw(1); break;
                case 6: HitEnemy(15); break;
                case 7:
                    int second = EnemyShield > 0 ? 11 : 7;
                    HitEnemy(7);
                    if (!Done) HitEnemy(second);
                    break;
                case 8: Shield += 13; break;
                case 9: Hp = Math.Min(MaxHp, Hp + 4); break;
                case 10: Draw(2); break;
                case 11: HitEnemy(Inspected ? 10 : 5); break;
                case 12: Shield += Self ? 9 : 4; break;
                case 13: HitEnemy(4); break;
                case 15: HitEnemy(Hp <= 15 ? 26 : 18); break;
            }
            if (id == 5 || id == 9) ExileCount++;
            else discard.Add(id);

            string feedback;
            if (Targeted(id)) feedback = $"{target + 1} 号是{ItemName(Known[target])}，护盾 +{Shield - oldShield}";
            else if (id == 4) feedback = "护盾 +3，自收黑信免伤";
            else if (id == 5 || id == 10) feedback = $"抽到 {Hand.Count - oldHand} 张牌";
            else if (id == 9) feedback = $"生命 +{Hp - oldHp}";
            else if (Shield > oldShield) feedback = $"护盾 +{Shield - oldShield}";
            else feedback = $"造成 {oldEnemy - EnemyHp - EnemyShield} 点伤害";
            Message = Name(id) + " · " + feedback;
            return true;
        }

        public bool Sign(int target, bool self)
        {
            if (Done) return Reject("对决已结束");
            if (Signed) return Reject("本轮已签收");
            if (target < 0 || target > 2) return Reject("请先选择一个包裹");
            Self = self;
            SignedIndex = target;
            int item = Known[target] = hidden[target];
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
            discard.AddRange(Hand);
            Hand.Clear();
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

        void HitEnemy(int amount)
        {
            int absorbed = Math.Min(EnemyShield, amount);
            EnemyShield -= absorbed;
            EnemyHp = Math.Max(0, EnemyHp - (amount - absorbed));
            // Latch the first crossing even if a postcard heals her this turn.
            if (Enemy == 2 && !Phase && EnemyHp <= 33) PhasePending = !Done;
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
            Array.Clear(Known, 0, 3);
            for (int i = 0; i < 3; i++) Marks[i] = "普通包装";
            int m;
            bool teaching = Enemy == 0 && Turn == 1;
            if (teaching) m = 0;
            else if (Phase) m = phaseTurns++ % 2 == 0 ? 2 : 5;
            else m = Enemy == 2 ? 4 : Enemy * 2 + Roll(1, 2);

            Contents = (int[])Manifests[m].Clone();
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
                Marks[stamp] = "医院邮戳";
                Clue = $"{stamp + 1} 号没有黑色信封";
            }
            else if (stamp < 6)
            {
                Marks[stamp - 3] = "漏雨标签";
                Clue = $"{stamp - 2} 号没有晴天明信片";
            }
            else
            {
                int first = stamp - 6;
                Marks[first] = Marks[first + 1] = "车站联单";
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
