Shader "TuTien/Mobile/Expedition/GiaoLongInkTrail"
{
    Properties
    {
        _MainTex ("Ink Brush Alpha", 2D) = "white" {}
        _Color ("Energy Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
            "RenderPipeline"="UniversalPipeline"
        }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                // Use a band of bristle grain across the moving ribbon. Its mesh supplies the silhouette.
                float2 grainUV = float2(lerp(.20, .78, i.uv.y), lerp(.44, .56, i.uv.x));
                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, grainUV);
                half4 result = ink * i.color;
                result.rgb *= lerp(.82, 1.12, ink.a);
                return result;
            }
            ENDHLSL
        }
    }
    Fallback "Unlit/Transparent"
}
