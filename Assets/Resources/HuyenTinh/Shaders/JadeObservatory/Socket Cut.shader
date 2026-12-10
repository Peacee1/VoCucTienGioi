Shader "TuTien/Mobile/Huyen Tinh/Socket Cut"
{
Properties { [PerRendererData] _MainTex ("Facets",2D)="black" {} }
SubShader
{
    Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane"}
    Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
    Blend SrcAlpha OneMinusSrcAlpha
    Pass
    {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
        struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
        Output vert(Input v)
        {
            Output o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o;
        }
        sampler2D _MainTex;
        fixed4 frag(Output i):SV_Target
        {
            float2 p=(i.uv-.5)*2;
            float2 q=abs(p);
            float edge=max(q.x*1.1547,q.y+q.x*.57735);
            float aa=max(fwidth(edge),.002);
            half alpha=1-smoothstep(.92-aa,.92+aa,edge);
            half bezel=smoothstep(.80-aa,.84+aa,edge);
            half ridge=1-smoothstep(0,aa*2+.014,abs(edge-.875));
            half3 gold=lerp(half3(.20,.12,.07),half3(.95,.74,.38),ridge*(.77+.21*p.y));
            fixed4 art=tex2D(_MainTex,i.uv);
            half3 facets=lerp(half3(.028,.09,.105),art.rgb*i.color.rgb,art.a);
            // Bright painted facets catch the light at slightly different angles.
            half value=max(art.r,max(art.g,art.b));
            half facetMask=smoothstep(.24,.88,value);
            half tilt=dot(art.rgb,half3(.19,-.11,.08));
            float travel=frac(_Time.y*.32);
            float distanceToLight=abs(dot(p,float2(.72,.48))+tilt+.14*value-lerp(-1.10,1.23,travel));
            half sheen=1-smoothstep(0,.32,distanceToLight);
            half glint=1-smoothstep(0,.13,distanceToLight);
            half falloff=1-smoothstep(.68,.83,edge);
            half3 tint=lerp(art.rgb*i.color.rgb,half3(1,.98,.94),.60);
            facets+=tint*((.23*sheen+.32*glint)*lerp(.48,1,facetMask)*falloff*art.a);
            return half4(lerp(facets,gold,bezel),alpha*i.color.a);
        }
        ENDCG
    }
}
}
