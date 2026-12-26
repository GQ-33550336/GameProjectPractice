using System;
using System.Collections.Generic;
using System.Linq;

namespace RainPost
{
    [Serializable]
    public sealed class EffectData
    {
        public string kind;
        public int amount;
    }

    [Serializable]
    public sealed class CardData
    {
        public int id, cost;
        public string title, description;
        public bool reward, exhaust, requiresForward;
        public EffectData[] effects;
        public bool Has(string kind) => Array.Exists(effects, e => e.kind == kind);
    }

    [Serializable]
    public struct Intent { public int attack, guard; }

    [Serializable]
    public sealed class EnemyData
    {
        public string title;
        public int hp, threshold, extraAttack;
        public bool tutorial;
        public Intent[] turns;
        public int[] manifests, secondPhase;

        public Intent Turn(int number) => turns[(number - 1) % turns.Length];
        public int Manifest(int roll) => manifests[roll];
    }

    [Serializable]
    public sealed class RelicData
    {
        public string title, description, art;
        public int shield, ap, turns;
        public bool inspect;
    }

    [Serializable]
    public sealed class EventOption
    {
        public string label;
        public int hp, tickets, shield, draw, ap;
    }

    [Serializable]
    public sealed class EventData
    {
        public string title, description;
        public EventOption left, right;
    }

    // Install once at startup. Stable IDs are part of the v3 save format.
    public static class Catalog
    {
        public static IReadOnlyDictionary<int, CardData> Cards { get; private set; }
        public static IReadOnlyList<EnemyData> Enemies { get; private set; }
        public static IReadOnlyList<RelicData> Relics { get; private set; }
        public static IReadOnlyList<EventData> Events { get; private set; }
        public static IEnumerable<int> Rewards => Cards.Values.Where(c => c.reward).Select(c => c.id).OrderBy(i => i);

        public static bool CanBoost(int id)=>id>0&&(id<16||id>=26&&id<=33);
        public static bool Curse(int id)=>id>=21&&id<=25;
        public static int[] StarterDeck => new[] { 1,1,1,1,2,2,2,3,4,5 };
        static readonly HashSet<string> routes = new HashSet<string>();
        internal static void AddRoute(string route) => routes.Add(route);
        public static bool SupportsRoute(string route) => routes.Contains(route);

        internal static void Install(CardData[] cards, EnemyData[] enemies, RelicData[] relics, EventData[] events)
        {
            var index = cards.ToDictionary(c => c.id);
            if (cards.Count(c => c.reward) < 3 || StarterDeck.Any(id => !index.ContainsKey(id))
                || enemies.Length < 3 || relics.Length != 3 || events.Length == 0)
                throw new ArgumentException("Incomplete game configuration");
            foreach (var card in cards)
            {
                if (card.id < 1 || card.cost < 0 || card.effects.Length == 0)
                    throw new ArgumentException("Invalid card " + card.id);
            }
            foreach (var e in enemies)
                if (e.hp <= 0 || e.turns.Length == 0 || e.manifests.Length == 0
                    || e.threshold > 0 && e.secondPhase.Length == 0
                    || e.manifests.Concat(e.secondPhase).Any(i => i < 0))
                    throw new ArgumentException("Invalid enemy " + e.title);
            Events = events;
            Cards = index;
            Enemies = enemies;
            Relics = new[] { new RelicData { title = "无" } }.Concat(relics).ToArray();
        }
    }
}
