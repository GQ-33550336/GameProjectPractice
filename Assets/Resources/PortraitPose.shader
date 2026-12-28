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
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Menu, _Neck, _Crop;
            float2 sourceUV(float2 p){
                float2 uv=_Menu.x>.5?(p-_Crop.xy)/_Crop.zw:p/float2(1024,1536);
                return float2(uv.x,1-uv.y);
            }
            float4 _Pose, _Expression, _EyeL, _EyeR, _Mouth, _Flash;
            float4 _LidL[9],_LidR[9];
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
                if(_Menu.x>.5){
                    // Rigid face around the neck. Blend weights only at the collar.
                    float head=1-smoothstep(_Neck.y-16,_Neck.y+48,p.y);
                    head*=1-smoothstep(_Neck.x+80,_Neck.x+158,p.x);
                    float ribbon=smoothstep(_Neck.z,_Neck.z+156,p.x)*(1-smoothstep(548,672,p.y));
                    // The parcel and supporting arm stay fixed in the sorting outfit.
                    if(_Menu.w>.5)ribbon*=1-smoothstep(193,255,p.y);
                    p=turn(p,_Neck.xy,head*_Menu.y);
                    p=turn(p,float2(_Neck.z,_Neck.w),ribbon*_Menu.z);
                    return p;
                }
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
            // All facial detail comes from the illustration itself.
            float3 sampleFace(float2 p){
                return tex2Dlod(_MainTex,float4(sourceUV(p),0,0)).rgb;
            }
            float4 knot(int i,bool rightEye){
                i=clamp(i,0,8);
                return rightEye?_LidR[i]:_LidL[i];
            }
            float4 profile(float x,bool rightEye){
                float u=clamp(x/6+4,0,8);
                int i=(int)floor(u);
                float f=frac(u);
                float4 a=knot(i-1,rightEye),b=knot(i,rightEye),c=knot(i+1,rightEye),d=knot(i+2,rightEye);
                return b+.5*f*(c-a+f*(2*a-5*b+4*c-d+f*(3*(b-c)+d-a)));
            }
            float3 lid(float3 col,float2 p,float4 eye,float shut,bool rightEye){
                if(eye.z==0||shut<=0)return col;
                float2 q=turn(p-eye.xy,0,eye.w);
                if(abs(q.x)>24||abs(q.y)>21)return col;
                float4 k=profile(q.x,rightEye);
                float top=k.x,thickness=k.y,lower=k.z;
                if(_Menu.x>1.5){
                    top*=.70;lower*=.64;k.w*=.72;
                }
                float amount=shut*(1-smoothstep(16,24,abs(q.x)));
                float middle=1-smoothstep(0,19,abs(q.x));
                float grin=(_Pose.y==0&&!rightEye)?max(0,_Expression.x-_Expression.y):0;
                float contact=k.w-(1.25*_Expression.w+2.05*grin)*middle;
                float lash=lerp(top,contact,amount);
                float rim=lerp(lower,contact,amount);
                float d=q.y-lash;
                float2 axis=float2(sin(eye.w),cos(eye.w));
                // A sliding upper lid casts a soft shadow over the stationary iris.
                // The upper lash rolls inwards as the eye closes, exposing less liner.
                float2 src=p+axis*(top-lash+clamp(d,-4,4)*.28*amount);
                float3 pigment=sampleFace(src);
                float3 cheek=sampleFace(eye.xy+turn(float2(q.x*.53,15),0,-eye.w));
                float3 lidSkin=cheek*lerp(float3(.975,.894,.88),float3(1,.983,.98),smoothstep(top-3,lash+1,q.y));
                float edge=thickness*(1-.37*amount);
                float3 upper=lerp(lidSkin,pigment,smoothstep(-edge-1.9,-edge+.14,d));
                float reveal=smoothstep(-3.4,.1,q.y-(top-thickness-1));
                float3 under=lerp(col,upper,reveal);
                float3 bottom=sampleFace(p+axis*(lower-rim));
                float3 underLid=lerp(bottom,cheek,smoothstep(.65,1,amount)*(1-smoothstep(0,5,q.y-rim)));
                float3 interior=lerp(col,underLid,smoothstep(-1.2,.4,q.y-rim));
                interior*=1-.09*amount*(1-smoothstep(edge,edge+3,d));
                interior=lerp(interior,col,smoothstep(0,5,q.y-lower));
                float seal=smoothstep(.62,.96,amount);
                interior=lerp(interior,cheek,seal*(1-smoothstep(1,5,q.y-lower)));
                float3 outColor=lerp(under,interior,smoothstep(edge-.7,edge+.7,d));
                return lerp(col,outColor,smoothstep(0,.22,amount));
            }
            float3 expression(float3 col,float2 p){
                float strength=_Expression.z;
                float2 q=turn(p-_Mouth.xy,0,_Mouth.w);
                float2 r=q/_Mouth.z;
                if(abs(strength)>.001&&abs(r.x)<1.8&&abs(r.y)<1.55){
                    // Raise the corners first. Preserve the artist's lip breaks and highlights.
                    float w=(1-smoothstep(.90,1.65,abs(r.x)))*(1-smoothstep(.34,1.35,abs(r.y)));
                    float bend=min(1.16,r.x*r.x);
                    float2 shift=float2(-q.x*.115,2.05*bend-.33)*strength;
                    if(_Pose.y==1&&strength<0){
                        // Large open smile: stop short of the chin contour when closing the lips.
                        float dy=q.y-3;
                        shift=float2(.075*q.x,.21*dy);
                        w=(1-smoothstep(.88,1.33,abs(r.x)))*(1-smoothstep(11,20,abs(dy)));
                    }
                    float2 source=p+turn(shift*w,0,-_Mouth.w);
                    col=lerp(col,sampleFace(source),smoothstep(0,.2,abs(strength)*w));
                }
                col=lid(col,p,_EyeL,_Expression.x,false);
                col=lid(col,p,_EyeR,_Expression.y,true);
                float2 dl=p-_EyeL.xy-float2(6,23),dr=p-_EyeR.xy-float2(10,24);
                float warm=(exp(-.0024*dot(dl,dl))+exp(-.0024*dot(dr,dr)))*_Expression.w;
                return col*lerp(1,float3(1,.936,.951),warm);
            }
            fixed4 frag(P i):SV_Target{
                float2 uv=float2(i.uv.x,1-i.uv.y);
                float2 p=pose(_Menu.x>.5?_Crop.xy+uv*_Crop.zw:uv*float2(1024,1536));
                fixed4 c=tex2D(_MainTex,sourceUV(p));
                if(abs(p.x-_Mouth.x)<120&&abs(p.y-_Mouth.y)<132)c.rgb=expression(c.rgb,p);
                c.rgb=lerp(c.rgb,_Flash.rgb,_Flash.a);
                return c*i.color;
            }
            ENDCG
        }
    }
}
