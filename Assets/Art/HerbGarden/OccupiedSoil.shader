Shader "Cultivation/Occupied Garden Soil"
{
    Properties { [PerRendererData] _MainTex ("Soil sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            V vert(appdata_base v)
            {
                V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 soil=tex2D(_MainTex,i.uv);
                float2 broad=(i.uv-float2(.55,.47))*float2(3.5,5.7);
                float2 root=(i.uv-float2(.50,.50))*float2(9,13);
                half shade=.31*exp2(-dot(broad,broad)*2)+.29*exp2(-dot(root,root)*2);
                soil.rgb*=lerp(half3(1,1,1),half3(.31,.34,.29),shade);
                return soil;
            }
            ENDHLSL
        }
    }
}
