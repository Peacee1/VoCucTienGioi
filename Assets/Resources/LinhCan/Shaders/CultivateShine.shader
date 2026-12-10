Shader "TuTien/Mobile/Spirit Roots/Cultivate Shine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Button", 2D) = "white" {}
        _SweepStrength ("Sweep Strength", Range(0, 1)) = .36
        _SweepPeriod ("Sweep Period", Range(1, 8)) = 3.4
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
            sampler2D _MainTex;
            half _SweepStrength, _SweepPeriod;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Varying vert(Input v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                half4 art = tex2D(_MainTex, i.uv);
                float phase = frac(_Time.y / _SweepPeriod);
                float position = lerp(-.32, 1.32, saturate(phase * 4));
                float dist = abs(i.uv.x - (i.uv.y - .5)*.16 - position);
                half shine = 1 - smoothstep(.012, .12, dist);
                // Keep the dark lettering and ruby ornaments legible.
                half gold = smoothstep(.28,.70,art.g);
                art.rgb = lerp(art.rgb, half3(1,.98,.81), shine*shine*gold*_SweepStrength);
                return art * i.color;
            }
            ENDCG
        }
    }
}
