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
        for (int i = 0; i < 4; i++)
        {
            Vector2 uv = new Vector2(i >= 2 ? 1 : 0, i == 1 || i == 2 ? 1 : 0);
            var vertex = UIVertex.simpleVert;
            vertex.position = rect.center + Vector2.Scale(uv * 2 - Vector2.one, half);
            vertex.color = color;
            vertex.uv0 = new Vector4(uv.x, uv.y, pulse, isMane ? 1f : 0f);
            mesh.AddVert(vertex);
        }
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
    }
}
