Shader "TuTienOnline/Mobile/SpiritHead"
{
 Properties {
  [PerRendererData] _MainTex("Round light",2D)="white"{}
  _Diameter("World diameter",Float)=0.44
 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "DisableBatching"="True"}
 Cull Off ZWrite Off Blend SrcAlpha One
 Pass {
 Tags {"LightMode"="SRPDefaultUnlit"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float _Diameter;
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 v2f vert(appdata v){
  v2f o;
  // Build the circular quad in view space: ignore inherited squash, tilt and shear.
  float3 center=mul(UNITY_MATRIX_MV,float4(0,0,0,1)).xyz;
  center.xy+=v.vertex.xy*_Diameter;
  o.pos=mul(UNITY_MATRIX_P,float4(center,1));o.uv=v.uv;o.color=v.color;return o;
 }
 fixed4 frag(v2f i):SV_Target{float2 p=i.uv*2-1;float radius=length(p);float alpha=(1-smoothstep(.30,.75,radius))*.85;return fixed4(i.color.rgb,alpha*i.color.a);}
 ENDCG
 }
 }
}
