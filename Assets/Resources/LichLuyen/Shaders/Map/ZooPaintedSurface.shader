Shader "Zoo/Painted Surface"
{
    Properties { _MainTex("Texture",2D)="white"{} _Tiling("Tiling",Float)=1 _GroundUV("Use ground coordinates",Float)=0 _SandGrain("Sand Grain",Float)=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _Tiling,_GroundUV,_SandGrain;float4 _MainTex_ST;
            CBUFFER_END
            struct A{float3 positionOS:POSITION;float2 uv:TEXCOORD0;float2 ground:TEXCOORD1;float4 color:COLOR;};
            struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            V vert(A v){V o;o.positionCS=TransformObjectToHClip(v.positionOS);o.uv=lerp(v.uv,v.ground,_GroundUV)*_Tiling;o.color=v.color;return o;}
            half4 frag(V i):SV_Target
            {
                half4 color=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.color;
                if(_SandGrain>0)
                {
                    float2 grid=i.uv*5.2;
                    float2 cell=floor(grid);
                    float seed=frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
                    float2 center=.16+.68*float2(seed,frac(seed*17.31));
                    float distanceToGrain=length(frac(grid)-center);
                    float aa=max(.025,length(fwidth(grid)));
                    float patches=.5+.25*sin(dot(i.uv,float2(.71,.36)))+.25*sin(dot(i.uv,float2(-.32,.92)));
                    float radius=lerp(.075,.145,frac(seed*31.7));
                    float grain=(1-smoothstep(radius,radius+aa*.45,distanceToGrain))*(1-smoothstep(.42,1.1,aa));
                    grain*=step(lerp(.84,.49,patches),frac(seed*43.19));
                    color.rgb*=1+((patches-.5)*.065+grain*(seed<.72?-.13:.085))*_SandGrain;
                }
                return color;
            }
            ENDHLSL
        }
    }
}
