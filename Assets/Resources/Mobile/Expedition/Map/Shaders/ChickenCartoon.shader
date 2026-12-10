Shader "Zoo/Chicken Cartoon"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _LeafWind ("Leaf Wind", Float) = 0
        _CartoonStrength ("Cartoon Strength", Range(0,1)) = 1
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties. They're here so that materials using this shader can gracefully fallback to the legacy sprite shader.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
          
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _CartoonStrength, _LeafWind;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                float2 root = TransformObjectToWorld(float3(0,0,0)).xy;
                float sway = sin(_Time.y * 1.4 + dot(root,float2(.17,.09)));
                input.positionOS.x += sway * _LeafWind * smoothstep(.25,1,input.uv.y);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 pixel = CommonUnlitFragment(input, input.color);
                half3 rgb = pixel.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToSRGB(rgb);
                #endif

                half lightness = dot(rgb, half3(.299, .587, .114));
                half shade = lerp(.80h, .93h, smoothstep(.49h, .56h, lightness));
                shade = lerp(shade, 1.01h, smoothstep(.71h, .78h, lightness));
                half cream = smoothstep(.26h, .54h, lightness) * (1 - smoothstep(.16h, .37h, rgb.r - rgb.b));
                rgb = lerp(rgb, half3(1, .91h, .73h) * shade, cream * .76h);
                half accent = smoothstep(.22h, .46h, rgb.r - rgb.b);
                rgb = lerp(rgb, saturate(rgb + (rgb - lightness) * .16h), accent);
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = SRGBToLinear(rgb);
                #endif
                return half4(lerp(pixel.rgb, rgb, _CartoonStrength), pixel.a);
            }
            ENDHLSL
        }
    }
}
