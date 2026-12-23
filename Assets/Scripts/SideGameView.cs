using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public abstract class SideGameView
    {
        protected readonly SideGame game;
        readonly string title, comboLabel, instruction;
        readonly int comboGoal;
        protected SideGameView(SideGame model,string title,string comboLabel,int comboGoal,string instruction)
        {
            game=model;
            this.title=title;
            this.comboLabel=comboLabel;
            this.comboGoal=comboGoal;
            this.instruction=instruction;
        }
        // All animation uses the unpaused gameplay game.clock. Draw on a 1600 x 900 canvas.
        protected static readonly Color Night = Hex("#102637"), Petrol = Hex("#143745");
        protected static readonly Color InkBlue = Hex("#193547"), Jade = Hex("#62d6c6");
        protected static readonly Color Paper = Hex("#f8efda"), Sand = Hex("#f2bc6b");
        protected static readonly Color Coral = Hex("#eb6b51"), Mist = Hex("#a7c9c9");
        protected static readonly Color Tape = Hex("#b37642"), Kraft = Hex("#d59957");
        protected static readonly Color Chrome = Hex("#547883"), Dark = Hex("#081a27");
        protected static readonly Color Seal = Hex("#af392f"), White = Color.white;
        protected static readonly Color[] ZoneColors = { Jade, Sand, Coral };
        protected static readonly string[] ZoneNames = { "住宅区", "商业区", "车站" };
        protected static readonly float[] Separators = { 468, 782, 1019, 1280 };
        protected const float WindowX = 132, WindowY = 668, WindowW = 426, WindowH = 158, WindowStep = 455;

        protected float TimeS => Mathf.Max(0, (float)game.clock);
        protected float SinceHit => (float)(game.clock - game.flashAt);
        protected Color RankColor => game.Grade == "S" ? Sand : game.Grade == "C" ? Mist : Jade;

        protected static Color Fade(Color c, float alpha)
        {
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        protected static void Disk(float x, float y, float r, Color c)
        {
            Box(x - r, y - r, r * 2, r * 2, c, r);
        }

        protected static void Rivet(float x, float y)
        {
            Disk(x, y + 1, 5, Dark);
            Disk(x, y, 4, Chrome);
            Line(x - 2, y + 2, x + 2, y - 2, 1.3f, InkBlue);
        }

        protected static void Envelope(float x, float y, float w, Color paper, Color edge)
        {
            float h = w * .65f;
            Box(x, y, w, h, paper, w * .07f);
            Line(x, y + h * .93f, x + w * .36f, y + h * .44f, w * .037f, edge);
            Line(x + w, y + h * .93f, x + w * .64f, y + h * .44f, w * .037f, edge);
            Line(x, y + h * .04f, x + w * .5f, y + h * .59f, w * .05f, edge);
            Line(x + w, y + h * .04f, x + w * .5f, y + h * .59f, w * .05f, edge);
        }

        protected abstract void DrawBoard(bool interactive);
        protected abstract void ClickBoard();

        public void Draw(bool interactive)
        {
            bool active = interactive && game.clock >= 0 && !game.Finished;
            if (active) ClickBoard();
            DrawBoard(active);
            DrawHeader();
            if (game.clock < 0) DrawCountdown();
        }

        void DrawHeader()
        {
            Box(73, 33, 1376, 87, Fade(Dark, .96f), 16);
            Box(93, 51, 51, 48, Petrol, 9);
            Envelope(101, 63, 35, Sand, InkBlue);
            Txt(162, 42, 306, 62, title, 35, Paper, TextAnchor.MiddleLeft, true);
            foreach (float x in Separators) Box(x, 55, 1.5f, 40, Fade(Mist, .3f));
            Color urgency = game.Remaining <= 5 ? Coral : game.Remaining <= 10 ? Sand : Jade;
            Txt(501, 51, 80, 44, "剩余", 21, Mist);
            Txt(576, 40, 150, 63, game.Remaining.ToString("00.0"), 41, urgency, TextAnchor.MiddleCenter, true);
            Txt(714, 52, 47, 42, "秒", 21, Mist);
            Txt(803, 50, 80, 46, "得分", 21, Mist);
            Txt(871, 40, 137, 63, game.Score.ToString(), 41, Sand, TextAnchor.MiddleCenter, true);
            Txt(1039, 50, 82, 46, comboLabel, 21, Mist);
            Txt(1121, 39, 68, 62, game.Combo.ToString(), 35, Paper, TextAnchor.MiddleCenter, true);
            int goal = comboGoal;
            for (int i = 0; i < goal; i++)
            {
                bool complete = game.Combo > 0 && game.Combo % goal == 0 && SinceHit < .62f;
                Disk(1227 + (i - (goal - 1) / 2f) * 14, 75, 5, complete || i < game.Combo % goal ? Sand : Chrome);
            }
            Txt(1294, 51, 71, 44, "评级", 21, Mist);
            Txt(1357, 39, 76, 64, game.Grade, 40, RankColor, TextAnchor.MiddleCenter, true);
            Box(95, 111, 1332, 4, Petrol, 2);
            if (game.Remaining > 0) Box(95, 111, 1332 * game.Remaining / 30, 4, urgency, 2);
        }

        void DrawCountdown()
        {
            Box(0, 123, 1600, 777, Fade(Dark, .51f));
            int n = Mathf.Clamp(Mathf.CeilToInt(game.Countdown), 1, 3);
            float pulse = game.Countdown - Mathf.Floor(game.Countdown);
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
            Txt(500, 568, 600, 65, instruction, 27, Paper);
        }

        protected static void DrawCounter(float x, float y, string title, int value, Color tint)
        {
            Disk(x + 6, y + 23, 5, tint);
            Txt(x + 26, y, 98, 45, title, 22, Paper, TextAnchor.MiddleLeft);
            Txt(x + 106, y - 1, 96, 45, value.ToString(), 28, tint, TextAnchor.MiddleRight, true);
        }

    }
}
