Shader "TuTien/Mobile/Huyen Tinh/Jade Flow"
{
Properties
{
    [PerRendererData] _MainTex ("UI Texture",2D)="white" {}
    _Flow ("Brightness",Range(0,1))=.8
}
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
        half _Flow;
        half softBand(float distanceToCenter, float width)
        {
            float d = distanceToCenter / width;
            return exp2(-2.4 * d * d);
        }

        half wake(float angle, float head, float direction)
        {
            float offset = (angle - head) * direction;
            // Two lobes give each ribbon a soft leading edge and a longer wake.
            half front = pow(saturate(.5 + .5 * cos(offset)), 11);
            half tail = pow(saturate(.5 + .5 * cos(offset + .63)), 5);
            return saturate(front * .66 + tail * .46);
        }

        fixed4 frag(Output i):SV_Target
        {
            float2 p = (i.uv - .5) * 2;
            float r = length(p);
            float a = atan2(p.y, p.x);
            float t = _Time.y;

            float innerRadius = .646 + .035 * sin(a * 3 - t * .75);
            float outerRadius = .757 + .024 * sin(a * 4 + t * .61);
            half jade = wake(a, t * 1.07, 1)
                * (softBand(r - innerRadius, .023) * .65 + softBand(r - innerRadius, .067) * .32);
            half gold = wake(a, -t * .77 - 2.7, -1)
                * (softBand(r - outerRadius, .019) * .53 + softBand(r - outerRadius, .052) * .21);

            float phase = frac(t * .43);
            half life = smoothstep(0, .19, phase) * (1 - smoothstep(.47, 1, phase));
            half wave = softBand(r - lerp(.14, .72, phase), lerp(.029, .064, phase)) * life * .37;
            half breathing = (.16 + .13 * (.5 + .5 * sin(t * 2.1))) * softBand(r, .24);

            half spokes = pow(saturate(.5 + .5 * cos((a - 1.570796) * 6)), 18);
            half travel = .5 + .5 * cos(r * 21 - t * 3.3);
            half uplink = spokes * travel * travel * smoothstep(.14, .28, r) * (1 - smoothstep(.56, .76, r));

            float orbit = a + t * .43;
            float track = floor((orbit + 3.141593) * 3.81972);
            float seed = frac(sin(track * 32.71) * 4221.3);
            float drift = frac(t * (.21 + seed * .18) + seed * 17);
            half fade = smoothstep(0, .22, drift) * (1 - smoothstep(.58, 1, drift));
            half mote = softBand(r - (.27 + drift * .54), .013)
                * pow(saturate(.5 + .5 * cos(orbit * 24)), 16) * fade * .32;

            fixed4 dial = tex2D(_MainTex, float2(.5 + (i.uv.x - .5) * .6666667, i.uv.y));
            float radius = .88 + .092 * pow(saturate(.5 + .5 * cos((a - 1.570796) * 6)), 24);
            half coverage = 1 - smoothstep(radius - .012, radius + .012, r);
            half3 light = half3(.23, .89, .77) * (jade + breathing + wave + uplink * .22)
                + half3(1, .78, .42) * (gold + mote);
            half3 lit = dial.rgb + (1 - dial.rgb * .65) * light * _Flow;
            return half4(lit * i.color.rgb, coverage * i.color.a);
        }
        ENDCG
    }
}
}
