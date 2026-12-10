using UnityEngine;

[ExecuteAlways]
public sealed class MobileTopBarSpacing : MonoBehaviour
{
    public RectTransform mail, settings, hud;

    void LateUpdate()
    {
        if (Application.isPlaying && MobileHomeSideIcons.UseDesktopLayout) return;
        if (!mail || !settings || !hud || !(transform is RectTransform parent) || parent.rect.width <= 0) return;
        var canvas = GetComponentInParent<Canvas>();
        if (!canvas) return;
        var hudCanvas = hud.GetComponentInParent<Canvas>();
        var hudCamera = hudCanvas && hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var ownCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var hudCorner = hud.TransformPoint(hud.rect.max);
        var screen = RectTransformUtility.WorldToScreenPoint(hudCamera, hudCorner);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, ownCamera, out var right)) return;

        const float mailLeftInset = 250f / 1254, mailRightInset = 987f / 1254;
        const float settingsLeftInset = 250f / 1254, settingsRightInset = 986f / 1254;
        float mailWidth = mail.rect.width, settingsWidth = settings.rect.width;
        float visibleMail = mailWidth * (mailRightInset - mailLeftInset);
        float visibleSettings = settingsWidth * (settingsRightInset - settingsLeftInset);
        float rightEdge = parent.rect.xMax - 12;
        float gap = Mathf.Max(0, (rightEdge - right.x - visibleMail - visibleSettings) / 3);
        float mailLeft = right.x + gap;
        float settingsLeft = mailLeft + visibleMail + gap;
        Place(mail, parent.rect.xMax, mailLeft - mailWidth * (mailLeftInset - .5f));
        Place(settings, parent.rect.xMax, settingsLeft - settingsWidth * (settingsLeftInset - .5f));
    }

    static void Place(RectTransform target, float parentRight, float center)
    {
        var anchor = new Vector2(1, 1);
        var pivot = new Vector2(.5f, 1);
        var position = new Vector2(center - parentRight, target.anchoredPosition.y);
        if (target.anchorMin != anchor) target.anchorMin = anchor;
        if (target.anchorMax != anchor) target.anchorMax = anchor;
        if (target.pivot != pivot) target.pivot = pivot;
        if (target.anchoredPosition != position) target.anchoredPosition = position;
    }
}

