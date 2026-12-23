Shader "RainPost/PortraitPose" {
    Properties { [PerRendererData] _MainTex ("Portrait", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Pose, _Expression, _EyeL, _EyeR, _Mouth, _Flash;
            struct V {float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
            struct P {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
            P vert(V v){
                P o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o;
            }
            // Joint coordinates in a common 1024 x 1536 portrait space.
            float2 turn(float2 p,float2 center,float a){
                float2 d=p-center;
                return center+d*cos(a)+float2(-d.y,d.x)*sin(a);
            }
            float2 pose(float2 p){
                float t=_Pose.x,who=_Pose.y,greet=_Pose.z;
                float breath=sin(1.87*t)+.16*sin(3.74*t-.6);
                float torso=1-smoothstep(385,870,p.y);
                p.y+=torso*breath*5.4;
                p=turn(p,float2(492,770),.009*sin(t*1.24)*torso);
                float2 neck=float2(_Mouth.x,_Mouth.y+58);
                float head=1-smoothstep(103,218,length((p-neck+float2(0,123))*float2(.84,.73)));
                p=turn(p,neck,(.022*sin(t*1.37+.6)+greet*.074+_Pose.w*.034)*head);
                if(who<.5){
                    // Follow-through on the tied hair. Lift the letter from the elbow.
                    float tail=smoothstep(605,891,p.x)*(1-smoothstep(541,771,p.y));
                    p.y+=tail*(16*sin(t*1.6-p.x*.005)+6*sin(t*2.9-p.y*.004));
                    p.x+=tail*7*sin(t*1.18-p.y*.009);
                    float arm=1-smoothstep(114,219,length((p-float2(378,588))*float2(.88,1)));
                    p=turn(p,float2(328,404),arm*(.038*sin(t*1.64-1)-.156*greet));
                    p.y+=arm*(greet*29+4*sin(t*2));
                }else if(who<1.5){
                    float sleeve=(1-smoothstep(185,411,p.x))*smoothstep(248,428,p.y);
                    p=turn(p,float2(367,395),sleeve*(.044*sin(t*1.65)+greet*.08));
                }else if(who<2.5){
                    float hair=smoothstep(282,529,p.y)*(1-smoothstep(711,931,p.y))*smoothstep(123,333,abs(p.x-512));
                    p.x+=hair*12*sin(1.98*t-p.y*.009);
                    p=turn(p,float2(328,415),(.038*sin(1.46*t)+greet*.093)*(1-smoothstep(256,423,p.x)));
                }else{
                    float book=1-smoothstep(118,256,length(p-float2(267,342)));
                    p=turn(p,float2(431,471),book*(.021*sin(1.68*t)+greet*.058));
                }
                return p;
            }
            // Local eye coordinates follow the head tilt. Upper lashes taper at both ends.
            float3 lid(float3 col,float2 p,float4 eye,float shut,float side){
                if(shut<=0||eye.z<=0)return col;
                float2 q=turn(p-eye.xy,0,eye.w)/float2(eye.z,eye.z*.61);
                float d=length(q);
                if(d>1.34)return col;
                float cover=(1-smoothstep(.81,1.19,d))*smoothstep(.03,.68,shut);
                float3 skin=lerp(float3(1,.835,.79),float3(1,.914,.873),smoothstep(-.81,.44,q.y));
                skin-=float3(.013,.071,.06)*exp(-7*(q.y-.04)*(q.y-.04));
                col=lerp(col,skin,cover);
                float x=q.x*side;
                float h=q.y-(.27-.36*x*x)+.75*(1-shut);
                float thick=.09+.072*saturate(x+.5);
                float stroke=(1-smoothstep(thick-.05,thick+.06,abs(h)))*(1-smoothstep(.66,.96,abs(x)));
                float tip=(1-smoothstep(.04,.13,abs(h+.55*(x-.61))))*smoothstep(.4,.66,x)*(1-smoothstep(.76,.98,x));
                float lash=(1-smoothstep(.015,.080,abs(x-.61-.74*h)))*smoothstep(.01,.12,h)*(1-smoothstep(.14,.26,h));
                return lerp(col,float3(.225,.094,.124),max(lash,max(stroke,tip))*shut);
            }
            float3 expression(float3 col,float2 p){
                col=lid(col,p,_EyeL,_Expression.x,-1);
                col=lid(col,p,_EyeR,_Expression.y,1);
                float2 q=turn(p-_Mouth.xy,0,_Mouth.w)/_Mouth.z;
                float smile=_Expression.z;
                float blush=exp(-.0018*dot(p-_EyeL.xy-float2(4,22),p-_EyeL.xy-float2(4,22)))+
                    exp(-.0018*dot(p-_EyeR.xy-float2(9,23),p-_EyeR.xy-float2(9,23)));
                col=lerp(col,float3(1,.46,.45),.30*blush*_Expression.w);
                if(abs(smile)<.001||length(q)>1.6)return col;
                float skin=1-smoothstep(.84,1.31,length(q*float2(.92,1.18)));
                float3 mouth=lerp(col,float3(1,.902,.858),skin);
                float x=q.x*q.x;
                float top=-.13+.09*(1-x);
                float baseLine=.62*(1-x)-.13;
                if(smile<0)top=baseLine=.19*x-.085;
                float dist=max(max(top-q.y,q.y-baseLine),abs(q.x)-1);
                float3 inner=lerp(float3(.50,.155,.19),float3(1,.58,.57),smoothstep(.02,.39,q.y));
                float aa=clamp(.85*fwidth(q.y),.06,.16);
                inner=lerp(inner,float3(1,.944,.899),.90*(1-smoothstep(.16-aa,.16+aa,q.y-top)));
                mouth=lerp(mouth,float3(.46,.146,.155),1-smoothstep(.065-aa,.065+aa,dist));
                mouth=lerp(mouth,inner,1-smoothstep(-.048-aa,-.048+aa,dist));
                return lerp(col,mouth,abs(smile));
            }
            fixed4 frag(P i):SV_Target{
                float2 p=pose(float2(i.uv.x,1-i.uv.y)*float2(1024,1536));
                fixed4 c=tex2D(_MainTex,float2(p.x/1024,1-p.y/1536));
                if(abs(p.x-_Mouth.x)<120&&abs(p.y-_Mouth.y)<132)c.rgb=expression(c.rgb,p);
                c.rgb=lerp(c.rgb,_Flash.rgb,_Flash.a);
                return c*i.color;
            }
            ENDCG
        }
    }
}
