Shader "RainPost/HitFlash"
{
    Properties { [PerRendererData] _MainTex ("Portrait", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct P { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            P vert(V v)
            {
                P o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.color=v.color;
                o.uv=v.uv;
                return o;
            }
            fixed4 frag(P p):SV_Target
            {
                fixed4 c=tex2D(_MainTex,p.uv);
                return fixed4(lerp(c.rgb,p.color.rgb,p.color.a),c.a);
            }
            ENDCG
        }
    }
}
