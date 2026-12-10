Shader "TuTienOnline/Mobile/CaveSkylightRays"
{
 Properties
 {
  _Color("Daylight color",Color)=(0.81,0.94,0.86,0.23)
  _Speed("Movement speed",Range(0,2))=0.35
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
   fixed4 _Color;float _Speed;
   // The graphics settings service supplies 0=Low, 1=Medium, 2=High.
   int _MobileGraphicsQuality;
   int _MobileGraphicsConfigured;
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float noise(float2 p){float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);}
   fixed4 frag(v2f i):SV_Target
   {
    float2 uv=i.uv;float t=_Time.y*_Speed;
    // Source follows the painted opening at (0.5, 0.91), with a soft rim cutoff.
    float down=.91-uv.y;
    float envelope=smoothstep(0,.045,down)*(1-smoothstep(.34,.79,down));
    float spread=.135+max(down,0)*.34;
    float x=(uv.x-.5+down*.07)/spread;
    float cone=1-smoothstep(.75,1.25,abs(x));
    float beams=0;
    // Scene authoring previews retain the full effect before runtime settings load.
    int quality=_MobileGraphicsConfigured!=0?_MobileGraphicsQuality:2;
    // Medium retains the five Low shafts and fills three gaps with softer light.
    int beamCount=quality<=0?5:(quality==1?8:16);
    [loop] for(int j=0;j<16;j++)
    {
     if(j>=beamCount)break;
     bool detail=quality>=2?j>=11:j>=5;
     float k=quality>=2?(detail?(float)(j-11)*2+.5:(float)j)
                        :(detail?1.25+(j-5)*2.5:j*2.5);
     float seed=hash(float2(k,4));
     float center=-.87+k*.17+(seed-.5)*.085+sin(t*.22+k*2.1)*.025;
     float width=lerp(.018,.10,seed)*(detail?.65:1);
     float d=(x-center)/width;
     float pulse=.8+.2*sin(t*.35+k*1.9);
     float variation=.65+.35*noise(float2(x*9+k,down*12-t*.24));
     beams+=(exp(-d*d*.5)*.65+exp(-d*d*.07)*.20)*pulse*variation*(detail?.24:1);
    }
    float veil=.12*exp(-x*x*1.7);
    float alpha=saturate(beams*.85+veil)*envelope*cone*_Color.a;
    [branch] if(quality==1)
    {
     float2 grid=uv*float2(9,12)-float2(0,t*.16);
     float2 cell=floor(grid);
     float seed=hash(cell);
     float2 center=float2(.5+.18*sin(seed*6.28+t*.23),.5);
     float2 delta=(frac(grid)-center)*float2(1.33,1);
     float dist=length(delta);
     float aa=max(.008,fwidth(dist));
     float dust=(1-smoothstep(.018,.025+aa,dist))*.36 + (1-smoothstep(.025,.085,dist))*.08;
     dust*=smoothstep(.52,.87,seed);
     dust*=envelope*cone;
     return fixed4(lerp(_Color.rgb,float3(.72,.94,1),dust),saturate(alpha+dust));
    }
    // Independent illustrated motes: rounded cores, faint halos and slow curved paths.
    float mote=0;
    int moteCount=quality<=0?10:40;
    [loop] for(int m=0;m<40;m++)
    {
     if(m>=moteCount)break;
     float id=(float)m;
     float seed=hash(float2(id,11));
     float phase=frac(t*lerp(.025,.055,seed)+hash(float2(id,29)));
     float py=lerp(.24,.87,phase);
     float px=.5+(hash(float2(id,37))-.5)*.48;
     px+=sin(phase*6.283+id*2.3)*.017;
     py+=sin(t*.17+id)*.005;
     float size=lerp(.0011,.0028,hash(float2(id,43)));
     float2 delta=(uv-float2(px,py))*float2(.75,1)/size;
     float radius=dot(delta,delta);
     float core=exp(-radius*1.6)*.55;
     float halo=exp(-radius*.18)*.13;
     float twinkle=.65+.35*sin(t*.55+id*3.7);
     float life=smoothstep(0,.12,phase)*(1-smoothstep(.84,1,phase));
     // The extra High motes are softer than the original twenty-eight.
     mote+=(core+halo)*life*twinkle*(m>=28?.5:1);
    }
    mote*=envelope*cone;
    alpha=saturate(alpha+mote*.75);
    return fixed4(lerp(_Color.rgb,float3(.72,.94,1),saturate(mote*1.8)),alpha);
   }
   ENDCG
  }
 }
 Fallback Off
}
