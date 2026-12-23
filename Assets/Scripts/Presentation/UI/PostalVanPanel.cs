using UnityEngine;
using static RainPost.Ink;
using static RainPost.PostalVanGame;
using Cell = RainPost.PostalVanGame.Cell;
namespace RainPost
{
    public sealed class PostalVanPanel : SideGameView
    {
        readonly PostalVanGame van;
        public PostalVanPanel(PostalVanGame model) : base(model,"失控的邮车","连收",3,"按 A / D 或方向键变道，首件在中间") => van=model;

        protected override void ClickBoard()
        {
            if (Click(86,659,288,135)) game.Advance(0,-1,-1);
            else if (Click(1226,659,288,135)) game.Advance(0,1,-1);
        }

        static float LaneX(double i) => 800 + 232 * ((float)i - 1);
        const float CheckLine = 707;

        static void DrawFreight(Cell type, float cx, float cy, float scale)
        {
            if (type == Cell.Empty) return;
            float s = scale;
            Color shadow = Fade(Dark, .45f);
            if (type == Cell.Block)
            {
                Box(cx - 62 * s, cy + 17 * s, 124 * s, 18 * s, shadow, 9 * s);
                for (int n = -1; n <= 1; n += 2)
                {
                    Box(cx + (n * 40 - 6) * s, cy - 35 * s, 12 * s, 65 * s, Paper, 3 * s);
                    Box(cx + (n * 40 - 17) * s, cy + 22 * s, 34 * s, 11 * s, Seal, 3 * s);
                    Disk(cx + n * 40 * s, cy - 36 * s, 8 * s, Sand);
                }
                Box(cx - 67 * s, cy - 25 * s, 134 * s, 39 * s, Seal, 4 * s);
                Box(cx - 64 * s, cy - 23 * s, 128 * s, 32 * s, Coral, 3 * s);
                for (int i = 0; i < 4; i++)
                    Line(cx + (-57 + 31 * i) * s, cy + 5 * s, cx + (-39 + 31 * i) * s, cy - 19 * s, 14 * s, Paper);
                return;
            }
            bool gilt = type == Cell.Gold;
            if (gilt)
            {
                Disk(cx, cy, 60 * s, Fade(Sand, .15f));
                Disk(cx, cy, 52 * s, Fade(Sand, .23f));
            }
            float x = cx - 45 * s, y = cy - 38 * s;
            Box(x - s * 2, y + 12 * s, 94 * s, 72 * s, shadow, 9 * s);
            Box(x, y, 90 * s, 76 * s, gilt ? Sand : Tape, 6 * s);
            Box(x, y, 90 * s, 62 * s, gilt ? Hex("#ffdc66") : Kraft, 6 * s);
            Box(x + 36 * s, y, 18 * s, 76 * s, gilt ? Seal : Hex("#ffdc9d"));
            Box(x, y + 27 * s, 90 * s, 10 * s, gilt ? Seal : Hex("#ffdc9d"));
            Box(x + 2 * s, y + 3 * s, 86 * s, 2 * s, Fade(Paper, .55f));
            if (gilt)
            {
                Disk(cx, cy - 5 * s, 19 * s, Seal);
                Disk(cx, cy - 5 * s, 14 * s, Sand);
                Disk(cx, cy - 5 * s, 9 * s, Paper);
                for (int i = 0; i < 4; i++)
                {
                    float px = cx + (i % 2 == 0 ? -53 : 53) * s;
                    float py = cy + (i < 2 ? -36 : 21) * s;
                    Line(px - 6 * s, py, px + 6 * s, py, 2 * s, Sand);
                    Line(px, py - 8 * s, px, py + 8 * s, 2 * s, Sand);
                }
            }
            else Envelope(x + 7 * s, y + 41 * s, 23 * s, Paper, Tape);
        }

        void DrawRoad()
        {
            Box(406, 125, 788, 732, Fade(Dark, .90f), 10);
            Box(448, 129, 704, 727, InkBlue);
            for (int j = 0; j < 3; j++)
            {
                float x = LaneX(j);
                Box(x - 114, 144, 228, 705, Fade(j == van.lane ? Jade : White, j == van.lane ? .073f : .016f));
                for (int k = -1; k <= 1; k += 2)
                    Box(x + k * 68 - 10, 150, 20, 703, Fade(Dark, .12f));
            }

            // Wet van.road edge lights and van.lane dividers share the same displacement as the cargo.
            float speed = (CheckLine - 268) / (float)Travel;
            float distance = TimeS * speed;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = 800 + sign * 359;
                Box(x - 4, 166, 8, 690, Sand);
                Box(x + sign * 12 - 5, 166, 10, 690, Chrome);
                for (int i = 0; i < 11; i++)
                {
                    float top = 153 + (distance + i * 65) % 715;
                    if (top > 849) continue;
                    Box(x + sign * 12 - 5, top, 10, Mathf.Min(33, 856 - top), i % 2 == 0 ? Coral : Paper);
                }
                for (int i = 0; i < 7; i++)
                {
                    float top = 149 + (distance + i * 105) % 735;
                    if (top > 853) continue;
                    Box(796 + sign * 116, top, 8, Mathf.Min(55, 855 - top), Fade(Paper, .72f), 3);
                }
            }
            for (int i = 0; i < 22; i++)
            {
                float x = 457 + (157 * i + 31) % 679;
                float y = 213 + (distance + i * 71) % 607;
                Box(x, y, 2 + i % 4, 15 + i % 19, Fade(Mist, .115f), 2);
            }
            Box(449, CheckLine - 5, 702, 10, Fade(Jade, .15f));
            Box(449, CheckLine - 1.5f, 702, 3, Jade);
            Box(LaneX(van.lane) - 111, CheckLine - 4, 222, 8, Paper, 3);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = 800 + sign * 346;
                Line(x + sign * 22, CheckLine - 18, x, CheckLine, 6, Jade);
                Line(x + sign * 22, CheckLine + 18, x, CheckLine, 6, Jade);
            }
        }

        void DrawVan()
        {
            float at = LaneX(van.VisualLane);
            float bob = Mathf.Sin(TimeS * 12) * 1.8f;
            bool crash = SinceHit < .44f && van.lastCell == Cell.Block;
            float x = at + (crash ? Mathf.Sin(SinceHit * 72) * 7 : 0);
            float y = CheckLine - 38 + bob;
            Color paint = crash ? Coral : Jade;
            // Rain-softened headlight reflections.
            for (int k = -1; k <= 1; k += 2)
            {
                float beam = x + k * 36;
                for (int i = 0; i < 9; i++)
                    Box(beam - (12 + i * 2), y - 8 - 8 * i, 24 + i * 4, 9, Fade(Sand, .38f - i * .04f), 3);
                Box(x + k * 51 - 9, y + 18, 18, 36, Dark, 6);
                Box(x + k * 51 - 9, y + 92, 18, 36, Dark, 6);
            }
            Box(x - 59, y + 10, 118, 142, Fade(Dark, .48f), 21);
            Box(x - 53, y - 2, 106, 142, Dark, 15);
            Box(x - 50, y, 100, 136, paint, 14);
            Box(x - 48, y + 1, 96, 28, Paper, 10);
            Box(x - 41, y + 20, 82, 32, Night, 9);
            Box(x - 37, y + 23, 74, 17, Chrome, 6);
            Line(x - 25, y + 24, x - 34, y + 38, 4, Fade(Paper, .58f));
            Line(x - 14, y + 24, x - 23, y + 38, 2, Fade(Paper, .58f));
            Box(x - 44, y + 54, 88, 64, Paper, 5);
            Box(x - 43, y + 112, 86, 6, Coral);
            Envelope(x - 25, y + 68, 50, InkBlue, Paper);
            Disk(x, y + 88, 6, Coral);
            Box(x - 46, y + 122, 92, 11, Night, 4);
            Box(x - 13, y + 125, 26, 8, Sand, 2);
            for (int n = -1; n <= 1; n += 2)
            {
                Box(x + n * 36 - 9, y - 3, 18, 9, Sand, 3);
                Box(x + n * 34 - 10, y + 122, 20, 11, Coral, 4);
                Box(x + n * 54 - 9, y + 35, 18, 11, paint, 4);
                if (TimeS > 0)
                {
                    float plume = (13 * TimeS) % 1;
                    Disk(x + n * 53, y + 122 + 18 * plume, 5 + plume * 6, Fade(Mist, .38f - .3f * plume));
                }
            }
        }

        void DrawArrowKey(int sign, bool interactive)
        {
            float x = sign == -1 ? 86 : 1226;
            bool hover = interactive && Hover(x, 659, 288, 135);
            bool active = interactive && game.clock - van.movedAt < .19 && (van.lane - van.laneFrom) * sign > 0;
            Color stroke = active ? Sand : hover ? Jade : Chrome;
            float y = 659 + (active ? 4 : 0);
            Box(x, 667, 288, 135, Dark, 15);
            Box(x, y, 288, 135, stroke, 15);
            Box(x + 3, y + 3, 282, 129, Night, 13);
            Box(x + 24, y + 28, 77, 80, Fade(Mist, .45f), 11);
            Box(x + 24, y + 24, 77, 77, active ? Sand : Paper, 11);
            Txt(x + 23, y + 20, 79, 79, sign < 0 ? "A" : "D", 43, InkBlue, TextAnchor.MiddleCenter, true);
            float center = x + 184;
            Line(center - 32, y + 44, center + 32, y + 44, 5, Jade);
            Line(center + sign * 31, y + 44, center + sign * 11, y + 25, 5, Jade);
            Line(center + sign * 31, y + 44, center + sign * 11, y + 63, 5, Jade);
            Txt(center - 77, y + 72, 154, 47, sign < 0 ? "左移一格" : "右移一格", 23, Paper, TextAnchor.MiddleCenter, true);
        }

        void DrawRoadSigns()
        {
            Box(86, 189, 288, 382, Fade(Night, .97f), 16);
            Txt(99, 207, 262, 43, "路上快件", 26, Paper, TextAnchor.MiddleCenter, true);
            Box(113, 267, 234, 1.5f, Chrome);
            for (int i = 0; i < 3; i++)
            {
                float y = 311 + i * 78;
                DrawFreight(i == 0 ? Cell.Boxed : i == 1 ? Cell.Gold : Cell.Block, 147, y, .61f);
                Txt(193, y - 23, 98, 45, i == 0 ? "普通件" : i == 1 ? "金件" : "路障", 21, Paper, TextAnchor.MiddleLeft);
                Txt(272, y - 24, 77, 46, i == 0 ? "+10" : i == 1 ? "+20" : "-10", 25, i == 1 ? Sand : i == 0 ? Jade : Coral, TextAnchor.MiddleRight, true);
            }
            Box(113, 509, 234, 1, Chrome);
            Txt(94, 517, 272, 45, "每连收 3 件额外 +5", 21, Sand);
            Box(1226, 189, 288, 382, Fade(Night, .97f), 16);
            Txt(1239, 207, 262, 43, "投递记录", 26, Paper, TextAnchor.MiddleCenter, true);
            Box(1253, 267, 234, 1, Chrome);
            DrawCounter(1269, 281, "普通件", game.Normal, Jade);
            DrawCounter(1269, 334, "金件", game.Gold, Sand);
            DrawCounter(1269, 387, "碰撞", game.Wrong, Coral);
            DrawCounter(1269, 440, "最高连收", game.BestCombo, Paper);
            Box(1253, 509, 234, 1, Chrome);
            Txt(1233, 517, 274, 45, "已通过  " + van.nextRow + " / 19  排", 21, Mist);

            Box(86, 595, 288, 46, Fade(Dark, .88f), 9);
            Box(1226, 595, 288, 46, Fade(Dark, .88f), 9);
            Txt(86, 595, 288, 46, "按键或点击变道", 21, Paper);
            Txt(1226, 595, 288, 46, "空道也会中断连收", 21, Paper);
        }

        protected override void DrawBoard(bool interactive)
        {
            DrawRoad();
            DrawRoadSigns();
            DrawArrowKey(-1, interactive);
            DrawArrowKey(1, interactive);
            int upcoming = van.nextRow;
            while (upcoming < Spawns.Count && Spawns[upcoming] <= game.clock)
            {
                float fraction = Mathf.Clamp01((float)((game.clock - Spawns[upcoming]) / Travel));
                float y = Mathf.Lerp(268, CheckLine, fraction);
                for (int laneIndex = 0; laneIndex < 3; laneIndex++)
                    DrawFreight(van.Freight(upcoming, laneIndex), LaneX(laneIndex), y, .83f + .17f * fraction);
                upcoming++;
            }
            Box(409, 131, 782, 86, Dark, 12);
            if (upcoming < Spawns.Count)
            {
                Txt(410, 134, 780, 26, "下一排预告", 18, Mist, TextAnchor.MiddleCenter);
                for (int i = 0; i < 3; i++)
                {
                    float x = LaneX(i);
                    Cell type = van.Freight(upcoming, i);
                    if (type == Cell.Empty) Box(x - 19, 185, 38, 3, Chrome, 2);
                    else DrawFreight(type, x, 186, .5f);
                }
            }
            else Txt(409, 131, 782, 86, van.nextRow == Spawns.Count ? "投递完成" : "最后一排", 26, Paper);
            DrawVan();
            if (SinceHit < .86f)
            {
                bool hit = van.lastCell == Cell.Boxed || van.lastCell == Cell.Gold;
                string feedback = hit ? (van.lastCell == Cell.Gold ? "金件" : "收件") + "  +" + game.lastChange
                                      : van.lastCell == Cell.Block ? "碰撞  " + game.lastChange : "空车道";
                if (game.lastBonus > 0) feedback += "   连收奖励";
                float y = 591 - 57 * SinceHit;
                Box(657, y, 286, 49, Fade(Dark, .95f), 11);
                Txt(657, y, 286, 49, feedback, 23, hit ? (game.lastBonus > 0 || van.lastCell == Cell.Gold ? Sand : Jade) : Coral, TextAnchor.MiddleCenter, true);
            }
        }
    }
}
