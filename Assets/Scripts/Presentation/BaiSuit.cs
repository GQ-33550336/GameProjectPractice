using UnityEngine;

namespace RainPost {
    // Shared bind coordinates for the importer and the menu animation.
    public sealed class BaiSuit {
        public readonly string name;
        public readonly Vector2 shoulder,elbow,wrist,grip;
        public readonly float lift,bend,counter,head;
        public bool Sorting=>name=="sort";
        BaiSuit(string id,Vector2 s,Vector2 e,Vector2 w,Vector2 g,float a,float b,float c,float h){
            name=id;shoulder=s;elbow=e;wrist=w;grip=g;
            lift=a;bend=b;counter=c;head=h;
        }
        public static readonly BaiSuit[] All={
            new BaiSuit("gala",new Vector2(401,396),new Vector2(388,453),new Vector2(377,489),new Vector2(357,546),7,18,-14,2.5f),
            new BaiSuit("rain",new Vector2(363,399),new Vector2(346,444),new Vector2(334,471),new Vector2(311,510),8,19,-15,1.8f),
            new BaiSuit("xmas",new Vector2(386,417),new Vector2(361,506),new Vector2(351,556),new Vector2(334,598),5,14,-10,2.2f),
            new BaiSuit("sort",new Vector2(285,348),new Vector2(217,477),new Vector2(289,496),new Vector2(340,493),2,-10,5,-2.2f)
        };
    }
}
