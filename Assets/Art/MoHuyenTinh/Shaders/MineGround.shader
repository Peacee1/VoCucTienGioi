Shader "TuTien/Mobile/Expedition/MineGround"
{
    Properties { _Rock("Đá phiến",2D)="gray"{} _Path("Đất nén",2D)="gray"{} _Paving("Đá lát",2D)="gray"{} }
    SubShader { Tags {"Queue"="Geometry"} Cull Off ZWrite Off Pass {
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
        struct Vary {float4 vertex:SV_POSITION;float2 p:TEXCOORD0;float bank:TEXCOORD1;};
        sampler2D _Rock,_Path,_Paving;
        Vary vert(Input i){Vary o;o.vertex=UnityObjectToClipPos(i.vertex);o.p=i.vertex.xy;o.bank=i.uv.x;return o;}
        half4 frag(Vary i):SV_Target
        {
            half3 stone=tex2D(_Rock,i.p*.14).rgb;
            half3 dirt=tex2D(_Path,i.p*.11).rgb;
            half3 slab=tex2D(_Paving,i.p*.13).rgb;
            float variation=3*sin(i.p.x*.1)+4*sin(i.p.y*.07);
            half3 land=lerp(dirt*half3(.70,.58,.50),stone*half3(.65,.83,.91),smoothstep(120,188,i.p.y+variation));
            land=lerp(land,stone*half3(.85,.68,1.0),smoothstep(260,330,i.p.y+variation));
            land=lerp(land,slab*half3(.83,.82,.71),smoothstep(380,419,i.p.y+variation));
            half3 deep=half3(.018,.031,.066)+.025*stone;
            half3 cliff=lerp(deep,stone*half3(.30,.36,.49),smoothstep(-9,-1,i.bank));
            land+=half3(.14,.18,.19)*(1-smoothstep(0,1.2,i.bank));
            return half4(lerp(cliff,land,smoothstep(-.35,.35,i.bank)),1);
        }
        ENDHLSL
    }}
}
