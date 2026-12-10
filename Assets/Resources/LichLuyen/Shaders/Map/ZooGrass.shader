Shader "Zoo/Raised Grass"
{
    Properties { _Wind("Wind", Range(0,0.15))=.045 _Gust("Gust Strength", Range(0,1))=0 }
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
            struct Attributes { float3 positionOS:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION;float4 color:COLOR;float tip:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
            float _Wind, _Gust;
            CBUFFER_END
            float _ZooCameraTilt;
            Varyings vert(Attributes v)
            {
                Varyings o;float3 world=TransformObjectToWorld(v.positionOS);
                float tip = saturate(v.uv.y);
                float bend = tip * tip;
                float breeze = sin(_Time.y * 1.65 + world.x * 1.1 + world.y * 1.7) * _Wind;
                // A gust front travels through each patch in world space.
                float front = frac((_Time.y - dot(world.xy, float2(.11,.07))) / 11.0);
                float gust = smoothstep(.06,.18,front) * (1 - smoothstep(.21,.43,front));
                gust *= _Gust * smoothstep(-.4,.7,sin(world.y * .15 - world.x * .09));
                world.x += (breeze + gust * .78) * bend;
                world.y -= gust * .42 * bend;
                world.z -= sin(_ZooCameraTilt) * tip * .55;
                o.positionCS=TransformWorldToHClip(world);o.color=v.color;o.tip=v.uv.y;return o;
            }
            half4 frag(Varyings i):SV_Target {return half4(i.color.rgb*lerp(.65,1.2,i.tip),1);}
            ENDHLSL
        }
    }
}
