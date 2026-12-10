using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class MobileExpeditionMapPicker
{
    internal const string LacTranScene = "Assets/Scenes/Mobile/LacTranSonMach.unity";
    internal const string MineScene = "Assets/Scenes/Mobile/HuyenTinhKhoangMach.unity";
    internal const string SeaScene = "Assets/Scenes/Mobile/TramChauLongCung.unity";
    internal const string SeaKey = "tram-chau-long-cung";
    internal const string MineKey = "huyen-tinh-dia-uyen";
    internal static string MapQuery(UnityEngine.SceneManagement.Scene scene) => scene.path == SeaScene ? "?map=" + SeaKey : scene.path == MineScene ? "?map=" + MineKey : scene.path == LacTranScene ? "?map=lac-tran" : "";
    private const string PickerName = "Expedition Map Picker";

    internal static void Show(Transform parent)
    {
        if (parent.Find(PickerName)) return;
        var shade = new GameObject(PickerName, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)shade.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        shade.GetComponent<Image>().color = new Color(.01f,.035f,.045f,.82f);

        var panel = new GameObject("Maps", typeof(RectTransform), typeof(Image), typeof(MobileUILayout));
        var panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(rect, false);
        panelRect.sizeDelta = new Vector2(400, 692);
        panel.GetComponent<MobileUILayout>().designSize = new Vector2(434, 722);
        panel.GetComponent<Image>().color = new Color(.025f, .085f, .105f);
        var gold = new Color(.77f, .60f, .33f);
        var border = panel.AddComponent<Outline>();
        border.effectColor = gold;
        border.effectDistance = new Vector2(1, -1);
        Label(panelRect, "Lịch Luyện", new Vector2(0, 310), new Vector2(340, 50), 33);

        var error = Label(panelRect, "", new Vector2(0, -275), new Vector2(360, 22), 14);
        error.color = new Color(1, .62f, .53f);
        var landscapes = GameResources.Load<Texture2D>("Mobile/UI/ExpeditionMapPanoramas");
        Card("Man Hoang Thảo Nguyên", "Bán Thần – Chúa Tể", 0, () => Load(false));
        Card("Lạc Trần Sơn Mạch", "Trúc Cơ – Nguyên Anh", 1, () => Load(true));
        Card("Huyền Tinh Địa Uyên", "Vĩnh Hằng", 2, () => Load(false, true));

        Card("Trầm Châu Long Cung", "Thiên Tôn – Thái Cổ", 3, () => Load(false, false, true));
        AddButton(panelRect, "Thiên Trì", new Vector2(86, -311), new Vector2(172, 44), () =>
        {
            if (!Application.CanStreamedLevelBeLoaded(MobileFishingPond.ScenePath))
            {
                error.text = "Hồ câu chưa có trong bản build này.";
                return;
            }
            shade.SetActive(false);
            SceneManager.LoadSceneAsync(MobileFishingPond.ScenePath);
        });
        AddButton(panelRect, "Quay lại", new Vector2(-94, -311), new Vector2(144, 44),
            () => Object.Destroy(shade));
        MobileUILayout.Fit(panelRect);

        void Card(string title, string recommendedRealm, int index, UnityEngine.Events.UnityAction enter)
        {
            var frame = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
            var card = (RectTransform)frame.transform;
            card.SetParent(panelRect, false);
            card.sizeDelta = new Vector2(370, 128);
            card.anchoredPosition = new Vector2(0, 214 - index * 138);
            frame.GetComponent<Image>().color = gold;

            var art = new GameObject("Phong cảnh", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            art.rectTransform.SetParent(card, false);
            art.rectTransform.sizeDelta = card.sizeDelta - Vector2.one * 2;
            art.texture = index == 3 ? GameResources.Load<Texture2D>("Mobile/Expedition/LongCung/Card") : landscapes;
            art.uvRect = index == 3 ? new Rect(0,0,1,1) : new Rect(0, (2 - index) / 3f + .001f, 1, 1f / 3f - .002f);
            art.color = landscapes ? Color.white : new Color(.09f, .21f, .23f);
            art.raycastTarget = false;

            var band = new GameObject("Dải tên", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            band.rectTransform.SetParent(card, false);
            band.rectTransform.sizeDelta = new Vector2(368, 52);
            band.rectTransform.anchoredPosition = new Vector2(0, -37);
            band.color = new Color(.018f, .057f, .075f, .88f);
            band.raycastTarget = false;
            var name = Label(card, title, new Vector2(-3, -25), new Vector2(334, 29), 21);
            name.alignment = TextAnchor.MiddleLeft;
            var recommendation = Label(card, $"Cấp đề cử: {recommendedRealm}", new Vector2(-3, -50), new Vector2(334, 22), 15);
            recommendation.alignment = TextAnchor.MiddleLeft;
            recommendation.color = new Color(.78f, .93f, .87f);
            Label(card, "›", new Vector2(163, -37), new Vector2(26, 34), 24);
            var button = frame.GetComponent<Button>();
            button.targetGraphic = art;
            button.onClick.AddListener(enter);
        }

        void Load(bool lacTran, bool mine=false, bool sea=false)
        {
            if (Application.CanStreamedLevelBeLoaded(MobileExpeditionLoading.LoadingScene)
                && (!sea || Application.CanStreamedLevelBeLoaded(SeaScene))
                && (!mine || Application.CanStreamedLevelBeLoaded(MineScene))
                && (!lacTran || Application.CanStreamedLevelBeLoaded(LacTranScene)))
            {
                shade.SetActive(false);
                MobileExpeditionLoading.SelectMap(lacTran,mine,sea);
                SceneManager.LoadSceneAsync(MobileExpeditionLoading.LoadingScene);
            }
            else error.text = "Map chưa có trong bản build này.";
        }
    }

    internal static Button AddButton(RectTransform parent, string caption, Vector2 position, Vector2 size,
        UnityEngine.Events.UnityAction action)
    {
        var node = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)node.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = node.GetComponent<Image>();
        image.color = new Color(.12f,.29f,.30f);
        var outline = node.AddComponent<Outline>();
        outline.effectColor = new Color(.75f,.57f,.27f);
        outline.effectDistance = new Vector2(1,-1);
        var button = node.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Label(rect, caption, Vector2.zero, size, size.y > 45 ? 21 : 17);
        return button;
    }

    private static Text Label(RectTransform parent, string caption, Vector2 position, Vector2 size, int fontSize)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(MobileSharpText)).GetComponent<Text>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        label.font = GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-Bold")
                     ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.color = new Color(1,.87f,.58f);
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = caption;
        return label;
    }
}
