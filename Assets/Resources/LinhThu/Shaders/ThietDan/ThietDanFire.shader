Shader "TuTien/Mobile/UI/ThietDanFire" {
Properties {
 [PerRendererData] _MainTex("Spirit texture",2D)="white"{}
 _Color("Tint",Color)=(1,1,1,1)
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
 struct appdata {float4 vertex:POSITION;float4 color:COLOR;float4 uv:TEXCOORD0;};
 struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float4 uv:TEXCOORD0;float4 local:TEXCOORD1;};
 sampler2D _MainTex;fixed4 _TextureSampleAdd;fixed4 _Color;float4 _ClipRect;
 v2f vert(appdata v){v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
 fixed4 frag(v2f i):SV_Target {
  // Coordinates follow the uncropped portrait. Padding leaves room for the flame tips.
  float2 uv = (i.uv.xy - .5) * 1.06 + .5;
  float t = _Time.y;
  float pulse = saturate(i.uv.z);
  float tail = (1 - smoothstep(.18, .48, uv.x)) * smoothstep(.27, .46, uv.y);
  float travel = saturate((.46 - uv.x) * 1.6 + (uv.y - .43));
  float sway = sin(t * 1.7 - travel * 1.8);
  uv.x -= .018 * tail * travel * sway;
  uv.y -= .012 * tail * sin(t * 1.7 - travel * 1.8 + .65);

  float tuft = (1 - smoothstep(.29, .38, uv.x)) * smoothstep(.58, .82, uv.y);
  float cuffs = smoothstep(.055, .11, uv.y) * (1 - smoothstep(.19, .255, uv.y));
  // Anchor the split edges beside the ears, horns and shoulder. Only the exposed locks travel.
  float crest = smoothstep(.85, .96, uv.y);
  float sideLocks = (1 - smoothstep(.50, .62, uv.x)) * smoothstep(.55, .65, uv.y);
  float rightTips = smoothstep(.89, .94, uv.x) * smoothstep(.62, .70, uv.y);
  float maneTips = max(crest, max(sideLocks, rightTips));
  float maneLayer = i.uv.w;
  float heat = lerp(max(tuft, cuffs), maneTips, maneLayer);
  float wave = sin(6.4*t + 41*uv.x - 12*uv.y) + .42*sin(9.1*t - 63*uv.x - 14*uv.y);
  float amplitude = heat * (1 + pulse * .75) * lerp(1, 2.6, maneLayer);
  uv.x -= .0045 * amplitude * wave;
  uv.y -= .0065 * amplitude * (.55 + .45*sin(t*7.3 - uv.y*17 + uv.x*38));
  fixed4 col = tex2D(_MainTex, saturate(uv)) + _TextureSampleAdd;
  col.a *= step(0, min(uv.x,uv.y)) * step(max(uv.x,uv.y),1);
  half glow = saturate(heat * (.16 + .12 * wave + pulse * .2) * lerp(1, 1.6, maneLayer));
  col.rgb = lerp(col.rgb, half3(1,.75,.36),glow);
  col *= i.color;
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
