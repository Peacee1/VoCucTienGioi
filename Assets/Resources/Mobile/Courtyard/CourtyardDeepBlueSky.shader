Shader "TuTienOnline/Mobile/CourtyardDeepBlueSky"
{
    Properties
    {
        _ZenithColor ("Deep blue zenith", Color) = (0.018, 0.065, 0.24, 1)
        _MidColor ("Azure sky", Color) = (0.08, 0.36, 0.72, 1)
        _HorizonColor ("Soft bright horizon", Color) = (0.57, 0.79, 0.96, 1)
        _Exposure ("Exposure", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half4 _ZenithColor;
            half4 _MidColor;
            half4 _HorizonColor;
            half _Exposure;

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half height = saturate(normalize(i.direction).y);
                half3 color = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0h, 0.42h, height));
                color = lerp(color, _ZenithColor.rgb, smoothstep(0.18h, 1.0h, height));
                return half4(color * _Exposure, 1.0h);
            }
            ENDCG
        }
    }
    Fallback Off
}
