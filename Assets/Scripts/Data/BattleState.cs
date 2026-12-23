using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace RainPost
{
    // Only business code mutates these values. The shuffled layout stays private to Combat.
    public abstract class BattleState
    {
        public int Enemy { get; internal set; }
        public int EnemyHp { get; internal set; }
        public int EnemyShield { get; internal set; }
        public int NextShield { get; internal set; }
        public int Attack { get; internal set; }
        public int Relic { get; internal set; }
        public int Hp { get; internal set; }
        public int Shield { get; internal set; }
        public int Ap { get; internal set; }
        public int Tickets { get; internal set; }
        public int Turn { get; internal set; }
        public bool Phase { get; internal set; }
        public bool PhasePending { get; internal set; }
        public int SignedIndex { get; internal set; }
        public bool Self { get; internal set; }
        public bool Inspected { get; internal set; }
        public bool Protected { get; internal set; }
        public string Manifest { get; internal set; }
        public string Clue { get; internal set; }
        public string Message { get; internal set; } = "";
        public int ExileCount { get; internal set; }
        public IReadOnlyList<int> Contents { get; internal set; }
        internal int[] Revealed { get; } = new int[3];
        internal string[] Labels { get; } = new string[3];
        internal List<int> CardsInHand { get; } = new List<int>(12);
        public ReadOnlyCollection<int> Known { get; }
        public ReadOnlyCollection<string> Marks { get; }
        public ReadOnlyCollection<int> Hand { get; }

        protected BattleState()
        {
            Hand = CardsInHand.AsReadOnly();
            Marks = Array.AsReadOnly(Labels);
            Known = Array.AsReadOnly(Revealed);
        }
    }
}
