using System;

using System.Collections;

using System.Collections.Generic;

using System.IO;

using System.Linq;

using UnityEngine;

using UnityEngine.Networking;

using UnityEngine.InputSystem;

using UnityEngine.SceneManagement;

using UnityEngine.UI;

using UnityEngine.Video;



public sealed class SectBattle : MonoBehaviour

{

    [Serializable] private sealed class Config { public string url; public string token; }

    [Serializable] private sealed class Roster { public DiscipleState[] disciples; }

    private sealed class Fighter

    {

        public DiscipleState state;

        public bool elixir;

        public int factionSide = -1;

        public string sect;

        public bool thanhDiem;

        public int danFireTurns;

        public double danFireDamage;

        public Fighter danFireSource;

        public Image shieldFill;

        public Image portrait;

        public Image body;

        public Sprite idleSprite;

        public float ready;

        public double hp;

        public double maxHp;

        public bool demonBody;

        public bool usedThaoMoc;

        public bool thaoMocBuff;

        public bool usedHuyetThu;

        public int weakenedAttacks;

        public int slowedAttacks;

        public CultivationEquipment.Effects equipment = new CultivationEquipment.Effects();

        public Image healthFill;

        public Text healthText;

    }



    private bool danHoaImpactPlaying;

    private readonly List<Fighter>[] teams = { new List<Fighter>(), new List<Fighter>() };

    private readonly string[] names = { "Linh Khê Tông", "Huyết Khê Tông" };

    private readonly Color[] colors = { Color.cyan, new Color(1, .3f, .32f) };

    private RectTransform frame;

    private TMPro.TextMeshProUGUI title;

    private Font uiFont;

    private TMPro.TMP_SpriteAsset beeSpriteAsset;

    private Material beeSpriteMaterial;

    private bool arenaAcceptsComments;

    private CultivationVoice voice;

    private CultivationChat arenaChat;

    private RectTransform participantPanel;

    private float participantUntil;

    private RectTransform rewardsPanel;

    private RectTransform matchesPanel;

    private float matchesBlend;

    private string currentMatchRound;

    private sealed class ArenaMatchEntry

    {

        public Fighter first;

        public Fighter second;

        public Fighter winner;

        public bool fighting;

    }

    private readonly List<ArenaMatchEntry> roundMatches = new List<ArenaMatchEntry>();

    private float rewardsBlend;

    private string activeArenaPopup;

    private readonly Queue<string> arenaPopupQueue = new Queue<string>();

    private float participantBlend;

    private TMPro.TMP_FontAsset participantBodyFont;

    private TMPro.TMP_FontAsset participantHeadingFont;

    private RectTransform waitingFloor;

    private sealed class WaitingChatBubble

    {

        public Fighter fighter;

        public RectTransform root;

        public TMPro.TextMeshProUGUI text;

        public float until;

    }

    private readonly Dictionary<string, WaitingChatBubble> waitingBubbles = new Dictionary<string, WaitingChatBubble>(StringComparer.OrdinalIgnoreCase);



    public static string ReturnScene { get; set; } = "LinhKheTong";

    private bool leaving;

    private AudioSource countdownAudio;

    private AudioSource arenaMusicSource;

    private readonly List<CultivationGame> pausedMusicOwners = new List<CultivationGame>();



    private void StartArenaMusic()

    {

        var clip = MobileDownloadArt.Load<AudioClip>("Shared/Cultivation/Audio/AncientBridgeMusic");

        if (clip == null) return;

        foreach (CultivationGame game in UnityEngine.Object.FindObjectsByType<CultivationGame>())

        {

            game.PauseMusicForArena(true);

            pausedMusicOwners.Add(game);

        }

        arenaMusicSource = gameObject.AddComponent<AudioSource>();

        arenaMusicSource.playOnAwake = false;

        arenaMusicSource.spatialBlend = 0;

        arenaMusicSource.loop = true;

        arenaMusicSource.volume = .18f;

        arenaMusicSource.clip = clip;

        arenaMusicSource.Play();

    }



    private AudioSource skillVoiceAudio;

    private AudioSource skillSfxAudio;



    private void PlaySkillAudio(ref AudioSource source, string resource)

    {

        var clip = MobileDownloadArt.Load<AudioClip>("Shared/Cultivation/Audio/" + resource);

        if (clip == null) return;

        if (source == null)

        {

            source = gameObject.AddComponent<AudioSource>();

            source.playOnAwake = false;

            source.spatialBlend = 0;

            source.volume = .85f;

        }

        source.Stop();

        source.clip = clip;

        source.Play();

    }

    private Fighter duelFirst;

    private Fighter duelSecond;

    private Fighter duelWinner;

    private Fighter lastLoser;

    private RenderTexture arenaVideoTexture;

    private TMPro.TMP_FontAsset arenaNameFont;

    private readonly Dictionary<string, Sprite> castingSprites = new Dictionary<string, Sprite>();

    [SerializeField] private bool loiDai;

    public static bool SoloActive { get; private set; }

    private static DiscipleState soloFirst, soloSecond;

    private static int soloFirstSide, soloSecondSide;

    private static bool soloFirstElixir, soloSecondElixir;

    private bool soloSession;

    private static Action<string> pendingSoloResult;

    private static bool pendingMasterContest;

    private Action<string> soloResult;

    private string completedSoloWinner;

    private bool masterContest;

    private float arenaClock;

    private float arenaSpeed = 1;

    private float ArenaTime => arenaClock;

    private Fighter decisiveLoser;

    public static bool BeginSolo(DiscipleState first, DiscipleState second, bool blood,

        Action<string> onResult = null, bool sectMasterContest = false, bool? opponentBlood = null, bool elixir = false, bool? opponentElixir = null)

    {

        if (SoloActive || first == null || second == null || first.userId == second.userId ||

            !Application.CanStreamedLevelBeLoaded("LoiDaiChien")) return false;

        soloFirst = JsonUtility.FromJson<DiscipleState>(JsonUtility.ToJson(first));

        soloSecond = JsonUtility.FromJson<DiscipleState>(JsonUtility.ToJson(second));

        soloFirstElixir = elixir;

        soloSecondElixir = opponentElixir ?? elixir;

        soloFirstSide = blood ? 1 : 0;

        soloSecondSide = (opponentBlood ?? blood) ? 1 : 0;

        pendingSoloResult = onResult;

        pendingMasterContest = sectMasterContest;

        SoloActive = true;

        foreach (CultivationVoice speaker in UnityEngine.Object.FindObjectsByType<CultivationVoice>())

            speaker.StopIdleChatter();

        try { SceneManager.LoadSceneAsync("LoiDaiChien", LoadSceneMode.Additive); }

        catch { SoloActive = false; throw; }

        return true;

    }

    private static readonly Vector2 SoloArenaCenter = new Vector2(0, 210);

    private const int ArenaTeamSize = 32;

    private bool skipArenaDuel;

    private int arenaDuelStartFrame;

    private readonly List<Coroutine> arenaStrikes = new List<Coroutine>();



    private void Update()

    {

        arenaClock += Time.unscaledDeltaTime * arenaSpeed;

        UpdateParticipantPanel();

        UpdateWaitingChatBubbles();

        if (arenaArchiveReady && !arenaArchiveSyncing && arenaArchiveRevision > arenaArchiveAcknowledged &&

            Time.realtimeSinceStartup >= nextArenaArchiveSync)

            StartCoroutine(SyncArenaArchive(false));

        if (Application.isFocused && loiDai && !soloSession &&

            Keyboard.current?.dKey.wasPressedThisFrame == true)

            OnArenaComment("simulation:ds", "Giả lập", "ds");

        if (Application.isFocused && loiDai && !soloSession &&

            Keyboard.current?.bKey.wasPressedThisFrame == true)

            OnArenaComment("simulation:bang", "Giả lập", "bảng");

        if (Application.isFocused && loiDai && !soloSession &&

            Keyboard.current?.qKey.wasPressedThisFrame == true)

            OnArenaComment("simulation:qua", "Giả lập", "q");

        if (loiDai && duelFirst != null && Time.frameCount > arenaDuelStartFrame &&

            (Keyboard.current?.enterKey.wasPressedThisFrame == true ||

             Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true))

            skipArenaDuel = true;

        if (!leaving && Application.isFocused && loiDai && Keyboard.current?.f8Key.wasPressedThisFrame == true &&

            Application.CanStreamedLevelBeLoaded("LinhKheTong"))

        {

            leaving = true;

            CloseArenaPanels();

            SceneManager.LoadSceneAsync("LinhKheTong", LoadSceneMode.Single);

            return;

        }

        if (!leaving && Keyboard.current?.escapeKey.wasPressedThisFrame == true)

        {

            leaving = true;

            if (soloSession) SceneManager.UnloadSceneAsync(gameObject.scene);

            else SceneManager.LoadSceneAsync(ReturnScene);

        }

    }



    private IEnumerator Start()

    {

        soloSession = SoloActive && soloFirst != null && soloSecond != null;

        if (soloSession)

        {

            loiDai = true;

            soloResult = pendingSoloResult;

            masterContest = pendingMasterContest;

            pendingSoloResult = null;

        }

        Application.runInBackground = true;

        StartArenaMusic();

        var canvas = new GameObject("Đại Chiến", typeof(Canvas), typeof(CanvasScaler));

        SceneManager.MoveGameObjectToScene(canvas, gameObject.scene);

        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        if (soloSession) canvas.GetComponent<Canvas>().sortingOrder = 30000;

        var scaler = canvas.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        Vector2 resolution = new Vector2(1080, 1920);

        scaler.referenceResolution = resolution;

        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Transform battleParent = canvas.transform;

        if (loiDai)

        {

            var black = Box("Solo screen cover", canvas.transform, Vector2.zero, Vector2.zero);

            black.anchorMin = Vector2.zero;

            black.anchorMax = Vector2.one;

            black.sizeDelta = Vector2.zero;

            black.gameObject.AddComponent<Image>().color = Color.black;

            var viewport = Box("Fixed portrait solo viewport", canvas.transform, Vector2.zero, resolution);

            viewport.gameObject.AddComponent<Image>().color = Color.black;

            viewport.gameObject.AddComponent<RectMask2D>();

            battleParent = viewport;

        }

        frame = Box("Khung chiến đấu", battleParent, Vector2.zero, resolution);

        frame.gameObject.AddComponent<Image>().color = Color.black;

        var backdrop = Box("Chiến trường", frame, Vector2.zero, frame.sizeDelta).gameObject.AddComponent<Image>();

        backdrop.sprite = MobileDownloadArt.Load<Sprite>(loiDai ? "Shared/Cultivation/SoloPortraitBackground" : "Shared/Cultivation/TongMonBattlefield");

        var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();

        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        if (backdrop.sprite != null) fit.aspectRatio = backdrop.sprite.rect.width / backdrop.sprite.rect.height;

        frame.gameObject.AddComponent<RectMask2D>();

        // Portrait arena uses its matching portrait background.

        title = Box("Thông báo", frame, new Vector2(0, loiDai ? 805 : 775), new Vector2(1000, loiDai ? 110 : 235)).gameObject.AddComponent<TMPro.TextMeshProUGUI>();

        uiFont = MobileDownloadArt.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold") ??

            MobileDownloadArt.Load<Font>("Shared/Cultivation/Fonts/LiberationSans");

        if (uiFont == null)

        {

            Debug.LogError("Thiếu font TTF nhúng cho lôi đài.");

            yield break;

        }

        arenaNameFont = TMPro.TMP_FontAsset.CreateFontAsset(uiFont);

        title.font = arenaNameFont;

        title.spriteAsset = BeeSpriteAsset();

        title.richText = false;

        title.tintAllSprites = false;

        title.fontSize = 48;

        title.alignment = TMPro.TextAlignmentOptions.Center;

        title.color = Color.white;

        title.outlineColor = new Color32(8, 12, 22, 255);

        title.outlineWidth = .15f;

        voice = gameObject.AddComponent<CultivationVoice>();

        if (loiDai && !soloSession)

        {

            arenaChat = gameObject.AddComponent<CultivationChat>();

            arenaChat.CommentReceived += OnArenaComment;

        }

        title.text = "Đang tải đội hình…";

        if (soloSession)

        {

            var first = new Fighter { state = soloFirst, elixir = soloFirstElixir };

            var second = new Fighter { state = soloSecond, elixir = soloSecondElixir };

            teams[soloFirstSide].Add(first);

            teams[soloSecondSide].Add(second);

            soloFirst = soloSecond = null;

            var winners = new List<Fighter>();

            yield return Duel(first, second, masterContest ? "TRANH ĐOẠT CHƯỞNG MÔN" : "SOLO", winners);

            completedSoloWinner = winners.Count > 0 ? winners[0].state.userId : null;

            leaving = true;

            SceneManager.UnloadSceneAsync(gameObject.scene);

            yield break;

        }

        string path = Path.Combine(Application.persistentDataPath, "cultivation-server.json");

        Config config = null;

        try { if (File.Exists(path)) config = JsonUtility.FromJson<Config>(File.ReadAllText(path)); }

        catch (Exception error) { Debug.LogWarning(error.Message); }

        if (config == null || !Uri.TryCreate(config.url, UriKind.Absolute, out Uri server) ||

            server.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(config.token))

        {

            title.text = "Thiếu cấu hình server tu vi";

            yield break;

        }



        if (loiDai)

        {

            var candidates = new List<Fighter>();

            foreach (string sect in new[] { "linhkhe", "huyetkhe", "dankhe" })

            {

                using var request = new UnityWebRequest(config.url.TrimEnd('/') + "/sync/" + sect, "POST");

                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{}"));

                request.downloadHandler = new DownloadHandlerBuffer();

                request.SetRequestHeader("Authorization", "Bearer " + config.token);

                request.SetRequestHeader("Content-Type", "application/json");

                request.timeout = 10;

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)

                {

                    title.text = "Không tải được BXH " + sect + ". Chưa lập giải.";

                    yield break;

                }

                var roster = JsonUtility.FromJson<Roster>(request.downloadHandler.text);

                foreach (var state in roster?.disciples ?? Array.Empty<DiscipleState>())

                    if (state != null && state.IsValid() && !state.IsSimulation)

                        candidates.Add(new Fighter { state = state, sect = sect,

                            factionSide = sect == "huyetkhe" ? 1 : 0, elixir = sect == "dankhe" });

            }

            // Admission follows the global combat-power leaderboard, without sect/role quotas.

            var selected = candidates.GroupBy(f => f.state.userId, StringComparer.OrdinalIgnoreCase)

                .Select(g => g.OrderByDescending(f => CultivationSiege.CombatPower(f.state)).First())

                .OrderByDescending(f => CultivationSiege.CombatPower(f.state))

                .ThenBy(f => f.state.userId, StringComparer.Ordinal).Take(ArenaTeamSize).ToList();

            // Seed by realm and stage; EXP and combat power break ties deterministically.

            var seeded = selected.OrderByDescending(f => f.state.realm).ThenByDescending(f => f.state.stage)

                .ThenByDescending(f => f.state.Progress).ThenByDescending(f => CultivationSiege.CombatPower(f.state))

                .ThenBy(f => f.state.userId, StringComparer.Ordinal).ToList();

            var slots = ArenaSeedOrder(Mathf.NextPowerOfTwo(Math.Max(2, seeded.Count)));

            for (int i = 0; i < slots.Count; i += 2)

            {

                Fighter left = slots[i] <= seeded.Count ? seeded[slots[i]-1] : null;

                Fighter right = slots[i+1] <= seeded.Count ? seeded[slots[i+1]-1] : null;

                // A missing seed is a bye. Put bye recipients at the end of the opening round.

                if (left != null && right != null) { teams[0].Add(left); teams[1].Add(right); }

            }

            foreach (int seed in slots)

                if (seed <= seeded.Count)

                {

                    var fighter = seeded[seed-1];

                    if (!teams[0].Contains(fighter) && !teams[1].Contains(fighter)) teams[0].Add(fighter);

                }

            names[0] = "Nhánh trái"; names[1] = "Nhánh phải";

        }

        else

        {

        for (int side = 0; side < 2; side++)

        {

            using var request = new UnityWebRequest(config.url.TrimEnd('/') + "/sync/" +

                (side == 0 ? "linhkhe" : "huyetkhe"), "POST");

            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{}"));

            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Authorization", "Bearer " + config.token);

            request.SetRequestHeader("Content-Type", "application/json");

            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)

            {

                title.text = "Không tải được đội hình " + names[side];

                yield break;

            }

            var roster = JsonUtility.FromJson<Roster>(request.downloadHandler.text);

            var eligible = (roster?.disciples ?? Array.Empty<DiscipleState>()).Where(state =>

                state != null && state.IsValid() && (state.innerSect || state.position != SectPosition.Disciple))

                .OrderByDescending(state => state.position).ThenByDescending(state => state.realm)

                .ThenByDescending(state => state.stage);

            IEnumerable<DiscipleState> lineup = loiDai ? eligible.Where(state => !state.IsSimulation)

                .OrderByDescending(CultivationSiege.CombatPower)

                .ThenBy(state => state.userId, StringComparer.Ordinal)

                .Take(ArenaTeamSize) : eligible;

            foreach (var state in lineup)

            {

                var recruited = new Fighter { state = state, hp = CultivationSiege.MaxBattleHealth(state), maxHp = CultivationSiege.MaxBattleHealth(state) };

                recruited.equipment.Reset(state,recruited.maxHp,ArenaTime);

                teams[side].Add(recruited);

            }

        }

        }

        if (teams.Any(team => team.Count == 0))

        {

            title.text = loiDai ? "Cần ít nhất 2 tu sĩ trong BXH toàn server" : "Cần tu sĩ đủ điều kiện ở cả hai tông";

            yield break;

        }



        arenaProgressConfig = config;

        if (!loiDai)

        {

            Show("ĐẠI CHIẾN TÔNG MÔN");

            yield return new WaitForSecondsRealtime(3);

            for (int side = 0; side < 2; side++)

            {

                Show(names[side] + " xuất chiến\n" + teams[side].Count + " tu sĩ");

                yield return new WaitForSecondsRealtime(3);

                foreach (var fighter in teams[side].OrderByDescending(entry => entry.state.position))

                {

                    if (fighter.state.position == SectPosition.Disciple) continue;

                    var portrait = Portrait(fighter, side, Vector2.zero, 650);

                    Show(fighter.state.Title + " " + fighter.state.displayName + "\n" + fighter.state.Rank);

                    yield return new WaitForSecondsRealtime(4);

                    Destroy(portrait.gameObject);

                }

            }

        }

        if (loiDai)

        {

            yield return RunArena();

            yield break;

        }

        for (int side = 0; side < 2; side++) Deploy(side);

        Show("KHAI CHIẾN");

        yield return new WaitForSecondsRealtime(2);

        while (teams.All(team => team.Any(fighter => fighter.hp > 0)))

        {

            title.text = names[0] + "  " + Alive(0) + "     •     " + Alive(1) + "  " + names[1];

            for (int side = 0; side < 2; side++)

                foreach (var fighter in teams[side])

                {

                    CultivationEquipment.Tick(fighter.state,fighter.equipment,ref fighter.hp,fighter.maxHp,ArenaTime);

                    if (fighter.hp <= 0 || ArenaTime < fighter.ready) continue;

                    var target = teams[1 - side].FirstOrDefault(other => other.hp > 0);

                    if (target == null) break;

                    fighter.ready = ArenaTime + CultivationSiege.AttackInterval(fighter.state);

                    StartCoroutine(Strike(fighter, target, side));

                }

            yield return null;

        }

        Show(Alive(0) == 0 && Alive(1) == 0 ? "Hai tông hòa trận" :

            names[Alive(0) > 0 ? 0 : 1] + " chiến thắng!" +

            (loiDai ? "\nCòn " + Mathf.Max(Alive(0), Alive(1)) + " tu sĩ" : ""));

    }



    private void StartArenaBackground()

    {

        var clip = MobileDownloadArt.Load<VideoClip>("Shared/Cultivation/LoiDaiOriginal");

        if (clip == null) return;



        var video = Box("Nền video lôi đài", frame, Vector2.zero, frame.sizeDelta)

            .gameObject.AddComponent<RawImage>();

        video.raycastTarget = false;

        video.enabled = false;

        float aspect = clip.height > 0 ? (float)clip.width / clip.height : 16f / 9;

        Vector2 bounds = frame.sizeDelta;

        video.rectTransform.sizeDelta = bounds.x / bounds.y > aspect

            ? new Vector2(bounds.x, bounds.x / aspect)

            : new Vector2(bounds.y * aspect, bounds.y);



        var player = video.gameObject.AddComponent<VideoPlayer>();

        player.playOnAwake = false;

        player.clip = clip;

        player.isLooping = true;

        player.audioOutputMode = VideoAudioOutputMode.None;

        arenaVideoTexture = new RenderTexture((int)clip.width, (int)clip.height, 0);

        player.renderMode = VideoRenderMode.RenderTexture;

        player.targetTexture = arenaVideoTexture;

        video.texture = arenaVideoTexture;

        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;

        player.skipOnDrop = true;

        player.waitForFirstFrame = true;

        player.sendFrameReadyEvents = true;

        player.frameReady += (source, frameIndex) =>

        {

            video.enabled = true;

            source.sendFrameReadyEvents = false;

        };

        player.errorReceived += (source, message) =>

        {

            video.enabled = false;

            Debug.LogWarning("Video nền lôi đài: " + message);

        };

        player.Play();

    }



    private void OnDestroy()

    {

        if (arenaMusicSource != null) arenaMusicSource.Stop();

        foreach (CultivationGame owner in pausedMusicOwners)

            if (owner != null) owner.PauseMusicForArena(false);

        pausedMusicOwners.Clear();

        if (arenaChat != null) arenaChat.CommentReceived -= OnArenaComment;

        if (soloSession)

        {

            SoloActive = false;

            soloFirst = soloSecond = null;

            soloResult?.Invoke(completedSoloWinner);

        }

        if (fireworksSprite != null) Destroy(fireworksSprite);

        if (fireworksTexture != null) Destroy(fireworksTexture);

        if (finalCinematicTexture != null) Destroy(finalCinematicTexture);

        if (beeSpriteAsset != null) Destroy(beeSpriteAsset);

        if (beeSpriteMaterial != null) Destroy(beeSpriteMaterial);

        if (arenaVideoTexture != null) Destroy(arenaVideoTexture);

        if (participantBodyFont != null) Destroy(participantBodyFont);

        if (participantHeadingFont != null) Destroy(participantHeadingFont);

        if (arenaNameFont != null) Destroy(arenaNameFont);

        foreach (var sprite in castingSprites.Values) if (sprite != null) Destroy(sprite);

    }



    [Serializable] private sealed class SavedArenaParticipant

    {

        public DiscipleState state;

        public int side;

        public double power;

        public string sect;

        public int factionSide;

        public bool elixir;

    }

    [Serializable] private sealed class SavedArenaPair { public string first; public string second; }

    [Serializable] private sealed class SavedArenaMatch

    {

        public string stage;

        public string first;

        public string second;

        public string winner;

    }

    [Serializable] private sealed class SavedArenaRank

    {

        public string userId;

        public string name;

        public int side;

        public int rank;

    }

    [Serializable] private sealed class SavedArenaDraw { public string stage; public string[] entrants; }

    [Serializable] private sealed class SavedArenaRun

    {

        public bool newTournament;

        public List<SavedArenaDraw> roundDraws = new List<SavedArenaDraw>();

        public string tournamentId;

        public string eventDate;

        public string status;

        public List<SavedArenaParticipant> participants = new List<SavedArenaParticipant>();

        public List<SavedArenaPair> openingPairs = new List<SavedArenaPair>();

        public List<SavedArenaMatch> matches = new List<SavedArenaMatch>();

        public List<SavedArenaRank> rankings = new List<SavedArenaRank>();

    }

    [Serializable] private sealed class ArenaArchiveEnvelope { public SavedArenaRun run; }

    private Config arenaProgressConfig;

    private SavedArenaRun arenaArchive;

    private bool arenaArchiveReady;

    private bool arenaArchiveSyncing;

    private int arenaArchiveRevision;

    private int arenaArchiveAcknowledged = -1;

    private float nextArenaArchiveSync;

    private TMPro.TextMeshProUGUI arenaAwardStatus;

    private string ArenaArchivePath => Path.Combine(Application.persistentDataPath, "arena-history", arenaArchive.eventDate + ".json");



    private void SaveArenaArchive()

    {

        Directory.CreateDirectory(Path.GetDirectoryName(ArenaArchivePath));

        string temporary = ArenaArchivePath + ".tmp";

        File.WriteAllText(temporary, JsonUtility.ToJson(arenaArchive, true));

        if (File.Exists(ArenaArchivePath)) File.Copy(ArenaArchivePath, ArenaArchivePath + ".bak", true);

        File.Copy(temporary, ArenaArchivePath, true);

        File.Delete(temporary);

    }



    private IEnumerator PrepareArenaArchive()

    {

        string date = VietnamOpeningTime(DateTimeOffset.UtcNow).ToString("yyyy-MM-dd");

        string path = Path.Combine(Application.persistentDataPath, "arena-history", date + "-global32-seeded.json");

        try

        {

            if (File.Exists(path)) arenaArchive = JsonUtility.FromJson<SavedArenaRun>(File.ReadAllText(path));

        }

        catch (Exception error) when (error is IOException || error is ArgumentException) { Debug.LogWarning(error.Message); }

        if (arenaArchive != null && arenaArchive.status == "completed")

        {

            // Keep the finished record; a new entry starts a separate tournament.

            string completed = Path.Combine(Path.GetDirectoryName(path), date + "-" + arenaArchive.tournamentId + ".json");

            try { File.WriteAllText(completed, JsonUtility.ToJson(arenaArchive, true)); }

            catch (IOException error) { Debug.LogWarning(error.Message); }

            arenaArchive = null;

        }

        if (arenaArchive == null || arenaArchive.eventDate != date || arenaArchive.participants == null || arenaArchive.participants.Count < 2)

        {

            arenaArchive = new SavedArenaRun { newTournament = true, tournamentId = Guid.NewGuid().ToString("N"), eventDate = date, status = "running" };

            var ordered = new[] { new List<Fighter>(teams[0]), new List<Fighter>(teams[1]) };

            for (int side = 0; side < 2; side++)

                foreach (Fighter fighter in ordered[side])

                    arenaArchive.participants.Add(new SavedArenaParticipant { side = side,

                        state = JsonUtility.FromJson<DiscipleState>(JsonUtility.ToJson(fighter.state)),

                        power = CultivationSiege.CombatPower(fighter.state), sect = fighter.sect,

                        factionSide = fighter.factionSide, elixir = fighter.elixir });

            for (int i = 0; i < Math.Max(ordered[0].Count, ordered[1].Count); i++)

                arenaArchive.openingPairs.Add(new SavedArenaPair {

                    first = i < ordered[0].Count ? ordered[0][i].state.userId : "",

                    second = i < ordered[1].Count ? ordered[1][i].state.userId : "" });

        }

        arenaArchiveRevision = 1;

        SaveArenaArchive();

        while (!arenaArchiveReady)

        {

            title.text = "Đang lưu đội hình và lịch sử giải lên server…";

            yield return SyncArenaArchive(true);

            if (!arenaArchiveReady) yield return new WaitForSecondsRealtime(3);

        }

        teams[0].Clear(); teams[1].Clear();

        foreach (SavedArenaParticipant participant in arenaArchive.participants)

            teams[participant.side].Add(new Fighter { state = participant.state, sect = participant.sect, factionSide = participant.factionSide, elixir = participant.elixir });

    }



    private IEnumerator SyncArenaArchive(bool initializing)

    {

        if (arenaArchiveSyncing || arenaArchive == null || arenaProgressConfig == null) yield break;

        arenaArchiveSyncing = true;

        int sentRevision = arenaArchiveRevision;

        try

        {

            using var request = new UnityWebRequest(arenaProgressConfig.url.TrimEnd('/') + "/arena/sync", "POST");

            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ArenaArchiveEnvelope { run = arenaArchive })));

            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Authorization", "Bearer " + arenaProgressConfig.token);

            request.SetRequestHeader("Content-Type", "application/json");

            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)

            {

                Debug.LogWarning("Chưa đồng bộ được lịch sử lôi đài; bản dự phòng đã lưu trên máy. " + request.error);

                yield break;

            }

            var response = JsonUtility.FromJson<ArenaArchiveEnvelope>(request.downloadHandler.text);

            if (response?.run == null) yield break;

            if (initializing)

            {

                arenaArchive = response.run;

                arenaArchive.newTournament = false;

                arenaArchive.roundDraws ??= new List<SavedArenaDraw>();

                arenaArchive.matches ??= new List<SavedArenaMatch>();

                arenaArchive.rankings ??= new List<SavedArenaRank>();

                arenaArchiveReady = true;

            }

            else if (response.run.tournamentId != arenaArchive.tournamentId)

            {

                Debug.LogError("Server đang có mã giải khác cho ngày này. Không phát trùng quà.");

                yield break;

            }

            else

            {

                arenaArchive.status = response.run.status;

                arenaArchive.rankings = response.run.rankings;

            }

            arenaArchiveAcknowledged = sentRevision;

            SaveArenaArchive();

            if (arenaAwardStatus != null && arenaArchive.status == "completed")

                arenaAwardStatus.text = "Đã lưu kết quả · Phần thưởng chờ duyệt";

        }

        finally

        {

            arenaArchiveSyncing = false;

            nextArenaArchiveSync = Time.realtimeSinceStartup + 10;

        }

    }



    private static string ArenaStage(string round)

    {

        if (round.StartsWith("Vòng bảng", StringComparison.OrdinalIgnoreCase)) return "opening";

        if (round.StartsWith("Chung kết", StringComparison.OrdinalIgnoreCase)) return "final";

        if (round.StartsWith("Tranh hạng ba", StringComparison.OrdinalIgnoreCase)) return "bronze";

        var number = System.Text.RegularExpressions.Regex.Match(round, @"Vòng\s+(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        return number.Success ? "r" + number.Groups[1].Value : round;

    }



    private SavedArenaMatch SavedMatch(string round, Fighter first, Fighter second) => arenaArchive?.matches?.Find(match =>

        match.stage == ArenaStage(round) && string.Equals(match.first, first.state.userId, StringComparison.OrdinalIgnoreCase) &&

        string.Equals(match.second, second.state.userId, StringComparison.OrdinalIgnoreCase));



    private void RecordArenaMatch(string round, Fighter first, Fighter second, Fighter winner)

    {

        if (soloSession || !loiDai || arenaArchive == null || SavedMatch(round, first, second) != null) return;

        arenaArchive.matches.Add(new SavedArenaMatch { stage = ArenaStage(round), first = first.state.userId,

            second = second.state.userId, winner = winner.state.userId });

        arenaArchiveRevision++;

        SaveArenaArchive();

        nextArenaArchiveSync = 0;

    }



    private IEnumerator RunArena()

    {

        yield return PrepareArenaArchive();

        var blue = new List<Fighter>(teams[0]);

        var red = new List<Fighter>(teams[1]);

        var winners = new List<Fighter>();

        int pairCount = Math.Min(blue.Count, red.Count);

        Show($"VÒNG BẢNG · {pairCount} CẶP ĐẤU");

        yield return WaitAtBracket(blue, red, VietnamOpeningTime(DateTimeOffset.UtcNow));

        for (int i = 0; i < Math.Max(blue.Count, red.Count); i++)

        {

            if (i < pairCount) yield return Duel(blue[i], red[i], "Vòng bảng", winners);

            else winners.Add(i < blue.Count ? blue[i] : red[i]);

        }



        var semifinalLosers = new List<Fighter>();

        int bracketSize = Mathf.NextPowerOfTwo(winners.Count);

        while (winners.Count > 2)

        {

            var entrants = new List<Fighter>(winners);

            winners.Clear();

            string round = "Vòng " + bracketSize;

            if (bracketSize == 16 || bracketSize == 8)

            {

                string stage = ArenaStage(round);

                arenaArchive.roundDraws ??= new List<SavedArenaDraw>();

                var draw = arenaArchive.roundDraws.Find(d => d.stage == stage);

                if (draw == null)

                {

                    entrants = Shuffle(entrants);

                    draw = new SavedArenaDraw { stage = stage, entrants = entrants.Select(f => f.state.userId).ToArray() };

                    arenaArchive.roundDraws.Add(draw);

                    arenaArchiveRevision++;

                    SaveArenaArchive();

                    yield return SyncArenaArchive(false);

                }

                else

                {

                    var byAccount = entrants.ToDictionary(f => f.state.userId, StringComparer.OrdinalIgnoreCase);

                    entrants = draw.entrants.Select(id => byAccount[id]).ToList();

                }

            }

            int byes = bracketSize - entrants.Count;

            Show(round + " · " + entrants.Count + " tu sĩ đi tiếp");

            yield return WaitAtNextRound(entrants, byes);

            winners.AddRange(entrants.Take(byes));

            for (int i = byes; i + 1 < entrants.Count; i += 2)

            {

                yield return Duel(entrants[i], entrants[i + 1], round, winners);

                if (bracketSize == 4 && lastLoser != null) semifinalLosers.Add(lastLoser);

            }

            if ((entrants.Count - byes) % 2 != 0) winners.Add(entrants[entrants.Count - 1]);

            bracketSize = Math.Max(4, bracketSize / 2);

        }

        Fighter thirdPlace = semifinalLosers.Count == 1 ? semifinalLosers[0] : null;

        Fighter runnerUp = null;

        if (winners.Count == 2)

        {

            var finalists = winners.ToArray();

            currentMatchRound = "CHUNG KẾT VÀ TRANH HẠNG BA";

            roundMatches.Clear();

            roundMatches.Add(new ArenaMatchEntry { first = finalists[0], second = finalists[1] });

            if (semifinalLosers.Count == 2)

                roundMatches.Add(new ArenaMatchEntry { first = semifinalLosers[0], second = semifinalLosers[1] });

            InvalidateMatchesPanel();

            winners.Clear();

            yield return Duel(finalists[0], finalists[1], "Chung kết · Tranh hạng nhất", winners);

            runnerUp = lastLoser;

        }

        if (semifinalLosers.Count == 2)

        {

            var bronze = new List<Fighter>();

            yield return Duel(semifinalLosers[0], semifinalLosers[1], "Tranh hạng ba", bronze);

            thirdPlace = bronze[0];

        }

        ShowPodium(winners[0], runnerUp, thirdPlace);

    }



    private IEnumerator WaitAtNextRound(List<Fighter> entrants, int byes)

    {

        var first = new List<Fighter>();

        var second = new List<Fighter>();

        int index = 0;

        for (; index < byes; index++)

        {

            first.Add(entrants[index]);

            second.Add(null);

        }

        for (; index < entrants.Count; index += 2)

        {

            first.Add(entrants[index]);

            second.Add(index + 1 < entrants.Count ? entrants[index + 1] : null);

        }

        yield return WaitAtBracket(first, second);

    }



    private IEnumerator WaitAtBracket(List<Fighter> first, List<Fighter> second, DateTimeOffset? startAt = null)

    {

        arenaAcceptsComments = true;

        currentMatchRound = title.text.Split('\n')[0];

        roundMatches.Clear();

        for (int i = 0; i < Math.Max(first.Count, second.Count); i++)

        {

            Fighter a = i < first.Count ? first[i] : null;

            Fighter b = i < second.Count ? second[i] : null;

            roundMatches.Add(new ArenaMatchEntry { first = a, second = b,

                winner = a == null ? b : b == null ? a : null });

        }

        InvalidateMatchesPanel();

        if (arenaArchive != null && roundMatches.All(match => match.first == null || match.second == null ||

            SavedMatch(currentMatchRound, match.first, match.second) != null)) yield break;

        var participants = first.Concat(second).Where(fighter => fighter != null).Distinct().ToList();

        var floor = Box("Đội hình trên lôi đài", frame, Vector2.zero, frame.sizeDelta);

        waitingFloor = floor;

        var background = Box("Mặt sàn tập kết", floor, Vector2.zero, frame.sizeDelta).gameObject.AddComponent<Image>();

        background.sprite = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/SoloPortraitBackground");

        background.raycastTarget = false;

        var fit = background.gameObject.AddComponent<AspectRatioFitter>();

        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        if (background.sprite != null) fit.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;

        floor.gameObject.AddComponent<RectMask2D>();

        if (arenaNameFont == null) arenaNameFont = TMPro.TMP_FontAsset.CreateFontAsset(uiFont);

        for (int side = 0; side < 2; side++)

        {

            // Presentation follows this round's opponents, not their original bracket side.

            var sideFighters = (side == 0 ? first : second).Where(fighter => fighter != null).ToList();

            int columns = Mathf.Min(2, Mathf.Max(1, sideFighters.Count));

            int rows = Mathf.CeilToInt(sideFighters.Count / (float)columns);

            float rowSpacing = Mathf.Min(260, 1100f / Mathf.Max(1, rows));

            // Original opening-round size (32 entrants / 8 rows), fixed for every waiting round.

            const float size = 95.68125f;

            for (int i = 0; i < sideFighters.Count; i++)

            {

                Fighter fighter = sideFighters[i];

                float x = (side == 0 ? -245 : 245) + (i % columns - (columns - 1) * .5f) * 230;

                float y = 60 + (rows - 1) * rowSpacing * .5f - (i / columns) * rowSpacing;

                fighter.portrait = Portrait(fighter, FactionSide(fighter), new Vector2(x, y), size);

                fighter.portrait.transform.SetParent(floor, false);

            }

        }



        // Draw labels after every equipment sprite so another fighter's ring cannot hide a name.

        foreach (Fighter fighter in participants)

        {

            int side = FactionSide(fighter);

            var labelRoot = Box("Tên và lực chiến", floor,

                fighter.portrait.rectTransform.anchoredPosition + Vector2.up *

                    (fighter.portrait.rectTransform.sizeDelta.x * 2.2f + 22), new Vector2(210, 46));

            var plate = Box("Bảng tên tu luyện", labelRoot, new Vector2(0, 10), new Vector2(210, 30))

                .gameObject.AddComponent<RawImage>();

            plate.texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DiscipleNameplate");

            plate.enabled = plate.texture != null;

            plate.raycastTarget = false;

            var name = ArenaRosterText(plate.transform, FighterName(fighter), Vector2.zero,

                new Vector2(164, 24), 17, FactionColor(fighter));

            name.fontStyle = TMPro.FontStyles.Bold;

            name.enableAutoSizing = true;

            name.fontSizeMin = 10;

            name.fontSizeMax = 17;

            var powerPlate = Box("Nền lực chiến", labelRoot, new Vector2(0, -21), new Vector2(210, 27))

                .gameObject.AddComponent<Image>();

            powerPlate.color = new Color(.025f, .055f, .09f, .94f);

            powerPlate.raycastTarget = false;

            var power = ArenaRosterText(powerPlate.transform, "LC " + CultivationSiege.CombatPower(fighter.state).ToString("N0"),

                Vector2.zero, new Vector2(204, 25), 18, Color.white);

            power.fontStyle = TMPro.FontStyles.Bold;

            StartCoroutine(FollowRosterNameplate(labelRoot, fighter.portrait.rectTransform,

                fighter.portrait.rectTransform.sizeDelta.x * 2.2f + 22));

        }

        var guide = Box("Hướng dẫn mở bảng", floor, new Vector2(0, -790), new Vector2(950, 210));

        guide.gameObject.AddComponent<Image>().color = new Color(.025f, .06f, .1f, .96f);

        var guideBorder = guide.gameObject.AddComponent<Outline>();

        guideBorder.effectColor = new Color(.82f, .65f, .32f, .9f);

        guideBorder.effectDistance = new Vector2(2, 2);

        ParticipantText(guide, "LỆNH BÌNH LUẬN", new Vector2(0, 68), new Vector2(850, 34), 24,

            new Color(1, .87f, .56f), true);

        string[] commands = { "ds", "bang / bảng", "qua / quà" };

        string[] descriptions = { "Danh sách tu sĩ", "Các cặp đấu", "Quà tặng · Thể lệ" };

        for (int i = 0; i < 3; i++)

        {

            float x = (i - 1) * 300;

            ParticipantText(guide, commands[i], new Vector2(x, 22), new Vector2(285, 35), 27,

                new Color(.5f, .89f, 1), true);

            ParticipantText(guide, descriptions[i], new Vector2(x, -18), new Vector2(285, 33), 20, Color.white);

        }



        title.transform.SetAsLastSibling();

        DateTimeOffset deadline = startAt ?? DateTimeOffset.UtcNow.AddMinutes(5);

        yield return WaitForArenaStart(deadline, startAt.HasValue);

        arenaAcceptsComments = false;

        CloseArenaPanels();

        waitingFloor = null;

        waitingBubbles.Clear();

        floor.gameObject.SetActive(false);

        Destroy(floor.gameObject);

        foreach (Fighter fighter in participants) { fighter.portrait = null; fighter.body = null; }

    }



    private static DateTimeOffset VietnamOpeningTime(DateTimeOffset now)

    {

        TimeSpan vietnamOffset = TimeSpan.FromHours(7);

        DateTime localDate = now.ToOffset(vietnamOffset).Date;

        return new DateTimeOffset(localDate.AddHours(21), vietnamOffset);

    }



    private IEnumerator WaitForArenaStart(DateTimeOffset deadline, bool opening)

    {

        var panel = Box("Đếm ngược tự khai chiến", frame.parent, new Vector2(-18, -18), new Vector2(450, 122));

        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;

        var art = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ArenaScheduleFrame");

        if (art != null)

        {

            var background = panel.gameObject.AddComponent<RawImage>();

            background.texture = art;

            background.raycastTarget = false;

        }

        else panel.gameObject.AddComponent<Image>().color = new Color(.025f, .055f, .09f, .98f);

        ParticipantText(panel, opening ? "KHAI CHIẾN LÚC 21:00" : "VÒNG TIẾP THEO BẮT ĐẦU SAU",

            new Vector2(0, 33), new Vector2(390, 22), 18, new Color(1, .87f, .55f), true);

        var timer = ParticipantText(panel, "", new Vector2(0, 2), new Vector2(390, 38), 33, Color.white, true);

        ParticipantText(panel, opening ? "GIỜ VIỆT NAM · TỐI NAY" : "NGHỈ GIỮA VÒNG · 5 PHÚT",

            new Vector2(0, -28), new Vector2(390, 19), 13, new Color(.74f, .86f, .93f));

        try

        {

            while (DateTimeOffset.UtcNow < deadline)

            {

                if (Application.isFocused &&

                    (Keyboard.current?.enterKey.wasPressedThisFrame == true ||

                     Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true))

                    break;

                int seconds = Math.Max(0, (int)Math.Ceiling((deadline - DateTimeOffset.UtcNow).TotalSeconds));

                timer.text = (seconds / 3600).ToString("D2") + ":" + (seconds / 60 % 60).ToString("D2") + ":" + (seconds % 60).ToString("D2");

                yield return null;

            }

        }

        finally

        {

            if (panel != null) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }

        }

    }



    private IEnumerator FollowRosterNameplate(RectTransform label, RectTransform portrait, float height)

    {

        while (label != null && portrait != null)

        {

            label.anchoredPosition = portrait.anchoredPosition + Vector2.up * height;

            yield return null;

        }

    }



    private TMPro.TMP_SpriteAsset BeeSpriteAsset()

    {

        if (beeSpriteAsset != null) return beeSpriteAsset;

        Texture2D texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/BeeEmoji");

        Material template = MobileDownloadArt.Load<Material>("Shared/Cultivation/BeeEmojiSprite");

        if (texture == null || template == null) return null;

        beeSpriteAsset = ScriptableObject.CreateInstance<TMPro.TMP_SpriteAsset>();

        // Initialize the serialized format before assigning a material or reading

        // character tables, otherwise TMP attempts to upgrade a null legacy list.

        JsonUtility.FromJsonOverwrite("{\"m_Version\":\"1.1.0\"}", beeSpriteAsset);

        beeSpriteAsset.spriteInfoList = new List<TMPro.TMP_Sprite>();

        beeSpriteAsset.name = "Arena Bee Emoji";

        beeSpriteAsset.spriteSheet = texture;

        beeSpriteMaterial = new Material(template);

        beeSpriteMaterial.mainTexture = texture;

        beeSpriteAsset.material = beeSpriteMaterial;

        beeSpriteAsset.faceInfo = new UnityEngine.TextCore.FaceInfo {

            familyName = "Arena Bee", styleName = "Regular", pointSize = 64, scale = 1,

            lineHeight = 72, ascentLine = 64, capLine = 56, meanLine = 32, baseline = 0, descentLine = -8 };

        float width = 64f * texture.width / texture.height;

        var glyph = new TMPro.TMP_SpriteGlyph(0,

            new UnityEngine.TextCore.GlyphMetrics(width, 64, 0, 56, width),

            new UnityEngine.TextCore.GlyphRect(0, 0, texture.width, texture.height), 1, 0);

        beeSpriteAsset.spriteGlyphTable.Add(glyph);

        beeSpriteAsset.spriteCharacterTable.Add(new TMPro.TMP_SpriteCharacter(0xE001, beeSpriteAsset, glyph) { name = "bee" });

        beeSpriteAsset.spriteCharacterTable.Add(new TMPro.TMP_SpriteCharacter(0x1F41D, beeSpriteAsset, glyph) { name = "bee-unicode" });

        beeSpriteAsset.UpdateLookupTables();

        return beeSpriteAsset;

    }



    private static string ArenaDisplayText(string text) => (text ?? "").Normalize(System.Text.NormalizationForm.FormC)

        .Replace("\U0001F41D\uFE0F", "\uE001").Replace("\U0001F41D", "\uE001");



    private TMPro.TextMeshProUGUI ArenaRosterText(Transform parent, string text, Vector2 point, Vector2 size,

        float fontSize, Color color)

    {

        if (arenaNameFont == null) arenaNameFont = TMPro.TMP_FontAsset.CreateFontAsset(uiFont);

        var label = Box("Nhãn tu sĩ", parent, point, size).gameObject.AddComponent<TMPro.TextMeshProUGUI>();

        label.font = arenaNameFont;

        label.spriteAsset = BeeSpriteAsset();

        label.tintAllSprites = false;

        label.text = ArenaDisplayText(text);

        label.fontSize = fontSize;

        label.color = color;

        label.richText = false;

        label.alignment = TMPro.TextAlignmentOptions.Center;

        label.overflowMode = TMPro.TextOverflowModes.Ellipsis;

        label.raycastTarget = false;

        label.outlineColor = new Color32(8, 12, 22, 255);

        label.outlineWidth = .2f;

        return label;

    }



    private void OnArenaComment(string userId, string name, string comment)

    {

        string command = System.Text.RegularExpressions.Regex.Replace(

            (comment ?? "").Normalize(System.Text.NormalizationForm.FormKC), @"\p{Cf}", "").Trim();

        if (!loiDai || soloSession || !arenaAcceptsComments) return;

        if (string.Equals(command, "ds", StringComparison.OrdinalIgnoreCase))

        {

            if (teams[0].Count + teams[1].Count > 0) RequestArenaPopup("ds");

            return;

        }

        if (string.Equals(command, "bang", StringComparison.OrdinalIgnoreCase) ||

            string.Equals(command, "bảng", StringComparison.OrdinalIgnoreCase))

        {

            RequestArenaPopup("bang");

            return;

        }

        if (string.Equals(command, "qua", StringComparison.OrdinalIgnoreCase) ||

            string.Equals(command, "quà", StringComparison.OrdinalIgnoreCase) ||

            string.Equals(command, "q", StringComparison.OrdinalIgnoreCase))

        {

            RequestArenaPopup("qua");

            return;

        }

        if (waitingFloor == null || string.IsNullOrWhiteSpace(command)) return;

        Fighter fighter = teams.SelectMany(team => team).FirstOrDefault(candidate =>

            string.Equals(candidate.state.userId.TrimStart('@'), userId.TrimStart('@'), StringComparison.OrdinalIgnoreCase));

        if (fighter == null || fighter.portrait == null || fighter.portrait.transform.parent != waitingFloor) return;

        if (!waitingBubbles.TryGetValue(fighter.state.userId, out WaitingChatBubble bubble))

        {

            bubble = new WaitingChatBubble { fighter = fighter,

                root = Box("Bong bóng bình luận", waitingFloor, Vector2.zero, new Vector2(210, 68)) };

            bubble.root.gameObject.AddComponent<Image>().color = new Color(.97f, .98f, 1, .98f);

            var border = bubble.root.gameObject.AddComponent<Outline>();

            border.effectColor = new Color(.1f, .18f, .25f, .85f);

            border.effectDistance = new Vector2(2, 2);

            bubble.text = ArenaRosterText(bubble.root, "", Vector2.zero, new Vector2(194, 58), 20, new Color(.06f, .10f, .16f));

            bubble.text.outlineWidth = 0;

            bubble.text.enableAutoSizing = true;

            bubble.text.fontSizeMin = 14;

            bubble.text.fontSizeMax = 20;

            waitingBubbles.Add(fighter.state.userId, bubble);

        }

        bubble.text.text = command.Length > 160 ? command.Substring(0, 160) + "…" : command;

        bubble.until = Time.realtimeSinceStartup + 1.5f;

        bubble.root.gameObject.SetActive(true);

        bubble.root.SetAsLastSibling();

    }



    private void UpdateWaitingChatBubbles()

    {

        foreach (WaitingChatBubble bubble in waitingBubbles.Values)

        {

            if (bubble.root == null) continue;

            bool visible = waitingFloor != null && bubble.fighter.portrait != null &&

                Time.realtimeSinceStartup < bubble.until;

            bubble.root.gameObject.SetActive(visible);

            if (visible)

            {

                bubble.root.anchoredPosition = bubble.fighter.portrait.rectTransform.anchoredPosition + Vector2.up *

                    (bubble.fighter.portrait.rectTransform.sizeDelta.x * 2.2f + 87);

                bubble.root.SetAsLastSibling();

            }

        }

    }



    private TMPro.TMP_FontAsset ParticipantFont(bool heading)

    {

        if (heading && participantHeadingFont != null) return participantHeadingFont;

        if (!heading && participantBodyFont != null) return participantBodyFont;

        Font source = MobileDownloadArt.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-" + (heading ? "Bold" : "SemiBold"));

        if (source == null) source = uiFont;

        var asset = TMPro.TMP_FontAsset.CreateFontAsset(source, 64, 8,

            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, TMPro.AtlasPopulationMode.Dynamic, true);

        asset.atlasPopulationMode = TMPro.AtlasPopulationMode.Dynamic;

        asset.isMultiAtlasTexturesEnabled = true;

        if (arenaNameFont == null) arenaNameFont = TMPro.TMP_FontAsset.CreateFontAsset(uiFont);

        asset.fallbackFontAssetTable = new List<TMPro.TMP_FontAsset> { arenaNameFont };

        asset.TryAddCharacters("DANH SÁCH THAM CHIẾN QUẦN HÙNG HỘI TỤ PHẦN THƯỞNG LÔI ĐÀI THỂ LỆ THAM GIA " +

            "Linh Khê Tông Huyết Khê Tông Đan Tu Vi Ngày Giờ Hộp Tọa Kỵ Linh Thú Dị Giới Bảo Cánh ngẫu nhiên " +

            "Đạt Top của tông môn để tham gia Thi đấu lúc thứ Bảy hằng tuần chỉ mở linh thú trong bộ 0123456789", out _);

        if (heading) participantHeadingFont = asset;

        else participantBodyFont = asset;

        return asset;

    }



    private TMPro.TextMeshProUGUI ParticipantText(Transform parent, string text, Vector2 point,

        Vector2 size, float fontSize, Color color, bool heading = false)

    {

        // Start with the final font before creating outline material instances.

        // Reusing ArenaRosterText would cache the legacy font's material, and TMP's

        // SetOutlineThickness restores that stale material even after changing fonts.

        var label = Box("Chữ bảng lôi đài", parent, point, size).gameObject.AddComponent<TMPro.TextMeshProUGUI>();

        label.font = ParticipantFont(heading);

        label.spriteAsset = BeeSpriteAsset();

        label.tintAllSprites = false;

        label.fontSharedMaterial = label.font.material;

        label.fontSize = fontSize;

        label.color = color;

        label.richText = false;

        label.alignment = TMPro.TextAlignmentOptions.Center;

        label.overflowMode = TMPro.TextOverflowModes.Ellipsis;

        label.raycastTarget = false;

        label.outlineColor = new Color32(8, 12, 22, 255);

        label.outlineWidth = .08f;

        label.enableAutoSizing = true;

        label.fontSizeMin = fontSize * .8f;

        label.fontSizeMax = fontSize;

        label.text = ArenaDisplayText(text);

        return label;

    }



    private void CreateParticipantPanel()

    {

        int rows = Math.Max(teams[0].Count, teams[1].Count);

        const float height = 1500;

        participantPanel = Box("Danh sách tham chiến", frame.parent, new Vector2(0, -2000), new Vector2(1000, height));

        Texture2D art = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ParticipantRosterFrame");

        if (art != null)

        {

            var shadow = Box("Bóng bảng", participantPanel, new Vector2(0, -14), new Vector2(1016, height + 16))

                .gameObject.AddComponent<RawImage>();

            shadow.texture = art;

            shadow.color = new Color(0, 0, 0, .65f);

            shadow.raycastTarget = false;

            var background = Box("Khung tông môn", participantPanel, Vector2.zero, new Vector2(1000, height))

                .gameObject.AddComponent<RawImage>();

            background.texture = art;

            background.raycastTarget = false;

        }

        else participantPanel.gameObject.AddComponent<Image>().color = new Color(.025f, .06f, .1f, .98f);

        ParticipantText(participantPanel, "DANH SÁCH THAM CHIẾN", new Vector2(0, 641),

            new Vector2(860, 60), 34, new Color(1, .88f, .61f), true).characterSpacing = 1.2f;

        ParticipantText(participantPanel, "QUẦN HÙNG HỘI TỤ", new Vector2(0, 595),

            new Vector2(800, 30), 18, new Color(.76f, .8f, .84f)).characterSpacing = 4;

        float rowSpacing = Mathf.Min(66, 1070f / Mathf.Max(1, rows));

        for (int side = 0; side < 2; side++)

        {

            float x = side == 0 ? -235 : 235;

            Color sectColor = side == 0 ? new Color(.4f, .89f, 1) : new Color(1, .43f, .48f);

            ParticipantText(participantPanel, names[side].ToUpperInvariant(), new Vector2(x, 543),

                new Vector2(420, 43), 29, sectColor, true);

            ParticipantText(participantPanel, teams[side].Count + " tu sĩ", new Vector2(x, 506),

                new Vector2(420, 27), 19, new Color(.73f, .79f, .84f));

            for (int i = 0; i < teams[side].Count; i++)

            {

                Fighter fighter = teams[side][i];

                var row = Box("Tu sĩ " + (i + 1), participantPanel, new Vector2(x, 457 - i * rowSpacing),

                    new Vector2(410, rowSpacing - 5));

                var background = row.gameObject.AddComponent<Image>();

                background.color = side == 0 ? new Color(.08f, .32f, .41f, i % 2 == 0 ? .5f : .23f) :

                    new Color(.4f, .1f, .17f, i % 2 == 0 ? .5f : .23f);

                background.raycastTarget = false;

                var accent = Box("Dấu tông môn", row, new Vector2(-203, 0), new Vector2(3, rowSpacing - 13))

                    .gameObject.AddComponent<Image>();

                accent.color = new Color(sectColor.r, sectColor.g, sectColor.b, .65f);

                accent.raycastTarget = false;

                ParticipantText(row, (i + 1).ToString("D2"), new Vector2(-175, 0), new Vector2(45, 40),

                    21, i < 3 ? new Color(1, .86f, .5f) : new Color(.64f, .71f, .77f), true);

                var name = ParticipantText(row, FighterName(fighter), new Vector2(22, 12), new Vector2(320, 30),

                    25, FactionColor(fighter));

                name.alignment = TMPro.TextAlignmentOptions.MidlineLeft;

                var power = ParticipantText(row, "LC  " + CultivationSiege.CombatPower(fighter.state).ToString("N0"),

                    new Vector2(22, -16), new Vector2(320, 25), 19, Color.white);

                power.alignment = TMPro.TextAlignmentOptions.MidlineLeft;

            }

        }

        ParticipantText(participantPanel, "LÔI ĐÀI CHIẾN  ·  DANH SÁCH HIỆN TRONG 10 GIÂY", new Vector2(0, -661),

            new Vector2(860, 30), 17, new Color(.73f, .77f, .81f));

    }



    private void CloseArenaPanels()

    {

        arenaAcceptsComments = false;

        arenaPopupQueue.Clear();

        activeArenaPopup = null;

        participantUntil = 0;

        participantBlend = rewardsBlend = matchesBlend = 0;

        foreach (RectTransform panel in new[] { participantPanel, rewardsPanel, matchesPanel })

            if (panel != null) panel.gameObject.SetActive(false);

    }



    private void RequestArenaPopup(string kind)

    {

        if (activeArenaPopup == kind)

        {

            participantUntil = Time.realtimeSinceStartup + 10;

            return;

        }

        if (!arenaPopupQueue.Contains(kind)) arenaPopupQueue.Enqueue(kind);

        if (activeArenaPopup == null) StartNextArenaPopup();

    }



    private void StartNextArenaPopup()

    {

        if (arenaPopupQueue.Count == 0) return;

        activeArenaPopup = arenaPopupQueue.Dequeue();

        if (activeArenaPopup == "ds")

        {

            if (participantPanel == null) CreateParticipantPanel();

            participantPanel.gameObject.SetActive(true);

        }

        else if (activeArenaPopup == "bang")

        {

            if (matchesPanel == null) CreateMatchesPanel();

            matchesPanel.gameObject.SetActive(true);

        }

        else

        {

            if (rewardsPanel == null) CreateRewardsPanel();

            rewardsPanel.gameObject.SetActive(true);

        }

        participantUntil = Time.realtimeSinceStartup + 10;

    }



    private void UpdateParticipantPanel()

    {

        bool visible = Time.realtimeSinceStartup < participantUntil;

        if (activeArenaPopup == "bang" && matchesPanel == null) CreateMatchesPanel();

        AnimateArenaPopup(participantPanel, ref participantBlend, visible && activeArenaPopup == "ds");

        AnimateArenaPopup(rewardsPanel, ref rewardsBlend, visible && activeArenaPopup == "qua");

        AnimateArenaPopup(matchesPanel, ref matchesBlend, visible && activeArenaPopup == "bang");

        if (activeArenaPopup != null && !visible && participantBlend <= 0 && rewardsBlend <= 0 && matchesBlend <= 0)

        {

            activeArenaPopup = null;

            StartNextArenaPopup();

        }

    }



    private void AnimateArenaPopup(RectTransform panel, ref float blend, bool visible)

    {

        if (panel == null) return;

        blend = Mathf.MoveTowards(blend, visible ? 1 : 0, Time.unscaledDeltaTime / .3f);

        if (!visible && blend <= 0 && !panel.gameObject.activeSelf) return;

        float hiddenY = -frame.sizeDelta.y * .5f - panel.sizeDelta.y * .5f - 40;

        panel.anchoredPosition = new Vector2(0, Mathf.Lerp(hiddenY, 0, Mathf.SmoothStep(0, 1, blend)));

        if (visible)

        {

            panel.gameObject.SetActive(true);

            panel.SetAsLastSibling();

        }

        else if (blend <= 0) panel.gameObject.SetActive(false);

    }



    private void InvalidateMatchesPanel()

    {

        if (matchesPanel != null)

        {

            matchesPanel.gameObject.SetActive(false);

            Destroy(matchesPanel.gameObject);

            matchesPanel = null;

        }

    }



    private void CreateMatchesPanel()

    {

        matchesPanel = Box("Bảng đấu hiện tại", frame.parent, new Vector2(0, -2000), new Vector2(1000, 1500));

        var art = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ArenaMatchesFrame");

        if (art != null)

        {

            var background = Box("Khung bảng đấu", matchesPanel, Vector2.zero, new Vector2(1000, 1500))

                .gameObject.AddComponent<RawImage>();

            background.texture = art;

            background.raycastTarget = false;

        }

        else matchesPanel.gameObject.AddComponent<Image>().color = new Color(.025f, .055f, .09f, .98f);

        ParticipantText(matchesPanel, "BẢNG ĐẤU LÔI ĐÀI", new Vector2(0, 558), new Vector2(860, 60),

            36, new Color(1, .88f, .61f), true);

        ParticipantText(matchesPanel, currentMatchRound ?? "Đang chuẩn bị vòng đấu", new Vector2(0, 510),

            new Vector2(860, 40), 24, Color.white);

        float spacing = Mathf.Min(70.3125f, 1125f / Mathf.Max(1, roundMatches.Count));

        for (int i = 0; i < roundMatches.Count; i++)

        {

            ArenaMatchEntry match = roundMatches[i];

            var row = Box("Cặp đấu " + (i + 1), matchesPanel, new Vector2(0, 445.3125f - i * spacing),

                new Vector2(854, spacing - 5));

            var background = row.gameObject.AddComponent<Image>();

            background.color = match.fighting ? new Color(.65f, .42f, .08f, .17f) : Color.clear;

            background.raycastTarget = false;

            Fighter[] pair = { match.first, match.second };

            for (int side = 0; side < 2; side++)

            {

                Fighter fighter = pair[side];

                Color tint = fighter == null ? Color.gray : FactionColor(fighter);

                ParticipantText(row, fighter == null ? "Miễn đấu" : FighterName(fighter),

                    new Vector2(side == 0 ? -220 : 220, 5), new Vector2(340, 29), 23, tint);

            }

            string status = match.fighting ? "ĐANG THI ĐẤU" : match.winner != null ?

                FighterName(match.winner) + (match.first == null || match.second == null ? " đi tiếp" : " thắng") : "CẶP " + (i + 1) + " · CHỜ ĐẤU";

            ParticipantText(row, status, new Vector2(0, -34), new Vector2(790, 18), 13,

                match.winner != null ? new Color(1, .87f, .58f) : new Color(.8f, .83f, .87f));

        }

        ParticipantText(matchesPanel, "Bình luận bang hoặc bảng để xem lại · 10 giây", new Vector2(0, -686),

            new Vector2(860, 32), 19, new Color(.76f, .8f, .85f));

    }



    private void CreateRewardsPanel()

    {

        rewardsPanel = Box("Quà tặng và thể lệ lôi đài", frame.parent, new Vector2(0, -2000), new Vector2(1000, 1500));

        var art = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ArenaRewardsFrame");

        if (art != null)

        {

            var background = Box("Khung phần thưởng", rewardsPanel, Vector2.zero, new Vector2(1000, 1500))

                .gameObject.AddComponent<RawImage>();

            background.texture = art;

            background.raycastTarget = false;

        }

        else rewardsPanel.gameObject.AddComponent<Image>().color = new Color(.025f, .055f, .09f, .98f);

        ParticipantText(rewardsPanel, "PHẦN THƯỞNG LÔI ĐÀI", new Vector2(0, 570), new Vector2(860, 62),

            36, new Color(1, .88f, .6f), true);

        ParticipantText(rewardsPanel, "VINH DANH TU SĨ XUẤT SẮC", new Vector2(0, 516), new Vector2(860, 32),

            19, new Color(.78f, .82f, .88f));

        RewardCard("TOP 1", 380, 154, new Color(1, .81f, .36f),

            "1 Đan Tu Vi 1 Ngày\n4 Hộp Tọa Kỵ Linh Thú Dị Giới\n4 Linh Bảo ngẫu nhiên · 1 Hộp Cánh ngẫu nhiên");

        RewardCard("TOP 2", 207, 154, new Color(.81f, .9f, 1),

            "1 Đan Tu Vi 1 Ngày\n2 Hộp Tọa Kỵ Linh Thú Dị Giới\n2 Linh Bảo ngẫu nhiên · 1 Hộp Cánh ngẫu nhiên");

        RewardCard("HẠNG 3–10", 35, 154, new Color(.8f, .65f, 1),

            "1 Thập Thời Linh Đan\n1 Hộp Tọa Kỵ Linh Thú Dị Giới\n1 Linh Bảo ngẫu nhiên · 1 Hộp Cánh ngẫu nhiên");

        RewardCard("HẠNG 11–16", -136, 154, new Color(.43f, .85f, 1),

            "1 Thập Thời Linh Đan · 1 Hộp Cánh ngẫu nhiên");

        ParticipantText(rewardsPanel, "THỂ LỆ THAM GIA", new Vector2(0, -285), new Vector2(850, 42),

            29, new Color(1, .87f, .58f), true);

        ParticipantText(rewardsPanel,

            "Top 32 lực chiến toàn server tại thời điểm chốt giải.\nLinh Khê · Huyết Khê · Đan Khê cùng tham gia.\n21:00 thứ Bảy hằng tuần · Thi đấu loại trực tiếp.\nThắng đi tiếp; thua bán kết thi đấu tranh hạng ba.\nLịch đấu được chốt và lưu khi lập giải.\nChi tiết xem tại tutienonline.peacee1.io.vn",

            new Vector2(0, -430), new Vector2(850, 240), 23, Color.white);

        ParticipantText(rewardsPanel, "Bình luận qua hoặc quà để xem lại", new Vector2(0, -585),

            new Vector2(600, 32), 19, new Color(.76f, .8f, .85f));

    }



    private void RewardCard(string heading, float y, float height, Color accent, string contents)

    {

        var card = Box(heading, rewardsPanel, new Vector2(0, y), new Vector2(860, height));

        ParticipantText(card, heading, new Vector2(0, height * .5f - 23), new Vector2(810, 42),

            26, accent, true);

        ParticipantText(card, contents, new Vector2(0, -21), new Vector2(810, height - 70),

            23, Color.white);

    }



    private static string FighterName(Fighter fighter)

    {

        string name = fighter.state.displayName;

        bool readable = !string.IsNullOrWhiteSpace(name) && name.Any(character =>

            !char.IsWhiteSpace(character) && !char.IsControl(character) &&

            char.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.Format);

        return readable ? name : "@" + fighter.state.userId;

    }



    private void ShowPodium(Fighter champion, Fighter second, Fighter third)

    {

        arenaAcceptsComments = true;

        Show("KẾT QUẢ LÔI ĐÀI CHIẾN");

        // Behind all portraits, while keeping the battlefield background visible.

        var podiumLayer = Box("Lớp bục vinh danh", frame, Vector2.zero, frame.sizeDelta);

        podiumLayer.SetSiblingIndex(1);

        Fighter[] ranked = { champion, second, third };

        float[] positions = { 0, -310, 310 };

        for (int i = 0; i < ranked.Length; i++)

        {

            Fighter fighter = ranked[i];

            if (fighter == null) continue;

            int side = FactionSide(fighter);

            fighter.portrait = Portrait(fighter, side, new Vector2(positions[i], i == 0 ? 345 : -250),

                i == 0 ? 120 : 80);

            Texture2D podiumArt = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ArenaWinnerPodium");

            float podiumWidth = i == 0 ? 500 : 360;

            float podiumHeight = podiumArt != null ? podiumWidth * podiumArt.height / podiumArt.width : podiumWidth / 3;

            var podium = Box("Bục Top " + (i + 1), podiumLayer,

                new Vector2(positions[i], i == 0 ? 80 : -430), new Vector2(podiumWidth, podiumHeight))

                .gameObject.AddComponent<RawImage>();

            podium.texture = podiumArt;

            podium.raycastTarget = false;

            podium.color = podiumArt != null ? Color.white : new Color(.08f, .12f, .19f, .95f);

            Color rankColor = i == 0 ? new Color(1, .87f, .5f) : i == 1 ? new Color(.85f, .93f, 1) : new Color(1, .69f, .42f);

            // The dark nameplate occupies the middle 56% of the art and 24% of its height.

            var plaque = Box("Vùng chữ trong bảng tên", podium.transform,

                new Vector2(0, -podiumHeight * .09f), new Vector2(podiumWidth * .60f, podiumHeight * .28f));

            float lineHeight = plaque.sizeDelta.y * .5f;

            var rankLabel = ParticipantText(plaque, "TOP " + (i + 1), new Vector2(0, lineHeight * .5f),

                new Vector2(plaque.sizeDelta.x, lineHeight), i == 0 ? 24 : 20, rankColor, true);

            var winnerName = ParticipantText(plaque, FighterName(fighter), new Vector2(0, -lineHeight * .5f),

                new Vector2(plaque.sizeDelta.x, lineHeight), i == 0 ? 24 : 22, FactionColor(fighter));

            foreach (var label in new[] { rankLabel, winnerName })

            {

                label.alignment = TMPro.TextAlignmentOptions.Center;

                label.enableAutoSizing = true;

                label.fontSizeMin = i == 0 ? 18 : 17;

                label.fontSizeMax = label.fontSize;

                label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

                label.overflowMode = TMPro.TextOverflowModes.Ellipsis;

                label.margin = new Vector4(3, 0, 3, 0);

                label.raycastTarget = false;

            }





        }

        ParticipantText(frame, "F8 về Linh Khê · ds danh sách · bang bảng đấu · qua phần thưởng",

            new Vector2(0, -810), new Vector2(980, 70), 23, Color.white);

        arenaAwardStatus = ParticipantText(frame,

            arenaArchive?.status == "completed" ? "Đã lưu kết quả · Phần thưởng chờ duyệt" : "Đang lưu kết quả · Chưa phát phần thưởng",

            new Vector2(0, -732), new Vector2(980, 50), 22, new Color(.65f, 1, .75f));

        StartPodiumFireworks();

        string podiumAnnouncement = "Chúc mừng " + FighterName(champion) + " vô địch Lôi Đài Chiến.";

        if (second != null) podiumAnnouncement += " Hạng nhì, " + FighterName(second) + ".";

        if (third != null) podiumAnnouncement += " Hạng ba, " + FighterName(third) + ".";

        voice.Enqueue(podiumAnnouncement, 40);

        title.transform.SetAsLastSibling();

    }



    private Texture2D fireworksTexture;

    private Sprite fireworksSprite;

    private sealed class PodiumFirework

    {

        public RectTransform root;

        public Image[] sparks = new Image[56];

        public Image[] tails = new Image[56];

        public Vector2[] velocities = new Vector2[56];

        public float born;

        public float next;

    }



    private void StartPodiumFireworks()

    {

        fireworksTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);

        var pixels = new Color[1024];

        for (int y = 0; y < 32; y++)

        for (int x = 0; x < 32; x++)

        {

            float radius = new Vector2((x - 15.5f) / 16, (y - 15.5f) / 16).magnitude;

            pixels[y * 32 + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - radius), 1.4f));

        }

        fireworksTexture.SetPixels(pixels);

        fireworksTexture.Apply(false, true);

        fireworksSprite = Sprite.Create(fireworksTexture, new Rect(0, 0, 32, 32), Vector2.one * .5f, 32);

        var root = Box("Pháo hoa bảy màu", frame, Vector2.zero, frame.sizeDelta);

        var pool = new PodiumFirework[5];

        for (int i = 0; i < pool.Length; i++)

        {

            var burst = new PodiumFirework { root = Box("Pháo hoa " + i, root, Vector2.zero, Vector2.zero),

                born = -100, next = Time.realtimeSinceStartup + i * .45f };

            pool[i] = burst;

            for (int j = 0; j < burst.sparks.Length; j++)

            {

                burst.tails[j] = Box("Đuôi sáng", burst.root, Vector2.zero, new Vector2(4, 18)).gameObject.AddComponent<Image>();

                burst.sparks[j] = Box("Tia sáng", burst.root, Vector2.zero, Vector2.one * 13).gameObject.AddComponent<Image>();

                burst.tails[j].sprite = burst.sparks[j].sprite = fireworksSprite;

                burst.tails[j].raycastTarget = burst.sparks[j].raycastTarget = false;

            }

            burst.root.gameObject.SetActive(false);

        }

        StartCoroutine(AnimatePodiumFireworks(root, pool));

    }



    private IEnumerator AnimatePodiumFireworks(RectTransform root, PodiumFirework[] pool)

    {

        Color[] colors = { new Color(1,.15f,.23f), new Color(1,.5f,.08f), new Color(1,.94f,.15f),

            new Color(.2f,1,.4f), new Color(.15f,.85f,1), new Color(.3f,.4f,1), new Color(.87f,.2f,1) };

        while (root != null && !leaving)

        {

            float now = Time.realtimeSinceStartup;

            foreach (PodiumFirework burst in pool)

            {

                if (now >= burst.next)

                {

                    burst.born = now;

                    burst.next = now + UnityEngine.Random.Range(2.2f, 3.2f);

                    burst.root.anchoredPosition = new Vector2(UnityEngine.Random.Range(-410f, 410f), UnityEngine.Random.Range(-100f, 650f));

                    burst.root.gameObject.SetActive(true);

                    for (int j = 0; j < burst.velocities.Length; j++)

                    {

                        float angle = j * Mathf.PI * 2 / burst.velocities.Length + UnityEngine.Random.Range(-.045f, .045f);

                        burst.velocities[j] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(150f, 360f);

                    }

                }

                float age = now - burst.born;

                if (age > 1.8f) { burst.root.gameObject.SetActive(false); continue; }

                for (int j = 0; j < burst.sparks.Length; j++)

                {

                    Vector2 velocity = burst.velocities[j];

                    Vector2 position = velocity * age - Vector2.up * (90 * age * age);

                    Vector2 direction = velocity - Vector2.up * (180 * age);

                    float fade = (1 - Mathf.Clamp01(age / 1.8f)) * Mathf.Clamp01(age * 20);

                    Color color = colors[j % colors.Length];

                    color.a = fade;

                    burst.sparks[j].color = color;

                    burst.sparks[j].rectTransform.anchoredPosition = position;

                    burst.sparks[j].rectTransform.localScale = Vector3.one * Mathf.Lerp(1.1f, .25f, age / 1.8f);

                    burst.tails[j].color = new Color(color.r, color.g, color.b, fade * .65f);

                    burst.tails[j].rectTransform.anchoredPosition = position - direction.normalized * 9;

                    burst.tails[j].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90);

                }

            }

            yield return null;

        }

    }



    private IEnumerator ShowCountdown()

    {

        string[] labels = { "CHUẨN BỊ", "3", "2", "1", "BẮT ĐẦU" };

        var banner = MatchEffectBox("Đếm ngược khai chiến", frame, new Vector2(0, 100), new Vector2(650, 180));

        var art = banner.gameObject.AddComponent<RawImage>();

        art.raycastTarget = false;

        var fallback = BracketLabel(banner, "", 0, 0, 600, Color.white);

        fallback.rectTransform.sizeDelta = new Vector2(600, 130);

        fallback.resizeTextMaxSize = 74;

        fallback.resizeTextMinSize = 42;

        for (int index = 0; index < labels.Length; index++)

        {

            art.texture = MobileDownloadArt.Load<Texture2D>("LiveStream/Cultivation/Countdown/" + index);

            art.enabled = art.texture != null;

            if (art.enabled)

            {

                float width = index == 0 || index == 4 ? 820 : 300;

                banner.sizeDelta = new Vector2(width, width * art.texture.height / art.texture.width);

            }

            fallback.enabled = !art.enabled;

            fallback.text = labels[index];

            if (countdownAudio == null)

            {

                countdownAudio = gameObject.AddComponent<AudioSource>();

                countdownAudio.playOnAwake = false;

                countdownAudio.spatialBlend = 0;

                countdownAudio.volume = .5f;

            }

            var sound = MobileDownloadArt.Load<AudioClip>("Shared/Cultivation/Audio/" +

                (index == 0 ? "ArenaReady" : index == 4 ? "ArenaStart" : "ArenaTick"));

            if (sound != null) countdownAudio.PlayOneShot(sound);

            float duration = index == 0 ? 1.1f : index == 4 ? .55f : 1;

            float started = ArenaTime;

            while (ArenaTime - started < duration)

            {

                float time = (ArenaTime - started) / duration;

                banner.localScale = Vector3.one * Mathf.Lerp(1.18f, 1,

                    Mathf.SmoothStep(0, 1, Mathf.Clamp01(time * 5)));

                yield return null;

            }

        }

        Destroy(banner.gameObject);

    }



    private RectTransform ShowOpeningBracket(List<Fighter> blue, List<Fighter> red)

    {

        var panel = Box("Sơ đồ vòng bảng", frame, new Vector2(0, -35), new Vector2(1840, 830));

        int count = Math.Max(blue.Count, red.Count);

        int slots = Mathf.NextPowerOfTwo(count);

        float spacing = Mathf.Min(110, 1740f / slots);

        float left = -(slots - 1) * spacing / 2;

        const float entryY = -160;

        Color branch = new Color(.84f, .75f, .52f);



        var nodes = new List<float>(count);

        for (int index = 0; index < count; index++)

        {

            float x = left + index * spacing;

            nodes.Add(x);

            DrawBracketEntrant(panel, blue, index, x, -222, spacing - 6, 0);

            DrawBracketEntrant(panel, red, index, x, -312, spacing - 6, 1);

            BracketLine(panel, x, -182, x, entryY, branch);

        }



        float previousY = entryY;

        while (nodes.Count > 1)

        {

            float y = previousY + 94;

            int byes = Mathf.NextPowerOfTwo(nodes.Count) - nodes.Count;

            var next = new List<float>();

            for (int index = 0; index < nodes.Count; index++)

            {

                float first = nodes[index];

                BracketLine(panel, first, previousY, first, y, branch);

                if (index < byes)

                {

                    next.Add(first);

                    continue;

                }

                float second = nodes[++index];

                BracketLine(panel, second, previousY, second, y, branch);

                BracketLine(panel, first, y, second, y, branch);

                next.Add((first + second) / 2);

            }

            nodes = next;

            previousY = y;

        }

        BracketLabel(panel, "CHUNG KẾT", nodes[0], previousY + 32, 240, Color.white);

        BracketLabel(panel, "Enter để bắt đầu", 0, -388, 500, Color.white);

        return panel;

    }



    private void DrawBracketEntrant(Transform panel, List<Fighter> team, int index,

        float x, float y, float width, int side)

    {

        bool hasEntrant = index < team.Count && team[index] != null;

        string name = hasEntrant ? team[index].state.displayName : "Miễn đấu";

        if (hasEntrant) side = teams[0].Contains(team[index]) ? 0 : 1;

        var label = BracketLabel(panel, name, x, y - 24, width, hasEntrant ? FactionColor(team[index]) : Color.gray);

        label.rectTransform.sizeDelta = new Vector2(width, 48);

        label.resizeTextMinSize = 10;

        label.resizeTextMaxSize = 19;

        if (hasEntrant) AddBracketAvatar(panel, team[index], x, y + 12);

    }



    private void AddBracketAvatar(Transform panel, Fighter fighter, float x, float y)

    {

        string url = PlayerPrefs.GetString("TikTokAvatar:" + fighter.state.userId.ToLowerInvariant());

        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri avatar) || avatar.Scheme != Uri.UriSchemeHttps)

            return;

        var icon = Box("Avatar TikTok", panel, new Vector2(x, y), new Vector2(21, 21))

            .gameObject.AddComponent<RawImage>();

        icon.enabled = false;

        icon.raycastTarget = false;

        StartCoroutine(LoadBracketAvatar(icon, avatar.AbsoluteUri));

    }



    private IEnumerator LoadBracketAvatar(RawImage icon, string url)

    {

        using var request = UnityWebRequestTexture.GetTexture(url, true);

        request.timeout = 5;

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success) yield break;

        var texture = DownloadHandlerTexture.GetContent(request);

        if (icon == null)

        {

            Destroy(texture);

            yield break;

        }

        icon.texture = texture;

        icon.enabled = true;

        while (icon != null) yield return null;

        Destroy(texture);

    }



    private static void BracketLine(Transform parent, float x1, float y1, float x2, float y2, Color color)

    {

        var rect = Box("Nhánh đấu", parent, new Vector2((x1 + x2) / 2, (y1 + y2) / 2),

            new Vector2(Mathf.Max(2, Mathf.Abs(x2 - x1)), Mathf.Max(2, Mathf.Abs(y2 - y1))));

        var line = rect.gameObject.AddComponent<Image>();

        line.color = color;

        line.raycastTarget = false;

    }



    private Text BracketLabel(Transform panel, string value, float x, float y, float width, Color color)

    {

        var label = Box("Dòng sơ đồ", panel, new Vector2(x, y), new Vector2(width, 32))

            .gameObject.AddComponent<Text>();

        label.font = uiFont;

        label.fontSize = 24;

        label.resizeTextForBestFit = true;

        label.resizeTextMinSize = 16;

        label.resizeTextMaxSize = 24;

        label.alignment = TextAnchor.MiddleCenter;

        label.supportRichText = false;

        label.color = color;

        label.horizontalOverflow = HorizontalWrapMode.Wrap;

        var outline = label.gameObject.AddComponent<Outline>();

        outline.effectColor = new Color(0, 0, 0, .95f);

        outline.effectDistance = new Vector2(2, -2);

        label.text = value;

        return label;

    }



    private Color FactionColor(Fighter fighter)

    {

        if (fighter == null) return Color.gray;

        if (fighter.elixir || fighter.sect == "dankhe") return new Color(.18f, 1f, .4f);

        return FactionSide(fighter) == 1 ? new Color(1f, .3f, .32f) : new Color(.4f, .79f, 1f);

    }



    private int FactionSide(Fighter fighter) => fighter.factionSide >= 0 ? fighter.factionSide : teams[0].Contains(fighter) ? 0 : 1;



    private static List<int> ArenaSeedOrder(int size)

    {

        var order = new List<int> { 1, 2 };

        for (int width = 4; width <= size; width *= 2)

        {

            var next = new List<int>();

            foreach (int seed in order) { next.Add(seed); next.Add(width + 1 - seed); }

            order = next;

        }

        return order;

    }



    private static List<Fighter> Shuffle(List<Fighter> fighters)

    {

        var shuffled = new List<Fighter>(fighters);

        for (int i = shuffled.Count - 1; i > 0; i--)

        {

            int j = UnityEngine.Random.Range(0, i + 1);

            var fighter = shuffled[i];

            shuffled[i] = shuffled[j];

            shuffled[j] = fighter;

        }

        return shuffled;

    }



    private readonly HashSet<GameObject> matchEffects = new HashSet<GameObject>();



    private RectTransform MatchEffectBox(string name, Transform parent, Vector2 point, Vector2 size)

    {

        RectTransform effect = Box(name, parent, point, size);

        matchEffects.Add(effect.gameObject);

        return effect;

    }



    private void CleanupMatchEffects()

    {

        foreach (Coroutine strike in arenaStrikes) if (strike != null) StopCoroutine(strike);

        arenaStrikes.Clear();

        foreach (GameObject effect in matchEffects)

            if (effect != null)

            {

                effect.SetActive(false);

                Destroy(effect);

            }

        matchEffects.Clear();

        if (skillVoiceAudio != null) skillVoiceAudio.Stop();

        if (skillSfxAudio != null) skillSfxAudio.Stop();

        if (countdownAudio != null) countdownAudio.Stop();

    }



    private IEnumerator Duel(Fighter first, Fighter second, string round, List<Fighter> winners)

    {

        SavedArenaMatch saved = !soloSession ? SavedMatch(round, first, second) : null;

        if (saved != null)

        {

            Fighter restoredWinner = string.Equals(saved.winner, first.state.userId, StringComparison.OrdinalIgnoreCase) ? first : second;

            lastLoser = restoredWinner == first ? second : first;

            winners.Add(restoredWinner);

            ArenaMatchEntry restoredEntry = roundMatches.Find(match => match.first == first && match.second == second);

            if (restoredEntry != null) restoredEntry.winner = restoredWinner;

            yield break;

        }

        CloseArenaPanels();

        CleanupMatchEffects();

        try

        {



        duelFirst = first;

        duelSecond = second;

        ArenaMatchEntry matchEntry = !soloSession ? roundMatches.Find(match => match.first == first && match.second == second) : null;

        if (matchEntry != null) { matchEntry.fighting = true; InvalidateMatchesPanel(); }

        duelWinner = null;

        decisiveLoser = null;

        arenaSpeed = 1;

        int firstSide = FactionSide(first);

        int secondSide = FactionSide(second);

        first.demonBody = second.demonBody = false;

        first.thanhDiem = second.thanhDiem = false;

        first.danFireTurns = second.danFireTurns = 0;

        first.usedThaoMoc = second.usedThaoMoc = false;

        first.usedHuyetThu = second.usedHuyetThu = false;

        first.weakenedAttacks = second.weakenedAttacks = 0;

        first.slowedAttacks = second.slowedAttacks = 0;

        first.danFireDamage = second.danFireDamage = 0;

        first.danFireSource = second.danFireSource = null;

        first.thaoMocBuff = second.thaoMocBuff = false;

        first.hp = first.maxHp = CultivationSiege.MaxBattleHealth(first.state) * BotStatMultiplier(first.state);

        second.hp = second.maxHp = CultivationSiege.MaxBattleHealth(second.state) * BotStatMultiplier(second.state);

        first.equipment.Reset(first.state,first.maxHp,ArenaTime);

        second.equipment.Reset(second.state,second.maxHp,ArenaTime);

        first.portrait = Portrait(first, firstSide, loiDai ? SoloArenaCenter + new Vector2(-215, 220) : new Vector2(-510, -190), 130);

        second.portrait = Portrait(second, secondSide, loiDai ? new Vector2(320, -180) : new Vector2(510, -190), 130);

        CreateArenaHealth(first, firstSide);

        CreateArenaHealth(second, secondSide);

        Show(round + "\n" + first.state.displayName + "  •  " + second.state.displayName);

        skipArenaDuel = false;

        arenaDuelStartFrame = Time.frameCount;

        arenaStrikes.Clear();

        Fighter predictedWinner = CalculateArenaWinner(first, second, firstSide, secondSide);

        var existingChildren = new HashSet<Transform>();

        foreach (Transform child in frame) existingChildren.Add(child);

        yield return RunSkippableDuel(PlayArenaExchange(first, second, firstSide, secondSide), true);

        if (skipArenaDuel)

        {

            foreach (Coroutine strike in arenaStrikes) if (strike != null) StopCoroutine(strike);

            if (countdownAudio != null) countdownAudio.Stop();

            if (skillVoiceAudio != null) skillVoiceAudio.Stop();

            if (skillSfxAudio != null) skillSfxAudio.Stop();

            foreach (Transform child in frame)

                if (!existingChildren.Contains(child)) Destroy(child.gameObject);

            frame.localScale = Vector3.one;

            frame.anchoredPosition = Vector2.zero;

            SetCastingPose(first, false);

            SetCastingPose(second, false);

            duelWinner = duelWinner ?? predictedWinner;

            (duelWinner == first ? second : first).hp = 0;

            duelWinner.hp = Math.Max(1, duelWinner.hp);

        }

        if (!skipArenaDuel && decisiveLoser != null)

            yield return RunSkippableDuel(FinishArenaDefeat(decisiveLoser));

        arenaSpeed = 1;

        CleanupMatchEffects();

        SetCastingPose(first, false);

        SetCastingPose(second, false);

        if (duelWinner != null) (duelWinner == first ? second : first).hp = 0;

        var winner = duelWinner ?? (first.hp > 0 ? first : second);

        lastLoser = winner == first ? second : first;

        winners.Add(winner);

        RecordArenaMatch(round, first, second, winner);

        if (matchEntry != null)

        {

            matchEntry.fighting = false;

            matchEntry.winner = winner;

            InvalidateMatchesPanel();

        }

        title.text = ArenaDisplayText(round + "\n" + FighterName(winner) + " thắng");

        if (!soloSession) voice.Enqueue(FighterName(winner) + " đã chiến thắng trong " + round + ".", 40);

        title.transform.SetParent(frame.parent, false);

        if (!skipArenaDuel)

        {

            yield return RunSkippableDuel(ZoomSkillCaster(winner, true));

            yield return RunSkippableDuel(ArenaPause(5));

            yield return RunSkippableDuel(ZoomSkillCaster(winner, false));

        }

        frame.localScale = Vector3.one;

        frame.anchoredPosition = Vector2.zero;

        title.transform.SetParent(frame, false);

        Destroy(first.portrait.gameObject);

        Destroy(second.portrait.gameObject);

        duelFirst = duelSecond = duelWinner = null;

        }

        finally

        {

            CleanupMatchEffects();

            arenaSpeed = 1;

            if (frame != null)

            {

                frame.localScale = Vector3.one;

                frame.anchoredPosition = Vector2.zero;

            }

            duelFirst = duelSecond = duelWinner = null;

        }

    }



    private IEnumerator PlayArenaExchange(Fighter first, Fighter second, int firstSide, int secondSide)

    {

        yield return ShowCountdown();

        if (CultivationSiege.CombatPower(second.state) > CultivationSiege.CombatPower(first.state))

        {

            (first, second) = (second, first);

            (firstSide, secondSide) = (secondSide, firstSide);

        }

        for (int turn = 0; turn < 3; turn++)

        {

            if (first.hp <= 0 || second.hp <= 0 || duelWinner != null) yield break;

            yield return CastArenaSkillTurn(first, second, firstSide, turn);

            if (first.hp <= 0 || second.hp <= 0 || duelWinner != null) yield break;

            yield return CastArenaSkillTurn(second, first, secondSide, turn);

        }

        float firstReady = 0, secondReady = 0;

        while (first.hp > 0 && second.hp > 0)

        {

            float now = ArenaTime;

            if (duelWinner == null && now >= firstReady)

            {

                firstReady = now + ArenaAttackDelay(first);

                arenaStrikes.Add(StartCoroutine(Strike(first, second, firstSide)));

            }

            if (duelWinner == null && now >= secondReady)

            {

                secondReady = now + ArenaAttackDelay(second);

                arenaStrikes.Add(StartCoroutine(Strike(second, first, secondSide)));

            }

            yield return null;

        }

    }



    private IEnumerator ArenaPause(float duration)

    {

        float end = ArenaTime + duration;

        while (ArenaTime < end) yield return null;

    }



    private IEnumerator CastArenaSkillTurn(Fighter caster, Fighter target, int side, int turn)

    {

        TickDanFire(caster);

        if (caster.hp <= 0 || duelWinner != null) yield break;

        if (caster.elixir)

        {

            if (turn == 0) yield return CastThanhDiem(caster);

            else if (turn == 1) yield return CastDanHoa(caster, target);

            else yield return CastThanhPhong(caster, target);

            yield break;

        }

        if (side == 0)

        {

            if (turn == 0) yield return CastThaoMoc(caster, target);

            else if (turn == 1) yield return CastDing(caster, target);

            else yield return CastElephant(caster, target);

        }

        else

        {

            if (turn == 0) yield return CastDemonBody(caster);

            else if (turn == 1) yield return CastBloodSword(caster, target);

            else yield return CastHuyetThu(caster, target);

        }

    }



    private IEnumerator RunSkippableDuel(IEnumerator routine, bool stopAtWinner = false)

    {

        var stack = new Stack<IEnumerator>();

        stack.Push(routine);

        try

        {

            while (stack.Count > 0 && !skipArenaDuel && (!stopAtWinner || duelWinner == null || danHoaImpactPlaying))

            {

                IEnumerator current = stack.Peek();

                if (!current.MoveNext())

                {

                    (stack.Pop() as IDisposable)?.Dispose();

                    continue;

                }

                if (current.Current is IEnumerator nested) stack.Push(nested);

                else yield return current.Current;

            }

        }

        finally

        {

            while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();

        }

    }



    private GameObject finalCinematicRoot;

    private VideoPlayer finalCinematicPlayer;

    private RawImage finalCinematicImage;

    private RenderTexture finalCinematicTexture;



    private IEnumerator FinishArenaDefeat(Fighter loser)

    {

        yield return ZoomSkillCaster(loser, true);

        arenaSpeed = .2f;

        float until = Time.realtimeSinceStartup + .8f;

        while (Time.realtimeSinceStartup < until) yield return null;

        arenaSpeed = 1;

        if (skillVoiceAudio != null) skillVoiceAudio.Stop();

        if (skillSfxAudio != null) skillSfxAudio.Stop();

        if (masterContest && duelWinner != duelFirst) yield return PlayFinalArenaCutscene();

        loser.hp = 0;

        CanvasGroup group = loser.portrait.GetComponent<CanvasGroup>();

        float began = ArenaTime;

        while (ArenaTime - began < .7f)

        {

            if (group != null) group.alpha = 1 - Mathf.Clamp01((ArenaTime - began) / .7f);

            yield return null;

        }

        if (group != null) group.alpha = 0;

    }



    private IEnumerator PlayFinalArenaCutscene()

    {

        bool blood = duelWinner != null && teams[1].Contains(duelWinner);

        string file = Path.Combine(Application.streamingAssetsPath, "Shared/Cultivation",

            blood ? "HuyetKheSectMasterDuel.mp4" : "SectMasterDuel.mp4");

        if (!File.Exists(file)) { Debug.LogWarning("Thiếu video đấu pháp: " + file); yield break; }

        if (finalCinematicRoot == null)

        {

            var root = Box("Pooled final duel cutscene", frame.parent, Vector2.zero, frame.sizeDelta);

            finalCinematicRoot = root.gameObject;

            root.gameObject.AddComponent<Image>().color = Color.black;

            finalCinematicImage = Box("Video", root, Vector2.zero, frame.sizeDelta).gameObject.AddComponent<RawImage>();

            finalCinematicImage.raycastTarget = false;

            var fit = finalCinematicImage.gameObject.AddComponent<AspectRatioFitter>();

            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            finalCinematicPlayer = root.gameObject.AddComponent<VideoPlayer>();

            finalCinematicPlayer.playOnAwake = false;

            finalCinematicPlayer.isLooping = false;

            finalCinematicPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;

            finalCinematicPlayer.audioOutputMode = VideoAudioOutputMode.Direct;

            finalCinematicPlayer.renderMode = VideoRenderMode.RenderTexture;

            finalCinematicTexture = new RenderTexture(1080, 1920, 0);

            finalCinematicPlayer.aspectRatio = VideoAspectRatio.FitInside;

            finalCinematicPlayer.targetTexture = finalCinematicTexture;

            finalCinematicImage.texture = finalCinematicTexture;

        }

        bool ended = false, failed = false;

        void OnEnd(VideoPlayer player) => ended = true;

        void OnError(VideoPlayer player, string error) { failed = true; Debug.LogWarning(error); }

        finalCinematicRoot.SetActive(true);

        finalCinematicRoot.transform.SetAsLastSibling();

        finalCinematicImage.enabled = false;

        finalCinematicPlayer.loopPointReached += OnEnd;

        finalCinematicPlayer.errorReceived += OnError;

        try

        {

            finalCinematicPlayer.url = new Uri(file).AbsoluteUri;

            finalCinematicPlayer.Prepare();

            float deadline = Time.realtimeSinceStartup + 8;

            while (!failed && !finalCinematicPlayer.isPrepared && Time.realtimeSinceStartup < deadline)

                yield return null;

            if (!failed && finalCinematicPlayer.isPrepared)

            {

                int width = Mathf.Max(1, (int)finalCinematicPlayer.width);

                int height = Mathf.Max(1, (int)finalCinematicPlayer.height);

                if (finalCinematicTexture.width != width || finalCinematicTexture.height != height)

                {

                    finalCinematicPlayer.targetTexture = null;

                    finalCinematicTexture.Release();

                    Destroy(finalCinematicTexture);

                    finalCinematicTexture = new RenderTexture(width, height, 0);

                    finalCinematicPlayer.targetTexture = finalCinematicTexture;

                    finalCinematicImage.texture = finalCinematicTexture;

                }

                finalCinematicImage.GetComponent<AspectRatioFitter>().aspectRatio =

                    finalCinematicPlayer.height > 0 ? (float)finalCinematicPlayer.width / finalCinematicPlayer.height : 16f / 9;

                if (finalCinematicPlayer.audioTrackCount > 0) finalCinematicPlayer.SetDirectAudioVolume(0, 1);

                finalCinematicPlayer.Play();

                deadline = Time.realtimeSinceStartup + Mathf.Max(12, (float)finalCinematicPlayer.length + 5);

                while (!failed && !ended && Time.realtimeSinceStartup < deadline)

                {

                    finalCinematicImage.enabled = finalCinematicPlayer.frame >= 0;

                    yield return null;

                }

            }

        }

        finally

        {

            finalCinematicPlayer.Stop();

            finalCinematicPlayer.loopPointReached -= OnEnd;

            finalCinematicPlayer.errorReceived -= OnError;

            finalCinematicRoot.SetActive(false);

        }

    }



    private static double BotStatMultiplier(DiscipleState state) => state.IsSimulation ? .1 : 1;



    public static string PredictSoloWinner(DiscipleState first, DiscipleState second, bool blood)

    {

        var a = new Fighter { state = first, maxHp = CultivationSiege.MaxBattleHealth(first) * BotStatMultiplier(first) };

        var b = new Fighter { state = second, maxHp = CultivationSiege.MaxBattleHealth(second) * BotStatMultiplier(second) };

        return CalculateArenaWinner(a, b, blood ? 1 : 0, blood ? 1 : 0).state.userId;

    }



    private static Fighter CalculateArenaWinner(Fighter first, Fighter second, int firstSide, int secondSide)

    {

        if (CultivationSiege.CombatPower(second.state) > CultivationSiege.CombatPower(first.state))

        {

            (first, second) = (second, first);

            (firstSide, secondSide) = (secondSide, firstSide);

        }

        var a=new Fighter {state=first.state,maxHp=first.maxHp,elixir=first.elixir};

        var b=new Fighter {state=second.state,maxHp=second.maxHp,elixir=second.elixir};

        a.hp=a.maxHp;b.hp=b.maxHp;

        a.equipment.Reset(a.state,a.maxHp,0);b.equipment.Reset(b.state,b.maxHp,0);

        for (int turn=0;turn<3;turn++)

        {

            SimulateArenaSkillTurn(a,b,firstSide,turn);

            if(b.hp<=0)return first;

            SimulateArenaSkillTurn(b,a,secondSide,turn);

            if(a.hp<=0)return second;

        }

        double readyA=0,readyB=0;

        for(int i=0;i<100000;i++)

        {

            if(readyA<=readyB)

            {

                SimulateDanFire(a);

                if(a.hp<=0)return second;

                SimulateHit(a,b,BattleAttack(a),false,readyA);

                readyA+=ArenaAttackDelay(a);

                if(b.hp<=0)return first;

            }

            else

            {

                SimulateDanFire(b);

                if(b.hp<=0)return first;

                SimulateHit(b,a,BattleAttack(b),false,readyB);

                readyB+=ArenaAttackDelay(b);

                if(a.hp<=0)return second;

            }

        }

        return a.hp/a.maxHp>=b.hp/b.maxHp?first:second;

    }



    private static void SimulateArenaSkillTurn(Fighter caster, Fighter target, int side, int turn)

    {

        SimulateDanFire(caster);

        if (caster.hp <= 0) return;

        if (caster.elixir)

        {

            if (turn == 0) ApplyThanhDiem(caster);

            else if (turn == 1)

            {

                SimulateHit(caster,target,BattleAttack(caster)*1.8,true,0);

                target.danFireTurns=5;target.danFireDamage=BattleAttack(caster)*.2;target.danFireSource=caster;

            }

            else

            {

                bool burning=target.danFireTurns>0;

                if(burning)target.danFireDamage=Math.Max(target.danFireDamage,BattleAttack(caster)*.4);

                SimulateHit(caster,target,BattleAttack(caster)*(burning?3.5:3),true,0);

            }

            return;

        }

        if (side == 1 && turn == 0)

        {

            if (caster.demonBody) return;

            caster.demonBody = true;

            double addedHp = caster.maxHp * .5;

            caster.maxHp += addedHp;

            caster.hp = Math.Min(caster.maxHp, caster.hp + addedHp);

            return;

        }

        if (side == 0 && turn == 0) ApplyThaoMocBuff(caster);

        double multiplier = side == 1 ? 2.5 : turn == 1 ? 1.8 : 3;

        if (target.hp > 0) SimulateHit(caster,target,BattleAttack(caster)*multiplier,true,0);

        if (side == 0 && turn == 0) target.slowedAttacks=4;

        if (side == 1 && turn == 2) target.weakenedAttacks=4;

    }



    private static void SimulateHit(Fighter attacker,Fighter target,double raw,bool skill,double now)

    {

        if (!skill && attacker.weakenedAttacks>0)

        {

            raw*=.75;

            attacker.weakenedAttacks--;

        }

        CultivationEquipment.Tick(attacker.state,attacker.equipment,ref attacker.hp,attacker.maxHp,now);

        CultivationEquipment.Tick(target.state,target.equipment,ref target.hp,target.maxHp,now);

        double damage=CultivationEquipment.Outgoing(attacker.state,attacker.equipment,raw,skill,target.hp/target.maxHp);

        CultivationEquipment.Receive(target.state,target.equipment,ref target.hp,target.maxHp,damage,skill);

        if(skill)CultivationEquipment.AfterUltimate(attacker.state,ref attacker.hp,attacker.maxHp);

    }



    private int Alive(int side) => teams[side].Count(fighter => fighter.hp > 0);



    private void Show(string message)

    {

        title.text = ArenaDisplayText(message);

        title.transform.SetAsLastSibling();

        if (!soloSession) voice.Enqueue(message.Replace("\n", ". "), 40);

    }



    private void Deploy(int side)

    {

        int columns = loiDai ? 8 : Mathf.CeilToInt(Mathf.Sqrt(teams[side].Count / 3f));

        int rows = loiDai ? 4 : Mathf.CeilToInt(teams[side].Count / (float)columns);

        float width = 395f / columns;

        float height = 1250f / rows;

        for (int i = 0; i < teams[side].Count; i++)

        {

            var fighter = teams[side][i];

            var destination = new Vector2((side == 0 ? -1 : 1) * (85 + (i % columns + .5f) * width),

                565 - (i / columns + .5f) * height);

            fighter.portrait = Portrait(fighter, side, destination, Mathf.Min(width, height) * .9f);

            StartCoroutine(FlyIn(fighter.portrait.rectTransform, destination, side));

        }

    }



    private IEnumerator FlyIn(RectTransform portrait, Vector2 destination, int side)

    {

        Vector2 origin = destination + Vector2.right * (side == 0 ? -620 : 620);

        float start = ArenaTime;

        while (ArenaTime - start < 1.4f)

        {

            portrait.anchoredPosition = Vector2.Lerp(origin, destination,

                Mathf.SmoothStep(0, 1, (ArenaTime - start) / 1.4f));

            yield return null;

        }

        portrait.anchoredPosition = destination;

    }



    private void SetCastingPose(Fighter caster, bool casting)

    {

        if (caster.body == null) return;

        if (!casting)

        {

            caster.body.sprite = caster.idleSprite;

            caster.body.rectTransform.localScale = Vector3.one;

            return;

        }

        if (caster.state.realm < DiscipleState.HeavenlyRealm) return;

        string faction = FactionSide(caster) == 0 ? "LinhKhe" : "HuyetKhe";

        int realm = Mathf.Min(caster.state.realm, 9);

        string key = faction + "-" + realm + "-" + caster.state.appearance;

        if (!castingSprites.TryGetValue(key, out Sprite sprite))

        {

            var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/CastPoses/" + key);

            if (texture == null) return;

            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),

                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);

            castingSprites[key] = sprite;

        }

        caster.body.sprite = sprite;

        caster.body.rectTransform.localScale = new Vector3(caster.portrait.rectTransform.anchoredPosition.x > 0 ? -1 : 1, 1, 1);

    }



    private IEnumerator ShowSkillBanner(Fighter caster, string skill)

    {

        SetCastingPose(caster, true);

        yield return null;

        if (skill == "Tử Khí Hoá Đỉnh")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "DingVoiceMale" : "DingVoiceFemale");

        else if (skill == "Long Tượng Hoá Hải Kinh")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "ElephantVoiceMale" : "ElephantVoiceFemale");

        else if (skill == "Huyết Sát Giới")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "BloodSwordVoiceMale" : "BloodSwordVoiceFemale");

        else if (skill == "Đan Hoả Phần Thiên" || skill == "Đan Hỏa Phần Thiên")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "DanHoaVoiceMale" : "DanHoaVoiceFemale");

        else if (skill == "Thanh Phong Quyển Diệp")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "ThanhPhongVoiceMale" : "ThanhPhongVoiceFemale");

        else if (skill == "Thanh Diễm Hộ Thể")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "ThanhDiemVoiceMale" : "ThanhDiemVoiceFemale");

        else if (skill == "Huyết Thủ Chưởng")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "HuyetThuVoiceMale" : "HuyetThuVoiceFemale");

        else if (skill == "Thảo Mộc Giai Binh")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "ThaoMocVoiceMale" : "ThaoMocVoiceFemale");

        else if (skill == "Thập Tượng Man Quỷ Thân")

            PlaySkillAudio(ref skillVoiceAudio, caster.state.Gender == 0 ? "DemonBodyVoiceMale" : "DemonBodyVoiceFemale");

        yield return ZoomSkillCaster(caster, true);

        bool fromLeft = teams[0].Contains(caster);

        var panel = MatchEffectBox("Tên chiêu " + skill, frame, Vector2.zero, new Vector2(1000, 425));

        panel.SetParent(frame.parent, false);

        var art = panel.gameObject.AddComponent<RawImage>();

        string banner = skill switch

        {

            "Tử Khí Hoá Đỉnh" => "DingSkillBanner",

            "Long Tượng Hoá Hải Kinh" => "ElephantSkillBanner",

            "Thảo Mộc Giai Binh" => "ThaoMocSkillBanner",

            "Huyết Thủ Chưởng" => "HuyetThuSkillBanner",

            "Huyết Sát Giới" => "BloodSlaughterBanner",

            "Thập Tượng Man Quỷ Thân" => "DemonBodyBanner",

            "Thanh Diễm Hộ Thể" => "ThanhDiemSkillBanner",

            "Đan Hoả Phần Thiên" => "DanHoaSkillBanner",

            "Thanh Phong Quyển Diệp" => "ThanhPhongSkillBanner",

            _ => "DingSkillBanner"

        };

        art.texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/" + banner);

        if (art.texture != null)

            panel.sizeDelta = new Vector2(loiDai ? 900 : 1000,

                (loiDai ? 900f : 1000f) * art.texture.height / art.texture.width);

        art.raycastTarget = false;

        var group = panel.gameObject.AddComponent<CanvasGroup>();

        if (arenaNameFont == null) arenaNameFont = TMPro.TMP_FontAsset.CreateFontAsset(uiFont);

        var owner = Box("Người thi triển", panel, new Vector2(140, -panel.sizeDelta.y * .33f),

            new Vector2(600, 36)).gameObject.AddComponent<TMPro.TextMeshProUGUI>();

        owner.font = arenaNameFont;

        owner.spriteAsset = BeeSpriteAsset();

        owner.tintAllSprites = false;

        owner.text = ArenaDisplayText(caster.state.displayName);

        owner.fontSize = 26;

        owner.alignment = TMPro.TextAlignmentOptions.Center;

        owner.color = FactionColor(caster);

        owner.richText = false;

        owner.raycastTarget = false;

        bool thanhDiemSfxPlayed = false;

        float started = ArenaTime;

        float origin = (fromLeft ? -1 : 1) * (frame.sizeDelta.x / 2 + 550);

        while (ArenaTime - started < 1.35f)

        {

            float elapsed = ArenaTime - started;

            // Lead the shield reveal by about one second, during the end of the incantation.

            if (skill == "Thanh Diễm Hộ Thể" && !thanhDiemSfxPlayed && elapsed >= .6f)

            {

                thanhDiemSfxPlayed = true;

                PlaySkillAudio(ref skillSfxAudio, "ThanhDiemSkillSfx");

            }

            float enter = Mathf.SmoothStep(0, 1, elapsed / .32f);

            panel.anchoredPosition = new Vector2(Mathf.Lerp(origin, 0, enter), loiDai ? 580 : 185);

            group.alpha = 1 - Mathf.Clamp01((elapsed - 1.1f) / .25f);

            yield return null;

        }

        Destroy(panel.gameObject);

        if (skillVoiceAudio != null) skillVoiceAudio.Stop();

        string earlySfx = skill == "Thanh Phong Quyển Diệp" ? "ThanhPhongSkillSfx" : null;

        float lead = .4f;

        yield return ZoomSkillCaster(caster, false, earlySfx, lead);

    }



    private IEnumerator ZoomSkillCaster(Fighter caster, bool zoomIn, string earlySfx = null, float lead = 0)

    {

        Vector3 initialScale = frame.localScale;

        Vector2 initialPosition = frame.anchoredPosition;

        float scale = zoomIn ? (loiDai ? 1.65f : 2.2f) : 1;

        Vector2 focus = caster.portrait.rectTransform.anchoredPosition + Vector2.up * 65;

        Vector2 destination = zoomIn ? -focus * scale + Vector2.down * 80 : Vector2.zero;

        if (loiDai)

        {

            // Keep the scaled battlefield covering the stationary portrait viewport.

            // The viewport itself never moves or zooms with the fighter.

            Vector2 margin = frame.sizeDelta * ((scale - 1) * .5f);

            destination.x = Mathf.Clamp(destination.x, -margin.x, margin.x);

            destination.y = Mathf.Clamp(destination.y, -margin.y, margin.y);

        }

        bool sfxPlayed = false;

        float started = ArenaTime;

        while (ArenaTime - started < .45f)

        {

            if (!sfxPlayed && earlySfx != null && ArenaTime - started >= .45f - lead)

            {

                sfxPlayed = true;

                PlaySkillAudio(ref skillSfxAudio, earlySfx);

            }

            float blend = Mathf.SmoothStep(0, 1, (ArenaTime - started) / .45f);

            frame.localScale = Vector3.Lerp(initialScale, Vector3.one * scale, blend);

            frame.anchoredPosition = Vector2.Lerp(initialPosition, destination, blend);

            yield return null;

        }

        if (!sfxPlayed && earlySfx != null) PlaySkillAudio(ref skillSfxAudio, earlySfx);

        frame.localScale = Vector3.one * scale;

        frame.anchoredPosition = destination;

    }



    private void DealArenaDamage(Fighter target, double damage, Fighter attacker, bool skill = false)

    {

        if(target.hp<=0||damage<=0||(loiDai&&duelWinner!=null))return;

        CultivationEquipment.Tick(attacker.state,attacker.equipment,ref attacker.hp,attacker.maxHp,ArenaTime);

        CultivationEquipment.Tick(target.state,target.equipment,ref target.hp,target.maxHp,ArenaTime);

        damage=CultivationEquipment.Outgoing(attacker.state,attacker.equipment,damage,skill,target.hp/Math.Max(1,target.maxHp));

        double dealt=CultivationEquipment.Receive(target.state,target.equipment,ref target.hp,target.maxHp,damage,skill);

        if(skill)CultivationEquipment.AfterUltimate(attacker.state,ref attacker.hp,attacker.maxHp);

        if(loiDai&&target.hp<=0)

        {

            duelWinner=target==duelFirst?duelSecond:duelFirst;

            decisiveLoser=target;target.hp=1;

        }

        if(target.portrait!=null)StartCoroutine(ShowDamageNumber(target.portrait.rectTransform.anchoredPosition,dealt));

    }



    private IEnumerator ShowDamageNumber(Vector2 target, double damage)

    {

        if (arenaNameFont == null) arenaNameFont = TMPro.TMP_FontAsset.CreateFontAsset(uiFont);

        var number = MatchEffectBox("Sát thương", frame, target + Vector2.up * 80, new Vector2(460, 90))

            .gameObject.AddComponent<TMPro.TextMeshProUGUI>();

        number.font = arenaNameFont;

        number.text = "-" + damage.ToString("N0");

        number.alignment = TMPro.TextAlignmentOptions.Center;

        number.fontStyle = TMPro.FontStyles.Bold;

        number.fontSize = 48;

        number.enableAutoSizing = true;

        number.fontSizeMin = 25;

        number.fontSizeMax = 48;

        number.color = new Color(1, .83f, .26f);

        number.outlineColor = new Color32(40, 8, 8, 255);

        number.outlineWidth = .2f;

        number.raycastTarget = false;

        Vector2 origin = number.rectTransform.anchoredPosition +

            Vector2.right * UnityEngine.Random.Range(-24f, 24f);

        float started = ArenaTime;

        while (number != null && ArenaTime - started < .9f)

        {

            float age = (ArenaTime - started) / .9f;

            number.rectTransform.anchoredPosition = origin + Vector2.up * (age * 90);

            number.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1, Mathf.Clamp01(age * 5));

            number.alpha = 1 - Mathf.Clamp01((age - .5f) * 2);

            yield return null;

        }

        if (number != null) Destroy(number.gameObject);

    }



    private static double BattleAttack(Fighter fighter) =>

        CultivationSiege.AttackDamage(fighter.state) * BotStatMultiplier(fighter.state) * (fighter.thanhDiem ? 1.2 : fighter.demonBody ? 1.5 : fighter.thaoMocBuff ? 1.3 : 1);



    private static void SimulateDanFire(Fighter fighter)

    {

        if (fighter.hp <= 0 || fighter.danFireTurns <= 0) return;

        fighter.danFireTurns--;

        CultivationEquipment.Receive(fighter.state,fighter.equipment,ref fighter.hp,fighter.maxHp,fighter.danFireDamage,true);

    }



    private void TickDanFire(Fighter fighter)

    {

        if (fighter.hp <= 0 || fighter.danFireTurns <= 0 || duelWinner != null) return;

        fighter.danFireTurns--;

        // Fixed burn damage is resolved once per action, never once per sword/hit.

        double dealt = CultivationEquipment.Receive(fighter.state,fighter.equipment,ref fighter.hp,fighter.maxHp,fighter.danFireDamage,true);

        if (fighter.portrait != null) StartCoroutine(ShowDamageNumber(fighter.portrait.rectTransform.anchoredPosition,dealt));

        if (loiDai && fighter.hp <= 0)

        {

            duelWinner = fighter == duelFirst ? duelSecond : duelFirst;

            decisiveLoser = fighter; fighter.hp = 1;

        }

    }



    private static void ConfigureDanFire(RawImage fire, Texture shape, Rect atlas, Vector2 size, bool flip=false)

    {

        fire.material.SetTexture("_ShapeTex",shape);

        fire.material.SetVector("_ShapeRect",new Vector4(atlas.x,atlas.y,atlas.width,atlas.height));

        fire.material.SetFloat("_FlipX",flip?1:0);

        fire.rectTransform.sizeDelta=size*1.5f;

    }



    private IEnumerator AttachDanBurn(Fighter target, RawImage[] flames, RectTransform burnRoot)

    {

        try

        {

            while(burnRoot!=null&&target.portrait!=null&&target.hp>0&&target.danFireTurns>0&&duelWinner==null)

            {

                for(int i=0;i<flames.Length;i++)

                {

                    if(flames[i]==null)continue;

                    flames[i].enabled=target.danFireTurns>0;

                    flames[i].color=Color.white;

                }

                yield return null;

            }

        }

        finally

        {

            if(burnRoot!=null)Destroy(burnRoot.gameObject);

            foreach(var fire in flames)if(fire!=null&&fire.material!=null)Destroy(fire.material);

        }

    }



    private IEnumerator CastDanHoa(Fighter caster, Fighter target)

    {

        yield return ShowSkillBanner(caster,"Đan Hoả Phần Thiên");

        PlaySkillAudio(ref skillSfxAudio, "DanHoaSkillSfx");

        danHoaImpactPlaying = true;

        Vector2 landing=target.portrait.rectTransform.anchoredPosition+Vector2.down*100;

        var root=MatchEffectBox("Đan Hoả Phần Thiên",frame,landing,Vector2.zero);

        var pot=Box("Đan lô",root,Vector2.zero,new Vector2(310,310)).gameObject.AddComponent<RawImage>();

        pot.texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DanKhe/LoDinh");pot.raycastTarget=false;

        var broken=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DanHoaBrokenCauldron");

        var debris=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DanHoaFragments");

        var shards=new RawImage[18];var speeds=new Vector2[18];var spins=new float[18];

        for(int i=0;i<shards.Length;i++)

        {

            float size=UnityEngine.Random.Range(40f,90f);

            shards[i]=Box("Mảnh đan lô",root,Vector2.zero,new Vector2(size,size)).gameObject.AddComponent<RawImage>();

            shards[i].texture=debris;shards[i].raycastTarget=false;shards[i].enabled=false;

            int part=i%6;shards[i].uvRect=new Rect((part%3)/3f,(1-part/3)*.5f,1f/3f,.5f);

            float angle=UnityEngine.Random.Range(.12f,Mathf.PI-.12f);

            speeds[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*UnityEngine.Random.Range(220f,540f);

            spins[i]=UnityEngine.Random.Range(-400f,400f);

        }

        var fireShader=MobileDownloadArt.Load<Shader>("Shared/Cultivation/DanHoaEdgeFire");

        var flameFlow=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DanHoaFlameFlow");

        var fireTexture=pot.texture;

        var rain=new RawImage[1];

        for(int i=0;i<rain.Length;i++)

        {

            rain[i]=Box("Đốm lửa quanh đan lô",root,Vector2.zero,new Vector2(475,475)).gameObject.AddComponent<RawImage>();

            rain[i].texture=Texture2D.whiteTexture;

            rain[i].raycastTarget=false;rain[i].enabled=fireShader!=null;

            if(fireShader!=null)

            {

                rain[i].material=new Material(fireShader);

                rain[i].material.SetTexture("_FlameTex",flameFlow);

                ConfigureDanFire(rain[i],fireTexture,new Rect(0,0,1,1),pot.rectTransform.sizeDelta);

                // The cauldron needs a tight outline, not the larger character/wheel flames.

                rain[i].material.SetFloat("_RimWidth",.012f);

                rain[i].material.SetFloat("_TongueHeight",.055f);

            }

        }

        bool hit=false;bool flamesTransferred=false;float start=ArenaTime;

        try

        {

            while(ArenaTime-start<3.8f)

            {

                float now=ArenaTime;float elapsed=now-start;float after=Mathf.Max(0,elapsed-1.25f);

                float fall=Mathf.Clamp01((elapsed-.65f)/.6f);

                pot.rectTransform.anchoredPosition=new Vector2(0,100+520*(1-fall*fall));

                // Hold the broken sprite at full opacity before fading it out.

                float potAlpha=elapsed<1.25f?Mathf.Clamp01(elapsed*4):1-Mathf.Clamp01((after-.8f)/.7f);

                pot.color=new Color(1,1,1,potAlpha);

                if(hit)pot.rectTransform.localScale=Vector3.one*(1+.12f*Mathf.Clamp01(after/.12f));

                for(int i=0;!flamesTransferred&&i<rain.Length;i++)

                {

                    float orbitX=0;

                    float orbitY=0;

                    float bob=0;

                    rain[i].enabled=fireShader!=null&&fireTexture!=null;

                    rain[i].rectTransform.anchoredPosition=pot.rectTransform.anchoredPosition+new Vector2(orbitX,orbitY+bob);

                    rain[i].color=new Color(1,1,1,Mathf.Clamp01(elapsed*5));

                }

                if(!hit&&elapsed>=1.25f)

                {

                    hit=true;pot.texture=broken;

                    DealArenaDamage(target,BattleAttack(caster)*1.8,caster,true);

                    target.danFireTurns=5;target.danFireDamage=BattleAttack(caster)*.2;target.danFireSource=caster;

                    // Transfer the central flame from the falling cauldron to the victim.

                    var burnRoot=MatchEffectBox("Thiêu đốt - 5 lượt",target.portrait.transform,Vector2.zero,Vector2.zero);

                    for(int i=0;i<rain.Length;i++)

                    {

                        rain[i].rectTransform.SetParent(burnRoot,false);

                        rain[i].rectTransform.anchoredPosition=Vector2.zero;

                        var body=target.body!=null?target.body:target.portrait;

                        if(body.sprite!=null&&fireShader!=null)

                        {

                            var sr=body.sprite.textureRect;

                            var tex=body.sprite.texture;

                            ConfigureDanFire(rain[i],tex,new Rect(sr.x/tex.width,sr.y/tex.height,sr.width/tex.width,sr.height/tex.height),

                                body.rectTransform.sizeDelta,body.rectTransform.localScale.x<0);

                            rain[i].material.SetFloat("_RimWidth",.032f);

                            rain[i].material.SetFloat("_TongueHeight",.14f);

                        }

                        rain[i].color=Color.white;

                    }

                    var burnFlames=new List<RawImage>(rain);

                    int wheels=CultivationArtifactSelection.VisibleWheels(target.state.realm);

                    if(wheels>0&&fireShader!=null)

                    {

                        int outerIndex=wheels-1;

                        var wheel=CultivationArtifacts.Wheel(CultivationArtifactSelection.WheelFor(target.state,outerIndex));

                        if(wheel!=null)

                        {

                            float bodySize=target.portrait.rectTransform.sizeDelta.x;

                            float diameter=bodySize*CultivationArtifactSelection.WheelDiameter(outerIndex);

                            var wheelFire=Box("Lửa cháy vòng sáng",burnRoot,Vector2.up*bodySize*.12f,Vector2.one*diameter)

                                .gameObject.AddComponent<RawImage>();

                            wheelFire.texture=Texture2D.whiteTexture;wheelFire.raycastTarget=false;

                            wheelFire.material=new Material(fireShader);

                            wheelFire.material.SetTexture("_FlameTex",flameFlow);

                            var wr=wheel.textureRect;var wt=wheel.texture;

                            ConfigureDanFire(wheelFire,wt,new Rect(wr.x/wt.width,wr.y/wt.height,wr.width/wt.width,wr.height/wt.height),Vector2.one*diameter);

                            burnFlames.Add(wheelFire);

                        }

                    }

                    flamesTransferred=true;

                    StartCoroutine(AttachDanBurn(target,burnFlames.ToArray(),burnRoot));

                }

                if(hit)

                {

                    root.anchoredPosition=landing+Vector2.right*(Mathf.Sin(after*100)*14*Mathf.Exp(-after*8));

                    for(int i=0;i<shards.Length;i++)

                    {

                        shards[i].enabled=debris!=null;

                        shards[i].rectTransform.anchoredPosition=Vector2.up*100+speeds[i]*Mathf.Max(0,after-.08f)-Vector2.up*(290*Mathf.Pow(Mathf.Max(0,after-.08f),2));

                        shards[i].rectTransform.localRotation=Quaternion.Euler(0,0,i*37+after*spins[i]);

                        shards[i].color=new Color(1,1,1,1-Mathf.Clamp01((after-.65f)/1.4f));

                    }



                }

                yield return null;

            }

        }

        finally

        {

            danHoaImpactPlaying = false;

            if(!flamesTransferred)foreach(var fire in rain)if(fire!=null&&fire.material!=null)Destroy(fire.material);

            if(root!=null)Destroy(root.gameObject);

            SetCastingPose(caster,false);

        }

    }



    private IEnumerator CastThanhPhong(Fighter caster, Fighter target)

    {

        yield return ShowSkillBanner(caster,"Thanh Phong Quyển Diệp");

        Vector2 from=caster.portrait.rectTransform.anchoredPosition;

        Vector2 targetOrigin=target.portrait.rectTransform.anchoredPosition;

        Vector2 direction=(targetOrigin-from).normalized;

        Vector2 across=new Vector2(-direction.y,direction.x);

        Vector2 to=targetOrigin+direction*160;

        var root=MatchEffectBox("Thanh Phong Quyển Diệp",frame,Vector2.zero,Vector2.zero);

        var wind=Box("Luồng gió",root,(from+to)*.5f,new Vector2(Vector2.Distance(from,to)+180,340))

            .gameObject.AddComponent<RawImage>();

        wind.texture=Texture2D.whiteTexture;wind.raycastTarget=false;

        wind.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);

        var shader=MobileDownloadArt.Load<Shader>("Shared/Cultivation/ThanhPhongWind");

        Material material=shader!=null?new Material(shader):null;

        wind.material=material;wind.enabled=material!=null;

        var leafTexture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/ThanhPhongLeaf");

        var leaves=new RawImage[6];var phases=new float[6];var speeds=new float[6];

        for(int i=0;i<leaves.Length;i++)

        {

            float size=UnityEngine.Random.Range(30f,48f);

            leaves[i]=Box("Lá cuốn theo gió",root,from,new Vector2(size,size)).gameObject.AddComponent<RawImage>();

            leaves[i].texture=leafTexture;leaves[i].raycastTarget=false;leaves[i].enabled=leafTexture!=null;

            phases[i]=UnityEngine.Random.Range(0,Mathf.PI*2);speeds[i]=UnityEngine.Random.Range(.85f,1.15f);

        }

        bool hit=false;float started=ArenaTime;

        danHoaImpactPlaying=true;

        try

        {

            while(ArenaTime-started<2.1f)

            {

                float elapsed=ArenaTime-started;

                float progress=Mathf.Clamp01(elapsed/1.6f);

                if(material!=null)material.SetFloat("_Progress",progress);

                wind.color=new Color(1,1,1,1-Mathf.Clamp01((elapsed-1.5f)/.6f));

                for(int i=0;i<leaves.Length;i++)

                {

                    float t=Mathf.Clamp01((elapsed-i*.065f)/speeds[i]);

                    float arc=Mathf.Sin(t*Mathf.PI);

                    float wave=Mathf.Sin(t*(8+i*.9f)+phases[i]);

                    leaves[i].rectTransform.anchoredPosition=Vector2.Lerp(from,to,t)+across*(wave*(35+i*8)*arc);

                    leaves[i].rectTransform.localRotation=Quaternion.Euler(0,0,phases[i]*Mathf.Rad2Deg+elapsed*(i%2==0?420:-330));

                    leaves[i].rectTransform.localScale=new Vector3(1,.3f+.7f*Mathf.Abs(Mathf.Sin(elapsed*8+phases[i])),1);

                    leaves[i].color=new Color(1,1,1,Mathf.Sin(t*Mathf.PI)*Mathf.Clamp01((2.1f-elapsed)*4));

                }

                if(!hit&&elapsed>=.68f)

                {

                    hit=true;

                    bool burning=target.danFireTurns>0;

                    if(burning)target.danFireDamage=Math.Max(target.danFireDamage,BattleAttack(caster)*.4);

                    DealArenaDamage(target,BattleAttack(caster)*(burning?3.5:3),caster,true);

                }

                if(hit&&target.portrait!=null)

                {

                    float after=elapsed-.68f;

                    float envelope=Mathf.Sin(Mathf.Clamp01(after/1.25f)*Mathf.PI);

                    float gust=.55f+.45f*Mathf.Abs(Mathf.Sin(after*22));

                    target.portrait.rectTransform.anchoredPosition=targetOrigin+direction*(42*envelope*gust)

                        +across*(Mathf.Sin(after*39)*3*envelope);

                }

                yield return null;

            }

        }

        finally

        {

            if(target.portrait!=null)target.portrait.rectTransform.anchoredPosition=targetOrigin;

            danHoaImpactPlaying=false;

            if(material!=null)Destroy(material);

            if(root!=null)Destroy(root.gameObject);

            SetCastingPose(caster,false);

        }

    }



    private static void ApplyThanhDiem(Fighter caster)

    {

        if (caster.thanhDiem) return;

        caster.thanhDiem = true;

        double addedHp = caster.maxHp * .5;

        caster.maxHp += addedHp;

        caster.hp = Math.Min(caster.maxHp, caster.hp + addedHp);

        caster.equipment.shield += caster.maxHp * .25;

    }



    private IEnumerator CastThanhDiem(Fighter caster)

    {

        if (caster.thanhDiem) yield break;

        yield return ShowSkillBanner(caster, "Thanh Diễm Hộ Thể");

        ApplyThanhDiem(caster);

        var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/Skills/ThanhDiemHoThe/JadeFlameShield");

        if (texture != null)

        {

            var aura = MatchEffectBox("Thanh Diễm Hộ Thể", caster.portrait.transform,

                Vector2.zero, new Vector2(390, 390)).gameObject.AddComponent<RawImage>();

            aura.texture = texture;

            aura.raycastTarget = false;

            float start = ArenaTime;

            while (ArenaTime - start < .65f)

            {

                float t = Mathf.Clamp01((ArenaTime - start) / .65f);

                aura.color = new Color(1, 1, 1, t * .8f);

                aura.rectTransform.localScale = Vector3.one * Mathf.Lerp(.65f, 1, t);

                yield return null;

            }

            StartCoroutine(PulseThanhDiem(aura, caster));

        }

        SetCastingPose(caster, false);

    }



    private IEnumerator PulseThanhDiem(RawImage aura, Fighter caster)

    {

        // Static shield after its initial reveal; remains until absorbed or defeated.

        if (aura != null)

        {

            aura.uvRect = new Rect(0, 0, 1, 1);

            aura.color = new Color(1, 1, 1, .75f);

            aura.rectTransform.localScale = Vector3.one;

        }

        while (aura != null && caster.hp > 0 && caster.equipment.shield > 0)

            yield return null;

        if (aura != null) Destroy(aura.gameObject);

    }



    private IEnumerator CastDemonBody(Fighter caster)

    {

        if (caster.demonBody) yield break;

        yield return ShowSkillBanner(caster, "Thập Tượng Man Quỷ Thân");

        PlaySkillAudio(ref skillSfxAudio, "DemonBodySkillSfx");

        var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DemonBodyAura");

        if (texture == null)

        {

            SetCastingPose(caster, false);

            yield break;

        }

        int wheels = CultivationArtifactSelection.VisibleWheels(caster.state.realm);

        float outerDiameter = wheels > 0 ? caster.portrait.rectTransform.sizeDelta.x *

            CultivationArtifactSelection.WheelDiameter(wheels - 1) : 0;

        float auraScale = Mathf.Max(1, outerDiameter * 1.35f / 330f);

        var aura = MatchEffectBox("Man Quỷ Thân", caster.portrait.transform, Vector2.zero,

            new Vector2(330, 370) * auraScale).gameObject.AddComponent<RawImage>();

        aura.texture = texture;

        aura.raycastTarget = false;

        aura.transform.SetAsFirstSibling();

        float started = ArenaTime;

        while (ArenaTime - started < .8f)

        {

            float rise = Mathf.SmoothStep(0, 1, (ArenaTime - started) / .8f);

            aura.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-160, 60, rise) * auraScale);

            aura.color = new Color(1, .65f, .65f, rise * .55f);

            yield return null;

        }

        caster.demonBody = true;

        double addedHp = caster.maxHp * .5;

        caster.maxHp += addedHp;

        caster.hp = Math.Min(caster.maxHp, caster.hp + addedHp);

        caster.equipment.shield *= 1.5;

        CultivationEquipment.AfterUltimate(caster.state,ref caster.hp,caster.maxHp);

        SetCastingPose(caster, false);

        StartCoroutine(PulseDemonBody(aura));

    }



    private IEnumerator PulseDemonBody(RawImage aura)

    {

        while (aura != null)

        {

            aura.color = new Color(1, .65f, .65f, .48f + Mathf.Sin(ArenaTime * 2) * .07f);

            yield return null;

        }

    }



    private IEnumerator CastBloodSword(Fighter caster, Fighter target)

    {

        yield return ShowSkillBanner(caster, "Huyết Sát Giới");

        PlaySkillAudio(ref skillSfxAudio, "BloodSwordSkillSfx");

        var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/BloodSlaughterSword");

        if (texture == null)

        {

            SetCastingPose(caster, false);

            yield break;

        }

        Vector2 origin = caster.portrait.rectTransform.anchoredPosition + Vector2.up * 310;

        Vector2 destination = target.portrait.rectTransform.anchoredPosition;

        var sword = MatchEffectBox("Đại kiếm Huyết Sát", frame, origin, new Vector2(180, 410))

            .gameObject.AddComponent<RawImage>();

        sword.texture = texture;

        sword.raycastTarget = false;

        float started = ArenaTime;

        while (ArenaTime - started < 1)

        {

            float charge = Mathf.Clamp01(ArenaTime - started);

            sword.color = new Color(1, 1, 1, charge);

            sword.rectTransform.localScale = Vector3.one * Mathf.Lerp(.25f, 1, charge);

            sword.rectTransform.anchoredPosition = origin + Vector2.up * Mathf.Sin(charge * Mathf.PI) * 20;

            yield return null;

        }

        Vector2 direction = destination - origin;

        sword.rectTransform.localRotation = Quaternion.Euler(0, 0,

            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90);

        started = ArenaTime;

        while (ArenaTime - started < .5f)

        {

            float travel = Mathf.Clamp01((ArenaTime - started) / .5f);

            sword.rectTransform.anchoredPosition = Vector2.Lerp(origin, destination, travel * travel);

            yield return null;

        }

        DealArenaDamage(target, BattleAttack(caster) * 2.5,caster,true);

        if (target.hp <= 0) target.portrait.GetComponent<CanvasGroup>().alpha = .14f;

        sword.rectTransform.anchoredPosition = destination;

        var burst = MatchEffectBox("Huyết khí vỡ", frame, destination, Vector2.zero);

        var fragments = new RawImage[36];

        var speeds = new Vector2[fragments.Length];

        for (int i = 0; i < fragments.Length; i++)

        {

            fragments[i] = DingMark(burst, new Vector2(UnityEngine.Random.Range(5f, 12f),

                UnityEngine.Random.Range(16f, 36f)), new Color(1, .08f, .18f));

            float angle = UnityEngine.Random.Range(0, Mathf.PI);

            speeds[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *

                UnityEngine.Random.Range(180f, 480f);

        }

        Vector2 cameraOrigin = frame.anchoredPosition;

        started = ArenaTime;

        while (ArenaTime - started < .7f)

        {

            float elapsed = ArenaTime - started;

            float fade = Mathf.Clamp01(elapsed / .7f);

            float shake = 13 * Mathf.Exp(-elapsed * 13);

            frame.anchoredPosition = cameraOrigin + new Vector2(Mathf.Sin(elapsed * 110),

                Mathf.Cos(elapsed * 87) * .55f) * shake;

            sword.color = new Color(1, .3f, .3f, 1 - Mathf.Clamp01(elapsed / .3f));

            sword.rectTransform.localScale = Vector3.one * (1 + fade * .2f);

            for (int i = 0; i < fragments.Length; i++)

            {

                fragments[i].rectTransform.anchoredPosition = speeds[i] * elapsed -

                    Vector2.up * (230 * elapsed * elapsed);

                fragments[i].rectTransform.localRotation = Quaternion.Euler(0, 0,

                    Mathf.Atan2(speeds[i].y - 460 * elapsed, speeds[i].x) * Mathf.Rad2Deg - 90);

                fragments[i].rectTransform.localScale = Vector3.one * (1 - fade * .7f);

                fragments[i].color = new Color(1, .08f + fade * .18f, .18f, 1 - fade);

            }

            yield return null;

        }

        frame.anchoredPosition = cameraOrigin;

        Destroy(burst.gameObject);

        Destroy(sword.gameObject);

        SetCastingPose(caster, false);

    }



    private static float ArenaAttackDelay(Fighter fighter)

    {

        float multiplier = fighter.slowedAttacks > 0 ? 1f / .75f : 1;

        if (fighter.slowedAttacks > 0) fighter.slowedAttacks--;

        return CultivationSiege.AttackInterval(fighter.state) *

            (fighter.demonBody || fighter.thaoMocBuff ? .8f : 1) * multiplier;

    }



    private IEnumerator CastHuyetThu(Fighter caster, Fighter target)

    {

        if (caster.usedHuyetThu) yield break;

        caster.usedHuyetThu = true;

        yield return ShowSkillBanner(caster, "Huyết Thủ Chưởng");

        var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/Skills/HuyetThuTranAp/HuyetThu");

        if (texture == null)

        {

            SetCastingPose(caster, false);

            yield break;

        }

        Vector2 destination = target.portrait.rectTransform.anchoredPosition;

        var root = MatchEffectBox("Huyết Thủ Chưởng", frame, destination, Vector2.zero);

        var hand = Box("Huyết thủ", root, Vector2.up * 460, new Vector2(430, 300))

            .gameObject.AddComponent<RawImage>();

        hand.texture = texture;

        hand.raycastTarget = false;

        var smokeTexture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/Skills/HuyetThuTranAp/RedSmoke");

        var smokeShader = MobileDownloadArt.Load<Shader>("Shared/Cultivation/SoftRedSmoke");

        var smokeMaterial = smokeShader != null ? new Material(smokeShader) : null;

        Vector2 originalFramePosition = frame.anchoredPosition;

        var smoke = new RawImage[28];

        for (int i = 0; i < smoke.Length; i++)

        {

            smoke[i] = Box("Khói đỏ", root, Vector2.zero, new Vector2(140, 140))

                .gameObject.AddComponent<RawImage>();

            smoke[i].texture = smokeTexture;

            smoke[i].material = smokeMaterial;

            smoke[i].enabled = smokeTexture != null && smokeMaterial != null;

            smoke[i].raycastTarget = false;

        }

        bool hit = false;

        float started = ArenaTime;

        try

        {

            while (ArenaTime - started < 3 && caster.hp > 0)

            {

                float elapsed = ArenaTime - started;

                float fall = Mathf.Clamp01((elapsed - .9f) / .32f);

                float after = Mathf.Max(0, elapsed - 1.22f);

                float shake = hit ? 22 * Mathf.Exp(-after * 8) : 0;

                frame.anchoredPosition = originalFramePosition +

                    new Vector2(Mathf.Sin(after * 95), Mathf.Cos(after * 83) * .5f) * shake;

                hand.rectTransform.anchoredPosition = Vector2.Lerp(

                    Vector2.up * 520, Vector2.down * 20, fall * fall * fall);

                hand.color = new Color(1, 1, 1, Mathf.Clamp01(elapsed * 4) *

                    Mathf.Clamp01((3 - elapsed) / .65f));

                if (!hit && elapsed >= 1.22f)

                {

                    hit = true;

                    PlaySkillAudio(ref skillSfxAudio, "HuyetThuSkillSfx");

                    target.weakenedAttacks = 4;

                    DealArenaDamage(target, BattleAttack(caster) * 2.5, caster, true);

                }

                for (int i = 0; i < smoke.Length; i++)

                {

                    float phase = Mathf.Repeat(elapsed * .65f + i / (float)smoke.Length, 1);

                    float angle = i * 2.4f + elapsed * 2;

                    float radius = hit ? 100 + after * 260 : 105;

                    smoke[i].rectTransform.anchoredPosition = hand.rectTransform.anchoredPosition +

                        new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * .55f + phase * 70);

                    float puffSize = (hit ? 110 + after * 170 : 100 + phase * 90);

                    smoke[i].rectTransform.sizeDelta = new Vector2(puffSize, puffSize * .8f);

                    smoke[i].rectTransform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);

                    smoke[i].color = new Color(.8f, .025f, .04f,

                        .85f * Mathf.Sin(phase * Mathf.PI) * Mathf.Clamp01((3 - elapsed) / .6f));

                }

                yield return null;

            }

        }

        finally

        {

            if (!hit && !skipArenaDuel && caster.hp > 0 && target.hp > 0 && duelWinner == null)

            {

                target.weakenedAttacks = 4;

                DealArenaDamage(target, BattleAttack(caster) * 2.5, caster, true);

            }

            frame.anchoredPosition = originalFramePosition;

            if (smokeMaterial != null) Destroy(smokeMaterial);

            SetCastingPose(caster, false);

            if (root != null) Destroy(root.gameObject);

        }

    }



    private static void ApplyThaoMocBuff(Fighter caster)

    {

        if (caster.thaoMocBuff) return;

        caster.thaoMocBuff = true;

        double addedHp = caster.maxHp * .3;

        caster.maxHp += addedHp;

        caster.hp = Math.Min(caster.maxHp, caster.hp + addedHp);

    }



    private IEnumerator CastThaoMoc(Fighter caster, Fighter target)

    {

        if (caster.usedThaoMoc) yield break;

        caster.usedThaoMoc = true;

        ApplyThaoMocBuff(caster);

        yield return ShowSkillBanner(caster, "Thảo Mộc Giai Binh");

        PlaySkillAudio(ref skillSfxAudio, "ThaoMocSkillSfx");

        Texture2D texture = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/JadeThorn");

        if (texture == null)

        {

            SetCastingPose(caster, false);

            yield break;

        }

        Vector2 destination = target.portrait.rectTransform.anchoredPosition;

        var effect = MatchEffectBox("Thảo Mộc Giai Binh", frame,

            destination + new Vector2(destination.x > caster.portrait.rectTransform.anchoredPosition.x ? -95 : 95, -35),

            new Vector2(330, 330)).gameObject.AddComponent<RawImage>();

        effect.texture = texture;

        effect.raycastTarget = false;

        effect.rectTransform.localScale = new Vector3(

            destination.x > caster.portrait.rectTransform.anchoredPosition.x ? 1 : -1, 1, 1);

        bool hit = false;

        float started = ArenaTime;

        try

        {

            while (ArenaTime - started < 4f / 6f && caster.hp > 0 && target.hp > 0)

            {

                float elapsed = ArenaTime - started;

                effect.uvRect = SpiritSkillPose.UV(SpiritSkillPose.ThornFrame(elapsed, 2f/6f));

                if (!hit && elapsed >= 2f/6f)

                {

                    hit = true;

                    target.slowedAttacks = 4;

                    DealArenaDamage(target, BattleAttack(caster) * 3, caster, true);

                }

                yield return null;

            }

        }

        finally

        {

            SetCastingPose(caster, false);

            if (effect != null) Destroy(effect.gameObject);

        }

    }



    private IEnumerator CastElephant(Fighter caster, Fighter target)

    {

        yield return ShowSkillBanner(caster, "Long Tượng Hoá Hải Kinh");

        PlaySkillAudio(ref skillSfxAudio, "ElephantSkillSfx");

        var elephantTexture = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/TidalElephant");

        var waveTexture = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/TidalCrest");

        if (elephantTexture == null || waveTexture == null)

        {

            SetCastingPose(caster, false);

            yield break;

        }

        var elephant = MatchEffectBox("Long Tượng", frame, caster.portrait.rectTransform.anchoredPosition,

            new Vector2(330, 330)).gameObject.AddComponent<RawImage>();

        var wave = MatchEffectBox("Sóng Hoá Hải", frame, Vector2.zero, new Vector2(320, 320))

            .gameObject.AddComponent<RawImage>();

        elephant.texture = elephantTexture;

        wave.texture = waveTexture;

        elephant.raycastTarget = wave.raycastTarget = false;

        Vector2 origin = caster.portrait.rectTransform.anchoredPosition;

        Vector2 destination = target.portrait.rectTransform.anchoredPosition;

        bool left = destination.x < origin.x;

        elephant.rectTransform.localScale = new Vector3(left ? -1 : 1, 1, 1);

        wave.rectTransform.localScale = elephant.rectTransform.localScale;

        bool hit = false;

        float started = ArenaTime;

        while (ArenaTime - started < 4)

        {

            float elapsed = ArenaTime - started;

            const float launch = 86f/60f;
            elephant.uvRect = SpiritSkillPose.UV(SpiritSkillPose.ElephantFrame(elapsed, launch));
            var direction = new Vector3(left ? -1 : 1, 1, 1);
            elephant.rectTransform.localScale = Vector3.Scale(direction, SpiritSkillPose.Elephant(elapsed, launch));
            elephant.rectTransform.localRotation = Quaternion.Euler(0, 0, direction.x * SpiritSkillPose.Tilt(elapsed, launch));

            elephant.color = new Color(1, 1, 1, Mathf.Clamp01(elapsed / .35f) *

                Mathf.Clamp01((3.2f - elapsed) / .8f));

            float travel = Mathf.Clamp01((elapsed - 86f / 60) / 2);

            wave.enabled = elapsed >= 86f / 60 && elapsed < 206f / 60;

            wave.uvRect = SpiritSkillPose.UV(SpiritSkillPose.WaveFrame(elapsed-launch));
            wave.rectTransform.localScale = Vector3.Scale(direction, SpiritSkillPose.Wave(travel));

            wave.rectTransform.anchoredPosition = Vector2.Lerp(origin, destination, travel);

            wave.color = new Color(1, 1, 1, Mathf.Clamp01((1 - travel) * 5));

            if (!hit && travel >= .88f)

            {

                hit = true;

                DealArenaDamage(target, BattleAttack(caster) * 3,caster,true);

                if (target.hp <= 0 && target.portrait != null)

                    target.portrait.GetComponent<CanvasGroup>().alpha = .14f;

            }

            yield return null;

        }

        SetCastingPose(caster, false);

        Destroy(elephant.gameObject);

        Destroy(wave.gameObject);

    }



    private IEnumerator CastDing(Fighter caster, Fighter target)

    {

        yield return ShowSkillBanner(caster, "Tử Khí Hoá Đỉnh");

        PlaySkillAudio(ref skillSfxAudio, "DingSkillSfx");

        const float impactTime = 1.65f;

        const float duration = 4f;

        Vector2 landing = target.portrait.rectTransform.anchoredPosition + Vector2.down * 130;

        var effect = MatchEffectBox("Tử Khí Hoá Đỉnh", frame, landing, Vector2.zero);

        var smoke = new RawImage[16];

        var stones = new RawImage[24];

        var velocities = new Vector2[stones.Length];

        for (int i = 0; i < smoke.Length; i++)

            smoke[i] = DingMark(effect, new Vector2(8, 55), new Color(.68f, .28f, 1f));

        for (int i = 0; i < stones.Length; i++)

        {

            float size = UnityEngine.Random.Range(7f, 22f);

            stones[i] = DingMark(effect, new Vector2(size, size * .66f), new Color(.43f, .31f, .55f));

            stones[i].enabled = false;

            velocities[i] = new Vector2((i % 2 == 0 ? -1 : 1) * UnityEngine.Random.Range(105f, 440f),

                UnityEngine.Random.Range(110f, 360f));

        }

        var ding = Box("Đỉnh kính tím", effect, Vector2.zero, new Vector2(280, 280))

            .gameObject.AddComponent<RawImage>();

        ding.texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/TuKhiHoaDinh");

        ding.raycastTarget = false;

        ding.enabled = ding.texture != null;

        var cracks = new List<RawImage>();

        for (int side = -1; side <= 1; side += 2)

        {

            Vector2 start = Vector2.zero;

            for (int segment = 1; segment <= 4; segment++)

            {

                Vector2 end = new Vector2(side * segment * 48, segment % 2 == 0 ? -22 : 0);

                var crack = DingMark(effect, new Vector2(Vector2.Distance(start, end), 4), new Color(.27f, .12f, .38f));

                crack.rectTransform.anchoredPosition = (start + end) / 2;

                Vector2 delta = end - start;

                crack.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

                crack.enabled = false;

                cracks.Add(crack);

                start = end;

            }

        }



        bool impacted = false;

        float started = ArenaTime;

        while (ArenaTime - started < duration)

        {

            float elapsed = ArenaTime - started;

            float fall = Mathf.Clamp01((elapsed - 1.15f) / .5f);

            float after = Mathf.Max(0, elapsed - impactTime);

            float height = 320 * (1 - fall * fall);

            float shake = impacted ? 15 * Mathf.Exp(-after * 10) * Mathf.Sin(after * 85) : 0;

            effect.anchoredPosition = landing + Vector2.right * shake;

            ding.rectTransform.anchoredPosition = new Vector2(0, height + 106);

            ding.color = new Color(1, 1, 1, Mathf.Clamp01(elapsed / .65f));

            if (!impacted && elapsed >= impactTime)

            {

                impacted = true;

                DealArenaDamage(target, 1.8 * BattleAttack(caster),caster,true);

                if (target.hp <= 0) target.portrait.GetComponent<CanvasGroup>().alpha = .14f;

                foreach (var crack in cracks) crack.enabled = true;

            }

            for (int i = 0; i < smoke.Length; i++)

            {

                float phase = Mathf.Repeat(elapsed * (1.3f + fall) + i / (float)smoke.Length, 1);

                float angle = elapsed * 9 + i * 2.4f;

                smoke[i].rectTransform.anchoredPosition = new Vector2(Mathf.Sin(angle) * (100 + phase * 35),

                    height + phase * 235);

                smoke[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(angle) * 38);

                smoke[i].color = new Color(.68f, .28f, 1f, .5f * Mathf.Sin(phase * Mathf.PI) *

                    Mathf.Clamp01(elapsed * 3) * (1 - Mathf.Clamp01(after / .7f)));

            }

            for (int i = 0; impacted && i < stones.Length; i++)

            {

                stones[i].enabled = true;

                float flight = Mathf.Min(after, velocities[i].y / 290);

                stones[i].rectTransform.anchoredPosition = velocities[i] * flight -

                    Vector2.up * (290 * flight * flight);

                stones[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i * 23 + flight * 360);

            }

            yield return null;

        }

        if (!impacted)

        {

            DealArenaDamage(target, 1.8 * BattleAttack(caster),caster,true);

            if (target.hp <= 0) target.portrait.GetComponent<CanvasGroup>().alpha = .14f;

        }

        SetCastingPose(caster, false);

        Destroy(effect.gameObject);

    }



    private static RawImage DingMark(Transform parent, Vector2 size, Color color)

    {

        var mark = Box("Hiệu ứng đỉnh", parent, Vector2.zero, size).gameObject.AddComponent<RawImage>();

        mark.texture = Texture2D.whiteTexture;

        mark.color = color;

        mark.raycastTarget = false;

        return mark;

    }



    private static Vector2 SwordFlight(Vector2 from, Vector2 to, float progress, int index, float phase)

    {

        Vector2 direction = (to - from).normalized;

        Vector2 perpendicular = new Vector2(-direction.y, direction.x);

        float spread = (index - 2) * 145;

        float envelope = Mathf.Sin(progress * Mathf.PI);

        float weave = Mathf.Sin(progress * Mathf.PI * (2 + index % 3) + phase) * 95;

        float drift = Mathf.Sin(progress * Mathf.PI * 2 + phase) * envelope * 65;

        return Vector2.Lerp(from, to, progress) +

            perpendicular * (envelope * (spread + weave)) + direction * drift;

    }



    private IEnumerator Strike(Fighter fighter, Fighter target, int side)

    {

        TickDanFire(fighter);

        if (fighter.hp <= 0 || target.hp <= 0 || (loiDai && duelWinner != null))

            yield break;

        double damage = BattleAttack(fighter);

        if (fighter.weakenedAttacks > 0)

        {

            damage *= .75;

            fighter.weakenedAttacks--;

        }

        const int count = 5;

        const int trailLength = 7;

        const float duration = 1.2f;

        Vector2 from = fighter.portrait.rectTransform.anchoredPosition;

        Vector2 to = target.portrait.rectTransform.anchoredPosition;

        Color swordColor = fighter.elixir ? new Color(.18f, 1f, .68f) : colors[side];

        var effect = MatchEffectBox("Chùm kiếm khí", frame, Vector2.zero, Vector2.zero);

        var blades = new RawImage[count];

        var trails = new RawImage[count, trailLength];

        var phases = new float[count];

        var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/NormalSword");

        for (int index = 0; index < count; index++)

        {

            phases[index] = UnityEngine.Random.Range(0, Mathf.PI * 2);

            for (int tail = trailLength - 1; tail >= 0; tail--)

            {

                var mark = Box("Vệt kiếm", effect, Vector2.zero, new Vector2(60, 62))

                    .gameObject.AddComponent<RawImage>();

                mark.texture = texture;

                mark.raycastTarget = false;

                trails[index, tail] = mark;

            }

            blades[index] = Box("Kiếm khí", effect, Vector2.zero, new Vector2(140, 102))

                .gameObject.AddComponent<RawImage>();

            blades[index].texture = texture;

            blades[index].color = swordColor;

            blades[index].raycastTarget = false;

        }

        float started = ArenaTime;

        while (ArenaTime - started < duration)

        {

            float age = ArenaTime - started;

            for (int index = 0; index < count; index++)

            {

                float progress = Mathf.Clamp01((age - Mathf.Abs(index - 2) * .035f) / .95f);

                Vector2 point = SwordFlight(from, to, progress, index, phases[index]);

                Vector2 tangent = SwordFlight(from, to, Mathf.Min(1, progress + .015f), index, phases[index]) -

                    SwordFlight(from, to, Mathf.Max(0, progress - .015f), index, phases[index]);

                float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg + 90;

                blades[index].rectTransform.anchoredPosition = point;

                blades[index].rectTransform.localRotation = Quaternion.Euler(0, 0, angle);

                float alpha = Mathf.Clamp01(age * 8) * (1 - Mathf.Clamp01((age - 1.03f) / .17f));

                blades[index].color = new Color(swordColor.r, swordColor.g, swordColor.b, alpha);

                for (int tail = 0; tail < trailLength; tail++)

                {

                    float previous = Mathf.Max(0, progress - (tail + 1) * .018f);

                    var mark = trails[index, tail];

                    mark.rectTransform.anchoredPosition = SwordFlight(from, to, previous, index, phases[index]);

                    mark.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);

                    mark.rectTransform.localScale = Vector3.one * (1 - tail * .08f);

                    mark.color = new Color(swordColor.r, swordColor.g, swordColor.b,

                        alpha * .28f * (1 - tail / (float)trailLength) * Mathf.Clamp01(progress * 15));

                }

            }

            yield return null;

        }

        Destroy(effect.gameObject);

        if (target.portrait == null || target.hp <= 0) yield break;

        DealArenaDamage(target, damage,fighter);

        if (target.hp <= 0) target.portrait.GetComponent<CanvasGroup>().alpha = .14f;

    }



    private Image Portrait(Fighter fighter, int side, Vector2 point, float size)

    {

        var portrait = Box(fighter.state.displayName, frame, point, Vector2.one * size).gameObject.AddComponent<Image>();

        portrait.sprite = CultivationAppearances.Outfit(fighter.state) ?? MobileDownloadArt.Load<Sprite>(fighter.elixir

            ? CultivationAppearances.DanKhePath(fighter.state.appearance, fighter.state.realm)

            : CultivationAppearances.ResourcePath(fighter.state.appearance, fighter.state.realm, side == 1));

        portrait.gameObject.AddComponent<CanvasGroup>();

        portrait.preserveAspect = true;

        fighter.idleSprite = portrait.sprite;

        if (loiDai)

        {

            // Isolate moving equipment from static arena labels, backdrop and popup geometry.

            portrait.gameObject.AddComponent<Canvas>().overrideSorting = false;

            fighter.body = AddArenaGear(portrait, fighter.state);

            StartCoroutine(FloatPortrait(portrait.rectTransform, point, fighter.state.userId.GetHashCode() * .001f));

        }

        return portrait;

    }



    private void CreateArenaHealth(Fighter fighter, int side)

    {

        var nameplate = Box("Bảng tên tu sĩ", fighter.portrait.transform,

            new Vector2(0, 211), new Vector2(240, 34)).gameObject.AddComponent<RawImage>();

        nameplate.texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DiscipleNameplate");

        nameplate.enabled = nameplate.texture != null;

        nameplate.raycastTarget = false;

        var name = Box("Tên tu sĩ", nameplate.transform, Vector2.zero, new Vector2(184, 28))

            .gameObject.AddComponent<TMPro.TextMeshProUGUI>();

        if (arenaNameFont == null) arenaNameFont = TMPro.TMP_FontAsset.CreateFontAsset(uiFont);

        name.font = arenaNameFont;

        name.spriteAsset = BeeSpriteAsset();

        name.tintAllSprites = false;

        name.text = ArenaDisplayText(fighter.state.displayName);

        name.fontSize = 20;

        name.enableAutoSizing = true;

        name.fontSizeMin = 11;

        name.fontSizeMax = 20;

        name.alignment = TMPro.TextAlignmentOptions.Center;

        name.color = FactionColor(fighter);

        name.richText = false;

        name.raycastTarget = false;

        name.overflowMode = TMPro.TextOverflowModes.Ellipsis;

        var track = Box("Thanh máu", fighter.portrait.transform, new Vector2(0, 155), new Vector2(210, 16))

            .gameObject.AddComponent<Image>();

        track.color = new Color(.08f, .05f, .08f, .95f);

        track.raycastTarget = false;

        var border = track.gameObject.AddComponent<Outline>();

        border.effectColor = new Color(.85f, .72f, .43f);

        border.effectDistance = Vector2.one;

        fighter.healthFill = Box("Máu còn lại", track.transform, Vector2.zero, new Vector2(206, 12))

            .gameObject.AddComponent<Image>();

        fighter.healthFill.color = fighter.elixir ? new Color(.18f, 1f, .68f) : colors[side];

        fighter.healthFill.raycastTarget = false;

        fighter.healthFill.rectTransform.pivot = new Vector2(0, .5f);

        fighter.healthFill.rectTransform.anchoredPosition = new Vector2(-103, 0);

        fighter.healthText = Box("Phần trăm máu", track.transform, new Vector2(0, 23), new Vector2(210, 22))

            .gameObject.AddComponent<Text>();

        fighter.healthText.font = uiFont;

        fighter.healthText.fontSize = 18;

        fighter.healthText.alignment = TextAnchor.MiddleCenter;

        fighter.healthText.color = Color.white;

        fighter.healthText.gameObject.AddComponent<Outline>().effectDistance = Vector2.one;

        fighter.shieldFill = Box("Giáp ảo", track.transform, new Vector2(-103, 0), new Vector2(206, 12))

            .gameObject.AddComponent<Image>();

        fighter.shieldFill.color = Color.white;

        fighter.shieldFill.raycastTarget = false;

        fighter.shieldFill.rectTransform.pivot = new Vector2(0, .5f);

        fighter.shieldFill.rectTransform.anchoredPosition = new Vector2(-103, 0);

        StartCoroutine(UpdateArenaHealth(fighter));

    }



    private IEnumerator UpdateArenaHealth(Fighter fighter)

    {

        while (fighter.healthFill != null)

        {

            if(duelWinner==null)CultivationEquipment.Tick(fighter.state,fighter.equipment,ref fighter.hp,fighter.maxHp,ArenaTime);

            float ratio = fighter.maxHp > 0 ? Mathf.Clamp01((float)(fighter.hp / fighter.maxHp)) : 0;

            // Health and shield share a single bar. Overflow compresses both segments

            // into its fixed width; shield is the white segment after current health.

            double shield = fighter.hp > 0 ? Math.Max(0, fighter.equipment.shield) : 0;

            double barCapacity = Math.Max(fighter.maxHp, Math.Max(0, fighter.hp) + shield);

            float healthWidth = barCapacity > 0 ? 206 * Mathf.Clamp01((float)(Math.Max(0, fighter.hp) / barCapacity)) : 0;

            fighter.healthFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, healthWidth);

            fighter.healthText.text = Mathf.CeilToInt(ratio * 100) + "%";

            if (fighter.shieldFill != null)

            {

                float shieldRatio = barCapacity > 0 ? Mathf.Clamp01((float)(shield / barCapacity)) : 0;

                fighter.shieldFill.rectTransform.anchoredPosition = new Vector2(-103 + healthWidth, 0);

                fighter.shieldFill.enabled = shieldRatio > 0 && fighter.hp > 0;

                fighter.shieldFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 206 * shieldRatio);

            }

            yield return null;

        }

    }



    private Image AddArenaGear(Image portrait, DiscipleState state)

    {

        float size = portrait.rectTransform.sizeDelta.x;

        CultivationArtifactSelection.Ensure(state);

        int wheels = CultivationArtifactSelection.VisibleWheels(state.realm);

        for (int i = wheels - 1; i >= 0; i--)

        {

            var wheel = ArenaGear(portrait.transform, CultivationArtifacts.Wheel(CultivationArtifactSelection.WheelFor(state, i)),

                Vector2.up * size * .12f, size * CultivationArtifactSelection.WheelDiameter(i));

            StartCoroutine(RotateArenaGear(wheel.rectTransform,

                (12 + (state.realm - 4) * 2) * (i % 2 == 0 ? 1 : -1)));

        }

        if (state.wingId > 0)

        {

            var wing = ArenaGear(portrait.transform, MobileDownloadArt.Load<Sprite>("Mobile/Characters/Wings/Wing" + state.wingId),

                Vector2.up * size * .12f, size * 1.45f);

            StartCoroutine(FlapArenaWing(wing.rectTransform));

        }

        var body = ArenaGear(portrait.transform, portrait.sprite, Vector2.zero, size);

        body.color = Color.white;

        portrait.color = Color.clear;

        string[] files = { "ThanhLong", "BachHo", "ChuTuoc", "HuyenVu", "NgocKyLan", "CuuViHo", "LoiUng", "HuyetGiao-v4", "HuKhongKinh", "HuyenGiapHat", "BachNguyetLoc", "LuuSaSu", "ThanhNhamTuong", "HuyenQuangDiep", "XichNhaTru", "LamDamThiem", "NguyetGiacLoc", "TinhViHo", "ThienHaDieu", "ThucNhatLang" };

        for (int slot = 0; slot < 4; slot++)

        {

            if (state.EquippedMountStars(slot) == 0) continue;

            int index = state.mountSet * 4 + slot;

            if (index < 0 || index >= files.Length) continue;

            ArenaGear(portrait.transform, MobileDownloadArt.Load<Sprite>("Shared/Cultivation/Mounts/" + files[index]),

                new Vector2(slot % 2 == 0 ? -.65f : .65f, slot < 2 ? .38f : -.35f) * size, size * .6f);

        }

        // Relic stats remain in CultivationEquipment; arena visuals omit orbiting relics.

        return body;

    }



    private static Image ArenaGear(Transform parent, Sprite sprite, Vector2 point, float size)

    {

        var image = Box("Trang bị lôi đài", parent, point, Vector2.one * size).gameObject.AddComponent<Image>();

        image.sprite = sprite;

        image.preserveAspect = true;

        image.enabled = sprite != null;

        image.raycastTarget = false;

        return image;

    }



    private IEnumerator FloatPortrait(RectTransform portrait, Vector2 origin, float phase = 0)

    {

        float started = ArenaTime;

        var waitingTick = new WaitForSecondsRealtime(1f / 15f);

        while (portrait != null)

        {

            if (portrait.gameObject.activeInHierarchy)

                portrait.anchoredPosition = origin + Vector2.up * (Mathf.Sin((ArenaTime - started) * 1.6f + phase) * 9);

            if (waitingFloor != null) yield return waitingTick; else yield return null;

        }

    }



    private IEnumerator RotateArenaGear(RectTransform gear, float speed)

    {

        float began = ArenaTime;

        Quaternion rotation = gear.localRotation;

        var waitingTick = new WaitForSecondsRealtime(1f / 15f);

        while (gear != null)

        {

            if (gear.gameObject.activeInHierarchy)

                gear.localRotation = rotation * Quaternion.Euler(0, 0, speed * (ArenaTime - began));

            if (waitingFloor != null) yield return waitingTick; else yield return null;

        }

    }



    private IEnumerator FlapArenaWing(RectTransform wing)

    {

        while (wing != null)

        {

            wing.localScale = new Vector3(1 + Mathf.Sin(ArenaTime * 4) * .1f, 1, 1);

            yield return null;

        }

    }



    private static RectTransform Box(string name, Transform parent, Vector2 point, Vector2 size)

    {

        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchoredPosition = point;

        rect.sizeDelta = size;

        return rect;

    }

}

