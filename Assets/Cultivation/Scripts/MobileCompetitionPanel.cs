using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

internal sealed class MobileCompetitionPanel : MonoBehaviour
{
    private const string Origin = "https://tutienonline.peacee1.io.vn";
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly Color Gold = new(.98f, .85f, .57f);
    private static readonly Color Jade = new(.12f, .38f, .33f);
    private static readonly Color Slate = new(.09f, .22f, .28f);
    private static readonly string[] Kinds =
        { "power", "linhkhe", "huyetkhe", "dankhe", "armor", "wings", "relics", "mounts", "outfits", "donations" };
    private static readonly string[] Labels =
        { "Lực chiến", "Linh Khê", "Huyết Khê", "Đan Khê", "Trang bị", "Cánh", "Pháp bảo", "Tọa kỵ", "Ngoại trang", "Donate tháng" };

    [Serializable] private sealed class Entry { public int rank, realm, wheelStyle, appearance, equippedOutfit; public double value; public long coins; public string account, name, sect, detail; }
    [Serializable] private sealed class DonationReward { public string id, name, resource; public int quantity; }
    [Serializable] private sealed class Board { public DonationReward[] rewards; public string note, error, month; public Entry[] entries; public Entry me, top; public int rank, attempts, purchased, honor, stones, coins; public double power; public bool canClaim; public RankReward rankReward; }
    [Serializable] private sealed class RankReward { public int stones, honor, coins; }
    [Serializable] private sealed class Challenge { public string opponent, action, requestId; public float x,y; }
    [Serializable] private sealed class Duel { public string opponentName, opponentSect, error; public int winner, opponentRealm, opponentWheelStyle, opponentAppearance; public float playerShield, opponentShield; public Strike[] hits; }
    [Serializable] private sealed class Strike { public bool dodged; public int attacker, playerBurnTurns, opponentBurnTurns; public long damage, burnDamage; public string action; public float playerHp, opponentHp, playerShield, opponentShield; }

    private readonly Button[] tabs = new Button[Kinds.Length];
    private readonly Sprite[] tabSprites = new Sprite[Kinds.Length];
    private RectTransform panel, filters, content;
    private Text title, status, personal;
    private RectTransform duelStage, duelBackdrop, skillBanner;
    private Text playerName, skillBannerTitle;
    private readonly Text[] damageLabels = new Text[2];
    private readonly float[] damageTimes = new float[2];
    private Image skillBannerArt;
    private readonly Dictionary<string, Sprite> skillBannerSprites = new();
    private readonly RawImage[] burnOverlays = new RawImage[2];
    private readonly RawImage[] contactArt = new RawImage[2];
    private readonly float[] contactStart = new float[2], burnPulseUntil = new float[2], demonStrikeAt = new float[2];
    private readonly bool[] persistentBurn = new bool[2];
    private readonly Material[] burnMaterials = new Material[2];
    private RawImage battleArt, playerBody, opponentBody, castArt;
    private RectTransform battleActors;
    private ArenaSkillCurrents currents;
    private readonly Vector2[] recoil=new Vector2[2];
    private RawImage elephantWave;
    private AspectRatioFitter actorAspect;
    private sealed class LawLayer
    {
        public RawImage image;
        public Vector2 position, size;
        public Quaternion restRotation;
        public int style;
        public bool glow;
    }
    private readonly List<LawLayer> playerRings = new(), opponentRings = new();
    private static readonly string[] LawRings = { "Thuy", "Moc", "ThoiGian", "Kim", "Nguyet", "Hoa", "Nhat" };
    private RawImage playerDemon, opponentDemon;
    private readonly float[] demonReveal = new float[2];
    private AspectRatioFitter battleAspect;
    private Texture2D phoneArena, tabletArena;
    private RawImage countdownArt;
    private float soloMotion, soloSpeed = 1f;
    private readonly Dictionary<string, Texture2D> skillTextures = new();
    private Image playerHealth, opponentHealth, playerShield, opponentShield;
    private Text opponentName, duelAction;
    private Button replayBack, arenaClaim, arenaRefresh, closeButton;
    private RectTransform arenaActions;
    private Button buyAttempt, confirmAttempt;
    private Text arenaAttemptCount;
    private Sprite buyAttemptArt;
    private string pendingAttemptPurchase;
    private bool buyingAttempt;
    private Image arenaTitleArt, rankingTitleArt;
    private RectTransform arenaBackdrop;
    private readonly Sprite[] rewardSprites = new Sprite[3];
    private readonly RectTransform[] rewardIcons = new RectTransform[3];
    private readonly Text[] arenaRewardAmounts = new Text[3];
    private Text arenaRewardTitle;
    private float arenaCardsShownAt;
    private Vector2 arenaLayoutSize = Vector2.negativeInfinity;
    private Sprite arenaBackground;
    private Sprite arenaHeader, arenaCard, arenaChallenge, arenaRefreshArt;
    private ScrollRect list;
    private Font font;
    private Sprite frameSprite, closeSprite, headingSprite, rowSprite;
    private int selected, revision;
    private float rowPitch = 65;
    private bool arenaMode, sparring, mineDuel;
    private Texture2D sparIcon;
    private Image firstPlace;
    private Outline firstPlaceGlow;

    private void Awake() => MobileChatPreview.RetainPortraits();

    internal static MobileCompetitionPanel Create(Transform safeArea)
    {
        var root = Child("Competition", safeArea);
        root.anchorMin = root.anchorMax = Vector2.one * .5f;
        root.anchoredPosition = Vector2.zero;
        var view = root.gameObject.AddComponent<MobileCompetitionPanel>();
        view.Build(root);
        return view;
    }

    internal void OpenRankings()
    {
        FitRoot();
        MobileChatPreview.ClosePanel();
        transform.SetAsLastSibling();
        MobileUIPanelMotion.SetVisible(panel.gameObject, true);
        title.text = "Bảng Xếp Hạng";
        duelStage.gameObject.SetActive(false);
        list.gameObject.SetActive(true);
        PlaceList(false);
        filters.gameObject.SetActive(true);
        personal.gameObject.SetActive(true);
        Select(selected);
    }

    internal void OpenArena()
    {
        FitRoot();
        MobileChatPreview.ClosePanel();
        transform.SetAsLastSibling();
        MobileUIPanelMotion.SetVisible(panel.gameObject, true);
        ClearRows();
        title.text = "Đấu Trường";
        duelStage.gameObject.SetActive(false);
        list.gameObject.SetActive(true);
        PlaceList(true);
        filters.gameObject.SetActive(false);
        personal.gameObject.SetActive(true);
        arenaClaim.interactable = false;
        arenaClaim.GetComponentInChildren<Text>().text = "Nhận thưởng";
        personal.gameObject.SetActive(false);
        personal.text = "";
        status.text = "Đang tìm đối thủ…";
        ShowArenaReward(null);
        StartCoroutine(LoadArena(++revision));
    }

    private void Build(RectTransform root)
    {
        font = GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold");
        if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        panel = Child("Panel", root);
        panel.gameObject.SetActive(false);
        Fit(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var image = panel.gameObject.AddComponent<Image>();
        var frame = GameResources.Load<Texture2D>("Mobile/UI/Chat/Chat-Floating-Frame");
        if (frame)
        {
            frameSprite = Sprite.Create(frame, new Rect(0, 0, frame.width, frame.height), Vector2.one * .5f,
                frame.width * .25f, 0, SpriteMeshType.FullRect, Vector4.one * (frame.width * .1f));
            image.sprite = frameSprite;
            image.type = Image.Type.Sliced;
        }
        else image.color = new Color(.03f, .105f, .15f);
        panel.gameObject.AddComponent<MobileUIPanelMotion>();

        title = Label("Title", panel, "", 25, TextAnchor.MiddleCenter);
        Fit(title.rectTransform, new(0, 1), Vector2.one, new(44, -52), new(-44, -12));
        closeSprite = LoadFrame("Mobile/UI/Settings/Settings-Close", new Rect(.107f, .122f, .77f, .77f), 0);
        headingSprite = LoadFrame("Mobile/UI/Rankings/Leaderboard-Header", new Rect(0, 0, 1, 1), 0);
        rowSprite = LoadFrame("Mobile/UI/Rankings/Leaderboard-Row", new Rect(0, 0, 1, 1), .32f);
        if (headingSprite)
        {
            var banner = rankingTitleArt = Child("Khung tiêu đề", panel).gameObject.AddComponent<Image>();
            Fit(banner.rectTransform, new(0, 1), Vector2.one, new(27, -59), new(-27, -4));
            ApplyFrame(banner, headingSprite, Color.white);
            banner.preserveAspect = true;
            banner.raycastTarget = false;
            banner.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
        }
        var close = closeButton = ButtonAt("×", panel, Slate);
        Fit((RectTransform)close.transform, Vector2.one, Vector2.one, new(-51, -50), new(-13, -12));
        close.GetComponentInChildren<Text>(true).resizeTextMaxSize = 25;
        if (closeSprite)
        {
            ApplyFrame((Image)close.targetGraphic, closeSprite, Color.white);
            close.GetComponentInChildren<Text>(true).enabled = false;
        }
        close.onClick.AddListener(() => { ++revision; MobileUIPanelMotion.SetVisible(panel.gameObject, false); });

        filters = Child("Danh mục", panel);
        Fit(filters, new(0, 1), Vector2.one, new(16, -133), new(-16, -59));
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            float left = i % 5 / 5f, top = i < 5 ? 1f : .5f;
            tabs[i] = ButtonAt(Labels[i], filters, Slate);
            tabSprites[i] = LoadFrame("Mobile/UI/Rankings/Leaderboard-Tab-" + Kinds[i], new Rect(0, 0, 1, 1), 0);
            if (tabSprites[i])
            {
                var graphic = (Image)tabs[i].targetGraphic;
                ApplyFrame(graphic, tabSprites[i], Color.white);
                graphic.preserveAspect = true;
                tabs[i].GetComponentInChildren<Text>(true).enabled = false;
            }
            Fit((RectTransform)tabs[i].transform, new(left, top - .5f), new(left + .2f, top), new(2, 2), new(-2, -2));
            tabs[i].onClick.AddListener(() => Select(index));
        }

        status = Label("Thông tin", panel, "", 13, TextAnchor.MiddleLeft);
        Fit(status.rectTransform, new(0, 1), Vector2.one, new(19, -184), new(-19, -137));

        var viewport = Child("Danh sách", panel);
        Fit(viewport, Vector2.zero, Vector2.one, new(16, 76), new(-16, -190));
        viewport.gameObject.AddComponent<Image>().color = new Color(.025f, .075f, .105f, .7f);
        viewport.gameObject.AddComponent<RectMask2D>();
        list = viewport.gameObject.AddComponent<ScrollRect>();
        list.viewport = viewport;
        list.horizontal = false;
        list.movementType = ScrollRect.MovementType.Clamped;
        content = Child("Hạng", viewport);
        Fit(content, new(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
        content.pivot = new(.5f, 1);
        list.content = content;

        personal = Label("Vị trí của bạn", panel, "", 15, TextAnchor.MiddleCenter);
        personal.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .6f);
        Fit(personal.rectTransform, Vector2.zero, Vector2.right, new(16, 12), new(-16, 68));

        arenaHeader = LoadFrame("Mobile/UI/Arena/Header", new Rect(0,0,1,1), 0);
        arenaTitleArt = Child("Khung Đấu Trường", panel).gameObject.AddComponent<Image>();
        arenaTitleArt.sprite = arenaHeader;
        arenaTitleArt.preserveAspect = true;
        arenaTitleArt.raycastTarget = false;
        Fit(arenaTitleArt.rectTransform, new(.04f,1), new(.96f,1), new(0,-65), new(0,0));
        arenaTitleArt.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
        arenaTitleArt.gameObject.SetActive(false);
        arenaCard = LoadFrame("Mobile/UI/Arena/Card", new Rect(0,0,1,1), 0);
        arenaChallenge = LoadFrame("Mobile/UI/Arena/Challenge", new Rect(0,0,1,1), 0);
        arenaBackdrop = Child("Phong cảnh Đấu Trường",panel);
        Fit(arenaBackdrop,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        arenaBackdrop.SetAsFirstSibling();
        arenaBackdrop.gameObject.AddComponent<RectMask2D>();
        var backdrop = Child("Nền",arenaBackdrop).gameObject.AddComponent<Image>();
        Fit(backdrop.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        arenaBackground = LoadFrame("Mobile/UI/Arena/LobbyMoonTerrace",new Rect(0,0,1,1),0)
            ?? LoadFrame("Mobile/UI/Arena/BattleTablet",new Rect(0,0,1,1),0);
        backdrop.sprite = arenaBackground;
        backdrop.color = arenaBackground ? new Color(.56f,.68f,.76f) : Slate;
        backdrop.raycastTarget = false;
        if (arenaBackground)
        {
            var cover = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = arenaBackground.rect.width / arenaBackground.rect.height;
        }
        var motes = Child("Linh quang",arenaBackdrop).gameObject.AddComponent<RawImage>();
        Fit(motes.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var moteMaterial = Resources.Load<Material>("LinhCan/Materials/ScreenMotes");
        motes.enabled = moteMaterial && moteMaterial.HasProperty("_MainTex");
        if (motes.enabled) motes.material = moteMaterial;
        motes.color = new Color(1,1,1,.82f);
        motes.raycastTarget = false;
        arenaBackdrop.gameObject.SetActive(false);
        buyAttempt = ButtonAt("+", panel, Jade);
        Fit((RectTransform)buyAttempt.transform,Vector2.one,Vector2.one,new(-51,-97),new(-19,-65));
        buyAttemptArt = LoadFrame("Mobile/UI/Arena/BuyAttempt",new Rect(0,0,1,1),0);
        if (buyAttemptArt)
        {
            ApplyFrame((Image)buyAttempt.targetGraphic,buyAttemptArt,Color.white);
            buyAttempt.GetComponentInChildren<Text>().enabled = false;
        }
        arenaAttemptCount = Label("Số lượt đấu trường",buyAttempt.transform,"",13,TextAnchor.MiddleRight);
        Fit(arenaAttemptCount.rectTransform,new(0,0),new(0,1),new(-188,0),new(-8,0));
        arenaAttemptCount.raycastTarget = false;
        confirmAttempt = ButtonAt("Mua 1 lượt · 5.000 tiền đồng",panel,Slate);
        Fit((RectTransform)confirmAttempt.transform,new(1,1),Vector2.one,new(-210,-115),new(-56,-77));
        confirmAttempt.gameObject.SetActive(false);
        buyAttempt.gameObject.SetActive(false);
        buyAttempt.onClick.AddListener(() => confirmAttempt.gameObject.SetActive(!confirmAttempt.gameObject.activeSelf));
        confirmAttempt.onClick.AddListener(() => {
            if (!buyingAttempt) StartCoroutine(BuyArenaAttempt(revision));
        });
        arenaActions = Child("Arena actions", panel);
        Fit(arenaActions, Vector2.zero, Vector2.right, new(20,17), new(-20,100));
        var dock = arenaActions.gameObject.AddComponent<Image>();
        dock.color = new Color(.022f,.081f,.108f,.93f);
        dock.raycastTarget = false;
        arenaRewardTitle = Label("Mốc thưởng",arenaActions,"Thưởng ngày",15,TextAnchor.MiddleCenter);
        Fit(arenaRewardTitle.rectTransform,new(0,1),Vector2.one,new(6,-28),new(-6,-3));
        string[] rewardArt = { "LinhCan/Sprites/TuLinhThach", "Mobile/UI/Arena/Honor", "Mobile/UI/Shop/Currency-Copper" };
        string[] captions = { "Tụ Linh Thạch", "Vinh dự", "tiền đồng" };
        for (int i = 0; i < rewardIcons.Length; i++)
        {
            var slot = Child(captions[i],arenaActions);
            Fit(slot,new(i/3f,1),new((i+1)/3f,1),new(0,-93),new(0,-27));
            var icon = Child("Biểu tượng",slot).gameObject.AddComponent<Image>();
            icon.sprite = rewardSprites[i] = LoadFrame(rewardArt[i], i == 2 ? new Rect(.08f, .08f, .84f, .84f) : new Rect(0, 0, 1, 1), 0);
            icon.enabled = icon.sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Fit(icon.rectTransform,new(.5f,1),new(.5f,1),new(-20,-43),new(20,-3));
            rewardIcons[i] = icon.rectTransform;
            var caption = arenaRewardAmounts[i] = Label("Phần thưởng",slot,"—",12,TextAnchor.MiddleCenter);
            Fit(caption.rectTransform,Vector2.zero,Vector2.right,new(3,2),new(-3,23));
        }
        arenaClaim = ButtonAt("Nhận thưởng", arenaActions, Jade);
        if (arenaChallenge && arenaClaim.targetGraphic is Image claimArt)
        {
            ApplyFrame(claimArt,arenaChallenge,Color.white);
            claimArt.preserveAspect = true;
        }
        Fit((RectTransform)arenaClaim.transform,Vector2.zero,new(.49f,0),new(6,4),new(-3,40));
        arenaClaim.onClick.AddListener(() => StartCoroutine(ClaimArena(++revision)));
        arenaRefresh = ButtonAt("Đổi đối thủ", arenaActions, Slate);
        arenaRefreshArt = LoadFrame("Mobile/UI/Arena/Refresh", new Rect(0,0,1,1), 0);
        if (arenaRefreshArt && arenaRefresh.targetGraphic is Image refreshImage)
        {
            refreshImage.sprite = arenaRefreshArt;
            refreshImage.preserveAspect = true;
            refreshImage.color = Color.white;
        }
        Fit((RectTransform)arenaRefresh.transform, new(.51f,0), Vector2.right, new(3,4), new(-6,40));
        arenaRefresh.onClick.AddListener(OpenArena);
        arenaActions.gameObject.SetActive(false);
        duelStage = Child("Trận đấu", panel);
        Fit(duelStage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var matte = Child("Nền phủ giao tranh", duelStage).gameObject.AddComponent<Image>();
        Fit(matte.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        matte.color = new Color(.025f,.060f,.085f,1f);
        var stageMask = Child("Khung nền giao tranh", duelStage);
        Fit(stageMask, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        stageMask.gameObject.AddComponent<RectMask2D>();
        duelBackdrop = Child("Điểm lấy nét", stageMask);
        Fit(duelBackdrop, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        battleArt = Child("Nền giao tranh", duelBackdrop).gameObject.AddComponent<RawImage>();
        Fit(battleArt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        phoneArena = GameResources.Load<Texture2D>("Mobile/UI/Arena/Battle");
        tabletArena = GameResources.Load<Texture2D>("Mobile/UI/Arena/BattleTablet");
        battleAspect = battleArt.gameObject.AddComponent<AspectRatioFitter>();
        battleAspect.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        battleArt.raycastTarget = false;
        battleArt.color = new Color(.85f,.88f,.92f);
        battleActors = Child("Tu sĩ và hiệu ứng", duelBackdrop);
        Fit(battleActors, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        actorAspect = battleActors.gameObject.AddComponent<AspectRatioFitter>();
        actorAspect.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        playerBody = CreateFighterArt("Nhân vật người chơi");
        opponentBody = CreateFighterArt("Nhân vật đối thủ");
        BuildLawRings(playerRings, playerBody);
        BuildLawRings(opponentRings, opponentBody);
        playerDemon = CreateFighterArt("Quỷ ảnh người chơi");
        opponentDemon = CreateFighterArt("Quỷ ảnh đối thủ");
        playerDemon.transform.SetAsFirstSibling();
        opponentDemon.transform.SetAsFirstSibling();
        playerDemon.enabled = opponentDemon.enabled = false;
        var ribbons=Child("Linh khí kỹ năng",battleActors);
        Fit(ribbons,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        currents=ribbons.gameObject.AddComponent<ArenaSkillCurrents>();
        currents.raycastTarget=false;
        castArt = Child("Hiệu ứng kỹ năng", battleActors).gameObject.AddComponent<RawImage>();
        castArt.rectTransform.anchorMin = castArt.rectTransform.anchorMax = new Vector2(.5f,.46f);
        castArt.rectTransform.sizeDelta = new Vector2(120,120);
        castArt.raycastTarget = false;
        castArt.enabled = false;
        elephantWave = Child("Sóng Hóa Hải",battleActors).gameObject.AddComponent<RawImage>();
        elephantWave.raycastTarget = false;
        elephantWave.enabled = false;
        if (playerBody) playerBody.rectTransform.localScale = Vector3.one;
        if (opponentBody) opponentBody.rectTransform.localScale = Vector3.one;
        playerName = Label("Bạn", battleActors, "Bạn", 19, TextAnchor.MiddleCenter);
        Fit(playerName.rectTransform, new(0, .55f), new(.5f, .7f), new(6, 0), new(-6, 0));
        opponentName = Label("Đối thủ", battleActors, "", 19, TextAnchor.MiddleCenter);
        Fit(opponentName.rectTransform, new(.5f, .55f), new(1, .7f), new(6, 0), new(-6, 0));
        playerHealth = HealthBar(battleActors, 0, .5f, Jade);
        opponentHealth = HealthBar(battleActors, .5f, 1, new(.69f, .22f, .21f));
        playerShield = ShieldBar(playerHealth.transform.parent);
        opponentShield = ShieldBar(opponentHealth.transform.parent);
        duelAction = Label("Diễn biến", duelStage, "", 20, TextAnchor.MiddleCenter);
        Fit(duelAction.rectTransform, new(0, .22f), new(1, .4f), Vector2.zero, Vector2.zero);
        countdownArt = Child("Đếm ngược", duelStage).gameObject.AddComponent<RawImage>();
        Fit(countdownArt.rectTransform,new(.5f,.53f),new(.5f,.53f),new(-55,-55),new(55,55));
        countdownArt.raycastTarget = false;
        countdownArt.enabled = false;
        for (int i = 0; i < damageLabels.Length; i++)
        {
            var damage = damageLabels[i] = Label("Máu bị trừ", battleActors, "", 21, TextAnchor.MiddleCenter);
            damage.fontStyle = FontStyle.Bold;
            var outline = damage.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.16f,.025f,.015f,.95f);
            outline.effectDistance = new Vector2(1,-1);
            damage.gameObject.SetActive(false);
        }
        replayBack = ButtonAt("Chọn đối thủ", duelStage, Slate);
        Fit((RectTransform)replayBack.transform, new(.24f, 0), new(.76f, 0), new(0,18), new(0,60));
        replayBack.onClick.AddListener(() => {
            if (mineDuel) { ++revision; MobileUIPanelMotion.SetVisible(panel.gameObject, false); }
            else if (sparring) OpenRankings();
            else OpenArena();
        });
        sparIcon = GameResources.Load<Texture2D>("Mobile/UI/Arena/SparSword");
        var bannerMask = Child("Khung bảng đại chiêu", duelStage);
        Fit(bannerMask, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        bannerMask.gameObject.AddComponent<RectMask2D>();
        skillBanner = Child("Bảng đại chiêu", bannerMask);
        Fit(skillBanner, new(.08f,.71f), new(.92f,.96f), Vector2.zero, Vector2.zero);
        var bannerArt = skillBannerArt = skillBanner.gameObject.AddComponent<Image>();
        bannerArt.sprite = arenaHeader;
        bannerArt.preserveAspect = true;
        bannerArt.raycastTarget = false;
        if (!arenaHeader) bannerArt.color = Slate;
        skillBannerTitle = Label("Tên đại chiêu", skillBanner, "", 18, TextAnchor.MiddleCenter);
        Fit(skillBannerTitle.rectTransform, new(.07f,.27f), new(.93f,.64f), Vector2.zero, Vector2.zero);
        skillBannerTitle.raycastTarget = false;
        skillBanner.gameObject.SetActive(false);
        duelStage.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!panel || !panel.gameObject.activeInHierarchy) return;

        FitRoot();
        if (firstPlace && firstPlaceGlow && MobileUIPanelMotion.IsVisible(panel.gameObject))
        {
            float glow = .5f + .5f * Mathf.Sin(Time.unscaledTime * 2.4f);
            firstPlaceGlow.effectColor = new Color(.7f, 1f, .8f, .32f + .38f * glow);
            firstPlace.color = Color.Lerp(new Color(.85f, .96f, .9f), Color.white, glow);
        }
        if (arenaMode && duelStage.gameObject.activeSelf)
        {
            soloMotion += Time.unscaledDeltaTime * soloSpeed;
            FitBattleArt();
            AnimateDamageLabels();
            AnimateContacts();
        }
        if (arenaMode)
        {
            if (list.gameObject.activeInHierarchy)
            {
                LayoutArenaCards();
                AnimateArenaCards();
                for (int i = 0; i < rewardIcons.Length; i++)
                    rewardIcons[i].anchoredPosition = new Vector2(0,-23f + 2.4f * Mathf.Sin(Time.unscaledTime * 2.2f + i * 1.8f));
            }
            return;
        }
        float pitch = Mathf.Max(52, list.viewport.rect.height / 10f);
        if (Mathf.Abs(pitch - rowPitch) < .05f) return;
        rowPitch = pitch;
        int index = 0;
        foreach (RectTransform row in content)
            if (row.gameObject.activeSelf) PlaceRow(row, index++);
        SizeRows(index);
    }

    private void FitRoot()
    {
        var root = (RectTransform)transform;
        var area = (RectTransform)root.parent;
        Vector2 available = area.rect.size;
        float scale = Mathf.Max(.01f, Mathf.Min(available.x / 430f, available.y / 620f));
        var nextScale = new Vector3(scale, scale, 1);
        var nextSize = new Vector2(Mathf.Max(430, available.x / scale), available.y / scale);
        if (root.localScale != nextScale) root.localScale = nextScale;
        if (root.sizeDelta != nextSize) root.sizeDelta = nextSize;
    }

    private void PlaceList(bool arena)
    {
        arenaMode = arena;
        arenaLayoutSize = Vector2.negativeInfinity;
        arenaActions.gameObject.SetActive(arena);
        buyAttempt.gameObject.SetActive(arena);
        arenaAttemptCount.text = "";
        buyAttempt.interactable = false;
        confirmAttempt.gameObject.SetActive(false);
        arenaBackdrop.gameObject.SetActive(arena);
        list.viewport.GetComponent<Image>().color = arena ? Color.clear : new Color(.025f,.075f,.105f,.7f);
        list.vertical = !arena;
        list.StopMovement();
        var panelImage = panel.GetComponent<Image>();
        if (arena && arenaBackground)
        {
            panelImage.sprite = null;
            panelImage.type = Image.Type.Simple;
            panelImage.color = new Color(.024f,.083f,.105f,1f);
        }
        else if (frameSprite)
            ApplyFrame(panelImage,frameSprite,Color.white);
        arenaTitleArt.gameObject.SetActive(arena && arenaHeader);
        if (arena && arenaHeader)
        {
            Fit(title.rectTransform, new(.5f,1), new(.5f,1), new(-76,-46), new(76,-17));
            title.fontSize = 17;
            title.resizeTextMaxSize = 17;
        }
        else
        {
            Fit(title.rectTransform, new(0,1), Vector2.one, new(44,-52), new(-44,-12));
            title.fontSize = 25;
            title.resizeTextMaxSize = 25;
        }
        if (rankingTitleArt) rankingTitleArt.gameObject.SetActive(!arena || !arenaHeader);
        personal.gameObject.SetActive(!arena);
        Fit(status.rectTransform, new(0, 1), Vector2.one, new(19, arena ? -109 : -184), new(-19, arena ? -59 : -137));
        Fit(list.viewport, Vector2.zero, Vector2.one, new(16, arena ? 110 : 76), new(-16, arena ? -124 : -190));
    }

    private Image HealthBar(Transform parent, float left, float right, Color color)
    {
        var track = Child("Máu", parent);
        Fit(track, new(left, .70f), new(right, .70f), new(12, -14), new(-12, 0));
        track.gameObject.AddComponent<Image>().color = Slate;
        var fill = Child("Máu còn lại", track);
        Fit(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var image = fill.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private IEnumerator LoadArena(int requestId)
    {
        string session = MobileEntry.SessionCookie;
        using var request = UnityWebRequest.Get(Origin + "/api/mobile/arena");
        request.timeout = 12;
        request.SetRequestHeader("Cookie", session ?? "");
        yield return request.SendWebRequest();
        if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
        Board board = Read<Board>(request);
        if (request.result != UnityWebRequest.Result.Success || board?.entries == null)
        {
            status.text = board?.error ?? "Chưa tải được đối thủ.";
            arenaRewardTitle.text = "Chưa tải được thưởng ngày";
            personal.text = "";
            yield break;
        }
        status.text = $"Hạng #{board.rank:N0} · Lực chiến {board.power:N0}\n"
            + $"Vinh dự {board.honor:N0}\n";
        arenaAttemptCount.text = $"Lượt còn {board.attempts} · Đã mua {board.purchased}/5";
        arenaCardsShownAt = Time.unscaledTime;
        for (int i = 0; i < board.entries.Length; i++) AddArenaCard(board.entries[i], i, board.attempts > 0);
        LayoutArenaCards();
        list.verticalNormalizedPosition = 1;
        ShowArenaReward(board);
        arenaClaim.interactable = board.canClaim;
        arenaClaim.GetComponentInChildren<Text>().text = board.canClaim ? "Nhận thưởng"
            : board.rank <= 1000 ? "Đã nhận thưởng" : "Thưởng Top 1.000";
        buyAttempt.interactable = board.purchased < 5 && !buyingAttempt;
    }

    private void ShowArenaReward(Board board)
    {
        var reward = board?.rankReward;
        string rank = board == null ? "" : board.rank.ToString("N0",Vietnamese);
        arenaRewardTitle.text = board == null ? "Đang tải thưởng ngày…"
            : board.rank > 1000 ? $"Hạng #{rank} · Chưa có thưởng ngày"
            : reward == null ? $"Hạng #{rank} · Chưa tải được thưởng"
            : $"Thưởng ngày · Hạng #{rank}";
        arenaRewardAmounts[0].text = reward == null ? "—" : $"{reward.stones:N0} Tụ Linh Thạch";
        arenaRewardAmounts[1].text = reward == null ? "—" : reward.honor.ToString("N0",Vietnamese) + " Vinh dự";
        arenaRewardAmounts[2].text = reward == null ? "—" : reward.coins.ToString("N0",Vietnamese) + " tiền đồng";
    }

    private void LayoutArenaCards()
    {
        const float header = 122f, dock = 146f, margin = 16f;
        Vector2 size = panel.rect.size;
        if (size == arenaLayoutSize) return;
        arenaLayoutSize = size;
        float room = Mathf.Max(0f,size.y - header - dock - 2f*margin);
        float width = Mathf.Max(0f,size.x - 32f);
        float height = Mathf.Min(room,width * .69f,350f);
        float top = header + margin + (room-height)*.38f;
        Fit(list.viewport,Vector2.up,Vector2.one,new(16,-top-height),new(-16,-top));
        content.anchoredPosition = Vector2.zero;
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
        Fit(arenaActions,Vector2.zero,Vector2.right,new(20,14),new(-20,dock));
    }

    private void AnimateArenaCards()
    {
        float elapsed = Time.unscaledTime - arenaCardsShownAt;
        if (elapsed < 0f) return;
        for (int i = 0; i < content.childCount; i++)
        {
            if (!content.GetChild(i).TryGetComponent<CanvasGroup>(out var card)) continue;
            float progress = Mathf.Clamp01((elapsed - i * .065f) / .27f);
            float eased = 1f - (1f-progress)*(1f-progress);
            card.alpha = eased;
            card.transform.localScale = Vector3.one * Mathf.Lerp(.94f,1f,eased);
        }
        if (elapsed >= .40f) arenaCardsShownAt = float.PositiveInfinity;
    }

    private void AddArenaCard(Entry entry, int index, bool canFight)
    {
        var card = Child("Đối thủ " + entry.rank, content);
        Fit(card, new(index/3f,0), new((index+1)/3f,1), new(2,1), new(-2,-1));
        card.gameObject.AddComponent<CanvasGroup>();
        var art = card.gameObject.AddComponent<Image>();
        art.sprite = arenaCard;
        art.color = arenaCard ? Color.white : Slate;
        var heading = Label("Hạng", card, "#" + entry.rank, 19, TextAnchor.MiddleCenter);
        Fit(heading.rectTransform,new(.22f,.80f),new(.78f,.91f),Vector2.zero,Vector2.zero);
        var avatarSlot = Child("Ô chân dung", card);
        Fit(avatarSlot,new(.26f,.56f),new(.74f,.79f),Vector2.zero,Vector2.zero);
        var avatar = Child("Chân dung", avatarSlot).gameObject.AddComponent<RawImage>();
        Fit(avatar.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var aspect = avatar.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = 1;
        var portrait = MobileChatPreview.GetPortrait(MobileChatPreview.SharedPortraits, entry.sect, entry.rank % 2 == 0);
        avatar.texture = portrait.texture;
        avatar.material = portrait.material;
        avatar.enabled = portrait.texture;
        avatar.raycastTarget = false;
        // The sides of the sprite are decorative. Reserve the central face for text.
        var body = Child("Lòng thẻ",card);
        Fit(body,new(.19f,.24f),new(.81f,.55f),Vector2.zero,Vector2.zero);
        body.gameObject.AddComponent<RectMask2D>();
        string display = entry.account != null && entry.account.StartsWith("bot:",StringComparison.Ordinal)
            ? "Thủ vệ " + entry.account.Substring(4) : entry.name;
        var name = Label("Tên",body,display,15,TextAnchor.MiddleCenter);
        Fit(name.rectTransform,new(0,.49f),Vector2.one,Vector2.zero,Vector2.zero);
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Truncate;
        var details = Label("Tông môn và lực chiến",body,SectName(entry.sect)
            + "\n" + entry.value.ToString("N0",Vietnamese),13,TextAnchor.MiddleCenter);
        details.color = new Color(.66f,.93f,.92f);
        Fit(details.rectTransform,Vector2.zero,new(1,.49f),Vector2.zero,Vector2.zero);
        details.horizontalOverflow = HorizontalWrapMode.Wrap;
        details.verticalOverflow = VerticalWrapMode.Truncate;
        var action = ButtonAt("Khiêu chiến", card, Jade);
        if (arenaChallenge && action.targetGraphic is Image image) { image.sprite = arenaChallenge; image.preserveAspect = true; image.color = Color.white; }
        Fit((RectTransform)action.transform,new(.17f,.12f),new(.83f,.12f),new(0,-15),new(0,17));
        var actionText = action.GetComponentInChildren<Text>();
        actionText.fontSize = actionText.resizeTextMaxSize = 11;
        Fit(actionText.rectTransform,new(.10f,.23f),new(.90f,.83f),Vector2.zero,Vector2.zero);
        action.interactable = canFight;
        action.onClick.AddListener(() => StartCoroutine(Fight(entry, ++revision)));
    }

    private IEnumerator BuyArenaAttempt(int requestId)
    {
        buyingAttempt = true;
        buyAttempt.interactable = false;
        confirmAttempt.gameObject.SetActive(false);
        string session = MobileEntry.SessionCookie;
        pendingAttemptPurchase ??= Guid.NewGuid().ToString("N");
        using var request = new UnityWebRequest(Origin + "/api/mobile/arena", "POST");
        request.timeout = 12;
        request.downloadHandler = new DownloadHandlerBuffer();
        request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
            new Challenge { action = "buy_attempt", requestId = pendingAttemptPurchase })));
        request.SetRequestHeader("Content-Type","application/json");
        request.SetRequestHeader("Cookie",session ?? "");
        request.SetRequestHeader("Origin",Origin);
        yield return request.SendWebRequest();
        buyingAttempt = false;
        if (session != MobileEntry.SessionCookie) { pendingAttemptPurchase = null; yield break; }
        if (request.responseCode == 200 || (request.responseCode >= 400 && request.responseCode < 500))
            pendingAttemptPurchase = null;
        if (revision != requestId) yield break;
        if (request.result == UnityWebRequest.Result.Success) OpenArena();
        else
        {
            status.text = Read<Board>(request)?.error ?? "Chưa xác nhận được giao dịch. Thử lại.";
            buyAttempt.interactable = true;
        }
    }

    private IEnumerator ClaimArena(int requestId)
    {
        arenaClaim.interactable = false;
        arenaRefresh.interactable = false;
        string session = MobileEntry.SessionCookie;
        using var request = new UnityWebRequest(Origin + "/api/mobile/arena", "POST");
        request.timeout = 12;
        request.downloadHandler = new DownloadHandlerBuffer();
        request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(
            JsonUtility.ToJson(new Challenge { action = "claim" })));
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Cookie", session ?? "");
        request.SetRequestHeader("Origin", Origin);
        yield return request.SendWebRequest();
        arenaRefresh.interactable = true;
        if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
        Board result = Read<Board>(request);
        bool received = request.result == UnityWebRequest.Result.Success && result != null;
        arenaClaim.interactable = !received;
        if (received) arenaClaim.GetComponentInChildren<Text>().text = "Đã nhận thưởng";
        status.text = received
            ? $"Đã nhận {result.stones} Tụ Linh Thạch · {result.honor} Vinh dự\n+{result.coins:N0} tiền đồng"
            : result?.error ?? "Chưa nhận được thưởng. Hãy tải lại.";
    }

    internal void OpenMineDuel(string opponent, Vector2 point)
    {
        FitRoot();
        transform.SetAsLastSibling();
        MobileUIPanelMotion.SetVisible(panel.gameObject, true);
        StartCoroutine(Fight(new Entry { account = opponent, name = opponent }, ++revision, true, point));
    }

    private IEnumerator Fight(Entry opponent, int requestId, bool practice = false, Vector2? mine = null)
    {
        mineDuel = mine.HasValue;
        sparring = practice;
        arenaMode = true;
        replayBack.GetComponentInChildren<Text>().text = mineDuel ? "Về mỏ" : practice ? "Về BXH" : "Chọn đối thủ";
        list.gameObject.SetActive(false);
        arenaActions.gameObject.SetActive(false);
        arenaBackdrop.gameObject.SetActive(false);
        buyAttempt.gameObject.SetActive(false);
        confirmAttempt.gameObject.SetActive(false);
        personal.gameObject.SetActive(false);
        duelStage.gameObject.SetActive(true);
        duelStage.SetAsLastSibling();
        closeButton.transform.SetAsLastSibling();
        ResetSkillFocus();
        foreach (var damage in damageLabels) damage.gameObject.SetActive(false);
        soloSpeed = 1f;
        playerDemon.enabled = opponentDemon.enabled = false;
        demonReveal[0] = demonReveal[1] = 0;
        for (int i = 0; i < 2; i++)
        {
            if (contactArt[i]) contactArt[i].enabled = false;
            burnPulseUntil[i] = 0;
            persistentBurn[i] = false;
            demonStrikeAt[i] = -10f;
        }
        SetBurn(0, false);
        SetBurn(1, false);
        DefeatAlpha(0,1);
        DefeatAlpha(1,1);
        replayBack.interactable = false;
        opponentName.text = opponent.name;
        var profile = MobileServantArea.CurrentProfile;
        playerName.text = profile?.character?.displayName ?? "Bạn";
        SetFighterArt(playerBody, profile?.sect, profile?.character?.Gender > 0);
        SetFighterArt(opponentBody, opponent.sect, opponent.rank % 2 == 0);
        BindLawRings(playerRings, profile?.character?.realm ?? 0, profile?.character?.wheelStyle ?? 0, profile?.sect);
        BindLawRings(opponentRings, opponent.realm, opponent.wheelStyle, opponent.sect);
        FitBattleArt();
        playerHealth.color = FactionHealthColor(profile?.sect);
        opponentHealth.color = FactionHealthColor(opponent.sect);
        SetVitals(playerHealth, playerShield, 1, 0);
        SetVitals(opponentHealth, opponentShield, 1, 0);
        personal.text = "";
        duelAction.text = "Đang bắt đầu trận đấu…";
        string session = MobileEntry.SessionCookie;
        using var request = new UnityWebRequest(Origin + "/api/mobile/arena", "POST");
        request.timeout = 12;
        request.downloadHandler = new DownloadHandlerBuffer();
        request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(
            JsonUtility.ToJson(new Challenge { opponent = opponent.account, action = mineDuel ? "mine" : practice ? "spar" : "fight", x = mine.GetValueOrDefault().x, y = mine.GetValueOrDefault().y })));
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Cookie", session ?? "");
        request.SetRequestHeader("Origin", Origin);
        yield return request.SendWebRequest();
        if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
        Duel result = Read<Duel>(request);
        if (request.result != UnityWebRequest.Result.Success || result?.hits == null)
        {
            duelAction.text = result?.error ?? "Chưa bắt đầu được trận đấu.";
            replayBack.interactable = true;
            yield break;
        }

        if (practice)
        {
            opponentName.text = result.opponentName;
            if (!string.IsNullOrEmpty(result.opponentSect))
            {
                opponent.sect = result.opponentSect;
                opponentHealth.color = FactionHealthColor(opponent.sect);
            }
            SetFighterArt(opponentBody, opponent.sect, result.opponentAppearance >= 2);
            BindLawRings(opponentRings, result.opponentRealm, result.opponentWheelStyle, opponent.sect);
        }
        SetVitals(playerHealth, playerShield, 1, result.playerShield);
        SetVitals(opponentHealth, opponentShield, 1, result.opponentShield);
        for (int remaining = 3; remaining >= 0; remaining--)
        {
            if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
            string label = remaining == 0 ? "START" : remaining.ToString(Vietnamese);
            string asset = remaining == 0 ? "CountdownStart" : "Countdown" + remaining;
            countdownArt.texture = GameResources.Load<Texture2D>("Mobile/UI/Arena/" + asset);
            countdownArt.enabled = countdownArt.texture != null;
            duelAction.text = countdownArt.enabled ? "" : label;
            yield return new WaitForSecondsRealtime(remaining == 0 ? .65f : .85f);
        }
        countdownArt.enabled = false;
        float lastPlayerShield = result.playerShield, lastOpponentShield = result.opponentShield;
        for (int turn = 0; turn < result.hits.Length; turn++)
        {
            if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
            var strike = result.hits[turn];
            string caster = strike.attacker == 0 ? "Bạn" : result.opponentName;
            string action = strike.action switch {
                "Tử Khí Hoá Đỉnh" => "Tử Khí Hóa Đỉnh",
                "Đan Hoả Phần Thiên" => "Đan Hỏa Phần Thiên",
                "Huyết Thủ Chưởng" => "Huyết Thủ Trấn Áp",
                "Long Tượng Hóa Hải Kinh" => "Long Tượng Hoá Hải Kinh",
                null => "Đánh thường", _ => strike.action
            };
            bool announce = action != "Đánh thường" && action != "Thiêu đốt";
            float direction = strike.attacker == 0 ? -1f : 1f;
            bool Current() => revision == requestId && session == MobileEntry.SessionCookie;
            int loser = result.winner == 0 && strike.opponentHp <= 0 ? 1
                : result.winner == 1 && strike.playerHp <= 0 ? 0 : -1;
            void ApplyImpact()
            {
                if (!Current()) return;
                if (loser != 0) SetVitals(playerHealth, playerShield, strike.playerHp, strike.playerShield);
                if (loser != 1) SetVitals(opponentHealth, opponentShield, strike.opponentHp, strike.opponentShield);
                ShowDamage(1 - strike.attacker, strike.damage, strike.dodged);
                ShowDamage(strike.attacker, strike.burnDamage);
                int victim = 1 - strike.attacker;
                float before = victim == 0 ? lastPlayerShield : lastOpponentShield;
                float after = victim == 0 ? strike.playerShield : strike.opponentShield;
                if (after < before) ShowContact(victim, after <= 0 ? "ShieldBreak" : "ShieldContact", Color.white);
                else if (action == "Đánh thường" && strike.damage > 0)
                    ShowContact(victim, "BladeContact", strike.attacker == 0 ? playerHealth.color : opponentHealth.color);
                lastPlayerShield = strike.playerShield;
                lastOpponentShield = strike.opponentShield;
                demonStrikeAt[strike.attacker] = Time.unscaledTime;
                if (strike.burnDamage > 0) burnPulseUntil[strike.attacker] = Time.unscaledTime + .24f;
                SetBurn(0, strike.playerBurnTurns > 0);
                SetBurn(1, strike.opponentBurnTurns > 0);
            }
            if (announce)
            {
                SetSkillBanner(caster, action);
                skillBanner.gameObject.SetActive(true);
                yield return AnimateSkillFocus(direction, 0, 1, .32f, requestId, session);
                if (!Current()) yield break;
                yield return new WaitForSecondsRealtime(.78f);
                if (!Current()) yield break;
                yield return AnimateSkillFocus(direction, 1, 0, .25f, requestId, session);
                if (!Current()) yield break;
                ResetSkillFocus();
            }
            duelAction.text = caster + " · " + action;
            if (announce)
                yield return PlaySkillArt(action, direction, requestId, session, ApplyImpact);
            else
            {
                yield return new WaitForSecondsRealtime(.15f);
                ApplyImpact();
                yield return new WaitForSecondsRealtime(.20f);
            }
            if (!Current()) yield break;
            if (loser >= 0)
                yield return DefeatFocus(loser, Current);
        }
        if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
        yield return new WaitForSecondsRealtime(.45f);
        if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
        duelAction.text = result.winner == 0 ? (mineDuel ? "Đã chiếm mỏ" : "Chiến thắng") : result.winner == 1 ? "Thất bại" : "Hòa";
        replayBack.interactable = true;
        if (practice) yield break;
        yield return new WaitForSecondsRealtime(2f);
        if (revision == requestId && session == MobileEntry.SessionCookie &&
            duelStage.gameObject.activeInHierarchy && MobileUIPanelMotion.IsVisible(panel.gameObject))
            OpenArena();
    }

    private void SetSkillBanner(string caster, string action)
    {
        string key = action switch
        {
            "Tử Khí Hóa Đỉnh" or "Tử Khí Hoá Đỉnh" => "DingSkillBanner",
            "Long Tượng" or "Long Tượng Hoá Hải Kinh" => "ElephantSkillBanner",
            "Thảo Mộc Giai Binh" => "ThaoMocSkillBanner",
            "Huyết Thủ Trấn Áp" or "Huyết Thủ Chưởng" => "HuyetThuSkillBanner",
            "Huyết Sát Kiếm" or "Huyết Sát Giới" => "BloodSlaughterBanner",
            "Ma Thể" or "Thập Tượng Man Quỷ Thân" => "DemonBodyBanner",
            "Thanh Diễm Hộ Thể" => "ThanhDiemSkillBanner",
            "Đan Hỏa Phần Thiên" or "Đan Hoả Phần Thiên" => "DanHoaSkillBanner",
            "Thanh Phong Quyển Diệp" => "ThanhPhongSkillBanner",
            _ => null
        };
        Sprite banner = null;
        if (key != null && !skillBannerSprites.TryGetValue(key, out banner))
        {
            banner = LoadFrame("Mobile/UI/Skills/Banners/" + key, new Rect(0,0,1,1), 0);
            skillBannerSprites[key] = banner;
        }
        skillBannerArt.sprite = banner ? banner : arenaHeader;
        skillBannerArt.color = skillBannerArt.sprite ? Color.white : Slate;
        skillBannerTitle.enabled = !banner;
        skillBannerTitle.text = banner ? "" : caster + "\n" + action;
    }

    private IEnumerator AnimateSkillFocus(float side, float from, float to, float duration,
        int requestId, string session)
    {
        float offset = duelStage.rect.width;
        Text caster = side < 0 ? playerName : opponentName;
        RawImage casterBody = side < 0 ? playerBody : opponentBody;
        for (float elapsed = 0; ; elapsed += Time.unscaledDeltaTime)
        {
            if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
            float progress = Mathf.Clamp01(elapsed / duration);
            float focus = Mathf.SmoothStep(from, to, progress);
            float bannerSide = to > from ? side : -side;
            skillBanner.anchoredPosition = Vector2.right * (bannerSide * offset * (1 - focus));
            SetFighterFocus(casterBody, focus, 1.30f);
            skillBanner.localScale = Vector3.one * (.84f + .16f * focus);
            caster.rectTransform.localScale = Vector3.one * (1 + .10f * focus);
            caster.color = Color.Lerp(Gold, Color.white, focus);
            if (progress >= 1) yield break;
            yield return null;
        }
    }

    private void ResetSkillFocus()
    {
        skillBanner.gameObject.SetActive(false);
        countdownArt.enabled = false;
        duelBackdrop.anchoredPosition = Vector2.zero;
        duelBackdrop.localScale = Vector3.one;
        playerName.rectTransform.localScale = opponentName.rectTransform.localScale = Vector3.one;
        playerName.color = opponentName.color = Gold;
        playerBody.rectTransform.localScale = opponentBody.rectTransform.localScale = Vector3.one;
        castArt.enabled = false;
        elephantWave.enabled = false;
        ClearSkillCurrents();
    }

    private RawImage CreateFighterArt(string objectName)
    {
        var art = Child(objectName, battleActors).gameObject.AddComponent<RawImage>();
        art.rectTransform.pivot = new Vector2(.5f,0);
        art.raycastTarget = false;
        return art;
    }

    private void BuildLawRings(List<LawLayer> rings, RawImage body)
    {
        RectTransform stage = null;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (root.name != "Mobile Menus UI") continue;
            stage = root.transform.Find("Character/Layout/Portrait stage") as RectTransform;
            if (stage) break;
        }
        var templateBody = stage ? stage.Find("Body") as RectTransform : null;
        if (!templateBody) return;
        Vector2 bodyFeet = templateBody.anchoredPosition
            + Vector2.Scale(Vector2.right*.5f-templateBody.pivot,templateBody.sizeDelta);
        float referenceHeight = templateBody.sizeDelta.y;
        foreach (RectTransform child in stage)
        {
            if (child == templateBody) break;
            const string ringPrefix = "Law Ring ", glowPrefix = "Ring Glow ";
            bool glow = child.name.StartsWith(glowPrefix,StringComparison.Ordinal);
            if (!glow && !child.name.StartsWith(ringPrefix,StringComparison.Ordinal)) continue;
            int style = Array.IndexOf(LawRings,child.name.Substring(glow ? glowPrefix.Length : ringPrefix.Length));
            if (style < 0 || !child.TryGetComponent<RawImage>(out var source)) continue;
            var image = CreateFighterArt(child.name);
            image.rectTransform.pivot = child.pivot;
            image.rectTransform.localRotation = child.localRotation;
            image.transform.SetSiblingIndex(body.transform.GetSiblingIndex());
            image.texture = glow ? source.texture
                : GameResources.Load<Texture2D>("Mobile/Characters/LawRings/LawRing-" + LawRings[style]);
            image.uvRect = glow ? source.uvRect : new Rect(0,0,1,1);
            image.material = glow ? source.material : null;
            image.enabled = false;
            rings.Add(new LawLayer {
                image=image, style=style, glow=glow, restRotation=child.localRotation,
                position=(child.anchoredPosition-bodyFeet)/referenceHeight,
                size=child.sizeDelta/referenceHeight
            });
        }
    }

    private static void BindLawRings(List<LawLayer> rings, int realm, int style, string sect)
    {
        int count = CultivationArtifactSelection.VisibleWheels(realm);
        style = (style%LawRings.Length+LawRings.Length)%LawRings.Length;
        Color glow = sect == "huyetkhe" ? new Color(1,.3f,.25f,.38f)
            : sect == "dankhe" ? new Color(.3f,1,.65f,.38f) : new Color(.3f,.7f,1,.38f);
        foreach (var layer in rings)
        {
            int index = (layer.style-style+LawRings.Length)%LawRings.Length;
            layer.image.enabled = index < count && layer.image.texture != null;
            layer.image.color = layer.glow ? glow : Color.white;
        }
    }

    private static void SetFighterArt(RawImage art, string sect, bool female)
    {
        string group = sect == "huyetkhe" ? "HuyetKhe" : sect == "dankhe" ? "DanKhe" : "LinhKhe";
        string path = "Mobile/Characters/" + group + "/" + group + (female ? "-Female" : "-Male")
            + (group == "LinhKhe" ? "-LuyenKhi" : "");
        art.texture = GameResources.Load<Texture2D>(path);
        art.enabled = art.texture != null;
    }

    private void FitBattleArt()
    {
        bool tablet = tabletArena && duelStage.rect.width / Mathf.Max(1,duelStage.rect.height) >= .69f;
        Texture2D texture = tablet ? tabletArena : phoneArena;
        if (battleArt.texture != texture && texture)
        {
            battleArt.texture = texture;
            battleAspect.aspectRatio = actorAspect.aspectRatio = texture.width / (float)texture.height;
        }
        var left = new Vector2(tablet ? .365f : .32f, .676f);
        var right = new Vector2(tablet ? .644f : .692f, .397f);
        PlaceFighter(playerBody, playerRings, playerName, playerHealth, left, 0);
        PlaceFighter(opponentBody, opponentRings, opponentName, opponentHealth, right, 1.7f);
        PlaceDemon(playerDemon,playerBody,0);
        PlaceDemon(opponentDemon,opponentBody,1);
    }

    private void PlaceDemon(RawImage demon, RawImage body, int index)
    {
        if (!demon.enabled || !demon.texture) return;
        var rect = demon.rectTransform;
        var source = body.rectTransform;
        float height = source.rect.height * 1.65f;
        float rise = demonReveal[index];
        rect.anchorMin = rect.anchorMax = source.anchorMin;
        rect.sizeDelta = new Vector2(height*demon.texture.width/demon.texture.height,height);
        rect.anchoredPosition = source.anchoredPosition + Vector2.up*source.rect.height*Mathf.Lerp(-.48f,.13f,rise);
        float echo = Mathf.Clamp01((Time.unscaledTime - demonStrikeAt[index] - .06f) / .26f);
        rect.anchoredPosition += Vector2.right * (index == 0 ? 1 : -1) * height * .045f * Mathf.Sin(echo * Mathf.PI);
        demon.color = new Color(1f,.65f,.65f,rise*(.48f+Mathf.Sin(soloMotion*2f)*.07f));
    }

    private void PlaceFighter(RawImage body, List<LawLayer> rings, Text name, Image health,
        Vector2 feet, float phase)
    {
        float height = battleActors.rect.height * .115f;
        float width = body.texture ? height * body.texture.width / body.texture.height : height;
        body.rectTransform.anchorMin = body.rectTransform.anchorMax = feet;
        body.rectTransform.sizeDelta = new Vector2(width,height);
        float bob = 4f + Mathf.Sin(soloMotion*2.1f + phase)*3f;
        body.rectTransform.anchoredPosition = Vector2.up*bob + recoil[body==playerBody?0:1];
        foreach (var layer in rings)
        {
            if (!layer.image.enabled) continue;
            var ring = layer.image.rectTransform;
            ring.anchorMin = ring.anchorMax = feet;
            ring.sizeDelta = height * layer.size;
            float speed = (layer.style % 2 == 0 ? 1f : -1f) * (10f + layer.style);
            ring.localRotation = layer.restRotation * Quaternion.Euler(0, 0, soloMotion * speed);
            ring.anchoredPosition = body.rectTransform.anchoredPosition + height * layer.position;
        }
        var track = (RectTransform)health.transform.parent;
        Fit(track, feet, feet, new(-48,height+11), new(48,height+19));
        Fit(name.rectTransform, feet, feet, new(-79,height+20), new(79,height+41));
    }



    private void ClearSkillCurrents(){
        currents.Hide();
        recoil[0]=recoil[1]=Vector2.zero;
    }

    private Vector2 SkillPoint(Vector2 anchor){
        Rect bounds=battleActors.rect;
        return (bounds.min+Vector2.Scale(anchor,bounds.size))/currents.Unit;
    }

    private IEnumerator PlayElephant(Texture2D elephantTexture, float side, int requestId, string session, Action impact)
    {
        const string waveKey = "TidalCrest";
        if (!skillTextures.TryGetValue(waveKey, out var waveTexture))
        {
            waveTexture = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/" + waveKey);
            skillTextures[waveKey] = waveTexture;
        }
        if (!waveTexture) { impact(); yield break; }
        const float launch = 86f/60f;
        const float travelTime = 2f;
        var caster = side < 0 ? playerBody : opponentBody;
        var target = side < 0 ? opponentBody : playerBody;
        var elephantRect = castArt.rectTransform;
        var waveRect = elephantWave.rectTransform;
        float size = Mathf.Min(battleActors.rect.width*.38f, battleActors.rect.height*.23f);
        elephantRect.sizeDelta = Vector2.one*size;
        waveRect.sizeDelta = Vector2.one*(size*320f/330f);
        var direction = new Vector3(side < 0 ? 1f : -1f,1f,1f);
        elephantRect.localScale = waveRect.localScale = direction;
        elephantRect.localRotation = waveRect.localRotation = Quaternion.identity;
        castArt.texture = elephantTexture;
        elephantWave.texture = waveTexture;
        castArt.enabled = true;
        bool landed = false;
        try
        {
            for (float elapsed = 0; elapsed < 4f; elapsed += Time.unscaledDeltaTime)
            {
                if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
                Vector2 origin = caster.rectTransform.anchorMin + Vector2.up*.055f;
                Vector2 destination = target.rectTransform.anchorMin + Vector2.up*.055f;
                elephantRect.anchorMin = elephantRect.anchorMax = origin;
                elephantRect.anchoredPosition = Vector2.zero;
                elephantRect.localScale = Vector3.Scale(direction, SpiritSkillPose.Elephant(elapsed, launch));
                elephantRect.localRotation = Quaternion.Euler(0, 0, direction.x * SpiritSkillPose.Tilt(elapsed, launch));
                castArt.uvRect = SpiritSkillPose.UV(SpiritSkillPose.ElephantFrame(elapsed, launch));
                castArt.color = new Color(1,1,1,Mathf.Clamp01(elapsed/.35f)*Mathf.Clamp01((3.2f-elapsed)/.8f));
                float travel = Mathf.Clamp01((elapsed-launch)/travelTime);
                elephantWave.enabled = elapsed >= launch && elapsed < launch+travelTime;
                waveRect.anchorMin = waveRect.anchorMax = Vector2.LerpUnclamped(origin,destination,travel/.88f);
                waveRect.anchoredPosition = Vector2.zero;
                elephantWave.uvRect = SpiritSkillPose.UV(SpiritSkillPose.WaveFrame(elapsed-launch));
                waveRect.localScale = Vector3.Scale(direction, SpiritSkillPose.Wave(travel));
                elephantWave.color = new Color(1,1,1,Mathf.Clamp01((1-travel)*5f));
                float after=elapsed-launch-travelTime*.88f;
                if(after>=0){
                    currents.Unit=size/3f;
                    var axis=(SkillPoint(destination)-SkillPoint(origin)).normalized;
                    currents.ImpactSpray(SkillPoint(destination),axis,after,new Color(.24f,.8f,1),3.1f);
                    float q=Mathf.Clamp01(after/.52f);
                    recoil[side<0?1:0]=currents.Unit*(1-q)*(1-q)*(axis*(.46f*Mathf.Sin(3*Mathf.PI*q))+Vector2.up*(.18f*Mathf.Sin(8*Mathf.PI*q)));
                }
                if (!landed && travel >= .88f) { landed = true; impact(); }
                yield return null;
            }
            if (!landed) impact();
        }
        finally
        {
            ClearSkillCurrents();
            castArt.enabled = elephantWave.enabled = false;
            elephantRect.localScale = waveRect.localScale = Vector3.one;
        }
    }

    private IEnumerator PlaySkillArt(string action, float side, int requestId, string session, Action impact)
    {
        string key = action switch
        {
            "Thảo Mộc Giai Binh" => "JadeThorn",
            "Tử Khí Hóa Đỉnh" => "TuKhiHoaDinh",
            "Long Tượng" or "Long Tượng Hoá Hải Kinh" or "Long Tượng Hóa Hải Kinh" => "TidalElephant",
            "Ma Thể" or "Thập Tượng Man Quỷ Thân" => "DemonBodyAura",
            "Huyết Sát Kiếm" => "BloodSlaughterSword",
            "Huyết Thủ Trấn Áp" => "Skills/HuyetThuTranAp/HuyetThu",
            "Thanh Diễm Hộ Thể" => "Skills/ThanhDiemHoThe/JadeFlameShield",
            "Đan Hỏa Phần Thiên" => "DanKhe/LoDinh",
            "Thanh Phong Quyển Diệp" => "ThanhPhongLeaf",
            _ => null
        };
        if (key == null) { impact(); yield break; }
        if (!skillTextures.TryGetValue(key,out var texture))
        {
            texture = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/" + key);
            skillTextures[key] = texture;
        }
        if (!texture) { yield return new WaitForSecondsRealtime(.4f); impact(); yield break; }
        if (key == "TidalElephant")
        {
            yield return PlayElephant(texture, side, requestId, session, impact);
            yield break;
        }
        if (key == "DemonBodyAura")
        {
            int index = side < 0 ? 0 : 1;
            var demon = index == 0 ? playerDemon : opponentDemon;
            demon.texture = texture;
            demon.enabled = true;
            for (float elapsed = 0; elapsed < .8f; elapsed += Time.unscaledDeltaTime)
            {
                if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
                demonReveal[index] = Mathf.SmoothStep(0,1,elapsed/.8f);
                yield return null;
            }
            if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
            demonReveal[index] = 1;
            impact();
            yield break;
        }
        castArt.texture = texture;
        castArt.enabled = true;
        bool shield = action == "Ma Thể" || action == "Thanh Diễm Hộ Thể";
        bool thorn = action == "Thảo Mộc Giai Binh";
        bool sword = action == "Huyết Sát Kiếm";
        bool falling = action == "Tử Khí Hóa Đỉnh" || action == "Đan Hỏa Phần Thiên" || action == "Huyết Thủ Trấn Áp";
        float duration = action switch
        {
            "Ma Thể" => .8f, "Thanh Diễm Hộ Thể" => .65f, "Thảo Mộc Giai Binh" => 4f/6f,
            "Huyết Sát Kiếm" => 2.2f, "Huyết Thủ Trấn Áp" => 3f, "Thanh Phong Quyển Diệp" => 2.1f,
            "Đan Hỏa Phần Thiên" => 3.8f, _ => 4f
        };
        float contact = action == "Tử Khí Hóa Đỉnh" ? 1.65f : sword ? 1.5f : duration*.57f;
        if (shield) contact = duration*.82f;
        if (thorn) contact = 2f/6f;
        var rect = castArt.rectTransform;
        Vector2 from = (side < 0 ? playerBody : opponentBody).rectTransform.anchorMin + Vector2.up*.055f;
        Vector2 to = (side < 0 ? opponentBody : playerBody).rectTransform.anchorMin + Vector2.up*.055f;
        Vector2 size = battleActors.rect.size;
        float baseSize = Mathf.Min(size.x*.34f, size.y*.23f);
        float aspect = thorn ? 1f : (float)texture.width/texture.height;
        rect.sizeDelta = new Vector2(baseSize * Mathf.Min(1,aspect),baseSize * Mathf.Min(1,1/aspect));
        currents.Unit=Mathf.Max(1,baseSize/3f);
        Vector2 src=SkillPoint(from), dst=SkillPoint(to);
        Vector2 axis=(dst-src).normalized;
        int victim=side<0?1:0;
        bool landed = false;
        try
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (revision != requestId || session != MobileEntry.SessionCookie) yield break;
                float phase = t/duration;
                float travel = Mathf.Clamp01(t/contact);
                Vector2 position;
                float scale = Mathf.Lerp(.68f,1.15f,Mathf.SmoothStep(0,1,travel));
                rect.localRotation = Quaternion.identity;
                if (falling)
                    position = to + Vector2.up*.27f*(1-travel*travel);
                else if (sword)
                {
                    Vector2 origin = from + Vector2.up*.19f;
                    float strike = Mathf.Clamp01((t-1)/.5f);
                    position = Vector2.Lerp(origin,to,strike*strike);
                    scale = Mathf.Lerp(.25f,1,Mathf.Clamp01(t));
                    Vector2 delta = Vector2.Scale(to-origin,size);
                    rect.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg+90);
                }
                else if (shield) position = from;
                else if (thorn) position = to;
                else position = Vector2.Lerp(from,to,travel) + Vector2.up*Mathf.Sin(travel*Mathf.PI)*.06f;
                float opacity=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.12f))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.79f,1,phase)));
                float age=t-contact;
                if(falling){
                    bool violet=key=="TuKhiHoaDinh", palm=key=="Skills/HuyetThuTranAp/HuyetThu";
                    float release=violet?1.31f:palm?1.08f:.96f;
                    float reveal=Mathf.SmoothStep(0,1,Mathf.InverseLerp(violet?.76f:palm?.4f:.32f,release,t));
                    float drop=Mathf.InverseLerp(release,contact,t);
                    Vector2 high=dst+Vector2.up*(violet?3.65f:palm?3.4f:6.1f);
                    if(palm)high-=axis*.65f;
                    Vector2 current=Vector2.Lerp(high,dst,drop*drop*(violet||palm?drop:1));
                    position=to+new Vector2((current.x-dst.x)*currents.Unit/size.x,(current.y-dst.y)*currents.Unit/size.y);
                    scale=Mathf.Lerp(.32f,1.12f,reveal);
                    opacity=reveal*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,violet?1.4f:.55f,age)));
                    if(age>=0){
                        currents.Blast(dst,age,violet,palm);
                        float q=Mathf.Clamp01(age/.48f);
                        recoil[victim]=Vector2.down*(currents.Unit*.68f*Mathf.Sin(q*Mathf.PI)*(1-q));
                    }else if(violet){
                        if(t<release)currents.GatherViolet(high,t/release);else currents.Hide();
                    }else if(palm){
                        if(t<release)currents.DrawPalm(current,Mathf.Clamp01(t/1.05f));
                        else currents.PalmTrail(high,dst,drop);
                    }else{
                        Vector2 tail=t<release?current-Vector2.up*1.75f:current+Vector2.up*(.25f+2.7f*drop*drop);
                        currents.Flow(tail,current,t,t<release?Mathf.Lerp(1.85f,.48f,reveal):.48f,true,Mathf.Clamp01(t/.18f),t<release);
                    }
                }else if(key=="ThanhPhongLeaf"){
                    Vector2 tip=age<=0?Vector2.Lerp(src,dst,travel):dst+axis*(age*5);
                    position=from+new Vector2((tip.x-src.x)*currents.Unit/size.x,(tip.y-src.y)*currents.Unit/size.y);
                    currents.Flow(tip-axis*Mathf.Min((tip-src).magnitude,3.5f),tip,t,.52f,false,Mathf.Clamp01(t/.17f)*Mathf.Clamp01((duration-t)/.42f));
                    scale=.36f;rect.localRotation=Quaternion.Euler(0,0,t*240*side);
                    float q=Mathf.Clamp01(age/.55f);
                    recoil[victim]=currents.Unit*(1-q)*Mathf.Sin(q*Mathf.PI)*(axis*.55f+Vector2.up*(.12f*Mathf.Sin(q*8*Mathf.PI)));
                }else if((thorn||sword)&&age>=0){
                    currents.ImpactSpray(dst,thorn?Vector2.up:axis,age,thorn?new Color(.48f,1,.34f):new Color(1,.08f,.24f),thorn?1.9f:2.45f);
                }
                rect.anchorMin = rect.anchorMax = position;
                rect.localScale = thorn ? Vector3.one : Vector3.one * scale;
                castArt.color = new Color(1,1,1,opacity);
                castArt.uvRect = thorn ? SpiritSkillPose.UV(SpiritSkillPose.ThornFrame(t,contact)) : new Rect(0,0,1,1);
                if (!landed && t >= contact) { landed = true; impact(); }
                yield return null;
            }
            if (!landed) impact();
        }
        finally
        {
            ClearSkillCurrents();
            castArt.enabled = false;
            rect.localRotation = Quaternion.identity;
        }
    }

    private void ShowDamage(int side, long damage, bool dodged = false)
    {
        if ((!dodged && damage <= 0) || side < 0 || side >= damageLabels.Length) return;
        var label = damageLabels[side];
        label.text = dodged ? "Né" : "−" + damage.ToString("N0", Vietnamese);
        label.transform.SetAsLastSibling();
        damageTimes[side] = 0f;
        label.gameObject.SetActive(true);
        PlaceDamageLabel(side,0f);
    }

    private void AnimateDamageLabels()
    {
        for (int side = 0; side < damageLabels.Length; side++)
        {
            var label = damageLabels[side];
            if (!label.gameObject.activeSelf) continue;
            damageTimes[side] += Time.unscaledDeltaTime * soloSpeed;
            float progress = Mathf.Clamp01(damageTimes[side]/.72f);
            if (progress >= 1f) label.gameObject.SetActive(false);
            else PlaceDamageLabel(side,progress);
        }
    }

    private void PlaceDamageLabel(int side, float progress)
    {
        var body = (side == 0 ? playerBody : opponentBody).rectTransform;
        var label = damageLabels[side];
        float y = body.anchoredPosition.y + body.rect.height*.62f + progress*30f;
        Fit(label.rectTransform,body.anchorMin,body.anchorMin,new(-94,y),new(94,y+32));
        label.color = new Color(1f,.43f,.32f,1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1f,progress)));
    }

    private void ShowContact(int side, string key, Color tint)
    {
        var body = side == 0 ? playerBody : opponentBody;
        var art = contactArt[side];
        if (!art)
        {
            art = contactArt[side] = Child("Dấu trúng đòn", body.transform).gameObject.AddComponent<RawImage>();
            Fit(art.rectTransform, new(-.12f,-.08f), new(1.12f,1.08f), Vector2.zero, Vector2.zero);
            art.raycastTarget = false;
        }
        if (!skillTextures.TryGetValue(key, out var texture))
            skillTextures[key] = texture = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/" + key);
        art.texture = texture;
        art.color = Color.Lerp(tint, Color.white, .35f);
        art.uvRect = side == 1 ? new Rect(0,0,1,1) : new Rect(1,0,-1,1);
        art.enabled = texture;
        contactStart[side] = Time.unscaledTime;
    }

    private void AnimateContacts()
    {
        for (int i = 0; i < 2; i++)
        {
            var art = contactArt[i];
            if (art && art.enabled)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - contactStart[i]) / .22f);
                art.canvasRenderer.SetAlpha(1 - t * t);
                art.rectTransform.localScale = Vector3.one * Mathf.Lerp(.78f, 1.12f, t);
                art.enabled = t < 1;
            }
            if (burnPulseUntil[i] <= 0 || !burnMaterials[i]) continue;
            float pulse = Mathf.Clamp01((burnPulseUntil[i] - Time.unscaledTime) / .24f);
            burnMaterials[i].SetFloat("_TongueHeight", .045f + .10f * pulse);
            burnMaterials[i].SetFloat("_RimWidth", .012f + .019f * pulse);
            if (pulse <= 0)
            {
                burnPulseUntil[i] = 0;
                SetBurn(i, persistentBurn[i]);
            }
        }
    }

    private void SetBurn(int side, bool burning)
    {
        persistentBurn[side] = burning;
        var overlay = burnOverlays[side];
        if (!burning && Time.unscaledTime >= burnPulseUntil[side])
        {
            if (overlay) overlay.enabled = false;
            return;
        }
        var body = side == 0 ? playerBody : opponentBody;
        if (!body.texture) return;
        if (!overlay)
        {
            var shader = GameResources.Load<Shader>("Mobile/UI/Expedition/FX/HuntDanHoaFire");
            if (!shader || !shader.isSupported) return;
            var material = burnMaterials[side] = new Material(shader);
            material.SetFloat("_RimWidth", .012f);
            material.SetFloat("_TongueHeight", .045f);
            overlay = burnOverlays[side] = Child("Đan Hỏa", body.transform).gameObject.AddComponent<RawImage>();
            Fit(overlay.rectTransform, new(-.25f, -.25f), new(1.25f, 1.25f), Vector2.zero, Vector2.zero);
            overlay.material = material;
            overlay.raycastTarget = false;
        }
        if (!overlay.enabled || overlay.texture != body.texture)
        {
            overlay.texture = body.texture;
            burnMaterials[side].SetTexture("_ShapeTex", body.texture);
        }
        overlay.enabled = true;
    }

    private void DefeatAlpha(int side, float alpha)
    {
        (side == 0 ? playerBody : opponentBody).canvasRenderer.SetAlpha(alpha);
        if (burnOverlays[side]) burnOverlays[side].canvasRenderer.SetAlpha(alpha);
        foreach (var ring in side == 0 ? playerRings : opponentRings) ring.image.canvasRenderer.SetAlpha(alpha);
        (side == 0 ? playerDemon : opponentDemon).canvasRenderer.SetAlpha(alpha);
        (side == 0 ? playerName : opponentName).canvasRenderer.SetAlpha(alpha);
        var health = side == 0 ? playerHealth : opponentHealth;
        health.canvasRenderer.SetAlpha(alpha);
        (side == 0 ? playerShield : opponentShield).canvasRenderer.SetAlpha(alpha);
        health.transform.parent.GetComponent<Image>().canvasRenderer.SetAlpha(alpha);
    }

    private void SetFighterFocus(RawImage body, float focus, float zoom)
    {
        var rect = body.rectTransform;
        var center = rect.TransformPoint(rect.rect.center);
        Vector2 point = duelBackdrop.InverseTransformPoint(center);
        float scale = Mathf.Lerp(1, zoom, focus);
        var view = (RectTransform)duelBackdrop.parent;
        Vector2 plate = battleArt.rectTransform.rect.size;
        Vector2 viewport = view.rect.size;
        Vector2 homeVisible = Vector2.Min(plate, viewport);
        Vector2 travel = Vector2.Max(Vector2.zero, (plate * scale - homeVisible) * .5f);
        Vector2 desired = -point * (scale * focus);
        duelBackdrop.localScale = Vector3.one * scale;
        duelBackdrop.anchoredPosition = new Vector2(
            Mathf.Clamp(desired.x, -travel.x, travel.x),
            Mathf.Clamp(desired.y, -travel.y, travel.y));
    }

    private IEnumerator DefeatFocus(int loser, Func<bool> current)
    {
        var body = loser == 0 ? playerBody : opponentBody;
        void Camera(float focus) => SetFighterFocus(body, focus, 1.55f);
        try
        {
            for (float t = 0; t < .28f; t += Time.unscaledDeltaTime)
            {
                if (!current()) yield break;
                Camera(Mathf.SmoothStep(0,1,t/.28f));
                yield return null;
            }
            Camera(1);
            soloSpeed = .2f;
            for (float t = 0; t < .8f; t += Time.unscaledDeltaTime)
            {
                if (!current()) yield break;
                yield return null;
            }
            if (!current()) yield break;
            soloSpeed = 1f;
            SetVitals(loser == 0 ? playerHealth : opponentHealth, loser == 0 ? playerShield : opponentShield, 0, 0);
            for (float t = 0; t < .7f; t += Time.unscaledDeltaTime)
            {
                if (!current()) yield break;
                DefeatAlpha(loser,1-t/.7f);
                Camera(1-Mathf.SmoothStep(0,1,t/.7f));
                yield return null;
            }
            DefeatAlpha(loser,0);
            (loser == 0 ? playerDemon : opponentDemon).enabled = false;
        }
        finally
        {
            if (current()) { soloSpeed = 1f; Camera(0); }
        }
    }

    private static Color FactionHealthColor(string sect) => sect switch
    {
        "huyetkhe" => new Color(.96f,.27f,.30f),
        "dankhe" => new Color(.25f,.89f,.57f),
        _ => new Color(.22f,.70f,1f)
    };

    private static Image ShieldBar(Transform parent)
    {
        var strip = Child("Giáp ảo",parent);
        Fit(strip,Vector2.zero,Vector2.up,Vector2.zero,Vector2.zero);
        var image = strip.gameObject.AddComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;
        return image;
    }

    private static void SetVitals(Image health, Image shield, float hp, float barrier)
    {
        hp = Mathf.Clamp01(hp);
        barrier = hp > 0 ? Mathf.Max(0, barrier) : 0;
        float capacity = Mathf.Max(1, hp+barrier);
        float healthEnd = hp/capacity;
        Fit(health.rectTransform, Vector2.zero, new Vector2(healthEnd,1), Vector2.zero, Vector2.zero);
        Fit(shield.rectTransform, new Vector2(healthEnd,0), new Vector2((hp+barrier)/capacity,1),
            Vector2.zero, Vector2.zero);
        shield.enabled = barrier > 0;
    }

    private void Select(int category)
    {
        selected = category;
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].targetGraphic.color = tabSprites[i]
                ? (i == selected ? Color.white : new Color(.83f, .83f, .83f))
                : (i == selected ? Jade : Slate);
        ClearRows();
        personal.text = "";
        status.text = "Đang tải bảng xếp hạng…";
        StartCoroutine(Load(category, ++revision));
    }

    private IEnumerator Load(int category, int requestId)
    {
        string session = MobileEntry.SessionCookie;
        string kind = Kinds[category];
        using var request = UnityWebRequest.Get(Origin + (kind == "donations" ? "/api/donations/month" : "/api/rankings?kind=" + kind + "&limit=20"));
        request.timeout = 12;
        request.SetRequestHeader("Cookie", session ?? "");
        yield return request.SendWebRequest();
        if (revision != requestId || session != MobileEntry.SessionCookie) yield break;

        Board board = Read<Board>(request);
        if (request.result != UnityWebRequest.Result.Success || board == null)
        {
            status.text = board?.error ?? "Chưa tải được BXH. Bấm lại danh mục để thử lại.";
            yield break;
        }

        bool donation = kind == "donations";
        bool power = category <= 3;
        Entry[] entries = donation ? (board.top == null ? Array.Empty<Entry>() : new[] { board.top })
            : board.entries ?? Array.Empty<Entry>();
        status.text = entries.Length == 0 ? "Chưa có tu sĩ trong hạng mục này."
            : donation ? "Donate tháng " + board.month : board.note;
        for (int i = 0; i < entries.Length; i++)
            AddRow(entries[i], i, power, donation);
        SizeRows(donation && board.rewards != null ? AddDonationRewards(board.rewards, entries.Length) : entries.Length);
        list.verticalNormalizedPosition = 1;
        personal.text = board.me != null && board.me.rank > 0
            ? $"Hạng của bạn   #{board.me.rank}   ·   {Score(board.me, power, donation)}"
            : "Vị trí của bạn · Chưa xếp hạng";
    }

    private void ClearRows()
    {
        firstPlace = null;
        firstPlaceGlow = null;
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0);
    }

    private int AddDonationRewards(DonationReward[] rewards, int index)
    {
        var heading = Child("Quà hạng 1", content);
        PlaceRow(heading, index++);
        Fit(Label("Tiêu đề", heading, "Phần thưởng hạng 1 donate", 18, TextAnchor.MiddleCenter).rectTransform,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        foreach (var reward in rewards)
        {
            var row = Child(reward.name, content);
            PlaceRow(row, index++);
            row.gameObject.AddComponent<Image>().color = Slate;
            var definition = MobileItemDefinition.Find(reward.id);
            var icon = Child("Vật phẩm", row).gameObject.AddComponent<Image>();
            icon.sprite = definition ? definition.sprite : null;
            if (!icon.sprite && !string.IsNullOrEmpty(reward.resource))
            {
                icon.sprite = Resources.Load<Sprite>(reward.resource);
                if (!icon.sprite)
                {
                    var sprites = Resources.LoadAll<Sprite>(reward.resource);
                    if (sprites.Length > 0) icon.sprite = sprites[0];
                }
            }
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            Fit(icon.rectTransform, Vector2.zero, Vector2.up, new Vector2(8, 2), new Vector2(46, -2));
            bool invitation = reward.id == "tongQuanUyenInvite";
            var caption = Label("Phần thưởng", row, reward.name + "  ×" + reward.quantity, 15, TextAnchor.MiddleLeft);
            Fit(caption.rectTransform, Vector2.zero, Vector2.one, new Vector2(52, 0), new Vector2(invitation ? -60 : -5, 0));
            if (invitation)
            {
                var view = ButtonAt("Xem", row, Jade);
                Fit((RectTransform)view.transform, Vector2.right, Vector2.one, new Vector2(-58, 4), new Vector2(-4, -4));
                view.onClick.AddListener(ShowInvitePortrait);
                row.gameObject.AddComponent<Button>().onClick.AddListener(ShowInvitePortrait);
            }
        }
        return index;
    }

    private void ShowInvitePortrait()
    {
        var overlay = Child("Thiệp mời Tống Quân Uyển", panel);
        Fit(overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        overlay.gameObject.AddComponent<Image>().color = new Color(.025f, .055f, .09f, .97f);
        var portrait = Child("Môn khách", overlay).gameObject.AddComponent<RawImage>();
        var area = Child("Khung xem", overlay);
        Fit(area, new Vector2(.10f, .12f), new Vector2(.90f, .92f), Vector2.zero, Vector2.zero);
        portrait.transform.SetParent(area, false);
        portrait.gameObject.AddComponent<RetainerPrefabPreview>().Show(
            Resources.Load<GameObject>("MonKhach/Prefabs/TongQuanUyen/TongQuanUyenIdle"), portrait);
        var close = ButtonAt("Đóng", overlay, Jade);
        Fit((RectTransform)close.transform, new Vector2(.3f, 0), new Vector2(.7f, 0), new Vector2(0, 10), new Vector2(0, 50));
        close.onClick.AddListener(() => Destroy(overlay.gameObject));
    }

    private void AddRow(Entry entry, int index, bool power, bool donation, bool challenge = false)
    {
        var row = Child("Hạng " + entry.rank, content);
        PlaceRow(row, index);
        var rowImage = row.gameObject.AddComponent<Image>();
        if (rowSprite) ApplyFrame(rowImage, rowSprite, index == 0 ? Color.white : new Color(.69f, .79f, .8f));
        else rowImage.color = index == 0 ? Jade : Slate;
        if (!challenge && entry.rank == 1)
        {
            firstPlace = rowImage;
            firstPlaceGlow = row.gameObject.AddComponent<Outline>();
            firstPlaceGlow.effectDistance = new Vector2(2, 2);
        }
        var rank = Label("Hạng", row, (challenge ? index + 1 : entry.rank).ToString(), 20, TextAnchor.MiddleCenter);
        rank.color = entry.rank switch { 2 => new Color(.83f, .9f, .95f), 3 => new Color(.91f, .61f, .43f), _ => Gold };
        Fit(rank.rectTransform, Vector2.zero, Vector2.up, new(3, 0), new(42, 0));
        RawImage avatar = null;
        float nameInset = 47;
        if (!challenge)
        {
            avatar = Child("Avatar", row).gameObject.AddComponent<RawImage>();
            Fit(avatar.rectTransform, new(0, .5f), new(0, .5f), new(47, -20), new(87, 20));
            avatar.raycastTarget = false;
            avatar.enabled = false;
            string author = entry.name?.Trim();
            var initial = Label("Chữ cái đầu", avatar.transform, string.IsNullOrEmpty(author) ? "?" :
                StringInfo.GetNextTextElement(author).ToUpperInvariant(), 19, TextAnchor.MiddleCenter);
            Fit(initial.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var art = MobileChatPreview.GetPortrait(MobileChatPreview.SharedPortraits, entry.sect,
                entry.appearance >= 2, entry.equippedOutfit);
            avatar.texture = art.texture;
            avatar.material = art.material;
            avatar.enabled = art.material != null;
            initial.enabled = !avatar.enabled;
            nameInset = 93;
        }
        var name = Label("Tu sĩ", row, entry.name, 18, TextAnchor.MiddleLeft);
        Fit(name.rectTransform, new(0, .45f), new(.61f, 1), new(nameInset, 0), new(-3, -3));
        var detail = Label("Tông môn", row, SectName(entry.sect) + (string.IsNullOrEmpty(entry.detail) ? "" : " · " + entry.detail), 13, TextAnchor.MiddleLeft);
        detail.color = new Color(.63f, .81f, .8f);
        Fit(detail.rectTransform, Vector2.zero, new(.66f, .48f), new(nameInset, 3), new(-3, 0));
        var value = Label("Điểm", row, Score(entry, power, donation), 18, TextAnchor.MiddleRight);
        string own = MobileServantArea.CurrentProfile?.character?.userId;
        bool canSpar = !challenge && !string.IsNullOrEmpty(entry.account)
            && !string.Equals(own,entry.account,StringComparison.OrdinalIgnoreCase);
        Fit(value.rectTransform, new(.57f, challenge ? .56f : 0), Vector2.one, Vector2.zero,
            new Vector2(canSpar ? -43 : -8,0));
        if (canSpar)
        {
            var spar = ButtonAt(sparIcon ? "" : "⚔",row,Slate);
            var rect = (RectTransform)spar.transform;
            Fit(rect,new(1,.5f),new(1,.5f),new(-39,-16),new(-7,16));
            if (sparIcon)
            {
                spar.targetGraphic.color = Color.clear;
                var icon = Child("Kiếm Luận bàn",rect).gameObject.AddComponent<RawImage>();
                Fit(icon.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
                icon.texture = sparIcon;
                icon.raycastTarget = false;
            }
            spar.onClick.AddListener(() => StartCoroutine(Fight(entry, ++revision, true)));
        }
        if (challenge)
        {
            var action = ButtonAt("Thách đấu", row, Jade);
            Fit((RectTransform)action.transform, new(.69f, 0), new(1, .56f), new(0, 4), new(-6, 0));
            action.onClick.AddListener(() => StartCoroutine(Fight(entry, ++revision)));
        }
    }

    private void PlaceRow(RectTransform row, int index) =>
        Fit(row, new(0, 1), Vector2.one, new(2, -(index + 1) * rowPitch + 3), new(-2, -index * rowPitch - 2));

    private void SizeRows(int count) =>
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, count * rowPitch);

    private static T Read<T>(UnityWebRequest request) where T : class
    {
        try { return JsonUtility.FromJson<T>(request.downloadHandler.text); }
        catch (ArgumentException) { return null; }
    }

    private static string SectName(string sect) => sect switch
    {
        "linhkhe" => "Linh Khê", "huyetkhe" => "Huyết Khê", "dankhe" => "Đan Khê", _ => ""
    };

    private static string Score(Entry entry, bool power, bool donation) => donation
        ? entry.coins.ToString("N0", Vietnamese) + " tiền đồng"
        : entry.value.ToString(power ? "N0" : "#,0.##", Vietnamese) + (power ? "" : "%");

    private void OnDestroy()
    {
        if (frameSprite) Destroy(frameSprite);
        foreach (var sprite in tabSprites) if (sprite) Destroy(sprite);
        if (closeSprite) Destroy(closeSprite);
        if (headingSprite) Destroy(headingSprite);
        if (arenaHeader) Destroy(arenaHeader);
        foreach (var banner in skillBannerSprites.Values) if (banner) Destroy(banner);
        if (arenaCard) Destroy(arenaCard);
        if (arenaBackground) Destroy(arenaBackground);
        foreach (var sprite in rewardSprites) if (sprite) Destroy(sprite);
        if (buyAttemptArt) Destroy(buyAttemptArt);
        if (arenaChallenge) Destroy(arenaChallenge);
        if (arenaRefreshArt) Destroy(arenaRefreshArt);
        if (rowSprite) Destroy(rowSprite);
        foreach (var material in burnMaterials) if (material) Destroy(material);
        MobileChatPreview.ReleasePortraits();
    }

    private static Sprite LoadFrame(string path, Rect uv, float borderRatio)
    {
        var texture = GameResources.Load<Texture2D>(path);
        if (!texture) return null;
        var rect = new Rect(uv.x * texture.width, uv.y * texture.height, uv.width * texture.width, uv.height * texture.height);
        float border = Mathf.Min(rect.width, rect.height) * borderRatio;
        return Sprite.Create(texture, rect, Vector2.one * .5f, Mathf.Max(100, border * 10), 0,
            SpriteMeshType.FullRect, Vector4.one * border);
    }

    private static void ApplyFrame(Image image, Sprite sprite, Color color)
    {
        image.sprite = sprite;
        image.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
    }

    private static RectTransform Child(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        child.SetParent(parent, false);
        return child;
    }

    private Text Label(string name, Transform parent, string value, int size, TextAnchor align)
    {
        var text = Child(name, parent).gameObject.AddComponent<MobileSharpText>();
        text.font = font;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Min(10, size);
        text.resizeTextMaxSize = size;
        text.supportRichText = false;
        text.color = Gold;
        text.text = value;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }

    private Button ButtonAt(string caption, Transform parent, Color color)
    {
        var rect = Child(caption, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        rect.gameObject.AddComponent<MobileUIFeedback>();
        Fit(Label("Nhãn", rect, caption, 15, TextAnchor.MiddleCenter).rectTransform,
            Vector2.zero, Vector2.one, Vector2.one * 2, -Vector2.one * 2);
        return button;
    }

    private static void Fit(RectTransform rect, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = low;
        rect.offsetMax = high;
    }
}
