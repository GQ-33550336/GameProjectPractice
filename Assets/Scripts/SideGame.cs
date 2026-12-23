using System;

namespace RainPost
{
    // Time and scoring live outside IMGUI. Draw() can run more than once a frame.
    public sealed partial class SideGame
    {
        public bool Van { get; }
        public bool Finished { get; private set; }
        public int Score { get; private set; }
        public int Correct { get; private set; }
        public int Normal { get; private set; }
        public int Gold { get; private set; }
        public int Wrong { get; private set; }
        public int Timeout { get; private set; }
        public int BestCombo { get; private set; }
        public int Combo { get; private set; }
        public float Remaining => (float)Math.Max(0, Duration - Math.Max(0, clock));
        public float Countdown => (float)Math.Max(0, -clock);
        public string Grade => Score >= (Van ? 180 : 220) ? "S" :
                               Score >= (Van ? 100 : 155) ? "A" :
                               Score >= (Van ? 50 : 80) ? "B" : "C";
        public string Stats => Van
            ? $"普通件 {Normal}　金件 {Gold}　碰撞 {Wrong}　最高连收 {BestCombo}"
            : $"正确 {Correct}　错件 {Wrong}　超时 {Timeout}　最高连对 {BestCombo}";
        public Action<int> OnCue;

        const double Duration = 30.0, FeedbackLength = .35, Travel = 1.8, Epsilon = .000004;
        const double LaneTime = .12;
        static readonly double[] Spawns =
        {
            0, 2, 4, 6, 8,
            10, 11.5, 13, 14.5, 16, 17.5, 19,
            20, 21.2, 22.4, 23.6, 24.8, 26, 27.2
        };
        enum Cell { Empty, Boxed, Gold, Block }
        readonly Cell[,] road = new Cell[Spawns.Length, 3];
        readonly Random rng;

        double clock = -3, flashAt = -20;
        int lastCue = 4, lastChange, lastBonus;

        int lane = 1, nextRow;
        double movedAt = -5, laneFrom = 1;
        Cell lastCell;

        bool waiting, returned, firstReturn, returnSeen;
        int stageTwo, stageThree, parcel, receiver, sender, lastWindow;
        string receiverId, senderId;
        double parcelAt, parcelLimit, feedbackUntil;
        int Target => returned ? sender : receiver;

        public SideGame(bool van, int seed)
        {
            Van = van;
            rng = new Random(seed);
            if (van) MakeRoad();
            else NewParcel(0);
        }

        void MakeRoad()
        {
            for (int i = 0; i < Spawns.Length; i++)
            {
                int layout = i == 0 ? 1 : rng.Next(3);
                int left = rng.Next(2) * 2, right = 2 - left;
                road[i, left] = layout == 1 ? Cell.Empty : Cell.Boxed;
                road[i, 1] = layout == 2 ? Cell.Block : layout == 1 ? Cell.Boxed : Cell.Empty;
                road[i, right] = layout == 2 ? Cell.Boxed : Cell.Block;
                if ((i + 1) % 5 == 0)
                {
                    int gold = layout == 1 ? 1 : layout == 2 && rng.Next(2) == 0 ? right : left;
                    road[i, gold] = Cell.Gold;
                }
            }
        }

        void NewParcel(double at)
        {
            parcel++;
            parcelAt = at;
            waiting = false;
            if (at + Epsilon < 10)
            {
                returned = false;
                parcelLimit = 3;
            }
            else if (at + Epsilon < 20)
            {
                returned = ++stageTwo % 3 == 0;
                parcelLimit = 2.5;
            }
            else
            {
                returned = ++stageThree % 2 == 1;
                parcelLimit = 2;
            }
            receiver = rng.Next(3);
            sender = returned ? (receiver + 1 + rng.Next(2)) % 3 : rng.Next(3);
            firstReturn = returned && !returnSeen;
            returnSeen |= returned;
            receiverId = "ABC"[receiver] + "-" + rng.Next(1000).ToString("000");
            senderId = "ABC"[sender] + "-" + rng.Next(1000).ToString("000");
        }

        void ScoreAt(int delta, bool success, double at)
        {
            lastBonus = 0;
            if (success)
            {
                Correct++;
                Combo++;
                BestCombo = Math.Max(Combo, BestCombo);
                if (Combo % (Van ? 3 : 5) == 0)
                    lastBonus = Van ? 5 : 10;
            }
            else Combo = 0;

            int previous = Score;
            Score = Math.Max(0, Score + delta + lastBonus);
            lastChange = Score - previous;
            flashAt = at;
            OnCue?.Invoke(success ? (delta > 10 || lastBonus > 0 ? 2 : 1) : -1);
        }

        void ResolveRow()
        {
            double at = Spawns[nextRow] + Travel;
            lastCell = road[nextRow++, lane];
            switch (lastCell)
            {
                case Cell.Gold: Gold++; ScoreAt(20, true, at); break;
                case Cell.Boxed: Normal++; ScoreAt(10, true, at); break;
                case Cell.Block: Wrong++; ScoreAt(-10, false, at); break;
                default: Timeout++; ScoreAt(0, false, at); break;
            }
        }

        // The logical lane changes now. Only the artwork slides over the next 120 ms.
        double VisualLane
        {
            get
            {
                double f = Math.Max(0, Math.Min(1, (clock - movedAt) / LaneTime));
                return laneFrom + (lane - laneFrom) * f * f * (3 - 2 * f);
            }
        }

        void ChangeLane(int move)
        {
            if (Finished || clock < 0 || move == 0) return;
            int target = Math.Max(0, Math.Min(2, lane + Math.Sign(move)));
            if (lane == target) return;
            laneFrom = VisualLane;
            movedAt = clock;
            lane = target;
        }

        void Submit(int index, double at)
        {
            if (Finished || waiting || at < 0 || at + Epsilon >= Duration) return;
            waiting = true;
            lastWindow = index;
            feedbackUntil = at + FeedbackLength;
            if (index == Target)
            {
                if (!returned) Normal++;
                ScoreAt(returned ? 15 : 10, true, at);
            }
            else
            {
                if (index < 0) Timeout++;
                else Wrong++;
                ScoreAt(index < 0 ? 0 : -5, false, at);
            }
        }

        // dt is active, unpaused game time. Input is sampled at the end of the frame.
        internal void Advance(double dt, int move, int button)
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

            if (Van)
            {
                // Catch up old crossings first. Ties at the line go to the new lane.
                while (nextRow < Spawns.Length && Spawns[nextRow] + Travel < clock - Epsilon)
                    ResolveRow();
                if (accepting) ChangeLane(move);
                while (nextRow < Spawns.Length && Spawns[nextRow] + Travel <= clock + Epsilon)
                    ResolveRow();
            }
            else
            {
                // An expired parcel never accepts the same key as the one that follows it.
                int seenParcel = parcel;
                while (true)
                {
                    double due = waiting ? feedbackUntil : parcelAt + parcelLimit;
                    if (due + Epsilon >= Duration || due > clock + Epsilon) break;
                    if (waiting) NewParcel(due);
                    else Submit(-1, due);
                }
                if (accepting && seenParcel == parcel && button >= 0 && button < 3)
                    Submit(button, clock);
            }
            Finished = clock >= Duration;
        }
    }
}
