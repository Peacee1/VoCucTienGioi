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
 // One painted tongue. Its root stays on the fur while the thin tip curls upward.
 float tongue(float2 p, float t, float phase, float lean) {
  float h = p.y / (1.0 + .12*sin(5.0*t+phase) + .07*sin(8.3*t-phase));
  float root = smoothstep(-.13,.10,h);
  float bend = h*(lean + .20*sin(8.0*h-4.9*t+phase)) + h*h*.22*sin(12.0*h-6.7*t+phase);
  float width = pow(saturate(1.0-h),.72)*(.72+.18*sin(7.0*h-5.3*t+phase));
  return root * saturate((width-abs(p.x-bend))*5.5) * (1.0-smoothstep(.91,1.0,h));
 }
 // Return coverage and heat separately so flame tips can extend into transparent pixels.
 float3 blaze(float2 uv, float2 origin, float2 size, float seed, float t, float slope) {
  float2 p = (uv-origin)/size;
  // Bow the root around the ankle, or slant it along the tail tip.
  p.y -= .21*p.x*p.x + slope*p.x;
  if (abs(p.x)>1.6 || p.y<-.14 || p.y>1.65) return 0;
  float a = tongue(float2((p.x+.46)*2.1,p.y/.80),t,seed,-.48);
  float b = tongue(float2((p.x-.06)*1.85,p.y),t,seed+2.1,.32);
  float c = tongue(float2((p.x-.57)*2.8,p.y/.69),t,seed+4.3,.58);
  float baseWidth = length(float2(p.x/.82, (p.y-.16)/.24));
  float flame = max(1-smoothstep(.78,1,baseWidth),max(a,max(b,c)));
  float clock = t*.91+seed;
  float life = frac(clock);
  float2 spark = float2(.50*sin(floor(clock)*2.7+seed)+.17*sin(life*5+seed),.62+.95*life);
  float ember = (1-smoothstep(.35,1.0,length((p-spark)/float2(.085,.047)))) * sin(life*3.14159);
  return float3(flame,flame*saturate(1.15-.95*p.y),ember);
 }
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

  float2 fireUV = uv;
  float tuft = (1 - smoothstep(.29, .38, uv.x)) * smoothstep(.58, .82, uv.y);
  float cuffs = smoothstep(.055, .11, uv.y) * (1 - smoothstep(.19, .255, uv.y));
  float wave = sin(6.4*t + 41*uv.x - 12*uv.y) + .42*sin(9.1*t - 63*uv.x - 14*uv.y);
  if (i.uv.w > .5) uv = (i.uv.xy - .5) * 1.06 + .5;
  fixed4 col = tex2D(_MainTex, saturate(uv)) + _TextureSampleAdd;
  col.a *= step(0, min(uv.x,uv.y)) * step(max(uv.x,uv.y),1);
  if (i.uv.w < .5) {
   half glow = saturate(max(tuft,cuffs) * (.16 + .12 * wave + pulse * .2));
   col.rgb = lerp(col.rgb, half3(1,.75,.36),glow);
   float scale = 1.0+.16*pulse;
   float3 fire = blaze(fireUV,float2(.136,.684),float2(.070,.155)*scale,.8,t,.43);
   fire = max(fire,blaze(fireUV,float2(.217,.105),float2(.064,.160)*scale,2.2,t,0));
   fire = max(fire,blaze(fireUV,float2(.391,.100),float2(.059,.114)*scale,4.8,t,0));
   fire = max(fire,blaze(fireUV,float2(.572,.104),float2(.071,.151)*scale,1.5,t,0));
   fire = max(fire,blaze(fireUV,float2(.765,.103),float2(.073,.146)*scale,3.6,t,0));
   half alpha = saturate(max(fire.x,fire.z));
   half3 hot = lerp(half3(1,.30,.075),half3(1,.83,.36),saturate(fire.y*1.9+fire.z));
   hot = lerp(hot,half3(1,.97,.80),smoothstep(.52,.94,fire.y));
   // Roots follow the back of the neck; long overlapping locks sweep toward the shoulder.
   if (uv.x>.36 && uv.x<.81 && uv.y>.39 && uv.y<.98) {
    float2 neck = uv-float2(.60,.48);
    float h = neck.y;
    float spread = 1+.08*pulse;
    float2 q = float2((neck.x+.29*h)/spread,h/spread);
    float mass = 1-smoothstep(.91,1,length((q-float2(.015,.10))/float2(.102,.157)));
    float left = tongue((q-float2(-.033,.082))/float2(.094,.305),t,1.1,-.55);
    float middle = tongue((q-float2(.025,.112))/float2(.108,.303),t,3.7,-.37);
    float right = tongue((q-float2(.090,.144))/float2(.082,.218),t,5.1,.05);
    float silhouette = max(mass,max(left,max(middle,right)));
    float inner = tongue((q-float2(.036,.071))/float2(.078,.236),t,3.7,-.37);
    float white = tongue((q-float2(.049,.083))/float2(.043,.139),t,3.7,-.37);
    hot = lerp(half3(.54,.085,.125),half3(.82,.20,.24),saturate(.22+inner+.25*middle));
    hot = lerp(hot,half3(1,.95,.88),white);
    alpha = silhouette;
   }
   half combined = alpha + col.a*(1-alpha);
   col.rgb = (hot*alpha + col.rgb*col.a*(1-alpha))/max(combined,.0001);
   col.a = combined;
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
