Shader "TuTien/Mobile/UI/EquipmentEnhanceGlow" {
Properties { _MainTex("Texture",2D)="white"{} }
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" } Cull Off ZWrite Off ZTest Always Blend SrcAlpha One
Pass { Tags { "LightMode"="SRPDefaultUnlit" }
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
fixed4 frag(v i):SV_Target {
 float2 p=(i.uv-.5)*2;
 float time=_Time.y*1.4;
 float trail=0;
 for(int n=0;n<12;n++){
  float angle=time-n*.065;
  float2 direction=float2(cos(angle),sin(angle));
  float2 orbit=direction/max(abs(direction.x),abs(direction.y))*.84;
  float distanceToLight=length(p-orbit);
  trail+=exp(-distanceToLight*distanceToLight/(n==0?.005:.0025))*(1-n/12.0);
 }
 float border=exp(-pow((max(abs(p.x),abs(p.y))-.84)/.018,2))*.10;
 float alpha=saturate(trail+border)*i.color.a;
 return fixed4(lerp(i.color.rgb,float3(1,1,.82),saturate(trail)*.7),alpha);
}
ENDCG
} } }
