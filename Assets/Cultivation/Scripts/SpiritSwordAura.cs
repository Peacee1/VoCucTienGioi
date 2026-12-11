using UnityEngine;

[DisallowMultipleComponent]
public sealed class SpiritSwordAura : MonoBehaviour
{
    [SerializeField] GiaoLongSwordManeRig mane;
    [SerializeField] SpriteRenderer blade;
    [SerializeField] TrailRenderer flightTrail;
    [SerializeField] SpriteRenderer portraitTail;
    [SerializeField] float portraitSway = 3f;

    [SerializeField] int trailOrderOffset = -1;

    UnityEngine.Rendering.SortingGroup worldGroup;

    public SpriteRenderer Blade => blade;
    public TrailRenderer FlightTrail => flightTrail;

    static readonly string[] names = { "LinhKheSwordAura", "DanKheSwordAura", "HuyetKheSwordAura", "GiaoLongSwordAura", "NganSuongHoSwordAura", "LoiVanKyLanSwordAura", "CuuTieuThanhLoanSwordAura", "HuyenMinhLinhQuySwordAura", "ThietDanSwordAura" };
    static readonly SpiritSwordAura[] prefabs = new SpiritSwordAura[names.Length];

    public static SpiritSwordAura For(string sect, string equipped, bool legacyDragon)
    {
        int index = equipped switch
        {
            "shardGiaoLong" => 3, "shardNganSuongHo" => 4, "shardLoiVanKyLan" => 5,
            "shardCuuTieuThanhLoan" => 6, "shardHuyenMinhLinhQuy" => 7, "shardThietDan" => 8,
            null when legacyDragon => 3,
            _ => sect == "huyetkhe" ? 2 : sect == "dankhe" ? 1 : 0
        };
        if (!prefabs[index])
        {
            string folder = index < 3 ? "Mobile/UI/Expedition/FX/" : "LinhThu/Prefabs/SwordAura/";
            var asset = GameResources.Load<GameObject>(folder + names[index]);
            if (asset) prefabs[index] = asset.GetComponent<SpiritSwordAura>();
        }
        return prefabs[index];
    }

    Quaternion tailRest;

    void Awake()
    {
        if (portraitTail) tailRest = portraitTail.transform.localRotation;
    }

    public void SetPortraitTailVisible(bool visible)
    {
        if (portraitTail) portraitTail.enabled = visible;
    }

    public void AnimateInkTail()
    {
        if (portraitTail && portraitTail.enabled)
            portraitTail.transform.localRotation = tailRest * Quaternion.Euler(0, 0, portraitSway * Mathf.Sin(Time.unscaledTime * 2.2f));
    }

    public bool HasInkTail => portraitTail;

    bool wasFlying;
    Vector3 previousEmitterPosition;

    void OnDisable()
    {
        wasFlying = false;
        if (flightTrail)
        {
            flightTrail.emitting = false;
            flightTrail.Clear();
        }
    }

    public void UpdateFlightTrail(bool flying, bool continuous)
    {
        Vector3 emitterPosition = flightTrail.transform.position;
        bool shouldEmit = flying && continuous;
        if (shouldEmit != wasFlying || !continuous)
        {
            flightTrail.emitting = false;
            flightTrail.Clear();
            if (shouldEmit) flightTrail.AddPosition(previousEmitterPosition);
        }
        flightTrail.emitting = shouldEmit;
        if (shouldEmit)
        {
            // Sample after PoseSwords moves the blade. Unity can already have sampled this pose.
            int count = flightTrail.positionCount;
            float spacing = flightTrail.minVertexDistance;
            if (count == 0 || (emitterPosition - flightTrail.GetPosition(count - 1)).sqrMagnitude >= spacing * spacing)
                flightTrail.AddPosition(emitterPosition);
        }
        previousEmitterPosition = emitterPosition;
        wasFlying = shouldEmit;
    }

    public void SetPose(Vector3 position, float angle, int order, int sortingLayer)
    {
        transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
        if (!worldGroup) worldGroup = gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
        worldGroup.sortingLayerID = sortingLayer;
        worldGroup.sortingOrder = order;
        // Reserve the slot immediately behind the blade for the far side of the mane.
        flightTrail.sortingOrder = blade.sortingOrder + trailOrderOffset - (mane ? 1 : 0);
    }
}
