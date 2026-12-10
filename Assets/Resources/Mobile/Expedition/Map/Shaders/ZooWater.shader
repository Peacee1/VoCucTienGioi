Shader "Zoo/Water Surface"
{
    Properties
    {
        _RiverFlow("River Flow", Float) = 0
        _ShoreWaves("Shore Waves", Float) = 0
        _CoastX("Coast X", Float) = 0
        _RiverMouthY("River Mouth Y", Float) = 0
        _LakeHighlight("Lake Ripple Highlight", Vector) = (.06,.13,.14,0)
        _WaveStrength("Wave Strength", Float) = 1
    }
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

            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; float2 flow : TEXCOORD0; float2 ground : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 ground : TEXCOORD0; float2 flow : TEXCOORD1; };

            CBUFFER_START(UnityPerMaterial)
            float _RiverFlow, _ShoreWaves, _CoastX, _RiverMouthY;
            float4 _LakeHighlight;
            float _WaveStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS);
                output.color=input.color;
                output.ground=input.ground;
                output.flow=input.flow;
                return output;
            }

            float waterHash(float2 seedPosition)
            {
                return frac(sin(dot(seedPosition,float2(127.1,311.7)))*43758.5453);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p=input.ground;
                float t=_Time.y;
                float wave=sin(dot(p,float2(.7,1.8))-t*.7)*.018
                           +sin(dot(p,float2(1.4,-.6))+t*.51)*.012;
                float2 cell=floor(p/8);
                float rippleClock=t+waterHash(cell)*9;
                float age=fmod(rippleClock,9);
                float cycle=floor(rippleClock/9);
                float2 center=cell*8+2+4*float2(waterHash(cell+cycle),waterHash(cell.yx+cycle+19));
                float distanceToRing=abs(length(p-center)-age*.68);
                float ripple=(1-smoothstep(.035,.16,distanceToRing))
                            *smoothstep(0,.28,age)*(1-smoothstep(1.4,2.7,age));
                // Positive phase over time moves streaks toward decreasing X, into the forest.
                float across=input.flow.y;
                float along=input.flow.x+t*2.0;
                float lane=sin(across*16.0+sin(along*.24)*.8);
                float pulse=sin(along*1.06+floor(across*5.0)*2.13);
                float current=smoothstep(.78,.99,lane)*smoothstep(.32,.96,pulse)
                              *(1-smoothstep(.72,1,abs(across)));
                float3 highlights=lerp(_LakeHighlight.rgb*ripple,float3(.12,.22,.23)*current,_RiverFlow);
                float depth=max(0,p.x-_CoastX);
                float mouth=smoothstep(5.6,10.0,abs(p.y-_RiverMouthY));
                float shore=_ShoreWaves*mouth;
                float3 water=input.color.rgb+wave*_WaveStrength+highlights;
                float3 shallows=lerp(float3(.89,.80,.55),float3(.36,.69,.64),smoothstep(0,1.35,depth));
                water=lerp(water,shallows,shore*(1-smoothstep(.65,3.5,depth)));
                float phase=frac((depth+t*.95+sin(p.y*.22)*.31)/2.7);
                float crest=smoothstep(.76,.91,phase)*(1-smoothstep(.91,1,phase));
                float foam=crest*smoothstep(.08,.45,depth)*(1-smoothstep(2.5,5.2,depth));
                foam*=.5+.5*sin(p.y*.43+sin(p.y*.14));
                water=lerp(water,float3(.86,.95,.90),foam*shore*.62);
                return half4(water,input.color.a);
            }
            ENDHLSL
        }
    }
}
