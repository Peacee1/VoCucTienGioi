Shader "Zoo/Isometric Ground"
{
    Properties { _Surface("Grass 0 / paving 1", Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS:POSITION; float4 color:COLOR; float2 ground:TEXCOORD1; };
            struct Varyings { float4 positionCS:SV_POSITION; float4 color:COLOR; float2 ground:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
            float _Surface;
            CBUFFER_END
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS);o.color=v.color;o.ground=v.ground;return o;}
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.ground;
                float grain=noise(p*85);
                if(_Surface>.5)
                {
                    // Running bond: every other row shifts by half a brick.
                    float row=floor(p.y/.28);float2 tile=float2(p.x/.56+fmod(abs(row),2)*.5,p.y/.28);
                    float2 f=frac(tile);float edge=min(min(f.x,1-f.x)*.56,min(f.y,1-f.y)*.28);
                    float mortar=1-smoothstep(.009,.018,edge);
                    float variation=hash(floor(tile));
                    float3 brick=lerp(float3(.48,.43,.35),float3(.72,.65,.53),variation);
                    brick+=(grain-.5)*.07;
                    float bevel=smoothstep(.012,.032,edge);brick*=lerp(.78,1,bevel);
                    return half4(lerp(brick,float3(.28,.29,.25),mortar),1);
                }
                // Broad calm color patches; no high frequency grass noise.
                float patches=smoothstep(.2,.8,noise(p*.32));
                float3 grass=lerp(float3(.43,.63,.28),float3(.62,.77,.40),patches);
                float soil=smoothstep(.69,.84,noise(p*.24+float2(13,7)));
                grass=lerp(grass,float3(.72,.61,.42),soil*.7);
                return half4(grass,1);
            }
            ENDHLSL
        }
    }
}
