using UnityEngine;
using UnityEngine.UI;

// UGUI Text normally rasterizes at canvas.scaleFactor and ignores scaled page/HUD
// transforms. Keep the authored Text fields/API, but generate glyphs at screen density.
[AddComponentMenu("UI/Mobile Sharp Text")]
[ExecuteAlways]
public sealed class MobileSharpText : Text
{
    readonly UIVertex[] quad = new UIVertex[4];
    float previousDensity = -1;
    bool inputFieldText;

    protected override void OnEnable()
    {
        inputFieldText = GetComponentInParent<InputField>() != null;
        previousDensity = -1;
        base.OnEnable();
    }
    protected override void OnTransformParentChanged()
    {
        inputFieldText = GetComponentInParent<InputField>() != null;
        previousDensity = -1;
        base.OnTransformParentChanged();
    }

    float RasterDensity
    {
        get
        {
            if (inputFieldText || !font || !font.dynamic || !canvas) return pixelsPerUnit;
            var root = canvas.rootCanvas;
            if (!root || root.renderMode == RenderMode.WorldSpace) return pixelsPerUnit;
            float rootScale = Mathf.Abs(root.transform.lossyScale.y);
            if (rootScale < .0001f) return pixelsPerUnit;
            float density = root.scaleFactor * Mathf.Abs(rectTransform.lossyScale.y) / rootScale;
            // Quantize small animation fluctuations, avoiding needless atlas sizes each frame.
            density = Mathf.Ceil(density * 4f) / 4f;
            return Mathf.Clamp(density, .5f, Mathf.Min(8f, 256f / Mathf.Max(1, fontSize)));
        }
    }

    void LateUpdate()
    {
        float density = RasterDensity;
        if (Mathf.Approximately(density, previousDensity)) return;
        previousDensity = density;
        SetVerticesDirty();
        SetLayoutDirty();
    }

    TextGenerationSettings SharpSettings(Vector2 extents, out float density)
    {
        density = RasterDensity;
        var settings = GetGenerationSettings(extents);
        settings.scaleFactor = density;
        return settings;
    }

    protected override void OnPopulateMesh(VertexHelper output)
    {
        if (!font) { output.Clear(); return; }
        m_DisableFontTextureRebuiltCallback = true;
        try
        {
            var settings = SharpSettings(rectTransform.rect.size, out float density);
            cachedTextGenerator.PopulateWithErrors(text, settings, gameObject);
            var vertices = cachedTextGenerator.verts;
            output.Clear();
            if (vertices.Count == 0) return;
            float unitsPerPixel = 1f / density;
            Vector2 first = (Vector2)vertices[0].position * unitsPerPixel;
            Vector2 offset = PixelAdjustPoint(first) - first;
            for (int i = 0; i < vertices.Count; i++)
            {
                int corner = i & 3;
                quad[corner] = vertices[i];
                quad[corner].position *= unitsPerPixel;
                quad[corner].position.x += offset.x;
                quad[corner].position.y += offset.y;
                if (corner == 3) output.AddUIVertexQuad(quad);
            }
        }
        finally { m_DisableFontTextureRebuiltCallback = false; }
    }

    public override float preferredWidth
    {
        get
        {
            var settings = SharpSettings(Vector2.zero, out float density);
            return cachedTextGeneratorForLayout.GetPreferredWidth(text, settings) / density;
        }
    }
    public override float preferredHeight
    {
        get
        {
            var settings = SharpSettings(new Vector2(GetPixelAdjustedRect().width, 0), out float density);
            return cachedTextGeneratorForLayout.GetPreferredHeight(text, settings) / density;
        }
    }
}
