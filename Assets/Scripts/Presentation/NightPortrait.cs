using UnityEngine;
using System.Collections.Generic;
namespace RainPost {
    static class NightPortrait {
        // Source PNGs may be RGB. Render into an explicit alpha-capable texture.
        public static Texture2D Load(Texture2D tex){

        int w=tex.width,h=tex.height;
        var px=tex.GetPixels32();
        var q=new Queue<int>();
        var visited=new bool[px.Length];
        void Visit(int i){
            if(visited[i])return;
            visited[i]=true;
            Color32 c=px[i];
            if(c.a>0&&(c.r<233||c.g<233||c.b<233))return;
            px[i].a=0;
            q.Enqueue(i);
        }
        for(int i=0;i<w;i++){Visit(i);Visit(px.Length-1-i);}
        for(int i=0;i<h;i++){Visit(i*w);Visit(i*w+w-1);}
        while(q.Count>0){
            int i=q.Dequeue();
            if(i%w>0)Visit(i-1);
            if(i%w<w-1)Visit(i+1);
            if(i>=w)Visit(i-w);
            if(i<px.Length-w)Visit(i+w);
        }
        var result=new Texture2D(w,h,TextureFormat.RGBA32,true);
        result.wrapMode=TextureWrapMode.Clamp;
        result.SetPixels32(px);
        result.Apply(true,true);
        Resources.UnloadAsset(tex);
        return result;
    }
}

}
