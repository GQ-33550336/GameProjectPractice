using UnityEngine;
using static RainPost.Ink;
using static RainPost.PostalVanGame;
using Cell = RainPost.PostalVanGame.Cell;
namespace RainPost
{
    public sealed class PostalVanPanel : SideGameView
    {
        readonly PostalVanGame van;
        public PostalVanPanel(PostalVanGame model) : base(model,"失控的邮车","连收",3,"按 A / D 或方向键变道，车速会逐渐加快") => van=model;

        protected override void ClickBoard()
        {
            if (Click(60,659,288,135)) game.Advance(0,-1,-1);
            else if (Click(1252,659,288,135)) game.Advance(0,1,-1);
        }

        static float LaneX(double i) => 800 + 232 * ((float)i - 1);
        const float CheckLine = 766;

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
            Box(406, 0, 788, 900, Fade(Dark, .90f));
            Box(448, 0, 704, 900, InkBlue);
            for (int j = 0; j < 3; j++)
            {
                float x = LaneX(j);
                Box(x - 114, 0, 228, 900, Fade(j == van.lane ? Jade : White, j == van.lane ? .073f : .016f));
                for (int k = -1; k <= 1; k += 2)
                    Box(x + k * 68 - 10, 0, 20, 900, Fade(Dark, .12f));
            }

            float distance = (float)Distance(TimeS) * CheckLine;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = 800 + sign * 359;
                Box(x - 4, 0, 8, 900, Sand);
                Box(x + sign * 12 - 5, 0, 10, 900, Chrome);
                for (float top = distance % 130 - 130; top < 900; top += 130)
                {
                    Box(x + sign * 12 - 5, top, 10, 33, Coral);
                    Box(x + sign * 12 - 5, top + 65, 10, 33, Paper);
                }
                for (float top = distance % 105 - 105; top < 900; top += 105)
                    Box(796 + sign * 116, top, 8, 55, Fade(Paper, .72f), 3);
            }
            for (int i = 0; i < 28; i++)
            {
                float x = 457 + (157 * i + 31) % 679;
                float y = (distance + i * 71) % 940 - 40;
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
            float x = sign == -1 ? 60 : 1252;
            bool hover = interactive && Hover(x, 659, 288, 135);
            bool active = interactive && game.clock - van.movedAt < .19 && (van.lane - van.laneFrom) * sign > 0;
            Color stroke = active ? Sand : hover ? Jade : Chrome;
            float y = 659 + (active ? 4 : 0);
            Box(x, y-66, 288, 201, Fade(Night,.87f), 3);
            Box(x, y, 288, 3, stroke);
            Box(x+32, y+36, 60, 60, active ? Sand : Paper, 4);
            Txt(x+32,y+36,60,60,sign < 0 ? "A" : "D",32,InkBlue,TextAnchor.MiddleCenter,true);
            float center = x + 184;
            Line(center - 32, y + 44, center + 32, y + 44, 5, Jade);
            Line(center + sign * 31, y + 44, center + sign * 11, y + 25, 5, Jade);
            Line(center + sign * 31, y + 44, center + sign * 11, y + 63, 5, Jade);
            Txt(center - 77, y + 72, 154, 47, sign < 0 ? "左移一格" : "右移一格", 23, Paper, TextAnchor.MiddleCenter, true);
        }

        protected override void DrawHeader()
        {
            Brush(51, 12, 304, 76, "失控的邮车", 41, Paper);
            Box(46, 87, 318, 2, Sand);
            Txt(46, 102, 88, 58, "剩余", 21, Mist);
            Txt(136, 95, 218, 67, game.Remaining.ToString("00.0") + " 秒", 39, game.Remaining <= 5 ? Coral : Paper, TextAnchor.MiddleRight, true);
            Txt(46, 166, 88, 45, "车速", 21, Mist);
            Txt(145, 166, 204, 45, van.SpeedRatio.ToString("0.00") + " ×", 26, Sand, TextAnchor.MiddleRight, true);
            Box(52, 224, 302, 4, Chrome);
            Box(52, 224, 302 * game.Remaining / 30, 4, Sand);

            Txt(1235, 81, 115, 58, "得分", 24, Mist);
            Txt(1342, 73, 158, 70, game.Score.ToString("000"), 43, Paper, TextAnchor.MiddleRight, true);
            Txt(1296,150,98,45,"评级",22,Paper,TextAnchor.MiddleLeft);
            Txt(1376,150,96,45,game.Grade,30,RankColor,TextAnchor.MiddleRight,true);
            DrawCounter(1270, 205, "连收", game.Combo, Sand);
            for (int i=0;i<3;i++)
                Box(1270+i*70,263,63,5, i<game.Combo%3 || game.Combo>0 && game.Combo%3==0 && SinceHit<.62f ? Sand : Chrome);
        }

        void DrawRoadSigns(int upcoming)
        {
            Box(45, 267, 318, 148, Fade(Night,.84f), 3);
            if(upcoming < RowCount)
            {
                Txt(45, 274, 318, 42, "下一排预告", 21, Mist);
                for(int i=0;i<3;i++)
                {
                    float x=105+i*99;
                    Cell type=van.Freight(upcoming,i);
                    if(type==Cell.Empty) Box(x-14,359,28,3,Chrome);
                    else DrawFreight(type,x,360,.56f);
                }
            }
            else Txt(45,267,318,148,van.nextRow==RowCount ? "投递完成" : "最后一排",25,Paper);
            for(int i=0;i<3;i++)
            {
                float y=457+i*51;
                DrawFreight(i==0 ? Cell.Boxed : i==1 ? Cell.Gold : Cell.Block,99,y,.48f);
                Txt(154,y-22,102,44,i==0 ? "普通件" : i==1 ? "金件" : "路障",21,Paper,TextAnchor.MiddleLeft);
                Txt(259,y-22,77,44,i==0 ? "+10" : i==1 ? "+20" : "-10",25,i==0 ? Jade : i==1 ? Sand : Coral,TextAnchor.MiddleRight,true);
            }
            Box(1237,302,318,279,Fade(Night,.74f),3);
            DrawCounter(1287,318,"普通件",game.Normal,Jade);
            DrawCounter(1287,370,"金件",game.Gold,Sand);
            DrawCounter(1287,422,"碰撞",game.Wrong,Coral);
            DrawCounter(1287,474,"最高连收",game.BestCombo,Paper);
            Txt(1237,525,318,45,"已通过  " + van.nextRow + " / " + RowCount + "  排",21,Mist);
        }

        protected override void DrawBoard(bool interactive)
        {
            DrawRoad();
            int upcoming = van.nextRow;
            while (upcoming < RowCount && van.Progress(upcoming) >= 0)
            {
                float fraction = Mathf.Clamp01((float)van.Progress(upcoming));
                for (int laneIndex = 0; laneIndex < 3; laneIndex++)
                    DrawFreight(van.Freight(upcoming,laneIndex),LaneX(laneIndex),CheckLine*fraction,.83f+.17f*fraction);
                upcoming++;
            }
            DrawRoadSigns(upcoming);
            DrawArrowKey(-1, interactive);
            DrawArrowKey(1, interactive);
            Txt(60, 597, 288, 46, "按键或点击变道", 21, Paper);
            Txt(1252, 597, 288, 46, "每连收 3 件额外 +5", 21, Paper);
            DrawVan();
            if (SinceHit < .86f)
            {
                bool hit = van.lastCell == Cell.Boxed || van.lastCell == Cell.Gold;
                string feedback = hit ? (van.lastCell == Cell.Gold ? "金件" : "收件") + "  +" + game.lastChange
                                      : van.lastCell == Cell.Block ? "碰撞  " + game.lastChange : "空车道";
                if (game.lastBonus > 0) feedback += "   连收奖励";
                float y = 645 - 57 * SinceHit;
                Box(657, y, 286, 49, Fade(Dark, .95f), 11);
                Txt(657, y, 286, 49, feedback, 23, hit ? (game.lastBonus > 0 || van.lastCell == Cell.Gold ? Sand : Jade) : Coral, TextAnchor.MiddleCenter, true);
            }
        }
    }
}
