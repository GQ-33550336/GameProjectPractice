using System.Collections.Generic;
namespace RainPost {
public static class ExtraCards
{
    public const int VisibleMaxId = 30;

    public static IEnumerable<CardData> Build()
    {
        yield return Card(26, "染血邮戳", "造成 6 点伤害，并施加 3 层流血。", 1, true,
            Effect("Damage", 6), Effect("Bleed", 3));

        yield return Card(27, "撕裂急件", "施加 6 层流血。每回合开始受到等同层数的伤害，随后减少 2 层。", 1, true,
            Effect("Bleed", 6));

        yield return Card(28, "血偿回执", "引爆全部流血：每层流血造成 2 点伤害，然后清空流血。", 2, true,
            Effect("BleedBurst", 2));

        yield return Card(29, "荆棘雨棚", "获得 7 点护盾；若仍受到生命伤害，则抵消该次伤害并反弹 6 点。", 1, true,
            Effect("Shield", 7), Effect("Riposte", 6));

        yield return Card(30, "倒刺伞面", "获得 3 层倒刺。每次实际损失生命时消耗 1 层，反弹 5 点伤害；护盾完全抵挡时不触发。", 2, true,
            Effect("Thorns", 5));

        // 旧测试版本中的重复卡不再进入奖励池、商店和图鉴；保留定义仅为兼容已存在的测试存档。
        yield return Card(31, "反寄封条", "旧版卡牌：获得护盾并抵消下一次生命伤害。", 1, false,
            Effect("Shield", 5), Effect("Riposte", 4));

        yield return Card(32, "锈蚀刀片", "旧版卡牌：造成伤害并施加流血。", 1, false,
            Effect("Damage", 4), Effect("Bleed", 4));

        yield return Card(33, "原路退回", "旧版卡牌：获得护盾并抵消下一次生命伤害。", 2, false,
            Effect("Shield", 10), Effect("Riposte", 8));
    }

    public static int ArtFileId(int id)
    {
        switch (id)
        {
            case 31: return 29;
            case 32: return 26;
            case 33: return 30;
            default: return id;
        }
    }

    private static CardData Card(int id, string title, string description, int cost, bool reward,
        params EffectData[] effects)
    {
        return new CardData
        {
            id = id,
            title = title,
            description = description,
            cost = cost,
            reward = reward,
            exhaust = false,
            requiresForward = false,
            effects = effects
        };
    }

    private static EffectData Effect(string kind, int amount)
    {
        return new EffectData
        {
            kind = kind,
            amount = amount
        };
    }
}
}
