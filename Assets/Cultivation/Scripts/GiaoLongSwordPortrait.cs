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
    internal const float HallFrameScale = 1.8f;
    private Vector2 flightArea, position, destination;
    private float heading, turnRate, speed, desiredSpeed, untilRetarget;
    private bool returnToCenter;
    internal bool BehindBeast => position.y > 0f;
    private bool hasFlightPose;

    public void Initialize(SpiritSwordAura prefab, float orbitAspect = 0f, int slot = 0)
    {
        if (!prefab || Frame) return;
        stage = new GameObject("Giao Long portrait stage");
        stage.transform.position = new Vector3(-3000f - slot * 200f, -3000f, 0f);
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
                // SetPose points local -Y forward. The trailing end is local +Y.
                var bladeBounds = aura.Blade.localBounds;
                trail.transform.position = aura.Blade.transform.TransformPoint(
                    new Vector3(bladeBounds.center.x, bladeBounds.max.y, bladeBounds.center.z));
                trail.time = .52f;
                trail.widthMultiplier = Mathf.Clamp(trail.widthMultiplier * HallSwordScale, height * .025f, height * .12f);
                trail.minVertexDistance = height / 512f;
                trail.numCornerVertices = 3;
                trail.enabled = true;
                trail.emitting = false;
                trail.Clear();
            }
            flightArea = new Vector2(height * aspect, height) * .5f;
            float initial = (slot * 90f + Random.Range(-18f,18f)) * Mathf.Deg2Rad;
            position = new Vector2(Mathf.Cos(initial)*flightArea.x, Mathf.Sin(initial)*flightArea.y)*.65f;
            heading = initial * Mathf.Rad2Deg + 90f;
            speed = height * Random.Range(.9f,1.2f);
            PickDestination();
            height *= HallFrameScale;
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

    private void PickDestination()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float reach = returnToCenter ? Random.Range(.15f,.65f) : Random.Range(.85f,1.65f);
        destination = new Vector2(Mathf.Cos(angle)*flightArea.x, Mathf.Sin(angle)*flightArea.y) * reach;
        desiredSpeed = flightArea.y * Random.Range(1.8f,2.9f);
        untilRetarget = Random.Range(.65f,1.35f);
        returnToCenter = !returnToCenter;
    }

    public void FlyAround(float delta)
    {
        float dt = Mathf.Min(delta,.05f);
        untilRetarget -= dt;
        if (untilRetarget <= 0f || (destination-position).sqrMagnitude < 1f)
            PickDestination();
        Vector2 direction = destination-position;
        float wanted = Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
        float requestedTurn = Mathf.Clamp(Mathf.DeltaAngle(heading,wanted)*4f,-205f,205f);
        turnRate = Mathf.MoveTowards(turnRate,requestedTurn,780f*dt);
        heading = Mathf.Repeat(heading+turnRate*dt,360f);
        speed = Mathf.MoveTowards(speed,desiredSpeed,flightArea.y*2f*dt);
        float rad = heading*Mathf.Deg2Rad;
        position += new Vector2(Mathf.Cos(rad),Mathf.Sin(rad))*(speed*dt);
        aura.SetPose(stage.transform.position+(Vector3)position,heading+90f,0,aura.Blade.sortingLayerID);
        aura.UpdateFlightTrail(true,hasFlightPose);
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
