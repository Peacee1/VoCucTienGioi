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
 float beat(float age, float start, float peak, float end) {
  return smoothstep(start,peak,age)*(1-smoothstep(peak,end,age));
 }
 v2f vert(appdata v) {
  float breath = .5-.5*cos(_Time.y*1.90);
  float2 artUV = (v.uv.xy-.5)*1.06+.5;
  float top = lerp(.55,.41,saturate((artUV.x-.45)/.27));
  float ribs = smoothstep(.23,.43,artUV.x)*(1-smoothstep(.59,.75,artUV.x))
             * smoothstep(.235,.34,artUV.y)*(1-smoothstep(top-.060,top,artUV.y));
  float lift = lerp(-.012,.021,smoothstep(.31,.47,artUV.y));
  float spread = .010*clamp((artUV.x-.46)/.17,-1,1);
  float2 chestOffset = float2(spread,lift)*(v.uv.w>=0 ? ribs : 0);
  // The face and horns share one rigid translation; only the nape blends into the torso.
  float neckBase = lerp(.50,.32,smoothstep(.44,.72,artUV.x));
  float head = smoothstep(.34,.43,artUV.x)*smoothstep(neckBase,neckBase+.11,artUV.y);
  float2 offset = lerp(chestOffset,float2(0,.009),head);
  float age = v.uv.z;
  float gather = beat(age,0,.42,.85);
  float stomp = beat(age,.45,.73,.85);
  float release = beat(age,.85,1.24,1.94);
  float pawWeight = (1-smoothstep(.055,.13,abs(artUV.x-.765)))
                  * (1-smoothstep(.18,.40,artUV.y));
  float shoulder = max(head,ribs*.8);
  float2 pose = float2(.008*release*head,
                        (-.023*gather+.034*release)*shoulder + .028*stomp*pawWeight);
  v.vertex.xy += (offset*breath+pose)*abs(v.uv.w);
  v2f o;
  o.local=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex);
  o.uv=v.uv; o.color=v.color*_Color;
  return o;
 }
 sampler2D _ManeShape, _PaintedBeast;
 // Furnace-style sparks: a compact amber core and a dim halo that cools on ascent.
 half4 risingEmbers(float2 uv, float2 source, float2 span, float seed, float t) {
  float2 local = uv-source;
  if (abs(local.x)>span.x+.018 || local.y<-.016 || local.y>span.y+.018) return 0;
  float2 light = 0;
  [unroll] for (int n=0;n<4;n++) {
   float id = seed+n;
   float age = frac(t/(1.8+n*.19)+seed*.23+n*.247);
   float drift = .56*sin(id*7.1)+.28*sin(age*6+id*3);
   float2 delta = local-span*float2(drift,age);
   delta.x *= 1.12;
   float radius = .0036+.0007*sin(id*8.4);
   float falloff = dot(delta,delta)/(radius*radius);
   float life = smoothstep(0,.12,age)*(1-smoothstep(.45,1,age));
   light += exp(-falloff*float2(1,.125))*life;
  }
  return half4(lerp(half3(.95,.16,.035),half3(1,.56,.12),saturate(light.x)),
               saturate(dot(light,float2(.8,.12)))*(.82+.18*sin(t*8.7+seed)));
 }
 fixed4 frag(v2f i):SV_Target {
  // Coordinates follow the uncropped portrait. Padding leaves room for the flame tips.
  float2 uv = (i.uv.xy - .5) * 1.06 + .5;
  float t = _Time.y;
  float age = i.uv.z;
  float gather = beat(age,0,.42,.85);
  float pulse = beat(age,.85,1.22,1.95);
  float tailKick = beat(age,1.10,1.48,2);
  float tail = (1 - smoothstep(.18, .48, uv.x)) * smoothstep(.27, .46, uv.y);
  float travel = saturate((.46 - uv.x) * 1.6 + (uv.y - .43));
  float sway = sin(t * 1.7 - travel * 1.8);
  uv.x -= .018 * tail * travel * sway;
  uv.y -= .012 * tail * sin(t * 1.7 - travel * 1.8 + .65);

  uv.y -= .023*tailKick*tail*travel;
  fixed4 col = tex2D(_MainTex,saturate(uv)) + _TextureSampleAdd;
  float2 paintUV = uv;
  bool mane = uv.x>.42 && uv.y>.39;
  bool tuft = uv.x<.34 && uv.y>.61;
  // Painted cuff bounds (centre X, half width, bottom Y, top Y), from left to right.
  float4 cuff = uv.x<.30 ? float4(.215,.054,.090,.304) :
                uv.x<.46 ? float4(.380,.052,.102,.232) :
                uv.x<.66 ? float4(.556,.073,.078,.274) :
                           float4(.763,.078,.079,.252);
  bool ankles = abs(uv.x-cuff.x)<cuff.y && uv.y>cuff.z && uv.y<cuff.w+.02;
  if (mane || tuft || ankles) {
   // Pin roots to the body. Only the exposed tips breathe with the updraft.
   float tips = mane ? smoothstep(.72,.98,uv.y) :
                tuft ? smoothstep(.73,.98,uv.y) : smoothstep(.14,.28,uv.y);
   paintUV.x += .004*tips*sin(uv.y*28-t*4.6+uv.x*16)*(1+.4*pulse);
   if (ankles) {
    float height = cuff.w-cuff.z;
    float h = smoothstep(.20,.95,(uv.y-cuff.z)/height);
    float phase = uv.x*57 + h*3.8 - t*5.4;
    paintUV.x = uv.x + cuff.y*.13*h*sin(phase);
    paintUV.y = uv.y + height*.095*h*(sin(phase+.7)+.22*sin(phase*1.7));
   }
   // Compress the ankle flames during anticipation, then fan the mane from nape to tip.
   if (ankles) paintUV.y += .026*gather*smoothstep(cuff.z,cuff.w,uv.y);
   if (mane) {
    float lockPhase = saturate((uv.y-.49)/.48);
    float flare = beat(age,.85+.17*lockPhase,1.22+.13*lockPhase,1.92);
    paintUV += float2(.012,-.016)*flare*tips;
   }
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
   float flow = .5+.5*sin(paintUV.y*32-t*5+2.4*sin(paintUV.x*27-t*1.7));
   float value = dot(ink.rgb,float3(.30,.53,.17));
   float heat = saturate(value*.80+flow*.22+pulse*.12);
   half3 shade = mane ? half3(.46,.075,.11) : half3(.67,.24,.10);
   half3 light = mane ? half3(.89,.31,.28) : half3(1,.76,.39);
   half3 flame = lerp(shade,light,heat);
   flame = lerp(flame,half3(1,.96,.86),smoothstep(.73,.92,heat));
   if (mane) flame = lerp(flame,half3(1,.98,.87),pulse*smoothstep(.66,.91,value)*.87);
   float alpha = coverage+col.a*(1-coverage);
   col.rgb = (flame*coverage+col.rgb*col.a*(1-coverage))/max(.0001,alpha);
   col.a = alpha;
   if (mane) {
    // Recover missing coverage at the cut lines from the registered intact portrait.
    half4 intact = tex2D(_PaintedBeast,uv);
    float missing = max(0.0,intact.a-alpha);
    float repaired = alpha+missing;
    col.rgb = (col.rgb*alpha + intact.rgb*missing)/max(.0001,repaired);
    col.a = repaired;
   }
  }
  // Each pixel can only be reached by one of these six small plumes.
  float2 source, span;
  float seed;
  if (uv.y>.55 && uv.x<.36) {
   source=float2(.189,.814); span=float2(.072,.16); seed=2.3;
  } else if (uv.y>.55) {
   source=float2(.60,.76); span=float2(.13,.23); seed=4.7;
  } else {
   source=float2(cuff.x,lerp(cuff.z,cuff.w,.61));
   span=float2(cuff.y*.62,.13); seed=cuff.x*19;
  }
  half4 spark = risingEmbers(uv,source,span,seed,t);
  spark.a *= 1-.70*gather;
  if (age>.84 && age<1.52) {
   float impact = saturate((age-.84)/.68);
   float2 ground = uv-float2(.78,.048);
   float radius = lerp(.014,.175,1-(1-impact)*(1-impact));
   float ring = 1-smoothstep(.002,.007,abs(length(ground*float2(1,4.7))-radius));
   float fade = smoothstep(0,.07,impact)*(1-smoothstep(.30,1,impact));
   float dust = 0;
   [unroll] for (int j=0;j<5;j++) {
    float2 path = float2((j-2)*.047*impact, (.06+.025*sin(j*4.3))*4*impact*(1-impact));
    float2 d = ground-path;
    dust = max(dust,1-smoothstep(.001,.004,length(d)));
   }
   half glow = max(ring*.78,dust)*fade;
   spark.rgb = lerp(spark.rgb,half3(1,.44,.15),glow/max(.001,glow+spark.a));
   spark.a = max(spark.a,glow);
  }
  half combinedAlpha = spark.a+col.a*(1-spark.a);
  col.rgb = (spark.rgb*spark.a+col.rgb*col.a*(1-spark.a))/max(.0001,combinedAlpha);
  col.a = combinedAlpha;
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
