using UnityEngine;
using static RainPost.Ink;
namespace RainPost
{
    public sealed class SortingPanel : SideGameView
    {
        readonly SortingGame sort;
        public SortingPanel(SortingGame model) : base(model,"午夜分拣中心","连对",5,"看清面单后，按 A / S / D 投递") => sort=model;

        protected override void ClickBoard()
        {
            if (sort.waiting) return;
            for (int i=0; i<3; i++)
                if (Click(WindowX+i*WindowStep, WindowY, WindowW, WindowH)){
                    game.Advance(0,0,i);
                    break;
                }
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
            float entry = Mathf.Clamp01((float)(game.clock - sort.parcelAt) * 7);
            if (game.clock < 0) entry = 1;
            float leaving = sort.waiting ? Mathf.Clamp01((SinceHit - .21f) / .14f) : 0;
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
            Txt(x + 289, y + 46, 117, 41, "NO. " + sort.parcel.ToString("000"), 20, Tape);
            Box(x + 74, y + 95, 330, 1.5f, Tape);
            Box(x + 74, y + 187, 330, 1.5f, Fade(Tape, .55f));
            Box(x + 74, y + 277, 330, 1.5f, Tape);
            for (int row = 0; row < 2; row++)
            {
                float top = y + 101 + row * 90;
                if (sort.firstReturn && row == 1) Box(x + 66, top + 5, 343, 73, Fade(Coral, .20f), 8);
                Txt(x + 76, top, 105, 78, row == 0 ? "收件区" : "寄件区", 26, InkBlue);
                Txt(x + 190, top - 2, 214, 84, row == 0 ? sort.receiverId : sort.senderId, 49, InkBlue, TextAnchor.MiddleCenter, true);
            }
            Txt(x + 76, y + 281, 324, 38, "城内专递    /    夜间班次", 18, Tape, TextAnchor.MiddleLeft);

            Color stamp = sort.returned ? Seal : Petrol;
            Box(x + 429, y + 63, 151, 84, stamp, 7);
            Box(x + 433, y + 67, 143, 76, Paper, 4);
            Box(x + 437, y + 71, 135, 68, stamp, 4);
            if (!sort.returned) Box(x + 439, y + 73, 131, 64, Paper, 3);
            Txt(x + 438, y + 68, 133, 69, sort.returned ? "退回" : "普通", 39, sort.returned ? Paper : stamp, TextAnchor.MiddleCenter, true);
            int code = sort.parcel * 913 + 53;
            for (int i = 0; i < 32; i++)
            {
                code = (code * 47 + 11) & 1023;
                Box(x + 432 + 4.5f * i, y + 248, 4.5f * (.25f + (code % 3) * .21f), 43, InkBlue);
            }
            if (sort.firstReturn)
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

        protected override void DrawBoard(bool interactive)
        {
            Box(373, 138, 854, 59, Fade(Night, .96f), 13);
            Txt(388, 138, 389, 59, "普通件看收件区", 27, Paper, TextAnchor.MiddleCenter, true);
            Box(800, 151, 2, 32, Chrome);
            Txt(821, 138, 389, 59, "退回件看寄件区", 27, Coral, TextAnchor.MiddleCenter, true);
            DrawConveyor();
            DrawManifest();
            Box(122, 313, 278, 190, Night, 15);
            Txt(122, 326, 278, 40, "本件剩余时间", 21, Mist);
            float limitLeft = sort.waiting ? 0 : Mathf.Min(game.Remaining, (float)(sort.parcelAt + sort.parcelLimit - TimeS));
            Color tint = limitLeft <= .8f ? Coral : Sand;
            Txt(122, 366, 278, 74, sort.waiting ? "已锁定" : Mathf.Max(0, limitLeft).ToString("0.0") + " 秒", 40, sort.waiting ? Jade : tint, TextAnchor.MiddleCenter, true);
            Box(156, 459, 210, 10, Petrol, 5);
            if (!sort.waiting && limitLeft > 0) Box(156, 459, 210 * Mathf.Clamp01(limitLeft / (float)sort.parcelLimit), 10, tint, 5);

            Box(1200, 313, 278, 190, Night, 15);
            DrawCounter(1237, 331, "正确", game.Correct, Jade);
            DrawCounter(1237, 382, "错件", game.Wrong, Coral);
            DrawCounter(1237, 433, "超时", game.Timeout, Sand);
            string feedback = "按 A / S / D 或点击下方窗口投递";
            Color feedbackColor = Paper;
            if (sort.waiting)
            {
                string hint = (sort.returned ? "退回件看寄件区 " : "普通件看收件区 ") + "ABC"[sort.Target] + "，应投" + ZoneNames[sort.Target];
                bool ok = sort.lastWindow == sort.Target;
                feedbackColor = ok ? Jade : sort.lastWindow < 0 ? Sand : Coral;
                string reward = ok ? "正确  +" + game.lastChange : sort.lastWindow < 0 ? "超时" : "错寄  " + game.lastChange;
                feedback = reward + (game.lastBonus > 0 ? "（含连对奖励）" : "") + "     " + hint;
            }
            Box(304, 595, 992, 58, Fade(Night, .97f), 12);
            Txt(304, 595, 992, 58, feedback, 25, feedbackColor, TextAnchor.MiddleCenter, true);

            for (int i = 0; i < 3; i++)
            {
                float x = WindowX + i * WindowStep;
                bool hover = interactive && !sort.waiting && Hover(x, WindowY, WindowW, WindowH);
                bool lit = sort.waiting && (i == sort.Target || i == sort.lastWindow);
                Color mark = lit ? i == sort.Target ? Jade : Coral : ZoneColors[i];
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

    }
}
