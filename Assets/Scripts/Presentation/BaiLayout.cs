using System;
using System.Collections.Generic;
using UnityEngine;

namespace RainPost {
    // Top-left pixel positions in the unchanged 1024 by 1536 bind pose.
    [Serializable]
    public sealed class BaiLayout {
        [Serializable]
        public struct Piece {
            public string name;
            public int x,y,width,height;
        }
        public List<Piece> pieces=new List<Piece>();
        public Piece Read(string path,Texture2D texture){
            foreach(var p in pieces)
                if(p.name==path && texture && p.width==texture.width && p.height==texture.height)return p;
            return default;
        }
    }
}
