using UnityEngine;

public sealed class MobileWorldWingRig : MonoBehaviour
{
    [SerializeField] private SpriteRenderer left, right;
    [SerializeField, Range(0, 60)] private float flapDegrees = 22f;
    [SerializeField, Min(.15f)] private float flapPeriod = 2.4f;
    [SerializeField] private bool flapMotes = true;
    [SerializeField, Min(0)] private float dustRate = 12;
    [SerializeField] private Color moteColor = new(1f, .82f, .48f, .78f);
    private Sprite leftSlice, rightSlice;
    [SerializeField, Range(0, 2)] private float edgeSweepStrength = .72f;
    private ParticleSystem dust;
    private static Material edgeSweepMaterial;
    private MaterialPropertyBlock edgeSweepProperties;
    private static readonly int SweepId = Shader.PropertyToID("_Sweep");
    private static readonly int SweepTintId = Shader.PropertyToID("_SweepTint");
    internal const int DustCapacity = 24;
    private const string MoteArt = "Mobile/UI/Settings/Settings-GoldMote";
    private static Material dustMaterial;
    private static readonly string[] WingColors = {
        "A66DFF","64A9C1","B6384A","B83659","91DDFF","81FFD1","FFB450","C8CFFF","A478FF",
        "FF7046","6CEAC2","E8B465","ADF5FF","E8DFC8","6CCFFF","93ED69","FF82AE","9C94CF",
        "D9A26C","FDF0CF","C281FF","E9FEFF","FF7942","CF9CFF","83CCFF"
    };

    private static Color WingTint(int wingId, Color fallback)
    {
        if (wingId < 1 || wingId > WingColors.Length
            || !ColorUtility.TryParseHtmlString("#" + WingColors[wingId - 1], out var tint))
            return fallback;
        tint.a = fallback.a;
        return tint;
    }

    internal static void SetDustTint(ParticleSystem system, int wingId)
    {
        var rig = SharedPrefab();
        if (!system || !rig) return;
        var main = system.main;
        main.startColor = WingTint(wingId, rig.moteColor);
    }

    private static Material SharedEdgeSweep()
    {
        if (!edgeSweepMaterial)
        {
            var shader = Resources.Load<Shader>("Canh/Shaders/WingEdgeSweep");
            if (shader && shader.isSupported) edgeSweepMaterial = new Material(shader);
        }
        return edgeSweepMaterial;
    }

    internal static Material CreatePreviewEdgeSweep()
    {
        var shared = SharedEdgeSweep();
        return shared ? new Material(shared) : null;
    }

    internal static void ApplyPreviewEdgeSweep(Material material, float time)
    {
        var rig = SharedPrefab();
        if (!rig || !material) return;

        material.SetVector(SweepId, rig.EdgeSweep(time));
    }

    internal static void SetPreviewSweepTint(Material material, int wingId)
    {
        var rig = SharedPrefab();
        if (rig && material) material.SetColor(SweepTintId, WingTint(wingId, rig.moteColor));
    }

    private Vector4 EdgeSweep(float time)
    {
        float part = Mathf.Repeat(time / Mathf.Max(.15f, flapPeriod) + .27f, 1);
        float progress = Mathf.Clamp01(part / .30f);
        float strength = flapDegrees > 0 ? Mathf.Sin(progress * Mathf.PI) * edgeSweepStrength : 0;
        return new Vector4(progress, strength, 0, 0);
    }

    internal static Texture2D LoadMoteTexture() => GameResources.Load<Texture2D>(MoteArt);

    internal static Material DustMaterial()
    {
        if (!dustMaterial && Resources.Load<Shader>("Canh/Shaders/WingDust") is Shader shader && shader)
        {
            dustMaterial = new Material(shader) { name = "Wing Dust (shared)", mainTexture = LoadMoteTexture() };
            dustMaterial.mainTextureOffset = new Vector2(.41f, .41f);
            dustMaterial.mainTextureScale = new Vector2(.18f, .18f);
        }
        return dustMaterial;
    }

    internal static ParticleSystem CreatePreviewDust(Transform parent)
    {
        var rig = SharedPrefab();
        return rig ? rig.CreateDust(parent, 1, true) : null;
    }

    private ParticleSystem CreateDust(Transform parent, float halfWidth, bool preview)
    {
        if (!flapMotes || flapDegrees <= 0) return null;
        var system = new GameObject("Bụi linh quang cánh").AddComponent<ParticleSystem>();
        system.transform.SetParent(parent, false);
        system.transform.localScale = Vector3.one * halfWidth;
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = Mathf.Max(.15f, flapPeriod);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.useUnscaledTime = preview;
        main.maxParticles = DustCapacity;
        main.startColor = moteColor;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.52f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(.016f, .054f);
        main.startSpeed = 0f;
        main.gravityModifier = 0f;
        main.cullingMode = preview ? ParticleSystemCullingMode.AlwaysSimulate : ParticleSystemCullingMode.PauseAndCatchup;

        var emission = system.emission;
        emission.rateOverTime = dustRate;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)5) });
        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = Vector3.up * .14f;
        shape.scale = new Vector3(1.85f, .28f, .02f);

        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.x = new ParticleSystem.MinMaxCurve(-.34f, .34f);
        velocity.y = new ParticleSystem.MinMaxCurve(-.62f, -.31f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = system.noise;
        noise.enabled = true;
        noise.strength = .27f;
        noise.frequency = 1.45f;
        noise.scrollSpeed = .42f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        var fade = system.colorOverLifetime;
        fade.enabled = true;
        fade.color = new ParticleSystem.MinMaxGradient(new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, .16f), new GradientAlphaKey(0, 1) }
        });
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = DustMaterial();
        renderer.enabled = !preview && renderer.sharedMaterial;
        return system;
    }
    private static MobileWorldWingRig sharedPrefab;

    private static MobileWorldWingRig SharedPrefab()
    {
        if (!sharedPrefab)
        {
            var prefab = Resources.Load<GameObject>("Canh/Prefabs/WingRig");
            if (prefab) sharedPrefab = prefab.GetComponent<MobileWorldWingRig>();
        }
        return sharedPrefab;
    }

    public static float UiFlapAngle(float time, float phase, float fallbackDegrees, float fallbackPeriod)
    {
        var rig = SharedPrefab();
        float degrees = rig ? rig.flapDegrees : fallbackDegrees;
        float period = rig ? rig.flapPeriod : fallbackPeriod;
        return Mathf.Sin(time * Mathf.PI * 2f / Mathf.Max(.15f, period) + phase) * degrees;
    }

    public static MobileWorldWingRig Attach(Transform parent, Sprite art, float width, float height, int order, int wingId)
    {
        var prefab = SharedPrefab();
        if (!prefab || !art) return null;
        var rig = Instantiate(prefab, parent, false);
        rig.transform.localPosition = Vector3.up * height;
        rig.Configure(art, width, wingId);
        rig.SetSortingOrder(order);
        return rig;
    }

    private void Configure(Sprite art, float width, int wingId)
    {
        Rect rect = art.rect;
        float midpoint = Mathf.Floor(rect.width * .5f);
        if (midpoint < 1 || !left || !right) return;
        leftSlice = Sprite.Create(art.texture, new Rect(rect.x, rect.y, midpoint, rect.height),
            new Vector2(1f, .5f), width > 0f ? rect.width / width : art.pixelsPerUnit);
        rightSlice = Sprite.Create(art.texture, new Rect(rect.x + midpoint, rect.y, rect.width - midpoint, rect.height),
            new Vector2(0f, .5f), leftSlice.pixelsPerUnit);
        left.sprite = leftSlice;
        right.sprite = rightSlice;
        var sweep = SharedEdgeSweep();
        if (sweep && edgeSweepStrength > 0)
        {
            left.sharedMaterial = right.sharedMaterial = sweep;
            edgeSweepProperties = new MaterialPropertyBlock();
            edgeSweepProperties.SetColor(SweepTintId, WingTint(wingId, moteColor));
        }
        dust = CreateDust(transform, leftSlice.bounds.size.x, false);
        if (dust)
        {
            SetDustTint(dust, wingId);
            dust.Simulate(Mathf.Repeat(Time.time, dust.main.duration), withChildren: false);
            dust.Play();
        }
    }

    public void SetSortingOrder(int order)
    {
        if (left) left.sortingOrder = order;
        if (right) right.sortingOrder = order;
        if (dust) dust.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
    }

    private void LateUpdate()
    {
        if (!left || !right) return;
        float angle = Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(.15f, flapPeriod)) * flapDegrees;
        left.transform.localRotation = Quaternion.Euler(0, angle, 0);
        right.transform.localRotation = Quaternion.Euler(0, -angle, 0);
        if (edgeSweepProperties != null)
        {
            edgeSweepProperties.SetVector(SweepId, EdgeSweep(Time.time));
            left.SetPropertyBlock(edgeSweepProperties);
            right.SetPropertyBlock(edgeSweepProperties);
        }

    }

    private void OnDestroy()
    {
        if (leftSlice) Destroy(leftSlice);
        if (rightSlice) Destroy(rightSlice);
    }
}
