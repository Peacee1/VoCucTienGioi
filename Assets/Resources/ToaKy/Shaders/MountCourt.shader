Shader "TuTien/Mobile/Mount Court" {
 Properties { [PerRendererData] _MainTex ("Court",2D)="white" {} }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
 V vert(appdata_full v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.color=v.color;return o;}
 sampler2D _MainTex;
 fixed4 frag(V i):SV_Target {
 float2 uv=i.uv;
 fixed4 col=tex2D(_MainTex,uv);
 float2 p=uv*float2(23,14); p.y-=_Time.y*.12;
 float2 cell=floor(p);
 float seed=frac(sin(dot(cell,float2(12.9898,78.233)))*43758.5453);
 float2 d=frac(p)-float2(.5+.26*sin(seed*41+_Time.y*.35),.5);
 float spark=saturate(1-dot(d,d)*190)*smoothstep(.72,.96,seed)*(.5+.5*sin(seed*23+_Time.y*1.3));
 col.rgb+=spark*float3(.85,.64,.28);
 col.rgb *= .91 + .09 * smoothstep(.52,.78,uv.y);
 return col*i.color;
 }
 ENDCG
 }
 }
}
