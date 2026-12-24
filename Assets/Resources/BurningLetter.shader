Shader "RainPost/BurningLetter"
{
    Properties { [PerRendererData] _MainTex ("Card", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            fixed4 frag(Pixel p):SV_Target
            {
                // The vertex alpha carries the burn time so overlapping cards share a material.
                float2 uv=p.uv;
                float2 xy=uv*float2(9,15);
                float n=noise(xy)*.56+noise(xy*2.8)*.28+noise(xy*9)*.16;
                float edge=uv.y+.36*(n-.5)-lerp(-.20,1.22,(p.color.a-.05)/.95);
                clip(edge);
                float2 d=min(uv,1-uv)*float2(1,1.667);
                fixed4 c=tex2D(_MainTex,(uv-.5)*float2(1.045,1.026)+.5);
                if(min(d.x,d.y)<.022)c=fixed4(1,.85,.54,1);
                c.rgb=lerp(float3(.10,.065,.09),c.rgb,smoothstep(.02,.10,edge));
                c.rgb=lerp(float3(1,.34,.035),c.rgb,smoothstep(.012,.038,edge));
                c.rgb=lerp(float3(1,1,.76),c.rgb,smoothstep(0,.013,edge));
                return c;
            }
            ENDCG
        }
    }
}
