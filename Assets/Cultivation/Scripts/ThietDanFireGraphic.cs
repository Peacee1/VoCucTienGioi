using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ThietDanFireGraphic : MaskableGraphic, IPointerClickHandler
{
    [SerializeField] private Sprite artwork;
    [SerializeField] private bool isMane;
    [SerializeField] private ThietDanFireGraphic maneLayer;
    public const float RevealTime = 1.22f;
    private const float DisplayDuration = 2f;
    private float displayStarted = float.NegativeInfinity;

    public override Texture mainTexture => artwork ? artwork.texture : Texture2D.whiteTexture;

    public void PlayDisplay()
    {
        displayStarted = Time.unscaledTime;
        SetVerticesDirty();
        if (maneLayer) maneLayer.displayStarted = displayStarted;
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && Time.unscaledTime - displayStarted >= DisplayDuration) PlayDisplay();
    }

    protected override void OnDisable()
    {
        displayStarted = float.NegativeInfinity;
        base.OnDisable();
    }

    private void LateUpdate()
    {
        // Carry elapsed display time in the third component of UV0.
        if (Time.unscaledTime - displayStarted < DisplayDuration) SetVerticesDirty();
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
        float age = Mathf.Min(Time.unscaledTime - displayStarted, DisplayDuration);
        const int columns = 40, rows = 36;
        int stride = columns + 1;
        for (int y = 0; y <= rows; y++)
        {
            for (int x = 0; x <= columns; x++)
            {
                Vector2 uv = new Vector2((float)x / columns, (float)y / rows);
                var vertex = UIVertex.simpleVert;
                vertex.position = rect.center + Vector2.Scale(uv * 2 - Vector2.one, half);
                vertex.color = color;
                vertex.uv0 = new Vector4(uv.x, uv.y, age, isMane ? -size.y * fit : size.y * fit);
                mesh.AddVert(vertex);
                if (x == 0 || y == 0) continue;
                int topRight = y * stride + x;
                int bottomLeft = topRight - stride - 1;
                mesh.AddTriangle(bottomLeft, topRight - 1, topRight);
                mesh.AddTriangle(topRight, topRight - stride, bottomLeft);
            }
        }
    }
}
