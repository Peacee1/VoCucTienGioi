Shader "TuTien/Mobile/UI/EXPFill" { Properties { _MainTex("Texture",2D)="white"{} _Progress("Progress",Range(0,1))=0.1348 } SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha Pass { Tags { "LightMode"="SRPDefaultUnlit" }
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct a{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct v{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}float _Progress; fixed4 frag(v i):SV_Target {float edge=abs(i.uv.y-.5)*.019;clip(i.uv.x-edge);clip(1-edge-i.uv.x);clip(_Progress-i.uv.x);float3 gold=lerp(float3(.58,.35,.09),float3(1,.90,.50),smoothstep(0,1,i.uv.y));gold+=exp(-pow((i.uv.y-.78)*14,2))*.12;return fixed4(gold,i.color.a);}
ENDCG
} } }
