Shader "RainPost/MirrorArt" {
 Properties { [PerRendererData] _MainTex ("Street",2D)="white" {} }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v {float4 pos:POSITION;float2 uv:TEXCOORD0;fixed4 tint:COLOR;};
   struct p {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 tint:COLOR;};
   sampler2D _MainTex;
   float _Fraction;
   p vert(v input){p o;o.pos=UnityObjectToClipPos(input.pos);o.uv=input.uv;o.tint=input.tint;return o;}
   fixed4 frag(p i):SV_Target {
    fixed4 art=tex2D(_MainTex,float2(i.uv.x,1-(1-i.uv.y)*_Fraction));
    float fade=art.a*smoothstep(0,.2,i.uv.y);
    return fixed4(lerp(art.rgb,i.tint.rgb,saturate((i.tint.a-.1)/.9)),fade);
   }
   ENDCG
  }
 }
}
