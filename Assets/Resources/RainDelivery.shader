Shader "RainPost/RainDelivery" {
 Properties { [PerRendererData] _MainTex ("White", 2D) = "white" {} }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;};
   struct P {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   P vert(V v){P o;o.pos=UnityObjectToClipPos(v.pos);o.uv=float2(v.uv.x,1-v.uv.y);return o;}
   float4 _Cue; // clock, opening angle fraction, reward age, layer
   float4 _Hue;
   float hash(float2 p){
    float3 a=frac(p.xyx*float3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
   }
   float noise(float2 p){
    float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y);
   }
   float clouds(float2 p){
    return .52*noise(p)+.27*noise(p*2.16)+.14*noise(p*4.4)+.07*noise(p*8.75);
   }
   float glow(float d,float w){return exp2(-abs(d)/w);}
   float rain(float2 p,float t,float scale){
    p.x+=p.y*.24;
    p=p*scale-float2(0,t*1030);
    float2 grid=float2(38,134),id=floor(p/grid);
    float2 f=frac(p/grid)-.5;
    return saturate(1-abs(f.x+.78*(hash(id)-.5))*38)*saturate(1-abs(f.y)*6)*hash(id+37);
   }
   float3 weather(float2 p,float t){
    float pan=smoothstep(.4,3.3,t);
    float horizon=1060-436*pan;
    float water=max(0,p.y-horizon);
    float2 sky=float2(p.x,horizon-abs(p.y-horizon));
    float ripple=noise(float2(p.x*.024,p.y*.55+t*3));
    sky.x+=(ripple-.5)*water*.38;
    float2 moon=sky-float2(1120-80*pan,341-213*pan);
    float r=length(moon);
    float3 col=lerp(float3(.02,.036,.12),float3(.22,.44,.69),pow(saturate(sky.y/horizon),1.3));
    col+=float3(.38,.6,.85)*glow(r,168);
    col+=float3(.68,.66,.55)*(1-smoothstep(62,64,r));
    float n=clouds(sky*float2(.003,.007)+float2(.067*t,.8*pan));
    col=lerp(col,float3(.048,.07,.19)+.22*glow(r,210)+.22*(n-.53),smoothstep(.38,.68,n)*.94);
    float2 star=sky/43;
    float2 cell=floor(star);
    col+=glow(length(frac(star)-.18-.65*float2(hash(cell),hash(cell+2))),.023)*(.3+.28*sin(t+cell.x*13));
    [unroll] for(int l=0;l<3;l++){
     float x=sky.x+(l+1)*51*pan;
     float w=36+l*32;
     float k=floor(x/w);
     float m=hash(float2(k,l+80));
     float y=horizon-(1-pan)*300-(45+m*165)*(1.1-l*.25)-abs(p.x-800)*.00001;
     if(sky.y>y){
      float2 win=float2(x,sky.y-y)/float2(9+l*3,13+l*3);
      float light=step(.71,hash(floor(win)+k))*step(.59,frac(win.x))*step(.47,frac(win.y))*step(1,win.y);
      col=float3(.105,.171,.31)*(1-l*.38)+light*lerp(float3(.35,.66,.97),float3(1,.68,.32),m)*.85;
     }
    }
    if(water>0){
     col*=.28+.51*ripple;
     col+=float3(.12,.18,.3)*ripple*.43;
     float2 d=(p-float2(800,685))/float2(1,.17);
     float a=max(0,t-3.18);
     col+=_Hue.rgb*(.58*glow(length(d),191)*(.5+ripple)+glow(length(d)-a*355,4)*exp(-a*1.3)*step(3.18,t))*pan;
     float2 g=p/float2(76,15);
     float wave=frac(hash(floor(g))+t*1.5);
     col+=.14*(1-wave)*glow(length(frac(g)-.5)-wave*.47,.032);
    }
    col+=float3(.49,.72,1)*(.28*rain(p,t,1.4)+.38*rain(p,t*.77,.64));
    return col;
   }
   float4 letter(float2 uv){
    float2 q=(uv-.5)*float2(4.5,3.6);
    float a=_Cue.y;
    float3 h=_Hue.rgb;
    float x=abs(q.x),y=q.y;
    float d=max(x-1,abs(y)-.60);
    float edge=glow(max(0,d),.13);
    float halo=glow(length(q),.63);
    float3 ink=float3(.13,.17,.35);
    float3 paper=float3(1,.935,.78);
    float3 c=h*(.85+edge)+.17;
    float alpha=saturate(.88*edge+halo*1.22);
    float flap=cos(a*3.14159);
    float fold=-.60+flap*(.81-.80*x);
    if(flap<0&&x<1&&y<-.60&&y>fold){
     c=lerp(ink,h,.47)+glow(y-fold,.025);alpha=1;
    }
    float inside=.19-.79*x;
    if(d<0){
     c=ink*.48+h*.26;
     if(y>inside){
      c=paper*(.8+.14*(q.x+1)*.5)-.14*glow(y-inside,.024);
      float seam=-.13+.73*x;
      if(y>seam)c=paper*(1-.075*y);
      c-=.26*glow(y-seam,.011);
     }
     if(y<fold&&flap>0)c=paper*(.96-.1*y)-.24*glow(y-fold,.019);
     if(d>-.052)c=lerp(ink,float3(.8,.21,.21),step(.48,frac((q.x+y)*3.4)));
     if(d>-.017)c=paper;
     if(abs(d+.092)<.007&&y>inside)c=float3(.77,.56,.26);
     float seal=length(q-float2(0,.092-.65*a));
     if(seal<.17&&a<.56){
      c=float3(.56,.057,.12)+h*.25+.27*glow(seal-.14,.013);
      float2 z=abs(q-float2(0,.092-.65*a));
      c+=float3(1,.78,.3)*step(sqrt(z.x)+sqrt(z.y),.345);
     }
     alpha=1;
    }
    float beam=glow(length((q-float2(0,-.51))*float2(1,1.8)),.28);
    c+=(h+float3(.5,.35,.2))*beam*a*4;
    alpha=saturate(alpha+beam*a*5);
    float fade=1-smoothstep(.73,.995,2*max(abs(uv.x-.5),abs(uv.y-.5)));
    return float4(c,alpha*_Hue.a*fade);
   }
   float4 frag(P i):SV_Target{
    if(_Cue.w>.5)return letter(i.uv);
    float t=_Cue.x,age=_Cue.z;
    float2 p=i.uv*float2(1600,900);
    float2 d=p-float2(800,405);
    float3 col=weather(p,t);
    if(age>=0){
     float r=length(d),angle=atan2(d.y,d.x+.001);
     float ray=pow(abs(sin(angle*12+t*.54)*cos(angle*17-t*.21)),5);
     float star=glow(r,143);
     col=col*.23+_Hue.rgb*(star*1.27+.17*glow(r-224,6)+.28*ray*glow(r,260));
     col+=_Hue.rgb*glow(r-age*890,17)*glow(age,.29);
    }
    col*=1-.64*pow(saturate(length((i.uv-.5)*1.34)),2);
    return float4(col,1);
   }
   ENDCG
  }
 }
}
