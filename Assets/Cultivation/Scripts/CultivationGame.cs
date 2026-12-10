using System;

using System.Collections.Generic;

using System.IO;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.SceneManagement;

using UnityEngine.InputSystem;



public sealed partial class CultivationGame : MonoBehaviour

{

    [SerializeField] private Transform sectSign;

    [SerializeField] private Sprite sectBackground;

    [SerializeField] private bool bloodSect;

    [SerializeField] private bool elixirSect;

    private string SectName => elixirSect ? "Đan Khê Tông" : bloodSect ? "Huyết Khê Tông" : "Linh Khê Tông";

    [SerializeField] private GameObject breakthroughFx;

    [SerializeField] private GameObject breakthroughOrbitalFx;

    [SerializeField] private GameObject cultivationFx;

    [SerializeField] private AudioClip backgroundMusic;

    private AudioSource normalMusicSource;

    private AudioSource siegeMusicSource;

    private bool siegeMusicPlaying;

    [SerializeField] private AudioClip breakthroughSound;

    [SerializeField, Range(0, 1)] private float musicVolume = .18f;

    private readonly string[] simulationNames = {

        "peacee1_demo", "linhmay07", "kiet_choi_vui", "maytrang_21", "minhtam2608",

        "meomeolac", "anhdz_404", "tramne02", "tieuholy", "phamkhoi_91",

        "nhohathu", "tui_la_nam", "nabilinh_17", "vyngoc26", "ngaomong_8",

        "banhbaonho", "lochanh_23", "thienanday", "nhiphat102", "congiolang",

        "manhho_88", "bongbuoi13", "tutieu09", "vuvansang_5", "tranglemon",

        "moonnguyen_16", "cutidat", "chillcungminh5", "gaunau303", "haiduong_97",

        "saobangnhi", "hoangduy_019", "miumiulam", "caothao", "thuyngu18",

        "junvo_56", "nhatlam007", "comrangmlem", "tuyetmai_22", "domdomha",

        "vietkhoa_11", "nuocdua55", "linhchi_kun", "tieuphong6", "kikitran",

        "sangmap_06", "baoan129", "camcamtu", "uyenmi_27", "anmay202"

    };

    private int nextSimulationName;

    [Serializable] private sealed class SaveData

    {

        public int version;

        public List<DonationEvent> donationEvents=new List<DonationEvent>();

        public List<CultivationGift> deferredGifts;

        public List<string> pendingSiegeContests;

        public List<string> departedAccounts;

        public List<DiscipleState> admissions = new List<DiscipleState>();

        public List<DiscipleState> disciples = new List<DiscipleState>();

        public List<string> processedGiftIds = new List<string>();

    }

    private readonly List<DiscipleState> disciples = new List<DiscipleState>();

    private readonly Dictionary<string, DiscipleState> byId = new Dictionary<string, DiscipleState>(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> processedGifts = new HashSet<string>(StringComparer.Ordinal);

    private readonly List<string> savedGiftIds = new List<string>();

    private readonly Queue<string> simulatedGiftIds = new Queue<string>();

    private readonly Sprite[] portraits = new Sprite[4];

    private Camera gameCamera;

    private CultivationChat chat;

    private const int FrameWidth = 1080;

    private const int FrameHeight = 1920;

    private Canvas canvas;

    private Canvas outputCanvas;

    private RenderTexture portraitFrame;

    private Font font;

    private Material spriteMaterial;

    private Sprite caveSprite;

    private DiscipleState simulatedDisciple;

    private CultivationWorld world;

    private CultivationVoice voice;

    [SerializeField] private int giftVoicePriority = 30;

    [SerializeField] private int breakthroughVoicePriority = 20;

    [SerializeField] private int joinVoicePriority = 10;

    private bool batchingSimulation;

    private const int AutoJoinLimit = 50;

    private float nextAutoJoin;

    private float saveAt;

    private readonly List<string> pendingSiegeContests = new List<string>();

    private readonly Queue<CultivationGift> deferredGifts = new Queue<CultivationGift>();

    private readonly HashSet<string> deferredGiftIds = new HashSet<string>(StringComparer.Ordinal);

    private readonly Dictionary<string, long> personalHearts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, long> battleHearts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

    private long heartsTowardBoost;

    private long totalHearts;

    private Text heartCounter;

    private Text battleCountdown;

    private float nextCountdownUpdate;

    private const double SoulTideInterval = 10 * 60;

    private static double nextSoulTide;

    private float heartBoostUntil;

    private RectTransform leaderboardPanel;

    private const int LeaderboardRows = 5;

    private readonly Text[] leaderboardNames = new Text[LeaderboardRows];

    private readonly Text[] leaderboardRanks = new Text[LeaderboardRows];

    private readonly List<DiscipleState> leaderboard = new List<DiscipleState>();

    private float nextLeaderboardUpdate;

    private string SavePath => Path.Combine(Application.persistentDataPath,

        elixirSect ? "dankhe-progress-v1.json" : bloodSect ? "huyetkhe-progress-v1.json" : "linhkhe-progress-v1.json");



    private static bool startupSceneChecked;

    private bool switchingSect;



    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]

    private static void ResetStartupSceneCheck()

    {

        startupSceneChecked = false;

        nextSoulTide = 0;

    }



    private void Awake()

    {

        bool firstScene = !startupSceneChecked;

        startupSceneChecked = true;

        if (firstScene && !bloodSect && !elixirSect && Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "--huyet-khe") &&

            Application.CanStreamedLevelBeLoaded("HuyetKheTong"))

        {

            SceneManager.LoadSceneAsync("HuyetKheTong", LoadSceneMode.Single);

            return;

        }

        Application.runInBackground = true;

        nextSimulationName = simulationNames.Length;

        gameCamera = Camera.main;

        if (gameCamera == null)

            gameCamera = new GameObject("Main Camera", typeof(AudioListener)).AddComponent<Camera>();

        gameCamera.orthographic = true;

        gameCamera.orthographicSize = 8;

        gameCamera.transform.position = new Vector3(0, 0, -10);

        gameCamera.clearFlags = CameraClearFlags.SolidColor;

        gameCamera.backgroundColor = elixirSect ? new Color32(183, 224, 205, 255) : bloodSect ? new Color32(91, 23, 37, 255) : new Color32(210, 222, 201, 255);

        spriteMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));

        for (int i = 0; i < portraits.Length; i++)

            portraits[i] = (elixirSect ? GameResources.Load<Sprite>(CultivationAppearances.DanKhePath(i, 0)) : null) ?? GameResources.Load<Sprite>(CultivationAppearances.ResourcePath(i, 0, bloodSect)) ??

                GameResources.Load<Sprite>(CultivationAppearances.ResourcePath(i, 0));

        caveSprite = GameResources.Load<Sprite>("Shared/Cultivation/DongPhu");

        if (backgroundMusic != null)

        {

            AudioSource music = gameObject.AddComponent<AudioSource>();

            normalMusicSource = music;

            music.playOnAwake = false;

            music.spatialBlend = 0;

            music.loop = true;

            music.volume = musicVolume;

            music.clip = backgroundMusic;

            music.Play();

        }

        CreateInterface();

        LoadProgress();

        ConfigureProgressServer();

        world = gameObject.AddComponent<CultivationWorld>();

        world.ElixirCultivation = elixirSect;

        world.Initialize(gameCamera, canvas, font, spriteMaterial, portraits, caveSprite, sectSign, breakthroughFx, cultivationFx, breakthroughOrbitalFx, breakthroughSound, sectBackground, bloodSect);

        voice = gameObject.AddComponent<CultivationVoice>();

        world.Ascended += OnMajorPresented;

        world.BossDefeated += OnBossDefeated;

        world.MountRevealed += mountId =>

        {

            string[] mountNames = { "Thanh Long", "Bạch Hổ", "Chu Tước", "Huyền Vũ" };

            if (mountId >= 1 && mountId <= mountNames.Length)

                voice.Enqueue(mountNames[mountId - 1] + " xuất thế!", 50, true);

        };

        world.UltimateStarted += state => voice.Enqueue(

            state.displayName + " đang vận sức tung đại chiêu!", CultivationVoice.UltimatePriority, true);

        RefreshWorld();

        chat = gameObject.AddComponent<CultivationChat>();

        chat.CommentReceived += OnComment;

        chat.GiftReceived += OnGift;

        chat.GiftSenderSeen += OnGiftSenderSeen;

        chat.FollowReceived += OnFollow;

        chat.LikesReceived += OnLikes;

        nextAutoJoin = NextBotAction();

        saveAt = Time.unscaledTime + 10;

    }



    private void CreateInterface()

    {

        font = Font.CreateDynamicFontFromOSFont("Arial", 32);

        canvas = new GameObject("Cultivation Canvas", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();

        portraitFrame = new RenderTexture(FrameWidth, FrameHeight, 24, RenderTextureFormat.ARGB32)

        {

            name = "Linh Khe Tong 1080x1920",

            filterMode = FilterMode.Bilinear,

            wrapMode = TextureWrapMode.Clamp

        };

        gameCamera.targetTexture = portraitFrame;

        gameCamera.aspect = FrameWidth / (float)FrameHeight;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;

        canvas.worldCamera = gameCamera;

        canvas.planeDistance = 1;

        canvas.sortingOrder = 30000;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

        scaler.scaleFactor = FrameWidth / 720f;

        CreatePortraitOutput();

        CreateHeartCounter();

        CreateBattleCountdown();

        CreateLeaderboard();

    }



    private void CreatePortraitOutput()

    {

        var outputCamera = new GameObject("Display output", typeof(Camera)).GetComponent<Camera>();

        outputCamera.transform.SetParent(transform, false);

        outputCamera.cullingMask = 0;

        outputCamera.clearFlags = CameraClearFlags.SolidColor;

        outputCamera.backgroundColor = Color.black;

        outputCamera.depth = gameCamera.depth + 1;



        outputCanvas = new GameObject("Portrait output", typeof(Canvas)).GetComponent<Canvas>();

        outputCanvas.renderMode = RenderMode.ScreenSpaceOverlay;



        var black = new GameObject("Window background", typeof(Image)).GetComponent<Image>();

        black.rectTransform.SetParent(outputCanvas.transform, false);

        black.rectTransform.anchorMin = Vector2.zero;

        black.rectTransform.anchorMax = Vector2.one;

        black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;

        black.color = Color.black;

        black.raycastTarget = false;



        var output = new GameObject("1080x1920 viewport", typeof(RawImage), typeof(AspectRatioFitter))

            .GetComponent<RawImage>();

        output.rectTransform.SetParent(black.transform, false);

        output.texture = portraitFrame;

        output.raycastTarget = false;

        AspectRatioFitter fit = output.GetComponent<AspectRatioFitter>();

        fit.aspectRatio = FrameWidth / (float)FrameHeight;

        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

    }



    private void CreateBattleCountdown()

    {

        Image panel = LeaderboardImage("Đếm ngược Hồn Triều", canvas.transform, new Vector2(-20, -28),

            new Vector2(226, 127), bloodSect ? new Color32(69, 18, 31, 245) : elixirSect ? new Color32(9, 58, 43, 245) : new Color32(8, 40, 64, 245));

        RectTransform rect = panel.rectTransform;

        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;

        rect.anchoredPosition = new Vector2(-20, -28);



        Text title = LeaderboardLabel("Hồn Triều", rect, new Vector2(8, -5),

            new Vector2(210, 22), 17, new Color32(255, 211, 123, 255), TextAnchor.MiddleCenter);

        title.fontStyle = FontStyle.Bold;

        title.text = "HỒN TRIỀU XUẤT ĐỘNG";

        battleCountdown = LeaderboardLabel("Thời gian còn lại", rect, new Vector2(8, -27),

            new Vector2(210, 23), 19, Color.white, TextAnchor.MiddleCenter);

        battleCountdown.fontStyle = FontStyle.Bold;

        Text schedule = LeaderboardLabel("Giờ bắt đầu", rect, new Vector2(8, -51),

            new Vector2(210, 17), 12, new Color32(255, 229, 180, 255), TextAnchor.MiddleCenter);

        schedule.text = "CHU KỲ 10 PHÚT";

        Text progressInfo = LeaderboardLabel("Thông tin tiến trình", rect, new Vector2(10, -73),

            new Vector2(206, 45), 14, Color.white, TextAnchor.MiddleCenter);

        progressInfo.text = "Tiến trình chiến binh được lưu.\nGia nhập phe nào cũng giữ nguyên tu vi và cảnh giới.";

        if (nextSoulTide <= 0) nextSoulTide = Time.realtimeSinceStartupAsDouble + SoulTideInterval;

        UpdateBattleCountdown();

    }



    private void UpdateBattleCountdown()

    {

        if (Time.unscaledTime < nextCountdownUpdate) return;

        nextCountdownUpdate = Time.unscaledTime + .25f;

        if (nextSoulTide <= 0) nextSoulTide = Time.realtimeSinceStartupAsDouble + SoulTideInterval;

        double remaining = nextSoulTide - Time.realtimeSinceStartupAsDouble;

        if (remaining <= 0)

        {

            if (world.MobilizeDefense(disciples))

                AnnounceSoulTide();

            nextSoulTide += (Math.Floor(-remaining / SoulTideInterval) + 1) * SoulTideInterval;

            remaining = nextSoulTide - Time.realtimeSinceStartupAsDouble;

        }



        TimeSpan time = TimeSpan.FromSeconds(Math.Ceiling(remaining));

        battleCountdown.text = time.Days > 0

            ? time.Days + " ngày " + time.ToString(@"hh\:mm\:ss")

            : time.ToString(@"hh\:mm\:ss");

    }



    private void CreateHeartCounter()

    {

        Image panel = LeaderboardImage("Bộ đếm tim", canvas.transform, new Vector2(20, -148),

            new Vector2(270, 29), bloodSect ? new Color32(69, 18, 31, 245) : elixirSect ? new Color32(9, 58, 43, 245) : new Color32(8, 40, 64, 245));

        heartCounter = LeaderboardLabel("Tổng số tim", panel.transform, new Vector2(8, -2),

            new Vector2(254, 25), 17, new Color32(255, 229, 180, 255), TextAnchor.MiddleCenter);

        heartCounter.fontStyle = FontStyle.Bold;

        UpdateHeartCounter();

    }



    private void UpdateHeartCounter()

    {

        if (world != null && world.SiegeBusy)

        {

            heartCounter.text = "Thả 200 tim để thi triển đại chiêu";

            heartCounter.resizeTextForBestFit = true;

            heartCounter.resizeTextMinSize = 9;

            heartCounter.resizeTextMaxSize = 16;

            return;

        }

        heartCounter.resizeTextForBestFit = true;

        heartCounter.resizeTextMinSize = 9;

        heartCounter.resizeTextMaxSize = 16;

        heartCounter.text = "Thả 1.000 tim để nhận quà mốc 1 xu";

    }



    private void CreateLeaderboard()

    {

        var gold = new Color32(224, 184, 104, 255);

        Image panel = LeaderboardImage("Bảng xếp hạng tu luyện", canvas.transform,

            new Vector2(20, -184), new Vector2(270, 300), bloodSect ? new Color32(52, 10, 22, 246) : elixirSect ? new Color32(7, 45, 33, 246) : new Color32(8, 31, 40, 246));

        leaderboardPanel = panel.rectTransform;

        Outline border = panel.gameObject.AddComponent<Outline>();

        border.effectColor = gold;

        border.effectDistance = new Vector2(1, -1);



        LeaderboardImage("Dải tiêu đề", leaderboardPanel, new Vector2(1, -1),

            new Vector2(268, 37), bloodSect ? new Color32(112, 26, 43, 255) : elixirSect ? new Color32(17, 88, 59, 255) : new Color32(19, 64, 66, 255));

        Text title = LeaderboardLabel("Tiêu đề", leaderboardPanel, new Vector2(12, -5),

            new Vector2(246, 28), 17, gold, TextAnchor.MiddleCenter);

        title.fontStyle = FontStyle.Bold;

        title.text = "XẾP HẠNG LỰC CHIẾN";

        leaderboardTitle = title;

        leaderboardLeader = LeaderboardLabel("Top 1 khi thu gọn", leaderboardPanel,

            new Vector2(12, -3), new Vector2(246, 33), 16, gold, TextAnchor.MiddleCenter);

        leaderboardLeader.fontStyle = FontStyle.Bold;



        leaderboardViewport = new GameObject("Khung cuộn xếp hạng", typeof(RectTransform),

            typeof(RectMask2D)).GetComponent<RectTransform>();

        PlaceLeaderboardItem(leaderboardViewport, leaderboardPanel, new Vector2(0, -39),

            new Vector2(270, 0));

        leaderboardContent = new GameObject("Các hàng xếp hạng", typeof(RectTransform)).GetComponent<RectTransform>();

        PlaceLeaderboardItem(leaderboardContent, leaderboardViewport, Vector2.zero,

            new Vector2(270, LeaderboardRows * 48));



        for (int i = 0; i < LeaderboardRows; i++)

        {

            Image row = LeaderboardImage("Hạng " + (i + 1), leaderboardContent,

                new Vector2(8, -7 - i * 48), new Vector2(254, 44),

                bloodSect

                    ? (i == 0 ? new Color32(114, 38, 45, 255) : new Color32(69, 18, 31, 255))

                    : (i == 0 ? new Color32(55, 71, 53, 255) : new Color32(18, 48, 56, 255)));

            Text number = LeaderboardLabel("Thứ hạng", row.transform, new Vector2(6, -3),

                new Vector2(29, 38), 18, gold, TextAnchor.MiddleCenter);

            number.fontStyle = FontStyle.Bold;

            number.text = (i + 1).ToString();

            leaderboardNames[i] = LeaderboardLabel("Tên", row.transform, new Vector2(42, -2),

                new Vector2(204, 21), 17, new Color32(250, 248, 232, 255), TextAnchor.MiddleLeft);

            leaderboardNames[i].fontStyle = FontStyle.Bold;

            leaderboardRanks[i] = LeaderboardLabel("Cảnh giới", row.transform, new Vector2(42, -23),

                new Vector2(204, 18), 14, bloodSect ? new Color32(244, 173, 166, 255) : new Color32(170, 220, 217, 255), TextAnchor.MiddleLeft);

            row.gameObject.SetActive(false);

        }



        leaderboardPanel.gameObject.SetActive(false);

    }



    private static void PlaceLeaderboardItem(RectTransform rect, Transform parent, Vector2 position, Vector2 size)

    {

        rect.SetParent(parent, false);

        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);

        rect.anchoredPosition = position;

        rect.sizeDelta = size;

    }



    private static Image LeaderboardImage(string name, Transform parent, Vector2 position, Vector2 size, Color color)

    {

        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();

        PlaceLeaderboardItem(image.rectTransform, parent, position, size);

        image.color = color;

        image.raycastTarget = false;

        return image;

    }



    private Text LeaderboardLabel(string name, Transform parent, Vector2 position, Vector2 size,

        int fontSize, Color color, TextAnchor alignment)

    {

        var label = new GameObject(name, typeof(Text)).GetComponent<Text>();

        PlaceLeaderboardItem(label.rectTransform, parent, position, size);

        label.font = font;

        label.fontSize = fontSize;

        label.alignment = alignment;

        label.color = color;

        label.resizeTextForBestFit = true;

        label.resizeTextMinSize = 11;

        label.resizeTextMaxSize = fontSize;

        label.supportRichText = false;

        label.raycastTarget = false;

        return label;

    }



    private readonly string[] displayedLeaderboardIds = new string[LeaderboardRows];

    private float leaderboardVisibleSeconds;

    private float leaderboardExpansion;

    private Text leaderboardTitle;

    private Text leaderboardLeader;

    private RectTransform leaderboardViewport;

    private RectTransform leaderboardContent;



    private void UpdateLeaderboardVisibility()

    {

        bool visible = leaderboard.Count > 0 && !world.SiegeBusy && !world.IsDuelActive;

        int rows = Math.Min(LeaderboardRows, leaderboard.Count);

        if (visible)

            leaderboardExpansion = Mathf.MoveTowards(leaderboardExpansion,

                leaderboardVisibleSeconds > 0 ? 1 : 0, Time.unscaledDeltaTime / .45f);



        float fullHeight = rows * 48;

        float expansion = Mathf.SmoothStep(0, 1, leaderboardExpansion);

        float revealedHeight = fullHeight * expansion;

        leaderboardTitle.canvasRenderer.SetAlpha(expansion);

        leaderboardLeader.canvasRenderer.SetAlpha(1 - expansion);

        if (rows > 0)

            leaderboardLeader.text = leaderboardNames[0].text + "\n" + leaderboardRanks[0].text;

        leaderboardPanel.gameObject.SetActive(visible);

        leaderboardPanel.sizeDelta = new Vector2(270, 39 + (fullHeight + 13) * expansion);

        leaderboardViewport.sizeDelta = new Vector2(270, revealedHeight + 13 * expansion);

        leaderboardContent.anchoredPosition = new Vector2(0, fullHeight - revealedHeight);

        leaderboardViewport.gameObject.SetActive(revealedHeight > 0);

        for (int i = 0; i < LeaderboardRows; i++)

            leaderboardNames[i].transform.parent.gameObject.SetActive(i < rows);

        if (visible) leaderboardVisibleSeconds = Mathf.Max(0, leaderboardVisibleSeconds - Time.unscaledDeltaTime);

    }



    private void UpdateLeaderboard()

    {

        if (Time.unscaledTime < nextLeaderboardUpdate) return;

        nextLeaderboardUpdate = Time.unscaledTime + 1;

        leaderboard.Clear();

        leaderboard.AddRange(disciples);

        leaderboard.Sort((a, b) =>

        {

            int rank = CultivationSiege.CombatPower(b).CompareTo(CultivationSiege.CombatPower(a));

            if (rank != 0) return rank;

            rank = b.cultivation.CompareTo(a.cultivation);

            return rank != 0 ? rank : StringComparer.OrdinalIgnoreCase.Compare(a.displayName, b.displayName);

        });



        int count = Math.Min(LeaderboardRows, leaderboard.Count);



        for (int i = 0; i < LeaderboardRows; i++)

        {

            bool occupied = i < count;

            string userId = occupied ? leaderboard[i].userId : null;

            if (!string.Equals(userId, displayedLeaderboardIds[i], StringComparison.OrdinalIgnoreCase))

                leaderboardVisibleSeconds = 10;

            displayedLeaderboardIds[i] = userId;

            if (!occupied) continue;

            DiscipleState disciple = leaderboard[i];

            string name = ReadableLeaderboardName(disciple);

            leaderboardNames[i].text = name.Length > 24 ? name.Substring(0, 23) + "…" : name;

            leaderboardRanks[i].text = disciple.Rank + " · LC " + CultivationSiege.CombatPower(disciple).ToString("N0");

        }

    }



    private string ReadableLeaderboardName(DiscipleState disciple)

    {

        string name = disciple.displayName.Normalize(System.Text.NormalizationForm.FormKC);

        foreach (char character in name)

            if (char.IsLetterOrDigit(character) && font.HasCharacter(character))

                return name;

        return disciple.IsSimulation ? "Đệ tử" : "@" + disciple.userId;

    }



    private DiscipleState GetOrCreateDisciple(string id, string name)

    {

        name=CultivationDisplayNames.Safe(name);

        name = string.IsNullOrWhiteSpace(name) ? id : name.Replace('\n', ' ').Replace('\r', ' ').Trim();

        if (name.Length > 40) name = name.Substring(0, 40);

        if (!byId.TryGetValue(id, out DiscipleState state))

        {

            state = new DiscipleState { userId = id, displayName = name, appearance = UnityEngine.Random.Range(0, portraits.Length) };

            CultivationArtifactSelection.Ensure(state);

            byId.Add(id, state);

            welcomedReturning.Add(id);

            disciples.Add(state);

            if (!batchingSimulation)

                AnnounceSpoken(name + " đã gia nhập " + SectName + ".", joinVoicePriority);

            RefreshWorld();

            if (!batchingSimulation) world.FocusJoin(state);

        }

        state.displayName = name;

        return state;

    }



    private bool requestingSolo;

    private async void StartSolo(DiscipleState first, DiscipleState second, bool simulation = false, bool? opponentBlood = null, string challengerSect = null, string opponentSect = null)

    {

        if (first == second) { world.QueueComment(first, "Không thể solo chính mình."); return; }

        if (world.SiegeBusy || world.IsFocusing || SectBattle.SoloActive || requestingSolo)

        { world.QueueComment(first, "Đang có sự kiện, hãy thử solo sau."); return; }

        requestingSolo = true;

        string ticket = Guid.NewGuid().ToString("N");

        bool reserved = false, launched = false;

        try

        {

            if (!simulation && !first.IsSimulation)

            {

                SoloAdmission admission = await RequestSoloAdmission(first.userId, ticket, false);

                if (this == null) return;

                if (admission == null)

                { world.QueueComment(first, "Chưa kiểm tra được lượt solo, hãy thử lại."); return; }

                if (!admission.allowed)

                {

                    world.QueueComment(first, "Đã hết 5 lượt solo trong 1 giờ. Thử lại sau " +

                        Mathf.CeilToInt(admission.retryAfter / 60f) + " phút.");

                    return;

                }

                reserved = true;

            }

            if (this == null || switchingSect || world.SiegeBusy || world.IsFocusing || SectBattle.SoloActive ||

                (challengerSect == null && !byId.ContainsKey(first.userId)) || (opponentBlood == null && !byId.ContainsKey(second.userId)) ||

                (challengerSect == null && HasDeparted(first.userId)) || (opponentBlood == null && HasDeparted(second.userId))) return;

            SaveProgress();

            launched = SectBattle.BeginSolo(first, second, challengerSect != null ? challengerSect == "huyetkhe" : bloodSect, opponentBlood: opponentBlood, elixir: challengerSect != null ? challengerSect == "dankhe" : elixirSect, opponentElixir: opponentSect != null ? opponentSect == "dankhe" : elixirSect && opponentBlood == null);

            if (!launched) world.QueueComment(first, "Chưa thể mở lôi đài solo.");

        }

        finally

        {

            if (reserved && !launched) await RequestSoloAdmission(first.userId, ticket, true);

            requestingSolo = false;

        }

    }



    private void SimulateSolo()

    {

        if (disciples.Count < 2) return;

        int first = UnityEngine.Random.Range(0, disciples.Count);

        int second = UnityEngine.Random.Range(0, disciples.Count - 1);

        if (second >= first) second++;

        StartSolo(disciples[first], disciples[second], true);

    }



    private readonly HashSet<string> welcomedReturning = new HashSet<string>(StringComparer.OrdinalIgnoreCase);



    private bool openingTransferScene;



    private void OnComment(string id, string name, string comment)

    {

        if (CultivationTransferScene.Current != null)

        {

            if (!string.IsNullOrWhiteSpace(comment) && !HasDeparted(id) && byId.TryGetValue(id, out var participant))

                CultivationTransferScene.Current.Admit(participant);

            return;

        }

        if (openingTransferScene) return;

        name=CultivationDisplayNames.Safe(name);

        if (string.Equals(System.Text.RegularExpressions.Regex.Replace(comment ?? "", @"\p{Cf}", "").Trim(),

            "bxh", StringComparison.OrdinalIgnoreCase))

            leaderboardVisibleSeconds = 10;

        string soloCommand=System.Text.RegularExpressions.Regex.Replace((comment??"").Normalize(System.Text.NormalizationForm.FormKC),@"\p{Cf}","").Trim().Trim('"','\'','“','”','‘','’').Trim();

        if(soloCommand.StartsWith("solo ",StringComparison.OrdinalIgnoreCase))

        {

            ResolveSoloAcrossSects(id,name,soloCommand.Substring(5));

            return;

        }

        if (StageAdmission(id, name, () => HandleComment(id, name, comment, false)) || HasDeparted(id)) return;

        if (byId.TryGetValue(id, out DiscipleState returning) && welcomedReturning.Add(id) &&

            !returning.IsSimulation && returning.cultivationSeconds > 0)

            AnnounceSpoken("Chào mừng " + name + " đã trở lại, cảnh giới " + returning.Rank + " vẫn còn nguyên đó.", joinVoicePriority);

        HandleComment(id, name, comment, byId.ContainsKey(id));

    }



    private void HandleComment(string id, string name, string comment, bool showBubble)

    {

        DiscipleState state = GetOrCreateDisciple(id, name);

        string command = System.Text.RegularExpressions.Regex.Replace(

            (comment ?? "").Normalize(System.Text.NormalizationForm.FormKC), @"\p{Cf}", "")

            .Trim().Trim('"', '\'', '“', '”', '‘', '’').Trim();

        if (command.StartsWith("solo ", StringComparison.OrdinalIgnoreCase))

        {

            string targetName = command.Substring(5).Trim().TrimStart('+').Trim().TrimStart('@');

            ResolveSoloTarget(state, targetName);

            return;

        }

        if (string.Equals(command, "gt", StringComparison.OrdinalIgnoreCase))

        {

            if (Time.unscaledTime - state.lastGenderChange < 1.5f) return;

            state.lastGenderChange = Time.unscaledTime;

            state.ChangeGender(UnityEngine.Random.Range(0, 2));

            world.RefreshDiscipleSprite(state);

            world.QueueComment(state, state.Gender == 0 ? "Đã đổi sang nam" : "Đã đổi sang nữ");

            SaveProgress();

            nextProgressSync = Time.unscaledTime;

            return;

        }

        if (showBubble && !state.IsSimulation && !string.IsNullOrWhiteSpace(comment))

        {

            world.QueueComment(state, comment);

        }

        bool train = string.Equals(comment, "tuluyen", StringComparison.OrdinalIgnoreCase) || comment == "tu luyện";

        if (train && !world.IsDefending(state) && Time.unscaledTime - state.lastEncouragement >= 10)

        {

            state.lastEncouragement = Time.unscaledTime;

            int previousRealm = state.realm;

            int previousStage = state.stage;

            if (state.Gain(5)) OnBreakthrough(state, previousRealm, previousStage);

        }

    }



    private void OnLikes(string id, long count)

    {

        id = id?.Trim().TrimStart('@');

        if (count > 0 && !string.IsNullOrWhiteSpace(id) && !byId.ContainsKey(id))

            Debug.LogWarning("Không tìm thấy nhân vật nhận tim: @" + id + " · " + count + " tim");

        if (count <= 0) return;

        if (!string.IsNullOrWhiteSpace(id) && !HasDeparted(id) && byId.TryGetValue(id, out DiscipleState disciple))

        {

            bool fighting = world.IsDefending(disciple);

            if (fighting)

            {

                battleHearts.TryGetValue(id, out long battlePrevious);

                long battleTotal = battlePrevious + count % 200;

                long charges = count / 200 + battleTotal / 200;

                battleHearts[id] = battleTotal % 200;

                disciple.ultimateCharges = (int)Math.Min(int.MaxValue,

                    (long)disciple.ultimateCharges + charges);

                if (charges > 0)

                {

                    Announce(disciple.displayName + " đạt 200 tim • Nhận đại chiêu sát thương ×5");

                    SaveProgress();

                }

            }

            if (!world.SiegeBusy)

            {

                personalHearts.TryGetValue(id, out long previous);

                long remainderForPlayer = previous + count % 1000;

                long rewards = count / 1000 + remainderForPlayer / 1000;

                personalHearts[id] = remainderForPlayer % 1000;

                for (long i = 0; i < rewards; i++)

                {

                    int oldRealm = disciple.realm;

                    int oldStage = disciple.stage;

                    CultivationRules.ApplyGift(disciple, 1, disciples);

                    if (disciple.realm != oldRealm || disciple.stage != oldStage)

                        OnGiftBreakthrough(disciple, oldRealm, oldStage, 1);

                    RefreshWorld();

                    world.FocusGift(disciple, 1);

                }

                if (rewards > 0) SaveProgress();

            }

        }

        totalHearts += Math.Min(count, long.MaxValue - totalHearts);

        UpdateHeartCounter();

        const int threshold = 1000;

        long remainder = heartsTowardBoost + count % threshold;

        heartsTowardBoost = remainder % threshold;

        if (count < threshold && remainder < threshold) return;

        heartBoostUntil = Time.time + 180;

        Announce("Đạt mốc 1.000 tim • Toàn tông tu luyện ×1,5 trong 3 phút");

    }



    private void OnFollow(string id, string name)

    {

        AnnounceSpoken("Cảm ơn " + name + " đã theo dõi kênh!", joinVoicePriority);

    }



    private void OnGiftSenderSeen(string id, string name)

    {

        if (!StageAdmission(id, name, null) && !HasDeparted(id) && !byId.ContainsKey(id))

            GetOrCreateDisciple(id, name);

    }



    private void OnGift(CultivationGift gift)

    {

        if (gift == null || string.IsNullOrWhiteSpace(gift.userId) ||

            string.IsNullOrWhiteSpace(gift.receiptId) ||

            CultivationRules.Milestone(gift.totalCoins) == 0 ||

            processedGifts.Contains(gift.receiptId)) return;



        int siegeMilestone = CultivationRules.Milestone(gift.totalCoins);

        if (world.SiegeBusy && siegeMilestone < 5 &&

            (!byId.TryGetValue(gift.userId, out DiscipleState combatant) || !world.IsDefending(combatant)))

        {

            if (deferredGiftIds.Add(gift.receiptId))

            {

                deferredGifts.Enqueue(gift);

                SaveProgress();

            }

            return;

        }



        if (StageAdmission(gift.userId, gift.displayName,

            () => OnGift(gift)) || HasDeparted(gift.userId)) return;



        DiscipleState state = GetOrCreateDisciple(gift.userId, gift.displayName);

        if (gift.roseCount > 0 && world.IsDefending(state))

            state.ultimateCharges = (int)Math.Min(int.MaxValue, (long)state.ultimateCharges +

                Math.Min(gift.roseCount, int.MaxValue));

        bool hadCave = state.HasCave;

        int oldRealm = state.realm;

        int oldStage = state.stage;

        SectPosition oldPosition = state.position;

        double beforeGiftExp=state.cultivation;

        CultivationReward reward = CultivationRules.ApplyGift(state, gift.totalCoins, disciples, world.SiegeBusy);

        QueueDonation(gift,state,reward.milestone,oldRealm,oldStage,beforeGiftExp);

        if (world.SiegeBusy && reward.milestone >= 20) pendingSiegeContests.Add(state.userId);

        world.JoinDefense(state);

        processedGifts.Add(gift.receiptId);

        Debug.Log("Gift applied: " + gift.receiptId + " coins=" + gift.totalCoins +

            " milestone=" + reward.milestone + " realm=" + oldRealm + "/" + oldStage +

            " -> " + state.realm + "/" + state.stage);

        if (state.IsSimulation)

        {

            simulatedGiftIds.Enqueue(gift.receiptId);

            if (simulatedGiftIds.Count > 512) processedGifts.Remove(simulatedGiftIds.Dequeue());

        }

        else

        {

            savedGiftIds.Add(gift.receiptId);

            if (savedGiftIds.Count > 10000)

            {

                processedGifts.Remove(savedGiftIds[0]);

                savedGiftIds.RemoveAt(0);

            }

        }



        SaveProgress(); // Persist applied reward, receipt and pending donation log together.



        state.breakthroughTime = Time.time;

        if (state.realm != oldRealm || state.stage != oldStage)

            OnGiftBreakthrough(state, oldRealm, oldStage, reward.milestone);

        else if (state.position != oldPosition)

            world.PlayBreakthrough(state, false, true);

        RefreshWorld();

        world.FocusGift(state, reward.milestone);

        if (reward.loser != null)

            world.QueueDuel(state, reward.winner == state ? reward.loser : reward.winner,

                reward, () => AnnounceContest(reward, giftVoicePriority));

        if (reward.loser == null && reward.winner != null)

            {Announce(reward.winner.displayName + " trở thành chưởng môn");world.FocusAppointment(reward.winner);}

        else if (reward.milestone == 5)

            Announce(state.displayName + (hadCave ? " nhận mốc 5 xu" : " vào nội môn • Mở động phủ") + " • Nhận 5 lượt quà 1 xu • Gia tốc tu luyện ×3 trong 1 giờ");

        else if (reward.milestone == 10)

            Announce(state.displayName + " nhận mốc 10 xu • Gia tốc tu luyện ×3 trong 3 giờ");

        else

            Announce(state.displayName + " nhận mốc " + reward.milestone + " xu");

        // Commit position, realm, cave ownership and receipt together.

        SaveProgress();

    }



    private void QueueDemigodChallenge(DiscipleState state, int previousRealm)

    {

        const int demigodRealm = DiscipleState.HeavenlyRealm + 1;

        if (previousRealm >= demigodRealm || state.realm < demigodRealm ||

            state.position == SectPosition.SectMaster || pendingSiegeContests.Contains(state.userId)) return;

        pendingSiegeContests.Add(state.userId);

        SaveProgress();

    }



    private void OnGiftBreakthrough(DiscipleState state, int oldRealm, int oldStage, int milestone)

    {

        if (milestone < 20) QueueDemigodChallenge(state, oldRealm);

        bool major = state.realm > oldRealm;

        world.PlayBreakthrough(state, major, state.realm - oldRealm >= 3 || milestone == 200, oldRealm, oldStage);

        if (!major)

            AnnounceBreakthrough(state, state.realm, BreakthroughMessage(state, state.realm, state.stage));

    }



    private void OnBreakthrough(DiscipleState state, int previousRealm, int previousStage)

    {

        QueueDemigodChallenge(state, previousRealm);

        state.breakthroughTime = Time.time;

        world.JoinDefense(state);

        bool major = state.realm > previousRealm;

        world.PlayBreakthrough(state, major, false, previousRealm, previousStage);

        if (!major)

            AnnounceBreakthrough(state, state.realm, BreakthroughMessage(state, state.realm, state.stage));

    }



    private void OnMajorPresented(DiscipleState state, int realm, int stage)

    {

        string message = BreakthroughMessage(state, realm, stage);

        if (realm >= 4)

        {

            int wheel = CultivationArtifactSelection.WheelFor(state, realm - 4);

            message += " Thiên phú trời ban, lĩnh ngộ " + CultivationArtifacts.RuleNames[wheel] + ".";

        }

        AnnounceBreakthrough(state, realm, message, stage);

    }



    private void AnnounceBreakthrough(DiscipleState state, int realm, string message, int stage = -1)

    {

        Announce(message);

        if (world.SiegeBusy)

        {

            if (world.IsDefending(state))

                voice.Enqueue(state.displayName + " trong đại chiến đột phá " +

                    DiscipleState.RankFor(realm, stage >= 0 ? stage : state.stage).Replace(" · ", " ") + ".", 42, true);

            return;

        }

        if (realm >= DiscipleState.NascentSoulRealm && world.IsInFrame(state))

            voice.Enqueue(message, breakthroughVoicePriority);

    }



    private static string BreakthroughMessage(DiscipleState state, int realm, int stage)

    {

        return state.displayName + " sau " + TrainingDuration(state.cultivationSeconds) +

            " tu luyện đã đột phá đến " + DiscipleState.RankFor(realm, stage).Replace(" · ", " ") + ".";

    }



    private bool arenaMusicPaused;

    public void PauseMusicForArena(bool paused)

    {

        if (arenaMusicPaused == paused) return;

        arenaMusicPaused = paused;

        if (paused)

        {

            if (normalMusicSource != null) normalMusicSource.Pause();

            if (siegeMusicSource != null) siegeMusicSource.Pause();

        }

        else

        {

            UpdateSiegeMusic();

            if (siegeMusicPlaying)

            {

                if (siegeMusicSource != null) siegeMusicSource.UnPause();

            }

            else if (normalMusicSource != null) normalMusicSource.UnPause();

        }

    }



    private void UpdateSiegeMusic()

    {

        if (arenaMusicPaused) return;

        bool battle = world != null && world.SiegeBusy;

        if (battle == siegeMusicPlaying) return;

        siegeMusicPlaying = battle;

        if (battle)

        {

            if (siegeMusicSource == null)

            {

                siegeMusicSource = gameObject.AddComponent<AudioSource>();

                siegeMusicSource.playOnAwake = false;

                siegeMusicSource.loop = true;

                siegeMusicSource.spatialBlend = 0;

                siegeMusicSource.volume = musicVolume;

                siegeMusicSource.clip = GameResources.Load<AudioClip>("Shared/Cultivation/Audio/AncientBridgeMusic");

            }

            if (siegeMusicSource.clip != null)

            {

                if (normalMusicSource != null) normalMusicSource.Pause();

                siegeMusicSource.Play();

            }

        }

        else

        {

            if (siegeMusicSource != null) siegeMusicSource.Stop();

            if (normalMusicSource != null) normalMusicSource.UnPause();

        }

    }



    private void AnnounceSoulTide()

    {

        battleHearts.Clear();

        UpdateHeartCounter();

        Announce("HỒN TRIỀU XUẤT ĐỘNG! Tu sĩ từ Bán Thần sơ kỳ trở lên xuất chiến!");

        voice.BeginBattleMode("Man hoang tấn công, Hồn Triều xuất động!");

    }



    private void AnnounceSpoken(string message, int priority)

    {

        Announce(message);

        voice.Enqueue(message, priority);

    }



    private void AnnounceContest(CultivationReward result, int priority)

    {

        long revision = Math.Max(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), result.winner.positionRevision + 1);

        foreach (DiscipleState state in disciples)

            if (state != result.winner && state.position == SectPosition.SectMaster)

            {

                state.position = SectPosition.Patriarch;

                state.positionRevision = revision;

            }

        result.winner.position = SectPosition.SectMaster;

        result.winner.positionRevision = revision;

        result.loser.positionRevision = revision;

        RefreshWorld();

        SaveProgress();

        nextProgressSync = Time.unscaledTime;

        AnnounceSpoken(result.winner.displayName + " thắng trận và nắm ngôi chưởng môn. " +

            result.loser.displayName + " trở thành lão tổ.", priority);

    }



    private static string TrainingDuration(double seconds)

    {

        long total = (long)Math.Max(0, seconds);

        if (total >= 3600) return total / 3600 + " giờ " + total % 3600 / 60 + " phút";

        if (total >= 60) return total / 60 + " phút " + total % 60 + " giây";

        return total + " giây";

    }



    private void SimulateComment()

    {

        simulatedDisciple = CreateSimulatedDisciple();

    }



    private DiscipleState CreateSimulatedDisciple()

    {

        if (nextSimulationName == simulationNames.Length)

        {

            for (int i = simulationNames.Length - 1; i > 0; i--)

            {

                int j = UnityEngine.Random.Range(0, i + 1);

                (simulationNames[i], simulationNames[j]) = (simulationNames[j], simulationNames[i]);

            }

            nextSimulationName = 0;

        }

        string name = simulationNames[nextSimulationName++];

        string id = "simulation:" + Guid.NewGuid().ToString("N");

        chat.Simulate(id, name);

        return byId[id];

    }



    private void SimulateGift(int milestone)

    {

        if (simulatedDisciple == null) SimulateComment();

        chat.SimulateGift(simulatedDisciple.userId, simulatedDisciple.displayName, milestone);

    }



    private void SimulatePopulation()

    {

        int amount = Mathf.Max(0, 300 - disciples.Count);

        batchingSimulation = true;

        try

        {

            for (int i = 0; i < amount; i++)

            {

                SimulateComment();

                if (i % 3 == 2) simulatedDisciple.EnterInnerSect();

            }

        }

        finally { batchingSimulation = false; }

        RefreshWorld();

        Announce("Đã bố trí " + disciples.Count + " đệ tử ở khu ngoại môn và nội môn");

    }



    private static float NextBotAction() => Time.unscaledTime + UnityEngine.Random.Range(60f, 120f);



    private void UpdateBotActivity()

    {

        if (world.IsFocusing || disciples.Count >= AutoJoinLimit || Time.unscaledTime < nextAutoJoin) return;

        nextAutoJoin = NextBotAction();

        CreateSimulatedDisciple();

    }



    private void OnBossDefeated(DiscipleState slayer)

    {

        foreach (DiscipleState participant in disciples)

            if (world.IsDefending(participant)) participant.soulTideVictory = true;

        SaveProgress();

        nextProgressSync = Time.unscaledTime;

        if (!byId.TryGetValue(slayer.userId, out DiscipleState state) || HasDeparted(state.userId)) return;

        bool dropsWings = state.wingId == 0 && UnityEngine.Random.Range(0, 100) == 0;

        int mount = UpgradeRandomMount(state);

        if (mount == 0)

        {

            var rewards = new List<string>(state.soulEquipmentRewards ?? Array.Empty<string>());

            rewards.Add(Guid.NewGuid().ToString("N"));

            state.soulEquipmentRewards = rewards.ToArray();

            SaveProgress();

            nextProgressSync = Time.unscaledTime;

            string complete = state.displayName + " kết liễu siêu boss Hồn Triều, nhận một hòm trang bị bậc 2 qua thư!";

            Announce(complete);

            voice.AnnounceBossReward(complete);

            if (dropsWings) GrantWings(state, true);

            return;

        }

        string[] names = { "Thanh Long", "Bạch Hổ", "Chu Tước", "Huyền Vũ" };

        RefreshWorld();

        world.FocusMount(state, mount);

        string resultMessage = state.displayName + " kết liễu siêu boss Hồn Triều, được thưởng một tọa kỵ " +

            names[mount - 1] + " " + state.MountStars(mount) + " sao!";

        Announce(resultMessage);

        voice.AnnounceBossReward(resultMessage);

        if (dropsWings) GrantWings(state, true);

        SaveProgress();

        nextProgressSync = Time.unscaledTime;

    }



    private static int UpgradeRandomMount(DiscipleState state)

    {

        var eligible = new List<int>(4);

        for (int id = 1; id <= 4; id++)

            if (state.MountStars(id) < 5) eligible.Add(id);

        if (eligible.Count == 0) return 0;

        int mount = eligible[UnityEngine.Random.Range(0, eligible.Count)];

        state.SetMountStars(mount, state.MountStars(mount) + 1);

        if (state.mountId == 0) state.mountId = mount;

        return mount;

    }



    private void GrantRandomWings()

    {

        DiscipleState selected = null;

        int eligible = 0;

        foreach (DiscipleState state in disciples)

        {

            if (state.wingId != 0 || HasDeparted(state.userId)) continue;

            if (UnityEngine.Random.Range(0, ++eligible) == 0) selected = state;

        }

        if (selected == null)

        {

            Announce("Không có tu sĩ chưa sở hữu cánh.");

            return;

        }

        GrantWings(selected);

    }



    private void GrantWings(DiscipleState state, bool bossDrop = false)

    {

        state.wingId = UnityEngine.Random.Range(1, 4);

        state.wingRevision = Math.Max(state.wingRevision + 1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

        RefreshWorld();

        if (bossDrop) world.ShowBossWingDrop(state.wingId);

        world.FocusWingGift(state, bossDrop ? () => voice.Enqueue(

            state.displayName + " may mắn vô cùng nhặt được cánh khi hạ gục boss Hồn Triều!", 50, true) : null);

        SaveProgress();

        nextProgressSync = Time.unscaledTime;

        Announce(state.displayName + " được ban cánh!");

    }



    private void GrantRandomMount()

    {

        var eligible = new List<DiscipleState>();

        foreach (DiscipleState disciple in disciples)

            if (!HasDeparted(disciple.userId) && disciple.MountRating < 1295) eligible.Add(disciple);

        if (eligible.Count == 0)

        {

            Announce("Tất cả tọa kỵ đã đạt tối đa 5 sao.");

            return;

        }

        DiscipleState chosen = eligible[UnityEngine.Random.Range(0, eligible.Count)];

        int mount = UpgradeRandomMount(chosen);

        string[] names = { "Thanh Long", "Bạch Hổ", "Chu Tước", "Huyền Vũ" };

        RefreshWorld();

        world.FocusMount(chosen, mount);

        Announce(chosen.displayName + " được ban tọa kỵ " + names[mount - 1] + " " + chosen.MountStars(mount) + " sao");

        SaveProgress();

    }



    private readonly HashSet<string> eternalMountReminders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);



    private void RemindMissingEternalMounts(DiscipleState state)

    {

        if (world.SiegeBusy || state.IsSimulation || state.realm != DiscipleState.EternalRealm - 1 ||

            state.stage != 3 || state.cultivation < state.Required || state.HasAllMounts ||

            !eternalMountReminders.Add(state.userId)) return;



        int missing = 0;

        for (int id = 1; id <= 4; id++)

            if (state.MountStars(id) == 0) missing++;



        AnnounceSpoken(state.displayName + " đã chạm ngưỡng Vĩnh Hằng, cần thêm " +

            missing + " loại tọa kỵ để đột phá.", breakthroughVoicePriority);

    }



    private float nextIdleQuoteAt;

    private int lastIdleQuote = -1;

    private static readonly string[] IdleCultivationQuotes = {

        "Tu tiên phải giữ tâm vững. Hôm nay tiến một chút, ngày mai lại tiến một chút.",

        "Đạo hữu đã ngồi vững chưa? Linh khí đang đến, chớ để tâm chạy theo mây.",

        "Một ngày trong động phủ, bao chuyện dưới nhân gian. Cứ thong thả mà tu luyện.",

        "Cảnh giới cao chưa chắc tâm đã tĩnh. Thắng được chính mình mới là bản lĩnh.",

        "Có người hỏi tiên duyên ở đâu. Ta bảo, trước hết đừng bỏ dở buổi tu luyện.",

        "Đường tu tiên còn dài. Hôm nay chưa đột phá, biết đâu ngày mai lại gặp cơ duyên.",

        "Gió qua tông môn, mây qua đỉnh núi. Các đạo hữu cứ an tâm vận công.",

        "Đừng thấy người khác đột phá mà nóng vội. Cơ duyên của mình rồi sẽ đến.",

        "Pháp bảo quý cũng cần người biết dùng. Tu vi vững mới giữ được tiên duyên.",

        "Trà đã nguội, hương đã tàn, vậy mà vị đạo hữu kia vẫn chưa chịu xuất quan.",

        "Hôm nay trời yên mây nhẹ, rất hợp để bế quan thêm một lát.",

        "Tu hành không chỉ luyện khí, còn phải luyện tâm. Tâm loạn thì hãy chậm lại.",

        "Động phủ có thể nhỏ, chí hướng không thể nhỏ. Cứ từng bước mà đi.",

        "Một lần thất bại chưa hết tiên lộ. Phủi bụi áo, rồi tiếp tục tu hành.",

        "Các đạo hữu nhớ giữ sức. Muốn trường sinh, trước hết phải chăm sóc bản thân.",

        "Tông môn hôm nay thật náo nhiệt. Mong các đạo hữu đều gặp được cơ duyên của mình."

    };



    private void UpdateIdleCultivationVoice()

    {

        if (voice == null || world == null) return;

        if (SectBattle.SoloActive || world.SiegeBusy || world.IsFocusing || switchingSect)

        {

            nextIdleQuoteAt = Time.unscaledTime + 45;

            return;

        }

        if (nextIdleQuoteAt == 0) nextIdleQuoteAt = Time.unscaledTime + 45;

        if (Time.unscaledTime < nextIdleQuoteAt || disciples.Count == 0) return;

        nextIdleQuoteAt = Time.unscaledTime + UnityEngine.Random.Range(45f, 80f);

        int index = UnityEngine.Random.Range(0, IdleCultivationQuotes.Length - 1);

        if (index >= lastIdleQuote) index++;

        index %= IdleCultivationQuotes.Length;

        lastIdleQuote = index;

        voice.TryReadIdleQuote(IdleCultivationQuotes[index]);

    }



    private void Update()

    {

        if (openingTransferScene || CultivationTransferScene.Current != null) { UpdateProgressServer(); return; }

        if (Application.isFocused && Keyboard.current?.f6Key.wasPressedThisFrame == true &&

            !switchingSect && !SectBattle.SoloActive && world != null && !world.SiegeBusy)

        {

            SaveProgress();

            openingTransferScene = true;

            var load = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(CultivationTransferScene.SceneName,

                UnityEngine.SceneManagement.LoadSceneMode.Additive);

            if (load == null) openingTransferScene = false;

            else load.completed += _ =>

            {

                openingTransferScene = false;

                if (this != null) CultivationTransferScene.Current?.Configure(gameCamera, font, sectBackground, bloodSect);

            };

            return;

        }

        if(CultivationDesert.Active)return;

        UpdateIdleCultivationVoice();

        UpdateAdminCommands();

        UpdateSiegeMusic();

        UpdateHeartCounter();

        if (voice != null && voice.BattleOnly && !world.SiegeBusy) voice.EndBattleMode();

        if (chat == null || switchingSect) return;

        Keyboard keyboard = SectBattle.SoloActive ? null : Keyboard.current;

        if (keyboard != null)

        {

            if (Application.isFocused && keyboard.tabKey.wasPressedThisFrame)

            {

                string target = elixirSect ? "LinhKheTong" : bloodSect ? "DanKheTong" : "HuyetKheTong";

                if (Application.CanStreamedLevelBeLoaded(target))

                {

                    SaveProgress();

                    switchingSect = true;

                    SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);

                    return;

                }

            }

            if (Application.isFocused && keyboard.f7Key.wasPressedThisFrame &&

                !world.SiegeBusy && Application.CanStreamedLevelBeLoaded("DoVuiTongMon"))

            {

                SaveProgress();

                CultivationQuiz.EntrySect = bloodSect ? "huyetkhe" : "linhkhe";

                switchingSect = true;

                SceneManager.LoadSceneAsync("DoVuiTongMon", LoadSceneMode.Single);

                return;

            }

            if (Application.isFocused && keyboard.f8Key.wasPressedThisFrame &&

                !world.SiegeBusy && Application.CanStreamedLevelBeLoaded("LoiDaiChien"))

            {

                SaveProgress();

                SectBattle.ReturnScene = SceneManager.GetActiveScene().name;

                switchingSect = true;

                SceneManager.LoadSceneAsync("LoiDaiChien", LoadSceneMode.Single);

                return;

            }

            if (Application.isFocused && keyboard.sKey.wasPressedThisFrame) SimulateSolo();

            if (keyboard.pKey.wasPressedThisFrame) SimulateComment();

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) SimulateGift(1);

            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) SimulateGift(5);

            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) SimulateGift(10);

            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) SimulateGift(20);

            if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) SimulateGift(50);

            if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame) SimulateGift(200);

            if (keyboard.digit7Key.wasPressedThisFrame || keyboard.numpad7Key.wasPressedThisFrame) GrantRandomWings();

            if (keyboard.digit8Key.wasPressedThisFrame || keyboard.numpad8Key.wasPressedThisFrame) GrantRandomMount();

            if (Application.isFocused && keyboard.lKey.wasPressedThisFrame)

            {

                DiscipleState selected = world.CastRandomUltimate();

                Announce(selected == null ? "Chưa có tu sĩ đang chiến đấu để thử đại chiêu."

                    : selected.displayName + " thi triển đại chiêu!");

                if (selected != null) SaveProgress();

            }

            if (Application.isFocused && keyboard.kKey.wasPressedThisFrame && world.MobilizeDefense(disciples))

            {

                AnnounceSoulTide();

                nextSoulTide = Time.realtimeSinceStartupAsDouble + SoulTideInterval;

            }

        }

        if (!world.SiegeBusy && pendingSiegeContests.Count > 0)

        {

            string challengerId = pendingSiegeContests[0];

            pendingSiegeContests.RemoveAt(0);

            if (byId.TryGetValue(challengerId, out DiscipleState challenger))

            {

                var contest = new CultivationReward();

                CultivationRules.ContestSectMaster(challenger, disciples, contest);

                RefreshWorld();

                if (contest.loser != null)

                    world.QueueDuel(challenger, contest.winner == challenger ? contest.loser : contest.winner,

                        contest, () => AnnounceContest(contest, giftVoicePriority));

                else if (contest.winner != null) {Announce(contest.winner.displayName + " trở thành chưởng môn");world.FocusAppointment(contest.winner);}

            }

            SaveProgress();

        }

        if (!world.SiegeBusy && deferredGifts.Count > 0)

        {

            CultivationGift gift = deferredGifts.Dequeue();

            deferredGiftIds.Remove(gift.receiptId);

            OnGift(gift);

            SaveProgress();

        }

        foreach (DiscipleState state in disciples)

        {

            if (world.IsDefending(state)) continue;

            int previousRealm = state.realm;

            int previousStage = state.stage;

            if (state.Cultivate(Time.deltaTime, Time.time < heartBoostUntil ? 1.5 : 1)) OnBreakthrough(state, previousRealm, previousStage);

            RemindMissingEternalMounts(state);

        }



        UpdateBotActivity();

        UpdateLeaderboard();

        UpdateLeaderboardVisibility();

        UpdateBattleCountdown();

        UpdateProgressServer();

        if (Time.unscaledTime >= saveAt)

        {

            SaveProgress();

            saveAt = Time.unscaledTime + 10;

        }

    }



    private void Announce(string message)

    {

        // Corner notifications are disabled.

    }



    private void RefreshWorld()

    {

        foreach (DiscipleState state in disciples) state.EnsureRealmMembership();

        CultivationRules.EnsureSingleSectMaster(disciples);

        if (!batchingSimulation && world != null) world.Synchronize(disciples);

    }



    private SaveData CaptureProgress()

    {

        var data = new SaveData {

            version = 2,

            donationEvents = new List<DonationEvent>(pendingDonationEvents),

            deferredGifts = new List<CultivationGift>(deferredGifts),

            pendingSiegeContests = new List<string>(pendingSiegeContests),

            processedGiftIds = new List<string>(savedGiftIds),

            departedAccounts = new List<string>(departedAccounts)

        };

        foreach (DiscipleState state in disciples)

            if (!state.IsSimulation && !HasDeparted(state.userId)) data.disciples.Add(state);

        return data;

    }



    private void SaveProgress()

    {

        SaveData data = CaptureProgress();

        try

        {

            Directory.CreateDirectory(Application.persistentDataPath);

            string temp = SavePath + ".tmp";

            File.WriteAllText(temp, JsonUtility.ToJson(data));

            if (File.Exists(SavePath)) File.Replace(temp, SavePath, SavePath + ".bak");

            else File.Move(temp, SavePath);

        }

        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)

        {

            Debug.LogWarning("Không lưu được tu vi: " + error.Message);

        }

    }



    private void LoadProgress()

    {

        if (!File.Exists(SavePath)) return;

        try

        {

            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));

            if (data?.disciples == null) return;

            if(data.donationEvents!=null)foreach(var entry in data.donationEvents)

                if(entry!=null&&!string.IsNullOrWhiteSpace(entry.receiptId)&&!pendingDonationEvents.Exists(x=>x.receiptId==entry.receiptId))pendingDonationEvents.Add(entry);

            if (data.pendingSiegeContests != null) pendingSiegeContests.AddRange(data.pendingSiegeContests);

            if (data.deferredGifts != null)

                foreach (CultivationGift gift in data.deferredGifts)

                    if (gift != null && !string.IsNullOrWhiteSpace(gift.receiptId) && deferredGiftIds.Add(gift.receiptId))

                        deferredGifts.Enqueue(gift);

            if (data.departedAccounts != null)

                departedAccounts.UnionWith(data.departedAccounts);

            foreach (DiscipleState state in data.disciples)

            {

                if (state == null || HasDeparted(state.userId ?? "")) continue;

                state.Migrate(data.version);

                if (state == null || !state.IsValid() || byId.ContainsKey(state.userId)) continue;

                if (string.IsNullOrWhiteSpace(state.displayName)) state.displayName = state.userId;

                state.displayName=CultivationDisplayNames.Safe(state.displayName);

                if (state.position == SectPosition.SectMaster || state.position == SectPosition.Patriarch)

                    state.EnterInnerSect();

                state.appearance = Mathf.Clamp(state.appearance, 0, portraits.Length - 1);

                CultivationArtifactSelection.Ensure(state);

                disciples.Add(state);

                byId.Add(state.userId, state);

            }

            if (data.processedGiftIds != null)

            {

                int start = Mathf.Max(0, data.processedGiftIds.Count - 10000);

                for (int i = start; i < data.processedGiftIds.Count; i++)

                {

                    string receipt = data.processedGiftIds[i];

                    if (string.IsNullOrWhiteSpace(receipt) || !processedGifts.Add(receipt)) continue;

                    savedGiftIds.Add(receipt);

                }

            }

        }

        catch (Exception error) when (error is IOException || error is ArgumentException)

        {

            Debug.LogWarning("Không đọc được tu vi đã lưu: " + error.Message);

        }

    }



    private void OnApplicationPause(bool paused) { if (paused && world != null) SaveProgress(); }

    private void OnApplicationQuit() { if (world != null) SaveProgress(); }

    private void OnDestroy()

    {

        if (chat != null) chat.CommentReceived -= OnComment;

        if (chat != null) chat.GiftReceived -= OnGift;

        if (chat != null) chat.GiftSenderSeen -= OnGiftSenderSeen;

        if (chat != null) chat.FollowReceived -= OnFollow;

        if (chat != null) chat.LikesReceived -= OnLikes;

        if (outputCanvas != null) Destroy(outputCanvas.gameObject);

        if (canvas != null) Destroy(canvas.gameObject);

        if (portraitFrame != null)

        {

            if (gameCamera != null && gameCamera.targetTexture == portraitFrame)

                gameCamera.targetTexture = null;

            portraitFrame.Release();

            Destroy(portraitFrame);

        }

        progressClient?.Dispose();

        if (spriteMaterial != null) Destroy(spriteMaterial);

    }

}

