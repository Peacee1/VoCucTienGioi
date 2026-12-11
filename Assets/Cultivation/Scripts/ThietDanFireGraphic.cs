using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ThietDanFireGraphic : MaskableGraphic, IPointerClickHandler
{
    [SerializeField] private Sprite artwork;
    [SerializeField] private bool isMane;
    [SerializeField] private ThietDanFireGraphic maneLayer;
    private float displayStarted = float.NegativeInfinity;

    public override Texture mainTexture => artwork ? artwork.texture : Texture2D.whiteTexture;

    public void PlayDisplay()
    {
        displayStarted = Time.unscaledTime;
        if (maneLayer) maneLayer.displayStarted = displayStarted;
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) PlayDisplay();
    }

    private void LateUpdate()
    {
        // Carry the short display pulse in the third component of UV0.
        if (Time.unscaledTime - displayStarted < 1.25f) SetVerticesDirty();
        else if (!float.IsNegativeInfinity(displayStarted))
        {
            displayStarted = float.NegativeInfinity;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!artwork) return;
        Rect rect = GetPixelAdjustedRect();
        Vector2 size = artwork.rect.size;
        float fit = Mathf.Min(rect.width / size.x, rect.height / size.y);
        Vector2 half = size * (fit * .5f);
        float pulse = Mathf.Sin(Mathf.Clamp01((Time.unscaledTime - displayStarted) / 1.25f) * Mathf.PI);
        const int columns = 40, rows = 36;
        int stride = columns + 1;
        for (int y = 0; y <= rows; y++)
        {
            for (int x = 0; x <= columns; x++)
            {
                Vector2 uv = new Vector2((float)x / columns, (float)y / rows);
                Vector2 artUV = (uv - Vector2.one * .5f) * 1.06f + Vector2.one * .5f;
                float weight = isMane ? 0f : ChestWeight(artUV);
                var vertex = UIVertex.simpleVert;
                vertex.position = rect.center + Vector2.Scale(uv * 2 - Vector2.one, half);
                vertex.color = color;
                vertex.uv0 = new Vector4(uv.x, uv.y, pulse, weight * size.y * fit);
                mesh.AddVert(vertex);
                if (x == 0 || y == 0) continue;
                int topRight = y * stride + x;
                int bottomLeft = topRight - stride - 1;
                mesh.AddTriangle(bottomLeft, topRight - 1, topRight);
                mesh.AddTriangle(topRight, topRight - stride, bottomLeft);
            }
        }
    }

    // Weight in the source portrait. Fade out before the neck seam and the legs.
    private static float ChestWeight(Vector2 uv)
    {
        float neck = Mathf.InverseLerp(.45f, .72f, uv.x);
        float top = Mathf.Lerp(.55f, .41f, neck);
        float sides = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.23f, .43f, uv.x))
                    * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.75f, .59f, uv.x));
        float bottom = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.235f, .34f, uv.y));
        return sides * bottom * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(top, top - .060f, uv.y));
    }
}
