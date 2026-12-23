using static RainPost.SceneData;

namespace RainPost
{
    internal static class DisplayText
    {
        public static string Clock(float seconds)=>$"{(int)seconds/60:00}:{(int)seconds%60:00}";
        public static string Route(Run r)=>r.route=="Van"?"失控的邮车":r.route=="Sort"?"午夜分拣中心":"未选择支线";
        public static string Node(Run r)=>r.step==2&&!string.IsNullOrEmpty(r.route)?Route(r):Stations[r.step];
        public static string MiniScore(Run r)=>string.IsNullOrEmpty(r.grade)?"未挑战":r.grade+" 级  ·  "+r.score+" 分";
        public static string Summary(Run r)=>$"{Stations[r.step]}   ·   {r.step}/5 站   ·   生命 {r.hp}   ·   {Route(r)}   {MiniScore(r)}   ·   {Clock(r.seconds)}";
    }
}
