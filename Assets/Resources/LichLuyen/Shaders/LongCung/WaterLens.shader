Shader "TuTien/Mobile/LongCung/WaterLens" {
SubShader { Tags { "Queue"="Transparent+490" "RenderType"="Transparent" }
Pass { Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V {float4 vertex:POSITION;};
struct F {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
F vert(V v){F o;o.pos=float4(v.vertex.xy*2,0,1);o.uv=v.vertex.xy+.5;return o;}
fixed4 frag(F i):SV_Target{
float2 p=i.uv;
float t=_Time.y*.20;
float rayPhase=p.x*17+p.y*4.8+.45*sin(p.y*4+t)+.23*sin(p.x*9-t);
float rays=pow(saturate(.5+.5*sin(rayPhase)),8)*pow(saturate(.5+.5*cos(p.x*13+t)),2)*smoothstep(.18,1,p.y);
float edge=smoothstep(.27,.76,length((p-.5)*float2(1.05,1)));
float haze=.046+.094*edge+.024*(1-p.y);
return fixed4(lerp(float3(.025,.23,.30),float3(.48,.89,.86),rays),haze+.11*rays);}
ENDCG
} } }
