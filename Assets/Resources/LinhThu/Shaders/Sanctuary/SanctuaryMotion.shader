Shader "Cultivation/UI/Sanctuary Motion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Scene layer", 2D) = "white" {}
        [KeywordEnum(Lake, Bamboo, Reeds)] _Layer ("Layer", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _LAYER_LAKE _LAYER_BAMBOO _LAYER_REEDS
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                #if defined(_LAYER_BAMBOO)
                    float tip = saturate((uv.x + 1.0 - uv.y) * .5);
                    float wind = sin(t * 1.3 - tip * 3) + .32 * sin(t * 2.3 + uv.y * 7);
                    uv += float2(.012, .009) * wind * tip * tip;
                #elif defined(_LAYER_REEDS)
                    float tips = (1 - smoothstep(.04,.21,uv.x)) * smoothstep(.48,.91,uv.y);
                    uv.x += .0035 * tips * sin(t * 1.3 + uv.y * 4);
                #else
                    float water = 1 - smoothstep(.44,.494,uv.y);
                    float nearWater = saturate((.495 - uv.y) * 2.1);
                    float wave = sin(uv.y * 118 + t * 1.45 + uv.x * 8);
                    uv.x += water * (.001 + .004 * nearWater) * wave;
                    uv.y += water * (.0007 + .0021 * nearWater) * sin(uv.x * 21 + uv.y * 78 - t);
                #endif
                fixed4 c = tex2D(_MainTex, saturate(uv)) * i.color;
                #if defined(_LAYER_LAKE)
                    c.rgb += water * .022 * pow(saturate(wave), 6.0) * float3(.5,.95,1);
                #else
                    c.a *= step(0,min(min(uv.x,uv.y),min(1-uv.x,1-uv.y)));
                #endif
                return c;
            }
            ENDCG
        }
    }
}
