using UnityEngine;

namespace RainPost
{
    [CreateAssetMenu(menuName = "Rain Post/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public CardData[] cards;
        public EnemyData[] enemies;
        public RelicData[] relics;

        public EventData[] events;
        public void Install() => Catalog.Install(cards, enemies, relics, events);
    }
}
