using static RainPost.SceneData;

namespace RainPost
{
    internal static class DisplayText
    {
        public static string Route(Run r)=>r.route=="Hoist"?"雨夜吊运":r.route=="Depot"?"雨夜货栈":r.route=="Van"?"失控的邮车":r.route=="Sort"?"午夜分拣中心":"未选择支线";
        public static string Mode(Run r)=>r.expanded?"经典八站":r.version==3?"旧版五站":r.trip?.mode==RunMode.Story?"剧情模式":r.trip?.mode==RunMode.Challenge?"挑战模式":"雨夜投递线";
        public static string Checkpoint(Run r)=>Mode(r)+"   ·   "+(r.phase=="Intro"?"序章":r.phase=="Letter"?"最后签收":Node(r));
        public static string Node(Run r)=>r.trip!=null?"第 "+(r.step+1)+" 层":r.Flower?places[6]:r.Mirror?places[7]:r.Cafe?places[8]:r.step==2&&!string.IsNullOrEmpty(r.route)?Route(r):Stations[r.step];
        public static string MiniScore(Run r)=>string.IsNullOrEmpty(r.grade)?"未挑战":r.grade+" 级  ·  "+r.score+" 分";
        public static string Summary(Run r)=>r.trip!=null?$"{Mode(r)}   ·   第 {r.step+1} 层   ·   生命 {r.hp}   ·   星邮币 {r.trip.money}":$"{Node(r)}   ·   {r.Progress}/{r.Total} 站   ·   生命 {r.hp}   ·   {Route(r)}   {MiniScore(r)}";
    }
}
