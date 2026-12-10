Shader "TuTien/Mobile/Spirit Roots/Screen Motes"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Brightness ("Brightness", Range(0,1)) = .72
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Brightness;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Varying vert(Input v)
            {
                Varying o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o;
            }
            half Around(float2 uv, float2 center)
            {
                float2 delta = (uv-center)*float2(1.78,1);
                return 1-smoothstep(.084,.125,length(delta));
            }
            half4 frag(Varying i):SV_Target
            {
                float2 grid = i.uv*float2(15,27);
                float2 cell = floor(grid);
                float seed = frac(sin(dot(cell,float2(27.31,91.73)))*4371.31);
                float clock = _Time.y*(.17+seed*.14)+seed*17;
                float phase = frac(clock);
                float cycle = floor(clock);
                float2 scatter = frac(sin(float2(seed*71+cycle*4.31,seed*19+cycle*8.71))*421.73);
                float2 direction = frac(sin(float2(cycle*13.7+seed*17,cycle*5.3+seed*79))*3218.51)-.5;
                float2 center = .28+scatter*.43 + direction*phase*.39
                    + .064*float2(sin(phase*9+seed*32),cos(phase*7+seed*21));
                float dist = length(frac(grid)-center);
                half life = smoothstep(.04,.31,phase)*(1-smoothstep(.55,.98,phase));
                half core = 1-smoothstep(.013,.054,dist);
                half halo = 1-smoothstep(.021,.129,dist);
                half kim = Around(i.uv,float2(.50,.793));
                half moc = Around(i.uv,float2(.196,.680));
                half thuy = Around(i.uv,float2(.802,.680));
                half hoa = Around(i.uv,float2(.242,.485));
                half tho = Around(i.uv,float2(.758,.485));
                half local = saturate(kim+moc+thuy+hoa+tho);
                half density = step(lerp(.89,.54,local),seed);
                half alpha = (core*.8+halo*.19)*life*density*_Brightness;
                half3 tint = lerp(half3(.47,.87,1),half3(1,.86,.54),scatter.x);
                half3 elemental = kim*half3(1,.89,.60) + moc*half3(.45,1,.50)
                    + thuy*half3(.39,.80,1) + hoa*half3(1,.48,.22) + tho*half3(1,.76,.32);
                return half4(lerp(tint,elemental/max(local,.001),local),alpha*i.color.a);
            }
            ENDCG
        }
    }
}
