using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace RainPost {
public sealed partial class OverlayPanel
{
    int RulesTab;
    int? PendingRulesTab;

    int DeckPage;
    int CodexScrollRow;

    private int selectedDeck = -1;
    private int selectedCodex = -1;
    private bool draggingCodexScrollbar;

    private const string GuideText =
        "每轮抽 5 张牌，获得 3 点行动力。悬停查看费用与效果，点击出牌。\n从三件包裹中选择一件，决定自己签收或转交对手，然后结束回合。\n可先出牌，也能先签收。提前击败对手立即获胜。\n\n白栞同行时可在右侧包裹栏阅读清单与线索。夏弥强化黑信，弥生可改签。\n先点查验牌或券，再点未知包裹。选目标时可右键取消。\n\n黑信造成 8 点伤害，明信片恢复 6 点生命。\n雨伞自收得 7 盾，转交给对手下轮加 7 盾。护盾每轮清空。\n星光邮票自收行动力 +1，转交使对手本轮攻击 +4。\n\nTab 地图    ·    Esc 暂停    ·    F1 指南/图鉴    ·    M 切换声音    ·    Alt + Enter 切换全屏";

    void OpenCodexFromDeck(GameManager game)
    {
        RulesTab = 2;
        PendingRulesTab = 2;
        CodexScrollRow = 0;
        selectedCodex = -1;
        game.Open(Modal.Rules);
    }

    void DrawRules()
    {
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
            Legend();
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

    void DrawDeck()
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
            bool selected = selectedDeck == index;
            if (hover || selected)
            {
                Ink.Box(rect.x - 7f, rect.y - 7f, rect.width + 14f, rect.height + 14f,
                    Ink.Fade(selected ? Ink.Gold : Ink.Jade, 0.20f), 11f);
            }

            Ink.PostalCard(group.Id, new Vector2(cx, cy), cardWidth, 0f, true, selected || hover);
            Ink.Box(cx + 20f, cy - 80f, 48f, 25f, Ink.Gold, 7f);
            Ink.Txt(cx + 20f, cy - 80f, 48f, 25f, "×" + group.Count, 15, InkBlue, TextAnchor.MiddleCenter, true);

            if (group.Upgraded)
            {
                Ink.Box(cx - 68f, cy - 80f, 44f, 25f, Ink.Jade, 7f);
                Ink.Txt(cx - 68f, cy - 80f, 44f, 25f, "强化", 13, InkBlue, TextAnchor.MiddleCenter, true);
            }

            if (Ink.Click(rect.x, rect.y, rect.width, rect.height))
            {
                selectedDeck = index;
                game.Sfx("select");
            }
        }

        DeckGroup current = groups.ElementAtOrDefault(selectedDeck)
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

    private void DrawCodexContent(GameManager game)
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

        int previousRow=CodexScrollRow;
        if(Ink.Btn(1192,250,96,50,"上翻","",0,CodexScrollRow>0,18))
            CodexScrollRow=Math.Max(0,CodexScrollRow-visibleRows);
        if(Ink.Btn(1192,407,96,50,"下翻","",0,CodexScrollRow<maxScroll,18))
            CodexScrollRow=Math.Min(maxScroll,CodexScrollRow+visibleRows);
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

        if(previousRow!=CodexScrollRow)selectedCodex=-1;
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

    private void DrawDetail(int id, bool upgraded, string emptyHint, float y,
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
        Ink.Txt(310f, y + 54f, 980f, 54f, Combat.Desc(id)+(upgraded?" · "+Combat.Bonus(id):""), 19, Ink.Paper, TextAnchor.MiddleLeft);
    }

    private List<DeckGroup> BuildDeckGroups(Run run)
    {
        int classicBoost=run.expanded&&run.upgrade>0?run.deck.IndexOf(run.upgrade):-1;
        return run.deck.Select((id,i)=>new {Id=id,Upgraded=i==classicBoost||run.trip?.upgraded?.Contains(i)==true})
            .GroupBy(x=>x).OrderBy(g=>g.Key.Id)
            .Select(g=>new DeckGroup{Id=g.Key.Id,Upgraded=g.Key.Upgraded,Count=g.Count()}).ToList();
    }

    private string BuildExtras(Run run)
    {
        List<string> parts = new List<string>();
        if (run.relic > 0 && run.relic < Catalog.Relics.Count)
        {
            parts.Add("遗物：" + Catalog.Relics[run.relic].title);
        }

        if(run.expanded){
            if((run.sold&16)!=0)parts.Add("勿忘我花符");
            if(run.cafe==3)parts.Add("旧报纸");
            if(run.cafe==4)parts.Add("没写地址的信");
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

    private bool IsCurse(int id)
    {
        return Catalog.Curse(id);
    }

    private bool IsUnplayable(int id)
    {
        return id == 17 || id == 20 || IsCurse(id);
    }



    private sealed class DeckGroup
    {
        public int Id;
        public int Count;
        public bool Upgraded;
    }
}

}
