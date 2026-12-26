using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;
using RainPost;
using UnityEngine;

namespace RainPostTweaks
{

[BepInPlugin("local.rainpost.cardpool", "RainPost Card Pool Tweaks", "1.2.0")]
public sealed class RainPostTweaksPlugin : BepInEx.BaseUnityPlugin
{
    private void Awake()
    {
        CardEffects.Register("Bleed", (b, n, t) => CombatState.For((Combat)b).Bleed += n);
        CardEffects.Register("BleedBurst", (b, n, t) => CardMechanics.BleedBurst((Combat)b, n));
        CardEffects.Register("Riposte", (b, n, t) => CardMechanics.AddRiposte((Combat)b, n));
        CardEffects.Register("Thorns", (b, n, t) => CardMechanics.AddThorns((Combat)b, n));

        Harmony.CreateAndPatchAll(typeof(RainPostTweaksPlugin).Assembly);
        Logger.LogInfo("RainPost card mechanics, codex, deck view and bag color tweaks loaded.");
    }
}

internal static class BannerState
{
    public static int SelectedCharacter;
}

internal static class ShopUiState
{
    public static bool Active;
    public static int LastCardId;
}

internal sealed class CombatState
{
    public int Bleed;
    public int RiposteCharges;
    public int RiposteDamage;
    public int ThornsCharges;
    public int ThornsDamage;
    public int HpBeforeStrike;
    public bool EnemyStrike;
    public string PendingMessage;

    private static readonly ConditionalWeakTable<Combat, CombatState> States =
        new ConditionalWeakTable<Combat, CombatState>();

    public static CombatState For(Combat combat)
    {
        return States.GetValue(combat, _ => new CombatState());
    }
}

internal static class CardMechanics
{
    private static readonly MethodInfo HitEnemyMethod =
        AccessTools.Method(typeof(Combat), "HitEnemy", new[] { typeof(int) });

    public static void AddRiposte(Combat combat, int damage)
    {
        CombatState state = CombatState.For(combat);
        state.RiposteCharges++;
        state.RiposteDamage = Math.Max(state.RiposteDamage, damage);
    }

    public static void AddThorns(Combat combat, int damage)
    {
        CombatState state = CombatState.For(combat);
        state.ThornsCharges += 3;
        state.ThornsDamage = Math.Max(state.ThornsDamage, damage);
    }

    public static void BleedBurst(Combat combat, int multiplier)
    {
        CombatState state = CombatState.For(combat);
        if (state.Bleed <= 0 || multiplier <= 0 || combat.Done)
        {
            return;
        }

        int damage = state.Bleed * multiplier;
        state.Bleed = 0;
        HitEnemyMethod?.Invoke(combat, new object[] { damage });
    }

    public static void DealEnemyDamage(Combat combat, int damage)
    {
        if (damage > 0 && !combat.Done)
        {
            HitEnemyMethod?.Invoke(combat, new object[] { damage });
        }
    }
}

[HarmonyPatch(typeof(OverlayPanel), "Recruit")]
internal static class BannerSelectionPatch
{
    private static void Postfix(OverlayPanel __instance)
    {
        FieldInfo field = AccessTools.Field(typeof(OverlayPanel), "banner");
        if (field != null)
        {
            BannerState.SelectedCharacter = Mathf.Clamp((int)field.GetValue(__instance), 0, 2);
        }
    }
}

[HarmonyPatch(typeof(CollectionRules), nameof(CollectionRules.Draw))]
internal static class CharacterBannerDrawPatch
{
    private static bool Prefix(CollectionData c, System.Random rng, ref DrawAward __result)
    {
        if (c.stamps < 1)
        {
            throw new InvalidOperationException();
        }

        c.stamps--;
        c.pity++;

        int roll = rng.Next(c.pity >= 10 ? 20 : 100);
        if (roll >= 20)
        {
            c.pages += 3;
            __result = new DrawAward(0);
            return false;
        }

        c.pity = 0;
        int who = Mathf.Clamp(BannerState.SelectedCharacter, 0, 2);
        bool weapon = roll < 12;

        if (weapon)
        {
            bool duplicate = c.OwnsWeapon(who);
            c.weapons |= 1 << who;
            if (duplicate)
            {
                c.pages += 10;
            }

            __result = new DrawAward(2 + who, duplicate);
            return false;
        }

        int variant = rng.Next(NightData.WardrobeSize(who));
        int skinId = who + 3 * variant;
        bool skinDuplicate = c.OwnsSkin(skinId);
        c.skins |= 1 << skinId;
        if (skinDuplicate)
        {
            c.pages += 10;
        }

        __result = new DrawAward(5 + skinId, skinDuplicate);
        return false;
    }
}

[HarmonyPatch(typeof(Catalog), "Install")]
internal static class ExtraCardsInstallPatch
{
    private static void Prefix(ref CardData[] cards)
    {
        List<CardData> installed = (cards ?? Array.Empty<CardData>()).ToList();
        foreach (CardData card in ExtraCards.Build())
        {
            if (!installed.Any(x => x != null && x.id == card.id))
            {
                installed.Add(card);
            }
        }

        cards = installed.ToArray();
    }
}

[HarmonyPatch(typeof(Ink), nameof(Ink.CardFace))]
internal static class ExtraCardArtPatch
{
    private static bool Prefix(int id, ref Texture __result)
    {
        if (CardArt.TryGet(id, out Texture texture))
        {
            __result = texture;
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(NightPanel), "Shop")]
internal static class ShopContextPatch
{
    private static void Prefix()
    {
        ShopUiState.Active = true;
        ShopUiState.LastCardId = 0;
    }

    private static void Postfix()
    {
        ShopUiState.Active = false;
    }
}

[HarmonyPatch(typeof(Ink), "PostalCard", new[]
{
    typeof(int), typeof(Vector2), typeof(float), typeof(float), typeof(bool), typeof(bool)
})]
internal static class ShopCardArtStatePatch
{
    private static void Prefix(int id)
    {
        if (ShopUiState.Active)
        {
            ShopUiState.LastCardId = id;
        }
    }
}

[HarmonyPatch(typeof(Ink), nameof(Ink.Txt))]
internal static class ShopCostTextPatch
{
    private static void Prefix(ref string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var shopPriceMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"^卡牌\s*[·•]\s*(\d+)$");
        if (ShopUiState.Active && shopPriceMatch.Success && ShopUiState.LastCardId > 0)
        {
            try
            {
                int actionCost = Combat.Cost(ShopUiState.LastCardId);
                text = actionCost + "费 · " + shopPriceMatch.Groups[1].Value + "星邮币";
                return;
            }
            catch
            {
                // 配置异常时保留原版商店文本，避免影响商店绘制。
            }
        }

        if (text.Contains("切换展示不改变奖池或概率"))
        {
            text = "当前角色池：" + NightData.Partners[BannerState.SelectedCharacter] +
                   " 的专武与时装；书页概率不变。";
            return;
        }

        text = text.Replace(
            "三名角色在同类奖励中等概率。",
            "专武与时装仅出当前所选角色。");
    }
}

internal static class CardCompatibility
{
    public static bool IsExtraCard(int id)
    {
        return id >= 26 && id <= 33;
    }

    public static bool IsBoostBlocked(int id)
    {
        return id >= 16 && !IsExtraCard(id);
    }

    public static bool IsCurseCard(int id)
    {
        return id >= 21 && id < 26;
    }
}

[HarmonyPatch(typeof(Market), nameof(Market.RemovalCost))]
internal static class ExtraCardRemovalCostPatch
{
    private static void Postfix(Run r, int card, ref int __result)
    {
        if (r.trip.stop != Stop.Phone && CardCompatibility.IsExtraCard(card))
        {
            __result = 50;
        }
    }
}

[HarmonyPatch(typeof(Market), nameof(Market.Act))]
internal static class MarketActCardThresholdPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return CardThresholdTranspiler.Transform(instructions);
    }
}

[HarmonyPatch(typeof(NightPanel), "EditDeck")]
internal static class EditDeckCardThresholdPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return CardThresholdTranspiler.Transform(instructions);
    }
}

internal static class CardThresholdTranspiler
{
    public static IEnumerable<CodeInstruction> Transform(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = instructions.ToList();
        MethodInfo boostBlocked = AccessTools.Method(typeof(CardCompatibility), nameof(CardCompatibility.IsBoostBlocked));
        MethodInfo curseCard = AccessTools.Method(typeof(CardCompatibility), nameof(CardCompatibility.IsCurseCard));

        for (int i = 0; i < codes.Count - 1; i++)
        {
            if (IsLoadInteger(codes[i], 16) && IsGreaterOrEqualBranch(codes[i + 1]))
            {
                object target = codes[i + 1].operand;
                codes[i] = new CodeInstruction(OpCodes.Call, boostBlocked);
                codes[i + 1] = new CodeInstruction(GetTrueBranchOpcode(codes[i + 1].opcode), target);
                continue;
            }

            if (IsLoadInteger(codes[i], 21) && IsGreaterOrEqualBranch(codes[i + 1]))
            {
                object target = codes[i + 1].operand;
                codes[i] = new CodeInstruction(OpCodes.Call, curseCard);
                codes[i + 1] = new CodeInstruction(GetTrueBranchOpcode(codes[i + 1].opcode), target);
            }
        }

        return codes;
    }

    private static bool IsLoadInteger(CodeInstruction instruction, int value)
    {
        if (instruction.opcode == OpCodes.Ldc_I4)
        {
            return Convert.ToInt32(instruction.operand) == value;
        }

        if (instruction.opcode == OpCodes.Ldc_I4_S)
        {
            return Convert.ToInt32(instruction.operand) == value;
        }

        if (value == 0 && instruction.opcode == OpCodes.Ldc_I4_0) return true;
        if (value == 1 && instruction.opcode == OpCodes.Ldc_I4_1) return true;
        return false;
    }

    private static bool IsGreaterOrEqualBranch(CodeInstruction instruction)
    {
        return instruction.opcode == OpCodes.Bge || instruction.opcode == OpCodes.Bge_S;
    }

    private static OpCode GetTrueBranchOpcode(OpCode original)
    {
        return original == OpCodes.Bge_S ? OpCodes.Brtrue_S : OpCodes.Brtrue;
    }
}

[HarmonyPatch(typeof(OverlayPanel), nameof(OverlayPanel.Draw))]
internal static class OverlayDeckAndCodexPatch
{
    private static bool Prefix(OverlayPanel __instance)
    {
        GameManager game = ModUi.Game(__instance);
        if (game == null)
        {
            return true;
        }

        if (game.modal != Modal.Rules)
        {
            ModUi.RulesOpen = false;
        }

        if (game.modal == Modal.Rules)
        {
            ModUi.DrawRules(__instance, game);
            return false;
        }

        if (game.modal == Modal.Deck)
        {
            ModUi.DrawDeck(game);
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(OverlayPanel), "Tone")]
internal static class BagWeaponSkinColorSwapPatch
{
    private static void Postfix(int id, ref Color __result)
    {
        if (id >= 2 && id < 5)
        {
            __result = Ink.Hex("9974bc");
        }
        else if (id >= 5)
        {
            __result = Ink.Hex("c88c51");
        }
    }
}

[HarmonyPatch(typeof(Combat), "BeginTurn")]
internal static class BleedTurnPatch
{
    private static readonly MethodInfo EnemyHpSetter =
        AccessTools.PropertySetter(typeof(BattleState), nameof(BattleState.EnemyHp));

    private static readonly MethodInfo MessageSetter =
        AccessTools.PropertySetter(typeof(BattleState), nameof(BattleState.Message));

    private static readonly MethodInfo PhasePendingSetter =
        AccessTools.PropertySetter(typeof(BattleState), nameof(BattleState.PhasePending));

    private static readonly PropertyInfo OpponentProperty =
        AccessTools.Property(typeof(Combat), "Opponent");

    private static void Postfix(Combat __instance)
    {
        CombatState state = CombatState.For(__instance);
        if (state.Bleed <= 0 || __instance.Turn <= 1 || __instance.Done)
        {
            return;
        }

        int damage = state.Bleed;
        int before = __instance.EnemyHp;
        int after = Math.Max(0, before - damage);
        EnemyHpSetter.Invoke(__instance, new object[] { after });
        state.Bleed = Math.Max(0, state.Bleed - 2);
        MessageSetter.Invoke(__instance, new object[] { "流血造成 " + (before - after) + " 点伤害" });

        object opponent = OpponentProperty?.GetValue(__instance);
        if (opponent != null && PhasePendingSetter != null)
        {
            FieldInfo thresholdField = AccessTools.Field(opponent.GetType(), "threshold");
            int threshold = thresholdField != null ? (int)thresholdField.GetValue(opponent) : 0;
            if (threshold > 0 && !__instance.Phase && __instance.EnemyHp <= threshold)
            {
                PhasePendingSetter.Invoke(__instance, new object[] { !__instance.Done });
            }
        }
    }
}

[HarmonyPatch(typeof(Combat), "ResolveStrike")]
internal static class EnemyStrikeScopePatch
{
    private static void Prefix(Combat __instance)
    {
        CombatState.For(__instance).EnemyStrike = true;
    }

    private static void Postfix(Combat __instance)
    {
        CombatState state = CombatState.For(__instance);
        state.EnemyStrike = false;
        if (!string.IsNullOrEmpty(state.PendingMessage))
        {
            AccessTools.PropertySetter(typeof(BattleState), nameof(BattleState.Message))
                ?.Invoke(__instance, new object[] { state.PendingMessage });
            state.PendingMessage = null;
        }
    }
}

[HarmonyPatch(typeof(Combat), "HitPlayer")]
internal static class RiposteDamagePatch
{
    private static readonly MethodInfo ShieldSetter =
        AccessTools.PropertySetter(typeof(BattleState), nameof(BattleState.Shield));

    private static readonly MethodInfo HitEnemyMethod =
        AccessTools.Method(typeof(Combat), "HitEnemy", new[] { typeof(int) });

    private static bool Prefix(Combat __instance, int amount)
    {
        CombatState state = CombatState.For(__instance);
        if (state.EnemyStrike && amount > 0)
        {
            state.HpBeforeStrike = __instance.Hp;
        }

        if (!state.EnemyStrike || state.RiposteCharges <= 0 || amount <= 0 || __instance.Done)
        {
            return true;
        }

        int shieldBlocked = Math.Min(__instance.Shield, amount);
        int hpDamage = amount - shieldBlocked;
        if (hpDamage <= 0)
        {
            return true;
        }

        ShieldSetter.Invoke(__instance, new object[] { __instance.Shield - shieldBlocked });
        state.RiposteCharges--;

        int reflected = state.RiposteDamage;
        CardMechanics.DealEnemyDamage(__instance, reflected);

        state.PendingMessage = "反弹下次伤害 · 抵消 " + hpDamage + " 点生命伤害" +
                               (reflected > 0 ? "，反伤 " + reflected + " 点" : "");
        return false;
    }

    private static void Postfix(Combat __instance)
    {
        CombatState state = CombatState.For(__instance);
        if (!state.EnemyStrike || __instance.Done || state.ThornsCharges <= 0)
        {
            return;
        }

        int hpLost = Math.Max(0, state.HpBeforeStrike - __instance.Hp);
        if (hpLost <= 0)
        {
            return;
        }

        state.ThornsCharges--;
        int damage = state.ThornsDamage;
        CardMechanics.DealEnemyDamage(__instance, damage);
        state.PendingMessage = "倒刺反伤 " + damage + " 点";
    }
}

internal static class StoryInputState
{
    public static bool BlockMapEntry;
}

[HarmonyPatch(typeof(UIManager), nameof(UIManager.Render))]
internal static class StoryRenderScopePatch
{
    private static void Prefix(UIManager __instance)
    {
        StoryInputState.BlockMapEntry = __instance != null && __instance.Reading;
    }

    private static void Postfix()
    {
        StoryInputState.BlockMapEntry = false;
    }
}

[HarmonyPatch(typeof(GameManager), nameof(GameManager.Open))]
internal static class StoryMapOpenPatch
{
    private static bool Prefix(Modal m)
    {
        return !(StoryInputState.BlockMapEntry && m == Modal.RouteMap);
    }
}

[HarmonyPatch(typeof(Ink), nameof(Ink.Shortcut), new[]
{
    typeof(float), typeof(float), typeof(string), typeof(string), typeof(KeyCode)
})]
internal static class StoryTabLabelPatch
{
    private static bool Prefix(float x, float y, string key, ref bool __result)
    {
        if (!StoryInputState.BlockMapEntry || key != "Tab" || Math.Abs(x - 950f) > 0.5f)
        {
            return true;
        }

        __result = false;
        return false;
    }
}

internal static class ModUi
{
    public static int RulesTab;
    public static int? PendingRulesTab;
    public static bool RulesOpen;
    public static int DeckPage;
    public static int CodexScrollRow;

    private static int selectedDeck = -1;
    private static int selectedCodex = -1;
    private static bool draggingCodexScrollbar;

    private static readonly FieldInfo LegendField = AccessTools.Field(typeof(OverlayPanel), "legend");
    private static readonly MethodInfo LegendMethod = AccessTools.Method(typeof(OverlayPanel), "Legend");

    private const string GuideText =
        "每轮抽 5 张牌，获得 3 点行动力。悬停查看费用与效果，点击出牌。\n从三件包裹中选择一件，决定自己签收或转交对手，然后结束回合。\n可先出牌，也能先签收。提前击败对手立即获胜。\n\n白栞同行时可在右侧包裹栏阅读清单与线索。夏弥强化黑信，弥生可改签。\n先点查验牌或券，再点未知包裹。选目标时可右键取消。\n\n黑信造成 8 点伤害，明信片恢复 6 点生命。\n雨伞自收得 7 盾，转交给对手下轮加 7 盾。护盾每轮清空。\n星光邮票自收行动力 +1，转交使对手本轮攻击 +4。\n\nTab 地图    ·    Esc 暂停    ·    F1 指南/图鉴    ·    M 切换声音    ·    Alt + Enter 切换全屏";

    public static GameManager Game(OverlayPanel panel)
    {
        return AccessTools.Field(typeof(BasePanel), "game")?.GetValue(panel) as GameManager;
    }

    public static void OpenCodexFromDeck(GameManager game)
    {
        RulesTab = 2;
        PendingRulesTab = 2;
        CodexScrollRow = 0;
        selectedCodex = -1;
        game.Open(Modal.Rules);
    }

    public static void DrawRules(OverlayPanel panel, GameManager game)
    {
        if (!RulesOpen)
        {
            if (PendingRulesTab.HasValue)
            {
                RulesTab = PendingRulesTab.Value;
                PendingRulesTab = null;
            }
            else if (LegendField != null)
            {
                RulesTab = (bool)LegendField.GetValue(panel) ? 1 : 0;
            }
            RulesOpen = true;
        }

        Ink.Box(0f, 0f, 1600f, 900f, Ink.Fade(Ink.Black, 0.82f));
        Ink.Sheet(285f, 94f, 1030f, 710f);

        string title = RulesTab == 0 ? "投递指南" : (RulesTab == 1 ? "地图图鉴" : "卡牌图鉴");
        float titleY = RulesTab == 2 ? 102f : 130f;
        Ink.Brush(334f, titleY, 930f, 90f, title, 54, Ink.Gold);

        if (RulesTab == 0)
        {
            Ink.Txt(357f, 235f, 890f, 420f, GuideText, 21, Ink.Paper, TextAnchor.MiddleLeft);
        }
        else if (RulesTab == 1)
        {
            LegendMethod?.Invoke(panel, null);
        }
        else
        {
            DrawCodexContent(game);
        }

        string[] tabs = { "战斗指南", "地图图鉴", "卡牌图鉴" };
        for (int i = 0; i < tabs.Length; i++)
        {
            float x = 315f + i * 220f;
            if (Ink.Btn(x, 716f, 205f, 56f, tabs[i], i == 2 ? "book" : "", RulesTab == i ? 1 : 0, true, 20))
            {
                RulesTab = i;
                game.Sfx("select");
            }
        }

        if (Ink.Btn(1110f, 716f, 180f, 56f, "返回", "back", 1))
        {
            game.Escape();
        }
    }

    public static void DrawDeck(GameManager game)
    {
        Run run = game.run;
        Ink.Box(0f, 0f, 1600f, 900f, Ink.Fade(Ink.Black, 0.88f));
        Ink.Sheet(285f, 94f, 1030f, 710f);
        Ink.Brush(334f, 102f, 930f, 90f, "本局牌组", 54, Ink.Gold);

        if (run == null)
        {
            Ink.Txt(310f, 330f, 980f, 60f, "当前没有进行中的牌组。", 24, Ink.Paper);
            if (Ink.Btn(1110f, 716f, 180f, 56f, "返回", "back", 1))
            {
                game.Escape();
            }
            return;
        }

        List<DeckGroup> groups = BuildDeckGroups(run);
        const int pageSize = 12;
        int pageCount = Math.Max(1, (groups.Count + pageSize - 1) / pageSize);
        DeckPage = Mathf.Clamp(DeckPage, 0, pageCount - 1);
        int start = DeckPage * pageSize;

        Ink.Txt(1030f, 112f, 230f, 38f, "共 " + run.deck.Count + " 张", 19, Ink.Paper, TextAnchor.MiddleRight);

        const int columns = 6;
        float cardWidth = 100f;
        float startX = 481f;
        float gapX = 120f;
        float startY = 272f;
        float gapY = 170f;

        for (int slot = 0; slot < pageSize; slot++)
        {
            int index = start + slot;
            int col = slot % columns;
            int row = slot / columns;
            float cx = startX + col * gapX;
            float cy = startY + row * gapY;
            Rect rect = new Rect(cx - cardWidth / 2f, cy - cardWidth * 5f / 6f,
                cardWidth, cardWidth * 5f / 3f);

            if (index >= groups.Count)
            {
                Ink.Box(rect.x, rect.y, rect.width, rect.height, Ink.Fade(Ink.Paper, 0.045f), 10f);
                continue;
            }

            DeckGroup group = groups[index];
            bool hover = Ink.Hover(rect.x, rect.y, rect.width, rect.height);
            bool selected = selectedDeck == group.Id;
            if (hover || selected)
            {
                Ink.Box(rect.x - 7f, rect.y - 7f, rect.width + 14f, rect.height + 14f,
                    Ink.Fade(selected ? Ink.Gold : Ink.Jade, 0.20f), 11f);
            }

            Ink.PostalCard(group.Id, new Vector2(cx, cy), cardWidth, 0f, true, selected || hover);
            Ink.Box(cx + 20f, cy - 80f, 48f, 25f, Ink.Gold, 7f);
            Ink.Txt(cx + 20f, cy - 80f, 48f, 25f, "×" + group.Count, 15, InkBlue(), TextAnchor.MiddleCenter, true);

            if (group.Upgraded)
            {
                Ink.Box(cx - 68f, cy - 80f, 44f, 25f, Ink.Jade, 7f);
                Ink.Txt(cx - 68f, cy - 80f, 44f, 25f, "强化", 13, InkBlue(), TextAnchor.MiddleCenter, true);
            }

            if (Ink.Click(rect.x, rect.y, rect.width, rect.height))
            {
                selectedDeck = group.Id;
                game.Sfx("select");
            }
        }

        DeckGroup current = groups.FirstOrDefault(g => g.Id == selectedDeck)
            ?? groups.Skip(start).FirstOrDefault();
        DrawDetail(current?.Id ?? 0, current?.Upgraded ?? false,
            current == null ? "将鼠标移到卡牌上查看效果。" : null, 540f);

        string extras = BuildExtras(run);
        if (!string.IsNullOrEmpty(extras))
        {
            Ink.Txt(310f, 662f, 980f, 24f, extras, 15, Ink.Muted, TextAnchor.MiddleLeft);
        }

        if (Ink.Btn(315f, 712f, 140f, 56f, "上一页", "", 0, DeckPage > 0, 19))
        {
            DeckPage--;
            selectedDeck = -1;
        }
        Ink.Txt(465f, 712f, 90f, 56f, (DeckPage + 1) + " / " + pageCount, 18, Ink.Paper);
        if (Ink.Btn(565f, 712f, 140f, 56f, "下一页", "", 0, DeckPage + 1 < pageCount, 19))
        {
            DeckPage++;
            selectedDeck = -1;
        }
        if (Ink.Btn(760f, 712f, 205f, 56f, "卡牌图鉴", "book", 0, true, 20))
        {
            OpenCodexFromDeck(game);
        }
        if (Ink.Btn(1110f, 712f, 180f, 56f, "返回", "back", 1))
        {
            game.Escape();
        }
    }

    private static void DrawCodexContent(GameManager game)
    {
        List<CardData> cards = Catalog.Cards.Values
            .Where(c => c != null && c.id >= 1 && c.id <= ExtraCards.VisibleMaxId)
            .OrderBy(c => c.id)
            .ToList();

        const int columns = 6;
        const int visibleRows = 2;
        int totalRows = Math.Max(1, (cards.Count + columns - 1) / columns);
        int maxScroll = Math.Max(0, totalRows - visibleRows);
        CodexScrollRow = Mathf.Clamp(CodexScrollRow, 0, maxScroll);

        Rect scrollView = new Rect(420f, 180f, 780f, 360f);
        if (Ink.Hover(scrollView.x, scrollView.y, scrollView.width, scrollView.height))
        {
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f)
            {
                CodexScrollRow = Mathf.Clamp(CodexScrollRow - (wheel > 0f ? 1 : -1), 0, maxScroll);
            }
        }

        float cardWidth = 100f;
        float cardHeight = cardWidth * 5f / 3f;
        float startX = 481f;
        float gapX = 120f;
        float startY = 272f;
        float gapY = 170f;

        for (int slot = 0; slot < columns * visibleRows; slot++)
        {
            int localRow = slot / columns;
            int col = slot % columns;
            int absoluteRow = CodexScrollRow + localRow;
            int index = absoluteRow * columns + col;
            float cx = startX + col * gapX;
            float cy = startY + localRow * gapY;
            Rect rect = new Rect(cx - cardWidth / 2f, cy - cardHeight / 2f, cardWidth, cardHeight);

            if (index >= cards.Count)
            {
                Ink.Box(rect.x, rect.y, rect.width, rect.height, Ink.Fade(Ink.Paper, 0.045f), 10f);
                continue;
            }

            CardData card = cards[index];
            bool hover = Ink.Hover(rect.x, rect.y, rect.width, rect.height);
            bool selected = selectedCodex == card.id;
            if (hover || selected)
            {
                Ink.Box(rect.x - 7f, rect.y - 7f, rect.width + 14f, rect.height + 14f,
                    Ink.Fade(selected ? Ink.Gold : Ink.Jade, 0.20f), 11f);
            }

            Ink.PostalCard(card.id, new Vector2(cx, cy), cardWidth, 0f, true, selected || hover);
            if (Ink.Click(rect.x, rect.y, rect.width, rect.height))
            {
                selectedCodex = card.id;
                game.Sfx("select");
            }
        }

        Rect track = new Rect(1159f, 200f, 10f, 326f);
        float handleHeight = Mathf.Max(42f, track.height * visibleRows / totalRows);
        float scrollRange = Math.Max(1f, track.height - handleHeight);
        float handleY = track.y + (maxScroll <= 0 ? 0f : scrollRange * CodexScrollRow / maxScroll);
        Rect handle = new Rect(track.x - 3f, handleY, track.width + 6f, handleHeight);

        Ink.Box(track.x, track.y, track.width, track.height, Ink.Fade(Ink.Paper, 0.13f), 5f);
        Ink.Box(handle.x, handle.y, handle.width, handle.height,
            Ink.Fade(draggingCodexScrollbar ? Ink.Gold : Ink.Jade, 0.72f), 6f);

        bool mouseDown = Input.GetMouseButtonDown(0);
        bool mouseHeld = Input.GetMouseButton(0);
        bool mouseUp = Input.GetMouseButtonUp(0);

        if (mouseDown && Ink.Hover(track.x, track.y, track.width, track.height))
        {
            draggingCodexScrollbar = true;
        }

        if (draggingCodexScrollbar && (mouseDown || mouseHeld))
        {
            float center = Ink.Mouse.y - track.y - handleHeight / 2f;
            CodexScrollRow = maxScroll <= 0
                ? 0
                : Mathf.Clamp(Mathf.RoundToInt(center / scrollRange * maxScroll), 0, maxScroll);
        }

        if (mouseUp)
        {
            draggingCodexScrollbar = false;
        }

        int detailIndex = -1;
        int detailId = 0;
        if (selectedCodex >= 0)
        {
            detailIndex = cards.FindIndex(c => c.id == selectedCodex);
            if (detailIndex >= 0)
            {
                detailId = selectedCodex;
            }
        }

        if (detailId == 0 && cards.Count > 0)
        {
            int firstVisible = CodexScrollRow * columns;
            detailIndex = Math.Min(firstVisible, cards.Count - 1);
            detailId = cards[detailIndex].id;
        }

        DrawDetail(detailId, false, null, 552f, detailIndex + 1, cards.Count);
    }

    private static void DrawDetail(int id, bool upgraded, string emptyHint, float y,
        int? number = null, int total = 0)
    {
        Ink.Box(285f, y, 1030f, 116f, Ink.Fade(Ink.Black, 0.42f), 9f);
        if (id <= 0 || !Catalog.Cards.ContainsKey(id))
        {
            Ink.Txt(310f, y + 18f, 980f, 70f, emptyHint ?? "暂无卡牌信息。", 21, Ink.Muted, TextAnchor.MiddleLeft);
            return;
        }

        string numberSuffix = number.HasValue && total > 0 ? "（" + number.Value + "/" + total + "）" : "";
        string title = Combat.Name(id) + (upgraded ? "＋" : "") + numberSuffix;
        string cost = IsUnplayable(id) ? "无法打出" : Combat.Cost(id) + " 费";
        Color costColor = IsCurse(id) ? Ink.Red : Ink.Jade;
        Ink.Txt(310f, y + 12f, 760f, 38f, title, 24, Ink.Paper, TextAnchor.MiddleLeft, true);
        Ink.Txt(1080f, y + 12f, 210f, 38f, cost, 21, costColor, TextAnchor.MiddleRight, true);
        Ink.Txt(310f, y + 54f, 980f, 54f, Combat.Desc(id), 19, Ink.Paper, TextAnchor.MiddleLeft);
    }

    private static List<DeckGroup> BuildDeckGroups(Run run)
    {
        HashSet<int> upgradedIds = new HashSet<int>();
        Journey trip = run.trip;
        if (trip?.upgraded != null)
        {
            foreach (int index in trip.upgraded)
            {
                if (index >= 0 && index < run.deck.Count)
                {
                    upgradedIds.Add(run.deck[index]);
                }
            }
        }

        return run.deck
            .Where(id => id > 0)
            .GroupBy(id => id)
            .OrderBy(g => g.Key)
            .Select(g => new DeckGroup
            {
                Id = g.Key,
                Count = g.Count(),
                Upgraded = g.Any(upgradedIds.Contains)
            })
            .ToList();
    }

    private static string BuildExtras(Run run)
    {
        List<string> parts = new List<string>();
        if (run.relic > 0 && run.relic < Catalog.Relics.Count)
        {
            parts.Add("遗物：" + Catalog.Relics[run.relic].title);
        }

        Journey trip = run.trip;
        if (trip != null)
        {
            if (trip.charms != null)
            {
                foreach (int charm in trip.charms)
                {
                    if (charm >= 0 && charm < NightData.Names.Length)
                    {
                        parts.Add(NightData.Names[charm]);
                    }
                }
            }
            if (trip.flowerCharm) parts.Add("勿忘我花符");
            if (trip.newspaper) parts.Add("旧报纸");
            if (trip.oldLetter) parts.Add("没写地址的信");
        }

        string result = string.Join("    ·    ", parts);
        return result.Length > 92 ? result.Substring(0, 92) + "…" : result;
    }

    private static bool IsCurse(int id)
    {
        return id >= 21 && id < 26;
    }

    private static bool IsUnplayable(int id)
    {
        return id == 17 || id == 20;
    }

    private static Color InkBlue()
    {
        return Ink.Hex("1e293e");
    }

    private sealed class DeckGroup
    {
        public int Id;
        public int Count;
        public bool Upgraded;
    }
}

internal static class ExtraCards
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

internal static class CardArt
{
    private static readonly Dictionary<int, Texture2D> Cache = new Dictionary<int, Texture2D>();

    public static bool TryGet(int id, out Texture texture)
    {
        texture = null;
        if (!CardCompatibility.IsExtraCard(id))
        {
            return false;
        }

        int fileId = ExtraCards.ArtFileId(id);
        if (Cache.TryGetValue(fileId, out Texture2D cached) && cached)
        {
            texture = cached;
            return true;
        }

        try
        {
            string path = Path.Combine(BepInEx.Paths.PluginPath, "RainPostArt", fileId + ".png");
            if (!File.Exists(path))
            {
                return false;
            }

            Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            if (!ImageConversion.LoadImage(loaded, File.ReadAllBytes(path)))
            {
                return false;
            }

            Cache[fileId] = loaded;
            texture = loaded;
            return true;
        }
        catch
        {
            return false;
        }
    }
}

internal static class BattleChibiState
{
    public static bool Active;
    public static int Partner = -1;
    public static int Skin = -1;

    public static string OriginalPath => "NightRun/P" + Partner;
    public static string CustomPath => "RainPostChibi/" + Skin;
}

[HarmonyPatch(typeof(FightView), "Companion", new[] { typeof(Combat) })]
internal static class BattleChibiScopePatch
{
    private static readonly FieldInfo GameField = AccessTools.Field(typeof(FightView), "game");

    private static void Prefix(FightView __instance, Combat f)
    {
        BattleChibiState.Active = false;
        BattleChibiState.Partner = -1;
        BattleChibiState.Skin = -1;

        Journey trip = f?.Trip;
        if (trip == null || trip.partner < 0 || trip.partner >= 3 || GameField == null)
        {
            return;
        }

        if (!(GameField.GetValue(__instance) is GameManager game) || game.Collection == null)
        {
            return;
        }

        BattleChibiState.Partner = trip.partner;
        BattleChibiState.Skin = game.Collection.Equipped(trip.partner);
        BattleChibiState.Active = true;
    }

    private static void Postfix()
    {
        BattleChibiState.Active = false;
        BattleChibiState.Partner = -1;
        BattleChibiState.Skin = -1;
    }
}

[HarmonyPatch(typeof(Ink), nameof(Ink.Photo))]
internal static class BattleChibiPhotoPatch
{
    private static void Prefix(ref string path)
    {
        if (!BattleChibiState.Active || BattleChibiState.Skin < 0)
        {
            return;
        }

        if (path != BattleChibiState.OriginalPath)
        {
            return;
        }

        if (BattleChibiArt.Exists(BattleChibiState.Skin))
        {
            path = BattleChibiState.CustomPath;
        }
    }
}

[HarmonyPatch(typeof(Ink), nameof(Ink.Tex))]
internal static class BattleChibiTexPatch
{
    private const string ResourcePrefix = "RainPostChibi/";

    private static bool Prefix(string name, ref Texture2D __result)
    {
        if (string.IsNullOrEmpty(name) || !name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
        {
            return true;
        }

        string idText = name.Substring(ResourcePrefix.Length);
        if (!int.TryParse(idText, out int id))
        {
            return true;
        }

        __result = BattleChibiArt.Load(id);
        return false;
    }
}

internal static class BattleChibiArt
{
    private static readonly Dictionary<int, Texture2D> Cache = new Dictionary<int, Texture2D>();

    public static bool Exists(int id)
    {
        return File.Exists(GetPath(id));
    }

    public static Texture2D Load(int id)
    {
        if (Cache.TryGetValue(id, out Texture2D cached) && cached)
        {
            return cached;
        }

        string path = GetPath(id);
        if (!File.Exists(path))
        {
            return null;
        }

        Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp
        };

        if (!ImageConversion.LoadImage(source, File.ReadAllBytes(path)))
        {
            UnityEngine.Object.Destroy(source);
            return null;
        }

        // 已在外部完成抠图和收边的 PNG 直接使用，避免再次按白底处理而侵蚀半透明边缘。
        if (HasTransparentBorder(source))
        {
            Cache[id] = source;
            return source;
        }

        Texture2D cutout = RemoveStudioWhite(source);
        UnityEngine.Object.Destroy(source);
        Cache[id] = cutout;
        return cutout;
    }

    private static bool HasTransparentBorder(Texture2D texture)
    {
        Color32[] pixels = texture.GetPixels32();
        int width = texture.width;
        int height = texture.height;

        for (int x = 0; x < width; x++)
        {
            if (pixels[x].a < 250 || pixels[(height - 1) * width + x].a < 250)
            {
                return true;
            }
        }

        for (int y = 0; y < height; y++)
        {
            if (pixels[y * width].a < 250 || pixels[y * width + width - 1].a < 250)
            {
                return true;
            }
        }

        return false;
    }

    private static string GetPath(int id)
    {
        return Path.Combine(BepInEx.Paths.PluginPath, "RainPostChibi", id + ".png");
    }

    // 与游戏 NightPortrait 的白底连通域去除和边缘反混合算法保持一致，
    // 但不调用 Resources.UnloadAsset，因为这里的贴图来自插件目录。
    private static Texture2D RemoveStudioWhite(Texture2D texture)
    {
        int width = texture.width;
        int height = texture.height;
        int count = width * height;
        Color32[] pixels = texture.GetPixels32();
        bool[] background = new bool[count];
        bool[] seen = new bool[count];
        Queue<int> queue = new Queue<int>();

        void Seed(int index)
        {
            if (index < 0 || index >= count || seen[index] || !IsWhiteBackground(pixels[index]))
            {
                return;
            }

            seen[index] = true;
            background[index] = true;
            queue.Enqueue(index);
        }

        for (int x = 0; x < width; x++)
        {
            Seed(x);
            Seed((height - 1) * width + x);
        }

        for (int y = 0; y < height; y++)
        {
            Seed(y * width);
            Seed(y * width + width - 1);
        }

        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int x = index % width;

            if (x > 0) Seed(index - 1);
            if (x < width - 1) Seed(index + 1);
            if (index >= width) Seed(index - width);
            if (index < count - width) Seed(index + width);
        }

        Color32[] output = (Color32[])pixels.Clone();
        for (int i = 0; i < count; i++)
        {
            if (background[i])
            {
                output[i] = new Color32(0, 0, 0, 0);
                continue;
            }

            Color32 current = pixels[i];
            int minimum = MinChannel(current);
            if (minimum < 22)
            {
                continue;
            }

            int x = i % width;
            int y = i / width;
            bool touchesBackground = false;
            int localMinimum = minimum;

            for (int yy = Math.Max(0, y - 1); yy <= Math.Min(height - 1, y + 1); yy++)
            {
                for (int xx = Math.Max(0, x - 1); xx <= Math.Min(width - 1, x + 1); xx++)
                {
                    int neighbor = yy * width + xx;
                    if (background[neighbor])
                    {
                        touchesBackground = true;
                    }
                    else
                    {
                        localMinimum = Math.Min(localMinimum, MinChannel(pixels[neighbor]));
                    }
                }
            }

            if (!touchesBackground)
            {
                continue;
            }

            float opacity = Mathf.Clamp01((255f - minimum) / Math.Max(1, 255 - localMinimum));
            if (opacity < 0.15f)
            {
                output[i] = new Color32(0, 0, 0, 0);
            }
            else
            {
                output[i] = new Color32(
                    UnmixChannel(current.r, opacity),
                    UnmixChannel(current.g, opacity),
                    UnmixChannel(current.b, opacity),
                    (byte)(opacity * current.a));
            }
        }

        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp
        };
        result.SetPixels32(output);
        result.Apply(true, false);
        return result;
    }

    private static bool IsWhiteBackground(Color32 color)
    {
        int minimum = MinChannel(color);
        int maximum = Math.Max(color.r, Math.Max(color.g, color.b));
        return color.a == 0 || (minimum >= 230 && maximum - minimum <= 14);
    }

    private static int MinChannel(Color32 color)
    {
        return Math.Min(color.r, Math.Min(color.g, color.b));
    }

    private static byte UnmixChannel(byte value, float opacity)
    {
        return (byte)Mathf.Clamp(255f - (255f - value) / opacity, 0f, 255f);
    }
}

}
