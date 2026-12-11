Shader "TuTien/Mobile/UI/ThietDanFire" {
Properties {
 [PerRendererData] _MainTex("Spirit texture",2D)="white"{}
 _ManeShape("Painted mane contour",2D)="black"{}
 _PaintedBeast("Tail and ankle contours",2D)="black"{}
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
 sampler2D _ManeShape, _PaintedBeast;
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

  fixed4 col = tex2D(_MainTex,saturate(uv)) + _TextureSampleAdd;
  float2 paintUV = uv;
  bool mane = uv.x>.42 && uv.y>.39;
  bool tuft = uv.x<.34 && uv.y>.61;
  // Source artwork registration: left to right, each cuff ends just above its paw.
  float4 cuff = uv.x<.295 ? float4(.214,.056,.096,.300) :
                uv.x<.455 ? float4(.381,.052,.107,.222) :
                uv.x<.655 ? float4(.555,.077,.085,.279) :
                            float4(.762,.082,.084,.256);
  bool ankles = abs(uv.x-cuff.x)<cuff.y && uv.y>cuff.z-.01 && uv.y<cuff.w+.04;
  if (mane || tuft || ankles) {
   // Displace the painted contour itself. Each lock has its own rise and curl.
   float root = mane ? .67 : tuft ? .70 : cuff.z+.023;
   float height = mane ? .28 : tuft ? .25 : cuff.w-root;
   float h = saturate((uv.y-root)/height);
   float tips = h*h*(3-2*h);
   float width = ankles ? cuff.y : .15;
   float lane = ankles ? (uv.x-cuff.x)/width : uv.x/width;
   // Curves travel from root to tip. Faster ripples ride on the slower rising plume.
   float phase = h*5.8 - t*5.9 + lane*1.7;
   float eddy = sin(phase + .68*sin(phase*.58-lane)) + .31*sin(h*10.4-t*8.3-lane*2.2);
   float lift = .66*sin(phase+lane*.9)+.34*sin(h*8.5-t*7.7+lane*2.9);
   paintUV.x += width*.105*tips*eddy;
   paintUV.y -= height*.14*tips*lift*(1+.2*pulse);
   half4 ink;
   half coverage;
   if (mane) {
    ink = tex2D(_ManeShape,paintUV);
    coverage = ink.a;
   } else {
    ink = tex2D(_PaintedBeast,paintUV);
    // Ivory tuft and ochre cuffs are separate painted colours from the red skin.
    float mask = tuft ? smoothstep(.69,.83,ink.g/max(.01,ink.r)) :
                        smoothstep(.11,.19,(ink.g-ink.b)/max(.01,ink.r))*smoothstep(.47,.61,ink.g/max(.01,ink.r));
    coverage = ink.a*mask;
   }
   // Briefly thin the ends as a rising eddy passes, keeping the contact band solid.
   float breakup = smoothstep(.61,.94,tips)*smoothstep(.64,1.1,eddy)*smoothstep(.2,.85,-lift);
   coverage *= 1-.72*breakup;
   float value = dot(ink.rgb,float3(.30,.53,.17));
   float heat = saturate(value*.95+.05+pulse*.04);
   half3 shade = mane ? half3(.46,.075,.11) : half3(.67,.24,.10);
   half3 light = mane ? half3(1,.34,.26) : half3(1,.78,.34);
   half3 flame = lerp(shade,light,heat);
   flame = lerp(flame,half3(1,.96,.86),smoothstep(.69,.94,heat));
   float alpha = coverage+col.a*(1-coverage);
   col.rgb = (flame*coverage+col.rgb*col.a*(1-coverage))/max(.0001,alpha);
   col.a = alpha;
   if (mane) {
    // Recover missing coverage at the cut lines from the registered intact portrait.
    half4 intact = tex2D(_PaintedBeast,uv);
    half restMane = tex2D(_ManeShape,uv).a;
    // Repair cut seams, without repainting a stationary tip when the flame contracts.
    float missing = max(0.0,intact.a-alpha)*(1-restMane*tips);
    float repaired = alpha+missing;
    col.rgb = (col.rgb*alpha + intact.rgb*missing)/max(.0001,repaired);
    col.a = repaired;
   }
  }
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
