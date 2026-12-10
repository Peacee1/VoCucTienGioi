Shader "Cultivation/UI/Spirit Beast Lake"
{
    Properties { [PerRendererData] _MainTex ("Mountain skyline", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float x = .5 + (uv.x - .5) * min(1.0, aspect / .75);
                float horizon = .715;
                float height = (uv.y - horizon) / (1.0 - horizon);
                const float shore = .504;
                float skySpan = min(.49, (1.0 - horizon) * max(.75 / aspect, 1.0));
                if (height >= 0)
                    return fixed4(tex2D(_MainTex, float2(x, shore + height * skySpan)).rgb, 1);

                float depth = saturate((horizon - uv.y) / horizon);
                float time = _Time.y;
                float phase = 28.0 * log(1.0 + 11.0 * depth);
                float swell = sin(phase - time * .83 + 1.6 * sin(x * 18.0 + time * .27));
                float ripple = sin(phase * 2.7 + x * 12.0 + time * 1.24 + swell * 1.6);
                float crossWave = sin(phase * 1.67 - x * 31 + time * .65 + ripple);
                float2 reflectionUV = float2(saturate(x + (.002 + .02 * depth) * (swell + .4 * crossWave)),
                    shore + saturate(depth * 1.9 + .034 * ripple * depth) * .31);
                float3 reflection = tex2D(_MainTex, reflectionUV).rgb;
                float3 water = lerp(float3(.17,.52,.53), float3(.028,.225,.26), smoothstep(0,1,depth));
                water = lerp(water, reflection, .68 * exp(-3.8 * depth));
                float sunPath = exp(-abs(x - .53) * (15.0 - 7.0 * depth));
                float crest = smoothstep(.57,.98, .55 * swell + .45 * ripple);
                float glint = smoothstep(.62,.96, .55 * ripple + .45 * crossWave);
                water += (.045 + .28 * sunPath) * crest * float3(.78,1,.88);
                water += glint * (.035 + .42 * sunPath) * float3(1,.98,.78);
                water *= 1.0 - .34 * smoothstep(.24,.92,depth);
                return fixed4(water,1);
            }
            ENDCG
        }
    }
}
