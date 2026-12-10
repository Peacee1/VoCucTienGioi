Shader "TuTienOnline/Mobile/CourtyardGrassWind"
{
    Properties
    {
        _MainTex ("Grass tuft", 2D) = "white" {}
        _SpriteRect ("Sprite UV rectangle", Vector) = (0, 0, 1, 1)
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _WindStrength ("Tip bend in world units", Range(0, 0.5)) = 0.14
        _WindSpeed ("Wind speed", Range(0, 3)) = 1.1
        _WindDirection ("World wind direction", Vector) = (1, 0, 0.35, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _SpriteRect;
            fixed4 _Color;
            float _WindStrength;
            float _WindSpeed;
            float4 _WindDirection;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                // Identical on every vertex of a tuft: root XZ and random phase in radians.
                float4 rootPhase : TEXCOORD1;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float2 root = v.rootPhase.xy;
                float phase = v.rootPhase.z;
                float time = _Time.y * _WindSpeed;
                float spatial = dot(root, float2(0.17, 0.13));
                float gust = 0.75 + 0.25 * sin(time * 0.65 + dot(root, float2(0.09, 0.07)));
                float sway = 0.82 * sin(time * 3.0 + phase + spatial) * gust
                           + 0.18 * sin(time * 1.1 + phase * 0.7 + spatial * 0.6);
                float height = saturate(v.uv.y);
                float2 wind = normalize(_WindDirection.xz + float2(0.00001, 0));
                world.xz += wind * (_WindStrength * sway * height * height);
                o.position = UnityWorldToClipPos(world);
                float2 spriteUv = v.uv * _SpriteRect.zw + _SpriteRect.xy;
                o.uv = TRANSFORM_TEX(spriteUv, _MainTex);
                o.color = v.color * _Color;
                o.color.rgb *= 1.0 + 0.025 * sin(time * 0.8 + phase + spatial);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * i.color;
            }
            ENDCG
        }
    }
    Fallback Off
}
