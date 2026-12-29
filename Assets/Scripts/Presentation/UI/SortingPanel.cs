using UnityEngine;
using static RainPost.Ink;
namespace RainPost
{
    public sealed class SortingPanel : SideGameView
    {
        readonly SortingGame sort;
        public SortingPanel(SortingGame model) : base(model,"午夜分拣中心","连对",5,"对照面单首字母，选择对应地点") => sort=model;

        protected override void ClickBoard()
        {
            if (sort.waiting) return;
            for (int i=0; i<3; i++)
                if (Click(WindowX+i*WindowStep, WindowY, WindowW, WindowH)){
                    game.Advance(0,0,i);
                    break;
                }
        }

        void DrawManifest()
        {
            float entry = Mathf.Clamp01((float)(game.clock - sort.parcelAt) * 7);
            if (game.clock < 0) entry = 1;
            float leaving = sort.waiting ? Mathf.Clamp01((SinceHit - .21f) / .14f) : 0;
            float x = 471 - 64 * (1 - entry) * (1 - entry) + 60 * leaving * leaving;
            float y = 214 + 6 * leaving * leaving;
            Box(x + 6, y + 13, 658, 365, Fade(Dark, .60f), 6);
            Box(x, y, 658, 365, Tape, 5);
            Box(x, y, 658, 354, Kraft, 5);
            Box(x + 11, y + 175, 636, 2, Tape);
            Box(x + 297, y, 64, 358, Sand);
            Box(x + 50, y + 25, 562, 310, Fade(Tape, .7f), 6);
            Box(x + 48, y + 21, 562, 308, Paper, 2);
            for(int i=0;i<24;i++) Box(x+417,y+43+i*11,1,6,Fade(Tape,.52f));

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
                int zone = row == 0 ? sort.receiver : sort.sender;
                string id = row == 0 ? sort.receiverId : sort.senderId;
                DrawAddress(zone, x + 202, top + 8, 62);
                Txt(x + 268, top, 136, 78, id.Substring(1), 43, InkBlue, TextAnchor.MiddleLeft, true);
            }
            Txt(x + 76, y + 281, 324, 38, "城内专递    /    夜间班次", 18, Tape, TextAnchor.MiddleLeft);

            Color stamp = sort.returned ? Seal : Petrol;
            // Round postmark, with room below for the first return reminder.
            float cx = x + 505, cy = y + 114;
            Disk(cx, cy, 65, stamp);
            Disk(cx, cy, 62, Paper);
            Disk(cx, cy, 57, stamp);
            Disk(cx, cy, 55, Paper);
            Box(cx-58, cy-24, 116, 48, sort.returned ? stamp : Paper);
            Box(cx-54, cy-25, 108, 2, stamp);
            Box(cx-54, cy+23, 108, 2, stamp);
            Brush(cx-61, cy-26, 122, 52, sort.returned ? "退回" : "普通", 37, sort.returned ? Paper : stamp);
            Txt(cx-42, cy-52, 84, 25, "汐 见", 16, stamp);
            Txt(cx-42, cy+26, 84, 25, "00:00", 16, stamp);
            int code = sort.parcel * 913 + 53;
            for (int i = 0; i < 32; i++)
            {
                code = (code * 47 + 11) & 1023;
                Box(x + 432 + 4.5f * i, y + 248, 4.5f * (.25f + (code % 3) * .21f), 43, InkBlue);
            }
            if (sort.firstReturn)
            {
                float tip = x + 423 + 5 * Mathf.Sin(TimeS * 8);
                Line(x + 501, y + 183, x + 501, y + 222, 5, Seal);
                Line(x + 502, y + 222, tip, y + 222, 5, Seal);
                Line(tip, y + 222, tip + 18, y + 207, 5, Seal);
                Line(tip, y + 222, tip + 18, y + 237, 5, Seal);
            }
        }

        static void DrawAddress(int zone, float x, float y, float size)
        {
            Box(x, y, size, size, ZoneColors[zone], 3);
            Txt(x, y, size, size, "ABC"[zone].ToString(), (int)(size * .72f), Dark, TextAnchor.MiddleCenter, true);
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
            DrawManifest();
            Txt(470,126,660,65,sort.returned ? "退回件  ·  看寄件区" : "普通件  ·  看收件区",30,sort.returned ? Coral : Paper,TextAnchor.MiddleCenter,true);
            float left = Mathf.Clamp(Mathf.Min(game.Remaining,(float)(sort.parcelAt + SortingGame.ParcelLimit - TimeS)),0,(float)SortingGame.ParcelLimit);
            Color tint = left <= 1 ? Coral : Sand;
            Shade(0,267,449,255,Fade(Dark,.84f));
            Shade(1151,267,449,255,Fade(Dark,.84f),true);
            Txt(128,285,270,46,"本件剩余时间",23,Paper,TextAnchor.MiddleLeft);
            string clock = sort.waiting ? (sort.lastWindow < 0 ? "已超时" : "已投递") : left.ToString("0.0") + " 秒";
            Txt(125,329,261,108,clock,sort.waiting ? 42 : 62,sort.waiting ? Paper : tint,TextAnchor.MiddleLeft,true);
            for(int i=0;i<SortingGame.ParcelLimit;i++)
            {
                float x=129+i*63;
                Box(x,455,56,7,Chrome);
                if(!sort.waiting && left>i) Box(x,455,56*Mathf.Clamp01(left-i),7,tint);
            }
            DrawCounter(1240,293,"正确",game.Correct,Jade);
            DrawCounter(1240,361,"错件",game.Wrong,Coral);
            DrawCounter(1240,429,"超时",game.Timeout,Sand);
            Shade(0,530,1600,370,Fade(Dark,.96f),true,true);
            string feedback = "";
            Color feedbackColor = Mist;
            if (sort.waiting)
            {
                string hint = (sort.returned ? "退回件看寄件区 " : "普通件看收件区 ") + "ABC"[sort.Target] + "，应投" + ZoneNames[sort.Target];
                bool ok = sort.lastWindow == sort.Target;
                feedbackColor = ok ? Jade : sort.lastWindow < 0 ? Sand : Coral;
                string reward = ok ? "正确  +" + game.lastChange : sort.lastWindow < 0 ? "超时" : "错寄  " + game.lastChange;
                feedback = reward + (game.lastBonus > 0 ? "（含连对奖励）" : "") + "     " + hint;
            }
            if (sort.waiting) Txt(304, 595, 992, 58, feedback, 25, feedbackColor, TextAnchor.MiddleCenter, true);

            for (int i = 0; i < 3; i++)
            {
                float x = WindowX + i * WindowStep;
                bool hover = interactive && !sort.waiting && Hover(x, WindowY, WindowW, WindowH);
                bool lit = sort.waiting && (i == sort.Target || i == sort.lastWindow);
                Color mark = lit ? i == sort.Target ? Jade : Coral : ZoneColors[i];
                float y = WindowY - (hover ? 6 : 0) + (lit ? 4 : 0);
                Box(x, y + 5, WindowW, WindowH, Dark, 4);
                Box(x, y, WindowW, WindowH, lit || hover ? mark : Petrol, 4);
                Box(x + 3, y + 3, WindowW - 6, 107, Paper, 2);
                DrawAddress(i, x + 21, y + 15, 86);
                DrawZoneIcon(i, x + 126, y + 24, InkBlue);
                Txt(x + 207, y + 13, 126, 89, ZoneNames[i], 33, InkBlue, TextAnchor.MiddleLeft, true);
                Box(x + 328, y + 24, 2, 67, Fade(InkBlue, .20f));
                Txt(x + 334, y + 19, 81, 30, "按键", 18, Petrol);
                Box(x + 353, y + 51, 42, 37, Fade(InkBlue, .15f), 6);
                Txt(x + 353, y + 51, 42, 37, "ASD"[i].ToString(), 23, Petrol, TextAnchor.MiddleCenter, true);
                Rivet(x+21,y+134);
                Rivet(x+WindowW-21,y+134);
                Box(x+44,y+122,WindowW-88,20,Dark,3);
                Box(x+44,y+142,WindowW-88,2,Fade(Paper,.32f));
            }
            Txt(385, 847, 830, 41, "普通件 +10    /    退回件 +15    /    每连对 5 件额外 +10", 20, Paper);
        }

    }
}
