Shader "TuTien/Mobile/Wing Edge Sweep"
{
    Properties
    {
        [PerRendererData] _MainTex ("Wing", 2D) = "white" {}
        _SweepTint ("Light Color", Color) = (1,.82,.48,1)
        _Sweep ("Progress and Strength", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half4 _SweepTint, _Sweep;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                fixed4 baseColor = tex2D(_MainTex, i.uv) * i.color;
                if (_Sweep.y > .001)
                {
                    half distanceFromRoot = abs(i.uv.x - .5) * 2;
                    half band = 1 - smoothstep(.025, .18, abs(distanceFromRoot - _Sweep.x));
                    if (band > 0)
                    {
                        float2 stepUv = _MainTex_TexelSize.xy * 3;
                        half nearby = min(
                            min(tex2D(_MainTex, i.uv + float2(stepUv.x, 0)).a,
                                tex2D(_MainTex, i.uv - float2(stepUv.x, 0)).a),
                            min(tex2D(_MainTex, i.uv + float2(0, stepUv.y)).a,
                                tex2D(_MainTex, i.uv - float2(0, stepUv.y)).a));
                        half edge = 1 - smoothstep(.10, .78, nearby);
                        baseColor.rgb += _SweepTint.rgb * band * _Sweep.y * (.07 + .93 * edge);
                    }
                }
                baseColor.rgb *= baseColor.a;
                return baseColor;
            }
            ENDCG
        }
    }
}
