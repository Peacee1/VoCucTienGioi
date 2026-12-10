using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class RetainerLayerPortrait : MonoBehaviour
{
    private RectTransform frame;
    private SpriteRenderer[] parts;
    private RectTransform[] icons;

    public void Bind(RectTransform target, SpriteRenderer[] sources, RectTransform[] images)
    {
        frame = target;
        parts = sources;
        icons = images;
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (!frame) return;
        float unit = Mathf.Min(frame.rect.width / 9.5f, frame.rect.height / 12.6f);
        var toRig = transform.worldToLocalMatrix;
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            var local = toRig * part.transform.localToWorldMatrix;
            var sprite = part.sprite;
            var size = sprite.rect.size / sprite.pixelsPerUnit;
            var center = size * .5f - sprite.pivot / sprite.pixelsPerUnit;
            var image = icons[i];
            image.anchorMin = image.anchorMax = Vector2.one * .5f;
            image.anchoredPosition = (Vector2)local.MultiplyPoint3x4(center) * unit;
            Vector3 right = local.MultiplyVector(Vector3.right);
            image.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg);
            image.sizeDelta = new Vector2(size.x * right.magnitude,
                size.y * local.MultiplyVector(Vector3.up).magnitude) * unit;
        }
    }
}
