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

        protected virtual void DrawHeader()
        {
            Color urgency = game.Remaining <= 5 ? Coral : Sand;
            Shade(0, 0, 1600, 156, Fade(Dark, .8f), false, true);
            Envelope(79, 56, 41, Sand, InkBlue);
            Brush(139, 27, 382, 75, title, 43, Paper, TextAnchor.MiddleLeft);
            Txt(504, 35, 76, 58, "剩余", 20, Mist);
            Txt(584, 27, 132, 72, game.Remaining.ToString("00.0"), 44, urgency, TextAnchor.MiddleLeft, true);
            Txt(715, 35, 38, 58, "秒", 19, Mist);
            Txt(803, 35, 72, 58, "得分", 20, Mist);
            Txt(885, 29, 137, 67, game.Score.ToString("000"), 38, Paper, TextAnchor.MiddleLeft, true);
            Txt(1018, 35, 75, 58, comboLabel, 20, Mist);
            Txt(1098, 29, 69, 67, game.Combo.ToString(), 36, Paper, TextAnchor.MiddleCenter, true);
            bool complete = game.Combo > 0 && game.Combo % comboGoal == 0 && SinceHit < .62f;
            for (int i=0; i<comboGoal; i++)
                Box(1176 + i*17, 62, 13, 6, complete || i < game.Combo % comboGoal ? Sand : Chrome);
            Txt(1271, 35, 64, 58, "评级", 19, Mist);
            Txt(1337, 28, 62, 68, game.Grade, 42, RankColor, TextAnchor.MiddleCenter, true);
            Box(78, 108, 1444, 2, Fade(Paper,.25f));
            Box(78, 107, 1444 * game.Remaining / 30, 3, urgency);
        }

        void DrawCountdown()
        {
            Box(0, 0, 1600, 900, Fade(Dark, .84f));
            int n = Mathf.Clamp(Mathf.CeilToInt(game.Countdown), 1, 3);
            float pulse = game.Countdown - Mathf.Floor(game.Countdown);
            Txt(600, 280, 400, 225, n.ToString(), 142 + Mathf.RoundToInt(12 * pulse), Paper, TextAnchor.MiddleCenter, true);
            Box(685, 508, 230, 3, Chrome);
            Box(685, 508, 230 * pulse, 3, Sand);
            Txt(300, 540, 1000, 65, instruction, 28, Paper);
        }

        protected static void DrawCounter(float x, float y, string title, int value, Color tint)
        {
            Disk(x + 6, y + 23, 5, tint);
            Txt(x + 26, y, 98, 45, title, 22, Paper, TextAnchor.MiddleLeft);
            Txt(x + 106, y - 1, 96, 45, value.ToString(), 28, tint, TextAnchor.MiddleRight, true);
        }

    }
}
