Shader "TuTien/Expedition/Lac Tran Ground"
{
    Properties
    {
        _Forest("Forest", 2D) = "white" {}
        _Trail("Trail and scree", 2D) = "white" {}
        _Grass("Meadow", 2D) = "white" {}
        _Paving("Ruins", 2D) = "white" {}
        _Scree("Slate scree", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Forest);
            TEXTURE2D(_Trail); SAMPLER(sampler_Trail);
            TEXTURE2D(_Grass);
            TEXTURE2D(_Paving); SAMPLER(sampler_Paving);
            TEXTURE2D(_Scree);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 ground : TEXCOORD1;
                half4 weights : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 ground : TEXCOORD0;
                half4 weights : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.ground = input.ground;
                output.weights = input.weights;
                return output;
            }

            float GroundNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float4 seeds = dot(cell, float2(127, 311)) + float4(0, 127, 311, 438);
                float4 values = frac(sin(seeds) * 43758.5453);
                return lerp(lerp(values.x, values.y, f.x), lerp(values.z, values.w, f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.ground;
                float2 organicUV = mul(float2x2(.92, -.39, .39, .92), p);
                organicUV += float2(sin(p.y * .23), sin(p.x * .25 + p.y * .11)) * 1.9;
                half3 forest = SAMPLE_TEXTURE2D(_Forest, sampler_Trail, organicUV * .09 + .17).rgb;
                float2 trailUV = mul(float2x2(.87, -.5, .5, .87), p) * .084;
                trailUV += float2(sin(p.y * .29 + p.x * .11), sin(p.x * .25 - p.y * .17)) * .23;
                half3 trail = SAMPLE_TEXTURE2D(_Trail, sampler_Trail, trailUV + float2(.17, .31)).rgb * half3(.92, .99, 1.08);
                half3 grassSample = SAMPLE_TEXTURE2D(_Grass, sampler_Trail, organicUV * .102 + .43).rgb;
                half3 darkGrass = lerp(forest * half3(.86, .94, .86), grassSample, .14);
                half3 grass = lerp(forest, grassSample * half3(.94, .98, .89), .79);
                half3 stone = SAMPLE_TEXTURE2D(_Paving, sampler_Paving, p * .085).rgb;
                half3 scree = SAMPLE_TEXTURE2D(_Scree, sampler_Trail, organicUV * .087 + .28).rgb;
                half4 w = input.weights;
                half forestWeight = max(0, 1 - dot(w, half4(1, 1, 1, 1)));
                half3 color = darkGrass * forestWeight + trail * w.r + grass * w.g + scree * w.b + stone * w.a;
                float patches = .77 * GroundNoise(p * .044) + .23 * GroundNoise(p * .14 + 17);
                half bareGround = smoothstep(.60, .82, patches) * (forestWeight + w.g);
                color = lerp(color, trail * half3(.80, .75, .64), bareGround * .86);
                half variation = .96 + .035 * sin(dot(p, float2(.22, .10))) * sin(dot(p, float2(-.09, .18)));
                return half4(color * variation, 1);
            }
            ENDHLSL
        }
    }
}
