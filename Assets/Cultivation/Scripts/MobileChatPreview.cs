using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MobileChatPreview : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public const string EmptyMessage = "Hãy chat gì đó đi";
    private const string Origin = "https://tutienonline.peacee1.io.vn";
    private const float BubbleSize = 52;
    private static MobileChatPreview activeChat;

    private enum Channel { World, Sect, Private }

    [Serializable] private sealed class Message
    {
        public string name, content, peer, sect;
        public int appearance, equippedOutfit;
        public bool outgoing;
        public double sent;
    }
    [Serializable] private sealed class Reply { public Message[] messages; public string error; }
    [Serializable] private sealed class Payload { public string content; }

    private sealed class MessageRow { public RectTransform rect; public Text author, body, time, initial; public RawImage avatar; }
    private readonly List<MessageRow> rows = new(30);
    internal static readonly Dictionary<string, (Texture2D texture, Material material)> SharedPortraits = new();
    private readonly List<Message> messages = new(30);
    private readonly List<Sprite> createdSprites = new();
    private string lastReply;
    private Canvas canvas;
    private CanvasScaler scaler;
    private RectTransform area, bubble, panel, backdrop, historyContent, viewport;
    private Vector2 lastPanelSize;
    private Button worldTab, sectTab, privateTab, send;
    private ScrollRect scroll;
    private Text history, status;
    private InputField input, recipient;
    private Font font;
    private Sprite inputFrame, closeIcon;
    private Texture2D bubbleArt;
    private Rect bubbleUv;
    private string session;
    private Vector2 bubbleAnchor = new(0, .37f);
    private int? dragPointer;
    private float dragY;
    private Channel channel;
    private bool sending;
    private string selectedRecipient = "";
    private int? fetchingRevision;
    private int revision;

    private static readonly Color Ink = new(.035f, .105f, .15f, .98f);
    private static readonly Color Slate = new(.08f, .19f, .24f);
    private static readonly Color Jade = new(.11f, .36f, .32f);
    private static readonly Color Cream = new(1f, .94f, .8f);

    private void Awake()
    {
        if (activeChat || string.IsNullOrEmpty(MobileEntry.SessionCookie))
        {
            gameObject.SetActive(false);
            return;
        }

        activeChat = this;
        RetainPortraits();
        session = MobileEntry.SessionCookie;
        font = GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold")
            ?? transform.Find("Messages")?.GetComponent<Text>()?.font
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var icon = transform.Find("Open")?.GetComponent<RawImage>();
        var overlay = new GameObject("Floating Chat", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(overlay);
        canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        scaler = overlay.GetComponent<CanvasScaler>();
        transform.SetParent(overlay.transform, false);
        area = (RectTransform)transform;
        area.localScale = Vector3.one;
        foreach (Transform child in transform) child.gameObject.SetActive(false);

        var chatButton = MakeButton("Chat", area, null, Color.clear);
        bubble = (RectTransform)chatButton.transform;
        bubble.sizeDelta = Vector2.one * BubbleSize;
        if (icon && icon.texture)
        {
            bubbleArt = icon.texture as Texture2D;
            bubbleUv = icon.uvRect;
            var art = Child("Icon", bubble).gameObject.AddComponent<RawImage>();
            Stretch(art.rectTransform, 0);
            art.texture = icon.texture;
            art.uvRect = icon.uvRect;
            art.raycastTarget = false;
        }
        else
        {
            var label = Label("Icon", bubble, "Chat", 15);
            Stretch(label.rectTransform, 0);
            label.alignment = TextAnchor.MiddleCenter;
            ((Image)chatButton.targetGraphic).color = Jade;
        }
        chatButton.onClick.AddListener(TogglePanel);
        BuildPanel();
        SceneManager.activeSceneChanged += SceneChanged;
        Layout();
    }

    internal static void ClosePanel()
    {
        if (activeChat) activeChat.SetPanel(false);
    }

    private void SceneChanged(Scene previous, Scene next)
    {
        dragPointer = null;
        SetPanel(false, true);
    }

    private void OnDestroy()
    {
        if (activeChat != this) return;
        SceneManager.activeSceneChanged -= SceneChanged;
        foreach (var sprite in createdSprites) Destroy(sprite);
        ReleasePortraits();
        activeChat = null;
    }

    private void LateUpdate()
    {
        if (activeChat != this) return;
        if (session != MobileEntry.SessionCookie)
        {
            canvas.enabled = false;
            Destroy(canvas.gameObject);
            return;
        }
        Layout();
    }

    private void Layout()
    {
        float shortEdge = Mathf.Min(Screen.width, Screen.height);
        float aspect = Mathf.Max(Screen.width, Screen.height) / Mathf.Max(1, shortEdge);
        float referenceWidth = Mathf.Lerp(550f, 440f, Mathf.InverseLerp(1.4f, 1.85f, aspect));
        scaler.scaleFactor = Mathf.Clamp(shortEdge / referenceWidth, .75f, 3.5f);
        Rect safe = Screen.safeArea;
        Vector2 screenSize = new(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        bubble.anchorMin = bubble.anchorMax = bubbleAnchor;
        float inset = BubbleSize * .5f + 8;
        bubble.anchoredPosition = new(Mathf.Lerp(inset, -inset, bubbleAnchor.x), Mathf.Lerp(inset, -inset, bubbleAnchor.y));
        FitScreen(safe, screenSize);
    }

    private void FitScreen(Rect safe, Vector2 screenSize)
    {
        if (safe.width <= 0 || safe.height <= 0) safe = new Rect(Vector2.zero, screenSize);
        area.anchorMin = safe.min / screenSize;
        area.anchorMax = safe.max / screenSize;
        area.offsetMin = area.offsetMax = Vector2.zero;
        // The panel follows the safe area. Extend its opaque backing behind device cutouts.
        backdrop.anchorMin = -safe.min / safe.size;
        backdrop.anchorMax = (screenSize - safe.min) / safe.size;
        if (lastPanelSize != panel.rect.size)
        {
            lastPanelSize = panel.rect.size;
            Refresh(scroll.verticalNormalizedPosition <= .05f);
        }
    }

    private void TogglePanel()
    {
        if (dragPointer.HasValue) return;
        SetPanel(!MobileUIPanelMotion.IsVisible(panel.gameObject));
    }

    private void SetPanel(bool visible, bool immediate = false)
    {
        if (!visible)
        {
            input.DeactivateInputField();
            recipient.DeactivateInputField();
        }
        MobileUIPanelMotion.SetVisible(panel.gameObject, visible, immediate);
        bubble.gameObject.SetActive(!visible);
        if (visible)
        {
            ScrollToLatest();
            StartCoroutine(Exchange(false));
        }
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (data.pointerPress != bubble.gameObject && data.rawPointerPress != bubble.gameObject) return;
        if (dragPointer.HasValue) return;
        dragPointer = data.pointerId;
        data.eligibleForClick = false;
        SetPanel(false);
        OnDrag(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (dragPointer != data.pointerId ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, null, out var point)) return;
        float inset = BubbleSize * .5f + 8;
        Rect rect = area.rect;
        dragY = Mathf.InverseLerp(rect.yMin + inset, rect.yMax - inset, point.y);
        bubbleAnchor = new(Mathf.InverseLerp(rect.xMin + inset, rect.xMax - inset, point.x), dragY);
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (dragPointer != data.pointerId) return;
        bubbleAnchor = new(bubbleAnchor.x < .5f ? 0 : 1, dragY);
        dragPointer = null;
    }

    private void BuildPanel()
    {
        panel = Child("Chat Panel", area);
        panel.gameObject.SetActive(false);
        Stretch(panel, 0);
        backdrop = Child("Nền toàn màn hình", panel);
        Stretch(backdrop, 0);
        backdrop.gameObject.AddComponent<Image>().color = new Color(.027f, .090f, .116f);
        var frameRoot = Child("Viền Truyền Âm", panel);
        Stretch(frameRoot, 0);
        var background = frameRoot.gameObject.AddComponent<Image>();
        var frame = LoadArt("Chat/Chat-Floating-Frame", new Rect(0, 0, 1, 1), .10f);
        inputFrame = LoadArt("Chat/Chat-Input", new Rect(.022f, .292f, .952f, .47f), .15f);
        closeIcon = LoadArt("Settings/Settings-Close", new Rect(.107f, .122f, .77f, .77f));
        SetArt(background, frame, Ink);
        panel.gameObject.AddComponent<MobileUIPanelMotion>().scalePanel = false;

        var landscape = Child("Sơn thủy", panel).gameObject.AddComponent<RawImage>();
        Place(landscape.rectTransform, Vector2.up, Vector2.one, new(8, -67), new(-8, -8));
        landscape.texture = Resources.Load<Texture2D>("LinhCan/Sprites/UnifiedBackground");
        landscape.uvRect = new Rect(.04f, .12f, .92f, .20f);
        landscape.color = new Color(.70f,.84f,.89f);
        landscape.raycastTarget = false;
        var title = Label("Header", panel, "Truyền Âm", 30);
        title.font = GameResources.Load<Font>("Shared/Cultivation/Fonts/CombatPower-Palatino") ?? font;
        title.fontStyle = FontStyle.Bold;
        title.color = new Color(1,.86f,.59f);
        Place(title.rectTransform, Vector2.up, Vector2.one, new(21,-65), new(-64,-7));
        var close = MakeButton("Close", panel, "×", Slate);
        Place((RectTransform)close.transform, Vector2.one, Vector2.one, new(-55, -57), new(-12, -14));
        if (closeIcon)
        {
            SetArt((Image)close.targetGraphic, closeIcon, Slate);
            close.GetComponentInChildren<Text>(true).enabled = false;
        }
        close.onClick.AddListener(() => SetPanel(false));

        worldTab = MakeButton("World", panel, "Thế Giới", Jade);
        sectTab = MakeButton("Sect", panel, "Tông Môn", Slate);
        privateTab = MakeButton("Private", panel, "Riêng", Slate);
        Place((RectTransform)worldTab.transform, new(0, 1), new(1f / 3, 1), new(12, -111), new(-2, -69));
        Place((RectTransform)sectTab.transform, new(1f / 3, 1), new(2f / 3, 1), new(2, -111), new(-2, -69));
        Place((RectTransform)privateTab.transform, new(2f / 3, 1), Vector2.one, new(2, -111), new(-12, -69));
        worldTab.onClick.AddListener(() => SelectChannel(Channel.World));
        sectTab.onClick.AddListener(() => SelectChannel(Channel.Sect));
        privateTab.onClick.AddListener(() => SelectChannel(Channel.Private));
        StyleTabs();
        recipient = MakeInput("Recipient", "Tên tài khoản người nhận", 32);
        Place((RectTransform)recipient.transform, new(0, 1), Vector2.one, new(12, -158), new(-12, -116));
        recipient.onEndEdit.AddListener(_ => UpdateRecipient());
        recipient.gameObject.SetActive(false);

        viewport = Child("History", panel);
        Place(viewport, Vector2.zero, Vector2.one, new(12, 78), new(-12, -117));
        viewport.gameObject.AddComponent<Image>().color = new Color(.027f, .090f, .116f, .96f);
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        historyContent = Child("Content", viewport);
        Place(historyContent, new(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
        historyContent.pivot = new Vector2(.5f, 1);
        scroll.content = historyContent;
        history = Label("Empty", historyContent, EmptyMessage, 15);
        Place(history.rectTransform, Vector2.zero, Vector2.one, new(13, 0), new(-13, 0));
        history.alignment = TextAnchor.MiddleCenter;

        input = MakeInput("Message Input", "Nhập tin nhắn…", 200);
        Place((RectTransform)input.transform, Vector2.zero, Vector2.right, new(12, 12), new(-87, 57));
        send = MakeButton("Send", panel, "Gửi", Jade);
        Place((RectTransform)send.transform, Vector2.right, Vector2.right, new(-82, 12), new(-12, 57));
        send.targetGraphic.color = new Color(.76f,.57f,.31f);
        var sendLabel = send.GetComponentInChildren<Text>(true);
        sendLabel.fontSize = 18;
        sendLabel.color = new Color(.10f,.08f,.04f);
        send.onClick.AddListener(Send);
        status = Label("Status", panel, "", 12);
        status.color = new Color(1, .65f, .48f);
        Place(status.rectTransform, Vector2.zero, Vector2.right, new(13, 56), new(-13, 78));
    }

    private InputField MakeInput(string name, string hint, int limit)
    {
        var field = Child(name, panel);
        var fieldBackground = field.gameObject.AddComponent<Image>();
        SetArt(fieldBackground, inputFrame, Slate);
        var text = Label("Text", field, "", 15);
        var placeholder = Label("Placeholder", field, hint, 15);
        placeholder.color = new Color(.66f, .77f, .77f);
        Place(text.rectTransform, Vector2.zero, Vector2.one, new(10, 3), new(-10, -3));
        Place(placeholder.rectTransform, Vector2.zero, Vector2.one, new(10, 3), new(-10, -3));
        var fieldInput = field.gameObject.AddComponent<InputField>();
        fieldInput.targetGraphic = fieldBackground;
        fieldInput.textComponent = text;
        fieldInput.placeholder = placeholder;
        fieldInput.characterLimit = limit;
        foreach (var label in new[] { text, placeholder })
        {
            var density = label.gameObject.AddComponent<MobileInputTextDensity>();
            density.authoredFontSize = 15;
            density.authoredSizeDelta = new Vector2(-20, -6);
        }
        return fieldInput;
    }

    private void Send()
    {
        if (sending || string.IsNullOrWhiteSpace(input.text)) return;
        if (channel == Channel.Private)
        {
            UpdateRecipient(false);
            if (selectedRecipient.Length == 0)
            {
                status.text = "Nhập tên tài khoản người nhận.";
                recipient.Select();
                return;
            }
        }
        StartCoroutine(Exchange(true));
    }

    private void UpdateRecipient(bool fetch = true)
    {
        if (sending || channel != Channel.Private) return;
        string next = recipient.text.Trim();
        if (selectedRecipient == next) return;
        selectedRecipient = next;
        ResetHistory();
        if (fetch && MobileUIPanelMotion.IsVisible(panel.gameObject)) StartCoroutine(Exchange(false));
    }

    private void SelectChannel(Channel selected)
    {
        if (sending || channel == selected) return;
        channel = selected;
        input.text = "";
        StyleTabs();
        recipient.gameObject.SetActive(channel == Channel.Private);
        Place(viewport, Vector2.zero, Vector2.one, new(12, 78), new(-12, channel == Channel.Private ? -163 : -117));
        ResetHistory();
        StartCoroutine(Exchange(false));
    }

    private void ResetHistory()
    {
        revision++;
        status.text = "";
        messages.Clear();
        lastReply = null;
        Refresh(true);
    }

    private IEnumerator Start()
    {
        if (activeChat != this) yield break;
        while (true)
        {
            if (MobileUIPanelMotion.IsVisible(panel.gameObject)) yield return Exchange(false);
            yield return new WaitForSecondsRealtime(5);
        }
    }

    private IEnumerator Exchange(bool post)
    {
        if (sending || (!post && fetchingRevision == revision) || MobileEntry.SessionCookie != session) yield break;
        int requestedRevision = revision;
        string draft = input.text;
        if (post)
        {
            sending = true;
            send.interactable = false;
            requestedRevision = ++revision;
        }
        else fetchingRevision = requestedRevision;
        Channel requestedChannel = channel;
        string route = requestedChannel == Channel.Private ? "private" : requestedChannel == Channel.Sect ? "sect" : "world";
        string url = Origin + "/api/mobile/chat/" + route;
        if (requestedChannel == Channel.Private && selectedRecipient.Length > 0)
            url += "?recipient=" + UnityWebRequest.EscapeURL(selectedRecipient);
        try
        {
            using var request = new UnityWebRequest(url, post ? "POST" : "GET");
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = 12;
            request.SetRequestHeader("Cookie", session);
            request.SetRequestHeader("Origin", Origin);
            if (post)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Payload { content = draft })));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            yield return request.SendWebRequest();
            if (MobileEntry.SessionCookie != session) yield break;
            if (requestedRevision != revision) yield break;
            string response = request.downloadHandler.text;
            if (!post && request.result == UnityWebRequest.Result.Success && response == lastReply)
            {
                status.text = "";
                yield break;
            }
            Reply reply = null;
            try { reply = JsonUtility.FromJson<Reply>(response); } catch (ArgumentException) { }
            if (request.result != UnityWebRequest.Result.Success || reply?.messages == null)
            {
                status.text = reply?.error ?? "Chưa kết nối được chat.";
                yield break;
            }
            if (post && input.text == draft) input.text = "";
            status.text = "";
            if (response == lastReply) yield break;
            lastReply = response;
            if (RefreshChangedPortraits(reply.messages)) yield break;
            messages.Clear();
            foreach (var message in reply.messages)
            {
                if (message == null || string.IsNullOrWhiteSpace(message.content)) continue;
                messages.Add(message);
                if (messages.Count > 30) messages.RemoveAt(0);
            }
            Refresh(post || historyContent.rect.height <= viewport.rect.height + 1
                || scroll.verticalNormalizedPosition <= .05f);
        }
        finally
        {
            if (post) { sending = false; if (send) send.interactable = true; }
            else if (fetchingRevision == requestedRevision) fetchingRevision = null;
        }
    }

    private bool RefreshChangedPortraits(Message[] latest)
    {
        if (latest.Length != messages.Count || rows.Count < latest.Length) return false;
        for (int i = 0; i < latest.Length; i++)
        {
            var a = messages[i];
            var b = latest[i];
            if (b == null || a.sent != b.sent || a.content != b.content || a.name != b.name ||
                a.peer != b.peer || a.outgoing != b.outgoing) return false;
        }
        for (int i = 0; i < latest.Length; i++)
        {
            var a = messages[i];
            var b = latest[i];
            if (a.equippedOutfit != b.equippedOutfit || a.sect != b.sect || a.appearance != b.appearance)
                SetPortrait(rows[i], b);
            messages[i] = b;
        }
        return true;
    }

    private void Refresh(bool bottom)
    {
        float offset = 4;
        history.enabled = messages.Count == 0;
        for (int i = 0; i < messages.Count; i++)
        {
            if (i == rows.Count) rows.Add(CreateRow());
            var row = rows[i];
            var message = messages[i];
            row.rect.gameObject.SetActive(true);
            string author = Escape(message.name);
            if (channel == Channel.Private)
                author = message.outgoing ? "Bạn → @" + Escape(message.peer) : author + " · @" + Escape(message.peer);
            row.author.text = author;
            row.body.text = message.content;
            row.time.text = message.sent > 0 && message.sent < 253402300799
                ? DateTimeOffset.FromUnixTimeSeconds((long)message.sent).ToLocalTime().ToString("HH:mm") : "";
            SetPortrait(row, message);
            float height = Mathf.Max(58, row.body.preferredHeight + 35);
            Place(row.rect, new(0, 1), Vector2.one, new(5, -offset - height), new(-5, -offset));
            offset += height;
        }
        for (int i = messages.Count; i < rows.Count; i++) rows[i].rect.gameObject.SetActive(false);
        historyContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewport.rect.height, offset + 4));
        if (bottom && panel.gameObject.activeInHierarchy) ScrollToLatest();
    }

    private void ScrollToLatest()
    {
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 0;
    }

    private MessageRow CreateRow()
    {
        var rect = Child("Tin nhắn", historyContent);
        Place(rect, new(0, 1), Vector2.one, new(5, -49), new(-5, 0));
        var avatar = Child("Avatar", rect).gameObject.AddComponent<RawImage>();
        Place(avatar.rectTransform, Vector2.up, Vector2.up, new(4, -46), new(44, -6));
        avatar.raycastTarget = false;
        var initial = Label("Chữ cái đầu", avatar.transform, "", 19);
        Stretch(initial.rectTransform, 0);
        initial.alignment = TextAnchor.MiddleCenter;
        var rule = Child("Phân cách", rect).gameObject.AddComponent<Image>();
        rule.raycastTarget = false;
        rule.color = new Color(.63f,.77f,.74f,.18f);
        Place(rule.rectTransform, Vector2.zero, Vector2.right, new(53,0), new(-5,1));
        var author = Label("Tu sĩ", rect, "", 14);
        author.color = new Color(.96f,.82f,.57f);
        author.horizontalOverflow = HorizontalWrapMode.Wrap;
        Place(author.rectTransform, Vector2.up, Vector2.one, new(53,-24), new(-50,-3));
        var body = Label("Nội dung", rect, "", 16);
        body.supportRichText = false;
        body.color = new Color(.91f,.94f,.91f);
        body.alignment = TextAnchor.UpperLeft;
        body.verticalOverflow = VerticalWrapMode.Overflow;
        Place(body.rectTransform, Vector2.zero, Vector2.one, new(53, 6), new(-6, -25));
        var time = Label("Giờ gửi", rect, "", 11);
        time.color = new Color(.68f, .81f, .83f);
        time.alignment = TextAnchor.MiddleRight;
        Place(time.rectTransform, Vector2.one, Vector2.one, new(-48, -24), new(-5, -3));
        return new MessageRow { rect = rect, avatar = avatar, author = author, body = body, time = time, initial = initial };
    }

    private void SetPortrait(MessageRow row, Message message)
    {
        var avatar = row.avatar;
        var portrait = GetPortrait(SharedPortraits, message.sect, message.appearance >= 2, message.equippedOutfit);
        avatar.texture = portrait.texture;
        avatar.material = portrait.material;
        avatar.uvRect = new Rect(0, 0, 1, 1);
        avatar.enabled = portrait.material != null;
        row.initial.enabled = !avatar.enabled;
        if (row.initial.enabled)
        {
            string name = message.name?.Trim();
            row.initial.text = string.IsNullOrEmpty(name) ? "?" :
                System.Globalization.StringInfo.GetNextTextElement(name).ToUpperInvariant();
        }
    }

    private static int portraitUsers;
    internal static void RetainPortraits() => portraitUsers++;
    internal static void ReleasePortraits()
    {
        if (--portraitUsers != 0) return;
        foreach (var art in SharedPortraits.Values)
            if (art.material) Destroy(art.material);
        SharedPortraits.Clear();
    }

    internal static (Texture2D texture, Material material) GetPortrait(
        Dictionary<string, (Texture2D texture, Material material)> cache, string sectId, bool female, int outfit = 0)
    {
        string sect = sectId switch
        {
            "linhkhe" => "LinhKhe", "huyetkhe" => "HuyetKhe", "dankhe" => "DanKhe", _ => ""
        };
        if (sect.Length == 0) return default;
        string baseKey = sect + (female ? "-Female" : "-Male");
        string key = outfit > 0 ? baseKey + "-Outfit-" + outfit : baseKey;
        if (!cache.TryGetValue(key, out var portrait))
        {
            string path = "Mobile/Characters/" + sect + "/" + baseKey + (sect == "LinhKhe" ? "-LuyenKhi" : "");
            var sprite = CultivationAppearances.OutfitSprite(outfit) ?? GameResources.Load<Sprite>(path);
            var texture = sprite ? sprite.texture : GameResources.Load<Texture2D>(path);
            var source = GameResources.Load<Material>("Mobile/UI/Mentorship/MentorshipAvatar");
            Material material = null;
            if (texture && source)
            {
                material = new Material(source);
                var region = sprite ? sprite.rect : new Rect(0, 0, texture.width, texture.height);
                material.SetVector("_PortraitRect", new Vector4((region.x + region.width * .24f) / texture.width,
                    (region.y + region.height * .48f) / texture.height, region.width * .52f / texture.width,
                    region.height * .52f / texture.height));
            }
            portrait = (texture, material);
            cache[key] = portrait;
        }
        return portrait;
    }

    private void StyleTabs()
    {
        StyleTab(worldTab, channel == Channel.World);
        StyleTab(sectTab, channel == Channel.Sect);
        StyleTab(privateTab, channel == Channel.Private);
    }

    private void StyleTab(Button tab, bool selected)
    {
        var image = (Image)tab.targetGraphic;
        image.color = selected ? new Color(.10f,.31f,.30f) : new Color(.045f,.14f,.16f);
        var label = tab.GetComponentInChildren<Text>(true);
        label.color = selected ? new Color(1,.87f,.60f) : new Color(.74f,.82f,.81f);
        var line = tab.transform.Find("Chỉ vàng");
        if (!line)
        {
            var accent = Child("Chỉ vàng", tab.transform).gameObject.AddComponent<Image>();
            accent.raycastTarget = false;
            accent.color = new Color(.89f,.70f,.38f);
            Place(accent.rectTransform, Vector2.zero, Vector2.right, new(4,0), new(-4,2));
            line = accent.transform;
        }
        line.gameObject.SetActive(selected);
    }

    private Sprite LoadArt(string path, Rect uv, float borderRatio = 0)
    {
        var texture = GameResources.Load<Texture2D>("Mobile/UI/" + path);
        if (!texture) return null;
        var rect = new Rect(uv.x * texture.width, uv.y * texture.height, uv.width * texture.width, uv.height * texture.height);
        float border = Mathf.Min(rect.width, rect.height) * borderRatio;
        float pixelsPerUnit = border > 0 ? Mathf.Max(100, border * 10) : 100;
        var sprite = Sprite.Create(texture, rect, Vector2.one * .5f, pixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.one * border);
        createdSprites.Add(sprite);
        return sprite;
    }

    private static void SetArt(Image image, Sprite sprite, Color fallback)
    {
        image.sprite = sprite;
        image.type = sprite && sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        image.color = sprite ? Color.white : fallback;
    }

    private static RectTransform Child(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private Text Label(string name, Transform parent, string value, int size)
    {
        var text = Child(name, parent).gameObject.AddComponent<MobileSharpText>();
        text.font = font;
        text.fontSize = size;
        text.color = Cream;
        text.text = value;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        return text;
    }

    private Button MakeButton(string name, Transform parent, string caption, Color color)
    {
        var rect = Child(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        rect.gameObject.AddComponent<MobileUIFeedback>();
        if (caption != null)
        {
            var label = Label("Label", rect, caption, 16);
            Stretch(label.rectTransform, 0);
            label.alignment = TextAnchor.MiddleCenter;
        }
        return button;
    }

    private static void Stretch(RectTransform rect, float inset) =>
        Place(rect, Vector2.zero, Vector2.one, Vector2.one * inset, -Vector2.one * inset);

    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = low;
        rect.offsetMax = high;
    }

    private static string Escape(string value) => (value ?? "").Replace("<", "‹").Replace(">", "›");
}
