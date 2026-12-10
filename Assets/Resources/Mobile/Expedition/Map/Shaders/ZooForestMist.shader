Shader "Zoo/Forest Mist"
{
    Properties
    {
        _Dust("Ground Dust", Float) = 0
        _DustLimits("Dust X Limits", Vector) = (0,1,0,0)
        _MistWeight("Mist Weight", Float) = 1
        _HeightPhase("Height Phase", Float) = 0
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
            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; float2 ground:TEXCOORD1; float4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float2 ground:TEXCOORD1; float4 color:COLOR; };
            CBUFFER_START(UnityPerMaterial)
            float _Dust, _MistWeight, _HeightPhase;
            float4 _DustLimits;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS);
                output.uv=input.uv; output.ground=input.ground; output.color=input.color;
                return output;
            }
            float mistHash(float2 seed)
            {
                return frac(sin(dot(seed,float2(127.1,311.7)))*43758.5453);
            }
            float mistNoise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(mistHash(cell),mistHash(cell+float2(1,0)),f.x),
                            lerp(mistHash(cell+float2(0,1)),mistHash(cell+1),f.x),f.y);
            }
            half4 frag(Varyings input):SV_Target
            {
                float2 drift=input.ground*float2(.062,.15)+_HeightPhase-_Time.y*float2(.15,.055);
                // Bend and rotate the two noise fields so the drifting banks do not outline grid cells.
                drift += .48*sin(drift.yx*.83 + float2(1.7,4.1));
                float2 coarse=mul(float2x2(.8,-.6,.6,.8),drift);
                float2 detail=mul(float2x2(.6,.8,-.8,.6),drift)*2.2;
                float density=mistNoise(coarse)*.7+mistNoise(detail+7+_Time.y*float2(.04,-.02))*.3;
                float2 edge=min(input.uv,1-input.uv);
                float fade=smoothstep(0,.19,edge.x)*smoothstep(0,.018,edge.y);
                float fogAlpha=smoothstep(.43,.84,density)*fade*.18*_MistWeight;
                float sandStart=_DustLimits.y-14+sin(input.ground.y*.19)*1.7+sin(input.ground.y*.071)*2.3;
                float plainsFade=smoothstep(_DustLimits.x,_DustLimits.x+4,input.ground.x)
                    *(1-smoothstep(sandStart-4,sandStart,input.ground.x));
                float dustAlpha=smoothstep(.51,.84,density)*plainsFade*.17;
                return half4(lerp(float3(.68,.78,.70),float3(.76,.72,.62),_Dust),lerp(fogAlpha,dustAlpha,_Dust));
            }
            ENDHLSL
        }
    }
}
