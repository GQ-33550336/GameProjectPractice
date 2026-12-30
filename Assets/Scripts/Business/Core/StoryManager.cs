using System.Collections.Generic;
namespace RainPost {
    public sealed class StoryManager {
        readonly HashSet<string> seen=new HashSet<string>();
        string runId;
        public string Enter(Run r,View screen){
            if(r?.trip?.mode!=RunMode.Story)return null;
            if(runId!=r.id){seen.Clear();runId=r.id;}
            string key=null;
            if(screen==View.Intro)key="intro";
            else if(screen==View.Letter)key="letter";
            else if(screen==View.End&&r.StoryClear)key="end";
            else if(screen==View.Map&&(r.step==1||r.step==2||r.step==4||r.step==5))key="after"+(r.step-1);
            else if(screen==View.Fight||screen==View.Station||screen==View.SideRules)
                key=r.step==2&&r.trip.stop==Stop.Gift?"gift":"start"+r.step;
            return key!=null&&seen.Add(key)?key:null;
        }
        public static int Location(Run r){
            if(r.trip.stop==Stop.Game)return r.route=="Hoist"?8:r.route=="Depot"?6:r.route=="Van"?7:14;
            if(r.trip.stop==Stop.Phone)return 11;
            if(r.trip.stop==Stop.Elite&&r.trip.enemy==StoryRoute.Mirror)return 12;
            if(r.trip.mode==RunMode.Story){
                switch(r.step){
                    case 0:return 1;
                    case 1:return 2;
                    case 2:return r.trip.stop==Stop.Gift?6:14;
                    case 3:return 3;
                    case 4:return 5;
                    case 5:return r.trip.stop==Stop.Game?7:12;
                    case 6:return 4;
                    default:return 9;
                }
            }
            switch(r.trip.stop){
                case Stop.Booth:return 4;
                case Stop.Fog:return 2;
                case Stop.Library:return 6;
                case Stop.Mailbox:return 7;
                case Stop.BlackMarket:return 0;
                case Stop.Apartment:return 2;
                case Stop.Warehouse:return 14;
                case Stop.Tower:return 5;
                case Stop.Shop:return 3;
                case Stop.Gift:return 6;
                case Stop.Event:return 11;
                case Stop.Boss:return 9;
                default:return r.trip.enemy==1?5:r.step%2==0?12:2;
            }
        }
    }
}
