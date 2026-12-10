using System;

using System.Collections.Generic;

using System.Collections;

using System.IO;

using UnityEngine;

using UnityEngine.UI;

using TMPro;

using UnityEngine.Rendering;

using UnityEngine.Video;



public sealed class CultivationWorld : MonoBehaviour

{

    private const int Rows = 5;

    private const float ColumnSpacing = 2.65f;

    private const int InnerRows = 4;

    private const float InnerColumnSpacing = 3.35f;

    private const float DefaultZoom = 8f;



    private sealed class View

    {

        public DiscipleState state;

        public Transform root;

        public SpriteRenderer body;

        public SpriteRenderer wings;

        public int visibleWing;

        public bool homeAssigned;

        public bool innerRegion;

        public Vector3 promotionOrigin;

        public float promotionUntil;

        public SpriteRenderer[] boostMotes;

        public LineRenderer[] boostTails;

        public readonly SpriteRenderer[] mounts = new SpriteRenderer[4];

        public readonly SpriteRenderer[,] mountStars = new SpriteRenderer[4, 5];

        public int visibleMount;

        public int pendingMountVideos;

        public SpriteRenderer cave;

        public Text label;

        public TextMeshProUGUI nameText;

        public RawImage beeName;

        public RectTransform nameplate;

        public int visibleOutfit=-1;

        public RawImage masterTitle;

        public Image[] masterLights;

        public int[] masterLightningCycles;

        public float masterBurstAt,masterBurstNext,masterBurstAngle;

        public int masterBurstCount;

        public float masterTitleAt;

        public CanvasGroup nameplateGroup;

        public Image duelHealthFill;

        public Text commentText;

        public Queue<string> comments;

        public float commentTimeLeft;

        public bool commentWasVisible;

        public Transform cultivationEffect;

        public ParticleSystemRenderer[] cultivationRenderers;

        public SpriteRenderer cultivationGround;

        public SpriteRenderer alchemyCauldron;

        public Vector3 home;

        public float phase;

        public float effectAt = -100;

        public bool majorEffect;

        public string cachedLabel;

        public bool combatPresentation;

        public int visibleRealm = -1;

        public int visibleAppearance = -1;

        public CultivationAdornment adornment;

        public SortingGroup duelLayer;

        public float duelOpacity = 1;

        public int pendingAscensions;

        public int shownRealm;

        public int shownStage;

        public int Realm => pendingAscensions == 0 || combatPresentation ? state.realm : shownRealm;

        public string Rank => pendingAscensions == 0 || combatPresentation ? state.Rank : DiscipleState.RankFor(shownRealm, shownStage);

    }



    private sealed class PooledFx

    {

        public GameObject prefab;

        public GameObject instance;

        public ParticleSystem[] particles;

        public ParticleSystemRenderer[] renderers;

        public SortingGroup foreground;

        public float returnAt;

    }



    private const int RetainedFxPerPrefab = 24;

    private readonly Dictionary<GameObject, Stack<PooledFx>> idleFx =

        new Dictionary<GameObject, Stack<PooledFx>>();

    private readonly List<PooledFx> activeFx = new List<PooledFx>();

    private Transform fxPoolRoot;



    private sealed class FocusRequest

    {

        public View view;

        public bool major;

        public bool special;

        public int giftMilestone;

        public bool wingGift;

        public int mountVideo;

        public bool appointment;

        public bool joined;

        public bool ascensionAnnounced;

        public bool SkipCamera => major && view.state.IsSimulation && realm < DiscipleState.NascentSoulRealm;

        public int realm;

        public int stage;

        public View opponent;

        public bool challengerWins;

        public bool externalDuelStarted;

        public CultivationReward contest;

        public Action resolveDuel;

        public Action onStart;

        public bool duelVideoPlayed;

        public bool duelWarningPlayed;

    }



    private readonly Dictionary<string, View> byId = new Dictionary<string, View>(StringComparer.OrdinalIgnoreCase);

    private readonly List<View> views = new List<View>();

    private readonly Queue<FocusRequest> focusQueue = new Queue<FocusRequest>();

    private readonly Queue<FocusRequest> joinFocusQueue = new Queue<FocusRequest>();

    public event Action<DiscipleState, int, int> Ascended;

    private readonly SpriteRenderer[] backgroundTiles = new SpriteRenderer[3];

    private Camera sceneCamera;

    private CultivationSiege siege;

    private float siegeCameraAt;

    private Vector3 siegeCameraFrom;

    private float siegeCameraZoom;

    public event Action<DiscipleState> BossDefeated;

    public event Action<DiscipleState> UltimateStarted;

    public event Action<int> MountRevealed;

    private Canvas canvas;

    private Font font;

    private GameObject breakthroughFx;

    private GameObject breakthroughOrbitalFx;

    private AudioClip breakthroughSound;

    private const int MaxBreakthroughVoices = 4;

    private readonly List<AudioSource> breakthroughAudioPool = new List<AudioSource>(MaxBreakthroughVoices);

    private GameObject cultivationFx;

    public bool ElixirCultivation { get; set; }

    private bool bloodSect;

    private Material material;

    private Sprite[] portraits;

    private Sprite[,] realmPortraits;

    private Sprite caveSprite;

    private Transform sectSign;

    private Text focusLabel;

    private float innerStart;

    private float worldMin = -1.8f;

    private float worldMax = 9f;

    private float leftmostDisciple;

    private float rightmostDisciple;

    private float panDirection = 1;

    private float tileWidth;

    private float tileScale;

    private bool started;

    private FocusRequest activeFocus;

    private const float DuelWarningDuration = 2.4f;

    private const float FirstStrike = .9f;

    private const float StrikeInterval = .72f;

    private const int ExchangeCount = 8;

    private const float FinalExchangeAt = FirstStrike + StrikeInterval * ExchangeCount;

    private const float ClashAt = FinalExchangeAt + 1.15f;

    private Image duelWarningBanner;

    private AudioSource duelWarningAudio;

    private const float DuelDuration = ClashAt + 1.65f;

    private readonly LineRenderer[,] duelTrails = new LineRenderer[2, 3];

    private LineRenderer duelShockwave;

    private SpriteRenderer duelFrame;

    private SpriteRenderer duelBackdrop;

    private Sprite duelPanelSprite;

    private Sprite cultivationGroundSprite;

    private Texture2D cultivationGroundTexture;

    public bool IsFocusing => activeFocus != null || focusQueue.Count > 0 || joinFocusQueue.Count > 0;

    private float focusAt;

    private bool showingCinematic;

    private VideoPlayer breakthroughVideoPlayer;

    private RawImage breakthroughVideoImage;

    private Vector3 focusFrom;

    private float focusFromZoom;



    public void Initialize(Camera camera, Canvas targetCanvas, Font uiFont, Material spriteMaterial,

        Sprite[] characterSprites, Sprite cave, Transform sign, GameObject breakthroughPrefab, GameObject cultivationPrefab, GameObject orbitalPrefab, AudioClip breakthroughClip, Sprite background, bool useBloodTheme)

    {

        sceneCamera = camera;

        breakthroughFx = breakthroughPrefab;

        cultivationFx = cultivationPrefab;

        bloodSect = useBloodTheme;

        InitializeAmbient(useBloodTheme, spriteMaterial);

        breakthroughOrbitalFx = orbitalPrefab;

        breakthroughSound = breakthroughClip;

        canvas = targetCanvas;

        font = uiFont;

        material = spriteMaterial;

        siege = gameObject.AddComponent<CultivationSiege>();

        siege.ElixirTheme = ElixirCultivation;

        siege.Initialize(material, bloodSect);

        siege.BossDefeated += state => BossDefeated?.Invoke(state);

        siege.UltimateStarted += state => UltimateStarted?.Invoke(state);

        portraits = characterSprites;

        CultivationArtifacts.Load();

        realmPortraits = new Sprite[portraits.Length, CultivationAppearances.RealmFiles.Length];

        for (int appearance = 0; appearance < portraits.Length; appearance++)

        {

            realmPortraits[appearance, 0] = portraits[appearance];

            for (int realm = 1; realm < CultivationAppearances.RealmFiles.Length; realm++)

                realmPortraits[appearance, realm] = MobileDownloadArt.Load<Sprite>(

                    ElixirCultivation ? CultivationAppearances.DanKhePath(appearance, realm) :

                    CultivationAppearances.ResourcePath(appearance, realm, bloodSect)) ?? portraits[appearance];

        }

        caveSprite = cave;

        sectSign = sign;

        Sprite sky = background != null ? background : MobileDownloadArt.Load<Sprite>("Shared/Cultivation/LinhKhe-VanHai");

        for (int i = 0; i < backgroundTiles.Length; i++)

        {

            var renderer = new GameObject("Cloud realm panorama " + i, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

            renderer.transform.SetParent(transform, false);

            renderer.sprite = sky;

            renderer.sharedMaterial = material;

            renderer.sortingOrder = -1000;

            backgroundTiles[i] = renderer;

        }

        if (sky != null)

        {

            tileScale = 22f / sky.bounds.size.y;

            tileWidth = sky.bounds.size.x * tileScale;

            foreach (SpriteRenderer tile in backgroundTiles) tile.transform.localScale = Vector3.one * tileScale;

        }

        focusLabel = Label("Major breakthrough", 26, new Vector2(690, 82));

        focusLabel.color = new Color32(255, 232, 169, 255);

        Outline focusOutline = focusLabel.gameObject.AddComponent<Outline>();

        focusOutline.effectColor = new Color32(8, 13, 22, 255);

        focusOutline.effectDistance = new Vector2(2, -2);

        focusLabel.rectTransform.anchorMin = focusLabel.rectTransform.anchorMax = new Vector2(.5f, .78f);

        focusLabel.rectTransform.anchoredPosition = Vector2.zero;

        focusLabel.gameObject.SetActive(false);

    }



    public bool TryRemoveDisciple(string id)

    {

        if (!byId.TryGetValue(id, out View view)) return true;

        if (activeFocus != null && (activeFocus.view == view || activeFocus.opponent == view))

            return false;

        RemoveFocusRequests(focusQueue, view);

        RemoveFocusRequests(joinFocusQueue, view);

        foreach (PooledFx effect in activeFx)

            if (effect.instance.transform.IsChildOf(view.root))

            {

                effect.instance.transform.SetParent(fxPoolRoot, false);

                effect.instance.SetActive(false);

                effect.returnAt = Time.time;

            }

        views.Remove(view);

        byId.Remove(id);

        if (view.cultivationEffect != null) Destroy(view.cultivationEffect.gameObject);

        if (view.cultivationGround != null) Destroy(view.cultivationGround.gameObject);

        Destroy(view.label.gameObject);

        Destroy(view.cave.gameObject);

        Destroy(view.root.gameObject);

        return true;

    }



    private static void RemoveFocusRequests(Queue<FocusRequest> queue, View view)

    {

        int count = queue.Count;

        for (int i = 0; i < count; i++)

        {

            FocusRequest request = queue.Dequeue();

            if (request.view != view && request.opponent != view) queue.Enqueue(request);

            else if (request.major && request.view != view) request.view.pendingAscensions--;

        }

    }



    private static bool InnerRegion(DiscipleState state)

    {

        return state.innerSect || state.position != SectPosition.Disciple;

    }



    public void Synchronize(IReadOnlyList<DiscipleState> states)

    {

        int outerCount = 0;

        foreach (DiscipleState state in states)

            if (!InnerRegion(state)) outerCount++;

        int outerColumns = Mathf.Max(1, Mathf.CeilToInt(outerCount / (float)Rows));

        innerStart = (outerColumns - 1) * ColumnSpacing + 5.5f;



        int outerIndex = 0;

        int innerIndex = 0;

        foreach (DiscipleState state in states)

        {

            if (!byId.TryGetValue(state.userId, out View view))

            {

                view = CreateView(state, views.Count);

                byId.Add(state.userId, view);

                views.Add(view);

            }

            bool inner = InnerRegion(state);

            int seat = inner ? innerIndex++ : outerIndex++;

            int rows = inner ? InnerRows : Rows;

            float columnSpacing = inner ? InnerColumnSpacing : ColumnSpacing;

            float rowSpacing = inner ? 2.8f : 2.1f;

            if (view.homeAssigned && !view.innerRegion && inner)

            {

                view.promotionOrigin = view.root.position;

                view.promotionUntil = Time.unscaledTime + 2.4f;

            }

            view.homeAssigned = true;

            view.innerRegion = inner;

            view.home = new Vector3((inner ? innerStart : 0) + seat / rows * columnSpacing,

                3.3f - seat % rows * rowSpacing, 0);

            if (Time.unscaledTime >= view.promotionUntil) view.root.position = view.home;

            view.body.sortingOrder = 200 - Mathf.RoundToInt(view.home.y * 10);

            view.cave.sortingOrder = view.body.sortingOrder - 9;

            view.cave.gameObject.SetActive(state.HasCave);

            view.cave.transform.position = view.home;

            view.cave.name = "Động phủ của " + state.displayName;

            RefreshAppearance(view);

            view.cachedLabel = null;

        }

        worldMin = 0;

        worldMax = 0;

        leftmostDisciple = rightmostDisciple = 0;

        float outerEdge = float.NegativeInfinity, innerEdge = float.PositiveInfinity;

        if (views.Count > 0)

        {

            worldMin = float.MaxValue;

            worldMax = float.MinValue;

            leftmostDisciple = float.PositiveInfinity;

            rightmostDisciple = float.NegativeInfinity;

            foreach (View view in views)

            {

                float halfWidth = view.state.HasCave ? 1.6f : 1.45f;

                int wheels = CultivationArtifactSelection.VisibleWheels(view.Realm);

                if (wheels > 0)

                    halfWidth = Mathf.Max(halfWidth, CultivationArtifactSelection.WheelDiameter(wheels - 1) * .5f + .12f);

                if (view.innerRegion) innerEdge = Mathf.Min(innerEdge, view.home.x - halfWidth);

                else outerEdge = Mathf.Max(outerEdge, view.home.x + halfWidth);

                leftmostDisciple = Mathf.Min(leftmostDisciple, view.home.x);

                rightmostDisciple = Mathf.Max(rightmostDisciple, view.home.x);

                worldMin = Mathf.Min(worldMin, view.home.x - halfWidth);

                worldMax = Mathf.Max(worldMax, view.home.x + halfWidth);

            }

        }

        float gapLeft = float.IsNegativeInfinity(outerEdge) ? innerStart - 5.5f : outerEdge;

        float gapRight = float.IsPositiveInfinity(innerEdge) ? innerStart : innerEdge;

        UpdateChampionStatue((gapLeft + gapRight) * .5f);

        siege.SetBoundary(worldMax);

        if (!started)

        {

            sceneCamera.transform.position = new Vector3(

                AllDisciplesFit() ? (worldMin + worldMax) * .5f : LeftLimit(), 0, -10);

            started = true;

        }

    }



    private Transform championStatue;

    private Text championPlaque;

    private Sprite championPodiumSprite, championTitleSprite;

    private SpriteRenderer championTitle;



    private void UpdateChampionStatue(float x)

    {

        if (championStatue == null)

        {

            championStatue = new GameObject("Tượng quán quân Lôi Đài Chiến").transform;

            championStatue.SetParent(transform, false);



            var portrait = new GameObject("Tuấn Béo", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

            portrait.transform.SetParent(championStatue, false);

            portrait.sprite = MobileDownloadArt.Load<Sprite>(CultivationAppearances.ResourcePath(1, 9, false));

            portrait.color = new Color(.83f, .72f, .55f);

            portrait.sortingOrder = 212;

            if (portrait.sprite != null)

                portrait.transform.localScale = Vector3.one * (2.35f / portrait.sprite.bounds.size.y);



            var podiumTexture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ArenaWinnerPodium");

            if (podiumTexture != null)

            {

                championPodiumSprite = Sprite.Create(podiumTexture, new Rect(0, 0, podiumTexture.width, podiumTexture.height), new Vector2(.5f, .5f));

                var podium = new GameObject("Bệ tượng", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

                podium.transform.SetParent(championStatue, false);

                podium.sprite = championPodiumSprite;

                podium.sortingOrder = 211;

                podium.transform.localScale = Vector3.one * (2.4f / championPodiumSprite.bounds.size.x);

                podium.transform.localPosition = Vector3.down * 1.15f;

            }



            championPlaque = Label("Tên quán quân trên bệ", 15, new Vector2(170, 30));

            championPlaque.text = "Tuấn Béo";

            championPlaque.color = new Color(1f, .88f, .59f);

            var titleTexture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ChampionWeek2");

            if (titleTexture != null)

            {

                championTitleSprite = Sprite.Create(titleTexture, new Rect(0, 0, titleTexture.width, titleTexture.height), new Vector2(.5f, .5f));

                championTitle = new GameObject("Top 1 Lôi Đài Chiến tuần 2", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

                championTitle.transform.SetParent(championStatue, false);

                championTitle.sprite = championTitleSprite;

                championTitle.sortingOrder = 213;

            }

        }

        championStatue.position = new Vector3(x, .8f, 0);

    }



    public void RefreshDiscipleSprite(DiscipleState state)

    {

        if (!byId.TryGetValue(state.userId, out View view)) return;

        view.visibleAppearance = -1;

        RefreshAppearance(view);

    }



    private static readonly string[] ExtraMountFiles = { "NgocKyLan", "CuuViHo", "LoiUng", "HuyetGiao-v4", "HuKhongKinh", "HuyenGiapHat", "BachNguyetLoc", "LuuSaSu", "ThanhNhamTuong", "HuyenQuangDiep", "XichNhaTru", "LamDamThiem", "NguyetGiacLoc", "TinhViHo", "ThienHaDieu", "ThucNhatLang" };



    private readonly Sprite[] wingSprites = new Sprite[DiscipleState.WingCatalogCount];



    private void UpdateWings(View view)

    {

        int id = view.state.wingId;

        if (id < 1 || id > wingSprites.Length)

        {

            if (view.wings != null) view.wings.enabled = false;

            return;

        }

        if (view.wings == null) view.wings = CreateMountRenderer(view.root, "Cánh tu sĩ");

        if (view.visibleWing != id)

        {

            int index = id - 1;

            if (wingSprites[index] == null)

                wingSprites[index] = MobileDownloadArt.Load<Sprite>("Mobile/Characters/Wings/Wing" + id);

            view.wings.sprite = wingSprites[index];

            view.visibleWing = id;

        }

        Sprite sprite = view.wings.sprite;

        view.wings.enabled = sprite != null;

        if (sprite == null) return;

        float flap = Mathf.Sin(Time.unscaledTime * 5 + view.phase);

        float scale = 2.25f / sprite.bounds.size.x;

        view.wings.transform.localScale = new Vector3(scale * (1 + flap * .13f),

            scale * (1 - flap * .06f), scale);

        view.wings.transform.localPosition = view.body.transform.localPosition +

            Vector3.up * (.13f + flap * .04f);

        view.wings.sortingOrder = view.body.sortingOrder - 1;

        view.wings.color = view.body.color;

    }



    private void RefreshAppearance(View view)

    {

        RefreshMounts(view);



        int realm = Mathf.Clamp(view.Realm, 0, CultivationAppearances.RealmFiles.Length - 1);

        int appearance = Mathf.Clamp(view.state.appearance, 0, portraits.Length - 1);

        if (view.visibleRealm != realm || view.visibleAppearance != appearance || view.visibleOutfit!=view.state.equippedOutfit)

        {

            Sprite sprite = CultivationAppearances.Outfit(view.state) ?? realmPortraits[appearance, realm];

            view.visibleOutfit=view.state.equippedOutfit;

            view.body.sprite = sprite;

            if (sprite != null)

            {

                float size = realm == 0 ? 1.3f : 1.4f;

                view.body.transform.localScale = Vector3.one * (size / Mathf.Max(

                    sprite.bounds.size.x, sprite.bounds.size.y));

            }

            view.visibleRealm = realm;

            view.visibleAppearance = appearance;

        }

        if (realm >= 4 && view.adornment == null && view.root.gameObject.activeInHierarchy)

        {

            var ornament = new GameObject("Pháp luân và pháp khí hộ thân");

            ornament.transform.SetParent(view.root, false);

            view.adornment = ornament.AddComponent<CultivationAdornment>();

            view.adornment.Initialize(material, view.phase, view.state);

        }

        if (view.adornment != null)

        {

            view.adornment.gameObject.SetActive(realm >= 4);

            view.adornment.transform.localPosition = view.body.transform.localPosition;

            view.adornment.SetRealm(realm, view.body.sortingOrder);

            view.adornment.RefreshRelics(view.state);

        }

    }



    private View CreateView(DiscipleState state, int index)

    {

        var root = new GameObject("Tu luyện - " + state.displayName).transform;

        root.SetParent(transform, false);

        var body = new GameObject("Disciple", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        body.transform.SetParent(root, false);

        body.sharedMaterial = material;

        var cave = new GameObject("Private cave", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        cave.transform.SetParent(transform, false);

        cave.sharedMaterial = material;

        cave.sprite = caveSprite;

        if (caveSprite != null)

            cave.transform.localScale = Vector3.one * (2.886f / Mathf.Max(caveSprite.bounds.size.x, caveSprite.bounds.size.y));

        Text label = Label("Name realm and position", 17, new Vector2(280, 126));

        label.transform.SetAsFirstSibling();

        label.color = new Color32(255, 252, 233, 255);

        Outline outline = label.gameObject.AddComponent<Outline>();

        outline.effectColor = new Color32(8, 16, 28, 255);

        outline.effectDistance = new Vector2(1.5f, -1.5f);

        label.rectTransform.pivot = new Vector2(.5f, 0);

        label.alignment = TextAnchor.LowerCenter;

        if (nameplateTexture == null)

            nameplateTexture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DiscipleNameplate");

        var plate = new GameObject("Disciple Nameplate", typeof(RawImage)).GetComponent<RawImage>();

        plate.transform.SetParent(label.transform, false);

        plate.texture = nameplateTexture;

        plate.enabled = nameplateTexture != null;

        plate.raycastTarget = false;

        CanvasGroup nameplateGroup = plate.gameObject.AddComponent<CanvasGroup>();

        plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(.5f, 0);

        plate.rectTransform.sizeDelta = new Vector2(210, 30);

        if (nameFont == null && font != null)

            nameFont = TMP_FontAsset.CreateFontAsset(font);

        var nameText = new GameObject("Disciple Name", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();

        nameText.transform.SetParent(plate.transform, false);

        nameText.rectTransform.sizeDelta = new Vector2(164, 24);

        if (nameFont != null) {CultivationNameFonts.Apply(nameFont);nameText.font = nameFont;}

        nameText.alignment = TextAlignmentOptions.Center;

        nameText.fontStyle = FontStyles.Bold;

        nameText.fontSize = 17;

        nameText.enableAutoSizing = true;

        nameText.fontSizeMin = 10;

        nameText.fontSizeMax = 17;

        nameText.overflowMode = TextOverflowModes.Ellipsis;

        nameText.richText = false;

        nameText.raycastTarget = false;

        var beeName = new GameObject("Bee Emoji", typeof(RawImage)).GetComponent<RawImage>();

        beeName.transform.SetParent(plate.transform, false);

        if (beeEmojiTexture == null)

            beeEmojiTexture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/BeeEmoji");

        beeName.texture = beeEmojiTexture;

        beeName.rectTransform.sizeDelta = new Vector2(26, 26);

        beeName.raycastTarget = false;

        beeName.enabled = false;

        root.gameObject.SetActive(false);

        label.gameObject.SetActive(false);

        return new View {

            state = state, root = root, body = body, cave = cave,

            label = label, nameText = nameText, beeName = beeName, nameplate = plate.rectTransform, nameplateGroup = nameplateGroup, phase = index * 2.39996f

        };

    }



    public void PlayBreakthrough(DiscipleState state, bool major, bool special, int previousRealm = 0, int previousStage = 0)

    {

        if (SkipSiegeFocus(state)) return;

        if (!byId.TryGetValue(state.userId, out View view)) return;

        view.combatPresentation = siege.IsParticipant(state);

        if (major && view.combatPresentation)

        {

            view.effectAt = Time.time;

            view.majorEffect = true;

            PlaySeatFx(view, 2.6f);

            PlayOrbitalFx(view, 2.6f);

            PlayBreakthroughSound(view);

        }

        if (!major)

        {

            if (view.pendingAscensions == 0)

            {

                view.effectAt = Time.time;

                view.majorEffect = false;

                PlayOrbitalFx(view, 1.6f);

                if (!special)

                {

                    PlaySeatFx(view, 1.6f);

                    PlayBreakthroughSound(view);

                }

            }

            return;

        }



        if (view.pendingAscensions == 0)

        {

            view.shownRealm = previousRealm;

            view.shownStage = previousStage;

        }

        for (int realm = previousRealm + 1; realm <= state.realm; realm++)

        {

            bool final = realm == state.realm;

            focusQueue.Enqueue(new FocusRequest {

                view = view, major = true, special = final && special,

                realm = realm, stage = final ? state.stage : 0

            });

            view.pendingAscensions++;

        }

    }



    public bool IsInFrame(DiscipleState state)

    {

        if (sceneCamera == null || showingCinematic || !byId.TryGetValue(state.userId, out View view))

            return false;

        Vector3 point = sceneCamera.WorldToViewportPoint(DuelPosition(view));

        return point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;

    }



    private void PlayBreakthroughSound(View view)

    {

        if (breakthroughSound == null || !IsInFrame(view.state)) return;

        AudioSource available = null;

        foreach (AudioSource source in breakthroughAudioPool)

        {

            if (source.isPlaying) continue;

            available = source;

            break;

        }

        if (available == null)

        {

            if (breakthroughAudioPool.Count >= MaxBreakthroughVoices) return;

            available = gameObject.AddComponent<AudioSource>();

            available.playOnAwake = false;

            available.spatialBlend = 0;

            available.volume = .44f;

            available.clip = breakthroughSound;

            breakthroughAudioPool.Add(available);

        }

        available.Play();

    }



    private void PlaySeatFx(View view, float lifetime)

    {

        if (breakthroughFx == null) return;

        PooledFx effect = RentFx(breakthroughFx, view.root);

        Transform pose = effect.instance.transform;

        pose.localPosition = new Vector3(0, -.56f, 0);

        pose.localRotation = Quaternion.Euler(38, 0, 0);

        pose.localScale = Vector3.one * .48f;

        foreach (ParticleSystemRenderer renderer in effect.renderers)

        {

            renderer.sortingLayerID = view.body.sortingLayerID;

            renderer.sortingOrder = view.body.sortingOrder - 1;

        }

        ActivateFx(effect, lifetime);

    }



    private void PlayOrbitalFx(View view, float lifetime)

    {

        if (breakthroughOrbitalFx == null) return;

        PooledFx effect = RentFx(breakthroughOrbitalFx, view.root);

        Transform pose = effect.instance.transform;

        pose.position = view.body.bounds.center;

        pose.localRotation = Quaternion.identity;

        pose.localScale = Vector3.one * .55f;

        if (effect.foreground == null)

            effect.foreground = effect.instance.AddComponent<SortingGroup>();

        effect.foreground.sortingLayerID = view.body.sortingLayerID;

        effect.foreground.sortingOrder = 25002;

        effect.foreground.sortAtRoot = true;

        foreach (ParticleSystemRenderer renderer in effect.renderers)

        {

            renderer.sortingLayerID = view.body.sortingLayerID;

            renderer.sortingOrder = 0;

        }

        ActivateFx(effect, lifetime);

    }



    private PooledFx RentFx(GameObject prefab, Transform parent)

    {

        if (fxPoolRoot == null)

        {

            fxPoolRoot = new GameObject("Breakthrough FX pool").transform;

            fxPoolRoot.SetParent(transform, false);

            fxPoolRoot.gameObject.SetActive(false);

        }



        if (!idleFx.TryGetValue(prefab, out Stack<PooledFx> idle))

        {

            idle = new Stack<PooledFx>();

            idleFx.Add(prefab, idle);

        }



        PooledFx effect;

        if (idle.Count > 0)

        {

            effect = idle.Pop();

        }

        else

        {

            GameObject instance = Instantiate(prefab, fxPoolRoot);

            instance.SetActive(false);

            effect = new PooledFx {

                prefab = prefab,

                instance = instance,

                particles = instance.GetComponentsInChildren<ParticleSystem>(true),

                renderers = instance.GetComponentsInChildren<ParticleSystemRenderer>(true)

            };

        }



        effect.instance.transform.SetParent(parent, false);

        return effect;

    }



    private void ActivateFx(PooledFx effect, float lifetime)

    {

        effect.returnAt = Time.time + lifetime;

        activeFx.Add(effect);

        effect.instance.SetActive(true);

        foreach (ParticleSystem particle in effect.particles)

            if (particle.gameObject.activeInHierarchy && !particle.isPlaying)

                particle.Play(false);

    }



    private void ReclaimExpiredFx()

    {

        for (int i = activeFx.Count - 1; i >= 0; i--)

        {

            PooledFx effect = activeFx[i];

            if (Time.time < effect.returnAt) continue;

            activeFx.RemoveAt(i);

            foreach (ParticleSystem particle in effect.particles)

                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

            effect.instance.SetActive(false);



            Stack<PooledFx> idle = idleFx[effect.prefab];

            if (idle.Count >= RetainedFxPerPrefab)

            {

                Destroy(effect.instance);

                continue;

            }

            effect.instance.transform.SetParent(fxPoolRoot, false);

            idle.Push(effect);

        }

    }



    public void QueueComment(DiscipleState state, string comment)

    {

        if (!byId.TryGetValue(state.userId, out View view)) return;

        if (view.comments == null) view.comments = new Queue<string>();

        comment = comment.Replace('\n', ' ').Replace('\r', ' ').Trim();

        var characters = new System.Globalization.StringInfo(comment);

        if (characters.LengthInTextElements > 84)

            comment = characters.SubstringByTextElements(0, 83) + "…";

        view.comments.Enqueue(comment);

    }



    private void UpdateCommentBubble(View view, bool visible)

    {

        if (view.comments == null) return;

        if (visible && view.commentWasVisible)

            view.commentTimeLeft -= Time.unscaledDeltaTime;

        view.commentWasVisible = false;



        if (visible && view.commentTimeLeft <= 0 && view.comments.Count > 0)

        {

            if (view.commentText == null) view.commentText = CreateCommentBubble(view.label.rectTransform);

            view.commentText.text = view.comments.Dequeue();

            view.commentTimeLeft = 1.5f;

        }



        if (view.commentText == null) return;

        bool show = visible && view.commentTimeLeft > 0;

        view.commentText.transform.parent.gameObject.SetActive(show);

        view.commentWasVisible = show;

    }



    private Text CreateCommentBubble(RectTransform label)

    {

        var panel = new GameObject("Chat bubble", typeof(Image)).GetComponent<Image>();

        RectTransform rect = panel.rectTransform;

        rect.SetParent(label, false);

        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);

        rect.pivot = new Vector2(.5f, 0);

        rect.anchoredPosition = new Vector2(0, 7);

        rect.sizeDelta = new Vector2(206, 52);

        panel.color = bloodSect ? new Color32(83, 17, 35, 248) : new Color32(11, 48, 69, 248);

        panel.raycastTarget = false;



        var tail = new GameObject("Chat bubble tail", typeof(Image)).GetComponent<Image>();

        tail.rectTransform.SetParent(rect, false);

        tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(.5f, 0);

        tail.rectTransform.anchoredPosition = Vector2.zero;

        tail.rectTransform.sizeDelta = new Vector2(9, 9);

        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

        tail.color = panel.color;

        tail.raycastTarget = false;



        var text = new GameObject("Comment", typeof(Text)).GetComponent<Text>();

        text.rectTransform.SetParent(rect, false);

        text.rectTransform.anchorMin = Vector2.zero;

        text.rectTransform.anchorMax = Vector2.one;

        text.rectTransform.offsetMin = new Vector2(8, 4);

        text.rectTransform.offsetMax = new Vector2(-8, -4);

        text.font = font;

        text.fontSize = 16;

        text.resizeTextForBestFit = true;

        text.resizeTextMinSize = 12;

        text.resizeTextMaxSize = 16;

        text.alignment = TextAnchor.MiddleCenter;

        text.color = Color.white;

        text.supportRichText = false;

        text.raycastTarget = false;

        return text;

    }



    public DiscipleState CastRandomUltimate() => siege.CastRandomUltimate();

    public void JoinDefense(DiscipleState state) => siege.JoinLate(state);

    public bool SiegeBusy => siege.Busy;

    public bool IsDuelActive => activeFocus?.opponent != null;

    public bool IsDefending(DiscipleState state) => siege.IsParticipant(state);

    private bool SkipSiegeFocus(DiscipleState state) => siege.Busy && !siege.IsParticipant(state);



    public bool MobilizeDefense(IReadOnlyList<DiscipleState> disciples)

    {

        if (siege.Busy || showingCinematic) return false;

        siege.Mobilize(disciples);

        siegeCameraAt = Time.unscaledTime;

        siegeCameraFrom = sceneCamera.transform.position;

        siegeCameraZoom = sceneCamera.orthographicSize;

        if (activeFocus != null)

        {

            if (activeFocus.major) activeFocus.view.pendingAscensions--;

            if (activeFocus.mountVideo > 0) { activeFocus.view.pendingMountVideos--; activeFocus.view.visibleMount = -1; }

            activeFocus = null;

            sceneCamera.orthographicSize = DefaultZoom;

        }

        int count = focusQueue.Count;

        for (int i = 0; i < count; i++)

        {

            FocusRequest request = focusQueue.Dequeue();

            if (request.wingGift || request.mountVideo > 0 || siege.IsParticipant(request.view.state))

                focusQueue.Enqueue(request);

            else

            {

                if (request.major) request.view.pendingAscensions--;

                if (request.mountVideo > 0) { request.view.pendingMountVideos--; request.view.visibleMount = -1; }

            }

        }

        joinFocusQueue.Clear();

        return true;

    }



    public void FocusJoin(DiscipleState state)

    {

        if (SkipSiegeFocus(state)) return;

        if (state.IsSimulation) return;

        if (byId.TryGetValue(state.userId, out View view))

            joinFocusQueue.Enqueue(new FocusRequest { view = view, joined = true });

    }



    private static readonly string[] MountFiles = { "ThanhLong", "BachHo", "ChuTuoc", "HuyenVu" };

    private readonly Sprite[] mountSprites = new Sprite[4];

    private Sprite mountStarSprite;



    private void RefreshMounts(View view)

    {

        view.visibleMount = view.state.EquippedMountRating;

        for (int index = 0; index < 4; index++)

        {

            int stars = view.state.EquippedMountStars(index);

            for (int star = 0; star < 5; star++)

                if (view.mountStars[index, star] != null)

                    view.mountStars[index, star].gameObject.SetActive(false);

            if (stars == 0)

            {

                if (view.mounts[index] != null) view.mounts[index].gameObject.SetActive(false);

                continue;

            }

            Vector3 corner = new Vector3(index % 2 == 0 ? -1.08f : 1.08f,

                index < 2 ? .55f : -.53f, 0);

            SpriteRenderer mount = view.mounts[index];

            if (mount == null)

            {

                mount = CreateMountRenderer(view.root, MountFiles[index]);

                view.mounts[index] = mount;

                mount.transform.localPosition = corner;

            }

            if (view.state.mountSet == 0)

            {

                if (mountSprites[index] == null)

                    mountSprites[index] = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/Mounts/" + MountFiles[index]);

                mount.sprite = mountSprites[index];

            }

            else

            {

                int file = (view.state.mountSet - 1) * 4 + index;

                mount.sprite = file >= 0 && file < ExtraMountFiles.Length

                    ? MobileDownloadArt.Load<Sprite>("Shared/Cultivation/Mounts/" + ExtraMountFiles[file]) : null;

            }

            {

                if (mount.sprite != null)

                {

                    Vector3 size = mount.sprite.bounds.size;

                    mount.transform.localScale = Vector3.one * (1.05f / Mathf.Max(size.x, size.y));

                }

                mount.transform.localPosition = corner;

            }

            mount.sortingOrder = view.body.sortingOrder + 4;

            mount.gameObject.SetActive(view.pendingMountVideos == 0);

            if (mountStarSprite == null) mountStarSprite = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/Mounts/MountStar");

            if (mountStarSprite == null) continue;

            for (int star = 0; star < stars; star++)

            {

                SpriteRenderer icon = view.mountStars[index, star];

                if (icon == null)

                {

                    icon = CreateMountRenderer(view.root, "Sao tọa kỵ");

                    icon.sprite = mountStarSprite;

                    icon.transform.localScale = Vector3.one * (.16f / mountStarSprite.bounds.size.x);

                    view.mountStars[index, star] = icon;

                }

                icon.transform.localPosition = corner + new Vector3((star - (stars - 1) * .5f) * .16f, -.45f);

                icon.sortingOrder = mount.sortingOrder + 1;

                icon.gameObject.SetActive(view.pendingMountVideos == 0);

            }

        }

    }



    private SpriteRenderer CreateMountRenderer(Transform parent, string name)

    {

        var renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        renderer.transform.SetParent(parent, false);

        renderer.sharedMaterial = material;

        return renderer;

    }



    public void FocusMount(DiscipleState state, int mountId, bool waitForSiege = false)

    {

        if (!waitForSiege && SkipSiegeFocus(state)) return;

        if (!byId.TryGetValue(state.userId, out View view) || mountId < 1 || mountId > 4) return;

        view.pendingMountVideos++;

        RefreshMounts(view);

        focusQueue.Enqueue(new FocusRequest { view = view, mountVideo = mountId });

    }



    public void ShowBossWingDrop(int wingId) => siege.ShowWingDrop(wingId);



    public void FocusWingGift(DiscipleState state, Action onStart = null)

    {

        if (byId.TryGetValue(state.userId, out View view))

            focusQueue.Enqueue(new FocusRequest { view = view, wingGift = true, onStart = onStart });

    }



    public void FocusGift(DiscipleState state, int milestone)

    {

        if (SkipSiegeFocus(state)) return;

        if (byId.TryGetValue(state.userId, out View view))

            focusQueue.Enqueue(new FocusRequest { view = view, giftMilestone = milestone });

    }



    public void FocusAppointment(DiscipleState state)

    {

        if(byId.TryGetValue(state.userId,out View view))

            focusQueue.Enqueue(new FocusRequest {view=view,appointment=true});

    }



    public bool QueueDuel(DiscipleState challenger, DiscipleState incumbent, CultivationReward contest, Action resolve, Action start = null)

    {

        if (!byId.TryGetValue(challenger.userId, out View left) ||

            !byId.TryGetValue(incumbent.userId, out View right)) return false;

        focusQueue.Enqueue(new FocusRequest {

            view = left, opponent = right, contest = contest, resolveDuel = () => {

                resolve?.Invoke();

                if(contest.winner==challenger)FocusAppointment(challenger);

            }, onStart = start

        });

        return true;

    }



    private void UpdateMasterTitle(View view)

    {

        string selected=view.state.equippedTitle;

        if(string.IsNullOrEmpty(selected))selected=view.state.position==SectPosition.SectMaster?"sect-master":"none";

        bool entitled=selected=="sect-master"?view.state.position==SectPosition.SectMaster:Array.IndexOf(view.state.ownedTitles??Array.Empty<string>(),selected)>=0;

        bool visible=selected!="none"&&entitled;

        if(!visible){if(view.masterTitle)view.masterTitle.gameObject.SetActive(false);return;}

        if(!view.masterTitle)

        {

            view.masterTitle=new GameObject("Chưởng môn · danh hiệu",typeof(RawImage)).GetComponent<RawImage>();

            view.masterTitle.transform.SetParent(view.nameplate,false);

            view.masterTitle.texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/SectMasterTitle");

            view.masterTitle.raycastTarget=false;

            view.masterTitleAt=Time.unscaledTime;

            view.masterTitle.rectTransform.sizeDelta=new Vector2(230,77);

            view.masterTitle.rectTransform.anchoredPosition=new Vector2(0,54);

            view.masterLights=new Image[6];

            view.masterLightningCycles=new int[6];

            for(int i=0;i<6;i++)view.masterLightningCycles[i]=-1;

            for(int i=0;i<6;i++)

            {

                var light=new GameObject("Ánh vàng",typeof(Image)).GetComponent<Image>();

                light.transform.SetParent(view.masterTitle.transform,false);

                var texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/TitleLightning"+(i%3+1));

                if(texture)light.sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f));

                light.preserveAspect=false;

                light.type=Image.Type.Filled;light.fillMethod=Image.FillMethod.Horizontal;

                light.fillOrigin=0;

                light.raycastTarget=false;view.masterLights[i]=light;

            }

        }

        if(!view.masterTitle.gameObject.activeSelf)view.masterTitleAt=Time.unscaledTime;

        view.masterTitle.gameObject.SetActive(true);

        var titleFx=view.masterTitle.GetComponent<CultivationTitleFx>();

        if(selected!="sect-master")

        {

            foreach(var light in view.masterLights)light.gameObject.SetActive(false);

            if(!titleFx)titleFx=view.masterTitle.gameObject.AddComponent<CultivationTitleFx>();

            titleFx.enabled=true;titleFx.SetTitle(selected);return;

        }

        if(titleFx)titleFx.enabled=false;

        view.masterTitle.texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/SectMasterTitle");

        view.masterTitle.rectTransform.anchoredPosition=new Vector2(0,54);

        view.masterTitle.transform.localScale=Vector3.one;

        foreach(var light in view.masterLights)light.gameObject.SetActive(true);

        float age=Time.unscaledTime-view.masterTitleAt;

        float pulse=1+Mathf.Sin(Time.unscaledTime*2)*.018f;

        view.masterTitle.transform.localScale=Vector3.one*pulse;

        if(Time.unscaledTime>=view.masterBurstNext)

        {

            view.masterBurstAt=Time.unscaledTime;

            view.masterBurstCount=UnityEngine.Random.Range(1,6);

            view.masterBurstAngle=UnityEngine.Random.Range(0,Mathf.PI*2);

            for(int n=0;n<view.masterLights.Length;n++)

            {

                float randomAngle=UnityEngine.Random.Range(0,Mathf.PI*2);

                view.masterLights[n].rectTransform.anchoredPosition=new Vector2(Mathf.Cos(randomAngle)*106,Mathf.Sin(randomAngle)*26);

            }

            view.masterBurstNext=Time.unscaledTime+view.masterBurstCount*.13f+UnityEngine.Random.Range(1.5f,2.7f);

        }

        for(int i=0;i<view.masterLights.Length;i++)

        {

            var light=view.masterLights[i];

            light.rectTransform.sizeDelta=new Vector2(94.5f,47.25f);

            light.rectTransform.localRotation=Quaternion.identity;

            float phase=(Time.unscaledTime-view.masterBurstAt-i*.13f)/.44f;

            light.fillAmount=Mathf.Clamp01((phase-.04f)/.16f);

            float alpha=i>=view.masterBurstCount||phase<0||phase>1?0:phase<.65f?1:1-Mathf.Clamp01((phase-.65f)/.35f);

            light.color=new Color(1,1,1,alpha);

        }

    }



    private float LeftLimit()

    {

        return leftmostDisciple;

    }



    private float RightLimit()

    {

        return siege.Defending ? siege.FortressX + 6 : rightmostDisciple;

    }



    private bool AllDisciplesFit()

    {

        return !siege.Defending && worldMax - worldMin <= DefaultZoom * 2 * sceneCamera.aspect;

    }



    private void PresentAscension(FocusRequest request)

    {

        focusAt = Time.unscaledTime;

        request.view.shownRealm = request.realm;

        request.view.shownStage = request.stage;

        request.view.effectAt = Time.time;

        request.view.majorEffect = true;

        PlaySeatFx(request.view, 2.6f);

        PlayOrbitalFx(request.view, 2.6f);

        if (request.SkipCamera)

            AnnounceAscension(request);

    }



    private void AnnounceAscension(FocusRequest request)

    {

        request.ascensionAnnounced = true;

        Ascended?.Invoke(request.view.state, request.realm, request.stage);

        PlayBreakthroughSound(request.view);

    }



    private IEnumerator PlayCinematic(string fileName, Action onComplete)

    {

        showingCinematic = true;

        focusLabel.gameObject.SetActive(false);

        if (breakthroughVideoPlayer == null)

        {

            breakthroughVideoPlayer = gameObject.AddComponent<VideoPlayer>();

            breakthroughVideoPlayer.playOnAwake = false;

            breakthroughVideoPlayer.source = VideoSource.Url;

            breakthroughVideoPlayer.renderMode = VideoRenderMode.APIOnly;

            breakthroughVideoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;

            breakthroughVideoPlayer.controlledAudioTrackCount = 1;

            breakthroughVideoPlayer.EnableAudioTrack(0, true);

            breakthroughVideoPlayer.waitForFirstFrame = true;



            breakthroughVideoImage = new GameObject("Heavenly breakthrough video", typeof(RawImage)).GetComponent<RawImage>();

            RectTransform rect = breakthroughVideoImage.rectTransform;

            rect.SetParent(canvas.transform, false);

            rect.anchorMin = Vector2.zero;

            rect.anchorMax = Vector2.one;

            rect.offsetMin = rect.offsetMax = Vector2.zero;

            breakthroughVideoImage.raycastTarget = false;

            breakthroughVideoImage.gameObject.SetActive(false);

        }



        VideoPlayer player = breakthroughVideoPlayer;

        bool failed = false;

        bool finished = false;

        void OnError(VideoPlayer source, string message)

        {

            failed = true;

            Debug.LogWarning("Không phát được video: " + message);

        }

        void OnEnd(VideoPlayer source) => finished = true;

        player.errorReceived += OnError;

        player.loopPointReached += OnEnd;

        string path = Path.Combine(Application.streamingAssetsPath, "Shared/Cultivation", fileName);

        player.url = new Uri(path).AbsoluteUri;

        player.Prepare();



        float deadline = Time.unscaledTime + 8;

        while (!failed && !player.isPrepared && Time.unscaledTime < deadline)

            yield return null;



        if (player.isPrepared && !failed)

        {

            player.SetDirectAudioVolume(0, 1);

            player.Play();

            deadline = Time.unscaledTime + 4;

            while (!failed && !finished && player.frame < 0 && Time.unscaledTime < deadline)

                yield return null;



            if (!failed && player.frame >= 0 && player.texture != null)

            {

                breakthroughVideoImage.texture = player.texture;

                breakthroughVideoImage.color = Color.white;

                breakthroughVideoImage.transform.SetAsLastSibling();

                breakthroughVideoImage.gameObject.SetActive(true);

                deadline = Time.unscaledTime + Mathf.Max(12, (float)player.length + 4);

                while (!failed && !finished && Time.unscaledTime < deadline)

                    yield return null;



                const float fadeDuration = .7f;

                float fadeAt = Time.unscaledTime;

                while (Time.unscaledTime - fadeAt < fadeDuration)

                {

                    float alpha = 1 - Mathf.Clamp01((Time.unscaledTime - fadeAt) / fadeDuration);

                    breakthroughVideoImage.color = new Color(1, 1, 1, alpha);

                    yield return null;

                }

            }

        }



        breakthroughVideoImage.gameObject.SetActive(false);

        breakthroughVideoImage.texture = null;

        player.errorReceived -= OnError;

        player.loopPointReached -= OnEnd;

        player.Stop();

        showingCinematic = false;

        onComplete();

    }



    private void MoveCamera()

    {

        if (duelWarningBanner != null) duelWarningBanner.enabled = false;

        if (siege.Busy)

        {

            focusLabel.gameObject.SetActive(false);

            float blend = Mathf.SmoothStep(0, 1, (Time.unscaledTime - siegeCameraAt) / 1.5f);

            sceneCamera.transform.position = Vector3.Lerp(siegeCameraFrom,

                new Vector3(siege.FortressX, 0, -10), blend);

            sceneCamera.orthographicSize = Mathf.Lerp(siegeCameraZoom, siege.CameraZoom(sceneCamera.aspect), blend);

            return;

        }

        if (activeFocus == null && (focusQueue.Count > 0 || joinFocusQueue.Count > 0))

        {

            activeFocus = focusQueue.Count > 0 ? focusQueue.Dequeue() : joinFocusQueue.Dequeue();

            focusAt = Time.unscaledTime;

            activeFocus.onStart?.Invoke();

            focusFrom = sceneCamera.transform.position;

            focusFromZoom = sceneCamera.orthographicSize;

            if(activeFocus.appointment)

            {

                StartCoroutine(PlayCinematic(bloodSect?"HuyetKheSectMasterAppointment.mp4":"SectMasterAppointment.mp4",

                    () => {focusAt=Time.unscaledTime;}));

            }

            else if (activeFocus.mountVideo > 0)

            {

                FocusRequest request = activeFocus;

                string[] files = { "ThanhLong", "BachHo", "ChuTuoc", "HuyenVu" };

                StartCoroutine(PlayCinematic("Mount-" + files[request.mountVideo - 1] + ".mp4", () =>

                {

                    request.view.pendingMountVideos--;

                    MountRevealed?.Invoke(request.mountVideo);

                    request.view.visibleMount = -1;

                    RefreshAppearance(request.view);

                    focusAt = Time.unscaledTime;

                }));

            }

            else if (activeFocus.major)

            {

                string video = activeFocus.realm switch

                {

                    DiscipleState.HeavenlyRealm => bloodSect ? "HuyetKheHeavenlyBreakthrough.mp4" : "HeavenlyBreakthrough.mp4",

                    DiscipleState.HeavenlyRealm + 1 => bloodSect ? "HuyetKheDemigodBreakthrough.mp4" : "DemigodBreakthrough.mp4",

                    DiscipleState.HeavenlyRealm + 2 => bloodSect ? "HuyetKheHeavenlyVenerableBreakthrough.mp4" : "HeavenlyVenerableBreakthrough.mp4",

                    DiscipleState.HeavenlyRealm + 3 => "PrimordialBreakthrough.mp4",

                    DiscipleState.HeavenlyRealm + 4 => "SovereignBreakthrough.mp4",

                    DiscipleState.HeavenlyRealm + 5 => "EternalBreakthrough.mp4",

                    DiscipleState.HeavenlyRealm + 6 => "BoundlessBreakthrough.mp4",

                    _ => null

                };

                if (video != null)

                {

                    FocusRequest request = activeFocus;

                    StartCoroutine(PlayCinematic(video, () => PresentAscension(request)));

                }

                else

                    PresentAscension(activeFocus);

            }

        }

        if (showingCinematic) return;

        if (activeFocus != null && activeFocus.SkipCamera)

        {

            if (Time.unscaledTime - focusAt >= 2.6f)

            {

                activeFocus.view.pendingAscensions--;

                activeFocus = null;

            }

            MovePatrolCamera();

            return;

        }

        if (activeFocus != null)

        {

            float elapsed = Time.unscaledTime - focusAt;

            if (activeFocus.opponent != null)

            {

                MoveDuel(elapsed);

                return;

            }

            bool chained = activeFocus.major && focusQueue.Count > 0 &&

                focusQueue.Peek().major && focusQueue.Peek().view == activeFocus.view;

            Vector3 target = activeFocus.view.home + new Vector3(0, .45f, -10);

            float zoom = activeFocus.special ? 3.8f : 4.5f;

            if (elapsed < .8f)

            {

                float blend = Mathf.SmoothStep(0, 1, elapsed / .8f);

                sceneCamera.transform.position = Vector3.Lerp(focusFrom, target, blend);

                sceneCamera.orthographicSize = Mathf.Lerp(focusFromZoom, zoom, blend);

            }

            else if (elapsed < 2.6f)

            {

                sceneCamera.transform.position = target;

                sceneCamera.orthographicSize = zoom;

            }

            else if (!chained && elapsed < 3.4f)

            {

                float blend = Mathf.SmoothStep(0, 1, (elapsed - 2.6f) / .8f);

                float resumeX = AllDisciplesFit() ? (worldMin + worldMax) * .5f :

                    Mathf.Clamp(target.x, LeftLimit(), RightLimit());

                var resume = new Vector3(resumeX, 0, -10);

                sceneCamera.transform.position = Vector3.Lerp(target, resume, blend);

                sceneCamera.orthographicSize = Mathf.Lerp(zoom, DefaultZoom, blend);

            }

            else

            {

                if (activeFocus.major) activeFocus.view.pendingAscensions--;

                activeFocus = null;

                if (!chained) sceneCamera.orthographicSize = DefaultZoom;

            }

            if (activeFocus != null && activeFocus.major && !activeFocus.ascensionAnnounced &&

                (IsInFrame(activeFocus.view.state) || elapsed >= .8f))

                AnnounceAscension(activeFocus);



            focusLabel.gameObject.SetActive(activeFocus != null);

            if (activeFocus != null)

            {

                string heading = activeFocus.major

                    ? (activeFocus.special ? "ĐẠI ĐỘT PHÁ" : "ĐỘT PHÁ ĐẠI CẢNH GIỚI")

                    : activeFocus.wingGift ? "BAN CÁNH" : activeFocus.joined ? "ĐỆ TỬ MỚI NHẬP MÔN" : activeFocus.giftMilestone == 0 ? "BAN TỌA KỴ" : "NHẬN QUÀ";

                if (activeFocus.giftMilestone > 0)

                    heading += " · MỐC " + activeFocus.giftMilestone + " XU";

                focusLabel.text = heading + "\n" + activeFocus.view.state.displayName + " · " + activeFocus.view.Rank;

            }

            return;

        }

        MovePatrolCamera();

    }



    private void MovePatrolCamera()

    {

        focusLabel.gameObject.SetActive(false);

        if (AllDisciplesFit())

        {

            float center = (worldMin + worldMax) * .5f;

            sceneCamera.transform.position = Vector3.MoveTowards(sceneCamera.transform.position,

                new Vector3(center, 0, -10), Time.unscaledDeltaTime * 5);

            sceneCamera.orthographicSize = DefaultZoom;

            return;

        }

        float x = Mathf.MoveTowards(sceneCamera.transform.position.x,

            panDirection > 0 ? RightLimit() : LeftLimit(), Time.unscaledDeltaTime * 1.6f);

        if (Mathf.Abs(x - RightLimit()) < .01f) panDirection = -1;

        else if (Mathf.Abs(x - LeftLimit()) < .01f) panDirection = 1;

        sceneCamera.transform.position = new Vector3(x, 0, -10);

        sceneCamera.orthographicSize = DefaultZoom;

    }



    private void LateUpdate()

    {

        if (championPlaque != null && sceneCamera != null)

            Place(championPlaque.rectTransform, championStatue.position + Vector3.down * 1.18f);

        if (championTitle != null)

        {

            float pulse = Mathf.Sin(Time.unscaledTime * 2f);

            championTitle.transform.localPosition = Vector3.up * (1.62f + .06f * pulse);

            championTitle.transform.localScale = Vector3.one * ((2.65f + .08f * pulse) / championTitleSprite.bounds.size.x);

            championTitle.color = new Color(1f, .94f + .04f * pulse, .86f + .08f * pulse);

        }

        if (sceneCamera == null) return;

        ReclaimExpiredFx();

        MoveCamera();

        UpdateBackdrop();

        UpdateAmbient();

        UpdateSign();

        foreach (View view in views)

        {

            view.combatPresentation = siege.IsParticipant(view.state);

            Vector3 anchor = DuelPosition(view);

            if (!siege.IsParticipant(view.state) && Time.unscaledTime < view.promotionUntil)

            {

                float progress = 1 - (view.promotionUntil - Time.unscaledTime) / 2.4f;

                anchor = Vector3.Lerp(view.promotionOrigin, view.home, Mathf.SmoothStep(0, 1, progress));

                anchor.y += Mathf.Sin(progress * Mathf.PI) * .65f;

            }

            Vector3 point = sceneCamera.WorldToViewportPoint(anchor);

            bool visible = !siege.IsFallen(view.state) && point.x > -.22f && point.x < 1.22f && point.y > -.05f && point.y < 1.12f;

            bool prepared=visible || PrepareOffscreenView(anchor);

            view.cave.gameObject.SetActive(prepared);

            if(view.cultivationEffect)view.cultivationEffect.gameObject.SetActive(prepared);

            if(view.cultivationGround)view.cultivationGround.gameObject.SetActive(prepared);

            if (view.root.gameObject.activeSelf != visible) view.root.gameObject.SetActive(visible);

            bool dueling = activeFocus != null && activeFocus.opponent != null && Time.unscaledTime - focusAt >= DuelWarningDuration;

            bool fighter = dueling && (view == activeFocus.view || view == activeFocus.opponent);

            bool casting = siege.IsCastingUltimate(view.state);

            if ((fighter || casting) && view.duelLayer == null)

            {

                view.duelLayer = view.root.gameObject.AddComponent<SortingGroup>();

                view.duelLayer.sortingOrder = 25000;

            }

            if (view.duelLayer != null)

            {

                view.duelLayer.enabled = fighter || casting;

                view.duelLayer.sortingOrder = fighter ? 25000 : 408;

                view.root.localScale = fighter ? Vector3.one * .58f : Vector3.one;

            }

            bool showLabel = visible && !showingCinematic && (!fighter || view.duelOpacity > .1f);

            view.label.gameObject.SetActive(showLabel);

            UpdateDuelHealth(view, fighter && showLabel);



            float bob = Mathf.Sin(Time.time * 1.1f + view.phase) * .09f;

            UpdateBoostMotes(view, visible && !fighter && !siege.IsParticipant(view.state));

            UpdateCultivationFx(view, anchor + Vector3.up * bob + view.body.transform.localPosition, prepared, fighter);

            UpdateAlchemyCauldron(view, visible && !fighter && !siege.IsParticipant(view.state));

            if (!visible)

            {

                UpdateCommentBubble(view, false);

                continue;

            }

            if (view.visibleRealm != view.Realm || view.visibleAppearance != view.state.appearance || view.visibleOutfit!=view.state.equippedOutfit ||

                (view.Realm >= 4 && view.adornment == null) || view.visibleMount != view.state.EquippedMountRating)

                RefreshAppearance(view);

            view.root.position = anchor + Vector3.up * bob;

            UpdateWings(view);

            view.cave.transform.position = view.home;

            view.cave.enabled = !fighter && view.state.HasCave;

            string caption = fighter ? "" : view.Rank +

                (siege.IsParticipant(view.state) ? "" : "\n" + view.state.Title) +

                "\nLực chiến " + CultivationSiege.CombatPower(view.state).ToString("N0") +

                (string.IsNullOrWhiteSpace(view.state.discipleName) ? "" : "\nSư phụ của " + CultivationDisplayNames.Safe(view.state.discipleName)) +

                (string.IsNullOrWhiteSpace(view.state.masterName) ? "" : "\nĐệ tử của " + CultivationDisplayNames.Safe(view.state.masterName));

            if (caption != view.cachedLabel)

            {

                view.label.text = caption;

                view.cachedLabel = caption;

            }

            string displayName = view.state.displayName;

            // Unassigned Unicode code points have no defined glyph in any font.

            if(!string.IsNullOrEmpty(displayName))

            {

                var readable=new System.Text.StringBuilder();

                for(int i=0;i<displayName.Length;i++)

                {

                    var category=System.Globalization.CharUnicodeInfo.GetUnicodeCategory(displayName,i);

                    int count=char.IsHighSurrogate(displayName[i])&&i+1<displayName.Length&&char.IsLowSurrogate(displayName[i+1])?2:1;

                    if(category!=System.Globalization.UnicodeCategory.OtherNotAssigned)

                        readable.Append(displayName,i,count);

                    i+=count-1;

                }

                displayName=readable.ToString().Trim();

            }

            if(string.IsNullOrWhiteSpace(displayName))displayName="@"+view.state.userId;

            bool bee = beeEmojiTexture != null && displayName?.Trim().TrimEnd('\uFE0F') == "\U0001F41D";

            view.beeName.enabled = bee;

            view.nameText.enabled = !bee;

            if (!bee && view.nameText.text != displayName)

                view.nameText.text = displayName;

            int relationshipLines = (string.IsNullOrWhiteSpace(view.state.masterName) ? 0 : 1) + (string.IsNullOrWhiteSpace(view.state.discipleName) ? 0 : 1);

            view.nameplate.anchoredPosition = new Vector2(0, fighter ? 42 : 75 + relationshipLines * 21);

            Place(view.label.rectTransform, view.root.position + view.body.transform.localPosition + Vector3.up * (fighter ? .72f : .96f));

            Rect canvasRect = ((RectTransform)canvas.transform).rect;

            Vector2 labelAnchor = view.label.rectTransform.anchorMin;

            bool bubbleFitsVertically = labelAnchor.y * canvasRect.height + 121 <= canvasRect.height;

            UpdateCommentBubble(view, showLabel && !fighter && !showingCinematic && bubbleFitsVertically);

            if (view.commentWasVisible)

            {

                float center = labelAnchor.x * canvasRect.width;

                float clamped = Mathf.Clamp(center, 107, canvasRect.width - 107);

                ((RectTransform)view.commentText.transform.parent).anchoredPosition = new Vector2(clamped - center, 7);

            }

            bool highlight = !fighter && view.majorEffect && Time.time - view.effectAt < 3.2f;

            view.label.color = highlight ? new Color32(255, 220, 134, 255) : new Color32(255, 252, 233, 255);

            view.nameText.color = view.label.color;

            bool defeated = fighter && (view == activeFocus.view) != activeFocus.challengerWins;

            float opacity = defeated && !showingCinematic ? Mathf.SmoothStep(1, 0,

                Mathf.InverseLerp(ClashAt, ClashAt + .85f, Time.unscaledTime - focusAt - DuelWarningDuration)) : 1;

            view.nameplateGroup.alpha = opacity;

            UpdateMasterTitle(view);

            if (view.duelOpacity != opacity)

            {

                view.duelOpacity = opacity;

                Color color = view.body.color;

                color.a = opacity;

                view.body.color = color;

                foreach (SpriteRenderer mount in view.mounts)

                    if (mount != null) mount.color = color;

                foreach (SpriteRenderer star in view.mountStars)

                    if (star != null) star.color = color;

                if (view.adornment != null) view.adornment.SetOpacity(opacity);

                if (view.cultivationGround != null)

                    view.cultivationGround.color = new Color(1, 1, 1, opacity);

                if (view.cultivationRenderers != null)

                    foreach (ParticleSystemRenderer renderer in view.cultivationRenderers)

                        renderer.forceRenderingOff = opacity <= 0;

            }



        }

    }



    private void UpdateDuelHealth(View view, bool visible)

    {

        if (view.duelHealthFill == null)

        {

            if (!visible) return;

            var track = new GameObject("Thanh máu đấu pháp", typeof(RectTransform), typeof(Image)).GetComponent<Image>();

            track.transform.SetParent(view.label.transform, false);

            track.rectTransform.sizeDelta = new Vector2(110, 8);

            track.rectTransform.anchoredPosition = new Vector2(0, -15);

            track.color = new Color(.12f, .06f, .07f, .95f);

            track.raycastTarget = false;

            var fill = new GameObject("Máu còn lại", typeof(RectTransform), typeof(Image)).GetComponent<Image>();

            fill.transform.SetParent(track.transform, false);

            fill.rectTransform.anchorMin = Vector2.zero;

            fill.rectTransform.anchorMax = Vector2.one;

            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            fill.raycastTarget = false;

            view.duelHealthFill = fill;

        }

        view.duelHealthFill.transform.parent.gameObject.SetActive(visible);

        if (!visible) return;



        bool left = view == activeFocus.view;

        bool loses = left != activeFocus.challengerWins;

        float age = Time.unscaledTime - focusAt - DuelWarningDuration;

        int exchanges = Mathf.Clamp(Mathf.FloorToInt((age - FirstStrike - .46f) / StrikeInterval) + 1, 0, ExchangeCount);

        int hits = left ? exchanges / 2 : (exchanges + 1) / 2;

        float remaining = 1 - hits * (loses ? .16f : .10f);

        if (age >= ClashAt)

            remaining = loses ? 0 : remaining * .75f;

        view.duelHealthFill.rectTransform.anchorMax = new Vector2(remaining, 1);

        view.duelHealthFill.color = left ? new Color(.18f, .83f, 1) : new Color(1, .29f, .32f);

    }



    private Vector3 DuelPosition(View view)

    {

        if (activeFocus == null || activeFocus.opponent == null ||

            (view != activeFocus.view && view != activeFocus.opponent)) return siege.Position(view.state, view.home);

        if (activeFocus.externalDuelStarted) return siege.Position(view.state, view.home);

        float age = showingCinematic ? ClashAt : Time.unscaledTime - focusAt - DuelWarningDuration;

        if (age < 0) return siege.Position(view.state, view.home);

        bool left = view == activeFocus.view;

        float side = left ? -1 : 1;

        float strike = 0;

        for (int i = left ? 0 : 1; i < ExchangeCount; i += 2)

            strike = Mathf.Max(strike, StrikeMotion(age, FirstStrike + i * StrikeInterval));

        bool loses = left != activeFocus.challengerWins;

        float recoil = loses ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ClashAt, ClashAt + .6f, age)) : 0;

        Vector3 center = sceneCamera.transform.position;

        float width = sceneCamera.orthographicSize * sceneCamera.aspect;

        float height = sceneCamera.orthographicSize;

        return new Vector3(center.x + side * width * (.47f - .24f * strike + .14f * recoil),

            center.y - side * height * (.19f - .11f * strike), 0);

    }



    private void MoveDuel(float age)

    {



        if (age < DuelWarningDuration)

        {

            if (!activeFocus.duelWarningPlayed)

            {

                activeFocus.duelWarningPlayed = true;

                AudioClip warning = MobileDownloadArt.Load<AudioClip>("Shared/Cultivation/Audio/DuelWarning");

                if (warning != null)

                {

                    if (duelWarningAudio == null)

                    {

                        duelWarningAudio = gameObject.AddComponent<AudioSource>();

                        duelWarningAudio.playOnAwake = false;

                    }

                    duelWarningAudio.PlayOneShot(warning, .65f);

                }

            }

            float pulse = .5f + .5f * Mathf.Cos(age * Mathf.PI * 2 / .8f);

            focusLabel.color = new Color(1, .22f, .24f, Mathf.Lerp(.12f, 1, pulse));

            focusLabel.text = "KHỞI ĐỘNG TRANH ĐOẠT CHƯỞNG MÔN";

            focusLabel.rectTransform.anchorMin = focusLabel.rectTransform.anchorMax = new Vector2(.5f, .56f);

            focusLabel.rectTransform.anchoredPosition = Vector2.zero;

            focusLabel.gameObject.SetActive(true);

            ShowDuelWarningBanner(pulse);

            return;

        }



        if (duelWarningBanner != null) duelWarningBanner.enabled = false;

        focusLabel.color = new Color32(255, 232, 169, 255);

        FocusRequest duel = activeFocus;

        focusLabel.gameObject.SetActive(false);

        if (duel.externalDuelStarted || SectBattle.SoloActive) return;

        View challenger = duel.view;

        View incumbent = views.Find(view => view.state.position == SectPosition.SectMaster && view != challenger) ?? duel.opponent;

        duel.opponent = incumbent;

        duel.externalDuelStarted = SectBattle.BeginSolo(challenger.state, incumbent.state, bloodSect, winnerId =>

        {

            if (this == null) return;

            activeFocus = null;

            HideDuelEffects();

            if (duelFrame != null) duelFrame.enabled = duelBackdrop.enabled = false;

            focusLabel.gameObject.SetActive(false);

            if (string.IsNullOrEmpty(winnerId)) return;

            DiscipleState winner = winnerId == challenger.state.userId ? challenger.state : incumbent.state;

            DiscipleState loser = winner == challenger.state ? incumbent.state : challenger.state;

            CultivationRules.CompleteDuel(winner, loser, duel.contest);

            duel.resolveDuel?.Invoke();

        }, true, elixir: ElixirCultivation);

        if (!duel.externalDuelStarted && !Application.CanStreamedLevelBeLoaded("LoiDaiChien"))

        {

            Debug.LogWarning("Thiếu scene LoiDaiChien để tranh đoạt chưởng môn.");

            activeFocus = null;

        }

    }



    private void ShowDuelWarningBanner(float pulse)

    {

        if (duelWarningBanner == null)

        {

            Sprite sprite = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/DuelWarningBanner");

            if (sprite == null) return;

            var banner = new GameObject("Banner tranh đoạt", typeof(RectTransform), typeof(Image));

            banner.transform.SetParent(focusLabel.transform, false);

            duelWarningBanner = banner.GetComponent<Image>();

            duelWarningBanner.sprite = sprite;

            duelWarningBanner.preserveAspect = true;

            duelWarningBanner.raycastTarget = false;

            duelWarningBanner.rectTransform.sizeDelta = new Vector2(665, 185);

        }

        duelWarningBanner.enabled = true;

        duelWarningBanner.color = new Color(1, 1, 1, Mathf.Lerp(.72f, 1, pulse));

        focusLabel.text = "";

    }



    private void DrawDuelPanel()

    {

        if (duelFrame == null)

        {

            Texture2D white = Texture2D.whiteTexture;

            duelPanelSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height),

                new Vector2(.5f, .5f), white.width);

            duelFrame = DuelPanelLayer("Duel frame", 24000, new Color32(180, 144, 82, 255));

            duelBackdrop = DuelPanelLayer("Duel dark backdrop", 24001, bloodSect ? new Color32(45, 9, 22, 255) : new Color32(13, 23, 35, 255));

            Sprite arena = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/DuelArena");

            if (arena != null)

            {

                duelBackdrop.sprite = arena;

                duelBackdrop.color = Color.white;

            }

        }



        Vector3 center = sceneCamera.transform.position;

        center.z = 0;

        float width = sceneCamera.orthographicSize * sceneCamera.aspect * 2f;

        float height = sceneCamera.orthographicSize * .78f;

        duelFrame.transform.position = duelBackdrop.transform.position = center;

        duelFrame.transform.localScale = new Vector3(width, height, 1);

        Vector3 bounds = duelBackdrop.sprite.bounds.size;

        duelBackdrop.transform.localScale = new Vector3(width / bounds.x, (height - .04f) / bounds.y, 1);

        duelFrame.enabled = duelBackdrop.enabled = true;

    }



    private SpriteRenderer DuelPanelLayer(string name, int order, Color color)

    {

        var renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        renderer.transform.SetParent(transform, false);

        renderer.sprite = duelPanelSprite;

        renderer.sharedMaterial = material;

        renderer.sortingOrder = order;

        renderer.color = color;

        return renderer;

    }



    private void OnDestroy()

    {

        if (championTitleSprite != null) Destroy(championTitleSprite);

        if (championPodiumSprite != null) Destroy(championPodiumSprite);

        if (ambientSprite != null) Destroy(ambientSprite);

        if (ambientTexture != null) Destroy(ambientTexture);

        if (duelPanelSprite != null) Destroy(duelPanelSprite);

        if (boostMoteSprite != null) Destroy(boostMoteSprite);

        if (cultivationGroundSprite != null) Destroy(cultivationGroundSprite);

        if (cultivationGroundTexture != null) Destroy(cultivationGroundTexture);

    }



    private SpriteRenderer[] ambientSprites;

    private Sprite ambientSprite;

    private Texture2D ambientTexture;



    private void InitializeAmbient(bool crimsonPetals, Material spriteMaterial)

    {

        const int resolution = 96;

        ambientTexture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);

        ambientTexture.name = crimsonPetals ? "Ruby magenta petal" : "Soft pink petal";

        ambientTexture.wrapMode = TextureWrapMode.Clamp;

        ambientTexture.filterMode = FilterMode.Bilinear;

        var pixels = new Color[resolution * resolution];

        for (int y = 0; y < resolution; y++)

        for (int x = 0; x < resolution; x++)

        {

            float u = (x + .5f) / resolution * 2 - 1;

            float v = (y + .5f) / resolution * 2 - 1;

            float radius = Mathf.Sqrt(u * u / Mathf.Max(.12f, .55f + v * .3f) + v * v);

            float alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - radius) * 12));

            Color color = crimsonPetals ? Color.Lerp(new Color(1, .34f, .38f, alpha),

                new Color(1, .72f, .72f, alpha), (v + 1) * .5f) :

                Color.Lerp(new Color(1, .48f, .66f, alpha), new Color(1, .88f, .94f, alpha), (v + 1) * .5f);

            pixels[y * resolution + x] = color;

        }

        ambientTexture.SetPixels(pixels);

        ambientTexture.Apply(false, true);

        ambientSprite = Sprite.Create(ambientTexture, new Rect(0, 0, resolution, resolution),

            new Vector2(.5f, .5f), resolution);

        ambientSprites = new SpriteRenderer[128];

        for (int i = 0; i < ambientSprites.Length; i++)

        {

            var renderer = new GameObject(crimsonPetals ? "Falling ruby blossom" : "Falling blossom",

                typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

            renderer.transform.SetParent(transform, false);

            renderer.sprite = ambientSprite;

            renderer.sharedMaterial = spriteMaterial;

            renderer.sortingOrder = 32760;

            ambientSprites[i] = renderer;

        }

    }



    private void UpdateAmbient()

    {

        if (ambientSprites == null) return;

        // Camera selects visible world cells only. Each cell's animation is anchored

        // to world coordinates and keeps the same phase during pans and zooms.

        const float cellWidth = 12f;

        const int petalsPerCell = 128;

        float halfWidth = sceneCamera.orthographicSize * sceneCamera.aspect;

        int firstCell = Mathf.FloorToInt((sceneCamera.transform.position.x - halfWidth) / cellWidth) - 1;

        int lastCell = Mathf.FloorToInt((sceneCamera.transform.position.x + halfWidth) / cellWidth) + 1;

        int required = (lastCell - firstCell + 1) * petalsPerCell;

        if (ambientSprites.Length < required)

        {

            int previous = ambientSprites.Length;

            Array.Resize(ref ambientSprites, required);

            for (int i = previous; i < required; i++)

            {

                var renderer = new GameObject("World falling blossom", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

                renderer.transform.SetParent(transform, false);

                renderer.sprite = ambientSprite;

                renderer.sharedMaterial = ambientSprites[0].sharedMaterial;

                renderer.sortingOrder = 32760;

                ambientSprites[i] = renderer;

            }

        }

        float time = Time.time;

        for (int i = 0; i < ambientSprites.Length; i++)

        {

            SpriteRenderer renderer = ambientSprites[i];

            renderer.enabled = i < required && !showingCinematic &&

                (activeFocus == null || activeFocus.opponent == null);

            if (!renderer.enabled) continue;

            int cell = firstCell + i / petalsPerCell;

            int petal = i % petalsPerCell;

            float phase = BlossomRandom(cell, petal, 1) * Mathf.PI * 2;

            float speed = Mathf.Lerp(.25f, .9f, BlossomRandom(cell, petal, 2));

            float sway = Mathf.Lerp(.15f, 1.25f, BlossomRandom(cell, petal, 3));

            float frequency = Mathf.Lerp(.28f, 1.15f, BlossomRandom(cell, petal, 4));

            float y = 12f - Mathf.Repeat(BlossomRandom(cell, petal, 5) * 24 + time * speed, 24f);

            float x = cell * cellWidth + BlossomRandom(cell, petal, 6) * cellWidth +

                Mathf.Sin(time * frequency + phase) * sway +

                Mathf.Sin(time * frequency * .47f + phase * 2.3f) * sway * .4f;

            renderer.transform.position = new Vector3(x, y, 0);

            float spin = Mathf.Lerp(-65, 65, BlossomRandom(cell, petal, 7));

            renderer.transform.localRotation = Quaternion.Euler(0, 0,

                phase * Mathf.Rad2Deg + time * spin + Mathf.Sin(time * frequency + phase) * 35);

            float size = Mathf.Lerp(.11f, .24f, BlossomRandom(cell, petal, 8));

            renderer.transform.localScale = new Vector3(size * (.35f + .65f *

                Mathf.Abs(Mathf.Sin(time * frequency * 1.4f + phase))), size, 1);

            renderer.color = new Color(1, 1, 1, Mathf.Clamp01((12f - Mathf.Abs(y)) * .7f) * .8f);

        }

    }



    private static float BlossomRandom(int cell, int petal, uint channel)

    {

        unchecked

        {

            uint value = (uint)cell * 374761393u + (uint)petal * 668265263u + channel * 2246822519u;

            value = (value ^ (value >> 13)) * 1274126177u;

            value ^= value >> 16;

            return (value & 0x00ffffffu) / 16777216f;

        }

    }



    private static float StrikeMotion(float age, float start)

    {

        float t = Mathf.InverseLerp(start - .14f, start + .55f, age);

        return Mathf.Sin(t * Mathf.PI);

    }



    private void DrawDuelEffects(FocusRequest duel, float age)

    {

        HideDuelEffects();

        Vector3 left = DuelPosition(duel.view) + Vector3.up * .16f;

        Vector3 right = DuelPosition(duel.opponent) + Vector3.up * .16f;

        if (age >= FinalExchangeAt && age < ClashAt)

        {

            float elapsed = age - FinalExchangeAt;

            Vector3 center = (left + right) * .5f;

            if (elapsed < .45f)

            {

                DrawDuelTrail(0, left, center, elapsed / .45f, .42f, 1.7f);

                DrawDuelTrail(1, right, center, elapsed / .45f, -.42f, 1.7f);

            }

            else DrawShockwave(center, (elapsed - .45f) / .7f, 2.15f, new Color(1, .78f, .38f));

            return;

        }

        int exchange = Mathf.FloorToInt((age - FirstStrike) / StrikeInterval);

        if (exchange >= 0 && exchange < ExchangeCount)

        {

            float elapsed = age - FirstStrike - exchange * StrikeInterval;

            bool counter = exchange % 2 == 1;

            Vector3 origin = counter ? right : left;

            Vector3 target = counter ? left : right;

            float curve = (counter ? -.48f : .54f) * (1 - .18f * (exchange / 2));

            if (elapsed < .46f)

                DrawDuelTrail(counter ? 1 : 0, origin, target, elapsed / .46f, curve, 1);

            else

                DrawShockwave(target, (elapsed - .46f) / .26f, .52f, DuelColor(counter ? 1 : 0));

            return;

        }



    }



    private static Color DuelColor(int side) =>

        side == 0 ? new Color(.15f, .85f, 1) : new Color(.82f, .38f, 1);



    private void DrawDuelTrail(int side, Vector3 start, Vector3 end, float travel, float curve, float power)

    {

        float head = Mathf.SmoothStep(0, 1, travel);

        for (int layer = 0; layer < 3; layer++)

        {

            LineRenderer line = duelTrails[side, layer];

            if (line == null)

            {

                line = CreateDuelEffect("Duel spell trail", 24, 25001 + layer);

                line.widthCurve = AnimationCurve.EaseInOut(0, .04f, 1, 1);

                duelTrails[side, layer] = line;

            }

            Color color = layer == 2 ? new Color(.94f, .99f, 1) : DuelColor(side);

            color.a = layer == 0 ? .22f : .94f;

            line.startColor = new Color(color.r, color.g, color.b, 0);

            line.endColor = color;

            line.widthMultiplier = power * (layer == 0 ? .32f : layer == 1 ? .15f : .055f);

            line.enabled = true;

            for (int i = 0; i < line.positionCount; i++)

            {

                float t = Mathf.Clamp01(head - .42f * (1 - i / (float)(line.positionCount - 1)));

                Vector3 point = Vector3.Lerp(start, end, t);

                point.y += Mathf.Sin(t * Mathf.PI) * curve;

                line.SetPosition(i, point);

            }

        }

    }



    private void DrawShockwave(Vector3 center, float progress, float radius, Color color)

    {

        if (progress >= 1) return;

        if (duelShockwave == null)

        {

            duelShockwave = CreateDuelEffect("Duel impact ring", 48, 25004);

            duelShockwave.loop = true;

        }

        float size = Mathf.Lerp(.08f, radius, Mathf.Sqrt(progress));

        color.a = 1 - progress;

        duelShockwave.startColor = duelShockwave.endColor = color;

        duelShockwave.widthMultiplier = Mathf.Lerp(.15f, .025f, progress);

        duelShockwave.enabled = true;

        for (int i = 0; i < duelShockwave.positionCount; i++)

        {

            float angle = i * Mathf.PI * 2 / duelShockwave.positionCount;

            duelShockwave.SetPosition(i, center +

                new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * .73f, 0) * size);

        }

    }



    private LineRenderer CreateDuelEffect(string effectName, int points, int order)

    {

        LineRenderer line = Line(effectName, transform, points);

        line.useWorldSpace = true;

        line.sortingOrder = order;

        line.numCapVertices = 4;

        return line;

    }



    private void HideDuelEffects()

    {

        foreach (LineRenderer trail in duelTrails)

            if (trail != null) trail.enabled = false;

        if (duelShockwave != null) duelShockwave.enabled = false;

    }



    private void UpdateBackdrop()

    {

        if (tileWidth <= 0) return;

        Sprite sky = backgroundTiles[0].sprite;

        if (sky != null)

        {

            float height = Mathf.Max(22, sceneCamera.orthographicSize * 2.1f);

            tileScale = height / sky.bounds.size.y;

            tileWidth = sky.bounds.size.x * tileScale;

            foreach (SpriteRenderer tileRenderer in backgroundTiles)

                tileRenderer.transform.localScale = Vector3.one * tileScale;

        }

        float parallax = sceneCamera.transform.position.x * .18f;

        int center = Mathf.FloorToInt((sceneCamera.transform.position.x - parallax) / tileWidth + .5f);

        for (int i = 0; i < backgroundTiles.Length; i++)

        {

            int tile = center + i - 1;

            backgroundTiles[i].transform.position = new Vector3(tile * tileWidth + parallax, sceneCamera.transform.position.y, 1);

            if (bloodSect || ElixirCultivation) backgroundTiles[i].flipX = (tile & 1) != 0;

        }

    }



    private void UpdateSign()

    {

        if (sectSign == null) return;

        var renderer = sectSign.GetComponent<SpriteRenderer>();

        if (renderer == null || renderer.sprite == null) return;

        sectSign.position = sceneCamera.ViewportToWorldPoint(new Vector3(.02f, .98f, 10));

        float width = sceneCamera.orthographicSize * 2 * sceneCamera.aspect * .38f;

        sectSign.localScale = Vector3.one * (width / renderer.sprite.bounds.size.x);

    }



    private Sprite boostMoteSprite;

    private static readonly Color[] BoostColors = {

        Color.red, new Color(1, .55f, .08f), Color.yellow, Color.green,

        Color.cyan, new Color(.25f, .45f, 1), new Color(.86f, .28f, 1)

    };



    private void UpdateBoostMotes(View view, bool visible)

    {

        bool show = visible && view.state.giftBoostSeconds > 0;

        if (view.boostMotes == null && !show) return;

        if (view.boostMotes == null)

        {

            if (boostMoteSprite == null)

            {

                Texture2D white = Texture2D.whiteTexture;

                boostMoteSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height),

                    new Vector2(.5f, .5f), white.width);

            }

            view.boostMotes = new SpriteRenderer[14];

            view.boostTails = new LineRenderer[14];

            for (int i = 0; i < view.boostMotes.Length; i++)

            {

                var mote = new GameObject("Hạt linh khí bảy màu", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

                mote.transform.SetParent(view.root, false);

                mote.sprite = boostMoteSprite;

                mote.sharedMaterial = material;

                mote.transform.localRotation = Quaternion.Euler(0, 0, 45);

                view.boostMotes[i] = mote;

                var tail = new GameObject("Đuôi linh khí", typeof(LineRenderer)).GetComponent<LineRenderer>();

                tail.transform.SetParent(view.root, false);

                tail.sharedMaterial = material;

                tail.useWorldSpace = false;

                tail.positionCount = 6;

                tail.startWidth = .065f;

                tail.endWidth = 0;

                view.boostTails[i] = tail;

            }

        }

        for (int i = 0; i < view.boostMotes.Length; i++)

        {

            SpriteRenderer mote = view.boostMotes[i];

            mote.enabled = show;

            LineRenderer tail = view.boostTails[i];

            tail.enabled = show;

            if (!show) continue;

            float progress = Mathf.Repeat(Time.unscaledTime / 1.35f + i / 14f, 1);

            Vector3 center = view.body.transform.localPosition;

            mote.transform.localPosition = center + BoostMoteOffset(i, progress);

            mote.transform.localScale = Vector3.one * Mathf.Lerp(.09f, .035f, progress);

            Color tint = BoostColors[i % BoostColors.Length];

            tint.a = Mathf.Clamp01((1 - progress) * 4);

            mote.color = tint;

            mote.sortingOrder = view.body.sortingOrder + 5;

            tail.sortingOrder = mote.sortingOrder - 1;

            tail.startColor = tint;

            tail.endColor = new Color(tint.r, tint.g, tint.b, 0);

            for (int point = 0; point < tail.positionCount; point++)

            {

                float earlier = Mathf.Max(0, progress - point * .045f);

                tail.SetPosition(point, center + BoostMoteOffset(i, earlier));

            }

        }

    }



    private static Vector3 BoostMoteOffset(int index, float progress)

    {

        float angle = index * 2.4f + progress * 1.8f;

        float radius = Mathf.Lerp(1.4f, 0, progress);

        return new Vector3(Mathf.Cos(angle) * radius, .03f + Mathf.Sin(angle) * radius * .7f, 0);

    }



    private Vector3 previousCullCamera;

    private bool cullCameraReady;

    private Vector3 cullCameraVelocity;

    private int cullCameraFrame=-1;

    private bool PrepareOffscreenView(Vector3 anchor)

    {

        if(cullCameraFrame!=Time.frameCount)

        {

            Vector3 current=sceneCamera.transform.position;

            cullCameraVelocity=cullCameraReady?(current-previousCullCamera)/Mathf.Max(.001f,Time.unscaledDeltaTime):Vector3.zero;

            previousCullCamera=current;cullCameraReady=true;cullCameraFrame=Time.frameCount;

        }

        Vector3 point=sceneCamera.WorldToViewportPoint(anchor-cullCameraVelocity*2);

        bool approaching=point.x>-.22f&&point.x<1.22f&&point.y>-.12f&&point.y<1.2f;

        return approaching || (activeFocus!=null && Vector2.Distance(anchor,activeFocus.view.home)<4);

    }



    private void UpdateAlchemyCauldron(View view, bool visible)

    {

        if (!ElixirCultivation) return;

        if (view.alchemyCauldron == null)

        {

            Sprite sprite = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/DanKhe/LoDinh");

            if (sprite == null) return;

            var obj = new GameObject("Lô đỉnh luyện đan", typeof(SpriteRenderer));

            obj.transform.SetParent(view.root, false);

            view.alchemyCauldron = obj.GetComponent<SpriteRenderer>();

            view.alchemyCauldron.sprite = sprite;

            view.alchemyCauldron.sharedMaterial = material;

            obj.transform.localScale = Vector3.one * (.48f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));

        }

        view.alchemyCauldron.enabled = visible;

        view.alchemyCauldron.transform.localPosition = view.body.transform.localPosition + Vector3.down * .65f;

        view.alchemyCauldron.sortingLayerID = view.body.sortingLayerID;

        view.alchemyCauldron.sortingOrder = view.body.sortingOrder + 2;

        view.alchemyCauldron.color = view.body.color;

    }



    private void UpdateCultivationFx(View view, Vector3 seat, bool visible, bool fighter)

    {

        if (view.cultivationEffect == null)

        {

            if (!visible || cultivationFx == null) return;

            // Keep the effect outside the character root, which is disabled offscreen.

            GameObject effect = Instantiate(cultivationFx, transform);

            view.cultivationEffect = effect.transform;

            view.cultivationEffect.localRotation = Quaternion.Euler(38, 0, 0);

            if (!bloodSect && !ElixirCultivation)

            {

                Transform groundMap = effect.transform.Find("GroundMap");

                if (groundMap != null) groundMap.gameObject.SetActive(false);

                Transform groundGlow = effect.transform.Find("GroundGlow");

                if (groundGlow != null) groundGlow.gameObject.SetActive(false);

                view.cultivationGround = CreateCultivationGround();

            }

            if (ElixirCultivation)

            {

                foreach (Transform child in effect.GetComponentsInChildren<Transform>(true))

                    if (child.name == "Distortion") child.gameObject.SetActive(false);

            }

            view.cultivationRenderers = effect.GetComponentsInChildren<ParticleSystemRenderer>(true);

            foreach (ParticleSystem particle in effect.GetComponentsInChildren<ParticleSystem>(true))

            {

                if (ElixirCultivation && !particle.gameObject.activeInHierarchy) continue;

                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = particle.main;

                // The original six-second loop leaves a gap after the shield particles expire.

                if (bloodSect || ElixirCultivation)

                {

                    main.simulationSpace = ParticleSystemSimulationSpace.Local;

                    ExtendBloodBursts(particle, main.duration, main.startLifetime.constantMin);

                }

                else

                {

                    main.duration = 2.5f;

                }

                if (ElixirCultivation && particle.name == "Trail")

                {

                    var emission = particle.emission;

                    var rate = emission.rateOverTime;

                    rate.curveMultiplier *= 3f;

                    emission.rateOverTime = rate;

                    for (int b = 0; b < emission.burstCount; b++)

                    {

                        var burst = emission.GetBurst(b);

                        var count = burst.count;

                        count.curveMultiplier *= 3f;

                        burst.count = count;

                        emission.SetBurst(b, burst);

                    }

                    main.maxParticles = Mathf.Max(main.maxParticles * 3, 120);

                    var noise = particle.noise;

                    noise.enabled = true;

                    noise.separateAxes = true;

                    noise.strengthX = .65f;

                    noise.strengthY = .8f;

                    noise.strengthZ = .65f;

                    noise.frequency = .8f;

                    noise.scrollSpeed = .7f;

                }

                main.stopAction = ParticleSystemStopAction.None;

                main.startDelay = 0;

                main.loop = true;

                main.prewarm = true;

                main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;

                particle.Play(false);

            }

        }



        float scale = fighter ? .58f : 1;

        view.cultivationEffect.position = seat + Vector3.down * (.56f * scale);

        float effectScale = bloodSect ? .48f * 1.2f : .48f;

        view.cultivationEffect.localScale = Vector3.one * (effectScale * scale);

        if (bloodSect)

        {

            float angle = Mathf.Repeat(Time.time * 24f, 360f);

            view.cultivationEffect.localRotation = Quaternion.Euler(38, 0, 0) *

                Quaternion.AngleAxis(angle, Vector3.up);

        }

        if (view.cultivationGround != null)

        {

            view.cultivationGround.transform.position = view.cultivationEffect.position + Vector3.down * (.08f * scale);

            view.cultivationGround.transform.localScale = new Vector3(1.62f, .70f, 1) * scale;

            view.cultivationGround.sortingLayerID = view.body.sortingLayerID;

            view.cultivationGround.sortingOrder = fighter ? 24998 : view.body.sortingOrder - 2;

        }

        foreach (ParticleSystemRenderer renderer in view.cultivationRenderers)

        {

            renderer.sortingLayerID = view.body.sortingLayerID;

            renderer.sortingOrder = ElixirCultivation && renderer.name == "SubGlow"

                ? (fighter ? 25001 : view.body.sortingOrder + 1)

                : (fighter ? 24999 : view.body.sortingOrder - 1);

        }

    }



    private static void ExtendBloodBursts(ParticleSystem particle, float duration, float lifetime)

    {

        var emission = particle.emission;

        for (int i = 0; i < emission.burstCount; i++)

        {

            ParticleSystem.Burst burst = emission.GetBurst(i);

            float remaining = duration - burst.time;

            if (remaining <= 0) continue;

            float interval = Mathf.Max(.05f, lifetime * .65f);

            if (burst.cycleCount > 1 && burst.repeatInterval > 0)

                interval = Mathf.Min(interval, burst.repeatInterval);

            burst.cycleCount = Mathf.CeilToInt(remaining / interval);

            burst.repeatInterval = remaining / burst.cycleCount;

            emission.SetBurst(i, burst);

        }

    }



    private SpriteRenderer CreateCultivationGround()

    {

        if (cultivationGroundSprite == null)

        {

            const int size = 64;

            cultivationGroundTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);

            cultivationGroundTexture.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)

            for (int x = 0; x < size; x++)

            {

                var point = new Vector2(x + .5f, y + .5f) * (2f / size) - Vector2.one;

                float fade = 1 - Mathf.SmoothStep(0, 1, point.magnitude);

                pixels[y * size + x] = new Color32(160, 228, 255, (byte)(fade * 178));

            }

            cultivationGroundTexture.SetPixels32(pixels);

            cultivationGroundTexture.Apply(false, true);

            cultivationGroundSprite = Sprite.Create(cultivationGroundTexture,

                new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);

        }



        var ground = new GameObject("Sakura ground glow", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        ground.transform.SetParent(transform, false);

        ground.sharedMaterial = material;

        ground.sprite = cultivationGroundSprite;

        return ground;

    }



    private LineRenderer Line(string name, Transform parent, int points)

    {

        var line = new GameObject(name, typeof(LineRenderer)).GetComponent<LineRenderer>();

        line.transform.SetParent(parent, false);

        line.sharedMaterial = material;

        line.useWorldSpace = false;

        line.positionCount = points;

        line.alignment = LineAlignment.View;

        line.textureMode = LineTextureMode.Stretch;

        return line;

    }



    private TMP_FontAsset nameFont;

    private Texture2D nameplateTexture;

    private Texture2D beeEmojiTexture;



    private Text Label(string name, int size, Vector2 dimensions)

    {

        Text label = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();

        label.transform.SetParent(canvas.transform, false);

        label.font = font;

        label.fontSize = size;

        label.fontStyle = FontStyle.Bold;

        label.color = new Color32(17, 48, 64, 255);

        label.alignment = TextAnchor.MiddleCenter;

        label.supportRichText = false;

        label.raycastTarget = false;

        label.rectTransform.sizeDelta = dimensions;

        return label;

    }



    private void Place(RectTransform rect, Vector3 position)

    {

        Vector3 point = sceneCamera.WorldToViewportPoint(position);

        rect.anchorMin = rect.anchorMax = new Vector2(point.x, point.y);

        rect.anchoredPosition = Vector2.zero;

    }



}

