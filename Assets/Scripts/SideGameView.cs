using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed partial class SideGame
    {
        // All animation uses the unpaused gameplay clock. Draw on a 1600 x 900 canvas.
        static readonly Color Night = Hex("#102637"), Petrol = Hex("#143745");
        static readonly Color InkBlue = Hex("#193547"), Jade = Hex("#62d6c6");
        static readonly Color Paper = Hex("#f8efda"), Sand = Hex("#f2bc6b");
        static readonly Color Coral = Hex("#eb6b51"), Mist = Hex("#a7c9c9");
        static readonly Color Tape = Hex("#b37642"), Kraft = Hex("#d59957");
        static readonly Color Chrome = Hex("#547883"), Dark = Hex("#081a27");
        static readonly Color Seal = Hex("#af392f"), White = Color.white;
        static readonly Color[] ZoneColors = { Jade, Sand, Coral };
        static readonly string[] ZoneNames = { "住宅区", "商业区", "车站" };
        static readonly float[] Separators = { 468, 782, 1019, 1280 };
        const float WindowX = 132, WindowY = 668, WindowW = 426, WindowH = 158, WindowStep = 455;

        float TimeS => Mathf.Max(0, (float)clock);
        float SinceHit => (float)(clock - flashAt);
        Color RankColor => Grade == "S" ? Sand : Grade == "C" ? Mist : Jade;

        static Color Fade(Color c, float alpha)
        {
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        static void Disk(float x, float y, float r, Color c)
        {
            Box(x - r, y - r, r * 2, r * 2, c, r);
        }

        static void Rivet(float x, float y)
        {
            Disk(x, y + 1, 5, Dark);
            Disk(x, y, 4, Chrome);
            Line(x - 2, y + 2, x + 2, y - 2, 1.3f, InkBlue);
        }

        static void Envelope(float x, float y, float w, Color paper, Color edge)
        {
            float h = w * .65f;
            Box(x, y, w, h, paper, w * .07f);
            Line(x, y + h * .93f, x + w * .36f, y + h * .44f, w * .037f, edge);
            Line(x + w, y + h * .93f, x + w * .64f, y + h * .44f, w * .037f, edge);
            Line(x, y + h * .04f, x + w * .5f, y + h * .59f, w * .05f, edge);
            Line(x + w, y + h * .04f, x + w * .5f, y + h * .59f, w * .05f, edge);
        }

        public void Tick(float dt)
        {
            if (Finished) return;
            bool left = Input.GetKeyDown(KeyCode.A) || (Van && Input.GetKeyDown(KeyCode.LeftArrow));
            bool right = Input.GetKeyDown(KeyCode.D) || (Van && Input.GetKeyDown(KeyCode.RightArrow));
            int index = left ? 0 : Input.GetKeyDown(KeyCode.S) ? 1 : right ? 2 : -1;
            Advance(dt, (right ? 1 : 0) - (left ? 1 : 0), index);
        }

        public void Draw(bool interactive = true)
        {
            if (interactive && clock >= 0 && !Finished)
            {
                if (Van)
                {
                    if (Click(86, 659, 288, 135)) ChangeLane(-1);
                    else if (Click(1226, 659, 288, 135)) ChangeLane(1);
                }
                else if (!waiting)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (!Click(WindowX + i * WindowStep, WindowY, WindowW, WindowH)) continue;
                        Submit(i, clock);
                        break;
                    }
                }
            }
            if (Event.current.type != EventType.Repaint) return;
            if (Van) DrawStreet(interactive && clock >= 0);
            else DrawSorting(interactive && clock >= 0);
            DrawHeader();
            if (clock < 0) DrawCountdown();
        }

        void DrawHeader()
        {
            Box(73, 33, 1376, 87, Fade(Dark, .96f), 16);
            Box(93, 51, 51, 48, Petrol, 9);
            Envelope(101, 63, 35, Sand, InkBlue);
            Txt(162, 42, 306, 62, Van ? "失控的邮车" : "午夜分拣中心", 35, Paper, TextAnchor.MiddleLeft, true);
            foreach (float x in Separators) Box(x, 55, 1.5f, 40, Fade(Mist, .3f));
            Color urgency = Remaining <= 5 ? Coral : Remaining <= 10 ? Sand : Jade;
            Txt(501, 51, 80, 44, "剩余", 21, Mist);
            Txt(576, 40, 150, 63, Remaining.ToString("00.0"), 41, urgency, TextAnchor.MiddleCenter, true);
            Txt(714, 52, 47, 42, "秒", 21, Mist);
            Txt(803, 50, 80, 46, "得分", 21, Mist);
            Txt(871, 40, 137, 63, Score.ToString(), 41, Sand, TextAnchor.MiddleCenter, true);
            Txt(1039, 50, 82, 46, Van ? "连收" : "连对", 21, Mist);
            Txt(1121, 39, 68, 62, Combo.ToString(), 35, Paper, TextAnchor.MiddleCenter, true);
            int goal = Van ? 3 : 5;
            for (int i = 0; i < goal; i++)
            {
                bool complete = Combo > 0 && Combo % goal == 0 && SinceHit < .62f;
                Disk(1227 + (i - (goal - 1) / 2f) * 14, 75, 5, complete || i < Combo % goal ? Sand : Chrome);
            }
            Txt(1294, 51, 71, 44, "评级", 21, Mist);
            Txt(1357, 39, 76, 64, Grade, 40, RankColor, TextAnchor.MiddleCenter, true);
            Box(95, 111, 1332, 4, Petrol, 2);
            if (Remaining > 0) Box(95, 111, 1332 * Remaining / 30, 4, urgency, 2);
        }

        void DrawCountdown()
        {
            Box(0, 123, 1600, 777, Fade(Dark, .51f));
            int n = Mathf.Clamp(Mathf.CeilToInt(Countdown), 1, 3);
            float pulse = Countdown - Mathf.Floor(Countdown);
            Disk(800, 420, 124 + 32 * pulse, Fade(Sand, .09f + .12f * (1 - pulse)));
            Disk(800, 420, 122, Night);
            Disk(800, 420, 116, Sand);
            Disk(800, 420, 112, Night);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                Disk(800 + 102 * Mathf.Sin(a), 420 - 102 * Mathf.Cos(a), i % 6 == 0 ? 4 : 2, Sand);
            }
            Txt(690, 300, 220, 219, n.ToString(), 107 + Mathf.RoundToInt(15 * pulse), Paper, TextAnchor.MiddleCenter, true);
            Box(500, 568, 600, 66, Night, 15);
            Txt(500, 568, 600, 65, Van ? "按 A / D 或方向键变道，首件在中间" : "看清面单后，按 A / S / D 投递", 27, Paper);
        }

        static void DrawCounter(float x, float y, string title, int value, Color tint)
        {
            Disk(x + 6, y + 23, 5, tint);
            Txt(x + 26, y, 98, 45, title, 22, Paper, TextAnchor.MiddleLeft);
            Txt(x + 106, y - 1, 96, 45, value.ToString(), 28, tint, TextAnchor.MiddleRight, true);
        }

        void DrawConveyor()
        {
            Box(75, 255, 1450, 314, Fade(Dark, .93f), 22);
            Box(81, 261, 1438, 300, InkBlue, 16);
            Box(85, 277, 1430, 266, Dark, 9);
            float belt = (TimeS * 88) % 56;
            for (int i = 0; i < 25; i++)
            {
                float x = 92 + belt + i * 56;
                Box(x, 283, 49, 250, Petrol, 8);
                Box(x + 5, 283, 3, 250, Fade(Mist, .07f));
            }
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? 264 : 542;
                Box(88, y, 1424, 17, Chrome, 7);
                Box(90, y, 1420, 4, Fade(Paper, .23f), 2);
                for (int k = 0; k < 13; k++) Rivet(105 + 116 * k, y + 8);
            }
        }

        void DrawManifest()
        {
            float entry = Mathf.Clamp01((float)(clock - parcelAt) * 7);
            if (clock < 0) entry = 1;
            float leaving = waiting ? Mathf.Clamp01((SinceHit - .21f) / .14f) : 0;
            float x = 471 - 64 * (1 - entry) * (1 - entry) + 60 * leaving * leaving;
            float y = 214 + 6 * leaving * leaving;
            Box(x + 6, y + 13, 658, 365, Fade(Dark, .60f), 19);
            Box(x, y, 658, 365, Tape, 15);
            Box(x, y, 658, 354, Kraft, 15);
            Box(x + 11, y + 175, 636, 2, Tape);
            Box(x + 297, y, 64, 358, Sand);
            Box(x + 50, y + 25, 562, 310, Fade(Tape, .7f), 6);
            Box(x + 48, y + 21, 562, 308, Paper, 6);

            for (int i = 0; i < 23; i++)
                Line(x + 58 + i * 24, y + 31, x + 69 + i * 24, y + 31, 5, i % 2 == 0 ? Seal : Petrol);

            Txt(x + 74, y + 46, 220, 41, "汐见市午夜邮局", 23, InkBlue, TextAnchor.MiddleLeft, true);
            Txt(x + 289, y + 46, 117, 41, "NO. " + parcel.ToString("000"), 20, Tape);
            Box(x + 74, y + 95, 330, 1.5f, Tape);
            Box(x + 74, y + 187, 330, 1.5f, Fade(Tape, .55f));
            Box(x + 74, y + 277, 330, 1.5f, Tape);
            for (int row = 0; row < 2; row++)
            {
                float top = y + 101 + row * 90;
                if (firstReturn && row == 1) Box(x + 66, top + 5, 343, 73, Fade(Coral, .20f), 8);
                Txt(x + 76, top, 105, 78, row == 0 ? "收件区" : "寄件区", 26, InkBlue);
                Txt(x + 190, top - 2, 214, 84, row == 0 ? receiverId : senderId, 49, InkBlue, TextAnchor.MiddleCenter, true);
            }
            Txt(x + 76, y + 281, 324, 38, "城内专递    /    夜间班次", 18, Tape, TextAnchor.MiddleLeft);

            Color stamp = returned ? Seal : Petrol;
            Box(x + 429, y + 63, 151, 84, stamp, 7);
            Box(x + 433, y + 67, 143, 76, Paper, 4);
            Box(x + 437, y + 71, 135, 68, stamp, 4);
            if (!returned) Box(x + 439, y + 73, 131, 64, Paper, 3);
            Txt(x + 438, y + 68, 133, 69, returned ? "退回" : "普通", 39, returned ? Paper : stamp, TextAnchor.MiddleCenter, true);
            int code = parcel * 913 + 53;
            for (int i = 0; i < 32; i++)
            {
                code = (code * 47 + 11) & 1023;
                Box(x + 432 + 4.5f * i, y + 248, 4.5f * (.25f + (code % 3) * .21f), 43, InkBlue);
            }
            if (firstReturn)
            {
                float tip = x + 423 + 5 * Mathf.Sin(TimeS * 8);
                Line(x + 501, y + 154, x + 501, y + 222, 5, Seal);
                Line(x + 502, y + 222, tip, y + 222, 5, Seal);
                Line(tip, y + 222, tip + 18, y + 207, 5, Seal);
                Line(tip, y + 222, tip + 18, y + 237, 5, Seal);
            }
        }

        static void DrawZoneIcon(int index, float x, float y, Color c)
        {
            if (index == 0)
            {
                Box(x + 9, y + 28, 52, 36, c, 3);
                Box(x + 46, y + 7, 11, 22, c);
                for (int i = 0; i < 6; i++)
                    Box(x + 32 - i * 5, y + 5 + i * 4, 6 + i * 10, 6, c);
                Line(x + 2, y + 32, x + 35, y + 4, 6, c);
                Line(x + 35, y + 4, x + 68, y + 32, 6, c);
                Box(x + 27, y + 40, 16, 25, Paper);
            }
            else if (index == 1)
            {
                Disk(x + 35, y + 19, 17, c);
                Disk(x + 35, y + 19, 11, Paper);
                Box(x + 6, y + 19, 58, 46, c, 7);
                Disk(x + 20, y + 30, 3, Paper);
                Disk(x + 50, y + 30, 3, Paper);
                Box(x + 20, y + 46, 30, 4, Paper, 2);
            }
            else
            {
                Line(x + 25, y + 49, x + 11, y + 66, 5, c);
                Line(x + 45, y + 49, x + 59, y + 66, 5, c);
                Line(x + 13, y + 61, x + 56, y + 61, 3, c);
                Box(x + 8, y + 2, 54, 51, c, 10);
                Box(x + 18, y + 12, 34, 17, Paper, 4);
                Disk(x + 21, y + 41, 4, Paper);
                Disk(x + 49, y + 41, 4, Paper);
            }
        }

        void DrawSorting(bool interactive)
        {
            Box(373, 138, 854, 59, Fade(Night, .96f), 13);
            Txt(388, 138, 389, 59, "普通件看收件区", 27, Paper, TextAnchor.MiddleCenter, true);
            Box(800, 151, 2, 32, Chrome);
            Txt(821, 138, 389, 59, "退回件看寄件区", 27, Coral, TextAnchor.MiddleCenter, true);
            DrawConveyor();
            DrawManifest();
            Box(122, 313, 278, 190, Night, 15);
            Txt(122, 326, 278, 40, "本件剩余时间", 21, Mist);
            float limitLeft = waiting ? 0 : Mathf.Min(Remaining, (float)(parcelAt + parcelLimit - TimeS));
            Color tint = limitLeft <= .8f ? Coral : Sand;
            Txt(122, 366, 278, 74, waiting ? "已锁定" : Mathf.Max(0, limitLeft).ToString("0.0") + " 秒", 40, waiting ? Jade : tint, TextAnchor.MiddleCenter, true);
            Box(156, 459, 210, 10, Petrol, 5);
            if (!waiting && limitLeft > 0) Box(156, 459, 210 * Mathf.Clamp01(limitLeft / (float)parcelLimit), 10, tint, 5);

            Box(1200, 313, 278, 190, Night, 15);
            DrawCounter(1237, 331, "正确", Correct, Jade);
            DrawCounter(1237, 382, "错件", Wrong, Coral);
            DrawCounter(1237, 433, "超时", Timeout, Sand);
            string feedback = "按 A / S / D 或点击下方窗口投递";
            Color feedbackColor = Paper;
            if (waiting)
            {
                string hint = (returned ? "退回件看寄件区 " : "普通件看收件区 ") + "ABC"[Target] + "，应投" + ZoneNames[Target];
                bool ok = lastWindow == Target;
                feedbackColor = ok ? Jade : lastWindow < 0 ? Sand : Coral;
                string reward = ok ? "正确  +" + lastChange : lastWindow < 0 ? "超时" : "错寄  " + lastChange;
                feedback = reward + (lastBonus > 0 ? "（含连对奖励）" : "") + "     " + hint;
            }
            Box(304, 595, 992, 58, Fade(Night, .97f), 12);
            Txt(304, 595, 992, 58, feedback, 25, feedbackColor, TextAnchor.MiddleCenter, true);

            for (int i = 0; i < 3; i++)
            {
                float x = WindowX + i * WindowStep;
                bool hover = interactive && !waiting && Hover(x, WindowY, WindowW, WindowH);
                bool lit = waiting && (i == Target || i == lastWindow);
                Color mark = lit ? i == Target ? Jade : Coral : ZoneColors[i];
                float y = WindowY - (hover ? 6 : 0) + (lit ? 4 : 0);
                Box(x, WindowY + 9, WindowW, WindowH, Dark, 15);
                Box(x, y, WindowW, WindowH, lit || hover ? mark : Chrome, 15);
                Box(x + 4, y + 4, WindowW - 8, WindowH - 8, Paper, 12);
                DrawZoneIcon(i, x + 38, y + 28, InkBlue);
                Txt(x + 139, y + 17, 161, 49, ZoneNames[i], 32, InkBlue, TextAnchor.MiddleLeft, true);
                Txt(x + 140, y + 64, 161, 36, "地址 " + "ABC"[i], 23, Petrol, TextAnchor.MiddleLeft);
                Box(x + 313, y + 22, 75, 77, Fade(InkBlue, .28f), 12);
                Box(x + 313, y + 18, 75, 76, lit || hover ? mark : Night, 12);
                Txt(x + 313, y + 12, 75, 78, "ASD"[i].ToString(), 41, lit || hover ? Dark : Paper, TextAnchor.MiddleCenter, true);
                Box(x + 28, y + 113, WindowW - 56, 23, Dark, 11);
                Box(x + 39, y + 127, WindowW - 78, 5, mark, 2);
            }
            Txt(385, 847, 830, 41, "普通件 +10    /    退回件 +15    /    每连对 5 件额外 +10", 20, Paper);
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
                Box(x - 114, 144, 228, 705, Fade(j == lane ? Jade : White, j == lane ? .073f : .016f));
                for (int k = -1; k <= 1; k += 2)
                    Box(x + k * 68 - 10, 150, 20, 703, Fade(Dark, .12f));
            }

            // Wet road edge lights and lane dividers share the same displacement as the cargo.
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
            Box(LaneX(lane) - 111, CheckLine - 4, 222, 8, Paper, 3);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = 800 + sign * 346;
                Line(x + sign * 22, CheckLine - 18, x, CheckLine, 6, Jade);
                Line(x + sign * 22, CheckLine + 18, x, CheckLine, 6, Jade);
            }
        }

        void DrawVan()
        {
            float at = LaneX(VisualLane);
            float bob = Mathf.Sin(TimeS * 12) * 1.8f;
            bool crash = SinceHit < .44f && lastCell == Cell.Block;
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
            bool active = interactive && clock - movedAt < .19 && (lane - laneFrom) * sign > 0;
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
            DrawCounter(1269, 281, "普通件", Normal, Jade);
            DrawCounter(1269, 334, "金件", Gold, Sand);
            DrawCounter(1269, 387, "碰撞", Wrong, Coral);
            DrawCounter(1269, 440, "最高连收", BestCombo, Paper);
            Box(1253, 509, 234, 1, Chrome);
            Txt(1233, 517, 274, 45, "已通过  " + nextRow + " / 19  排", 21, Mist);

            Box(86, 595, 288, 46, Fade(Dark, .88f), 9);
            Box(1226, 595, 288, 46, Fade(Dark, .88f), 9);
            Txt(86, 595, 288, 46, "按键或点击变道", 21, Paper);
            Txt(1226, 595, 288, 46, "空道也会中断连收", 21, Paper);
        }

        void DrawStreet(bool interactive)
        {
            DrawRoad();
            DrawRoadSigns();
            DrawArrowKey(-1, interactive);
            DrawArrowKey(1, interactive);
            int upcoming = nextRow;
            while (upcoming < Spawns.Length && Spawns[upcoming] <= clock)
            {
                float fraction = Mathf.Clamp01((float)((clock - Spawns[upcoming]) / Travel));
                float y = Mathf.Lerp(268, CheckLine, fraction);
                for (int laneIndex = 0; laneIndex < 3; laneIndex++)
                    DrawFreight(road[upcoming, laneIndex], LaneX(laneIndex), y, .83f + .17f * fraction);
                upcoming++;
            }
            Box(409, 131, 782, 86, Dark, 12);
            if (upcoming < Spawns.Length)
            {
                Txt(410, 134, 780, 26, "下一排预告", 18, Mist, TextAnchor.MiddleCenter);
                for (int i = 0; i < 3; i++)
                {
                    float x = LaneX(i);
                    Cell type = road[upcoming, i];
                    if (type == Cell.Empty) Box(x - 19, 185, 38, 3, Chrome, 2);
                    else DrawFreight(type, x, 186, .5f);
                }
            }
            else Txt(409, 131, 782, 86, nextRow == Spawns.Length ? "投递完成" : "最后一排", 26, Paper);
            DrawVan();
            if (SinceHit < .86f)
            {
                bool hit = lastCell == Cell.Boxed || lastCell == Cell.Gold;
                string feedback = hit ? (lastCell == Cell.Gold ? "金件" : "收件") + "  +" + lastChange
                                      : lastCell == Cell.Block ? "碰撞  " + lastChange : "空车道";
                if (lastBonus > 0) feedback += "   连收奖励";
                float y = 591 - 57 * SinceHit;
                Box(657, y, 286, 49, Fade(Dark, .95f), 11);
                Txt(657, y, 286, 49, feedback, 23, hit ? (lastBonus > 0 || lastCell == Cell.Gold ? Sand : Jade) : Coral, TextAnchor.MiddleCenter, true);
            }
        }
    }
}
