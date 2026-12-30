using System;

namespace RainPost
{
    public sealed class HoistGame : IMiniGame
    {
        public const int Limit=14;
        public const double Flight=.55, Cooldown=.72;
        public enum Phase { Ready, Falling, Impact }
        public Phase Mode {get;private set;}
        public double Time {get;private set;}
        public double Age {get;private set;}
        public int Landed {get;private set;}
        public int Perfect {get;private set;}
        public int Attempts {get;private set;}
        public int Combo {get;private set;}
        public int LastPoints {get;private set;}
        public int Score {get;private set;}
        public string Grade => Score>=170?"S":Score>=120?"A":Score>=70?"B":"C";
        public string Stats => $"稳放 {Landed-Perfect}　完美 {Perfect}　落空 {Attempts-Landed}";
        public bool Finished {get;private set;}
        public Action<int> OnCue {get;set;}
        readonly double[] offsets=new double[Limit+1];
        double phase, origin, vx;
        public HoistGame(int seed){phase=seed%2==0?-Math.PI/2:Math.PI/2;}
        double Frequency => 1.12+.047*Attempts;
        public double Hook => 800+260*Math.Sin(phase);
        public double ParcelX => Mode==Phase.Ready?Hook:origin+vx*(Mode==Phase.Falling?Age:Flight+Age);
        public double Velocity => Mode==Phase.Ready?260*Frequency*Math.Cos(phase):vx;
        public double Center(int level,double ahead=0) => 800+offsets[level]+3.4*level*Math.Sin((Time+ahead)*1.95);
        public bool Drop()
        {
            if(Finished || Mode!=Phase.Ready)return false;
            origin=Hook;
            vx=Velocity;
            Mode=Phase.Falling;
            Age=0;
            OnCue?.Invoke(0);
            return true;
        }

        void Land()
        {
            // Test the parcel's centre against the moving support at contact time.
            double error=ParcelX-Center(Landed);
            Attempts++;
            LastPoints=0;
            if(Math.Abs(error)<=94){
                bool exact=Math.Abs(error)<=29;
                if(exact)Perfect++;
                Combo++;
                LastPoints=(exact?20:10)+(Combo%3==0?5:0);
                Score+=LastPoints;
                // The crane recentres the stack a little after a successful placement.
                offsets[Landed+1]=Math.Max(-145,Math.Min(145,offsets[Landed]+error*.78));
                Landed++;
            }else Combo=0;
            Mode=Phase.Impact;
            Age=0;
            OnCue?.Invoke(LastPoints==0?-1:LastPoints>=20?2:1);
        }

        public void Advance(double dt,int move,int button)
        {
            if(double.IsNaN(dt)||double.IsInfinity(dt))return;
            while(dt>0 && !Finished){
                double remaining=Mode==Phase.Ready?dt:(Mode==Phase.Falling?Flight:Cooldown)-Age;
                double step=Math.Min(dt,remaining);
                phase+=step*Frequency;
                Time+=step;
                Age+=step;
                dt-=step;
                if(Mode==Phase.Ready || step<remaining)return;
                if(Mode==Phase.Falling)Land();
                else if(Attempts==Limit)Finished=true;
                else { Mode=Phase.Ready; Age=0; }
            }
        }
    }
}
