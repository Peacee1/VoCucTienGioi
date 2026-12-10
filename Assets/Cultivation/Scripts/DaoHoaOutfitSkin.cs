using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class DaoHoaOutfitSkin : MonoBehaviour
{
    private const string ChildName = "Dao Hoa Skin";
    public const float FloatPeriod = 6f;
    [SerializeField] private Transform[] leftRibbon;
    [SerializeField] private Transform[] rightRibbon;
    [SerializeField] private Transform chest;
    public static Vector3 BreathScale(float time)
    {
        float inhale = .5f - .5f * Mathf.Cos(time * (4f * Mathf.PI / FloatPeriod));
        return new Vector3(1f + .025f * inhale, 1f + .07f * inhale, 1f);
    }

    private Vector3 chestRestPosition;

    private void Awake()
    {
        if (chest) chestRestPosition = chest.localPosition;
    }

    public static float BreathLift(float time, float restY)
    {
        float inhale = .5f - .5f * Mathf.Cos(time * (4f * Mathf.PI / FloatPeriod));
        return Mathf.Abs(restY) * .12f * inhale;
    }

    private SpriteRenderer worldBody;
    private SpriteRenderer skinRenderer;
    public bool AnimationEnabled { get; private set; } = true;

    public static void UpdatePortrait(RawImage body, bool active)
    {
        if (!body) return;
        var child = GetVisual(body.transform, active);
        if (!child) return;
        var rect = (RectTransform)child.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var portrait = child.GetComponent<GhostBoatSkinImage>();
        portrait.enabled = true;
        // The visible outfit forwards pointer clicks to the Body button on its parent.
        portrait.raycastTarget = true;
        child.GetComponentInChildren<SpriteRenderer>().forceRenderingOff = true;
        body.enabled = false;
    }

    public static void UpdateWorld(SpriteRenderer body, bool active)
    {
        if (!body) return;
        var child = GetVisual(body.transform, active);
        body.forceRenderingOff = child != null;
        if (!child) return;
        child.transform.localPosition = Vector3.zero;
        child.GetComponent<GhostBoatSkinImage>().enabled = false;
        child.skinRenderer = child.GetComponentInChildren<SpriteRenderer>();
        child.skinRenderer.transform.localScale = Vector3.one;
        child.worldBody = body;
        child.SyncWorldRenderer();
    }

    private static DaoHoaOutfitSkin GetVisual(Transform parent, bool active)
    {
        var existing = parent.Find(ChildName);
        if (!active)
        {
            if (existing)
            {
                existing.gameObject.SetActive(false);
                Destroy(existing.gameObject);
            }
            return null;
        }
        if (existing && existing.gameObject.activeSelf) return existing.GetComponent<DaoHoaOutfitSkin>();
        var prefab = CultivationAppearances.OutfitPrefab(1);
        if (!prefab || !prefab.GetComponent<DaoHoaOutfitSkin>()) return null;
        var instance = Instantiate(prefab, parent, false);
        instance.name = ChildName;
        return instance.GetComponent<DaoHoaOutfitSkin>();
    }

    private void SyncWorldRenderer()
    {
        skinRenderer.forceRenderingOff = false;
        skinRenderer.sortingOrder = worldBody.sortingOrder;
        skinRenderer.flipX = worldBody.flipX;
    }

    public void SetAnimationEnabled(bool enabled)
    {
        AnimationEnabled = enabled;
        if (!enabled) ResetBones();
    }

    public void ResetBones()
    {
        if (chest)
        {
            chest.localScale = Vector3.one;
            chest.localPosition = chestRestPosition;
        }
        Reset(leftRibbon);
        Reset(rightRibbon);
    }

    private static void Reset(Transform[] joints)
    {
        if (joints == null) return;
        foreach (var joint in joints)
            if (joint) joint.localRotation = Quaternion.identity;
    }

    private void LateUpdate()
    {
        if (worldBody && skinRenderer) SyncWorldRenderer();
    }

    private void Update()
    {
        if (!Application.isPlaying || !AnimationEnabled) return;
        if (chest)
        {
            float time = Time.unscaledTime;
            chest.localScale = BreathScale(time);
            chest.localPosition = chestRestPosition + Vector3.up * BreathLift(time, chestRestPosition.y);
        }
        Sway(leftRibbon, Time.unscaledTime, 1f);
        Sway(rightRibbon, Time.unscaledTime, -1f);
    }

    private static void Sway(Transform[] joints, float time, float direction)
    {
        if (joints == null) return;
        for (int i = 0; i < joints.Length; i++)
            if (joints[i])
                joints[i].localRotation = Quaternion.Euler(0, 0, Angle(time, i, joints.Length, direction));
    }

    public static float Angle(float time, int joint, int count, float direction)
    {
        // Match the root-to-tip phase spread of GhostBoat at a gentler amplitude.
        float progress = joint / Mathf.Max(1f, count - 1f);
        float bend = Mathf.Lerp(.7f, 2.4f, progress) *
            Mathf.Lerp(1f, .4f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, progress)));
        return direction * bend *
            Mathf.Sin(time * (2f * Mathf.PI / FloatPeriod) - progress * 2.2f);
    }
}
