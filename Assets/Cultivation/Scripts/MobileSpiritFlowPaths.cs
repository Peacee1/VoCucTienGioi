using UnityEngine;

// Eight authored paths, sampled once and shared by all cultivation effects.
// Each light head moves first, and TrailRenderer records only its actual movement.
public sealed class MobileSpiritFlowPaths : MonoBehaviour
{
    static float Frac(float value){return value-Mathf.Floor(value);}
    static Vector2 Point(int path,float u)
    {
        // Original drifting-gust shape, baked once instead of recalculated per pixel.
        float identity=path*17.31f;
        float r0=Frac(Mathf.Sin(identity+1.7f)*43758.5453f);
        float r1=Frac(Mathf.Sin(identity+8.3f)*22578.1459f);
        float phase=Frac(Mathf.Sin(identity+19.8f)*19642.349f)*6.2831853f;
        Vector2 origin=new Vector2((r0*2-1)*.48f,(r1*2-1)*.40f+.12f);
        if(origin.magnitude<.24f)origin.x+=origin.x<0?-.29f:.29f;
        // A broad cubic bend keeps continuous direction, without tight oscillations.
        Vector2 tangent=new Vector2(-origin.y,origin.x);
        float direction=path%2==0?1:-1;
        Vector2 c1=origin*.78f+tangent*direction*.55f;
        Vector2 c2=origin*.22f-tangent*direction*.22f;
        float v=1-u;
        return v*v*v*origin+3*v*v*u*c1+3*v*u*u*c2;
    }
    const int Samples=256;
    static Vector2[,] cached;
    readonly TrailRenderer[] trails=new TrailRenderer[8];
    readonly Transform[] heads=new Transform[8];
    readonly SpriteRenderer[] dots=new SpriteRenderer[8];
    readonly int[] cycles=new int[8];
    Material trailMaterial;
    Material headMaterial;
    static Sprite dotSprite;
    float absorption;
    float elapsed;
    bool ready;
    int activeStreams=8;
    [SerializeField] bool focusMode;
    const float Birth=.18f, Flight=3.6f, Period=5.5f;
    void OnEnable()
    {
        MobileGraphicsSettings.Changed-=ApplyGraphics;
        MobileGraphicsSettings.Changed+=ApplyGraphics;
        ApplyGraphics(MobileGraphicsSettings.Current);
        // Hot reload resets static caches and nonserialized arrays, but keeps children alive.
        EnsurePaths();
        ready=false;
        var source=GetComponent<MeshRenderer>();
        if(source&&source.sharedMaterial)Initialize(source.sharedMaterial);
    }
    static void EnsurePaths()
    {
        if(cached!=null)return;
        cached=new Vector2[8,Samples+1];
        for(int k=0;k<8;k++)for(int n=0;n<=Samples;n++)cached[k,n]=Point(k,n/(float)Samples);
    }
    public void Initialize(Material material)
    {
        if(!material)return;
        EnsurePaths();
        if(ready&&trailMaterial)return;
        var source=GetComponent<MeshRenderer>();if(source)source.enabled=false;
        bool recovered=true;
        for(int k=0;k<8;k++)
        {
            heads[k]=transform.Find("Spirit head "+k);
            trails[k]=heads[k]?heads[k].GetComponent<TrailRenderer>():null;
            dots[k]=heads[k]?heads[k].GetComponent<SpriteRenderer>():null;
            if(!trails[k]||!dots[k])recovered=false;
        }
        if(recovered&&trails[0].sharedMaterial)
        {
            absorption=material.GetFloat("_AbsorptionHeight");
            trailMaterial=trails[0].sharedMaterial;
            ConfigureRoundHeads();
            for(int k=0;k<8;k++){trails[k].emitting=false;trails[k].Clear();cycles[k]=-1;}
            ConfigureRoundHeads();
        elapsed=0;ready=true;SetFocused(focusMode);return;
        }
        for(int k=0;k<8;k++)if(heads[k])
        {
            heads[k].gameObject.SetActive(false);Destroy(heads[k].gameObject);
            heads[k]=null;trails[k]=null;dots[k]=null;
        }
        if(trailMaterial)Destroy(trailMaterial);
        absorption=material.GetFloat("_AbsorptionHeight");
        var shader=GameResources.Load<Shader>("Mobile/Entry/SpiritTrail");
        if(!shader)return;
        trailMaterial=new Material(shader);trailMaterial.color=material.GetColor("_Tint");
        if(!dotSprite)
        {
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);
            texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){
                float d=new Vector2((x-15.5f)/15.5f,(y-15.5f)/15.5f).sqrMagnitude;
                texture.SetPixel(x,y,new Color(1,1,1,Mathf.Exp(-d*7)*(1-Mathf.SmoothStep(.65f,1,d))));}
            texture.Apply(false,true);
            dotSprite=Sprite.Create(texture,new Rect(0,0,32,32),new Vector2(.5f,.5f),32);
        }
        for(int k=0;k<8;k++)
        {
            var head=new GameObject("Spirit head "+k);head.transform.SetParent(transform,false);heads[k]=head.transform;
            var dot=head.AddComponent<SpriteRenderer>();dots[k]=dot;dot.sprite=dotSprite;dot.color=material.GetColor("_Tint");dot.sortingOrder=12006;head.transform.localScale=Vector3.one*.025f;
            var trail=head.AddComponent<TrailRenderer>();trails[k]=trail;trail.sharedMaterial=trailMaterial;
            trail.time=1.15f;trail.minVertexDistance=.004f;trail.numCornerVertices=8;trail.numCapVertices=12;
            trail.alignment=LineAlignment.View;trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;trail.receiveShadows=false;
            trail.sortingOrder=12005;trail.widthMultiplier=.052f*transform.lossyScale.y;
            trail.widthCurve=new AnimationCurve(new Keyframe(0,.65f),new Keyframe(.18f,.5f),new Keyframe(1,.12f));
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.7f,0),new GradientAlphaKey(.45f,.25f),new GradientAlphaKey(0,1)});trail.colorGradient=gradient;
            trail.emitting=false;cycles[k]=-1;
        }
        ConfigureRoundHeads();
        elapsed=0;ready=true;SetFocused(focusMode);
    }
    void Update()
    {
        if(!ready||!trailMaterial||!focusMode)return;
        EnsurePaths();
        // Avoid a large position jump after a stalled frame or script reload.
        elapsed+=Mathf.Min(Time.deltaTime,.05f);
        for(int k=0;k<activeStreams;k++)
        {
            if(!heads[k]||!trails[k]||!dots[k])
            {
                ready=false;
                var source=GetComponent<MeshRenderer>();
                if(source&&source.sharedMaterial)Initialize(source.sharedMaterial);
                return;
            }
            float clock=elapsed-k*.42f;
            if(clock<0){dots[k].enabled=false;trails[k].emitting=false;continue;}
            int cycle=Mathf.FloorToInt(clock/Period);
            float age=clock-cycle*Period;
            float u=Mathf.Clamp01((age-Birth)/Flight);
            float f=u*Samples;int n=Mathf.Min(Samples-1,Mathf.FloorToInt(f));
            Vector2 p=Vector2.Lerp(cached[k,n],cached[k,n+1],f-n);
            bool newborn=cycles[k]!=cycle;
            if(newborn)trails[k].emitting=false;
            heads[k].localPosition=new Vector3(p.x/1.214f,p.y+absorption-.5f,0);
            if(newborn)
            {
                // Teleport while not emitting, THEN clear at the new position.
                // Keep emission off this frame so no segment connects two births.
                trails[k].Clear();cycles[k]=cycle;
            }
            trails[k].emitting=!newborn&&age>Birth&&age<Birth+Flight;
            dots[k].enabled=age<Birth+Flight;
            Color c=dots[k].color;
            c.a=Mathf.SmoothStep(0,1,age/Birth)*(1-Mathf.SmoothStep(.88f,1,u));
            dots[k].color=c;
        }
    }
    void ConfigureRoundHeads()
    {
        var shader=GameResources.Load<Shader>("Mobile/Entry/SpiritHead");
        if(shader&&!headMaterial)headMaterial=new Material(shader);
        for(int k=0;k<8;k++)
        {
            if(dots[k]&&headMaterial)dots[k].sharedMaterial=headMaterial;
            if(trails[k])
            {
                trails[k].numCornerVertices=8;trails[k].numCapVertices=12;
                trails[k].widthMultiplier=.052f*transform.lossyScale.y;
                trails[k].widthCurve=new AnimationCurve(new Keyframe(0,.65f),new Keyframe(.18f,.5f),new Keyframe(1,.12f));
            }
        }
    }
    public void SetFocused(bool value)
    {
        focusMode=true;
        var source=GetComponent<MeshRenderer>();if(source)source.enabled=false;
        elapsed=0;
        for(int k=0;k<8;k++)
        {
            if(trails[k]){trails[k].emitting=false;trails[k].Clear();}
            if(dots[k])dots[k].enabled=false;
            if(heads[k])heads[k].gameObject.SetActive(k<activeStreams);
            cycles[k]=-1;
        }
    }
    void ApplyGraphics(MobileGraphicsConfig.Preset preset)
    {
        activeStreams=Mathf.Clamp(preset.spiritStreams,0,8);
        for(int k=0;k<8;k++)
        {
            bool visible=k<activeStreams;
            if(!visible){if(trails[k]){trails[k].emitting=false;trails[k].Clear();}if(dots[k])dots[k].enabled=false;}
            if(heads[k])heads[k].gameObject.SetActive(visible);
        }
    }
    void OnDisable(){MobileGraphicsSettings.Changed-=ApplyGraphics;}
    void OnDestroy(){if(trailMaterial)Destroy(trailMaterial);if(headMaterial)Destroy(headMaterial);}
}
