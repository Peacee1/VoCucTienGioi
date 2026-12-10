Shader "TuTien/Mobile/UI/LivestreamOrbit"
{
 Properties { [PerRendererData] _MainTex("Texture",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _StencilComp("Stencil Comparison",Float)=8 _Stencil("Stencil ID",Float)=0 _StencilOp("Stencil Operation",Float)=0 _StencilWriteMask("Stencil Write Mask",Float)=255 _StencilReadMask("Stencil Read Mask",Float)=255 _ColorMask("Color Mask",Float)=15 }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float4 local:TEXCOORD1; };
   sampler2D _MainTex;
   fixed4 _Color;float4 _ClipRect;
   v2f vert(appdata v){v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
   fixed4 frag(v2f i):SV_Target
   {
    float2 p = i.uv - .5;
    float radius = length(p);
    // The outer gold stroke on the 256 px badge is centred at radius 114 px.
    float edge = abs(radius - 114.0 / 256.0);
    float phase = _Time.y * 2.4;
    float2 head = float2(sin(phase), cos(phase));
    float2 direction = p / max(radius, .001);
    float facing = dot(direction, head);
    float behind = dot(direction, float2(-head.y, head.x));
    float trail = smoothstep(-.28, .995, facing) * smoothstep(-.055, .055, behind);
    float2 delta = p - head * (114.0 / 256.0);
    float spot = 1 - smoothstep(.002, .027, length(delta));
    // Two tapered rays catch the bezel like a glint on polished metal.
    float2 rays = abs(delta);
    float glint = saturate(1 - min(rays.x * 190 + rays.y * 22, rays.y * 190 + rays.x * 22));
    float halo = (1 - smoothstep(.005, .036, edge)) * (.06 + .40 * trail);
    float core = (1 - smoothstep(.002, .012, edge)) * trail * .85;
    float spark = saturate(spot + glint);
    fixed4 c = tex2D(_MainTex, i.uv);
    float glow = saturate(halo + core + spark);
    float alpha = glow + c.a * (1 - glow);
    float3 gold = lerp(float3(1, .65, .17), float3(1, .98, .79), saturate(core + spark));
    c.rgb = (gold * glow + c.rgb * c.a * (1 - glow)) / max(alpha, .001);
    c.a = alpha;
    c *= i.color;
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    return c;
   }
   ENDCG
  }
 }
}
