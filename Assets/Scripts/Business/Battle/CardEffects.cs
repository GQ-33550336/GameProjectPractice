using System;
using System.Collections.Generic;

namespace RainPost
{
    // A strategy may use state, but never decides payment, discard, or turn order.
    public static class CardEffects
    {
        public delegate void Effect(Combat battle, int amount, int target);
        static readonly Dictionary<string, Effect> effects = new Dictionary<string, Effect>
        {
            ["Bleed"] = (b,n,t) => b.AddBleed(n),
            ["BleedBurst"] = (b,n,t) => b.Burst(n),
            ["Riposte"] = (b,n,t) => b.ArmRiposte(n),
            ["Thorns"] = (b,n,t) => b.ArmThorns(n),
            ["Clear"] = (b,n,t) => {},
            ["Damage"] = (b,n,t) => b.HitEnemy(n),
            ["Shield"] = (b,n,t) => b.Guard(n),
            ["Inspect"] = (b,n,t) => b.Inspect(t),
            ["Protect"] = (b,n,t) => b.Protect(n),
            ["Heal"] = (b,n,t) => b.Heal(n),
            ["Draw"] = (b,n,t) => b.Draw(n),
            ["Read"] = (b,n,t) => b.HitEnemy(b.Inspected ? 2*n : n),
            ["Seal"] = (b,n,t) => b.Guard(b.Self ? n+5 : n),
            ["Last"] = (b,n,t) => b.HitEnemy(b.Hp <= 15 ? n+8 : n),
            ["Double"] = (b,n,t) => {
                int second = b.EnemyShield > 0 ? n+4 : n;
                b.HitEnemy(n);
                if (!b.Done) b.HitEnemy(second);
            }
        };
        public static void Register(string kind, Effect effect) => effects.Add(kind, effect);
        public static void Validate(EffectData e)
        {
            if (!effects.ContainsKey(e.kind) || e.amount < 0)
                throw new ArgumentException("Invalid card effect " + e.kind);
        }
        public static void Execute(CardData card, Combat battle, int target)
        {
            foreach (var e in card.effects)
            {
                if (battle.Done) break;
                effects[e.kind](battle, e.amount, target);
            }
        }
    }
}
