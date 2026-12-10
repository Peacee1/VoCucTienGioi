Shader "TuTienOnline/Mobile/LinhKheArray"
{
 Properties {_MainTex("Hand drawn formation",2D)="white"{} _Tint("Sect color",Color)=(0.12,0.58,1,1) _Intensity("Formation intensity",Range(0,2))=0.72}
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off Blend One One
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Tint; float _Intensity;
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
   float ring(float r,float at,float width){return exp(-pow((r-at)/width,2));}
   float4 frag(v2f i):SV_Target
   {
    float2 p=(i.uv-.5)*float2(1.5,1);
    float a=_Time.y*.10,s=sin(a),c=cos(a);
    p=float2(c*p.x-s*p.y,s*p.x+c*p.y);
    fixed4 art=tex2D(_MainTex,p/float2(1.5,1)+.5);
    float pulse=.94+.06*sin(_Time.y*1.2);
    float radius=length(p);
    // Light is premultiplied once: fine ink remains bright through soft alpha.
    float3 ink=art.rgb*art.a*float3(.55,.88,1.25)*1.65;
    float halo=ring(radius,.282,.065)*.24+ring(radius,.282,.022)*.19;
    float inner=exp(-radius*radius*27)*.035;
    float3 emission=(ink+float3(.045,.34,1)*(halo+inner))*pulse;
    float energy=max(emission.r,max(emission.g,emission.b));
    return float4(_Tint.rgb*energy*_Intensity,1);
   }
   ENDCG
  }
 }
}
