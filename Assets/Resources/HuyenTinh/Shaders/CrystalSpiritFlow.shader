Shader "TuTien/Mobile/UI/CrystalSpiritFlow" {
Properties {
 [PerRendererData] _MainTex("Spirit texture",2D)="white"{}
 _Color("Tint",Color)=(1,1,1,1)
 _Strength("Flow distortion",Range(0,.08))=.018
 _StencilComp("Stencil Comparison",Float)=8
 _Stencil("Stencil ID",Float)=0
 _StencilOp("Stencil Operation",Float)=0
 _StencilWriteMask("Stencil Write Mask",Float)=255
 _StencilReadMask("Stencil Read Mask",Float)=255
 _ColorMask("Color Mask",Float)=15
 [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Alpha clip",Float)=0
}
SubShader {
 Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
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
 sampler2D _MainTex;fixed4 _Color;float4 _ClipRect;float _Strength;
 v2f vert(appdata v){v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);}
 fixed4 frag(v2f i):SV_Target {
  float t=_Time.y;float2 p=(i.uv-.5)*2;float angle=atan2(p.y,p.x);float radius=length(p);float alpha=0;
  for(int n=0;n<6;n++){
   float direction=fmod(n,2)<.5?1:-1;float head=direction*t*(.29+n*.023)+n*1.047197;
   float behind=frac(direction*(head-angle)/6.283185)*6.283185;
   float u=behind/2.15;
   float life=frac(t/(9+n*.83)+n*.167);
   float fade=smoothstep(0,.13,life)*(1-smoothstep(.75,1,life));
   // Each stream bends through the opening and returns around the rim.
   float weave=angle*2-t*.28+n*1.047197;
   float center=.60+.265*sin(weave)+.012*sin(angle*5-t*.43+n);
   // Back-facing portions disappear behind the solid rim; the opening stays clear.
   float depth=sin(angle-t*.4+n*1.047197);
   float solidRim=smoothstep(.48,.57,radius)*(1-smoothstep(.81,.90,radius));
   float occlusion=1-solidRim*(1-smoothstep(-.12,.12,depth));
   float taper=smoothstep(0,.1,u)*(1-smoothstep(.25,1,u));
   float width=.007+.016*taper;
   float ribbon=exp(-pow((radius-center)/width,2));
   float halo=exp(-pow((radius-center)/(width*2.8),2));
   float lengthFade=(1-smoothstep(.1,1,u))*smoothstep(0,.035,u);
   alpha+=(ribbon*.56+halo*.10)*lengthFade*fade*step(u,1)*occlusion;
  }
  fixed4 col=fixed4(float3(.55,.95,1)*i.color.rgb,saturate(alpha)*i.color.a);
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
