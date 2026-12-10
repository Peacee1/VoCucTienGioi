using System;
using System.Collections;
using System.Collections.Generic;
using Cultivation.Expedition;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MobileExpeditionControls : MonoBehaviour
{
    [SerializeField] private MobileJoystick joystick;
    [SerializeField] private Button normalAttack;
    [SerializeField] private Button autoAttack;
    [SerializeField] private Button returnButton;
    [SerializeField] private Text coinBalance;
    [SerializeField] private GameObject coinFrame;
    private bool coinBalanceShown;
    private long displayedBalance;
    private int walletRevision;
    private bool checkingWallet;
    [Serializable] private sealed class WalletSnapshot { public long balance, pending; }

    private IEnumerator Start()
    {
        if (!coinBalance || string.IsNullOrEmpty(MobileEntry.SessionCookie)) yield break;
        using var request = UnityWebRequest.Get("https://tutienonline.peacee1.io.vn/api/shop");
        request.SetRequestHeader("Cookie", MobileEntry.SessionCookie);
        request.timeout = 8;
        yield return request.SendWebRequest();
        if (coinBalanceShown || checkingWallet || request.result != UnityWebRequest.Result.Success) yield break;
        WalletSnapshot wallet = null;
        try { wallet = JsonUtility.FromJson<WalletSnapshot>(request.downloadHandler.text); }
        catch (ArgumentException) { }
        if (wallet != null) ShowCoinBalance(wallet.balance);
    }
    [SerializeField] private Button[] skills = new Button[3];
    [SerializeField] private Text[] cooldownLabels = new Text[3];
    [SerializeField] private RawImage minimap;
    [SerializeField] private Camera mapCamera;
    private bool lacTran;
    private string mapQuery;
    private Vector2 MapMin => lacTran ? new(-LacTranTerrain.Width / 2, 0) : new(ExpeditionTerrain.MapLeft, ExpeditionTerrain.MapBottom);
    private Vector2 MapMax => lacTran ? new(LacTranTerrain.Width / 2, LacTranTerrain.Length) : new(ExpeditionTerrain.MapRight, ExpeditionTerrain.MapTop);
    private Vector2 MapSize => MapMax - MapMin;
    private static readonly Color32 ForestColor = new(35, 80, 62, 255);
    private static readonly Color32 PlainsColor = new(95, 125, 59, 255);
    private static readonly Color32 SandColor = new(181, 132, 76, 255);
    private static readonly Color32 RiverColor = new(43, 104, 147, 255);
    private Vector2 mapOrigin;
    private float mapZoom = 1f;
    private int firstTouchId, secondTouchId;
    private float pinchDistance;
    private Vector2 pinchAnchor;
    private readonly List<(Vector2 ground, Color32 color, int radius, bool outline)> mapMarkers = new();
    private const int MapWidth = 128, MapHeight = 128, MapPadding = 4;
    private Texture2D mapTexture;
    private Color32[] mapBackground, mapPixels;
    private Vector2? bossMapPosition;
    private RawImage bossMarker;
    private Text bossHealthLabel;
    private Image bossHealthFill;

    internal void SetBossMapPosition(Vector2? ground)
    {
        bossMapPosition = ground;
        if (bossMarker || !ground.HasValue || !minimap) return;
        var icon = GameResources.Load<Texture2D>("Mobile/UI/Expedition/Boss-Minimap");
        if (!icon) return;
        bossMarker = new GameObject("Boss Minimap", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        bossMarker.transform.SetParent(minimap.transform, false);
        bossMarker.texture = icon;
        bossMarker.raycastTarget = false;
        bossMarker.rectTransform.sizeDelta = new Vector2(18, 18);
    }

    private void PositionBossMarker()
    {
        if (!bossMarker) return;
        Vector2 point = bossMapPosition.HasValue ? MapPixel(bossMapPosition.Value) : new Vector2(-1, -1);
        bool visible = point.x >= 0 && point.x < MapWidth && point.y >= 0 && point.y < MapHeight;
        bossMarker.gameObject.SetActive(visible);
        if (!visible) return;
        var rect = bossMarker.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(point.x / (MapWidth - 1), point.y / (MapHeight - 1));
        rect.anchoredPosition = Vector2.zero;
    }

    internal void ShowBossHealth(string name, float hp, float maxHp)
    {
        if (string.IsNullOrEmpty(name) || maxHp <= 0f)
        {
            if (bossHealthLabel) bossHealthLabel.transform.parent.gameObject.SetActive(false);
            return;
        }
        if (!bossHealthLabel) CreateBossHealth();
        bossHealthLabel.transform.parent.gameObject.SetActive(true);
        bossHealthLabel.text = name + "  ·  " + hp.ToString("N0") + " / " + maxHp.ToString("N0");
        bossHealthFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(hp / maxHp), 1);
    }

    private void CreateBossHealth()
    {
        var root = new GameObject("Máu Boss", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        root.anchorMin = new Vector2(.21f, 1f);
        root.anchorMax = new Vector2(.79f, 1f);
        root.pivot = new Vector2(.5f, 1f);
        root.anchoredPosition = new Vector2(0, -76);
        root.sizeDelta = new Vector2(0, 37);
        var track = CreateBossHealthImage(root, "Nền", new Color(.16f, .045f, .05f), Vector2.zero, new Vector2(1, .28f));
        bossHealthFill = CreateBossHealthImage(track.rectTransform, "Máu còn lại", new Color(.87f, .21f, .19f), Vector2.zero, Vector2.one);
        bossHealthLabel = new GameObject("Tên và máu", typeof(RectTransform), typeof(MobileSharpText)).GetComponent<Text>();
        var label = bossHealthLabel.rectTransform;
        label.SetParent(root, false);
        label.anchorMin = new Vector2(0, .28f);
        label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
        bossHealthLabel.font = coinBalance && coinBalance.font ? coinBalance.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bossHealthLabel.alignment = TextAnchor.MiddleCenter;
        bossHealthLabel.fontSize = 13;
        bossHealthLabel.color = new Color(1f, .87f, .65f);
        bossHealthLabel.raycastTarget = false;
    }

    private static Image CreateBossHealthImage(RectTransform parent, string name, Color color, Vector2 min, Vector2 max)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public const float SkillCooldownSeconds = 15f;
    public const float AttackRange = 6.4f;
    public const float BloodSwordRange = 10f;
    internal static float RangeFor(string sect, int action) => (sect, action) switch
    {
        ("huyetkhe", 2) => BloodSwordRange,
        ("linhkhe", 1) or ("huyetkhe", 3) or ("dankhe", 2) => 10f,
        ("linhkhe", 2) => 8f,
        ("linhkhe", 3) => 7f,
        ("dankhe", 3) => 12f,
        _ => AttackRange
    };
    private double controlEndsAt;
    private bool downed;
    private double respawnTime;
    private GameObject deathOverlay;
    private Text deathCountdown;
    private Text reviveFeedback;
    private Button copperRevive, spiritRevive;
    private double serverReviveAt;
    private bool reviving;
    [Serializable] private sealed class ReviveInput { public string currency; public double reviveAt; }
    [Serializable] private sealed class ReviveResult { public long balance; public string error; }
    internal bool EventInputLocked { get; set; }
    internal bool EventPreparing { get; set; }
    internal Vector2 PreparationCenter { get; set; }
    internal const float PreparationRadius = 17f;
    internal bool IsControlled => downed || EventInputLocked || Time.realtimeSinceStartupAsDouble < controlEndsAt;
    internal void SetRespawn(bool dead, double reviveAt, double serverTime)
    {
        if (reviveAt != serverReviveAt && reviveFeedback) reviveFeedback.text = "";
        serverReviveAt = reviveAt;
        downed = dead;
        respawnTime = Time.realtimeSinceStartupAsDouble + Math.Max(0, reviveAt - serverTime);
        if (dead)
        {
            PreviewAction = -1;
            if (!deathOverlay) CreateDeathOverlay();
        }
        if (deathOverlay) deathOverlay.SetActive(dead);
        if (dead) UpdateDeathCountdown();
    }

    private void CreateDeathOverlay()
    {
        deathOverlay = new GameObject("Chờ hồi sinh", typeof(RectTransform), typeof(Image));
        var root = (RectTransform)deathOverlay.transform;
        root.SetParent(transform, false);
        root.SetAsLastSibling();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var shade = deathOverlay.GetComponent<Image>();
        shade.color = new Color(0, 0, 0, .83f);
        shade.raycastTarget = false;
        deathCountdown = new GameObject("Đếm ngược", typeof(RectTransform), typeof(MobileSharpText)).GetComponent<MobileSharpText>();
        deathCountdown.transform.SetParent(root, false);
        deathCountdown.rectTransform.sizeDelta = new Vector2(310, 108);
        deathCountdown.font = coinBalance && coinBalance.font ? coinBalance.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        deathCountdown.alignment = TextAnchor.MiddleCenter;
        deathCountdown.fontSize = 24;
        deathCountdown.color = new Color(1, .88f, .65f);
        deathCountdown.raycastTarget = false;
        copperRevive = CreateReviveButton(root, -82, "20.000 tiền đồng", "copper");
        spiritRevive = CreateReviveButton(root, 82, "1 linh thạch", "spirit");
        reviveFeedback = CreateReviveLabel(root, new Vector2(0, -118), new Vector2(320, 35), 15);
        reviveFeedback.color = new Color(1, .55f, .48f);
        if (returnButton) returnButton.transform.SetAsLastSibling();
    }

    private Text CreateReviveLabel(Transform parent, Vector2 position, Vector2 size, int fontSize)
    {
        var label = new GameObject("Nhãn hồi sinh", typeof(RectTransform), typeof(MobileSharpText)).GetComponent<Text>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        label.font = deathCountdown.font;
        label.color = deathCountdown.color;
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = fontSize;
        label.raycastTarget = false;
        return label;
    }

    private Button CreateReviveButton(Transform parent, float x, string caption, string currency)
    {
        var button = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
        var rect = (RectTransform)button.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x, -74);
        rect.sizeDelta = new Vector2(152, 44);
        button.targetGraphic = button.GetComponent<Image>();
        button.targetGraphic.color = new Color(.12f, .32f, .32f);
        CreateReviveLabel(rect, Vector2.zero, rect.sizeDelta, 15).text = caption;
        button.onClick.AddListener(() => { if (!reviving && downed && serverReviveAt > 0) StartCoroutine(QuickRevive(currency)); });
        return button;
    }

    private IEnumerator QuickRevive(string currency)
    {
        reviving = true;
        double requestedRevive = serverReviveAt;
        reviveFeedback.text = "";
        try
        {
            const string origin = "https://tutienonline.peacee1.io.vn";
            using var request = new UnityWebRequest(origin + "/api/mobile/expedition/revive" + mapQuery, "POST");
            var input = new ReviveInput { currency = currency, reviveAt = requestedRevive };
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(input)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Cookie", MobileEntry.SessionCookie);
            request.SetRequestHeader("Origin", origin);
            request.timeout = 8;
            yield return request.SendWebRequest();
            ReviveResult result = null;
            try { result = JsonUtility.FromJson<ReviveResult>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (request.result == UnityWebRequest.Result.Success && result != null)
            {
                walletRevision++;
                if (!checkingWallet) ShowCoinBalance(result.balance);
            }
            else if (requestedRevive == serverReviveAt)
                reviveFeedback.text = result?.error ?? "Chưa thể hồi sinh nhanh.";
        }
        finally { reviving = false; }
    }

    private void UpdateDeathCountdown()
    {
        if (!deathCountdown) return;
        int seconds = Mathf.CeilToInt((float)Math.Max(0, respawnTime - Time.realtimeSinceStartupAsDouble));
        copperRevive.interactable = spiritRevive.interactable = seconds > 0 && !reviving;
        string message = $"Đã gục xuống\nHồi sinh sau {seconds} giây";
        if (deathCountdown.text != message) deathCountdown.text = message;
    }
    internal bool AutoEnabled { get; private set; }
    internal Vector2 AutoMovement { get; set; }
    private Vector2 keyboardMovement;
    private Vector2 ManualMovement => joystick && joystick.Value.sqrMagnitude >= .0025f
        ? joystick.Value : keyboardMovement;
    internal bool HasManualMovement => ManualMovement.sqrMagnitude >= .0025f;
    internal bool WaitingForEntryPosition { get; set; }
    public Vector2 Movement => WaitingForEntryPosition || IsControlled ? Vector2.zero : HasManualMovement ? ManualMovement
        : AutoEnabled && !EventPreparing ? AutoMovement : Vector2.zero;
    internal void SetControlTime(double remaining)
    {
        controlEndsAt = Time.realtimeSinceStartupAsDouble + Math.Max(0, remaining);
        if (IsControlled) PreviewAction = -1;
        RefreshButtons();
    }
    public event Action<int> AttackRequested;
    public int PreviewAction { get; private set; } = -1;
    private int previewPointer;

    private readonly double[] readyAt = new double[3];
    private bool connected;
    private double serverClockOffset;
    private double normalReadyAt;

    private void Awake()
    {
        mapQuery = MobileExpeditionMapPicker.MapQuery(gameObject.scene);
        lacTran = mapQuery.Length > 0;
        if (gameObject.scene.path == MobileExpeditionMapPicker.MineScene)
            gameObject.AddComponent<CrystalMinePrompt>();
        AutoEnabled = !lacTran && MobileExpeditionLoading.ConsumeAutoOnEntry();
        if (returnButton) returnButton.onClick.AddListener(ReturnToCourtyard);
        InitializeMinimap();
        ApplyActionIcon(normalAttack, "Normal");
        if (autoAttack)
        {
            autoAttack.onClick.AddListener(ToggleAuto);
            RefreshAutoButton();
        }
        string sect = MobileServantArea.CurrentProfile?.sect;
        string set = sect == "linhkhe" ? "LinhKhe" : sect == "huyetkhe" ? "HuyetKhe" :
            sect == "dankhe" ? "DanKhe" : null;
        if (joystick) joystick.ApplySectArt(set ?? "LinhKhe");
        BindAction(normalAttack, 0);
        for (int i = 0; i < 3 && i < skills.Length; i++)
        {
            int action = i + 1;
            if (skills[i])
            {
                if (set != null) ApplyActionIcon(skills[i], set + "-" + action);
                BindAction(skills[i], action);
            }
        }
        RefreshButtons();
    }

    private bool mapTitleShown;

    internal void ShowMapTitle()
    {
        if (mapTitleShown || lacTran) return;
        mapTitleShown = true;
        var sprite = GameResources.Load<Sprite>("Mobile/UI/Expedition/ManHoangThaoNguyen");
        if (sprite) StartCoroutine(FadeMapTitle(sprite));
    }

    private IEnumerator FadeMapTitle(Sprite sprite)
    {
        var image = new GameObject("Expedition Map Title", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(.08f, .61f);
        rect.anchorMax = new Vector2(.92f, .77f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.color = new Color(1, 1, 1, 0);

        const float fadeIn = .65f, hold = 3.25f, fadeOut = 1.1f;
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < fadeIn + hold + fadeOut)
        {
            float elapsed = Time.unscaledTime - start;
            float alpha = elapsed < fadeIn
                ? Mathf.SmoothStep(0, 1, elapsed / fadeIn)
                : Mathf.SmoothStep(1, 0, Mathf.Clamp01((elapsed - fadeIn - hold) / fadeOut));
            image.color = new Color(1, 1, 1, alpha);
            yield return null;
        }
        Destroy(image.gameObject);
    }

    private void ReturnToCourtyard()
    {
        returnButton.interactable = false;
        AutoEnabled = false;
        AutoMovement = Vector2.zero;
        SceneManager.LoadSceneAsync(MobileServantArea.SceneName, LoadSceneMode.Single);
    }

    internal void EnableCrystalAuto()
    {
        if (!AutoEnabled) ToggleAuto();
    }

    private void ToggleAuto()
    {
        AutoEnabled = !AutoEnabled;
        AutoMovement = Vector2.zero;
        RefreshAutoButton();
    }

    internal void ReceiveCoinPickup(long balance, int amount, bool queued)
    {
        walletRevision++;
        if (!queued && !checkingWallet)
        {
            ShowCoinBalance(balance);
            return;
        }
        if (coinBalanceShown) ShowCoinBalance(displayedBalance + amount);
        if (!checkingWallet)
        {
            checkingWallet = true;
            StartCoroutine(ReconcileCoinBalance());
        }
    }

    private IEnumerator ReconcileCoinBalance()
    {
        float retryDelay = .75f;
        while (checkingWallet)
        {
            yield return new WaitForSecondsRealtime(retryDelay);
            int revision = walletRevision;
            using var request = UnityWebRequest.Get("https://tutienonline.peacee1.io.vn/api/mobile/expedition/wallet");
            request.SetRequestHeader("Cookie", MobileEntry.SessionCookie);
            request.timeout = 5;
            yield return request.SendWebRequest();
            if (request.responseCode == 401) break;
            WalletSnapshot wallet = null;
            if (request.result == UnityWebRequest.Result.Success)
            {
                try { wallet = JsonUtility.FromJson<WalletSnapshot>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            }
            if (wallet != null && revision == walletRevision)
            {
                ShowCoinBalance(wallet.balance);
                if (wallet.pending == 0) break;
            }
            retryDelay = wallet == null ? Mathf.Min(8f, retryDelay * 2f) : 1.5f;
        }
        checkingWallet = false;
    }

    private void ShowCoinBalance(long balance)
    {
        if (!coinBalance) return;
        displayedBalance = balance;
        coinBalanceShown = true;
        coinBalance.text = Math.Max(0, balance).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
        if (coinFrame) coinFrame.SetActive(true);
    }

    private void RefreshAutoButton()
    {
        if (autoAttack.image)
            autoAttack.image.color = AutoEnabled ? Color.white : new Color(.68f, .68f, .68f, .78f);
    }

    internal bool TryAutoAction(int action)
    {
        if (!AutoEnabled || !CanAttack(action) || AttackRequested == null) return false;
        AttackRequested.Invoke(action);
        return true;
    }

    private void InitializeMinimap()
    {
        if (!minimap) return;
        mapTexture = new Texture2D(MapWidth, MapHeight, TextureFormat.RGBA32, false);
        mapTexture.wrapMode = TextureWrapMode.Clamp;
        mapBackground = new Color32[MapWidth * MapHeight];
        mapPixels = new Color32[mapBackground.Length];
        RebuildMapBackground();
        minimap.texture = mapTexture;
        CommitMinimap();
    }

    private static Vector2 MapPixelSpan => new(MapWidth - 1 - 2 * MapPadding, MapHeight - 1 - 2 * MapPadding);

    private Vector2 MapPixel(Vector2 ground)
    {
        Vector2 offset = ground - MapMin;
        Vector2 uv = new(offset.x / MapSize.x, offset.y / MapSize.y);
        return Vector2.one * MapPadding + Vector2.Scale((uv - mapOrigin) * mapZoom, MapPixelSpan);
    }

    private void RebuildMapBackground()
    {
        for (int y = 0; y < MapHeight; y++)
        {
            for (int x = 0; x < MapWidth; x++)
            {
                bool edge = x == 0 || y == 0 || x == MapWidth - 1 || y == MapHeight - 1;
                Vector2 uv = new((x - MapPadding) / MapPixelSpan.x, (y - MapPadding) / MapPixelSpan.y);
                uv = mapOrigin + uv / mapZoom;
                Vector2 ground = MapMin + Vector2.Scale(MapSize, uv);
                bool outside = ground.x < MapMin.x || ground.x > MapMax.x || ground.y < MapMin.y || ground.y > MapMax.y;
                mapBackground[y * MapWidth + x] = edge ? new Color32(187, 153, 87, 255)
                    : outside ? new Color32(15, 31, 36, 220)
                    : mapQuery == "?map=" + MobileExpeditionMapPicker.MineKey ? (CrystalMineTerrain.Clearance(ground) >= 0 ? new Color(.45f,.42f,.50f) : new Color(.035f,.05f,.11f))
                    : mapQuery == "?map=" + MobileExpeditionMapPicker.SeaKey ? (LongCungTerrain.Clearance(ground) >= 0 ? new Color(.45f,.72f,.62f) : new Color(.02f,.12f,.19f))
                    : lacTran ? LacTranTerrain.MinimapColor(ground)
                    : ExpeditionTerrain.NearRiver(ground, 0f) ? RiverColor
                    : ground.x >= ExpeditionTerrain.SandEdge(ground.y) ? SandColor
                    : ground.x <= ExpeditionTerrain.ForestEdge(ground.y) ? ForestColor
                    : PlainsColor;
            }
        }
    }

    internal bool BeginMinimap()
    {
        mapMarkers.Clear();
        return mapTexture;
    }

    internal void PlotMinimap(Vector2 ground, Color32 color, int radius, bool outline = false) =>
        mapMarkers.Add((ground, color, radius, outline));

    private void DrawMapMarker(Vector2 ground, Color32 color, int radius, bool outline)
    {
        Vector2Int center = Vector2Int.RoundToInt(MapPixel(ground));
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int squared = dx * dx + dy * dy;
                if (squared > radius * radius) continue;
                SetMapPixel(center.x + dx, center.y + dy, outline && squared > (radius - 1) * (radius - 1)
                    ? new Color32(13, 28, 35, 255) : color);
            }
    }

    private void SetMapPixel(int x, int y, Color32 color)
    {
        if (x > 0 && x < MapWidth - 1 && y > 0 && y < MapHeight - 1)
            mapPixels[y * MapWidth + x] = color;
    }

    private Vector2 CameraMapPixel(float x, float y)
    {
        Vector3 point = mapCamera.ViewportToWorldPoint(new Vector3(x, y, mapCamera.nearClipPlane));
        return MapPixel(ExpeditionTerrain.Unproject(point));
    }

    private void DrawCameraEdge(Vector2 a, Vector2 b)
    {
        Vector2 delta = b - a;
        int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)));
        for (int i = 0; i <= steps; i++)
        {
            Vector2Int pixel = Vector2Int.RoundToInt(Vector2.Lerp(a, b, i / (float)Mathf.Max(1, steps)));
            SetMapPixel(pixel.x, pixel.y, new Color32(255, 249, 222, 255));
        }
    }

    internal void CommitMinimap()
    {
        Array.Copy(mapBackground, mapPixels, mapPixels.Length);
        if (mapCamera)
        {
            Vector2 bottomLeft = CameraMapPixel(0, 0), bottomRight = CameraMapPixel(1, 0);
            Vector2 topLeft = CameraMapPixel(0, 1), topRight = CameraMapPixel(1, 1);
            DrawCameraEdge(bottomLeft, bottomRight);
            DrawCameraEdge(bottomRight, topRight);
            DrawCameraEdge(topRight, topLeft);
            DrawCameraEdge(topLeft, bottomLeft);
        }
        foreach (var marker in mapMarkers)
            DrawMapMarker(marker.ground, marker.color, marker.radius, marker.outline);
        mapTexture.SetPixels32(mapPixels);
        mapTexture.Apply(false);
        PositionBossMarker();
        var safe = UnityEngine.Device.Screen.safeArea;
        int width = UnityEngine.Device.Screen.width, height = UnityEngine.Device.Screen.height;
        if (width > 0 && height > 0 && safe.width > 0 && safe.height > 0)
            minimap.rectTransform.anchorMin = minimap.rectTransform.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
    }

    private void UpdateMinimapZoom()
    {
        var touchscreen = Touchscreen.current;
        if (!mapTexture || touchscreen == null) return;

        var rect = minimap.rectTransform;
        var canvas = minimap.canvas;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 first = default, second = default;
        int firstId = 0, secondId = 0, count = 0;
        foreach (var touch in touchscreen.touches)
        {
            if (!touch.press.isPressed ||
                !RectTransformUtility.RectangleContainsScreenPoint(rect, touch.startPosition.ReadValue(), uiCamera))
                continue;
            if (count++ == 0)
            {
                first = touch.position.ReadValue();
                firstId = touch.touchId.ReadValue();
                continue;
            }
            second = touch.position.ReadValue();
            secondId = touch.touchId.ReadValue();
            break;
        }
        if (count < 2)
        {
            pinchDistance = 0f;
            return;
        }

        float distance = Vector2.Distance(first, second);
        if (distance < 1f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect, (first + second) * .5f, uiCamera, out var local))
            return;
        Vector2 uv = new((local.x - rect.rect.xMin) / rect.rect.width, (local.y - rect.rect.yMin) / rect.rect.height);
        Vector2 pixel = Vector2.Scale(uv, new Vector2(MapWidth - 1, MapHeight - 1)) - Vector2.one * MapPadding;
        uv = new Vector2(pixel.x / MapPixelSpan.x, pixel.y / MapPixelSpan.y);
        if (pinchDistance <= 0f || firstId != firstTouchId || secondId != secondTouchId)
        {
            firstTouchId = firstId;
            secondTouchId = secondId;
            pinchDistance = distance;
            pinchAnchor = mapOrigin + uv / mapZoom;
            return;
        }

        float zoom = Mathf.Clamp(mapZoom * distance / pinchDistance, 1f, 4f);
        pinchDistance = distance;
        float limit = 1f - 1f / zoom;
        Vector2 origin = pinchAnchor - uv / zoom;
        origin = new Vector2(Mathf.Clamp(origin.x, 0, limit), Mathf.Clamp(origin.y, 0, limit));
        if (Mathf.Approximately(zoom, mapZoom) && origin == mapOrigin) return;
        mapZoom = zoom;
        mapOrigin = origin;
        RebuildMapBackground();
        CommitMinimap();
    }

    private void OnDestroy()
    {
        if (mapTexture) Destroy(mapTexture);
    }

    private void BindAction(Button button, int action)
    {
        if (!button) return;
        button.onClick.AddListener(() => Request(action));
        if (!button.TryGetComponent<EventTrigger>(out var trigger))
            trigger = button.gameObject.AddComponent<EventTrigger>();
        AddPointerEvent(trigger, EventTriggerType.PointerDown, pointer =>
        {
            if (PreviewAction >= 0 || pointer.button != PointerEventData.InputButton.Left || !button.IsInteractable()) return;
            PreviewAction = action;
            previewPointer = pointer.pointerId;
        });
        AddPointerEvent(trigger, EventTriggerType.PointerUp, pointer => EndPreview(action, pointer));
        AddPointerEvent(trigger, EventTriggerType.PointerExit, pointer => EndPreview(action, pointer));
    }

    private static void AddPointerEvent(EventTrigger trigger, EventTriggerType type, Action<PointerEventData> listener)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => listener((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    private void EndPreview(int action, PointerEventData pointer)
    {
        if (PreviewAction == action && previewPointer == pointer.pointerId) PreviewAction = -1;
    }

    private void OnDisable() => PreviewAction = -1;

    private static void ApplyActionIcon(Button button, string key)
    {
        if (!button || !button.image) return;
        var art = GameResources.Load<Sprite>("Mobile/UI/Expedition/Action-" + key);
        if (!art) return;
        button.image.sprite = art;
        button.image.color = Color.white;
        button.image.preserveAspect = true;
        var label = button.transform.Find("Label");
        if (label) label.gameObject.SetActive(false);
    }

    // Use absolute times from the server's snapshot. Rejected actions never start a cooldown.
    public void ApplyServerCooldowns(double serverNow, double skillOne, double skillTwo, double skillThree, double normalReady = 0)
    {
        serverClockOffset = serverNow - Time.realtimeSinceStartupAsDouble;
        readyAt[0] = skillOne;
        readyAt[1] = skillTwo;
        readyAt[2] = skillThree;
        normalReadyAt = normalReady;
        connected = true;
        RefreshButtons();
    }

    public void SetDisconnected()
    {
        connected = false;
        RefreshButtons();
    }

    private void Update()
    {
        ReadKeyboard();
        if (downed) UpdateDeathCountdown();
        RefreshButtons();
        UpdateMinimapZoom();
    }

    private void ReadKeyboard()
    {
        keyboardMovement = Vector2.zero;
        var keyboard = Keyboard.current;
        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (keyboard == null || !Application.isFocused ||
            (selected && selected.GetComponentInParent<InputField>())) return;

        float horizontal = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float vertical = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        keyboardMovement = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);

        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) Request(1);
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) Request(2);
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) Request(3);
    }
    private int SecondsRemaining(int index)
    {
        double now = Time.realtimeSinceStartupAsDouble + serverClockOffset;
        return Mathf.CeilToInt(Mathf.Clamp((float)(readyAt[index] - now), 0f, SkillCooldownSeconds));
    }

    private void Request(int action)
    {
        if (IsControlled) return;
        if (CanAttack(action))
            AttackRequested?.Invoke(action);
    }

    private bool CanAttack(int action) =>
        !IsControlled && !EventPreparing && connected && (action == 0 ? NormalReady() : SecondsRemaining(action - 1) == 0);

    private bool NormalReady() => connected && Time.realtimeSinceStartupAsDouble + serverClockOffset >= normalReadyAt;

    private void RefreshButtons()
    {
        bool normalAvailable = !IsControlled && !EventPreparing && NormalReady();
        if (normalAttack && normalAttack.interactable != normalAvailable)
            normalAttack.interactable = normalAvailable;
        for (int i = 0; i < 3; i++)
        {
            int seconds = connected ? SecondsRemaining(i) : 0;
            bool available = !IsControlled && !EventPreparing && connected && seconds == 0;
            if (i < skills.Length && skills[i] && skills[i].interactable != available)
                skills[i].interactable = available;
            if (i < cooldownLabels.Length && cooldownLabels[i])
            {
                string label = seconds > 0 ? seconds.ToString() : "";
                if (cooldownLabels[i].text != label) cooldownLabels[i].text = label;
            }
        }
    }
}
