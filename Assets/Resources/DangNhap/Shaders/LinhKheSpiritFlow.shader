Shader "TuTienOnline/Mobile/LinhKheSpiritFlow"
{
 Properties {_Tint("Sect color",Color)=(0.12,0.58,1,1) _AbsorptionHeight("Dantian height",Range(0,1))=0.41143}
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend One One
 Pass {
 Tags {"LightMode"="SRPDefaultUnlit"}
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Tint;float _AbsorptionHeight;
 struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
 fixed4 frag(v2f i):SV_Target {
 float2 p=float2((i.uv.x-.5)*1.214,i.uv.y-_AbsorptionHeight);float sum=0;
 for(int stream=0;stream<8;stream++){
 float clock=_Time.y*.19+stream*.125;float age=frac(clock)*1.46;
 float identity=stream*17.31+floor(clock)*43.17;
 float r0=frac(sin(identity+1.7)*43758.5453),r1=frac(sin(identity+8.3)*22578.1459);
 float phase=frac(sin(identity+19.8)*19642.349)*6.2831853;
 float2 origin=float2((r0*2-1)*.48,(r1*2-1)*.40+.12);
 if(length(origin)<.24)origin.x+=(origin.x<0?-.29:.29);
 float2 previous=0;float ribbon=0,halo=0;
 for(int n=0;n<=40;n++){
 float tail=(float)n/40;float travel=age-tail*.38;float u=saturate(travel);
 float pull=1-smoothstep(.10,1,u);float wander=sin(u*3.14159265)*pow(1-u,.65);
 float2 drift=float2(sin(u*(8+r0*8)+phase)*.13+sin(u*21+phase*2)*.045,cos(u*(7+r1*9)+phase)*.12+sin(u*17+phase)*.04);
 float2 flowPosition=origin*pull+drift*wander;
 if(n>0){
 float2 edge=flowPosition-previous;float along=saturate(dot(p-previous,edge)/max(dot(edge,edge),.000001));
 float sampleTail=((float)n-1+along)/40;float sampleTravel=age-sampleTail*.38;
 float envelope=smoothstep(0,.07,sampleTravel)*(1-smoothstep(.85,1,sampleTravel));
 float taper=smoothstep(0,.06,sampleTail)*pow(saturate(1-sampleTail),1.35);
 float headStrength=1+.28*exp(-sampleTail*8);float width=(.009+.014*(1-saturate(sampleTravel)))*taper+.001;
 float d=length(p-previous-edge*along);
 ribbon=max(ribbon,exp(-pow(d/width,2))*taper*envelope*headStrength);
 halo=max(halo,exp(-pow(d/(width*2.6),2))*taper*envelope*.14);
 }previous=flowPosition;
 }sum+=ribbon*.65+halo;
 }return fixed4(_Tint.rgb*sum,1);
 }
 ENDCG
 }
 }
}
