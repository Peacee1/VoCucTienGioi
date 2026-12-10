Shader "TuTien/Mobile/UI/GiaoLongIdle" {
Properties {
 [PerRendererData] _MainTex("Spirit texture",2D)="white"{}
 _Color("Tint",Color)=(1,1,1,1)
 _Period("Hover period (seconds)", Range(2,8))=4.6
 _Amplitude("Body sway",Range(0,0.04))=0.018
 _StencilComp("Stencil Comparison",Float)=8
 _Stencil("Stencil ID",Float)=0
 _StencilOp("Stencil Operation",Float)=0
 _StencilWriteMask("Stencil Write Mask",Float)=255
 _StencilReadMask("Stencil Read Mask",Float)=255
 _ColorMask("Color Mask",Float)=15
 [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Alpha clip",Float)=0
}
SubShader {
 Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False"}
 Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
 Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
 Blend SrcAlpha OneMinusSrcAlpha
 ColorMask [_ColorMask]
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
 #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
 #include "UnityCG.cginc"
 #include "UnityUI.cginc"
 struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;};
 sampler2D _MainTex;fixed4 _TextureSampleAdd;fixed4 _Color;float4 _ClipRect;float _Period; float _Amplitude; float _SpiritBeastTimeOffset;
 v2f vert(appdata v){v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
 fixed4 frag(v2f i):SV_Target {
  // The painted head occupies the upper third. Let the wave travel down the spine.
  float depth = 1.0 - i.uv.y;
  float phase = 6.2831853 * frac((_Time.y + _SpiritBeastTimeOffset) / max(_Period, 0.1));
  float body = smoothstep(0.24, 0.70, depth);
  float tail = smoothstep(0.71, 0.97, depth);
  float travel = phase - depth * 5.4;
  float sway = (0.12 + body) * sin(travel) + 0.85 * tail * sin(travel - 0.75);
  float lift = 0.30 * sin(phase) + tail * 0.48 * sin(travel + 0.6);
  float2 uv = i.uv - _Amplitude * float2(sway, lift);
  fixed4 col = (tex2D(_MainTex, saturate(uv)) + _TextureSampleAdd) * i.color;
  col.a *= step(0.0, min(min(uv.x, uv.y), min(1.0 - uv.x, 1.0 - uv.y)));
  #ifdef UNITY_UI_CLIP_RECT
  col.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
  #endif
  #ifdef UNITY_UI_ALPHACLIP
  clip(col.a-.001);
  #endif
  return col;
 }
 ENDCG
 }
}
}
