Shader "TuTien/Mobile/Wing Dust"
{
    Properties { [PerRendererData] _MainTex ("Dust", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha One, Zero One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                fixed4 dust = tex2D(_MainTex, i.uv);
                half core = dust.a * dust.a;
                return fixed4(i.color.rgb * (.6 + .4 * dust.r), saturate(core * i.color.a));
            }
            ENDCG
        }
    }
}
