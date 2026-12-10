Shader "TuTien/Mobile/Fishing Lake"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI texture", 2D) = "white" {}
        _Shore ("Reflected mountains", 2D) = "white" {}
        _Bed ("Submerged sand", 2D) = "gray" {}
        _Deep ("Distant water", Color) = (.16,.51,.52,1)
        _Shallow ("Shallow water", Color) = (.18,.67,.58,1)
        _Wave ("Wave strength", Range(0,2)) = 1
        _Speed ("Wind speed", Range(0,2)) = .8
        _Horizon ("Waterline in art", Range(.45,.85)) = .70
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ POND_RIPPLES
            #include "UnityCG.cginc"
            struct V {float4 pos:POSITION; float2 uv:TEXCOORD0;};
            struct F {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            F vert(V v){F o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;return o;}
            sampler2D _Shore, _Bed;
            float4 _Deep, _Shallow;
            float4 _Impacts[8];
            float _Wave, _Speed, _Horizon;
            half4 frag(F i):SV_Target
            {
                float2 uv=i.uv;
                float depth=saturate(1-uv.y);
                float t=_Time.y*_Speed;
                float y=log(1+9*depth);
                float phase=y*46+sin(uv.x*18+y*2+t*.33)*1.5;
                float w1=sin(phase-t*1.5+uv.x*10);
                float w2=sin(y*77+uv.x*31+t*1.25+1.4*sin(uv.x*12-t*.33));
                float2 bend=float2(w2*.003+w1*.002,w1*.018+w2*.008)*_Wave*smoothstep(0,.07,depth);
                float highlight=0;
                #if defined(POND_RIPPLES)
                [unroll] for(int j=0;j<8;j++)
                {
                    float4 hit=_Impacts[j];
                    float2 delta=(uv-hit.xy)*float2(1,2.6);
                    float range=length(delta);
                    float radius=(.006+.085*sqrt(saturate(hit.z)))*hit.w;
                    float band=(range-radius)/(.002+hit.w*.0025);
                    float wave=exp2(-band*band)*hit.w*(1-saturate(hit.z));
                    highlight+=wave;
                    bend+=delta/max(.002,range)*wave*.016;
                }
                #endif
                float reflectY=saturate(depth*_Horizon/(1-_Horizon)+bend.y);
                half3 sky=tex2D(_Shore,float2(saturate(uv.x+bend.x),reflectY)).rgb;
                float2 bedUV=float2(uv.x*1.9,depth*1.6)+bend*.75;
                half3 sand=tex2D(_Bed,bedUV).rgb;
                half3 water=lerp(_Deep.rgb,_Shallow.rgb,depth);
                water*=lerp(1, .50+dot(sand,half3(.28,.55,.17)),smoothstep(.38,1,depth)*.82);
                half fresnel=.64*exp(-depth*6)+.025;
                water=lerp(water,sky,fresnel);
                float2 q=float2(uv.x*36,depth*43);
                q+=float2(sin(q.y*.43+t*.28),sin(q.x*.34-t*.22))*1.6;
                float net=abs(sin(q.x+sin(q.y+t*.33))+sin(q.y+sin(q.x*.7-t*.34)));
                float caustic=1-smoothstep(.018,.115,net);
                water+=half3(.10,.12,.06)*caustic*smoothstep(.4,.96,depth)*(.5+.5*w2);
                float crest=smoothstep(.75,.99,w1*.65+w2*.35);
                water+=half3(.095,.11,.085)*crest*(.25+.75*exp(-depth*3))*_Wave;
                return half4(water + half3(.30,.40,.38)*highlight,1);
            }
            ENDCG
        }
    }
}
