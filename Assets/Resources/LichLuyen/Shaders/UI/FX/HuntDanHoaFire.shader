Shader "Cultivation/HuntDanHoaFire"
{
 Properties
 {
  [PerRendererData] _MainTex("Unused UI texture",2D)="white"{}
  _ShapeTex("Sprite silhouette",2D)="white"{}
  _FlameTex("Flowing flame",2D)="black"{}
  _ShapeRect("Sprite atlas rect",Vector)=(0,0,1,1)
  _FlipX("Mirror silhouette",Float)=0
  _Speed("Upward speed",Float)=.32
  _RimWidth("Contour thickness",Float)=.032
  _TongueHeight("Flame height",Float)=.14
  _Intensity("Opacity",Range(0,1))=.95
  _Color("Tint",Color)=(1,1,1,1)
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
  Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off Lighting Off ZWrite Off ZTest LEqual
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v2f{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float4 world:TEXCOORD1;};
   sampler2D _ShapeTex,_FlameTex;
   float4 _ShapeRect,_ClipRect,_Color;
   float _Speed,_Intensity,_FlipX,_RimWidth,_TongueHeight;
   v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
   float shape(float2 p)
   {
    float inside=step(0,p.x)*step(p.x,1)*step(0,p.y)*step(p.y,1);
    p.x=lerp(p.x,1-p.x,_FlipX);
    return smoothstep(.15,.55,tex2D(_ShapeTex,_ShapeRect.xy+saturate(p)*_ShapeRect.zw).a)*inside;
   }
   float fireHash(float2 p)
   {
    p=frac(p*float2(123.34,456.21));
    p+=dot(p,p+45.32);
    return frac(p.x*p.y);
   }
   float fireNoise(float2 p)
   {
    float2 cell=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(fireHash(cell),fireHash(cell+float2(1,0)),f.x),
                lerp(fireHash(cell+float2(0,1)),fireHash(cell+1),f.x),f.y);
   }
   float fireFlow(float2 p)
   {
    return fireNoise(p)*.57+fireNoise(p*2.03+7.1)*.29+fireNoise(p*4.11+19.7)*.14;
   }
   fixed4 frag(v2f i):SV_Target
   {
    // The UI quad includes a 25% margin around the actual sprite on every side.
    float2 p=(i.uv-.5)*1.5+.5;
    float time=_Time.y*_Speed;
    // Coherent domain-warped flow, not the separated vertical streaks in Fire10.
    float2 flow=float2(p.x*9,p.y*5-time*2.8);
    float warp=fireFlow(flow*.6+float2(time*.35,-time*.2));
    float heat=saturate(fireFlow(flow+float2(warp*1.6,warp*.8))*1.35);
    float3 flame=float3(heat,heat*heat,heat*heat*heat);
    // Broad travelling tongues grow and recede independently, above a thin connected base.
    float pulse=fireFlow(float2(p.x*13+warp*.8,-time*3.6));
    float lift=_TongueHeight*(.12+2.1*pow(saturate(pulse*1.3),2.4));
    float width=_RimWidth*(.28+.55*heat);
    float sway=(fireNoise(float2(p.x*17,time*3.5))-.5)*_RimWidth*2;
    float core=shape(p);
    float nearEdge=0;
    nearEdge=max(nearEdge,shape(p+float2(width,0)));
    nearEdge=max(nearEdge,shape(p-float2(width,0)));
    nearEdge=max(nearEdge,shape(p+float2(0,width)));
    nearEdge=max(nearEdge,shape(p-float2(0,width)));
    nearEdge=max(nearEdge,shape(p+float2(width*.7,width*.7)));
    nearEdge=max(nearEdge,shape(p+float2(-width*.7,width*.7)));
    nearEdge=max(nearEdge,shape(p+float2(width*.7,-width*.7)));
    nearEdge=max(nearEdge,shape(p+float2(-width*.7,-width*.7)));
    // Keep a small inner rim too: fire is rooted on the actual silhouette,
    // rather than only drawing disconnected copies above its outside edge.
    float inner=core;
    inner=min(inner,shape(p+float2(width*.6,0)));
    inner=min(inner,shape(p-float2(width*.6,0)));
    inner=min(inner,shape(p+float2(0,width*.6)));
    inner=min(inner,shape(p-float2(0,width*.6)));
    float tip=0;
    // A dense connected trail from the source edge to every flame tip.
    // Sparse samples left gaps when the tongue stretched upward.
    [unroll]for(int n=1;n<=10;n++)
    {
        float t=n/10.0;
        float2 offset=float2(sway*t,-lift*t);
        float taper=1-smoothstep(.15,1,t);
        tip=max(tip,shape(p+offset)*taper);
    }
    float rim=saturate(nearEdge-inner);
    float tongues=saturate(tip-core*.82);
    float opacity=saturate(rim*(.62+.22*heat)+tongues*(.65+.35*heat))*_Intensity*i.color.a;
    // Continuous five-stop flame ramp; smooth transitions avoid two-tone bands.
    float temperature=saturate(heat*.72+flame.g*.28);
    float3 color=float3(.43,.045,.012);
    color=lerp(color,float3(.68,.10,.018),smoothstep(0,.25,temperature));
    color=lerp(color,float3(.87,.19,.03),smoothstep(.18,.5,temperature));
    color=lerp(color,float3(.98,.34,.065),smoothstep(.4,.76,temperature));
    color=lerp(color,float3(1,.55,.14),smoothstep(.68,1,temperature));
    float edgeFade=saturate(min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y))*25);
    opacity*=edgeFade;
    #ifdef UNITY_UI_CLIP_RECT
    opacity*=UnityGet2DClipping(i.world.xy,_ClipRect);
    #endif
    return fixed4(color*i.color.rgb,opacity);
   }
   ENDCG
  }
 }
}
