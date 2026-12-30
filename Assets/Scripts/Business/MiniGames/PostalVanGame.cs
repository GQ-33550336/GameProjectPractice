using System;
namespace RainPost
{
    public sealed class PostalVanGame : SideGame
    {
        public PostalVanGame(int seed) : base(seed, 180, 100, 50, 3, 5) => MakeRoad();
        public override string Stats => $"普通件 {Normal}　金件 {Gold}　碰撞 {Wrong}　最高连收 {BestCombo}";
        const double LaneTime = .12;
        public const int RowCount = 19;
        // One unit is the distance from the top of the road to the collection line.
        const double InitialSpeed = .36, Acceleration = .014;
        static readonly double RowSpacing = (Distance(Duration - .5) - 1) / (RowCount - 1);
        public static double Distance(double seconds) => seconds * (InitialSpeed + .5 * Acceleration * seconds);
        public double SpeedRatio => 1 + Acceleration * Math.Max(0, clock) / InitialSpeed;
        public double Progress(int row) => Distance(Math.Max(0, clock)) - row * RowSpacing;
        // Solve the same trajectory at the line, even if a frame spans several rows.
        public static double Arrival(int row)
        {
            double distance = 1 + row * RowSpacing;
            return 2 * distance / (Math.Sqrt(InitialSpeed * InitialSpeed + 2 * Acceleration * distance) + InitialSpeed);
        }
        public Cell Freight(int row, int column) => road[row,column];
        public enum Cell { Empty, Boxed, Gold, Block }
        internal readonly Cell[,] road = new Cell[RowCount, 3];
        public int lane { get; private set; } = 1;
        public int nextRow { get; private set; }
        public double movedAt { get; private set; } = -5;
        public double laneFrom { get; private set; } = 1;
        public Cell lastCell { get; private set; }

        void MakeRoad()
        {
            for (int i = 0; i < RowCount; i++)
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

        void ResolveRow()
        {
            double at = Arrival(nextRow);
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
        public double VisualLane
        {
            get
            {
                double f = Math.Max(0, Math.Min(1, (clock - movedAt) / LaneTime));
                return laneFrom + (lane - laneFrom) * f * f * (3 - 2 * f);
            }
        }

        internal void ChangeLane(int move)
        {
            if (Finished || clock < 0 || move == 0) return;
            int target = Math.Max(0, Math.Min(2, lane + Math.Sign(move)));
            if (lane == target) return;
            laneFrom = VisualLane;
            movedAt = clock;
            lane = target;
        }

        protected override void Process(bool accepting, int move, int button)
        {
            // Catch up old crossings first. Ties at the line go to the new lane.
            while (nextRow < RowCount && Arrival(nextRow) < clock - Epsilon)
                ResolveRow();
            if (accepting) ChangeLane(move);
            while (nextRow < RowCount && Arrival(nextRow) <= clock + Epsilon)
                ResolveRow();
        }
    }
}
