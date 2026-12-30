using System;
using System.Collections.Generic;

namespace RainPost
{
    public interface IMiniGame
    {
        int Score { get; }
        bool Finished { get; }
        string Grade { get; }
        string Stats { get; }
        Action<int> OnCue { get; set; }
        void Advance(double dt, int move, int button);
    }

    public static class MiniGameManager
    {
        static readonly Dictionary<string, Func<int, IMiniGame>> factories =
            new Dictionary<string, Func<int, IMiniGame>>();
        static MiniGameManager()
        {
            Register("Van", seed => new PostalVanGame(seed));
            Register("Sort", seed => new SortingGame(seed));
            Register("Hoist", seed => new HoistGame(seed));
            Register("Depot", seed => new DepotGame(seed));
        }
        public static void Initialize() { } // Run the static registration before validating old saves.
        public static void Register(string route, Func<int, IMiniGame> create)
        {
            factories.Add(route, create);
            Catalog.AddRoute(route);
        }
        public static IEnumerable<string> Routes=>factories.Keys;
        public static bool Supports(string route) => route != null && factories.ContainsKey(route);
        public static IMiniGame Start(string route, int seed) => factories[route](seed ^ 15453);
    }

    public abstract class SideGame : IMiniGame
    {
        public bool Finished { get; protected set; }
        public int Score { get; protected set; }
        public int Correct { get; protected set; }
        public int Normal { get; protected set; }
        public int Gold { get; protected set; }
        public int Wrong { get; protected set; }
        public int Timeout { get; protected set; }
        public int BestCombo { get; protected set; }
        public int Combo { get; protected set; }
        public float Remaining => (float)Math.Max(0, Duration - Math.Max(0, clock));
        public float Countdown => (float)Math.Max(0, -clock);
        public string Grade => Score >= S ? "S" : Score >= A ? "A" : Score >= B ? "B" : "C";
        public abstract string Stats { get; }
        public Action<int> OnCue { get; set; }
        readonly int S, A, B, comboLength, bonus;
        protected readonly Random rng;
        protected const double Duration = 30.0, Epsilon = .000004;
        public double clock { get; private set; } = -3;
        public double flashAt { get; private set; } = -20;
        public int lastChange { get; private set; }
        public int lastBonus { get; private set; }
        int lastCue = 4;

        protected SideGame(int seed, int s, int a, int b, int comboLength, int bonus)
        {
            rng = new Random(seed);
            S = s; A = a; B = b;
            this.comboLength = comboLength;
            this.bonus = bonus;
        }

        protected void ScoreAt(int delta, bool success, double at)
        {
            lastBonus = 0;
            if (success)
            {
                Correct++;
                Combo++;
                BestCombo = Math.Max(Combo, BestCombo);
                if (Combo % comboLength == 0)
                    lastBonus = bonus;
            }
            else Combo = 0;

            int previous = Score;
            Score = Math.Max(0, Score + delta + lastBonus);
            lastChange = Score - previous;
            flashAt = at;
            OnCue?.Invoke(success ? (delta > 10 || lastBonus > 0 ? 2 : 1) : -1);
        }

        // dt is active, unpaused game time. Input is sampled at the end of the frame.
        public void Advance(double dt, int move, int button)
        {
            if (Finished || dt < 0 || double.IsNaN(dt)) return;
            double before = clock;
            clock = Math.Min(Duration, clock + dt);
            if (Math.Abs(clock) < Epsilon) clock = 0;
            if (clock + Epsilon >= Duration) clock = Duration;
            int countdown = (int)Math.Ceiling(Math.Max(0, -clock - Epsilon));
            if (countdown != lastCue)
            {
                lastCue = countdown;
                OnCue?.Invoke(0);
            }
            if (clock < 0) return;
            bool accepting = clock < Duration && before >= 0;

            Process(accepting, move, button);
            Finished = clock >= Duration;
        }
        protected abstract void Process(bool accepting, int move, int button);
    }
}
