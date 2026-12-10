Shader "TuTien/Mobile/FurnaceEmbers" {
SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass {Tags {"LightMode"="SRPDefaultUnlit"}
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f{float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
v2f vert(appdata_base v){v2f o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
fixed4 frag(v2f i):SV_Target{float t=_Time.y;float core=0,halo=0;for(int n=0;n<7;n++){float age=frac(t/(1.8+n*.19)+n*.147);float2 ember=float2(.5+.1*sin(n*7.1)+.055*sin(age*6+n*3),.2+age*.57);float life=smoothstep(0,.12,age)*(1-smoothstep(.45,1,age));float2 d=i.uv-ember;float size=.011+.004*sin(n*8.4);float dist=dot(d,d);core+=exp(-dist/(size*size))*life;halo+=exp(-dist/(size*size*8))*life;}float flicker=.82+.18*sin(t*8.7);return fixed4(lerp(float3(.95,.16,.035),float3(1,.56,.12),saturate(core)),saturate(core*.8+halo*.12)*flicker);}
ENDCG
}}}
