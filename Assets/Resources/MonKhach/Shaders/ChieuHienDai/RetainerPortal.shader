Shader "Cultivation/UI/Retainer Portal"
{
    Properties
    {
        _Tint ("Linh khí", Color) = (.2,.9,.78,1)
        _Charge ("Charge", Range(0,1)) = 0
        _Reveal ("Reveal", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            float4 _ClipRect;
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            float4 _Tint;
            float _Charge, _Reveal;
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy; o.local=v.vertex.xy;
                return o;
            }
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float mistNoise(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),
                            lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }
            fixed4 frag(Varyings input):SV_Target
            {
                float2 p=input.uv*2-1;
                float r=length(p), t=_Time.y, age=_Charge;
                float pulse=smoothstep(0,1,age);
                float theta=(1-r)*2.6+.15*sin(t*.7)+pulse*.42*sin(age*8-r*6);
                float sn,cs; sincos(theta,sn,cs);
                float2 flow=float2(cs*p.x-sn*p.y,sn*p.x+cs*p.y);
                float cloud=mistNoise(flow*2.8+float2(.13*t,-.17*t));
                cloud=.7*cloud+.3*mistNoise(flow*6+cloud-float2(.1*t,.06*t));
                float silk=pow(saturate(1-abs(cloud-.52)*6),4);
                float crest=pulse*pow(saturate(1-abs(frac(r*2.7-age*2.8)-.5)*2),7);
                float halo=exp(-28*abs(r-.93));
                float light=.32*cloud+.70*silk+halo*.7+crest*1.4;
                float3 color=lerp(float3(.014,.048,.072),_Tint.rgb,saturate(light));
                color+=float3(.52,.49,.35)*(crest+halo*.24);
                if (_Charge > 0 || _Reveal >= 0)
                {
                    float angle=atan2(p.y,p.x+.00001);
                    // Fine spiral filaments coil inward while the gate is charging.
                    float strands=pow(saturate(.5+.5*cos(angle*7+r*15+t*5)),16);
                    float envelope=smoothstep(.04,.30,r)*(1-smoothstep(.76,.99,r));
                    float sigil=exp(-125*abs(r-(.86-.13*pulse)));
                    float marks=pow(saturate(.5+.5*cos(angle*32-t*2)),6);
                    color+=pulse*(_Tint.rgb*strands*envelope+.75*float3(1,.80,.46)*sigil*(.3+marks));
                    if (_Reveal>=0)
                    {
                        float u=saturate(_Reveal);
                        float wave=exp(-32*abs(r-(.03+1.15*u)));
                        float echo=exp(-55*abs(r-(1.12*u-.18)));
                        float sparks=pow(saturate(.5+.5*cos(angle*23+sin(angle*13))),14);
                        float rays=sparks*exp(-6*abs(r-u*.95));
                        float glow=exp(-r*4-7*u);
                        color+=(1-smoothstep(.64,1,u))*(float3(1,.84,.54)*(wave+.4*echo+glow)+_Tint.rgb*rays);
                    }
                }
                // The dark membrane is opaque beneath all animated wisps and cast waves.
                float mask=1-smoothstep(.93,1,r);
                #ifdef UNITY_UI_CLIP_RECT
                mask*=UnityGet2DClipping(input.local,_ClipRect);
                #endif
                return fixed4(color,mask);
            }
            ENDCG
        }
    }
}
