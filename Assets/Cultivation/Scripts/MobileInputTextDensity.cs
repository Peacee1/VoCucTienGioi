using UnityEngine;
using UnityEngine.UI;

// InputField reads Text's glyph coordinates directly for caret/selection. Increase
// both font and local text bounds, then reduce the transform by the same factor.
// All of InputField's own measurements therefore remain in the same coordinate space.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Text))]
[DefaultExecutionOrder(1050)]
public sealed class MobileInputTextDensity : MonoBehaviour
{
    public int authoredFontSize = 14, authoredMinSize = 10, authoredMaxSize = 40;
    public int authoredCaretWidth = 1;
    public Vector2 authoredSizeDelta;
    public Vector3 authoredScale = Vector3.one;
    [Range(1, 4)] public int rasterMultiplier = 3;
    Text label;
    InputField owner;
    RectTransform rect;
    void OnEnable() { Apply(); }
    void OnRectTransformDimensionsChange() { Apply(); }
    void LateUpdate() { Apply(); }
    bool applying;
    void Apply()
    {
        if (applying) return;
        if (!label) label = GetComponent<Text>();
        if (!rect) rect = transform as RectTransform;
        var parent = rect ? rect.parent as RectTransform : null;
        if (!label || !rect || !parent) return;
        if (!owner) owner = GetComponentInParent<InputField>();
        applying = true;
        try
        {
            int gain = Mathf.Clamp(rasterMultiplier, 1, 4);
            int fontSize = authoredFontSize * gain;
            if (owner && owner.textComponent == label && owner.caretWidth != authoredCaretWidth * gain) owner.caretWidth = authoredCaretWidth * gain;
            if (label.fontSize != fontSize) label.fontSize = fontSize;
            if (label.resizeTextMinSize != authoredMinSize * gain) label.resizeTextMinSize = authoredMinSize * gain;
            if (label.resizeTextMaxSize != authoredMaxSize * gain) label.resizeTextMaxSize = authoredMaxSize * gain;
            var size = authoredSizeDelta * gain + Vector2.Scale(parent.rect.size, rect.anchorMax - rect.anchorMin) * (gain - 1);
            if (rect.sizeDelta != size) rect.sizeDelta = size;
            var scale = new Vector3(authoredScale.x / gain, authoredScale.y / gain, authoredScale.z);
            if (rect.localScale != scale) rect.localScale = scale;
        }
        finally { applying = false; }
    }
}
