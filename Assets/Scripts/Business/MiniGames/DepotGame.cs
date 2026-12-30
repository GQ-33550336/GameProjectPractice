using System;
using System.Collections.Generic;

namespace RainPost
{
    // Index the board in reading order. A solid perimeter bounds every slide.
    public sealed class DepotGame : IMiniGame
    {
        public const int Width=9, Height=7;
        static readonly string[] Maps={
            "#########"+
            "#...#...#"+
            "#..B..*.#"+
            "#.@.#...#"+
            "#..B..*.#"+
            "#...#...#"+
            "#########",
            "#########"+
            "#...#...#"+
            "#..BX.*.#"+
            "#.@.#...#"+
            "#..+..B.#"+
            "#...#.*.#"+
            "#########",
            "#########"+
            "#..#..*.#"+
            "#..B.X..#"+
            "#.@+..#.#"+
            "#..#..B.#"+
            "#.*.O...#"+
            "#########"
        };
        struct State
        {
            public int player, first, second, pushes;
            public bool flipped;
        }
        State board;
        readonly Stack<State> history=new Stack<State>();
        public int Stage {get;private set;}
        public bool Single {get;}
        public int Total => Single?1:Maps.Length;
        public int Completed {get;private set;}
        public int Player => board.player;
        public int Crate(int i) => i==0 ? board.first : board.second;
        public bool Flipped => board.flipped;
        public bool Won => Docked==2;
        public int Docked => (Tile(board.first)=='*'?1:0)+(Tile(board.second)=='*'?1:0);
        public bool Finished {get;private set;}
        public Action<int> OnCue {get;set;}
        public int Score => Completed*300/Total;
        public string Grade => "CBAS"[Score/100].ToString();
        int previousPushes;
        public int Pushes => previousPushes+board.pushes;
        public string Stats => $"完成 {Completed} / {Total} 间货栈　推动 {Pushes} 次";
        public bool CanUndo => history.Count>0 && !Won;
        public char Tile(int p) => Maps[Stage][p];
        public bool Raised(int p) => Tile(p)==(Flipped?'O':'X');
        public bool HasBox(int p) => p==board.first || p==board.second;
        bool Free(int p) => Tile(p)!='#' && !Raised(p) && !HasBox(p);
        public DepotGame(){Load();}
        // A run keeps its map across retries. Free practice visits the full set.
        public DepotGame(int seed){
            Single=true;
            Stage=new Random(seed).Next(Maps.Length);
            Load();
        }
        void Load()
        {
            string map=Maps[Stage];
            board=new State {player=map.IndexOf('@'),first=map.IndexOf('B'),second=map.LastIndexOf('B')};
            history.Clear();
            Jammed=false;Slide=0;
        }
        public bool Jammed {get;private set;}
        public int SlidingFrom {get;private set;}
        public int SlidingTo {get;private set;}
        public double Slide {get;private set;}
        public void Advance(double dt,int move,int button){Slide=Math.Max(0,Slide-dt);}
        public void Undo()
        {
            if(!CanUndo || Finished)return;
            board=history.Pop();Jammed=false;Slide=0;
        }
        public void Reset(){if(!Won && !Finished)Load();}
        public void Next()
        {
            if(!Won || Finished || Slide>0)return;
            if(Completed==Total){Finished=true;return;}
            previousPushes+=board.pushes;
            Stage++;Load();
        }
        public void Settle(){if(Slide<=0)Finished=true;}
        public bool Step(int d)
        {
            if(Won || Finished || Slide>0 || (d!=1 && d!=-1 && d!=Width && d!=-Width))return false;
            int p=Player+d;
            if(HasBox(p))
            {
                if(Tile(p)=='*' || !Free(p+d))return false;
                int end=p;
                do {end+=d;} while(Tile(end)!='*' && Free(end+d));
                history.Push(board);
                if(p==board.first)board.first=end;else board.second=end;
                board.pushes++;
                SlidingFrom=p;SlidingTo=end;Slide=.24;
                if(Docked==2)Completed=Single?1:Stage+1;
                OnCue?.Invoke(Tile(end)=='*'?2:1);
            }
            else
            {
                if(!Free(p))return false;
                history.Push(board);
            }
            board.player=p;Jammed=false;
            if(Tile(p)=='+')
            {
                // Never raise a barrier through a stationary crate.
                char rising=Flipped?'X':'O';
                if(Tile(board.first)!=rising && Tile(board.second)!=rising){
                    board.flipped=!board.flipped;
                    OnCue?.Invoke(0);
                }else{
                    Jammed=true;
                    OnCue?.Invoke(-1);
                }
            }
            return true;
        }
    }
}
