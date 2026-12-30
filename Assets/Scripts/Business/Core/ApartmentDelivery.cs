using System;
namespace RainPost {
    public sealed class ApartmentDelivery {
        public const int Total=4;
        public int Correct {get;private set;}
        public int Wrong {get;private set;}
        public float Seconds {get;private set;}=45;
        public bool Started {get;private set;}
        public bool Finished=>Seconds<=0||Correct==Total;
        public int Reward=>Correct*8+(Correct==Total?12:0);
        public int Target {get;private set;}
        public int LastMiss {get;private set;}=-1;
        public string FloorClue {get;private set;}
        public string DoorClue {get;private set;}
        readonly Random rng;
        readonly int[] signs=new int[12];
        static readonly string[] Objects={"红伞","信封","星星"};
        public int Sign(int room)=>signs[room];
        public static int Number(int room)=>(room/3+1)*100+room%3+1;
        public ApartmentDelivery(int seed){rng=new Random(seed);Next();}
        void Next(){
            for(int row=0;row<4;row++){
                int first=rng.Next(3),step=1+rng.Next(2);
                for(int col=0;col<3;col++)signs[3*row+col]=(first+step*col)%3;
            }
            int previous=Target;
            do Target=rng.Next(12);while(Correct>0&&Target==previous);
            int floor=Target/3+1,sign=Sign(Target);
            FloorClue=(floor%2==0?"偶数层":"奇数层")+"，"+(floor>2?"在二楼以上":"不高于二楼");
            if(Correct>=2){
                int near=floor==1?Target+3:Target-3;
                FloorClue="住在 "+Number(near)+" 室的正"+(floor==1?"下":"上")+"方";
                DoorClue="门口放着"+Objects[sign]+"，门牌可能脱落。";
            }else DoorClue="请找门口有"+Objects[sign]+"的住户。";
            LastMiss=-1;
        }
        public void Start()=>Started=true;
        public void Tick(float delta){
            if(Started&&!Finished)Seconds=Math.Max(0,Seconds-delta);
        }
        public bool Deliver(int room){
            if(!Started||Finished||room<0||room>=12)return false;
            if(room!=Target){LastMiss=room;Wrong++;Tick(5);return false;}
            Correct++;if(!Finished)Next();
            return true;
        }
    }
    public sealed partial class GameManager {
        public void FinishApartment(ApartmentDelivery delivery){
            if(view!=View.Station||run.trip.stop!=Stop.Apartment||!delivery.Finished)return;
            var next=run.Copy();
            NightRoute.Payout(next,delivery.Reward);
            if(delivery.Correct==ApartmentDelivery.Total)next.tickets=Math.Min(3,next.tickets+1);
            NightRoute.Advance(next);Commit(next);Sfx("bonus");
        }
    }
}
