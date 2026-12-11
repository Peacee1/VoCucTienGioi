using UnityEngine;

// The four portrait blades share one transparent view of the animated prefab.
public sealed class GiaoLongSwordPortrait : MonoBehaviour
{
    GameObject stage;
    Camera capture;
    public RenderTexture Frame { get; private set; }

    public float HeightScale { get; private set; } = 1f;
    public Vector2 BladePivot { get; private set; } = new Vector2(.5f,.5f);
    SpiritSwordAura aura;

    public void Initialize(SpiritSwordAura prefab, bool showTail = true)
    {
        if (!prefab || Frame) return;
        stage = new GameObject("Giao Long portrait stage");
        stage.transform.position = new Vector3(-3000f, -3000f, 0f);
        aura = Instantiate(prefab, stage.transform, false);
        if (!aura || !aura.Blade) return;
        aura.SetPortraitTailVisible(showTail);
        if (aura.FlightTrail) aura.FlightTrail.enabled = false;
        var bounds = aura.Blade.bounds;
        foreach (var renderer in aura.GetComponentsInChildren<Renderer>())
            if (renderer.enabled && !(renderer is TrailRenderer)) bounds.Encapsulate(renderer.bounds);
        float height = Mathf.Max(.1f, bounds.size.y * 1.06f);
        float aspect = Mathf.Max(.25f, bounds.size.x * 1.15f / height);
        HeightScale = height / aura.Blade.bounds.size.y;
        var offset = aura.Blade.bounds.center - bounds.center;
        BladePivot = new Vector2(.5f + offset.x / (height * aspect), .5f + offset.y / height);
        Frame = new RenderTexture(Mathf.CeilToInt(256 * aspect), 256, 24, RenderTextureFormat.ARGB32)
        {
            name = "Phi kiếm Giao Long",
            filterMode = FilterMode.Bilinear
        };
        capture = new GameObject("Sword portrait camera").AddComponent<Camera>();
        capture.transform.SetParent(stage.transform, false);
        capture.transform.position = bounds.center - Vector3.forward * (bounds.extents.z + 10f);
        capture.orthographic = true;
        capture.orthographicSize = height * .5f;
        capture.clearFlags = CameraClearFlags.SolidColor;
        capture.backgroundColor = Color.clear;
        capture.allowHDR = false;
        capture.allowMSAA = false;
        capture.farClipPlane = 20f + bounds.size.z;
        capture.targetTexture = Frame;
        capture.aspect = aspect;
        stage.SetActive(isActiveAndEnabled);
    }

    void Update() { if (aura) aura.AnimateInkTail(); }

    void OnEnable() { if (stage) stage.SetActive(true); }
    void OnDisable() { if (stage) stage.SetActive(false); }

    void OnDestroy()
    {
        if (capture) capture.targetTexture = null;
        if (stage) Destroy(stage);
        if (Frame) { Frame.Release(); Destroy(Frame); }
    }
}
