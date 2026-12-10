using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class CultivationNotifications : MonoBehaviour
{
    private const float Duration = 3f;
    private sealed class Entry
    {
        public RectTransform panel;
        public CanvasGroup opacity;
        public Text text;
        public float startedAt;
        public bool occupied;
    }

    private readonly Entry[] entries = new Entry[2];
    private readonly Queue<string> waiting = new Queue<string>();

    public void Initialize(Canvas canvas, Font font, string sectName, bool bloodSect)
    {
        for (int i = 0; i < entries.Length; i++)
        {
            var panel = new GameObject("Thông báo " + (i + 1), typeof(RectTransform),
                typeof(CanvasRenderer), typeof(CultivationNoticeFrame), typeof(CanvasGroup));
            panel.transform.SetParent(canvas.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-16, 145 + i * 108);
            rect.sizeDelta = new Vector2(438, 100);
            var frame = panel.GetComponent<CultivationNoticeFrame>();
            frame.BloodSect = bloodSect;
            frame.raycastTarget = false;

            Text heading = CreateText("Tông môn truyền tin", panel.transform, font, 11);
            heading.text = sectName.ToUpperInvariant() + "  ·  TRUYỀN TIN";
            heading.color = new Color32(235, 203, 130, 255);
            heading.fontStyle = FontStyle.Bold;
            heading.rectTransform.anchorMin = new Vector2(0, 1);
            heading.rectTransform.anchorMax = Vector2.one;
            heading.rectTransform.offsetMin = new Vector2(72, -28);
            heading.rectTransform.offsetMax = new Vector2(-17, -10);

            Text text = CreateText("Nội dung", panel.transform, font, 17);
            text.color = new Color32(240, 250, 246, 255);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(72, 10);
            text.rectTransform.offsetMax = new Vector2(-17, -29);

            CanvasGroup opacity = panel.GetComponent<CanvasGroup>();
            opacity.interactable = false;
            opacity.blocksRaycasts = false;
            entries[i] = new Entry { panel = rect, opacity = opacity, text = text };
            panel.SetActive(false);
        }
    }

    private static Text CreateText(string name, Transform parent, Font font, int size)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleLeft;
        text.supportRichText = false;
        text.raycastTarget = false;
        return text;
    }

    public void Show(string message)
    {
        if (!string.IsNullOrWhiteSpace(message)) waiting.Enqueue(message);
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = entries[i];
            if (entry == null) continue;
            if (entry.occupied && now - entry.startedAt >= Duration)
            {
                entry.occupied = false;
                entry.panel.gameObject.SetActive(false);
            }
            if (!entry.occupied && waiting.Count > 0)
            {
                entry.text.text = waiting.Dequeue();
                entry.startedAt = now;
                entry.occupied = true;
                entry.panel.gameObject.SetActive(true);
            }
            if (!entry.occupied) continue;
            float age = now - entry.startedAt;
            entry.opacity.alpha = Mathf.Clamp01(Mathf.Min(age / .08f, (Duration - age) / .08f));
            float slide = 12 * (1 - Mathf.SmoothStep(0, 1, age / .12f));
            entry.panel.anchoredPosition = new Vector2(-16 + slide, 145 + i * 108);
        }
    }
}
