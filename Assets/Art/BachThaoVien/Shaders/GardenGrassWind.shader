Shader "Cultivation/Garden Grass Wind"
{
    Properties
    {
        _MainTex ("Painted grass", 2D) = "white" {}
        _Sway ("Bend relative to height", Range(0,.4)) = .19
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Sway;
            struct Blade { float4 pos:POSITION; float2 uv:TEXCOORD0; float2 tuft:TEXCOORD1; };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Blade v)
            {
                Output o;
                float phase = unity_ObjectToWorld._m03*.8 + unity_ObjectToWorld._m13*.41 + v.tuft.x;
                float t = _Time.y;
                float gust = .72 + .28*sin(t*.55 - phase*.6);
                float wind = gust*(sin(t*1.8-phase) + .20*sin(t*3.65 + phase));
                float bend = _Sway * wind * v.uv.y*v.uv.y;
                v.pos.x += v.tuft.y*bend;
                v.pos.y -= v.tuft.y*abs(bend)*.12;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half4 c=tex2D(_MainTex,i.uv);
                c.rgb*=lerp(half3(.58,.66,.45),half3(.94,.95,.76),i.uv.y);
                return c;
            }
            ENDHLSL
        }
    }
}
