Shader "TuTien/Mobile/LongCung/Kelp" {
Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct app {float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
struct vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
sampler2D _MainTex;
vary vert(app v){vary o;float4 w=mul(unity_ObjectToWorld,v.vertex);w.x+=v.uv.y*v.uv.y*.24*sin(_Time.y*1.1+w.y*.52+w.x*.21);o.pos=mul(UNITY_MATRIX_VP,w);o.uv=v.uv;o.color=v.color;return o;}
fixed4 frag(vary i):SV_Target{return tex2D(_MainTex,i.uv)*i.color;}
ENDCG
} } }
