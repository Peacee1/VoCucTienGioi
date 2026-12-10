Shader "TuTienOnline/Mobile/CaveCornerMist"
{
 Properties
 {
  _Color("Mist color",Color)=(0.28,0.49,0.50,0.4)
  _Speed("Flow speed",Range(0,2))=0.24
  _Density("Density",Range(0,1))=0.48
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   fixed4 _Color;float _Speed,_Density;
   // The graphics settings service supplies 0=Low, 1=Medium, 2=High.
   int _MobileGraphicsQuality;
   int _MobileGraphicsConfigured;
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float noise(float2 p)
   {
    float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float fbm(float2 p)
   {
    // Normalize the cheaper fields so the authored mist keeps its density.
    int quality=_MobileGraphicsConfigured!=0?_MobileGraphicsQuality:2;
    if(quality<=0)return noise(p);
    if(quality==1)return (noise(p)*.57+noise(p*2.03+7.1)*.28)/.85;
    return noise(p)*.57+noise(p*2.03+7.1)*.28+noise(p*4.11+19.7)*.15;
   }
   float patch(float2 uv,float2 center,float2 size){float2 p=(uv-center)/size;return exp(-dot(p,p)*2.0);}
   fixed4 frag(v2f i):SV_Target
   {
    float2 uv=i.uv;float t=_Time.y*_Speed;
    // Two independently evolving fields warp the density itself, not just its position.
    float2 p=uv*float2(14,23);
    float2 warp=float2(fbm(p*.7+float2(t*.32,t*.23)),fbm(p*.73+float2(-t*.27,t*.31)+13));
    float field=fbm(p+warp*3.3+float2(-t*.55,t*.2));
    float curls=fbm(p*.65-warp*2.1+float2(t*.2,-t*.35));
    float density=smoothstep(.28,.74,field*.75+curls*.25);
    float mask=patch(uv,float2(.13,.23),float2(.25,.072))
     +patch(uv,float2(.84,.22),float2(.26,.065))
     +patch(uv,float2(.1,.065),float2(.28,.072))
     +patch(uv,float2(.91,.075),float2(.23,.082))
     +patch(uv,float2(.43,.30),float2(.20,.043))*.55;
    float edges=smoothstep(0,.025,uv.x)*smoothstep(0,.025,1-uv.x);
    float alpha=saturate(mask)*density*_Density*_Color.a*edges;
    // Distant passage: broad slow billows, low contrast and dense overlapping layers.
    float2 farP=uv*float2(10,18);
    float2 farWarp=float2(fbm(farP*.6+float2(t*.11,t*.08)),fbm(farP*.65+float2(-t*.09,t*.07)+8));
    float farCloud=fbm(farP+farWarp*2.8+float2(-t*.16,t*.055));
    float farMask=patch(uv,float2(.49,.315),float2(.22,.070))
                 +patch(uv,float2(.51,.365),float2(.16,.085))*.7;
    float farAlpha=saturate(farMask)*(.60+.32*smoothstep(.25,.75,farCloud));
    farAlpha*=smoothstep(.245,.275,uv.y);
    float total=1-(1-alpha)*(1-farAlpha);
    float3 nearColor=_Color.rgb*(.92+density*.12);
    float3 farColor=lerp(float3(.23,.42,.45),float3(.36,.57,.57),farCloud*.65);
    return fixed4(lerp(nearColor,farColor,farAlpha/max(total,.001)),total);
   }
   ENDCG
  }
 }
 Fallback Off
}
