Shader "TuTien/Mobile/Huyen Tinh/Cave Currents"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Intensity ("Intensity", Range(0,1)) = .8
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
            #include "UnityCG.cginc"
            struct Vertex { float4 position:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Pixel { float4 position:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            half _Intensity;
            int _MobileGraphicsConfigured, _MobileGraphicsQuality;

            Pixel vert(Vertex v)
            {
                Pixel o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float2 scatter(float n)
            {
                return frac(sin(float2(n * 13.31 + 8.7, n * 7.79 + 9.4)) * float2(4371.13, 2354.23));
            }

            fixed4 frag(Pixel i):SV_Target
            {
                float aspect = _ScreenParams.x / max(1, _ScreenParams.y);
                float2 p = float2((i.uv.x - .5) * aspect, i.uv.y);
                float time = _Time.y;
                int count = _MobileGraphicsConfigured == 0 ? 5 : 3 + _MobileGraphicsQuality * 2;
                half3 light = 0;
                half opacity = 0;
                [loop] for (int n = 0; n < count; n++)
                {
                    float clock = time * (.14 + .024 * n) + n * .271;
                    float age = frac(clock);
                    float seed = floor(clock) * 17.19 + n * 61.73;
                    float2 birth = scatter(seed);
                    float2 aim = scatter(seed + 19.3);
                    float angle = aim.x * 6.283185;
                    float2 forward = float2(cos(angle), sin(angle));
                    float2 side = float2(-forward.y, forward.x);
                    float2 start = float2((birth.x - .5) * aspect, birth.y);
                    float path = .23 + aim.y * .35;
                    float travel = age + .48 * age * (1 - age);
                    float2 delta = p - start;
                    float progress = dot(delta, forward) / path + .25;
                    float lag = (travel - progress) * path;
                    float tail = .115 + .105 * aim.y;
                    if (lag < -.048 || lag > tail + .018) continue;

                    // Each cross-section follows the same curved path the head travelled.
                    float bend = lerp(.033, .087, birth.y);
                    float sweep = progress * (6.1 + aim.y * 3.3) + n;
                    float warp = sin(sweep) * bend
                        + sin(progress * 13.8 + seed * .37) * bend * .27;
                    float across = dot(delta, side) - warp;
                    float trailing = saturate(lag / tail);
                    float width = lerp(.008, .024, trailing)
                        * (.92 + .17 * sin(progress * 17 - time * 1.2 + seed));
                    if (abs(across) > width * 3.5) continue;

                    half headFade = smoothstep(-.048, .018, lag);
                    half tailFade = 1 - smoothstep(.09, 1, trailing);
                    half life = smoothstep(0, .23, age) * (1 - smoothstep(.62, 1, age));
                    float center = across / width;
                    float eddy = center - .46 * sin(progress * 24 - time * 1.4 + n);
                    half ribbon = exp2(-.77 * center * center) * .33
                        + exp2(-2.4 * eddy * eddy) * .24;
                    half alpha = ribbon * headFade * tailFade * life;
                    half3 tint = lerp(half3(.24, .83, 1), half3(.52, 1, .75), birth.x);
                    light += tint * alpha;
                    opacity += alpha;
                }
                half centerVeil = lerp(.5, 1, smoothstep(.15, .47, abs(i.uv.x - .5)));
                half border = smoothstep(0,.058,i.uv.x) * smoothstep(0,.058,1-i.uv.x)
                    * smoothstep(0,.047,i.uv.y) * smoothstep(0,.047,1-i.uv.y);
                return half4(light / max(opacity,.001) * i.color.rgb,
                    saturate(opacity * _Intensity * centerVeil * border) * i.color.a);
            }
            ENDCG
        }
    }
}
