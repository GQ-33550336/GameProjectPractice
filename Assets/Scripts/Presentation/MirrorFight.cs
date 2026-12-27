using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
 public sealed partial class FightView {
    // The classic encounter uses main's illustration and cropped hit shader.
    // The modern encounter reflects the equipped partner instead.
    void DrawClassicMirror(Vector2 center,float zoom){
        OpponentArt(pages.EnemyArt(StoryRoute.ClassicMirror),center,
            new Vector2(532,472)*zoom,reaction.Tilt,reaction.Flash);
    }
    void ClassicForecast(Combat f){
            Icon("eye",55,392,27,Gold);
            Txt(96,381,310,48,"倒影街区",23,Gold,Left,true);
            Txt(56,432,357,52,f.Forecast,19,Paper,Left);
            Txt(56,485,357,58,f.Echo==""?"攻击、护盾或查验将在下轮生效":"本轮 · "+f.Echo,18,Jade,Left);
    }
 }
}
