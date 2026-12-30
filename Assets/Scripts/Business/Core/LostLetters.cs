namespace RainPost {
    public static class LostLetters {
        public static readonly string[] Titles={"无址信","末班车票","伞下之约","退回的信","明日来信"};
        public static readonly string[] Effects={
            "每战洗入一张临时「错误地址」",
            "每战第 2 轮行动力 −1",
            "每战对手首轮护盾 +3",
            "每战首轮少抽一张牌",
            "每战第 3 轮起对手攻击 +1"
        };
        public static int Index(Stop stop){
            switch(stop){
                case Stop.Booth:return 0;
                case Stop.Library:return 1;
                case Stop.Fog:return 2;
                case Stop.Mailbox:return 3;
                case Stop.BlackMarket:return 4;
                default:return -1;
            }
        }
        static readonly int[] Floors={1,6,8,9,15};
        public static bool Missed(Run r){
            for(int i=0;i<Floors.Length;i++)
                if(!r.trip.HasLetter(i)&&(r.step>Floors[i]||r.step==Floors[i]&&r.phase=="Inside"&&Index(r.trip.stop)!=i))return true;
            return false;
        }
        // Follow all reachable lanes up to the next uncollected letter.
        public static int Risk(Run r,int col){
            if(!r.trip.LostRoute||r.trip.Sealed||Missed(r))return -1;
            for(int i=0;i<Floors.Length;i++){
                if(r.trip.HasLetter(i))continue;
                int lanes=1<<col;
                for(int l=r.step+1;l<=Floors[i];l++){
                    int next=0;
                    for(int p=0;p<NightRoute.Width(r,l-1);p++){
                        if((lanes&(1<<p))==0)continue;
                        for(int c=0;c<NightRoute.Width(r,l);c++)
                            if(NightRoute.Edge(r,l,p,c))next|=1<<c;
                    }
                    lanes=next;
                }
                for(int c=0;c<NightRoute.Width(r,Floors[i]);c++)
                    if((lanes&(1<<c))!=0&&Index(NightRoute.Kind(r,Floors[i],c))==i)return -1;
                return i;
            }
            return -1;
        }
        public static bool Take(Run r){
            var j=r.trip;
            if(j==null||!j.LostRoute||r.phase!="Inside")return false;
            int i=Index(j.stop);
            if(i<0||j.HasLetter(i)||NightRoute.Kind(r,r.step,j.path[r.step])!=j.stop)return false;
            j.letters|=1<<i;
            j.money+=12;
            return true;
        }
    }
    public sealed partial class GameManager {
        public void KeepLetter(){
            if(view!=View.Station)return;
            var r=run.Copy();
            if(!LostLetters.Take(r))return;
            Commit(r,()=>Note(r.trip.Sealed?"五封信已归档，最终投递已改变":"遗失信件已放入背包 · 星邮币 +12"));
            Sfx("stamp");
        }
    }
}