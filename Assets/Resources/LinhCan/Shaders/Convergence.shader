Shader "TuTien/Mobile/Spirit Roots/Convergence"
{
    Properties
    {
        [PerRendererData] _MainTex ("Formation", 2D) = "white" {}
        _Intensity ("Jade light", Range(0, 1)) = .5
        _Speed ("Flow speed", Range(0, 2)) = .65
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half _Intensity, _Speed;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Varying vert(Input v)
            {
                Varying o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o;
            }
            half Ribbon(float2 p, float2 source, float2 heart, float bend, float time)
            {
                float2 ray = heart - source;
                float lengthSquared = dot(ray, ray);
                float2 normal = float2(-ray.y, ray.x) * rsqrt(lengthSquared);
                float u = saturate(dot(p - source, ray) / lengthSquared);
                float arc = 4 * u * (1 - u);
                float curl = arc * (bend + .014 * sin(9*u - time*2));
                float distance = abs(dot(p - source, normal) - curl);
                float width = lerp(.018, .007, u);
                half veil = saturate(1 - distance / width);
                half filament = saturate(1 - distance / (width*.27));
                half pulse = .2 + .8 * smoothstep(.25, .99, .5 + .5*cos(22*u - time*5));
                half ends = smoothstep(0,.10,u) * (1-smoothstep(.81,1,u));
                return ends * (veil*veil*.42 + filament*pulse*.58) * pulse;
            }

            half WaterRipple(float2 uv, float phase)
            {
                float2 p = (uv - float2(.50,.175))*float2(1,4.6);
                float radius = .046 + phase*.345;
                float edge = length(p) - radius;
                // A narrow crest and a softer wake follow the water plane.
                float width = lerp(.006,.013,phase);
                half crest = 1-smoothstep(width*.26,width,abs(edge));
                half wake = 1-smoothstep(width,width*3,abs(edge+width*.8));
                half life = smoothstep(0,.13,phase)*(1-smoothstep(.40,1,phase));
                half shimmer = .65+.35*sin(p.x*38+p.y*16+phase*8);
                half foreground = lerp(.45,1,smoothstep(-.01,.12,-p.y));
                return (crest*.55+wake*.20)*life*shimmer*foreground;
            }
            half4 frag(Varying i):SV_Target
            {
                half4 art = tex2D(_MainTex, i.uv);
                float2 heart = float2(.50,.45);
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                half3 flow =
                    Ribbon(uv,float2(.50,.84),heart, .064,t)*half3(1,.88,.54) +
                    Ribbon(uv,float2(.20,.67),heart,-.059,t+.8)*half3(.46,1,.65) +
                    Ribbon(uv,float2(.80,.67),heart, .059,t+1.9)*half3(.40,.80,1) +
                    Ribbon(uv,float2(.24,.26),heart, .060,t+3.1)*half3(1,.58,.35) +
                    Ribbon(uv,float2(.76,.26),heart,-.060,t+4.0)*half3(1,.78,.39);
                float r = length((uv-heart)*float2(1.062,1));
                float waveTime = t*.55;
                half ripple = WaterRipple(uv,frac(waveTime)) +
                              WaterRipple(uv,frac(waveTime+.5));
                half glow = (1-smoothstep(0,.075,r)) * (.45+.2*sin(t*3));
                half3 light = saturate(_Intensity * (flow + half3(.35,1,.83)*glow + half3(.46,.88,1)*ripple));
                art.rgb += (1-art.rgb)*light;
                return art * i.color;
            }
            ENDCG
        }
    }
}
