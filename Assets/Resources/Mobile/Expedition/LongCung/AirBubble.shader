Shader "TuTien/Mobile/LongCung/AirBubble"{
SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} Pass{
Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
struct F{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
F vert(V v){F o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv*2-1;o.color=v.color;return o;}
fixed4 frag(F i):SV_Target{
float r=length(i.uv);float rim=(1-smoothstep(.07,.19,abs(r-.81)))*(.44+.28*i.uv.y);
float glint=1-smoothstep(.04,.20,length(i.uv-float2(-.39,.52)));
return fixed4(lerp(float3(.47,.86,.9),1,glint),saturate(rim+glint)*i.color.a);}
ENDCG
}}}
