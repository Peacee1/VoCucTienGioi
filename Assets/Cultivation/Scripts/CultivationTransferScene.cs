using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CultivationTransferScene : MonoBehaviour
{
    public const string SceneName = "TruyenCongTongMon";
    public static CultivationTransferScene Current { get; private set; }

    private readonly Queue<DiscipleState> waiting = new Queue<DiscipleState>();
    private readonly HashSet<string> entered = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
    private readonly Image[] portraits = new Image[2];
    private readonly Text[] names = new Text[2];
    private readonly Image[] sparks = new Image[16];
    private RectTransform stage;
    private Text status;
    private Font font;
    private bool blood, closing;
    private Color accent;
    private int seated;
    private float started = -1f;

    private void Awake()
    {
        Current = this;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public void Configure(Camera camera, Font displayFont, Sprite background, bool bloodSect)
    {
        font = displayFont;
        blood = bloodSect;
        accent = blood ? new Color(1f, .48f, .4f) : new Color(.44f, .95f, 1f);
        var ui = new GameObject("Truyền công", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        ui.transform.SetParent(transform, false);
        ui.renderMode = RenderMode.ScreenSpaceCamera;
        ui.worldCamera = camera;
        ui.planeDistance = 1;
        ui.sortingOrder = 31500;
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = .5f;

        stage = Box(ui.transform, "Khung dọc", Vector2.zero, new Vector2(1080, 1920));
        stage.anchorMin = stage.anchorMax = new Vector2(.5f, .5f);
        var backdrop = stage.gameObject.AddComponent<Image>();
        backdrop.sprite = background;
        backdrop.color = background ? new Color(.28f, .31f, .37f) : new Color(.045f, .08f, .14f);
        backdrop.raycastTarget = false;

        Label("TRUYỀN CÔNG TÔNG MÔN", 55, new Vector2(0, 740), 980, accent);
        Label(blood ? "HUYẾT KHÊ TÔNG" : "LINH KHÊ TÔNG", 31, new Vector2(0, 660), 900, Color.white);
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -238 : 238;
            portraits[i] = Box(stage, "Tu sĩ", new Vector2(x, 0), new Vector2(385, 430)).gameObject.AddComponent<Image>();
            portraits[i].preserveAspect = true;
            portraits[i].enabled = false;
            names[i] = Label("Đang chờ tu sĩ", 33, new Vector2(x, -245), 440, Color.white);
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = Box(stage, "Linh khí", Vector2.zero, new Vector2(60, 36)).gameObject.AddComponent<Text>();
            spark.font = font;
            spark.fontSize = 34;
            spark.alignment = TextAnchor.MiddleCenter;
            spark.text = "✦";
            spark.color = accent;
            spark.raycastTarget = false;
            var glow = Box(spark.transform, "Tâm sáng", Vector2.zero, new Vector2(8, 8)).gameObject.AddComponent<Image>();
            glow.color = accent;
            glow.raycastTarget = false;
            glow.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            sparks[i] = glow;
            spark.gameObject.SetActive(false);
        }
        status = Label("", 33, new Vector2(0, -525), 950, accent);
        RefreshStatus();
    }

    public void Admit(DiscipleState state)
    {
        if (closing || state == null || state.IsSimulation || !entered.Add(state.userId)) return;
        waiting.Enqueue(state);
        FillSeats();
    }

    private void FillSeats()
    {
        if (stage == null) return;
        while (seated < 2 && waiting.Count > 0)
        {
            var state = waiting.Dequeue();
            int index = seated++;
            portraits[index].sprite = CultivationAppearances.Outfit(state) ?? GameResources.Load<Sprite>(CultivationAppearances.ResourcePath(state.appearance, state.realm, blood))
                ?? GameResources.Load<Sprite>(CultivationAppearances.ResourcePath(state.appearance, 0, blood));
            portraits[index].enabled = portraits[index].sprite != null;
            names[index].text = state.displayName + "\n" + state.Rank;
        }
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        if (status == null || started >= 0) return;
        status.text = seated < 2 ? "Bình luận trên LIVE để tham gia · " + seated + "/2"
            : "Enter để truyền công" + (waiting.Count > 0 ? " · Đang chờ " + waiting.Count : "");
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (closing || keys == null || stage == null) return;
        if (Application.isFocused && keys.f8Key.wasPressedThisFrame)
        {
            closing = true;
            SceneManager.UnloadSceneAsync(gameObject.scene);
            return;
        }
        if (started < 0 && seated == 2 && Application.isFocused &&
            (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
        {
            started = Time.unscaledTime;
            status.text = "Đang truyền linh khí…";
        }
        if (started < 0) return;
        float elapsed = Time.unscaledTime - started;
        for (int i = 0; i < sparks.Length; i++)
        {
            float progress = Mathf.Repeat(elapsed * .85f + i / (float)sparks.Length, 1f);
            var root = (RectTransform)sparks[i].transform.parent;
            root.gameObject.SetActive(elapsed < 4.5f);
            root.anchoredPosition = new Vector2(Mathf.Lerp(-170, 170, progress), Mathf.Sin(progress * Mathf.PI * 2 + i) * 135);
            root.localScale = Vector3.one * (.4f + Mathf.Sin(progress * Mathf.PI) * .8f);
        }
        if (elapsed < 5.5f) return;
        started = -1f;
        seated = 0;
        for (int i = 0; i < 2; i++)
        {
            portraits[i].enabled = false;
            names[i].text = "Đang chờ tu sĩ";
        }
        FillSeats();
    }

    private Text Label(string value, int size, Vector2 position, float width, Color tint)
    {
        var text = Box(stage, "Nhãn", position, new Vector2(width, size * 3)).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = tint;
        text.supportRichText = false;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    private static RectTransform Box(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
