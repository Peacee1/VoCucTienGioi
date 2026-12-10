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

    private const float HallSwordScale = 3f;
    private Vector2 orbitRadii;
    private bool hasFlightPose;

    public void Initialize(SpiritSwordAura prefab, float orbitAspect = 0f)
    {
        if (!prefab || Frame) return;
        stage = new GameObject("Giao Long portrait stage");
        stage.transform.position = new Vector3(-3000f, -3000f, 0f);
        aura = Instantiate(prefab, stage.transform, false);
        if (!aura || !aura.Blade) return;
        bool orbit = orbitAspect > 0f;
        if (orbit)
            aura.transform.localScale *= HallSwordScale * ExpeditionPlayerVisual.SwordHeight / aura.Blade.sprite.bounds.size.y;
        else
            aura.ShowPortraitTail();
        var bounds = aura.Blade.bounds;
        foreach (var renderer in aura.GetComponentsInChildren<Renderer>())
            if (renderer.enabled && !(renderer is TrailRenderer)) bounds.Encapsulate(renderer.bounds);
        float height = Mathf.Max(.1f, bounds.size.y * 1.06f);
        float aspect = Mathf.Max(.25f, bounds.size.x * 1.15f / height);
        HeightScale = height / aura.Blade.bounds.size.y;
        var offset = aura.Blade.bounds.center - bounds.center;
        BladePivot = new Vector2(.5f + offset.x / (height * aspect), .5f + offset.y / height);
        if (orbit)
        {
            height = ExpeditionPlayerVisual.SwordHeight / .14f;
            aspect = orbitAspect;
            // The hall blade is larger and circles more slowly than an expedition strike.
            var trail = aura.FlightTrail;
            if (trail)
            {
                trail.time = 1.1f;
                trail.widthMultiplier = Mathf.Clamp(trail.widthMultiplier * HallSwordScale, height * .025f, height * .12f);
                trail.minVertexDistance = height / 512f;
                trail.numCornerVertices = 3;
                trail.enabled = true;
                trail.emitting = false;
                trail.Clear();
            }
            Vector2 pivotOffset = bounds.center - aura.transform.position;
            Vector2 extents = bounds.extents;
            float clearance = new Vector2(Mathf.Abs(pivotOffset.x) + extents.x,
                Mathf.Abs(pivotOffset.y) + extents.y).magnitude + height * .01f;
            Vector2 halfFrame = new Vector2(height * aspect, height) * .5f;
            orbitRadii = new Vector2(Mathf.Clamp(halfFrame.x - clearance, 0f, halfFrame.x * .78f),
                Mathf.Clamp(halfFrame.y - clearance, 0f, halfFrame.y * .34f));
        }
        int resolution = orbit ? 512 : 256;
        Frame = new RenderTexture(Mathf.CeilToInt(resolution * aspect), resolution, 24, RenderTextureFormat.ARGB32)
        {
            name = "Phi kiếm Giao Long",
            filterMode = FilterMode.Bilinear
        };
        capture = new GameObject("Sword portrait camera").AddComponent<Camera>();
        capture.transform.SetParent(stage.transform, false);
        capture.transform.position = (orbit ? stage.transform.position : bounds.center) - Vector3.forward * (bounds.extents.z + 10f);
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

    public void FlyAround(float phase)
    {
        float radiusY = orbitRadii.y;
        float radiusX = orbitRadii.x;
        float x = Mathf.Cos(phase), y = Mathf.Sin(phase);
        Vector3 point = stage.transform.position + new Vector3(radiusX * x, radiusY * y, 0f);
        float angle = Mathf.Atan2(radiusY * x, -radiusX * y) * Mathf.Rad2Deg + 90f;
        aura.SetPose(point, angle, 0, aura.Blade.sortingLayerID);
        aura.UpdateFlightTrail(true, hasFlightPose);
        hasFlightPose = true;
    }

    void Update() { if (aura) aura.AnimateInkTail(); }

    void OnEnable() { if (stage) stage.SetActive(true); }
    void OnDisable() { hasFlightPose = false; if (stage) stage.SetActive(false); }

    void OnDestroy()
    {
        if (capture) capture.targetTexture = null;
        if (stage) Destroy(stage);
        if (Frame) { Frame.Release(); Destroy(Frame); }
    }
}
