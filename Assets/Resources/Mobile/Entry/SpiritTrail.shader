Shader "TuTienOnline/Mobile/SpiritTrail"
{
 Properties {_Color("Color",Color)=(.12,.58,1,1)}
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha One
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 fixed4 frag(v2f i):SV_Target {float d=abs(i.uv.y*2-1);float soft=exp(-d*d*5)*(1-smoothstep(.65,1,d));return fixed4(_Color.rgb*i.color.rgb,soft*i.color.a*_Color.a);}
 ENDCG
 }
 }
}
