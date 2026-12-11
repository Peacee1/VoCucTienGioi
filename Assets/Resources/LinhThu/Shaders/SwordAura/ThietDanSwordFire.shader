Shader "TuTien/LinhThu/ThietDanSwordFire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Blade sprite", 2D) = "white" {}
        _TrailMode ("Flight trail", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _TrailMode;
            CBUFFER_END
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.pos=TransformObjectToHClip(v.pos.xyz);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float2 uv=i.uv;
                float t=_Time.y;
                if (_TrailMode < 0.5)
                {
                    half4 blade=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                    float wave=0.5+0.5*sin(uv.y*14.0-t*6.0+1.3*sin(uv.y*8.0+t));
                    float heat=smoothstep(0.4,0.97,wave)*smoothstep(0.18,0.83,blade.r);
                    blade.rgb=lerp(blade.rgb,half3(1.0,0.83,0.58),heat*0.56);
                    return blade*i.color;
                }
                float across=uv.y*2.0-1.0;
                float bend=0.12*sin(uv.x*17.0-t*4.0);
                float ribbon=1.0-smoothstep(0.03,0.25,abs(across-bend));
                float cell=floor(uv.x*12.0-t*1.6);
                float seed=frac(sin(cell*37.91)*1374.21);
                float side=seed<0.5?-1.0:1.0;
                float offset=side*(0.34+0.42*seed)+0.08*sin(t*4.0+cell);
                float2 spark=float2((frac(uv.x*12.0-t*1.6)-0.5)*5.0,(across-offset)*8.0);
                float ember=1.0-smoothstep(0.15,1.0,length(spark));
                half3 color=lerp(i.color.rgb,half3(1.0,0.77,0.37),ember);
                return half4(color,max(ribbon,ember)*i.color.a);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
