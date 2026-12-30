Shader "RainPost/EnemyStrike"
{
    Properties { [PerRendererData] _MainTex ("White", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            float4 _Eyes;
            float4 _Strike; // seconds, style, shield strength, HP loss
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=float2(v.uv.x,1-v.uv.y)*float2(1600,900);
                return o;
            }
            float glow(float d,float w) { return exp2(-abs(d)/w); }
            float ring(float r,float radius) { return glow(r-radius,1.4)+.24*glow(r-radius,9); }
            float hash(float x) { return frac(sin(x*43.12)*4832.37); }
            float2 rotatePoint(float2 p,float a)
            {
                float c=cos(a),s=sin(a);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            float angleOf(float2 p) { return atan2(p.y,p.x+.0001); }
            float3 tide(float2 p,float t,float launch)
            {
                // Sweeping crescent with a turbulent inner wake.
                float2 c=lerp(float2(1082,340),float2(800,672),launch);
                float2 q=rotatePoint(p-c,lerp(.9,-.32,launch));
                float width=90+455*launch;
                float u=q.x/width;
                float d=q.y+u*u*width*.42;
                float taper=saturate(1-u*u);
                float front=glow(d,2.7)+.32*glow(d,22);
                float foam=sin(u*32-t*37)+sin(u*73+t*21);
                float trail=glow(d+18+foam*4,2)+.46*glow(d+36+foam*7,3);
                float3 rgb=float3(.12,.76,1)*(front+trail*.56)+glow(d,6)*float3(.9,.96,1);
                rgb+=float3(.08,.36,.73)*glow(d+16,20);
                return rgb*taper+float3(.95,.37,.06)*glow(d-11,2)*taper;
            }
            float3 rail(float2 p,float t)
            {
                float2 q=p-float2(800,672);
                float r=length(q);
                float a=angleOf(q)+t*4;
                float lock=ring(r,158-82*smoothstep(.12,.54,t))*step(.18,abs(sin(2*a)));
                lock+=ring(r,94)*step(.90,cos(12*a));
                float2 lines=abs(q);
                lock+=glow(min(lines.x,lines.y),1)*step(54,r)*step(r,133);
                float3 rgb=float3(1,.08,.045)*lock;
                float2 eye=p.x<800?_Eyes.xy:_Eyes.zw;
                float h=saturate((p.y-eye.y)/(672-eye.y));
                float s=abs(p.x-lerp(eye.x,800,h));
                float beam=smoothstep(.48,.58,t);
                float lengthGate=step(eye.y,p.y)*step(p.y,672);
                float flicker=.82+.18*cos(t*104);
                rgb+=lengthGate*flicker*(float3(1,.025,.014)*(glow(s,1+6*beam)+beam*.53*glow(s,23))
                    +float3(.9,.88,1)*glow(s,2)*beam);
                float y=p.y-lerp(218,474,frac(t*2.8));
                return rgb+float3(1,.08,.045)*glow(y,2)*saturate(1-abs(p.x-800)/210);
            }
            float3 seal(float2 p,float t,float launch,float3 tint)
            {
                float2 q=p-float2(800,548+launch*124);
                q.y*=1.34;
                float r=length(q);
                float a=angleOf(q);
                float R=lerp(260,282,smoothstep(0,.46,t))-208*launch;
                float outer=ring(r,R)+.6*ring(r,R-8)+ring(r,R-34)*.76;
                float ticks=step(.74,cos(64*(a+.43*t)))*step(R-29,r)*step(r,R-14);
                float star=ring(r,R*(.77+.15*cos(6*a+t*6)))*.52;
                float rays=pow(saturate(cos(8*a-2*t)),42)*glow(r-R,29);
                return tint*(outer+.77*ticks+star+rays*1.6+.18*glow(r-R,49));
            }
            float3 signatureFx(float2 p,float t,float u,float style) {
                float2 q=p-float2(800,lerp(478,672,u));
                float r=length(q),a=angleOf(q),R=lerp(205,41,u);
                float2 v=rotatePoint(q,t*2.3);
                float2 d=abs(q);
                float3 amber=float3(1,.48,.08), ice=float3(.12,.8,1);
                if(style<4.5){ // crushed metal: interlocking gear teeth
                    float gear=R+18*step(0,cos(14*(a+2*t)));
                    return amber*(ring(r,gear)+ring(r,R-46)+glow(r-R+23,18)*step(.78,cos(7*(a+2*t))));
                }
                if(style<5.5){ // paper wings
                    float wing=glow(q.y+d.x*.58,3)+.4*glow(q.y+d.x*.58,17)+glow(q.y+d.x*.36+54,2);
                    return float3(1,.07,.19)*wing*saturate(1-d.x/440);
                }
                if(style<6.5){ // three looping delivery paths
                    return float3(.08,1,.52)*(ring(length(v*float2(.64,1.6)),R)+ring(length(v*float2(1.6,.64)),R));
                }
                if(style<7.5){ // closing eye
                    float lid=R*.56*(1-q.x*q.x/(R*R*2));
                    return float3(.68,.12,1)*(glow(d.y-lid,3)+ring(r,.4*R)+glow(length(q*float2(3,1)),R*.13));
                }
                if(style<8.5){ // knight's crossing lances
                    float lance=glow(d.x-.68*d.y,3)+.4*glow(d.x-.68*d.y,18);
                    return amber*lance*saturate(1-r/345);
                }
                if(style<9.5||abs(style-14)<.25){ // umbrella ribs and downpour
                    float rain=glow(abs(frac((p.x+p.y*.22)/49)-.5),.03)*pow(frac(p.y/220-t*4+hash(floor((p.x+p.y*.22)/49))),5);
                    float arc=ring(r,R)*step(q.y,0)+step(q.y,0)*step(r,R)*glow(sin(a*8),.04);
                    return (style>13?float3(1,.03,.09):ice)*(arc+rain*(style>13?2:1)+glow(d.x,3)*step(0,q.y)*step(q.y,R));
                }
                if(style<10.5){ // paired mirrored shards
                    float2 shard=float2(d.x-R,d.y);
                    return ice*(ring(abs(shard.x)*2+shard.y,R)+.42*glow(shard.x+q.y*.33,8)*step(d.y,R));
                }
                if(style<11.5){ // folding crate
                    float box=max(abs(v.x),abs(v.y));
                    return amber*(ring(box,R*.76)+ring(box,R)+glow(abs(v.x)-abs(v.y),2)*step(box,R));
                }
                if(style<12.5){ // concentric bell waves
                    float waves=ring(r,R)+ring(r,R*.68)+ring(r,R+frac(t*3)*160)*(1-frac(t*3));
                    return float3(1,.81,.2)*(waves+glow(v.x,2)*step(0,v.y)*step(v.y,R));
                }
                // postmaster: a clock seal fractures into chains in the second phase
                float ticks=step(.84,cos(12*a))*step(R-32,r)*step(r,R);
                float dial=ring(r,R)+ring(r,R+12)+ticks+glow(v.y,2)*step(0,v.x)*step(r,R);
                if(style<14)return ice*dial+amber*ring(r,R*.64);
                float2 chain=rotatePoint(q,.78);
                float links=ring(length(float2(frac(chain.x/42)*42-21,chain.y*1.9)),24)+ring(length(float2(frac(chain.y/42)*42-21,chain.x*1.9)),24);
                return float3(1,.08,.02)*(links+dial*step(.12,frac(a*2+t)))+amber*glow(r,47);
            }
            fixed4 frag(Pixel i):SV_Target
            {
                float2 p=i.uv;
                float t=_Strike.x;
                float phase=_Strike.y;
                float launch=smoothstep(.39,.72,t);
                float3 tint=phase<.5?float3(.11,.77,1):phase<1.5?float3(1,.08,.035):
                            phase<2.5?float3(.63,.23,1):float3(1,.08,.19);
                float3 col=0;
                if(t<.86)
                {
                    if(phase<.5)col=tide(p,t,launch);
                    else if(phase<1.5)col=rail(p,t);
                    else if(phase<3.5)col=seal(p,t,launch,tint);
                    else col=signatureFx(p,t,launch,phase);
                    col*=smoothstep(0,.26,t)*(1-smoothstep(.71,.86,t));
                }

                float2 q=p-float2(800,672);
                float r=length(q);
                float a=angleOf(q);
                float age=t-.72;
                if(_Strike.z>0)
                {
                    float h=max(abs(q.x)*.866025+abs(q.y)*.5,abs(q.y));
                    float radius=114+18*smoothstep(.49,.68,t);
                    float shield=ring(h,radius)+.48*ring(h,radius-12)+.15*step(h,radius);
                    col+=float3(.09,.71,1)*shield*smoothstep(.46,.67,t)*(1-smoothstep(.73,.94,t));
                }
                if(age>0)
                {
                    float life=saturate(1-age/.39);
                    float radius=18+260*(1-life*life);
                    float3 impact=_Strike.w>0?float3(1,.25,.08):float3(.06,.76,1);
                    float spikes=hash(floor(a*47));
                    float streaks=pow(spikes,6)*glow(r-radius*(.4+spikes),55);
                    col+=impact*life*(ring(r,radius)+streaks+glow(r,93));
                    col+=float3(1,.88,.73)*glow(r,64)*life*life;
                }
                return fixed4(col,0);
            }
            ENDCG
        }
    }
}
