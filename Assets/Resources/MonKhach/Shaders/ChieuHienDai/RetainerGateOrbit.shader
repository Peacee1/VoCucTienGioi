Shader "Cultivation/UI/Retainer Gate Orbit"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Tint ("Gate color", Color) = (.2,.9,.78,1)
        _Phase ("Orbit angle", Float) = 0
        _Intensity ("Cast intensity", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            float4 _Tint,_ClipRect;
            float _Phase,_Intensity;
            Output vert(appdata_base v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.local=v.vertex.xy;
                return o;
            }
            float hashCell(float n){return frac(sin(n*78.233)*4375.854);}
            float fineStroke(float offset,float width,float pixel)
            {
                return saturate((width+.5*pixel-abs(offset))/pixel)
                     * saturate(width*2/pixel);
            }

            float silk(float radius,float angle,float phase,float t,float pixel)
            {
                // Three separated wisps; the strand and its bloom share the same angular envelope.
                const float turn=6.2831853;
                float sector=frac((angle-phase)/turn)*3;
                float seed=hashCell(floor(sector)+12);
                float beat=t*(.85+.45*seed)+turn*seed;
                float center=.5+.09*sin(beat*.63);
                float arc=radians(lerp(26.0,30.0,.5+.5*sin(beat)));
                float u=(frac(sector)-center)*(turn/3)/arc+.5;
                if(u<=0 || u>=1)return 0;
                float envelope=sin(3.14159265*u);
                float taper=envelope*lerp(.55,1.0,u);
                float bend=.013*envelope*sin(5*u-beat)+.006*envelope*sin(9*u+beat*.61);
                float d=radius-(.864+.015*seed+bend);
                float split=.012*envelope*sin(4*u+beat*.72);
                float ink=fineStroke(d,.0055*taper,pixel);
                float fringe=fineStroke(d-split,.0034*taper,pixel);
                return taper*(ink+.43*fringe+.19*exp(-95*abs(d)))*(.76+.24*sin(beat+4*u));
            }

            fixed4 frag(Output i):SV_Target
            {
                float2 p=(i.uv-.5)*2;
                float radius=length(p);
                float pixel=max(.0008,fwidth(radius));
                clip(.104-abs(radius-.884));
                float a=atan2(p.y,p.x+.000001);
                float t=_Time.y;
                float strands=silk(radius,a,_Phase,t,pixel);
                float3 rgb=lerp(_Tint.rgb,float3(.76,1,.89),.30)*strands*.72;

                // One short local flame per quadrant. The four heads never orbit as a group.
                const float quadrant=1.5707963;
                float sector=frac((a-1.0471976)/6.2831853+.125)*4;
                float k=floor(sector);
                float seed=hashCell(k+7);
                float beat=t*(1.3+.5*seed)+k*2.15;
                float localAngle=(frac(sector)-.5)*quadrant-.037*sin(beat);
                float flameLength=.18+.085*seed+.035*_Intensity;
                float u=-localAngle/flameLength;
                float tail=saturate(u);
                float taper=smoothstep(-.14,.03,u)*(1-smoothstep(.10,1,tail));
                float bend=sin(9*tail+.6*sin(beat))*sin(3.14159*tail);
                float spine=radius-(.913+.006*cos(k*2)+.017*bend);
                float fork=sin(3.14159*tail)*(.023+.008*sin(7*tail-beat));
                float flicker=.68+.32*pow(.5+.5*sin(beat+.38*sin(beat*2)),2);
                float fire=taper*(fineStroke(spine,.010*taper,pixel)
                           +.80*fineStroke(spine-fork,.006*taper,pixel)
                           +.58*fineStroke(spine+.7*fork,.005*taper,pixel));
                float head=exp(-length(float2(localAngle*61,spine*100)));
                rgb+=flicker*(float3(1,.48,.12)*fire+float3(1,.87,.60)*head
                              +float3(.45,.21,.05)*taper*exp(-57*abs(spine)));

                // The last few embers separate from each flame as it frays.
                float emberLane=tail*4.0;
                float emberSeed=hashCell(k*5+floor(emberLane));
                float emberArc=(frac(emberLane)-.5)*flameLength*.25;
                float emberOffset=spine-(.013+.024*emberSeed)*sin(3.14159*tail);
                float ember=exp(-length(float2(emberArc*178,emberOffset*330)));
                rgb+=float3(1,.65,.26)*ember*smoothstep(.24,.55,tail)*taper*flicker;
                float cell=frac((a-.04*t)/6.2831853)*93;
                float grain=hashCell(floor(cell));
                float2 delta=float2((frac(cell)-.5)*.060,radius-(.843+.105*grain));
                float twinkle=.5+.5*sin(t*(1+grain)+grain*53);
                float dust=fineStroke(length(delta),.003+.0045*grain,pixel)*(.24+.76*twinkle*twinkle);
                rgb+=lerp(_Tint.rgb,float3(1,.72,.32),grain)*dust*.85;
                #ifdef UNITY_UI_CLIP_RECT
                rgb*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return fixed4(rgb*(1+.25*_Intensity),0);
            }
            ENDCG
        }
    }
}
