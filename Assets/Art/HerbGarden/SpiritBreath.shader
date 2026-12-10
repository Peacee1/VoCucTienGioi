Shader "Cultivation/Herb Spirit Breath"
{
    Properties
    {
        _Tint ("Spirit pigment", Color) = (.35,1,.85,1)
        _Phase ("Current phase", Float) = 0
        [Enum(Jade,0,Ember,1,Crystal,2,Dew,3,Moon,4)] _Aspect ("Herb aspect", Float) = 0
        _TouchProgress ("Inspection ripple", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Tint;
            float _Phase, _Aspect, _TouchProgress;
            struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Output vert(Input v)
            {
                Output o;
                float4 center=mul(UNITY_MATRIX_MV,float4(0,0,0,1));
                float2 size=float2(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21));
                center.xy+=v.vertex.xy*size;
                o.pos=mul(UNITY_MATRIX_P,center);
                o.uv=v.uv;
                return o;
            }
            float Spark(float2 d)
            {
                float core=exp(-dot(d,d)*9500);
                float rays=exp(-85*(abs(d.x)+abs(d.y)))*(.6+.4*cos(4*atan2(d.y,d.x+.00001)));
                return core+rays;
            }
            float HerbMotes(float2 p,float t)
            {
                float glow=0;
                [unroll] for(int j=0;j<4;j++)
                {
                    float id=j+.5;
                    float life=frac(t*.22+id*.251);
                    float a=6.283*(id*.382+life*.35);
                    float2 d;
                    if (_Aspect<.5) // Jade spirals converge on the bud.
                    {
                        d=p-float2(cos(a),sin(a))*(.88-.58*life);
                        glow+=exp(-length(float2(d.x*62,d.y*75)))*2*sin(life*3.142);
                    }
                    else if (_Aspect<1.5) // Copper embers lift off the caps.
                    {
                        d=p-float2(.42*sin(id*3.7)+.14*sin(7*life+id),-.12+.98*life);
                        glow+=exp(-length(float2(d.x*86,d.y*31)))*2.3*sin(life*3.142);
                    }
                    else if (_Aspect<2.5) // Violet diamond facets orbit the vine.
                    {
                        d=p-float2(.62*cos(a+t*.28),.46*sin(a+t*.28));
                        float diamond=abs(d.x)*1.45+abs(d.y);
                        glow+=(1-smoothstep(.018,.045,diamond))*(.65+.35*cos(t*2+id));
                    }
                    else if (_Aspect<3.5) // Gold dew gathers, hangs, then falls.
                    {
                        d=p-float2(.51*cos(id*2.4),.52-.92*life*life*life);
                        glow+=exp(-length(float2(d.x*58,d.y*46)))*2*sin(life*3.142);
                    }
                    else // Small silver crescents and glints circle the lotus.
                    {
                        d=p-float2(.67*cos(a),.43*sin(a));
                        float disc=1-smoothstep(.034,.045,length(d));
                        float cut=smoothstep(.029,.041,length(d-float2(.017,.009)));
                        glow+=(disc*cut+Spark(d+float2(.042,-.032))*.43)*sin(life*3.142);
                    }
                }
                return glow;
            }
            half4 frag(Output i):SV_Target
            {
                float2 p=i.uv*2-1;
                float t=_Time.y*.72+_Phase;
                float r=length(p);
                float a=atan2(p.y,p.x);
                float wave=.5+.5*sin(t+a*2);
                float vapor=.17*exp(-4*r*r)*(.75+.25*wave);
                float lane=r-(.56+.18*sin(a+t)+.08*sin(2*a-t*.4));
                float tail=pow(saturate(.5+.5*cos(a-t)),3);
                float thread=exp(-abs(lane)*60)*tail*.45;
                // Fine points drift upwards in separate columns and fade at their endpoints.
                float column=floor(i.uv.x*7);
                float cycle=frac(t*.20+frac(column*.618+_Phase));
                float2 delta=float2(frac(i.uv.x*7)-.5-.22*sin(cycle*6.28+column),i.uv.y-cycle);
                float star=exp(-abs(delta.x)*19-abs(delta.y)*97)*sin(3.14159*cycle);
                float falloff=1-smoothstep(.77,.99,r);
                float motes=HerbMotes(p,t);
                float progress=saturate(_TouchProgress);
                float ring=exp(-abs(r-(.18+.69*progress))*54);
                float burst=ring*(.8+.2*cos(a*8))*sin(progress*3.14159);
                half3 hue=lerp(_Tint.rgb,half3(1,.96,.87),saturate(motes)*.45);
                return half4(hue,saturate((vapor+thread+star*.45+motes+burst)*falloff));
            }
            ENDHLSL
        }
    }
}
