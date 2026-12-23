using UnityEngine;
using System.Collections.Generic;

namespace RainPost {
    static class NightPortrait {
        // Work at import resolution, before the UI samples the lower mip levels.
        public static Texture2D Load(Texture2D tex){
            int w=tex.width,h=tex.height;
            var px=tex.GetPixels32();
            var clear=new bool[px.Length];
            var seen=new bool[px.Length];
            var region=new List<int>();
            void Add(int i){
                if(seen[i])return;
                seen[i]=true;
                Color32 c=px[i];
                int lo=Mathf.Min(c.r,Mathf.Min(c.g,c.b));
                int hi=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
                if(c.a==0||(lo>=230&&hi-lo<=14))region.Add(i);
            }
            // Interior gaps in hair, between legs and inside accessories are not edge-connected.
            // Require a neutral paper core so ivory clothing and blue highlights survive.
            for(int start=0;start<px.Length;start++){
                if(seen[start])continue;
                region.Clear();
                Add(start);
                bool border=false;
                int paper=0;
                for(int p=0;p<region.Count;p++){
                    int i=region[p],x=i%w;
                    var c=px[i];
                    if(c.r>=249&&c.g>=249&&c.b>=249)paper++;
                    if(x==0||x==w-1||i<w||i>=px.Length-w)border=true;
                    if(x>0)Add(i-1);
                    if(x<w-1)Add(i+1);
                    if(i>=w)Add(i-w);
                    if(i<px.Length-w)Add(i+w);
                }
                if(border||(paper>=6&&paper*2>=region.Count))
                    foreach(int i in region)clear[i]=true;
            }
            // Unmix white from the narrow antialiasing band. Extend edge colors into
            // empty pixels to keep mipmap filtering from reintroducing a white halo.
            var output=(Color32[])px.Clone();
            for(int i=0;i<px.Length;i++){
                if(clear[i]){output[i]=new Color32(0,0,0,0);continue;}
                if(i<w||i>=px.Length-w||i%w==0||i%w==w-1)continue;
                bool edge=false;
                Color32 c=px[i];
                int low=Mathf.Min(c.r,Mathf.Min(c.g,c.b));
                if(low<22)continue;
                int dark=low;
                for(int row=i-w;row<=i+w;row+=w)
                    for(int k=row-1;k<=row+1;k++){
                        if(clear[k])edge=true;
                        else dark=Mathf.Min(dark,Mathf.Min(px[k].r,Mathf.Min(px[k].g,px[k].b)));
                    }
                if(!edge)continue;
                float opacity=Mathf.Clamp01((255-low)/(float)Mathf.Max(1,255-dark));
                if(opacity<.15f){output[i]=new Color32(0,0,0,0);continue;}
                byte Channel(byte v)=>(byte)Mathf.Clamp(255-(255-v)/opacity,0,255);
                output[i]=new Color32(Channel(c.r),Channel(c.g),Channel(c.b),(byte)(opacity*c.a));
            }
            for(int i=w+1;i<px.Length-w-1;i++){
                if(output[i].a!=0)continue;
                int src=output[i-1].a>0?i-1:output[i+1].a>0?i+1:output[i+w].a>0?i+w:i-w;
                if(output[src].a==0)continue;
                output[i]=output[src];output[i].a=0;
            }
            var result=new Texture2D(w,h,TextureFormat.RGBA32,true);
            result.wrapMode=TextureWrapMode.Clamp;
            result.SetPixels32(output);
            result.Apply(true,true);
            Resources.UnloadAsset(tex);
            return result;
        }
    }
}
