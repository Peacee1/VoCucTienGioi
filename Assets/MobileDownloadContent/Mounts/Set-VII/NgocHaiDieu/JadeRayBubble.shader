Shader "TuTien/JadeRayBubble"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            Output vert(Input v) { Output o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(Output i):SV_Target {
                float2 p=i.uv*2-1;
                float r=length(p);
                float edge=(1-smoothstep(.82,1,r))*smoothstep(.57,.84,r);
                float shine=1-smoothstep(.10,.25,length(p-float2(-.36,.43)));
                float alpha=.09*(1-smoothstep(.75,1,r))+.70*edge+.9*shine;
                return fixed4(lerp(i.color.rgb,1,shine), saturate(alpha)*i.color.a);
            }
            ENDCG
        }
    }
}
