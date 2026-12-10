Shader "TuTien/Mobile/Ghost Boat Flames"
{
 Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
  Cull Off
  ZWrite Off
  Blend One OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct App { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
   struct Varying { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
   Varying vert(App v)
   {
    Varying o;
    o.clip = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    o.color = v.color;
    return o;
   }

   float FlameNoise(float x)
   {
    float cell = floor(x);
    float f = frac(x);
    f = f * f * (3 - 2 * f);
    return lerp(frac(sin(cell * 12.9898) * 4375.85),
                frac(sin((cell + 1) * 12.9898) * 4375.85), f);
   }

   float Tongue(float2 p, float time, float height, float width, float lean)
   {
    float y = p.y / height;
    float h = saturate(y);
    // The base stays in the bowl. Irregular ripples travel upward along the tip.
    float noise = FlameNoise(h * 5 - time * 2.2) - .5;
    float bend = h * (lean + .022 * noise + .009 * sin(h * 9 - time * 4));
    float edge = width * (1 - h) * (1 + .64 * h + .16 * noise);
    float shape = 1 - smoothstep(edge * .62, edge + .002, abs(p.x - bend));
    return shape * smoothstep(-.02,.06,y) * (1 - smoothstep(.76,1,y));
   }

   float Flame(float2 uv, float center, float phase, out float core)
   {
    float2 p = uv - float2(center,.518);
    // Skip the noise and shape work outside the two small flame regions.
    if (abs(p.x) > .09 || p.y < -.008 || p.y > .28)
    {
     core = 0;
     return 0;
    }

    float t = _Time.y + phase;
    float height = .16 + .075 * FlameNoise(t * 2.3);
    float lean = .044 * (FlameNoise(t * 2.7 + 23) - .5);
    float main = Tongue(p,t,height,.032,lean);
    float side = Tongue(p - float2(-.014,.012),t + 7,.105 + .052 * FlameNoise(t * 3),.016,-.022);
    float tip = Tongue(p - float2(.019,.018),t + 12,.08 + .05 * FlameNoise(t * 2 + 8),.012,.020);
    core = Tongue(p,t + .2,height * .63,.019,lean * .5);
    return max(core,max(main * .92,max(side * .70,tip * .58)));
   }

   fixed4 frag(Varying i) : SV_Target
   {
    fixed4 boat = tex2D(_MainTex,i.uv);
    float leftCore, rightCore;
    float left = Flame(i.uv,.172,0,leftCore);
    float right = Flame(i.uv,.828,2.2,rightCore);
    float flame = max(left,right);
    float core = max(leftCore,rightCore);
    float3 outer = lerp(float3(.08,.82,1),float3(.08,.37,.92),saturate((i.uv.y-.518)*4));
    float3 fire = lerp(outer,float3(.82,1,1),core);
    float4 result = float4(fire * flame + boat.rgb * boat.a * (1-flame),
                           flame + boat.a * (1-flame));
    return result * float4(i.color.rgb * i.color.a,i.color.a);
   }
   ENDCG
  }
 }
}