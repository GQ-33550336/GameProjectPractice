using System;
namespace RainPost
{
    public sealed class PostalVanGame : SideGame
    {
        public PostalVanGame(int seed) : base(seed, 180, 100, 50, 3, 5) => MakeRoad();
        public override string Stats => $"普通件 {Normal}　金件 {Gold}　碰撞 {Wrong}　最高连收 {BestCombo}";
        internal const double Travel = 1.8;
        const double LaneTime = .12;
        internal static readonly double[] Spawns =
        {
            0, 2, 4, 6, 8,
            10, 11.5, 13, 14.5, 16, 17.5, 19,
            20, 21.2, 22.4, 23.6, 24.8, 26, 27.2
        };
        internal enum Cell { Empty, Boxed, Gold, Block }
        internal readonly Cell[,] road = new Cell[Spawns.Length, 3];
        internal int lane = 1, nextRow;
        internal double movedAt = -5, laneFrom = 1;
        internal Cell lastCell;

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
        internal double VisualLane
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
            while (nextRow < Spawns.Length && Spawns[nextRow] + Travel < clock - Epsilon)
                ResolveRow();
            if (accepting) ChangeLane(move);
            while (nextRow < Spawns.Length && Spawns[nextRow] + Travel <= clock + Epsilon)
                ResolveRow();
        }
    }
}
