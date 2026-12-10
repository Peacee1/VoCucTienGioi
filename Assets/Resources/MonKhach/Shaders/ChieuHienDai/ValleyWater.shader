Shader "Cultivation/UI/ValleyWater" {
    Properties { [PerRendererData] _MainTex ("Texture", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 col:COLOR; };
            Varyings vert(Input v) { Varyings o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.col=v.color; return o; }
            fixed4 frag(Varyings i):SV_Target {
                float2 uv=i.uv;
                float depth=saturate((.41-uv.y)/.41);
                float t=_Time.y*.65;
                float bend=sin(uv.x*38+uv.y*24-t)*.28+sin(uv.x*63+t*.7)*.12;
                float wave=sin(uv.y*220+bend*5+t*3);
                float breaks=sin(uv.x*56+uv.y*45-t*1.5)*.5+.5;
                float glint=smoothstep(.77,.98,wave)*smoothstep(.47,.82,breaks);
                float3 c=lerp(float3(.48,.74,.70),float3(.25,.58,.58),depth);
                c+=glint*lerp(.09,.29,depth);
                return fixed4(c*i.col.rgb,1);
            }
            ENDCG
        }
    }
}