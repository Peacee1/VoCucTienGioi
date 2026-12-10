using UnityEngine;

// Fit authored controls into the device-safe portion of their parent in Edit and Play modes.
[ExecuteAlways, DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public sealed class MobileUILayout : MonoBehaviour
{
    // Quest Details deliberately uses this design frame around its smaller 406 x 780 panel.
    public Vector2 designSize = new Vector2(430, 932);
    [Min(0)] public float padding;
    public bool alignTop;

    void OnEnable() { Fit(transform as RectTransform); }
    void LateUpdate() { Fit(transform as RectTransform); }

    public static void Fit(RectTransform rect)
    {
        if (!rect) return;
        var layout = rect.GetComponent<MobileUILayout>();
        MobileSafeArea.Fit(rect, layout ? layout.designSize : new Vector2(430, 932),
            layout ? layout.padding : 0, layout && layout.alignTop);
    }
}
