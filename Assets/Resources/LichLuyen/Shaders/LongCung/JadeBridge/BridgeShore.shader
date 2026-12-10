Shader "TuTien/Mobile/LongCung/BridgeShore" {
    Properties { [PerRendererData] _MainTex ("Paving", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v) {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            sampler2D _MainTex;
            fixed4 frag(Varyings i) : SV_Target {
                float2 uv = i.uv;
                // Continue the last paving tile at its existing texel density.
                fixed4 stone = tex2D(_MainTex, float2(uv.x, 1.0 - uv.y * (7.0 / 21.025)));
                float slab = floor(uv.x * 7.0);
                float end = .62 + .34 * frac(sin(slab * 17.17 + 1.3) * 437.3);
                end += .025 * sin(uv.x * 126.0) + .11 * (stone.g - .5);
                stone.a *= 1.0 - smoothstep(end - .16, end, uv.y);
                return stone;
            }
            ENDCG
        }
    }
}
