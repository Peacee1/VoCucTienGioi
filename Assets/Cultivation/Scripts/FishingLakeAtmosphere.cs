using UnityEngine;

public sealed class FishingLakeAtmosphere : MonoBehaviour
{
    [SerializeField] private RectTransform willow;
    [SerializeField] private RectTransform mist;
    private Vector2 mistOrigin;
    private Quaternion willowRest;

    public FishingWaterImpacts Water { get; private set; }
    private FishingWillowLeaves leaves;
    private float nextGust, gustStart = -10f, nextLeaf;
    private int remaining;
    private static readonly Vector2[] Tips = {
        new Vector2(.24f,.55f), new Vector2(.41f,.46f), new Vector2(.62f,.39f), new Vector2(.69f,.12f)
    };

    private void Awake()
    {
        mistOrigin = mist.anchoredPosition;
        willowRest = willow.localRotation;
        var layer = new GameObject("Lá liễu rơi", typeof(RectTransform), typeof(CanvasRenderer), typeof(FishingWillowLeaves));
        leaves = layer.GetComponent<FishingWillowLeaves>();
        Water = transform.Find("Nước hồ").gameObject.AddComponent<FishingWaterImpacts>();
        leaves.Water = Water;
        leaves.raycastTarget = false;
        var r = leaves.rectTransform;
        r.SetParent(transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        nextGust = Time.time + Random.Range(3f, 6f);
    }

    private void Update()
    {
        float t = Time.time;
        mist.anchoredPosition = mistOrigin + new Vector2(11f * Mathf.Sin(t * .105f), 1.5f * Mathf.Sin(t * .17f));
        if (t >= nextGust)
        {
            gustStart = t;
            nextGust = t + Random.Range(12f, 22f);
            nextLeaf = t + .55f;
            remaining = Random.Range(2, 5);
        }
        float gustPhase = Mathf.Clamp01((t - gustStart) / 3.5f);
        float gust = Mathf.Pow(Mathf.Sin(Mathf.PI * gustPhase), 2f);
        willow.localRotation = willowRest * Quaternion.Euler(0, 0, -gust * (4.5f + .8f * Mathf.Sin(t * 4f)) + .9f * Mathf.Sin(t * .66f) + .32f * Mathf.Sin(t * 1.07f));
        if (remaining > 0 && t >= nextLeaf)
        {
            Vector2 tip = Rect.NormalizedToPoint(willow.rect, Tips[Random.Range(0, Tips.Length)]);
            Vector2 origin = leaves.rectTransform.InverseTransformPoint(willow.TransformPoint(tip));
            Rect bounds = leaves.rectTransform.rect;
            leaves.Release(origin, t, bounds.width, bounds.height);
            nextLeaf = t + Random.Range(.28f, .58f);
            remaining--;
        }
        leaves.Tick(t);
    }
}
