Shader "Cultivation/Jade Garden"
{
    Properties
    {
        _MainTex ("Botanical pigments", 2D) = "white" {}
        _Wind ("Breeze", Float) = .035
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Wind;
            struct Vertex { float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; float height:TEXCOORD2; };
            Varying vert(Vertex v)
            {
                Varying o;
                float3 world = mul(unity_ObjectToWorld,v.pos).xyz;
                float tip = saturate(v.pos.y);
                world.x += tip * tip * _Wind * (sin(_Time.y*1.25 + world.z) + .27*sin(_Time.y*2.1 + world.x));
                o.pos = UnityWorldToClipPos(world);
                o.uv = v.uv;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.height = tip;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                half3 pigment = tex2D(_MainTex,i.uv).rgb;
                half3 n = normalize(i.normal);
                half3 view = normalize(UNITY_MATRIX_V[2].xyz);
                n *= dot(n,view)<0 ? -1 : 1;
                half3 sun = normalize(half3(-.55,.8,-.4));
                half diffuse = saturate(dot(n,sun)*.65+.35);
                half3 ambient = lerp(half3(.44,.49,.39),half3(1.05,1.00,.87),diffuse);
                half outline = smoothstep(.02,.3,abs(dot(n,view)));
                half glint = pow(saturate(dot(n,normalize(sun+view))),16);
                half3 color = pigment * ambient * lerp(.82,1.0,i.height) * lerp(.79,1.0,outline);
                // Sculpted accents store their pigment band outside the botanical atlas.
                if (i.uv.x >= 2)
                {
                    int band = (int)floor(i.uv.x);
                    float2 uv = float2(frac(i.uv.x),i.uv.y);
                    half3 ink = half3(.44,.20,.044);
                    half3 shine = half3(1,.79,.30);
                    if (band == 3) { ink=half3(.012,.27,.24); shine=half3(.47,1,.81); }
                    if (band == 4) { ink=half3(.39,.012,.043); shine=half3(1,.48,.07); }
                    if (band == 5) { ink=half3(.12,.018,.32); shine=half3(.80,.59,1); }
                    if (band == 6) { ink=half3(.19,.30,.56); shine=half3(.94,.99,1); }
                    if (band == 7) { ink=half3(.49,.18,.025); shine=half3(1,.88,.35); }
                    float facing = saturate(dot(n,view));
                    float flame = .5+.5*cos(uv.x*31.416 + uv.y*4.3);
                    float relief = pow(flame,6)*sin(uv.y*3.14159);
                    float breathe=.86+.14*sin(_Time.y*1.5 + band + uv.y*3.4);
                    float longitude=.5+.5*cos((uv.x-.34)*6.283);
                    float volume=sin(uv.y*3.14159)*(.21+.79*longitude);
                    float brush=tex2D(_MainTex,float2((.035+.93*uv.x)/3,(1.03+.94*uv.y)/2)).g;
                    float ribbon=pow(saturate(.5+.5*cos(uv.x*18.85+uv.y*8+1.4*sin(uv.y*6))),13);
                    float value=saturate(.035+.21*diffuse+.43*volume+.14*relief+.14*brush);
                    half3 enamel=lerp(ink*.68,shine,value*value);
                    enamel+=shine*ribbon*.20*sin(uv.y*3.14159);
                    color = enamel*(.59+.41*facing) + shine*(glint*.15+.09*pow(1-facing,2)+relief*.09)*breathe;
                }
                // Pull the shadow planes toward the moss and umber pigments of the garden plate.
                half luma = dot(color, half3(.24,.64,.12));
                half paper = saturate(1.0 - diffuse) * .13 + .07;
                color = lerp(color, luma * half3(1.03,1.00,.86), paper);
                color *= lerp(.76,1.0,smoothstep(0,.44,i.height));
                return half4(color + glint * half3(.036,.031,.018),1);
            }
            ENDHLSL
        }
    }
}