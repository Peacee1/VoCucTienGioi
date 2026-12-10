Shader "TuTien/Mobile/LongCung/SeaFloor" {
Properties { _Sand ("Seabed sand", 2D) = "white" {} }
SubShader { Tags {"Queue"="Geometry" "RenderType"="Opaque"} Pass {
Cull Off ZWrite Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct input {float4 vertex:POSITION; float2 uv:TEXCOORD0;};
struct output {float4 vertex:SV_POSITION; float3 p:TEXCOORD0;};
output vert(input v){output o;o.vertex=UnityObjectToClipPos(v.vertex);o.p=float3(v.vertex.xy,v.uv.x);return o;}
sampler2D _Sand;
fixed4 frag(output i):SV_Target{
float2 p=i.p.xy;float shore=i.p.z;
float ripples=sin(p.x*1.23+p.y*.68+1.2*sin(p.y*.8));
float caustic=1-abs(sin(p.x*.37+sin(p.y*.35+_Time.y*.32))+sin(p.y*.46+sin(p.x*.27-_Time.y*.25)))*.66;
float3 sand=lerp(float3(.31,.55,.49),float3(.62,.75,.60),.5+.5*sin(p.y*.06+p.x*.09));
float3 detail=tex2D(_Sand,p*.11).rgb;
sand=detail*float3(.68,.95,.97)*.85+sand*.12+.014*ripples;
float2 court=p-float2(0,259);
float radius=length(court);
float rings=abs(frac(radius*.38)-.5);
float joint=abs(frac(atan2(court.y,court.x)*6.366+floor(radius*.38)*.5)-.5);
float3 paving=lerp(float3(.10,.24,.24),float3(.30,.52,.43),smoothstep(.015,.095,min(rings,joint)))*(.66+.65*detail.r);
paving+=float3(.33,.22,.07)*(1-smoothstep(.09,.24,min(abs(radius-15),abs(radius-21))));
sand=lerp(sand,paving,1-smoothstep(21.4,22,radius));
sand+=.048*pow(saturate(caustic),16);
float3 abyss=lerp(float3(.015,.075,.14),float3(.045,.22,.26),saturate((shore+28)/28));
float3 stone=lerp(float3(.10,.27,.28),float3(.25,.44,.41),.5+.5*sin(p.x*.64+p.y*.48));
return fixed4(lerp(lerp(abyss,stone,smoothstep(-6,0,shore)),sand,smoothstep(0,3,shore)),1);}
ENDCG
} } }
