using System;
using System.Linq;

namespace RainPost
{
    public static class GameRules
    {
        public static void Install(CardData[] cards, EnemyData[] enemies, RelicData[] relics, EventData[] events)
        {
            cards=cards.Concat(NightData.Mail()).Concat(ExtraCards.Build()).ToArray();
            // Keep persisted V0.52 enemy IDs (3–9) stable. The classic mirror follows them.
            enemies=enemies.Take(3).Concat(NightData.Monsters()).Concat(enemies.Skip(3)).ToArray();
            foreach (var card in cards)
                foreach (var effect in card.effects) CardEffects.Validate(effect);
            foreach (var enemy in enemies)
                if (enemy.manifests.Concat(enemy.secondPhase).Any(id => id >= Combat.Catalog.Length))
                    throw new ArgumentException("Unknown manifest for " + enemy.title);
            MiniGameManager.Initialize();
            Catalog.Install(cards, enemies, relics, events);
        }
    }
}
