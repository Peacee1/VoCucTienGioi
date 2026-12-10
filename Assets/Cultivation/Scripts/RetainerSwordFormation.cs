using UnityEngine;
using UnityEngine.UI;

public sealed class RetainerSwordFormation : MonoBehaviour
{
    [SerializeField] private float units = 2.55f;
    [SerializeField] private float idleAmplitude = 1f;
    private SpriteRenderer[] blades;
    private RectTransform[] icons;
    private RectTransform portrait;
    private Sprite bodySprite;

    private void Cache()
    {
        if (blades == null) blades = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void BindPortrait(RectTransform target, Sprite body)
    {
        Cache();
        portrait = target;
        bodySprite = body;
        icons = new RectTransform[blades.Length];
        for (int i = 0; i < blades.Length; i++)
        {
            var image = new GameObject(blades[i].name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(target, false);
            image.sprite = blades[i].sprite;
            image.color = blades[i].color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            icons[i] = image.rectTransform;
            blades[i].forceRenderingOff = true;
        }
        Sample(Time.unscaledTime);
    }

    private void LateUpdate() => Sample(Time.unscaledTime);

    public void Sample(float seconds)
    {
        Cache();
        for (int i = 0; i < blades.Length; i++)
        {
            var blade = blades[i];
            Vector2 position = ExpeditionPlayerVisual.IdleSwordPose(i, seconds * 2.2f, out float angle, idleAmplitude) * units;
            var rotation = Quaternion.Euler(0, 0, angle);
            if (!portrait)
            {
                blade.transform.localPosition = position;
                blade.transform.localRotation = rotation;
                continue;
            }
            var icon = icons[i];
            Vector2 rigPosition = position + (Vector2)transform.localPosition;
            Vector2 anchor = (bodySprite.pivot + rigPosition * bodySprite.pixelsPerUnit) / bodySprite.rect.size;
            icon.anchorMin = icon.anchorMax = anchor;
            icon.anchoredPosition = Vector2.zero;
            float height = ExpeditionPlayerVisual.SwordHeight * .8f * units * portrait.rect.height / bodySprite.bounds.size.y;
            icon.sizeDelta = new Vector2(height * blade.sprite.rect.width / blade.sprite.rect.height, height);
            icon.localRotation = rotation;
        }
    }
}
