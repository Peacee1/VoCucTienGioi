Shader "TuTien/Mobile/UI/LawRingGlow" {
Properties { _MainTex("Texture",2D)="white"{} }
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha One
Pass { Tags { "LightMode"="SRPDefaultUnlit" }
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct a{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
struct v{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
fixed4 frag(v i):SV_Target{float r=length((i.uv-.5)*2);float d=(r-.84)/.045;float glow=exp(-d*d);return fixed4(i.color.rgb,i.color.a*glow);}
ENDCG
} } }
