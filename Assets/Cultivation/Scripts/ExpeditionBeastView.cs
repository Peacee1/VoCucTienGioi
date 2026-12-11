using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cultivation.Expedition;
using UnityEngine;
using UnityEngine.Networking;

public sealed partial class ExpeditionBeastView : MonoBehaviour
{
    private const string Endpoint = "https://tutienonline.peacee1.io.vn/api/mobile/expedition/state";
    [Serializable] private sealed class Snapshot { public double serverTime, beastTime, normalReadyAt, normalDamage, spawnAt; public Beast[] beasts; public double[] readyAt; public Hit hit; public Hit[] hits; public string hitEpoch, selfId; public Vitals vitals; public CrystalBoard crystalBossBoard; public AssemblyCircle crystalAssembly; public string crystalAutoDay; public bool crystalPeace, forcedPeace, forcedPk; public HuntState huntEvent; public Peer[] players; public DamageNumber[] damageNumbers; public string error; public string selfSpiritSword; public bool selfDragonSword; public bool delta, selfGhostBoat,selfJadeRay; public float selfX, selfY, selfMoveBonus; public int inputAck; }
    [Serializable] private sealed class RealtimeInput { public float dx, dy; public int seq, action = -1; public bool mapAxes = true, pkMode; }
    [Serializable] private sealed class DamageNumber
    {
        public bool dodged;
        public int id, beast, action, coins, queuedCoins;
        public int PickupAmount => coins + queuedCoins;
        public long walletBalance;
        public double at, amount;
        public float x, y;
        public string player, sect, coinPeer;
    }
    [Serializable] private sealed class Vitals { public double hp, maxHp, shield, demonAt, buffUntil, controlledUntil, reviveAt, slowUntil; }
    // Retainers advance once per expedition worker tick. Allow one tick plus network jitter for playback.
    private const double RetainerMovementInterval = .8;
    private const double RetainerExtraDelay = .65;
    [Serializable] private sealed class Peer
    {
        public bool retainer;
        public string id, name, sect, equippedTitle;
        public int gender, realm, equippedOutfit;
        public float x, y;
        public double demonAt, buffUntil, spawnAt;
        public string spiritSword; public bool dragonSword, targetable, ghostBoat,jadeRay;
        public double hp, maxHp, shield;
        public int wheelStyle;
        public int wingId;
        public int[] relicStyles;
    }
    private sealed class PeerView
    {
        public SpriteRenderer body, demon, ghostBoat;
        public bool ridingRay;
        public SwordFormation swords;
        public readonly MotionBuffer motion = new();
        public CultivationAdornment adornment;
        public MobileWorldWingRig wing;
        public int wingId;
        public TextMesh name;
        public SpriteRenderer plate, healthBar, hp, shield;
        public Canvas titleBanner;
        public string shownTitle;
        public readonly SpriteRenderer[] rings = new SpriteRenderer[6];
        public int realm;
        public double demonAt, buffUntil;
        public string sect;
        public LineRenderer[] buffArrows;
        public Vector2 ground;
        public bool targetable;
        public double spawnAt;
        public Peer profile;
    }
    [Serializable] private sealed class Hit { public int id, target, action; public double at, contactAt, impactAt; public float x, y, fromX, fromY; public string sect, peerTarget; }
    [Serializable] private sealed class ActionInput { public float x, y; public int action; }
    [SerializeField] private MobileExpeditionControls controls;
    private ExpeditionPlayerVisual player;
    private bool sending;
    private Camera expeditionCamera;
    private int activeSkillEffects, floatingDamageEffects, activeCoinPickups;
    private MobileGraphicsConfig.Preset graphics;

    private void OnEnable()
    {
        graphics = MobileGraphicsSettings.Current;
        MobileGraphicsSettings.Changed += OnGraphicsChanged;
    }

    private void OnGraphicsChanged(MobileGraphicsConfig.Preset preset) => graphics = preset;

    private void OnDisable() => MobileGraphicsSettings.Changed -= OnGraphicsChanged;
    private int lastHit;
    private int lastDamage;
    private Font damageFont;
    private Sprite coinSprite;
    private Sprite sparkSprite;
    private bool localDragonSword;
    private string localSpiritSword;
    private SwordFormation localSwords;
    private Texture2D sparkTexture;
    private string hitEpoch;
    [Serializable] private sealed class Beast
    {
        public int id, realm, generation;
        public string species, state, name;
        public bool king, boss;
        public double projectedHp;
        public float hp, maxHp, x, y, dx, dy, phase, scale;
        public double stateSince, reviveAt;
        public BossCast bossCast;
    }
    private sealed class View
    {
        public Transform root;
        public SpriteRenderer body, track, fill;
        public TextMesh realmLabel;
        public MeshRenderer realmRenderer;
        public Beast state;
        public MeshRenderer fire;
        public double fireUntil;
        public int fireGeneration;
        public int shownRespawnSecond = -1;
        public TextMesh[] respawnOutline;
        public MeshRenderer[] respawnOutlineRenderers;
        public GameObject respawnOutlineRoot;
        public string title;
        public readonly MotionBuffer motion = new();
    }

    private sealed class MotionBuffer
    {
        private readonly List<(double time, Vector3 point)> samples = new(8);
        public void Add(double time, Vector3 point, bool reset = false, int capacity = 8)
        {
            if (reset) samples.Clear();
            if (samples.Count > 0 && samples[^1].time >= time) return;
            if (samples.Count >= capacity) samples.RemoveRange(0, samples.Count - capacity + 1);
            samples.Add((time, point));
        }

        public void AddEventPeer(double time, Vector3 point, bool reset, double movementInterval = .32, int capacity = 8)
        {
            if (!reset && samples.Count > 0)
            {
                var last = samples[^1];
                if (time <= last.time || point == last.point) return;

                // Bot positions can repeat across several network snapshots.
                // After a long stop, keep the character idle until the latest movement interval.
                if (time - last.time > movementInterval)
                    Add(time - movementInterval, last.point, capacity: capacity);
            }
            Add(time, point, reset, capacity);
        }
        public Vector3 At(double time)
        {
            while (samples.Count > 2 && samples[1].time <= time) samples.RemoveAt(0);
            if (samples.Count == 1) return samples[0].point;
            var first = samples[0];
            var next = samples[1];
            return Vector3.Lerp(first.point, next.point, (float)((time - first.time) / (next.time - first.time)));
        }
    }
    private readonly Dictionary<int, View> views = new();
    private readonly Dictionary<string, PeerView> peers = new();
    private readonly HashSet<string> visiblePeers = new();
    private readonly List<string> departedPeers = new();
    private Sprite demonArt;
    private SpriteRenderer localDemon;
    private LineRenderer rangeRing, targetRing;
    private Material previewMaterial;
    private string playerSect;
    private string localPeerId;
    private double localNormalReadyAt;
    private LineRenderer[] localBuffArrows;
    private Material buffArrowMaterial;
    private double localBuffUntil;
    private double localDemonAt;
    private readonly Dictionary<string, Sprite> sprites = new();
    private Sprite pixel;
    private Mesh fireMesh;
    private readonly List<PeerFire> peerFires = new();

    private readonly Stack<MeshRenderer> idleFire = new();

    private sealed class PeerFire
    {
        public SpriteRenderer body;
        public MeshRenderer renderer;
        public Material material;
        public double until;
    }
    private readonly Dictionary<(Texture2D texture, Rect rect, float pixelsPerUnit), Sprite> fxSprites = new();
    private readonly Stack<SpriteRenderer> effectSprites = new();
    private readonly Stack<TextMesh> floatingLabels = new();
    private double nextOffscreenUpdate;
    private double clockOffset;
    private double movementClock = double.NegativeInfinity;
    private readonly CancellationTokenSource realtimeLifetime = new();
    private readonly Dictionary<int, Beast> realtimeBeasts = new();
    private readonly Vector2[] predictedPositions = new Vector2[64];
    private readonly int[] predictedPhases = new int[64];
    private bool realtime;
    private int pendingAction = -1, inputSequence, lastInputAck;
    private double nextRealtimeAttempt, nextMinimap;
    private double lastSnapshot = double.NegativeInfinity;
    private double lastControlEnd;
    private double lastSpawnAt;

    private bool lacTran;
    private string mapQuery;
    private readonly System.Collections.Generic.List<Sprite> ownedBeastSprites = new();

    private IEnumerator Start()
    {
        player = GetComponent<ExpeditionPlayerVisual>();
        expeditionCamera = Camera.main;
        playerSect = MobileServantArea.CurrentProfile?.sect;
        demonArt = GameResources.Load<Sprite>("Mobile/UI/Expedition/FX/DemonBodyAura");
        if (controls)
        {
            controls.WaitingForEntryPosition = !string.IsNullOrEmpty(MobileEntry.SessionCookie);
            controls.AttackRequested += RequestAttack;
        }
        pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
        pkPreference = PlayerPrefs.GetInt(PkPreferenceKey,0) == 1;
        mapQuery = MobileExpeditionMapPicker.MapQuery(gameObject.scene);
        lacTran = mapQuery.Length > 0;
        while (true)
        {
            if (Time.realtimeSinceStartupAsDouble >= nextRealtimeAttempt && !string.IsNullOrEmpty(MobileEntry.SessionCookie)
                && player && player.TryGetGround(out _))
            {
                var stream = RunRealtime(realtimeLifetime.Token);
                yield return new WaitUntil(() => stream.IsCompleted);
                nextRealtimeAttempt = Time.realtimeSinceStartupAsDouble + 5;
            }
            if (!string.IsNullOrEmpty(MobileEntry.SessionCookie))
            {
                string url = Endpoint + mapQuery;
                if (player && player.TryGetGround(out var ground))
                    url += FormattableString.Invariant($"{(lacTran ? "&" : "?")}x={ground.x:F3}&y={ground.y:F3}&pk={(pkPreference ? 1 : 0)}");
                using var request = UnityWebRequest.Get(url);
                request.SetRequestHeader("Cookie", MobileEntry.SessionCookie);
                request.timeout = 8;
                yield return request.SendWebRequest();
                if (request.responseCode == 401)
                {
                    MobileEntry.ClearSession();
                    UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MobileEntry");
                    yield break;
                }
                if (request.result == UnityWebRequest.Result.Success)
                {
                    Snapshot result = null;
                    try { result = JsonUtility.FromJson<Snapshot>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                    if (result?.beasts != null && result.serverTime >= lastSnapshot)
                        Apply(result);
                }
            }
            yield return new WaitForSecondsRealtime(.23f);
        }
    }

    private async Task RunRealtime(CancellationToken lifetime)
    {
        using var socket = new ClientWebSocket();
        using var connection = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        try
        {
            const string origin = "https://tutienonline.peacee1.io.vn";
            socket.Options.SetRequestHeader("Origin", origin);
            socket.Options.Cookies = new CookieContainer();
            socket.Options.Cookies.SetCookies(new Uri(origin), MobileEntry.SessionCookie);
            connection.CancelAfter(3000);
            await socket.ConnectAsync(new Uri("wss://tutienonline.peacee1.io.vn/api/mobile/expedition/realtime" + mapQuery), connection.Token);
            connection.CancelAfter(Timeout.Infinite);
            realtimeBeasts.Clear();
            inputSequence = 0;
            lastInputAck = 0;
            pendingAction = -1;
            var send = SendRealtime(socket, connection.Token);
            var receive = ReceiveRealtime(socket, connection.Token);
            await Task.WhenAny(send, receive);
            connection.Cancel();
            await Task.WhenAll(send, receive);
        }
        catch (Exception error) when (error is WebSocketException || error is OperationCanceledException
            || error is ArgumentException || error is NotSupportedException || error is InvalidOperationException)
        {
            // Keep the existing short-poll connection on devices that cannot open a socket.
        }
        finally { realtime = false; }
    }

    private async Task SendRealtime(ClientWebSocket socket, CancellationToken token)
    {
        while (!token.IsCancellationRequested && socket.State == WebSocketState.Open)
        {
            Vector2 input = controls ? controls.Movement : Vector2.zero;
            int sequence = ++inputSequence;
            int slot = sequence % predictedPositions.Length;
            predictedPhases[slot] = -1;
            if (player && player.TryGetGround(out var point))
            {
                predictedPhases[slot] = player.ObserveMovement(input.sqrMagnitude >= ExpeditionPlayerVisual.MovingThresholdSquared);
                predictedPositions[slot] = point;
            }
            var message = new RealtimeInput { dx = input.x, dy = input.y, seq = sequence, pkMode = pkPreference, action = pendingAction };
            pendingAction = -1;
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(message));
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
            await Task.Delay(65, token);
        }
    }

    private async Task ReceiveRealtime(ClientWebSocket socket, CancellationToken token)
    {
        var data = new byte[512 * 1024];
        int received = 0;
        while (!token.IsCancellationRequested && socket.State == WebSocketState.Open)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(3000);
            var frame = await socket.ReceiveAsync(new ArraySegment<byte>(data, received, data.Length - received), timeout.Token);
            if (frame.MessageType != WebSocketMessageType.Text) return;
            received += frame.Count;
            if (!frame.EndOfMessage)
            {
                if (received == data.Length) return;
                continue;
            }
            var state = JsonUtility.FromJson<Snapshot>(Encoding.UTF8.GetString(data, 0, received));
            received = 0;
            if (state?.beasts == null || state.serverTime < lastSnapshot) continue;
            if (!state.delta) realtimeBeasts.Clear();
            foreach (var beast in state.beasts) realtimeBeasts[beast.id] = beast;


            if (player && player.TryGetGround(out var current))
            {
                int ack = state.inputAck;
                Vector2 confirmed = new(state.selfX, state.selfY);
                if (realtime && !ControlApplies(state) && ack > lastInputAck && ack <= inputSequence && inputSequence - ack < predictedPositions.Length)
                {
                    int slot = ack % predictedPositions.Length;
                    bool moving = controls && controls.Movement.sqrMagnitude >= ExpeditionPlayerVisual.MovingThresholdSquared;
                    if (predictedPhases[slot] == player.ObserveMovement(moving))
                    {
                        Vector2 reference = moving ? predictedPositions[slot] : current;
                        player.Reconcile(confirmed - reference, false, prediction: true);
                    }
                }
                lastInputAck = Math.Max(lastInputAck, ack);
            }
            realtime = true;
            Apply(state);
        }
    }

    [Serializable] private sealed class AssemblyCircle { public float x,y,radius; }
    [Serializable] private sealed class CrystalRow { public string name; public double damage; }
    [Serializable] private sealed class CrystalBoard { public bool finished; public CrystalRow[] rows; }
    internal bool CrystalPeace { get; private set; }
    private RectTransform crystalBoard;
    private UnityEngine.UI.Text crystalLabel;
    private int crystalTick;
    private readonly List<int> retiredBeasts = new();
    private readonly HashSet<int> currentCrystalBeasts = new();
    private bool pkPreference;
    private UnityEngine.UI.Button pkButton;
    private UnityEngine.UI.Text pkCaption;
    private string PkPreferenceKey => "Expedition.PK." + MobileEntry.Username;
    private void UpdateCombatMode(Snapshot state)
    {
        if (!controls) return;
        if (!pkButton)
        {
            var box = HuntBox(controls.transform,"Chế độ chiến đấu",new Vector2(0,1),new Vector2(60,-109),new Vector2(110,30),new Color(.06f,.18f,.19f,.92f));
            pkButton = box.gameObject.AddComponent<UnityEngine.UI.Button>();
            pkButton.targetGraphic = box.GetComponent<UnityEngine.UI.Image>();
            pkCaption = HuntText(box,"Chế độ",Vector2.zero,box.sizeDelta,14);
            pkCaption.raycastTarget = false;
            pkButton.onClick.AddListener(() => {
                pkPreference = !pkPreference;
                PlayerPrefs.SetInt(PkPreferenceKey,pkPreference ? 1 : 0);
                PlayerPrefs.Save();
                pkCaption.text = pkPreference ? "PK" : "Hòa bình";
            });
        }
        pkButton.interactable = !state.forcedPeace && !state.forcedPk;
        pkCaption.text = state.forcedPeace ? "Đình chiến" : state.forcedPk || pkPreference ? "PK" : "Hòa bình";
    }
    private string autoStartedDay;
    private void ApplyCrystal(Snapshot snapshot)
    {
        if (controls && !string.IsNullOrEmpty(snapshot.crystalAutoDay) && autoStartedDay != snapshot.crystalAutoDay)
        {
            autoStartedDay = snapshot.crystalAutoDay;
            controls.EnableCrystalAuto();
        }
        CrystalPeace = snapshot.crystalPeace;
        var board = snapshot.crystalBossBoard;
        if (board == null || !controls)
        {
            if (crystalBoard && crystalBoard.gameObject.activeSelf) crystalBoard.gameObject.SetActive(false);
            return;
        }
        if (!crystalBoard)
        {
            crystalBoard = HuntBox(controls.transform,"BXH siêu boss",new Vector2(0,1),Vector2.zero,new Vector2(205,32),new Color(.04f,.10f,.12f,.88f));
            crystalBoard.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            crystalLabel = HuntText(crystalBoard,"Sát thương",Vector2.zero,crystalBoard.sizeDelta,12);
            crystalLabel.alignment = TextAnchor.MiddleLeft;
            crystalLabel.supportRichText = false;
            crystalLabel.raycastTarget = false;
        }
        crystalBoard.gameObject.SetActive(true);
        if (crystalTick == (int)snapshot.serverTime) return;
        crystalTick = (int)snapshot.serverTime;
        var lines = new System.Text.StringBuilder(board.finished ? "KẾT QUẢ SIÊU BOSS" : "SÁT THƯƠNG SIÊU BOSS");
        int rank = 0;
        foreach (var row in board.rows ?? Array.Empty<CrystalRow>())
        {
            var name = (row.name ?? "").Replace('\n',' ').Replace('\r',' ');
            if (name.Length > 14) name = name.Substring(0,13)+"…";
            lines.AppendLine().Append(++rank).Append(". ").Append(name).Append("  ").Append(row.damage.ToString("N0"));
        }
        int height = 28+18*rank;
        crystalBoard.sizeDelta = new Vector2(205,height);
        crystalBoard.anchoredPosition = new Vector2(106,-145-height*.5f);
        crystalLabel.rectTransform.sizeDelta = new Vector2(197,height);
        crystalLabel.text = lines.ToString();
    }
    private void Apply(Snapshot snapshot)
    {
        bool firstSnapshot = double.IsNegativeInfinity(lastSnapshot);
        bool applyControlPosition = ControlApplies(snapshot);
        bool spawned = snapshot.spawnAt > 0 && snapshot.spawnAt != lastSpawnAt;
        var landing = new Vector2(snapshot.selfX, snapshot.selfY);
        crystalTeleportPhase = gameObject.scene.path == MobileExpeditionMapPicker.MineScene && snapshot.crystalPeace && !(snapshot.crystalAssembly?.radius > 0f);
        if (crystalTeleportPhase && spawned && lastSpawnAt > 0 && !string.IsNullOrEmpty(snapshot.selfId))
            ShowCrystalTeleport(previousSelfGround, landing, true);
        if (!string.IsNullOrEmpty(snapshot.selfId)) previousSelfGround = landing;
        lastSpawnAt = snapshot.spawnAt;
        lastSnapshot = snapshot.serverTime;
        bool wasDowned = autoDowned;
        autoDowned = snapshot.vitals != null && snapshot.vitals.maxHp > 0 && snapshot.vitals.hp <= 0;
        localPeerId = snapshot.selfId;
        localNormalReadyAt = snapshot.normalReadyAt;
        autoNormalDamage = snapshot.normalDamage;
        huntState = string.IsNullOrEmpty(snapshot.huntEvent?.phase) ? null : snapshot.huntEvent;
        // JsonUtility creates empty nested objects for omitted fields.
        var assembly = snapshot.crystalAssembly;
        if (gameObject.scene.path != MobileExpeditionMapPicker.MineScene || !(assembly?.radius > 0f))
            assembly = null;
        bool viewing = IsHuntSpectator;
        double measuredOffset = snapshot.serverTime - Time.realtimeSinceStartupAsDouble;
        clockOffset = firstSnapshot ? measuredOffset : clockOffset + Math.Max(-.025, Math.Min(.025, measuredOffset - clockOffset)) * .15;
        double controlledUntil = snapshot.vitals?.controlledUntil ?? 0;
        if (spawned) lastInputAck = inputSequence;
        bool justDied = autoDowned && !wasDowned && !string.IsNullOrEmpty(snapshot.selfId);
        bool entering = controls && controls.WaitingForEntryPosition && snapshot.spawnAt > 0 && !string.IsNullOrEmpty(snapshot.selfId);
        if ((entering || spawned || justDied || (applyControlPosition && !autoDowned)) && player && player.TryGetGround(out var point))
        {
            player.Reconcile(landing - point, entering || spawned || justDied);
            if (entering)
            {
                lastInputAck = inputSequence;
                controls.WaitingForEntryPosition = false;
            }
        }
        lastControlEnd = controlledUntil;
        if (controls)
        {
            controls.EventPreparing = assembly != null || (huntState != null && huntState.phase == "prepare");
            controls.EventInputLocked = viewing;
            if (controls.EventPreparing)
            {
                controls.PreparationCenter = assembly != null ? new Vector2(assembly.x,assembly.y) : new Vector2(huntState.centerX, huntState.centerY);
                pendingAction = -1;
            }
            controls.SetRespawn(autoDowned && !viewing, snapshot.vitals?.reviveAt ?? 0, snapshot.serverTime);
            controls.SetControlTime(controlledUntil - snapshot.serverTime);
            if (!viewing && !autoDowned && !string.IsNullOrEmpty(snapshot.selfId))
                controls.ShowMapTitle();
        }
        if (viewing || autoDowned || controlledUntil > snapshot.serverTime)
        {
            pendingAction = -1;
            if (controls) controls.AutoMovement = Vector2.zero;
        }
        if (player && snapshot.vitals != null)
        {
            player.SetHealth(snapshot.vitals.hp, snapshot.vitals.maxHp, snapshot.vitals.shield);
            player.SetDowned(autoDowned || viewing);
            if (player.Actor) player.Actor.gameObject.SetActive(!viewing);
        }
        localDemonAt = snapshot.vitals?.demonAt ?? 0;
        localBuffUntil = snapshot.vitals?.buffUntil ?? 0;
        if (player) player.DemonSpeedUntil = localDemonAt > 0 && !autoDowned ? localBuffUntil - clockOffset : 0;
        if (player) player.SlowUntil = (snapshot.vitals?.slowUntil ?? 0) - clockOffset;
        localDragonSword = snapshot.selfDragonSword;
        localSpiritSword = snapshot.selfSpiritSword;
        if (player) player.SetGhostBoat(snapshot.selfGhostBoat,snapshot.selfJadeRay,snapshot.selfMoveBonus);
        if (snapshot.players != null) ApplyPeers(snapshot.players, snapshot.serverTime);
        UpdateCombatMode(snapshot);
        ApplyCrystal(snapshot);
        ApplyHuntHud(assembly);
        UpdateMinimap(snapshot);
        var ready = snapshot.readyAt;
        if (controls && ready?.Length == 3)
            controls.ApplyServerCooldowns(snapshot.serverTime, ready[0], ready[1], ready[2], snapshot.normalReadyAt);
        if (!snapshot.delta) activeBossCast = null;
        if (!snapshot.delta && gameObject.scene.path == MobileExpeditionMapPicker.MineScene)
        {
            retiredBeasts.Clear();
            currentCrystalBeasts.Clear();
            foreach (var b in snapshot.beasts) currentCrystalBeasts.Add(b.id);
            foreach (var id in views.Keys)
                if (!currentCrystalBeasts.Contains(id)) retiredBeasts.Add(id);
            foreach (int id in retiredBeasts) { Destroy(views[id].root.gameObject); views.Remove(id); }
        }
        foreach (var beast in snapshot.beasts)
        {
            if (beast.boss) activeBossCast = beast.hp > 0 ? beast.bossCast : null;
            if (views.TryGetValue(beast.id, out var previous) && previous.state != null && previous.state.species != beast.species)
            { Destroy(previous.root.gameObject); views.Remove(beast.id); }
            if (!views.TryGetValue(beast.id, out var view))
            {
                if (!sprites.TryGetValue(beast.species, out var art))
                    sprites[beast.species] = art = LoadBeastSprite(beast.species);
                if (!art) continue;
                view = new View { root = new GameObject(beast.species).transform };
                view.root.SetParent(transform, false);
                view.root.localPosition = ExpeditionTerrain.Project(new Vector2(beast.x, beast.y));
                view.body = SpriteChild(view.root, art, beast.king ? new Color(1f, .75f, .88f) : Color.white);
                view.track = SpriteChild(view.root, pixel, new Color(.12f, .05f, .05f));
                view.fill = SpriteChild(view.root, pixel, new Color(.28f, .83f, .42f));
                view.realmLabel = CreateRealmLabel(view.root);
                view.realmRenderer = view.realmLabel.GetComponent<MeshRenderer>();
                views.Add(beast.id, view);
            }
            if (view.state == null || view.state.realm != beast.realm || view.state.king != beast.king)
            {
                int realm = Mathf.Clamp(beast.realm, 0, DiscipleState.Realms.Length - 1);
                view.title = string.IsNullOrEmpty(beast.name) ? DiscipleState.Realms[realm] : beast.name;
                view.realmLabel.text = view.title;
                view.realmLabel.color = beast.king ? new Color(1f, .72f, .45f) : new Color(.98f, .94f, .77f);
            }
            double beastTime = snapshot.beastTime > 0 ? snapshot.beastTime : snapshot.serverTime;
            view.motion.AddEventPeer(beastTime, ExpeditionTerrain.Project(new Vector2(beast.x, beast.y)),
                view.state == null || beast.generation != view.state.generation);
            view.state = beast;
            SetVisibleRoot(view.root, ShowsBeastInWorld(beast) && NearExpeditionCamera(view.root.localPosition));
        }
        if (snapshot.hitEpoch != hitEpoch)
        {
            hitEpoch = snapshot.hitEpoch;
            lastHit = lastDamage = 0;
        }
        if (snapshot.hits != null)
        {
            foreach (var hit in snapshot.hits) ApplyHit(hit, snapshot.serverTime);
        }
        else ApplyHit(snapshot.hit, snapshot.serverTime);
        if (snapshot.damageNumbers != null)
            foreach (var damage in snapshot.damageNumbers)
            {
                if (damage.id <= lastDamage) continue;
                lastDamage = damage.id;
                bool localPickup = !string.IsNullOrEmpty(snapshot.selfId) && damage.coinPeer == snapshot.selfId;
                if (localPickup && damage.PickupAmount > 0 && controls)
                    controls.ReceiveCoinPickup(damage.walletBalance, damage.PickupAmount, damage.queuedCoins > 0);
                if (snapshot.serverTime - damage.at < 1)
                {
                    bool localDamage = !string.IsNullOrEmpty(snapshot.selfId) && damage.player == snapshot.selfId;
                    bool visible = NearExpeditionCamera(ExpeditionTerrain.Project(new Vector2(damage.x, damage.y)));
                    if ((localDamage || visible) && floatingDamageEffects < (localDamage ? graphics.damageLabels : graphics.damageLabels * 3 / 4))
                        StartCoroutine(PlayVisibleDamage(damage, snapshot.selfId));
                    if (damage.PickupAmount > 0 && (visible || localPickup))
                    {
                        if (activeCoinPickups < (localPickup ? graphics.coinPickups : graphics.coinPickups * 2 / 3))
                            StartCoroutine(PlayCoinPickup(damage));
                    }
                }
            }
    }

    private bool NearExpeditionCamera(Vector3 localPoint)
    {
        if (!expeditionCamera) return true;
        var offset = transform.TransformPoint(localPoint) - expeditionCamera.transform.position;
        float vertical = expeditionCamera.orthographicSize + 8f;
        float horizontal = expeditionCamera.orthographicSize * expeditionCamera.aspect + 8f;
        return Mathf.Abs(offset.x) <= horizontal && Mathf.Abs(offset.y) <= vertical;
    }

    private SpriteRenderer RentEffectSprite(Transform parent, Sprite sprite, Color color)
    {
        if (!effectSprites.TryPop(out var renderer)) return SpriteChild(parent, sprite, color);
        renderer.transform.SetParent(parent, false);
        renderer.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        renderer.transform.localScale = Vector3.one;
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.flipX = renderer.flipY = false;
        renderer.sortingOrder = 0;
        renderer.enabled = true;
        renderer.gameObject.SetActive(true);
        return renderer;
    }

    private void ReturnEffectSprite(SpriteRenderer renderer)
    {
        renderer.gameObject.SetActive(false);
        renderer.transform.SetParent(transform, false);
        if (effectSprites.Count < 320) effectSprites.Push(renderer);
        else Destroy(renderer.gameObject);
    }

    private TextMesh RentFloatingLabel()
    {
        if (!floatingLabels.TryPop(out var label)) return CreateRealmLabel(transform);
        label.color = Color.white;
        label.gameObject.SetActive(true);
        return label;
    }

    private void ReturnFloatingLabel(TextMesh label)
    {
        label.gameObject.SetActive(false);
        if (floatingLabels.Count < 48) floatingLabels.Push(label);
        else Destroy(label.gameObject);
    }

    private static void SetVisibleRoot(Transform root, bool visible)
    {
        if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
    }

    private IEnumerator PlayVisibleDamage(DamageNumber damage, string selfId)
    {
        floatingDamageEffects++;
        try { yield return ShowDamage(damage, selfId); }
        finally { floatingDamageEffects--; }
    }

    private IEnumerator PlayCoinPickup(DamageNumber damage)
    {
        activeCoinPickups++;
        try { yield return ShowCoinPickup(damage); }
        finally { activeCoinPickups--; }
    }

    private IEnumerator ShowCoinPickup(DamageNumber damage)
    {
        SpriteRenderer recipient = PeerTargetBody(damage.coinPeer);
        if (!recipient) yield break;
        Vector2 origin = ExpeditionTerrain.Project(new Vector2(damage.x, damage.y)) + Vector2.up * .35f;
        if (views.TryGetValue(damage.beast, out var beast)) origin = (Vector2)beast.root.localPosition + Vector2.up * .35f;
        if (!coinSprite) coinSprite = GameResources.Load<Sprite>("Mobile/UI/Shop/Currency-Copper");
        // Size the effect in world units so a higher resolution sprite does not enlarge it.
        Vector3 coinSize = coinSprite ? coinSprite.bounds.size : Vector3.one;
        float coinDiameter = Mathf.Max(.001f, Mathf.Max(coinSize.x, coinSize.y));
        TextMesh label = null;
        SpriteRenderer currency = null;
        var coins = new SpriteRenderer[graphics.pickupCoins];
        for (int i = 0; i < coins.Length; i++)
        {
            coins[i] = RentEffectSprite(transform, coinSprite, Color.white);
            coins[i].sortingOrder = 31999;
            coins[i].transform.localScale = Vector3.one * (.24f / coinDiameter);
        }
        try
        {
            const float scatterDuration = .22f, flightDuration = .48f, coinDelay = .018f;
            float pickupDuration = scatterDuration + (coins.Length - 1) * coinDelay + flightDuration;
            for (float age = 0; age < pickupDuration && recipient; age += Time.unscaledDeltaTime)
            {
                Vector2 destination = transform.InverseTransformPoint(recipient.bounds.center);
                for (int i = 0; i < coins.Length; i++)
                {
                    float angle = i * Mathf.PI * 2 / coins.Length;
                    Vector2 scatter = origin + new Vector2(Mathf.Cos(angle) * .8f, .45f + Mathf.Sin(angle) * .55f);
                    float flight = Mathf.Clamp01((age - scatterDuration - i * coinDelay) / flightDuration);
                    Vector2 position = age < scatterDuration ? Vector2.Lerp(origin, scatter, Mathf.SmoothStep(0, 1, age / scatterDuration))
                        : Vector2.Lerp(scatter, destination, flight) + Vector2.up * Mathf.Sin(flight * Mathf.PI) * (1f + i * .12f);
                    coins[i].transform.localPosition = position;
                    coins[i].enabled = flight < 1;
                }
                yield return null;
            }
            foreach (var coin in coins) coin.enabled = false;
            if (!recipient) yield break;
            label = RentFloatingLabel();
            label.text = "+" + damage.PickupAmount;
            label.characterSize = .095f;
            label.GetComponent<MeshRenderer>().sortingOrder = 32000;
            currency = RentEffectSprite(label.transform, coinSprite, Color.white);
            currency.sortingOrder = 32000;
            currency.transform.localScale = Vector3.one * (.20f / coinDiameter);
            currency.transform.localPosition = Vector3.right * (label.GetComponent<MeshRenderer>().localBounds.extents.x + .18f);
            Vector3 start = transform.InverseTransformPoint(recipient.bounds.center) + Vector3.up * 1.4f;
            for (float age = 0; age < .9f; age += Time.unscaledDeltaTime)
            {
                label.transform.localPosition = start + Vector3.up * age;
                label.color = new Color(1, .85f, .34f, 1 - Mathf.Clamp01((age - .25f) / .65f));
                currency.color = new Color(1, 1, 1, label.color.a);
                yield return null;
            }
        }
        finally
        {
            foreach (var coin in coins) ReturnEffectSprite(coin);
            if (currency) ReturnEffectSprite(currency);
            if (label) ReturnFloatingLabel(label);
        }
    }

    private bool ControlApplies(Snapshot snapshot) =>
        !string.IsNullOrEmpty(snapshot.selfId) && ((snapshot.vitals?.controlledUntil ?? 0) > snapshot.serverTime
            || (lastControlEnd > 0 && lastSnapshot <= lastControlEnd && snapshot.serverTime >= lastControlEnd));

    private float BeastHeight(Beast beast) =>
        (1.7f + (beast.realm - 5) * .35f) *
        (beast.boss ? Mathf.Max(1f, beast.scale) : (beast.king ? 1.3f : 1f) * (lacTran ? 3f : 1f));

    private static bool IsVisibleBeast(Beast beast) => beast.hp > 0 || beast.reviveAt > 0;
    private static bool ShowsBeastInWorld(Beast beast) => beast.hp > 0 || (beast.boss && beast.reviveAt > 0);

    private void UpdateMinimap(Snapshot snapshot)
    {
        if (snapshot.serverTime < nextMinimap) return;
        nextMinimap = snapshot.serverTime + .16;
        if (!controls || !controls.BeginMinimap()) return;
        Beast boss = null;
        IEnumerable<Beast> mapBeasts = snapshot.delta ? realtimeBeasts.Values : snapshot.beasts;
        foreach (var beast in mapBeasts)
        {
            if (!IsVisibleBeast(beast)) continue;
            if (beast.boss) boss = beast;
            else controls.PlotMinimap(new Vector2(beast.x, beast.y),
                beast.hp > 0 ? new Color32(255, 208, 75, 255) : new Color32(151, 158, 162, 255), 1);
        }
        Vector2? bossGround = boss == null ? null : new Vector2(boss.x, boss.y);
        controls.SetBossMapPosition(bossGround);
        bool closeToBoss = bossGround.HasValue && !autoDowned && player &&
            player.TryGetGround(out var bossViewer) && (bossViewer - bossGround.Value).sqrMagnitude <= 24f * 24f;
        controls.ShowBossHealth(closeToBoss ? boss.name : null, boss?.hp ?? 0, boss?.maxHp ?? 0);

        if (snapshot.players != null)
            foreach (var peer in snapshot.players)
            {
                if (peer.hp <= 0) continue;
                Color32 color = peer.sect == "huyetkhe" ? new Color32(255, 71, 81, 255)
                    : peer.sect == "dankhe" ? new Color32(72, 244, 143, 255)
                    : new Color32(78, 180, 255, 255);
                controls.PlotMinimap(new Vector2(peer.x, peer.y), color, 3, true);
            }
        if (!autoDowned && !IsHuntSpectator && player && player.TryGetGround(out var ground))
            controls.PlotMinimap(ground, new Color32(255, 255, 255, 255), 3, true);
        controls.CommitMinimap();
    }

    private TextMesh CreateRealmLabel(Transform root)
    {
        if (!damageFont)
            damageFont = GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold")
                ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var text = new GameObject("Cảnh giới", typeof(TextMesh)).GetComponent<TextMesh>();
        text.transform.SetParent(root, false);
        text.font = damageFont;
        text.fontSize = 48;
        text.characterSize = .055f;
        text.anchor = TextAnchor.MiddleCenter;
        text.GetComponent<MeshRenderer>().sharedMaterial = damageFont.material;
        return text;
    }

    private void ShowRespawnOutline(View view, int sortingOrder, bool textChanged)
    {
        if (!view.respawnOutlineRoot)
        {
            var root = new GameObject("Respawn Countdown Outline");
            root.transform.SetParent(view.realmLabel.transform, false);
            view.respawnOutlineRoot = root;
            view.respawnOutline = new TextMesh[8];
            view.respawnOutlineRenderers = new MeshRenderer[8];
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                var outline = CreateRealmLabel(root.transform);
                outline.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * .052f;
                outline.color = new Color(.06f, .039f, .026f, 1);
                view.respawnOutline[i] = outline;
                view.respawnOutlineRenderers[i] = outline.GetComponent<MeshRenderer>();
            }
            textChanged = true;
        }
        if (!view.respawnOutlineRoot.activeSelf) view.respawnOutlineRoot.SetActive(true);
        for (int i = 0; i < view.respawnOutline.Length; i++)
        {
            if (textChanged) view.respawnOutline[i].text = view.realmLabel.text;
            view.respawnOutlineRenderers[i].sortingOrder = sortingOrder;
        }
    }

    private IEnumerator ShowDamage(DamageNumber damage, string selfId)
    {
        Vector3 point = ExpeditionTerrain.Project(new Vector2(damage.x, damage.y));
        float height = 2.3f;
        if (damage.beast > 0 && views.TryGetValue(damage.beast, out var beast))
        {
            point = beast.root.localPosition;
            height = BeastHeight(beast.state) * .5f + .95f;
            if (!damage.dodged && damage.action > 0)
                StartCoroutine(ShowImpactSparks(damage, point + Vector3.up * (height * .45f)));
        }
        else if (!string.IsNullOrEmpty(damage.player))
        {
            if (damage.player == selfId && player && player.Actor)
                point = transform.InverseTransformPoint(player.Actor.position);
            else if (peers.TryGetValue(damage.player, out var peer))
                point = peer.body.transform.parent.localPosition;
            if (!damage.dodged && damage.action > 0)
                StartCoroutine(ShowImpactSparks(damage, point + Vector3.up * .8f));
        }
        if (!damage.dodged && damage.action == 0) StartCoroutine(ShowBladeContact(damage, point + Vector3.up * (height * .45f)));
        if (!damageFont)
            damageFont = GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold")
                ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var label = RentFloatingLabel();
        label.font = damageFont;
        label.fontSize = 48;
        label.characterSize = .095f;
        label.anchor = TextAnchor.MiddleCenter;
        label.text = damage.dodged ? "Né" : "-" + Math.Max(1, Math.Round(damage.amount)).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = damageFont.material;
        renderer.sortingOrder = 32000;
        float drift = (damage.id % 5 - 2) * .14f;
        try
        {
            for (float age = 0; age < 1; age += Time.unscaledDeltaTime)
            {
                label.transform.localPosition = point + new Vector3(drift * age, height + 1.15f * age, 0);
                label.color = new Color(1f, .39f, .26f, 1 - Mathf.Clamp01((age - .22f) / .78f));
                yield return null;
            }
        }
        finally { ReturnFloatingLabel(label); }
    }

    private Sprite SoftGlow()
    {
        if (!sparkSprite)
        {
            const int size = 24;
            sparkTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            sparkTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float radius = (new Vector2(x + .5f, y + .5f) * (2f / size) - Vector2.one).magnitude;
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - radius), 1.7f));
                }
            sparkTexture.SetPixels(pixels);
            sparkTexture.Apply(false, true);
            sparkSprite = Sprite.Create(sparkTexture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
        }

        return sparkSprite;
    }

    private Sprite bladeContactSprite;
    private IEnumerator ShowBladeContact(DamageNumber damage, Vector3 center)
    {
        if (!bladeContactSprite)
        {
            var tex = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/BladeContact");
            if (!tex) yield break;
            bladeContactSprite = FxSprite(tex, new Rect(0,0,tex.width,tex.height), 1.45f);
        }
        Color tint = damage.sect == "huyetkhe" ? new Color(1,.44f,.5f) :
            damage.sect == "dankhe" ? new Color(.45f,1,.68f) : new Color(.5f,.86f,1);
        var slash = RentEffectSprite(transform, bladeContactSprite, tint);
        slash.transform.localPosition = center;
        slash.sortingOrder = ExpeditionTerrain.DepthOrder(center.y) + 24;
        slash.flipX = (damage.id & 1) != 0;
        try
        {
            for (float age = 0; age < .17f; age += Time.deltaTime)
            {
                float t = age / .17f;
                tint.a = 1 - t * t;
                slash.color = tint;
                slash.transform.localScale = Vector3.one * (.65f + .55f * t);
                yield return null;
            }
        }
        finally { ReturnEffectSprite(slash); }
    }

    private IEnumerator ShowImpactSparks(DamageNumber damage, Vector3 center)
    {
        SoftGlow();
        Color tint = damage.sect == "huyetkhe" ? new Color(1f, .21f, .31f)
            : damage.sect == "dankhe" && damage.action == 2 ? new Color(1f, .50f, .13f)
            : damage.sect == "dankhe" || damage.action == 3 ? new Color(.32f, 1f, .66f)
            : damage.action == 2 ? new Color(1f, .76f, .31f) : new Color(.43f, .79f, 1f);
        var sparks = new SpriteRenderer[graphics.impactSparks];
        var velocities = new Vector3[sparks.Length];
        var random = new System.Random(damage.id);
        for (int i = 0; i < sparks.Length; i++)
        {
            float angle = (i + (float)random.NextDouble()) * Mathf.PI * 2f / sparks.Length;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            velocities[i] = direction * (1.6f + (float)random.NextDouble() * 2.2f);
            sparks[i] = RentEffectSprite(transform, sparkSprite, Color.Lerp(tint, Color.white, i % 3 == 0 ? .45f : .12f));
            sparks[i].sortingOrder = ExpeditionTerrain.DepthOrder(center.y) + 24;
            sparks[i].transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
        }
        try
        {
            for (float age = 0; age < .48f; age += Time.unscaledDeltaTime)
            {
                float life = age / .48f;
                float travel = .48f * (1 - Mathf.Pow(1 - life, 2));
                for (int i = 0; i < sparks.Length; i++)
                {
                    var spark = sparks[i];
                    spark.transform.localPosition = center + velocities[i] * travel + Vector3.down * (age * age * 2);
                    float size = (1f - life * .72f) * (i % 3 == 0 ? 1.3f : 1f);
                    spark.transform.localScale = new Vector3(.33f * size, .17f * size, 1);
                    Color color = spark.color;
                    color.a = 1 - Mathf.SmoothStep(0, 1, life);
                    spark.color = color;
                }
                yield return null;
            }
        }
        finally { foreach (var spark in sparks) ReturnEffectSprite(spark); }
    }

    private void ApplyHit(Hit hit, double serverTime)
    {
        if (hit == null || hit.id <= lastHit) return;
        lastHit = hit.id;
        if (serverTime >= Math.Max(hit.at + 1.1, hit.impactAt)) return;
        Vector2 origin = new(hit.fromX, hit.fromY);
        if (!NearExpeditionCamera(ExpeditionTerrain.Project(origin))
            && !NearExpeditionCamera(ExpeditionTerrain.Project(new Vector2(hit.x, hit.y)))) return;
        if (hit.action == 0)
        {
            StartSwordSweep(hit);
            return;
        }
        bool nearby = player && player.TryGetGround(out var ground) && (ground - origin).sqrMagnitude < 4;
        if (activeSkillEffects < (nearby ? graphics.expeditionSkills : graphics.expeditionSkills * 2 / 3)) StartCoroutine(PlayVisibleHit(hit));
    }

    private IEnumerator PlayVisibleHit(Hit hit)
    {
        activeSkillEffects++;
        try { yield return ShowHit(hit); }
        finally { activeSkillEffects--; }
    }

    private Sprite PeerBody(Peer peer)
    {
        var outfit = CultivationAppearances.OutfitSprite(peer.equippedOutfit);
        if (outfit) return outfit;
        string sect = peer.sect == "huyetkhe" ? "HuyetKhe" : peer.sect == "dankhe" ? "DanKhe" : "LinhKhe";
        string gender = peer.gender == 0 ? "Male" : "Female";
        string path = $"Mobile/Characters/{sect}/{sect}-{gender}" + (sect == "LinhKhe" ? "-LuyenKhi" : "");
        if (!sprites.TryGetValue(path, out var art))
            sprites[path] = art = GameResources.Load<Sprite>(path);
        return art;
    }

    private Vector2 previousSelfGround;
    private bool crystalTeleportPhase;
    private int activeTeleportBursts;
    private Sprite teleportSeal;

    private void ShowCrystalTeleport(Vector2 from, Vector2 to, bool local)
    {
        if (!player || (from-to).sqrMagnitude < 1f) return;
        if (!teleportSeal) teleportSeal = player.Load("Mobile/Characters/LawRings/LawRing-Thuy");
        if (!teleportSeal) return;
        ShowEnd(from, false);
        ShowEnd(to, true);

        void ShowEnd(Vector2 ground, bool arriving)
        {
            var point = (Vector3)ExpeditionTerrain.Project(ground);
            if (!local && (activeTeleportBursts >= 8 || !NearExpeditionCamera(point))) return;
            StartCoroutine(AnimateTeleport(point, arriving));
        }
    }

    private IEnumerator AnimateTeleport(Vector3 point, bool arriving)
    {
        activeTeleportBursts++;
        var seal = RentEffectSprite(transform, teleportSeal, Color.white);
        var echo = RentEffectSprite(transform, teleportSeal, Color.white);
        try
        {
            seal.sortingOrder = 31000;
            echo.sortingOrder = 31001;
            seal.transform.localPosition = point;
            float unit = 1f / Mathf.Max(.01f, teleportSeal.bounds.size.x);
            for (float elapsed = 0; elapsed < .65f; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(elapsed / .65f);
                float ease = 1f - (1f-t)*(1f-t);
                float size = Mathf.Lerp(arriving ? .45f : 3.7f, arriving ? 4.5f : .4f, ease) * unit;
                float alpha = Mathf.Min(1f, (t+.12f)*7f) * (1f-t*t);
                seal.color = new Color(.44f, 1f, .95f, alpha);
                seal.transform.localScale = new Vector3(size,size*.56f,1f);
                echo.transform.localPosition = point + Vector3.up * (arriving ? (1f-ease)*1.6f : ease*1.6f);
                echo.transform.localScale = new Vector3(size*.74f,size*.39f,1f);
                echo.color = new Color(1f,.86f,.52f,alpha*.75f);
                yield return null;
            }
        }
        finally
        {
            ReturnEffectSprite(echo);
            ReturnEffectSprite(seal);
            activeTeleportBursts--;
        }
    }

    private void ApplyPeers(Peer[] players, double serverTime)
    {
        visiblePeers.Clear();
        foreach (var peer in players)
        {
            visiblePeers.Add(peer.id);
            var destination = (Vector3)ExpeditionTerrain.Project(new Vector2(peer.x, peer.y));
            if (!peers.TryGetValue(peer.id, out var view))
            {
                var art = PeerBody(peer);
                if (!art) continue;
                var root = new GameObject(peer.name).transform;
                root.SetParent(transform, false);
                root.localPosition = destination;
                var body = SpriteChild(root, art, Color.white);
                body.transform.localPosition = Vector3.up * .88f;
                body.transform.localScale = Vector3.one * (1.75f / Mathf.Max(art.bounds.size.x, art.bounds.size.y));
                peers.Add(peer.id, view = new PeerView { body = body });
            }
            bool teleported = peer.spawnAt > 0 && view.spawnAt != peer.spawnAt;
            if (crystalTeleportPhase && teleported && view.spawnAt > 0)
                ShowCrystalTeleport(view.ground, new Vector2(peer.x, peer.y), false);
            view.spawnAt = peer.spawnAt;
            if (peer.retainer)
                view.motion.AddEventPeer(serverTime, destination, teleported, RetainerMovementInterval);
            else if (crystalTeleportPhase)
                view.motion.AddEventPeer(serverTime, destination, teleported, .60, 32);
            else if (huntState?.phase == "running")
                view.motion.AddEventPeer(serverTime, destination, teleported);
            else
                view.motion.Add(serverTime, destination, teleported);
            var actorRoot = view.body.transform.parent;
            if(view.ghostBoat && view.ridingRay!=peer.jadeRay){
                view.ghostBoat.gameObject.SetActive(false);Destroy(view.ghostBoat.gameObject);view.ghostBoat=null;
            }
            view.ridingRay=peer.jadeRay;
            if (peer.ghostBoat && !view.ghostBoat)
                view.ghostBoat = peer.jadeRay ? JadeRayRide.CreateWorld(actorRoot,view.body.sortingOrder-1) : GhostBoatVisual.CreateWorld(actorRoot, view.body.sortingOrder - 1);
            if (view.ghostBoat)
            {
                view.ghostBoat.gameObject.SetActive(peer.ghostBoat);
                view.ghostBoat.enabled = peer.ghostBoat;
                JadeRayRide.SetOrder(view.ghostBoat,view.body.sortingOrder-1);
                ExpeditionPlayerVisual.PositionGhostBoatRider(view.ghostBoat, view.body, peer.ghostBoat);

            }
            if (teleported) actorRoot.localPosition = destination;
            bool visible = NearExpeditionCamera(actorRoot.localPosition);
            SetVisibleRoot(actorRoot, visible);
            var previous = view.profile;
            if (previous != null && (previous.equippedOutfit != peer.equippedOutfit || previous.gender != peer.gender || previous.sect != peer.sect))
            {
                var art = PeerBody(peer);
                if (art) {
                    view.body.sprite = art;
                    view.body.transform.localScale = Vector3.one * (1.75f / Mathf.Max(art.bounds.size.x,art.bounds.size.y));
                }
            }
            view.profile = peer;
            if (visible && view.adornment)
            {
                UpdatePeerWing(view, peer.wingId);
                if (view.name.text != peer.name) view.name.text = peer.name;
                if (previous == null || previous.hp != peer.hp || previous.maxHp != peer.maxHp || previous.shield != peer.shield)
                    SetPeerHealth(view, peer);
                if (view.realm != peer.realm)
                    view.adornment.SetRealm(peer.realm, ExpeditionTerrain.DepthOrder(actorRoot.position.y));
            }
            view.realm = peer.realm;
            view.demonAt = peer.demonAt;
            view.buffUntil = peer.buffUntil;
            view.sect = peer.sect;
            view.ground = new Vector2(peer.x, peer.y);
            view.targetable = peer.targetable;
        }
        departedPeers.Clear();
        foreach (var pair in peers)
            if (!visiblePeers.Contains(pair.Key)) departedPeers.Add(pair.Key);
        foreach (string id in departedPeers)
        {
            for (int i = peerFires.Count - 1; i >= 0; i--)
            {
                var fire = peerFires[i];
                if (fire.body != peers[id].body) continue;
                ReturnFire(fire.renderer);
                peerFires.RemoveAt(i);
            }
            Destroy(peers[id].body.transform.parent.gameObject);
            peers.Remove(id);
        }
    }

    private void BuildPeerVisuals(PeerView view, Transform root, Peer peer)
    {
        var appearance = new DiscipleState
        {
            displayName = peer.name,
            realm = peer.realm,
            wheelStyle = Mathf.Clamp(peer.wheelStyle, 0, 6),
            relicStyles = peer.relicStyles ?? new[] { 5, 7, 12, 21 }
        };
        view.adornment = root.gameObject.AddComponent<CultivationAdornment>();
        view.adornment.Initialize(view.body.sharedMaterial, 0f, appearance);
        view.adornment.FollowBody(view.body);
        view.adornment.SetWheelsHidden(true);
        view.adornment.SetRealm(peer.realm, ExpeditionTerrain.DepthOrder(root.position.y));
        for (int i = 0; i < view.rings.Length; i++)
        {
            string style = ExpeditionPlayerVisual.RingStyles[CultivationArtifactSelection.WheelFor(appearance, i)];
            string path = "Mobile/Characters/LawRings/LawRing-" + style;
            if (!sprites.TryGetValue(path, out var ring))
                sprites[path] = ring = player ? player.Load(path) : GameResources.Load<Sprite>(path);
            view.rings[i] = ExpeditionPlayerVisual.Draw(root, "Vòng " + style, ring,
                CultivationArtifactSelection.WheelDiameter(i), .88f, 0);
        }
        view.name = CreateRealmLabel(root);
        view.name.transform.localPosition = Vector3.up * 2.65f;
        view.name.characterSize = .078f;
        view.name.text = peer.name;
        var art = GameResources.Load<Sprite>("Mobile/UI/Expedition/Player-Nameplate");
        view.plate = ExpeditionPlayerVisual.Draw(root, "Bảng tên", art, 1f, 2.65f, 0);
        if (art)
        {
            var bounds = view.name.GetComponent<MeshRenderer>().localBounds;
            float scale = Mathf.Min(1, 4.2f / Mathf.Max(.01f, bounds.size.x));
            view.name.transform.localScale = Vector3.one * scale;
            view.name.transform.localPosition -= bounds.center * scale;
            view.plate.transform.localScale = new Vector3(Mathf.Max(2.4f, bounds.size.x * scale + .6f) / art.bounds.size.x,
                .56f / art.bounds.size.y, 1);
        }
        view.healthBar = ExpeditionPlayerVisual.Draw(root, "Nền thanh máu", pixel, 1f, 2.19f, 0);
        view.healthBar.color = new Color(.13f, .06f, .06f);
        view.healthBar.transform.localScale = new Vector3(1.76f, .12f, 1);
        view.hp = SpriteChild(root, pixel, new Color(.29f, .86f, .42f));
        view.shield = SpriteChild(root, pixel, Color.white);
    }

    private void UpdatePeerWing(PeerView view, int wingId)
    {
        if (view.wingId == wingId) return;
        if (view.wing) Destroy(view.wing.gameObject);
        view.wingId = 0;
        if (wingId <= 0) return;
        string path = "Mobile/Characters/Wings/Wing" + wingId;
        if (!sprites.TryGetValue(path, out var art))
        {
            art = MobileDownloadArt.Load<Sprite>(path) ?? (player ? player.Load(path) : null);
            if (!art) return;
            sprites[path] = art;
        }
        var root = view.body.transform.parent;
        view.wing = MobileWorldWingRig.Attach(root, art, 2.65f, .95f, ExpeditionPlayerVisual.WingSortingOrder(view.body.sortingOrder, view.ghostBoat && view.ghostBoat.enabled), wingId);
        if (view.wing) view.wingId = wingId;
    }

    private static void SetPeerHealth(PeerView view, Peer peer)
    {
        double capacity = Math.Max(1, Math.Max(peer.maxHp, peer.hp + peer.shield));
        float hp = Mathf.Clamp01((float)(peer.hp / capacity));
        float shield = Mathf.Clamp01((float)(peer.shield / capacity));
        view.hp.transform.localPosition = new Vector3(-.85f + .85f * hp, 2.19f);
        view.hp.transform.localScale = new Vector3(1.7f * hp, .07f, 1);
        view.shield.transform.localPosition = new Vector3(-.85f + 1.7f * hp + .85f * shield, 2.19f);
        view.shield.transform.localScale = new Vector3(1.7f * shield, .07f, 1);
    }

    private void RequestAttack(int action)
    {
        if (controls && controls.IsControlled) return;
        if (realtime)
        {
            pendingAction = action;
            return;
        }
        if (!sending && player && player.TryGetGround(out var ground))
            StartCoroutine(Attack(new ActionInput { x = ground.x, y = ground.y, action = action }));
    }

    private double autoNormalDamage;
    private double nextAutoAction;
    private bool autoDowned;
    private ExpeditionAutoPath autoPath;
    private readonly Dictionary<object,double> blockedAutoTargets = new();
    private double retryCircleAt;

    private bool AutoDirection(Vector2 from, Vector2 goal, float stopRange, Vector2 center,
        float radiusSquared, double now, out Vector2 direction)
    {
        if (autoPath == null)
        {
            string scene = gameObject.scene.path;
            if (scene == MobileExpeditionMapPicker.MineScene) autoPath = new ExpeditionAutoPath(CrystalMineTerrain.Clearance);
            else if (scene == MobileExpeditionMapPicker.SeaScene) autoPath = new ExpeditionAutoPath(LongCungTerrain.Clearance);
            else { direction = (goal-from).normalized; return true; }
        }
        return autoPath.Direction(from,goal,stopRange,center,radiusSquared,now,out direction);
    }

    private bool AutoTargetBlocked(object candidate,double now)
    {
        if (!blockedAutoTargets.TryGetValue(candidate,out double until)) return false;
        if (until>now) return true;
        blockedAutoTargets.Remove(candidate);
        return false;
    }

    private void Update()
    {
        if (!controls || !controls.AutoEnabled) return;
        controls.AutoMovement = Vector2.zero;
        double now = Time.realtimeSinceStartupAsDouble;
        if (autoDowned || controls.IsControlled || controls.PreviewAction >= 0
            || !player || !player.TryGetGround(out var ground)
            || now + clockOffset - lastSnapshot > 1.5) return;
        if (controls.HasManualMovement)
        {
            if (sending || pendingAction >= 0 || now < nextAutoAction) return;
            // Check each skill's own range. Prefer a skill that can reach an opposing player.
            if (TryMovingAutoSkill(ground, true) || TryMovingAutoSkill(ground, false))
                nextAutoAction = now + .28;
            return;
        }
        bool hasCircle = huntState?.phase == "running" && huntState.radius > 0;
        Vector2 center = hasCircle ? new Vector2(huntState.centerX, huntState.centerY) : Vector2.zero;
        float safeRadius = hasCircle ? Mathf.Max(.1f, huntState.radius - 1.5f) : float.PositiveInfinity;
        if ((ground - center).sqrMagnitude > safeRadius * safeRadius)
        {
            if(now >= retryCircleAt)
            {
                if(AutoDirection(ground,center,Mathf.Max(0,safeRadius-.5f),center,float.PositiveInfinity,now,out var inward))
                    controls.AutoMovement = ExpeditionTerrain.Project(inward).normalized;
                else retryCircleAt=now+.6;
            }
            return;
        }
        if (!TryAutoTarget(ground, center, safeRadius * safeRadius, out var target, out float distance, out var beastTarget,out var candidate,now)) return;

        if (distance > MobileExpeditionControls.AttackRange - .4f)
        {
            if(!AutoDirection(ground,target,MobileExpeditionControls.AttackRange-1.5f,center,safeRadius*safeRadius,now,out var direction))
            {
                if(blockedAutoTargets.Count>=256) blockedAutoTargets.Clear();
                blockedAutoTargets[candidate]=now+3;
                return;
            }
            controls.AutoMovement = ExpeditionTerrain.Project(direction).normalized;
        }
        if (sending || pendingAction >= 0 || now < nextAutoAction) return;
        if (beastTarget != null && SaveSkillsForFinisher(beastTarget, distance, now)) return;
        for (int action = 1; action <= 3; action++)
        {
            bool selfBuff = action == 1 && (playerSect == "huyetkhe" || playerSect == "dankhe");
            float range = MobileExpeditionControls.RangeFor(playerSect, action);
            if (distance > range - (selfBuff ? .2f : .35f) || !controls.TryAutoAction(action)) continue;
            nextAutoAction = now + .28;
            return;
        }
        if (distance <= MobileExpeditionControls.AttackRange - .25f && controls.TryAutoAction(0))
            nextAutoAction = now + .28;
    }

    private bool SaveSkillsForFinisher(Beast beast, float distance, double now)
    {
        if (autoNormalDamage <= 0 || beast.projectedHp > autoNormalDamage) return false;
        if (beast.projectedHp > 0 && distance <= MobileExpeditionControls.AttackRange - .25f
            && controls.TryAutoAction(0))
            nextAutoAction = now + .28;
        return true;
    }

    private bool TryMovingAutoSkill(Vector2 ground, bool preferPlayers)
    {
        for (int action = 1; action <= 3; action++)
        {
            if (action == 1 && (playerSect == "dankhe" || playerSect == "huyetkhe")) continue;
            float range = MobileExpeditionControls.RangeFor(playerSect, action) - .2f;
            float rangeSquared = range * range;
            bool inRange = false;
            if (preferPlayers)
            {
                foreach (var peer in peers.Values)
                    if (peer.targetable && peer.sect != playerSect && (peer.ground - ground).sqrMagnitude <= rangeSquared)
                    {
                        inRange = true;
                        break;
                    }
            }
            else
            {
                Beast nearest = null;
                float best = float.PositiveInfinity;
                foreach (var view in views.Values)
                {
                    var beast = view.state;
                    float squared = (new Vector2(beast.x, beast.y) - ground).sqrMagnitude;
                    if (beast.hp <= 0 || squared > rangeSquared || squared >= best) continue;
                    nearest = beast;
                    best = squared;
                }
                if (nearest == null) continue;
                if (SaveSkillsForFinisher(nearest, Mathf.Sqrt(best), Time.realtimeSinceStartupAsDouble)) return true;
                inRange = true;
            }
            if (inRange && controls.TryAutoAction(action)) return true;
        }
        return false;
    }

    private bool TryAutoTarget(Vector2 ground, Vector2 center, float safeRadiusSquared, out Vector2 point, out float distance, out Beast beastTarget, out object candidate, double now)
    {
        candidate = null;
        beastTarget = null;
        point = default;
        float nearest = 24f * 24f;
        bool found = false;
        foreach (var peer in peers.Values)
        {
            if (!peer.targetable || peer.sect == playerSect || AutoTargetBlocked(peer,now) || (peer.ground - center).sqrMagnitude > safeRadiusSquared) continue;
            float squared = (peer.ground - ground).sqrMagnitude;
            if (squared >= nearest) continue;
            nearest = squared;
            point = peer.ground;
            candidate = peer;
            found = true;
        }
        if (!found)
        {
            nearest = float.PositiveInfinity;
            foreach (var view in views.Values)
            {
                if (view.state.hp <= 0 || AutoTargetBlocked(view,now)) continue;
                var position = new Vector2(view.state.x, view.state.y);
                if ((position - center).sqrMagnitude > safeRadiusSquared) continue;
                float squared = (position - ground).sqrMagnitude;
                if (squared >= nearest) continue;
                nearest = squared;
                point = position;
                beastTarget = view.state;
                candidate = view;
                found = true;
            }
        }
        distance = Mathf.Sqrt(nearest);
        return found;
    }

    private IEnumerator Attack(ActionInput input)
    {
        sending = true;
        try
        {
            const string origin = "https://tutienonline.peacee1.io.vn";
            using var request = new UnityWebRequest(origin + "/api/mobile/expedition/attack" + mapQuery, "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(input)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Cookie", MobileEntry.SessionCookie);
            request.SetRequestHeader("Origin", origin);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                var result = JsonUtility.FromJson<Snapshot>(request.downloadHandler.text);
                if (result?.beasts != null && result.serverTime >= lastSnapshot) Apply(result);
            }
            else if (request.responseCode == 409)
                Debug.Log("Không có yêu thú trong tầm đánh.");
        }
        finally { sending = false; }
    }

    private const float SkillAudioRange = 14f;
    private double nextSkillAudio;

    private float SkillAudioVolume(Hit hit)
    {
        if (!player || !player.TryGetGround(out var listener)) return 0;
        if (player.SpectatorTarget) listener = ExpeditionTerrain.Unproject(player.SpectatorTarget.position);
        float distance = Vector2.Distance(listener, new Vector2(hit.fromX, hit.fromY));
        return .65f * (1f - Mathf.InverseLerp(3f, SkillAudioRange, distance));
    }

    private IEnumerator ShowHit(Hit hit)
    {
        if (hit.action < 1 || hit.action > 3) yield break;
        bool blood = hit.sect == "huyetkhe", jade = hit.sect == "dankhe";
        string[] path = hit.sect == "huyetkhe"
            ? new[] { "DemonBodyAura", "BloodSlaughterSword", "Skills/HuyetThuTranAp/HuyetThu" }
            : hit.sect == "dankhe" ? new[] { "Skills/ThanhDiemHoThe/JadeFlameShield", "DanKhe/LoDinh", "ThanhPhongLeaf" }
            : new[] { "TuKhiHoaDinh", "TidalElephant", "JadeThorn" };
        const string prefix = "Mobile/UI/Expedition/FX/";
        double now = Time.realtimeSinceStartupAsDouble;
        float volume = hit.action > 0 ? SkillAudioVolume(hit) : 0f;
        if (volume > .01f && now >= nextSkillAudio)
        {
            string[] sounds = blood ? new[] { "DemonBody", "BloodSword", "HuyetThu" }
                : jade ? new[] { "ThanhDiem", "DanHoa", "ThanhPhong" }
                : new[] { "Ding", "Elephant", "ThaoMoc" };
            var clip = GameResources.Load<AudioClip>(prefix + "Audio/" + sounds[hit.action - 1] + "SkillSfx");
            if (clip)
            {
                if (!TryGetComponent<AudioSource>(out var speaker)) speaker = gameObject.AddComponent<AudioSource>();
                speaker.spatialBlend = 0;
                MobileGameMenus.ApplyAudioPreferences(speaker, music: false);
                if (!speaker.mute && speaker.volume > 0f)
                {
                    nextSkillAudio = now + .15;
                    speaker.PlayOneShot(clip, volume);
                }
            }
        }
        if (blood && hit.action == 1) yield break;
        var texture = GameResources.Load<Texture2D>(prefix + path[hit.action - 1]);
        if (!texture) yield break;
        Vector2 at = ExpeditionTerrain.Project(new Vector2(hit.x, hit.y));
        Vector2 from = ExpeditionTerrain.Project(new Vector2(hit.fromX, hit.fromY));
        if (jade && hit.action == 2)
        {
            yield return ShowDanHoa(hit, texture, at);
            yield break;
        }
        if (jade && hit.action == 3)
        {
            yield return ShowThanhPhong(hit, texture, from, at);
            yield break;
        }
        if (!blood && !jade && hit.action == 2)
        {
            yield return ShowLongTuong(hit, texture, from, at);
            yield break;
        }
        var fx = RentEffectSprite(transform, null, Color.white);
        fx.transform.localPosition = (Vector3)at + Vector3.up * .8f;
        fx.sortingOrder = ExpeditionTerrain.DepthOrder(at.y) + 22;
        bool thornSheet = !blood && !jade && hit.action == 3;
        var frames = thornSheet ? SkillFrames(texture, 8, 4, 2.7f)
            : SkillFrames(texture, 1, 1, 2.7f * Mathf.Min(1f, texture.height / (float)texture.width));
        bool vines = thornSheet;
        bool bloodSword = blood && hit.action == 2;
        Vector3 swordOrigin = (Vector3)from + Vector3.up * .8f;
        bool hasTarget = hit.target != 0 || !string.IsNullOrEmpty(hit.peerTarget);
        bool falling = hasTarget && ((!blood && !jade && hit.action == 1) || (jade && hit.action == 2) || (blood && hit.action == 3));
        float contactTime = SkillContactTime(hit);
        float duration = vines ? contactTime + .34f : falling || bloodSword ? contactTime + .25f : 1.3f;
        float startAge = Mathf.Clamp((float)(Time.realtimeSinceStartupAsDouble + clockOffset - hit.at), 0, duration);
        try
        {
            for (float t = startAge; t < duration; t += Time.deltaTime)
            {
                float progress = t / duration;
                fx.sprite = frames[Mathf.Min(frames.Length - 1, (int)(progress * frames.Length))];
                Vector2 position = at;
                if (vines)
                {
                    fx.sprite = frames[SpiritSkillPose.ThornFrame(t, contactTime)];
                    var pose = Vector3.one;
                    fx.transform.localScale = pose;
                    position = (Vector2)TargetPoint(hit, at, 0) + Vector2.up * (1.35f * pose.y - .8f);
                    fx.sortingOrder = ExpeditionTerrain.DepthOrder(position.y) + 22;
                }
                if (falling)
                {
                    position = blood ? BloodPalmPoint(hit, at, t, contactTime)
                        : CauldronImpactPoint(hit, at) + Vector3.up * (FallingSkillOffset(t, contactTime) + fx.sprite.bounds.extents.y);
                    position -= Vector2.up * .8f;
                }
                fx.transform.localPosition = (Vector3)position + Vector3.up * .8f;
                if (bloodSword)
                {
                    Vector3 destination = TargetPoint(hit, at, .8f);
                    Vector3 direction = destination - swordOrigin;
                    float travel = Mathf.Clamp01(t / contactTime);
                    fx.transform.localPosition = Vector3.Lerp(swordOrigin, destination, travel);
                    if (direction.sqrMagnitude > .0001f)
                        fx.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f);
                }
                fx.color = new Color(1, 1, 1, Mathf.Min(1f, (duration - t) * 7));
                yield return null;
            }
        }
        finally { ReturnEffectSprite(fx); }
    }

    private IEnumerator ShowLongTuong(Hit hit, Texture2D elephantArt, Vector2 from, Vector2 at)
    {
        var waveArt = GameResources.Load<Texture2D>("Mobile/UI/Expedition/FX/TidalCrest");
        var elephantFrames = SkillFrames(elephantArt, 8, 4, 2.7f);
        var waveFrames = waveArt ? SkillFrames(waveArt, 8, 4, 2.5f) : Array.Empty<Sprite>();
        var elephant = RentEffectSprite(transform, elephantFrames[0], Color.white);
        var wave = RentEffectSprite(transform, null, Color.white);
        Vector3 origin = (Vector3)from + Vector3.up * .8f;
        elephant.transform.localPosition = origin;
        elephant.sortingOrder = ExpeditionTerrain.DepthOrder(from.y) + 22;
        elephant.flipX = at.x < from.x;

        float contact = SkillContactTime(hit);
        float launch = Mathf.Min(.55f, contact * .55f);
        const float elephantFade = .18f;
        float elephantDuration = Mathf.Max(.8f, launch + .32f);
        float end = Mathf.Max(elephantDuration, contact + .16f);
        try
        {
            for (float age = HitAge(hit); age < end; age += Time.deltaTime)
            {
                elephant.sprite = elephantFrames[SpiritSkillPose.ElephantFrame(age, launch)];
                elephant.transform.localScale = SpiritSkillPose.Elephant(age, launch);
                elephant.transform.localRotation = Quaternion.Euler(0, 0, SpiritSkillPose.Tilt(age, launch) * (elephant.flipX ? -1 : 1));
                elephant.color = new Color(1, 1, 1, Mathf.Clamp01((elephantDuration - age) / elephantFade));
                wave.enabled = waveFrames.Length > 0 && age >= launch;
                if (wave.enabled)
                {
                    Vector3 target = TargetPoint(hit, at, .8f);
                    float travel = Mathf.InverseLerp(launch, contact, age);
                    Vector3 position = Vector3.Lerp(origin, target, travel);
                    wave.transform.localPosition = position;
                    wave.sortingOrder = ExpeditionTerrain.DepthOrder(position.y - .8f) + 23;
                    wave.flipX = target.x < origin.x;
                    wave.sprite = waveFrames[SpiritSkillPose.WaveFrame(age - launch)];
                    wave.transform.localScale = SpiritSkillPose.Wave(travel);
                    wave.color = new Color(1, 1, 1, 1f - Mathf.Clamp01((age - contact) / .16f));
                }
                yield return null;
            }
        }
        finally
        {
            ReturnEffectSprite(elephant);
            ReturnEffectSprite(wave);
        }
    }

    private readonly Dictionary<(Texture2D, int, int, float), Sprite[]> skillFrames = new();

    private Sprite[] SkillFrames(Texture2D texture, int columns, int rows, float height)
    {
        var key = (texture, columns, rows, height);
        if (skillFrames.TryGetValue(key, out var frames)) return frames;
        float w = texture.width / (float)columns, h = texture.height / (float)rows;
        frames = new Sprite[columns * rows];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = FxSprite(texture, new Rect(i % columns * w, (rows - 1 - i / columns) * h, w, h), height);
        skillFrames.Add(key, frames);
        return frames;
    }
    private Sprite FxSprite(Texture2D texture, Rect rect, float height)
    {
        var key = (texture, rect, rect.height / height);
        if (!fxSprites.TryGetValue(key, out var sprite))
        {
            sprite = Sprite.Create(texture, rect, Vector2.one * .5f, key.Item3);
            fxSprites.Add(key, sprite);
        }
        return sprite;
    }

    private static float SkillContactTime(Hit hit) =>
        hit.contactAt > hit.at ? (float)(hit.contactAt - hit.at)
        : hit.impactAt > hit.at ? (float)(hit.impactAt - hit.at) : .5f;

    private static float FallingSkillBottom(float age, float contact)
    {
        float elapsed = Mathf.Min(age, contact);
        return 5.2f - 13f * elapsed * elapsed;
    }

    private sealed class WindEffect
    {
        public GameObject root;
        public readonly SpriteRenderer[] leaves = new SpriteRenderer[6];
        public readonly LineRenderer[] ribbons = new LineRenderer[7];
        public readonly Vector3[] positions = new Vector3[24];
    }

    private readonly Stack<WindEffect> idleWind = new();

    private WindEffect RentWind(Sprite leaf, int order)
    {
        if (!idleWind.TryPop(out var wind))
        {
            wind = new WindEffect { root = new GameObject("Thanh Phong Quyển Diệp") };
            wind.root.transform.SetParent(transform, false);
            for (int i = 0; i < wind.leaves.Length; i++)
                wind.leaves[i] = SpriteChild(wind.root.transform, leaf, Color.clear);
            for (int i = 0; i < wind.ribbons.Length; i++)
            {
                var ribbon = new GameObject("Luồng gió").AddComponent<LineRenderer>();
                ribbon.transform.SetParent(wind.root.transform, false);
                ribbon.sharedMaterial = wind.leaves[0].sharedMaterial;
                ribbon.useWorldSpace = false;
                ribbon.positionCount = wind.positions.Length;
                ribbon.widthMultiplier = .045f;
                wind.ribbons[i] = ribbon;
            }
        }
        foreach (var blade in wind.leaves)
        {
            blade.sprite = leaf;
            blade.color = Color.clear;
            blade.sortingOrder = order + 1;
        }
        foreach (var ribbon in wind.ribbons) ribbon.sortingOrder = order;
        wind.root.SetActive(true);
        return wind;
    }

    private IEnumerator ShowThanhPhong(Hit hit, Texture2D texture, Vector2 from, Vector2 at)
    {
        const float duration = 2.1f;
        float impact = SkillContactTime(hit);
        float age = HitAge(hit);
        if (age >= duration) yield break;
        Vector3 origin = (Vector3)from + Vector3.up * .8f;
        Vector3 direction = ((Vector3)(at - from)).normalized;
        if (direction.sqrMagnitude < .01f) direction = Vector3.right;
        var across = new Vector3(-direction.y, direction.x, 0);
        var leaf = FxSprite(texture, new Rect(0, 0, texture.width, texture.height), .5f);
        int order = ExpeditionTerrain.DepthOrder(at.y) + 22;
        var wind = RentWind(leaf, order);
        var leaves = wind.leaves;
        var ribbons = wind.ribbons;
        Vector3 contact = (Vector3)at + Vector3.up * .8f;
        var positions = wind.positions;
        try
        {
            for (float t = age; t < duration; t = HitAge(hit))
            {
                if (t < impact) contact = TargetPoint(hit, at, .8f);
                Vector3 end = contact + direction * 2;
                float fade = 1 - Mathf.Clamp01((t - 1.5f) / .6f);
                for (int i = 0; i < ribbons.Length; i++)
                {
                    for (int j = 0; j < positions.Length; j++)
                    {
                        float u = j / 23f;
                        float time = Mathf.Max(0, t - (1 - u) * .34f);
                        Vector3 center = time < impact ? Vector3.Lerp(origin, contact, time / impact)
                            : Vector3.Lerp(contact, end, (time - impact) / .22f);
                        float wave = Mathf.Sin(u * 8 - t * 12 + i) * (.3f + i * .1f);
                        positions[j] = center + across * wave * Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01(time * 8);
                    }
                    ribbons[i].SetPositions(positions);
                    ribbons[i].startColor = new Color(.2f, .8f, .5f, 0);
                    ribbons[i].endColor = new Color(.7f, 1, .85f, .7f * fade);
                }
                for (int i = 0; i < leaves.Length; i++)
                {
                    float u = Mathf.Clamp01((t - i * .06f) / 1.1f);
                    float arc = Mathf.Sin(u * Mathf.PI);
                    leaves[i].transform.localPosition = Vector3.Lerp(origin, end, u) + across * Mathf.Sin(u * 10 + i) * arc;
                    leaves[i].transform.localRotation = Quaternion.Euler(0, 0, t * (i % 2 == 0 ? 350 : -280));
                    leaves[i].color = new Color(1, 1, 1, fade * Mathf.Clamp01(u * 10));
                }
                yield return null;
            }
        }
        finally
        {
            wind.root.SetActive(false);
            idleWind.Push(wind);
        }
    }



    private float HitAge(Hit hit) =>
        Mathf.Max(0, (float)(Time.realtimeSinceStartupAsDouble + clockOffset - hit.at));

    private Vector3 TargetPoint(Hit hit, Vector2 fallback, float lift)
    {
        Vector3 point = fallback;
        if (!string.IsNullOrEmpty(hit.peerTarget))
        {
            if (hit.peerTarget == localPeerId && player && player.Actor)
                point = transform.InverseTransformPoint(player.Actor.position);
            else if (peers.TryGetValue(hit.peerTarget, out var peer))
                point = peer.body.transform.parent.localPosition;
        }
        else if (views.TryGetValue(hit.target, out var view))
            point = view.root.localPosition;
        return point + Vector3.up * lift;
    }

    private SpriteRenderer PeerTargetBody(string peerId)
    {
        if (peerId == localPeerId) return player ? player.Body : null;
        return peers.TryGetValue(peerId, out var peer) ? peer.body : null;
    }

    private static float FallingSkillOffset(float age, float contact) =>
        FallingSkillBottom(age, contact) - FallingSkillBottom(contact, contact);

    private Vector3 CauldronImpactPoint(Hit hit, Vector2 fallback)
    {
        bool targetsPeer = !string.IsNullOrEmpty(hit.peerTarget);
        SpriteRenderer body = targetsPeer ? PeerTargetBody(hit.peerTarget)
            : views.TryGetValue(hit.target, out var beast) ? beast.body : null;
        if (!body || !body.sprite)
            return TargetPoint(hit, fallback, targetsPeer ? .88f : .5f);

        // Aim above the sprite midpoint to account for the feet and lower silhouette.
        Bounds bounds = body.bounds;
        return transform.InverseTransformPoint(bounds.center + Vector3.up * (bounds.size.y * .23f));
    }

    private Vector3 BloodPalmPoint(Hit hit, Vector2 fallback, float age, float contact)
    {
        float height = FallingSkillBottom(age, contact);
        if (string.IsNullOrEmpty(hit.peerTarget))
            return TargetPoint(hit, fallback, 0) + Vector3.up * height;
        var body = PeerTargetBody(hit.peerTarget);
        Vector3 center = body ? transform.InverseTransformPoint(body.bounds.center)
            : TargetPoint(hit, fallback, .88f);
        return center + Vector3.up * FallingSkillOffset(age, contact);
    }

    private sealed class SwordFormation
    {
        public SpiritSwordAura source;
        public readonly SpiritSwordAura[] visuals = new SpiritSwordAura[4];
        public readonly SpriteRenderer[] blades = new SpriteRenderer[4];
        public readonly BladeFlight[] flights = { new(), new(), new(), new() };
        public Hit stroke;
        public int swingSide = 1;
        public double lastCast = double.NegativeInfinity;
        public float cycle = .7f;
        public double recallTime, anchorTime, anchorTurns;
        public int lastTurn;
        public readonly Queue<(double time, int turn, Hit hit)> contacts = new();
        public Hit visualTarget;
        public readonly SweepCurve[] sweepCache = { new(), new(), new() };
        public Vector3 launch;
        public bool recalling;
        public Vector3 trackedTarget, forward;

    }

    // Sample each stroke once; followers retrace it at equal intervals of travelled distance.
    private sealed class SweepCurve
    {
        private int stroke = int.MinValue;
        private readonly Vector2[] points = new Vector2[49];
        private readonly float[] lengths = new float[49];

        private static float Noise(int index, uint salt)
        {
            uint bits = unchecked((uint)index * 2654435761u + salt);
            bits ^= bits >> 16;
            bits = unchecked(bits * 2246822519u);
            return (bits >> 8) / 16777216f;
        }

        public void Sample(int index, float fraction, out Vector2 position, out Vector2 tangent)
        {
            if (stroke != index)
            {
                stroke = index;
                float entry = index == 0 ? 0f : (Noise(index, 37u) - .5f) * .68f;
                float exit = (Noise(index + 1, 37u) - .5f) * .68f;
                float bend = Mathf.Lerp(.08f, .19f, Noise(index, 7919u)) * ((index & 1) == 0 ? 1f : -1f);
                float reach = Mathf.Lerp(3.8f, 4.4f, Noise(index, 31337u));
                for (int k = 0; k < points.Length; k++)
                {
                    float u = (float)k / (points.Length - 1);
                    float wave = Mathf.Sin(Mathf.PI * u);
                    float angle = Mathf.PI*u + Mathf.Lerp(entry, exit, Mathf.SmoothStep(0, 1, u))
                        + bend * wave * wave;
                    float radius = reach * wave * (1f + .17f*bend*Mathf.Sin(2f*Mathf.PI*u));
                    points[k] = k == points.Length-1 ? Vector2.zero : new Vector2(radius*Mathf.Sin(angle), -radius*Mathf.Cos(angle));
                    if (k > 0) lengths[k] = lengths[k-1] + Vector2.Distance(points[k-1], points[k]);
                }
            }
            float distance = fraction * lengths[^1];
            int lo = 0, hi = lengths.Length-1;
            while (hi-lo > 1)
            {
                int mid = (lo+hi)/2;
                if (lengths[mid] < distance) lo = mid; else hi = mid;
            }
            tangent = points[hi]-points[lo];
            position = Vector2.Lerp(points[lo], points[hi], Mathf.InverseLerp(lengths[lo], lengths[hi], distance));
        }
    }
    private sealed class BladeFlight
    {
        public TrailRenderer trail;
        public Hit hit;
        public Vector3 start, contactPoint, previous, cachedStart, cachedEnd, cachedBow, cachedOffset;
        public bool cachedReturn, hasPreviousPose;
        public Vector3 previousOwnerPosition;

        public readonly float[] distances = new float[65];

        // Quadratic arc length table in world units. Rebuild only when an endpoint moves.
        public void Sample(Vector3 a, Vector3 b, Vector3 bow, Vector3 slotOffset, bool recall, float fraction, out Vector3 position, out Vector3 tangent)
        {
            Vector3 delta = b - a;
            if (cachedReturn != recall || distances[^1] == 0 || (cachedStart-a).sqrMagnitude + (cachedEnd-b).sqrMagnitude
                + (cachedBow-bow).sqrMagnitude + (cachedOffset-slotOffset).sqrMagnitude > .0004f)
            {
                cachedStart = a; cachedEnd = b; cachedBow = bow;
                cachedOffset = slotOffset; cachedReturn = recall;
                Vector3 last = a + (recall ? Vector3.zero : slotOffset);
                for (int k = 1; k < distances.Length; k++)
                {
                    float u = (float)k / (distances.Length - 1);
                    Vector3 next = Point(u);
                    distances[k] = distances[k-1] + Vector3.Distance(last, next);
                    last = next;
                }
            }
            float length = Mathf.Clamp01(fraction) * distances[^1];
            int lo = 0, hi = distances.Length - 1;
            while (hi-lo > 1)
            {
                int mid = (lo+hi)/2;
                if (distances[mid] < length) lo = mid; else hi = mid;
            }
            float t = (lo + Mathf.InverseLerp(distances[lo], distances[hi], length)) / (distances.Length - 1);
            position = Point(t);
            tangent = Point(Mathf.Min(1f, t+.001f)) - Point(Mathf.Max(0f, t-.001f));

            Vector3 Point(float u)
            {
                float dock = Mathf.Clamp01((recall ? 1f-u : u) / .25f);
                return a + delta*u + bow*(4f*u*(1f-u)) + slotOffset*(1f-Mathf.SmoothStep(0f, 1f, dock));
            }
        }
    }

    // Older snapshots identify a cast by its ground position and sect.
    private void StartSwordSweep(Hit hit)
    {
        Vector2 source = new(hit.fromX, hit.fromY);
        float closest = float.PositiveInfinity;
        PeerView caster = null;
        bool self = player && player.Body && !autoDowned && playerSect == hit.sect && player.TryGetGround(out _);
        if (self && player.TryGetGround(out var local)) closest = (source - local).sqrMagnitude;
        foreach (var peer in peers.Values)
        {
            if (peer.sect != hit.sect || !peer.body || !peer.body.gameObject.activeInHierarchy) continue;
            float distance = (source - peer.ground).sqrMagnitude;
            if (distance >= closest) continue;
            closest = distance;
            caster = peer;
        }
        if (closest > 9f) return;
        var rig = caster == null ? localSwords ??= new SwordFormation() : caster.swords ??= new SwordFormation();
        Vector3 center = (caster == null ? player.Body : caster.body).bounds.center;
        Vector3 target = transform.TransformPoint(TargetPoint(hit, ExpeditionTerrain.Project(new Vector2(hit.x, hit.y)), .7f));
        BeginSwordCycle(rig, hit, caster == null ? localNormalReadyAt : 0, center, target);
    }

    private static void BeginSwordCycle(SwordFormation rig, Hit hit, double readyAt, Vector3 center, Vector3 target)
    {
        if (rig.stroke != null && hit.at <= rig.lastCast) return;
        double observed = hit.at - rig.lastCast;
        double cooldown = readyAt - hit.at;
        double interval = cooldown > .01 && cooldown < 5 ? cooldown
            : observed > .025 && observed < 5 ? observed : .85;
        double contact = hit.at + SkillContactTime(hit);
        bool continuing = rig.stroke != null && !rig.recalling && hit.at <= rig.recallTime;
        if (!continuing)
        {
            rig.contacts.Clear();
            rig.lastTurn = -1;
            rig.anchorTurns = -1;
            rig.anchorTime = hit.at;
            rig.trackedTarget = target;
            rig.launch = center;
            rig.visualTarget = hit;
            rig.forward = (target-center).sqrMagnitude > .0001f ? (target-center).normalized : Vector3.right;
            rig.swingSide = -rig.swingSide;
            for (int i = 0; i < rig.blades.Length; i++)
            {
                var blade = rig.blades[i];
                rig.flights[i].hit = blade && blade.enabled ? hit : null;
                if (rig.flights[i].hit != null) rig.flights[i].start = blade.transform.position;
            }
        }
        else if (rig.contacts.Count == 0)
        {
            rig.anchorTurns = SwordTurns(rig, hit.at);
            rig.anchorTime = hit.at;
        }
        rig.contacts.Enqueue((contact, ++rig.lastTurn, hit));
        rig.cycle = Mathf.Clamp((float)interval, .06f, 3f);
        if (rig.source && !rig.source.HasInkTail)
            foreach (var flight in rig.flights)
                if (flight.trail) flight.trail.time = Mathf.Clamp(rig.cycle * .30f, .055f, .16f);
        rig.lastCast = hit.at;
        rig.stroke = hit;
        rig.recalling = false;
        // Let the last blade clear the target and leave room for the next cast to chain.
        rig.recallTime = Math.Max(contact + Mathf.Max(.12f, rig.cycle * .5f),
            hit.at + interval + .14);
    }

    private static double SwordTurns(SwordFormation rig, double now)
    {
        while (rig.contacts.Count > 0 && rig.contacts.Peek().time <= now)
        {
            var contact = rig.contacts.Dequeue();
            rig.anchorTurns = contact.turn;
            rig.anchorTime = contact.time;
            rig.visualTarget = contact.hit;
        }
        double elapsed = System.Math.Max(0, now - rig.anchorTime);
        if (rig.contacts.Count == 0)
        {
            // Spread the outgoing arc across the whole follow-through, right up to recall.
            double duration = Math.Max(.001, rig.recallTime - rig.anchorTime);
            return rig.anchorTurns + .5 * Math.Min(1, elapsed / duration);
        }
        var next = rig.contacts.Peek();
        rig.visualTarget = next.hit;
        double u = System.Math.Min(1, elapsed / System.Math.Max(.001, next.time - rig.anchorTime));
        return rig.anchorTurns + (next.turn - rig.anchorTurns) * u;
    }
    private void PoseSwords(ref SwordFormation rig, SpriteRenderer body, string sect, bool alive, bool dragonSword, string spiritSword)
    {
        if (!body) return;
        if (!alive || !body.enabled)
        {
            if (rig != null)
            {
                rig.stroke = null;
                foreach (var visual in rig.visuals) if (visual) visual.gameObject.SetActive(false);
                foreach (var flight in rig.flights)
                {
                    flight.hasPreviousPose = false;
                    if (flight.trail) { flight.trail.emitting = false; flight.trail.Clear(); }
                }
            }
            return;
        }
        rig ??= new SwordFormation();
        var prefab = SpiritSwordAura.For(sect, spiritSword, dragonSword);
        if (!prefab) return;
        if (rig.source != prefab)
        {
            for (int i = 0; i < rig.visuals.Length; i++)
            {
                if (rig.visuals[i])
                {
                    rig.visuals[i].gameObject.SetActive(false);
                    Destroy(rig.visuals[i].gameObject);
                }
                rig.visuals[i] = null;
                rig.blades[i] = null;
                rig.flights[i].trail = null;
            }
            rig.source = prefab;
        }
        var hit = rig.stroke;
        double now = Time.realtimeSinceStartupAsDouble + clockOffset;
        const float recallDuration = .28f;
        Vector3 center = body.bounds.center;
        if (hit != null && now >= rig.recallTime && !rig.recalling)
        {
            rig.recalling = true;
            for (int i = 0; i < rig.blades.Length; i++)
                if (rig.blades[i]) rig.flights[i].contactPoint = rig.blades[i].transform.position;
        }
        if (rig.recalling && now >= rig.recallTime + recallDuration) rig.stroke = hit = null;
        double leadTurns = hit == null ? 0 : SwordTurns(rig, now);
        if (hit != null && !rig.recalling)
        {
            hit = rig.visualTarget;
            Vector3 wanted = transform.TransformPoint(TargetPoint(hit, ExpeditionTerrain.Project(new Vector2(hit.x, hit.y)), .7f));
            rig.trackedTarget = Vector3.Lerp(rig.trackedTarget, wanted, 1f-Mathf.Exp(-25f*Time.unscaledDeltaTime));
        }
        Vector3 bowAxis = new Vector3(-rig.forward.y, rig.forward.x, 0) * rig.swingSide;
        float clock = Time.unscaledTime * 2.2f;
        for (int i = 0; i < rig.blades.Length; i++)
        {
            var aura = rig.visuals[i];
            if (!aura)
            {
                aura = rig.visuals[i] = Instantiate(prefab, body.transform.parent, false);
                aura.transform.localScale *= ExpeditionPlayerVisual.SwordHeight / aura.Blade.sprite.bounds.size.y;
                rig.blades[i] = aura.Blade;
                rig.flights[i].trail = aura.FlightTrail;
                rig.flights[i].hasPreviousPose = false;
            }
            if (!aura.gameObject.activeSelf) aura.gameObject.SetActive(true);
            var blade = aura.Blade;
            Vector3 rest = center + (Vector3)ExpeditionPlayerVisual.IdleSwordPose(i, clock, out float idleAngle);
            Vector3 position = rest;
            float angle = idleAngle;
            var flight = rig.flights[i];
            // Fixed angular separation on a circle gives equal world-space spacing at every speed.
            double turns = leadTurns - i * .115;
            bool flying = hit != null && (turns >= -1 || rig.recalling);
            if (hit != null && !flying && flight.hit != null)
            {
                position = flight.start;
                angle = blade.transform.eulerAngles.z;
            }
            Vector3 ownerPosition = body.transform.parent.position;
            float ownerStep = (ownerPosition - flight.previousOwnerPosition).sqrMagnitude;
            bool continuous = flight.hasPreviousPose && ownerStep < 16f;
            if (flying)
            {
                Vector3 tangent;
                if (rig.recalling)
                {
                    float u = (float)(now - rig.recallTime) / recallDuration;
                    flight.Sample(flight.contactPoint, rest, -bowAxis*2.6f, Vector3.zero, true, u, out position, out tangent);
                }
                else if (turns < -.5)
                {
                    if (flight.hit == null) { flight.start = rest; flight.hit = hit; }
                    Vector3 gate = rig.trackedTarget + rig.forward * 4.2f;
                    Vector3 control = gate - bowAxis * 3.4f;
                    float progress = (float)((turns + 1) * 2);
                    flight.Sample(rig.launch, gate, (control-(rig.launch+gate)*.5f)*.5f,
                        flight.start-rig.launch, false, progress, out position, out tangent);
                }
                else
                {
                    Vector2 offset, heading;
                    if (turns < 0)
                    {
                        float theta = (float)turns * (2f*Mathf.PI);
                        offset = new Vector2(1f-Mathf.Cos(theta), -Mathf.Sin(theta))*2.1f;
                        heading = new Vector2(Mathf.Sin(theta), -Mathf.Cos(theta));
                    }
                    else
                    {
                        int stroke = (int)turns;
                        rig.sweepCache[stroke % rig.sweepCache.Length].Sample(stroke, (float)(turns-stroke), out offset, out heading);
                    }
                    position = rig.trackedTarget + rig.forward*offset.x + bowAxis*offset.y;
                    tangent = rig.forward*heading.x + bowAxis*heading.y;
                }
                Vector3 motion = position - flight.previous;
                if (continuous && motion.sqrMagnitude > .000001f) tangent = motion;
                angle = Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg + 90f;
            }
            // Sort a travelling blade at its projected ground position. A resting blade stays behind both wing poses.
            int order = flying
                ? body.sortingOrder + ExpeditionTerrain.DepthOrder(position.y) - ExpeditionTerrain.DepthOrder(center.y) + 12
                : body.sortingOrder - 3;
            aura.SetPose(position, angle, order, body.sortingLayerID);
            aura.UpdateFlightTrail(flying, continuous);
            flight.previous = position;
            flight.previousOwnerPosition = ownerPosition;
            flight.hasPreviousPose = true;
        }
    }

    private IEnumerator ShowDanHoa(Hit hit, Texture2D texture, Vector2 at)
    {
        const string prefix = "Mobile/UI/Expedition/FX/";
        var broken = GameResources.Load<Texture2D>(prefix + "DanHoaBrokenCauldron");
        var parts = GameResources.Load<Texture2D>(prefix + "DanHoaFragments");
        var intactArt = FxSprite(texture, new Rect(0, 0, texture.width, texture.height), 3.4f);
        var brokenArt = broken ? FxSprite(broken, new Rect(0, 0, broken.width, broken.height), 3.4f) : null;
        var pot = RentEffectSprite(transform, intactArt, Color.white);
        pot.sortingOrder = ExpeditionTerrain.DepthOrder(at.y) + 22;
        var shards = new SpriteRenderer[parts ? 18 : 0];
        var shardArt = new Sprite[parts ? 6 : 0];
        if (parts)
        {
            float w = parts.width / 3f, h = parts.height / 2f;
            for (int i = 0; i < shardArt.Length; i++)
                shardArt[i] = FxSprite(parts, new Rect(i % 3 * w, (1 - i / 3) * h, w, h), .5f);
            for (int i = 0; i < shards.Length; i++)
            {
                shards[i] = RentEffectSprite(transform, shardArt[i % 6], Color.clear);
                shards[i].sortingOrder = pot.sortingOrder + 1;
            }
        }
        bool burst = false;
        float contact = SkillContactTime(hit);
        try
        {
            for (float age = HitAge(hit); age < 4.45f; age += Time.deltaTime)
            {
                float after = Mathf.Max(0, age - contact);
                Vector3 dest = CauldronImpactPoint(hit, at);
                if (age >= contact && !burst)
                {
                    burst = true;
                    if (brokenArt) pot.sprite = brokenArt;
                    BeginDanHoaFire(hit);
                }
                pot.transform.localPosition = dest + Vector3.up * (FallingSkillOffset(age, contact) + pot.sprite.bounds.extents.y);
                pot.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((after - .8f) / .7f));
                for (int i = 0; i < shards.Length; i++)
                {
                    var shard = shards[i];
                    shard.enabled = burst;
                    float angle = i * 2.4f;
                    shard.transform.localPosition = dest + new Vector3(Mathf.Cos(angle) * (2 + i % 4) * after,
                        (3 + i % 5) * after - 8 * after * after, 0);
                    shard.transform.localRotation = Quaternion.Euler(0, 0, after * 240);
                    shard.color = new Color(1, 1, 1, 1 - Mathf.Clamp01(after / 2));
                }
                yield return null;
            }
        }
        finally
        {
            ReturnEffectSprite(pot);
            foreach (var shard in shards) if (shard) ReturnEffectSprite(shard);
        }
    }

    private void BeginDanHoaFire(Hit hit)
    {
        double until = hit.at + SkillContactTime(hit) + 5;
        if (!string.IsNullOrEmpty(hit.peerTarget))
        {
            var body = PeerTargetBody(hit.peerTarget);
            if (!body || !body.sprite) return;
            foreach (var fire in peerFires)
            {
                if (fire.body != body) continue;
                fire.until = Math.Max(fire.until, until);
                return;
            }
            var renderer = CreateDanHoaFire(body);
            if (renderer)
                peerFires.Add(new PeerFire { body = body, renderer = renderer, material = renderer.sharedMaterial, until = until });
            return;
        }

        if (!views.TryGetValue(hit.target, out var view) || view.state.hp <= 0) return;
        if (!view.fire) view.fire = CreateDanHoaFire(view.body);
        if (!view.fire) return;
        view.fireGeneration = view.state.generation;
        view.fireUntil = until;
        view.fire.enabled = true;
    }

    private MeshRenderer CreateDanHoaFire(SpriteRenderer body)
    {
        var shader = GameResources.Load<Shader>("Mobile/UI/Expedition/FX/HuntDanHoaFire");
        if (!shader || !shader.isSupported) return null;
        if (!fireMesh)
        {
            fireMesh = new Mesh { name = "Expedition burn quad" };
            fireMesh.vertices = new[] { new Vector3(-.5f,-.5f), new Vector3(.5f,-.5f), new Vector3(.5f,.5f), new Vector3(-.5f,.5f) };
            fireMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            fireMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            fireMesh.RecalculateBounds();
        }
        if (!idleFire.TryPop(out var renderer))
        {
            var flame = new GameObject("Dan Hoa Fire", typeof(MeshFilter), typeof(MeshRenderer));
            flame.GetComponent<MeshFilter>().sharedMesh = fireMesh;
            renderer = flame.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(shader);
            renderer.sharedMaterial.SetFloat("_RimWidth", .012f);
            renderer.sharedMaterial.SetFloat("_TongueHeight", .045f);
        }
        var material = renderer.sharedMaterial;
        var root = renderer.gameObject;
        root.transform.SetParent(body.transform, false);
        root.SetActive(true);
        renderer.enabled = true;
        var sprite = body.sprite;
        var rect = sprite.textureRect;
        var texture = sprite.texture;
        material.SetTexture("_ShapeTex", texture);
        material.SetVector("_ShapeRect", new Vector4(rect.x / texture.width, rect.y / texture.height,
            rect.width / texture.width, rect.height / texture.height));
        renderer.sortingLayerID = body.sortingLayerID;
        renderer.sortingOrder = body.sortingOrder + 3;
        material.SetFloat("_FlipX", body.flipX ? 1 : 0);
        root.transform.localPosition = sprite.bounds.center;
        root.transform.localScale = new Vector3(sprite.bounds.size.x * 1.5f, sprite.bounds.size.y * 1.5f, 1);
        return renderer;
    }

    private void ReturnFire(MeshRenderer renderer)
    {
        renderer.gameObject.SetActive(false);
        renderer.transform.SetParent(transform, false);
        renderer.sharedMaterial.SetTexture("_ShapeTex", null);
        idleFire.Push(renderer);
    }

    private static SpriteRenderer SpriteChild(Transform parent, Sprite sprite, Color color)
    {
        var renderer = new GameObject("Visual", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.sprite = sprite;
        renderer.color = color;
        return renderer;
    }

    private void LateUpdate()
    {
        if (double.IsNegativeInfinity(lastSnapshot)) return;
        double serverTime = Time.realtimeSinceStartupAsDouble + clockOffset;
        UpdateBossSkillVisuals(serverTime);
        for (int i = peerFires.Count - 1; i >= 0; i--)
        {
            var fire = peerFires[i];
            if (!fire.body || !fire.renderer || serverTime >= fire.until)
            {
                if (fire.renderer) ReturnFire(fire.renderer);
                else Destroy(fire.material);
                peerFires.RemoveAt(i);
                continue;
            }
            fire.renderer.enabled = fire.body.enabled;
            fire.renderer.sortingOrder = fire.body.sortingOrder + 3;
            fire.material.SetFloat("_FlipX", fire.body.flipX ? 1 : 0);
        }
        double desiredTime = serverTime - (realtime ? .32 : .55);
        movementClock = double.IsNegativeInfinity(movementClock) ? desiredTime
            : movementClock + Time.unscaledDeltaTime * Mathf.Clamp(1f + (float)(desiredTime - movementClock) * 2f, .88f, 1.12f);
        if (player && player.Actor)
        {
            PoseSwords(ref localSwords, player.Body, playerSect, !autoDowned, localDragonSword, localSpiritSword);
            UpdateDemon(ref localDemon, player.Actor, player.Realm, localDemonAt, serverTime);
            UpdateBuffArrows(ref localBuffArrows, player.Actor, playerSect, localBuffUntil, serverTime);
        }
        bool eventRunning = huntState?.phase == "running";
        // Crystal event auto movement advances on a half-second server tick.
        double peerTime = movementClock - (crystalTeleportPhase ? .35 : eventRunning ? .18 : 0);
        bool updateOffscreen = Time.unscaledTimeAsDouble >= nextOffscreenUpdate;
        if (updateOffscreen) nextOffscreenUpdate = Time.unscaledTimeAsDouble + .10;
        float peerBlend = 1f - Mathf.Exp(-Time.unscaledDeltaTime / .11f);
        foreach (var view in peers.Values)
        {
            Transform root = view.body.transform.parent;
            if (!root.gameObject.activeSelf && !updateOffscreen) continue;
            bool retainer = view.profile.retainer;
            Vector3 position = view.motion.At(retainer ? movementClock - RetainerExtraDelay : peerTime);
            if (!retainer && (eventRunning || crystalTeleportPhase) && root.gameObject.activeSelf)
                position = Vector3.Lerp(root.localPosition, position, peerBlend);
            Vector3 movement = position - root.localPosition;
            root.localPosition = position;
            bool visible = NearExpeditionCamera(position);
            bool wasVisible = root.gameObject.activeSelf;
            SetVisibleRoot(root, visible);
            if (!visible) continue;
            if (!view.adornment)
            {
                BuildPeerVisuals(view, root, view.profile);
                UpdatePeerWing(view, view.profile.wingId);
                SetPeerHealth(view, view.profile);
            }
            else if (!wasVisible)
            {
                UpdatePeerWing(view, view.profile.wingId);
                if (view.name.text != view.profile.name) view.name.text = view.profile.name;
                SetPeerHealth(view, view.profile);
            }
            if (Mathf.Abs(movement.x) > .002f) view.body.flipX = movement.x < 0;
            if (view.ghostBoat && view.ghostBoat.enabled)
                ExpeditionPlayerVisual.PositionGhostBoatRider(view.ghostBoat, view.body, true);
            int order = ExpeditionTerrain.DepthOrder(root.position.y);
            if (!wasVisible || view.body.sortingOrder != order || view.plate.sortingOrder != order + 24)
            {
                view.body.sortingOrder = order;
                if (view.ghostBoat) JadeRayRide.SetOrder(view.ghostBoat,order-1);
                if (view.wing) view.wing.SetSortingOrder(ExpeditionPlayerVisual.WingSortingOrder(order, view.ghostBoat && view.ghostBoat.enabled));
                view.adornment.SetRealm(view.realm, order);
                view.plate.sortingOrder = order + 24;
                view.name.GetComponent<MeshRenderer>().sortingOrder = order + 25;
                view.healthBar.sortingOrder = order + 26;
                view.hp.sortingOrder = order + 27;
                view.shield.sortingOrder = order + 28;
            }
            PoseSwords(ref view.swords, view.body, view.sect, view.profile.maxHp <= 0 || view.profile.hp > 0, view.profile.dragonSword, view.profile.spiritSword);
            if (player && view.shownTitle != view.profile.equippedTitle)
            {
                if (view.titleBanner)
                {
                    view.titleBanner.gameObject.SetActive(false);
                    Destroy(view.titleBanner.gameObject);
                }
                view.shownTitle = view.profile.equippedTitle;
                view.titleBanner = player.DrawTitle(root, view.shownTitle, 2.65f, order + 30);
            }
            if (view.titleBanner) view.titleBanner.sortingOrder = order + 30;
            UpdateDemon(ref view.demon, root, view.realm, view.demonAt, serverTime);
            UpdateBuffArrows(ref view.buffArrows, root, view.sect, view.buffUntil, serverTime);
            int ringCount = CultivationArtifactSelection.VisibleWheels(view.realm);
            for (int i = 0; i < view.rings.Length; i++)
            {
                var ring = view.rings[i];
                ring.enabled = i < ringCount;
                if (!ring.enabled) continue;
                ring.sortingOrder = order - 2 - i;
                ring.transform.localRotation = Quaternion.Euler(0, 0, ExpeditionPlayerVisual.RingAngle(i));
            }
        }
        foreach (var view in views.Values)
        {
            var b = view.state;
            if (view.fire && (b.hp <= 0 || b.generation != view.fireGeneration || serverTime >= view.fireUntil))
            {
                ReturnFire(view.fire);
                view.fire = null;
            }
            if (!ShowsBeastInWorld(b)) continue;
            bool dead = b.hp <= 0;
            if (!view.root.gameObject.activeSelf && !updateOffscreen) continue;
            view.root.localPosition = view.motion.At(movementClock);
            bool visible = NearExpeditionCamera(view.root.localPosition);
            SetVisibleRoot(view.root, visible);
            if (!visible) continue;
            var direction = ExpeditionTerrain.Project(new Vector2(b.dx, b.dy));
            if (Mathf.Abs(direction.x) > .001f) view.body.flipX = direction.x > 0;
            float stride = !dead && b.state == "walk" ? Mathf.Sin((float)(serverTime % 600) * 10f + b.phase) : 0;
            double age = serverTime - b.stateSince;
            float strike = !dead && b.state == "attack" && age >= 0 && age < .6 ? Mathf.Sin((float)(age / .6) * Mathf.PI) : 0;
            var lunge = direction * strike * .7f;
            view.body.transform.localPosition = new Vector3(lunge.x, .25f + Mathf.Abs(stride) * .1f + lunge.y, 0);
            float height = BeastHeight(b);
            float scale = height / view.body.sprite.bounds.size.y;
            view.body.transform.localScale = new Vector3(scale * (1 + Mathf.Abs(stride) * .025f + strike * .13f),
                scale * (1 - Mathf.Abs(stride) * .035f - strike * .08f), 1);
            view.body.transform.localRotation = Quaternion.Euler(0, 0, stride * 2f + (view.body.flipX ? -1 : 1) * strike * 9f);
            int order = ExpeditionTerrain.DepthOrder(view.root.localPosition.y);
            view.body.sortingOrder = order;
            var tint = b.king ? new Color(1f, .75f, .88f) : Color.white;
            view.body.enabled = !dead || b.boss;
            tint.a = dead ? .30f : 1;
            view.body.color = tint;
            view.track.enabled = view.fill.enabled = !dead;
            if (dead && b.boss)
            {
                int seconds = Mathf.Max(0, (int)Math.Ceiling(b.reviveAt - serverTime));
                bool countdownChanged = view.shownRespawnSecond != seconds;
                if (countdownChanged)
                {
                    view.shownRespawnSecond = seconds;
                    view.realmLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";
                }
                ShowRespawnOutline(view, order + 10, countdownChanged);
            }
            else if (view.shownRespawnSecond >= 0)
            {
                view.shownRespawnSecond = -1;
                view.realmLabel.text = view.title;
                if (view.respawnOutlineRoot) view.respawnOutlineRoot.SetActive(false);
            }
            if (view.fire)
            {
                view.fire.enabled = !dead && b.generation == view.fireGeneration && serverTime < view.fireUntil;
                if (view.fire.enabled)
                {
                    view.fire.sortingOrder = order + 3;
                    view.fire.sharedMaterial.SetFloat("_FlipX", view.body.flipX ? 1 : 0);
                }
            }
            view.track.sortingOrder = order + 9;
            view.fill.sortingOrder = order + 10;
            float ratio = b.maxHp > 0 ? Mathf.Clamp01(b.hp / b.maxHp) : 0;
            float top = height * .5f + .45f;
            view.realmRenderer.sortingOrder = order + 11;
            view.realmLabel.transform.localPosition = Vector3.up * (top + .2f);
            view.track.transform.localPosition = new Vector3(0, top, 0);
            view.track.transform.localScale = new Vector3(1.7f, .06f, 1);
            view.fill.transform.localPosition = new Vector3(-.85f * (1 - ratio), top, 0);
            view.fill.transform.localScale = new Vector3(1.7f * ratio, .06f, 1);
        }
        UpdateAttackPreview();
    }

    private void UpdateAttackPreview()
    {
        int action = controls && controls.isActiveAndEnabled ? controls.PreviewAction : -1;
        bool selfBuff = action == 1 && (playerSect == "dankhe" || playerSect == "huyetkhe");
        if (action < 0 || !player || !player.TryGetGround(out var ground))
        {
            if (rangeRing) rangeRing.enabled = false;
            if (targetRing) targetRing.enabled = false;
            return;
        }

        if (!rangeRing)
        {
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return;
            previewMaterial = new Material(shader);
            rangeRing = CreatePreviewRing("Tầm chiêu", 64, .048f, new Color(.4f, 1f, .85f, .8f));
            targetRing = CreatePreviewRing("Mục tiêu", 32, .08f, new Color(1f, .45f, .21f, 1f));
        }

        float radius = selfBuff ? .85f : MobileExpeditionControls.RangeFor(playerSect, action);
        Vector2 previewCenter = player.Body
            ? (Vector2)transform.InverseTransformPoint(player.Body.bounds.center)
            : ExpeditionTerrain.Project(ground);
        DrawPreviewRing(rangeRing, previewCenter, radius);
        View target = null;
        PeerView rival = null;
        string rivalId = null;
        float nearest = radius * radius;
        if (!selfBuff)
            foreach (var pair in peers)
            {
                var peer = pair.Value;
                if (!peer.targetable || peer.sect == playerSect) continue;
                float distance = (peer.ground - ground).sqrMagnitude;
                if (distance > nearest || (distance == nearest && string.CompareOrdinal(pair.Key, rivalId) > 0 && rival != null))
                    continue;
                rival = peer;
                rivalId = pair.Key;
                nearest = distance;
            }
        if (rival != null)
        {
            DrawPreviewRing(targetRing, rival.body.transform.parent.localPosition, .85f);
            return;
        }
        if (!selfBuff)
            foreach (var view in views.Values)
            {
                var beast = view.state;
                if (beast.hp <= 0) continue;
                float distance = (new Vector2(beast.x, beast.y) - ground).sqrMagnitude;
                if (distance > nearest || (distance == nearest && target != null && beast.id > target.state.id))
                    continue;
                target = view;
                nearest = distance;
            }

        targetRing.enabled = target != null;
        if (target != null) DrawPreviewRing(targetRing, target.root.localPosition, .85f);
    }

    private LineRenderer CreatePreviewRing(string label, int segments, float width, Color color)
    {
        var ring = new GameObject(label, typeof(LineRenderer)).GetComponent<LineRenderer>();
        ring.transform.SetParent(transform, false);
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.sharedMaterial = previewMaterial;
        ring.positionCount = segments;
        ring.sortingOrder = 16000;
        ring.widthMultiplier = width;
        ring.startColor = ring.endColor = color;
        return ring;
    }

    private static void DrawPreviewRing(LineRenderer ring, Vector3 center, float radius)
    {
        ring.enabled = true;
        ring.transform.localPosition = center;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * (2f * Mathf.PI / ring.positionCount);
            ring.SetPosition(i, ExpeditionTerrain.Project(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius));
        }
    }

    private void UpdateBuffArrows(ref LineRenderer[] arrows, Transform actor, string sect, double expires, double now)
    {
        if (now >= expires || expires <= 0)
        {
            if (arrows != null)
                foreach (var arrow in arrows) arrow.enabled = false;
            return;
        }
        if (!buffArrowMaterial)
        {
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return;
            buffArrowMaterial = new Material(shader);
        }
        if (arrows == null)
        {
            arrows = new LineRenderer[4];
            for (int i = 0; i < arrows.Length; i++)
            {
                var arrow = new GameObject("Mũi tên buff", typeof(LineRenderer)).GetComponent<LineRenderer>();
                arrow.transform.SetParent(actor, false);
                arrow.useWorldSpace = false;
                arrow.sharedMaterial = buffArrowMaterial;
                arrow.positionCount = 3;
                arrow.widthMultiplier = .065f;
                arrow.numCornerVertices = 3;
                arrow.numCapVertices = 3;
                arrow.SetPosition(0, new Vector3(-.14f, 0, 0));
                arrow.SetPosition(1, new Vector3(0, .16f, 0));
                arrow.SetPosition(2, new Vector3(.14f, 0, 0));
                arrows[i] = arrow;
            }
        }
        float age = Mathf.Max(0, 6f - (float)(expires - now));
        int order = ExpeditionTerrain.DepthOrder(actor.position.y) + 8;
        Color tint = sect == "huyetkhe" ? new Color(1, .24f, .3f)
            : sect == "dankhe" ? new Color(.32f, 1, .64f) : new Color(.35f, .8f, 1);
        for (int i = 0; i < arrows.Length; i++)
        {
            var arrow = arrows[i];
            float progress = Mathf.Repeat(age / 1.05f + i * .25f, 1);
            float side = i % 2 == 0 ? -1f : 1f;
            arrow.enabled = true;
            arrow.sortingOrder = order;
            arrow.transform.localPosition = new Vector3(side * (.48f + .12f * (i / 2) + .17f * progress),
                .25f + 1.45f * progress, 0);
            tint.a = Mathf.Clamp01(progress * 9) * (1 - Mathf.SmoothStep(0, 1, progress));
            arrow.startColor = arrow.endColor = tint;
        }
    }

    private void UpdateDemon(ref SpriteRenderer aura, Transform actor, int realm, double activatedAt, double serverTime)
    {
        if (activatedAt <= 0 || serverTime >= activatedAt + 6 || !demonArt)
        {
            if (aura) aura.enabled = false;
            return;
        }
        if (!aura) aura = ExpeditionPlayerVisual.CreateDemon(actor, demonArt);
        aura.enabled = true;
        ExpeditionPlayerVisual.AnimateDemon(aura, realm, (float)(serverTime - activatedAt),
            ExpeditionTerrain.DepthOrder(actor.position.y));
    }

    private Sprite LoadBeastSprite(string species)
    {
        if (species != null && species.StartsWith("sea-", StringComparison.Ordinal))
            return GameResources.Load<Sprite>("Mobile/Expedition/LongCung/" + species);
        (string atlas, Rect rect) = species switch
        {
            "doc-giap-hat" => ("ManHoangA", new Rect(25, 584, 451, 370)),
            "hac-lan-mang" => ("ManHoangA", new Rect(531, 608, 478, 241)),
            "han-bang-hung" => ("ManHoangA", new Rect(1055, 587, 451, 337)),
            "huyet-giap-lang" => ("ManHoangA", new Rect(40, 102, 445, 316)),
            "liet-diem-su" => ("ManHoangA", new Rect(537, 99, 472, 367)),
            "loi-van-ho" => ("ManHoangB", new Rect(40, 560, 454, 436)),
            "quy-dien-vien" => ("ManHoangB", new Rect(540, 563, 448, 412)),
            "thiet-giap-ngac" => ("ManHoangB", new Rect(1034, 575, 478, 361)),
            "u-minh-bao" => ("ManHoangB", new Rect(28, 87, 472, 307)),
            "xich-nha-tru" => ("ManHoangB", new Rect(525, 66, 478, 367)),
            "lac-tran-wolf" => ("LacTran", new Rect(49, 584, 433, 376)),
            "lac-tran-scorpion" => ("LacTran", new Rect(540, 581, 442, 379)),
            "lac-tran-guard" => ("LacTran", new Rect(1082, 596, 385, 337)),
            "lac-tran-toad" => ("LacTran", new Rect(58, 96, 418, 295)),
            "lac-tran-boss" => ("LacTran", new Rect(531, 69, 472, 418)),
            _ => default,
        };
        if (atlas == null) return GameResources.Load<Sprite>("Mobile/Expedition/Beasts/" + species);
        var sheet = GameResources.Load<Texture2D>("Mobile/Expedition/Map/BeastArt/" + atlas);
        if (!sheet) return GameResources.Load<Sprite>("Mobile/Expedition/Beasts/" + species);
        rect = new Rect(rect.x * sheet.width / 1536, rect.y * sheet.height / 1024,
            rect.width * sheet.width / 1536, rect.height * sheet.height / 1024);
        var sprite = Sprite.Create(sheet, rect, new Vector2(.5f,.04f), 100, 0, SpriteMeshType.FullRect);
        sprite.name = species;
        ownedBeastSprites.Add(sprite);
        return sprite;
    }

    private void OnDestroy()
    {
        foreach (var sprite in ownedBeastSprites) if (sprite) Destroy(sprite);
        realtimeLifetime.Cancel();
        if (huntCircleMaterial) Destroy(huntCircleMaterial);
        realtimeLifetime.Dispose();
        if (controls) controls.AttackRequested -= RequestAttack;
        if (previewMaterial) Destroy(previewMaterial);
        if (buffArrowMaterial) Destroy(buffArrowMaterial);
        if (sparkSprite) Destroy(sparkSprite);
        if (sparkTexture) Destroy(sparkTexture);
        if (pixel) Destroy(pixel);
        foreach (var fire in peerFires)
        {
            Destroy(fire.material);
            if (fire.renderer) Destroy(fire.renderer.gameObject);
        }
        foreach (var renderer in idleFire) if (renderer) Destroy(renderer.sharedMaterial);
        if (fireMesh) Destroy(fireMesh);
        foreach (var view in views.Values) if (view.fire) Destroy(view.fire.sharedMaterial);
        foreach (var sprite in fxSprites.Values) if (sprite) Destroy(sprite);
    }
}

internal static class SpiritSkillPose
{
    private static int Frame(float phase) => Mathf.RoundToInt(31 * Mathf.Clamp01(phase));

    public static int ThornFrame(float age, float contact) => Frame(age < contact
        ? .57f * Mathf.InverseLerp(0, contact, age)
        : Mathf.Lerp(.57f, 1, Mathf.InverseLerp(contact, contact + .34f, age)));

    public static int ElephantFrame(float age, float launch) => Frame(age < launch
        ? .67f * Mathf.InverseLerp(0, launch, age)
        : Mathf.Lerp(.67f, 1, Mathf.InverseLerp(launch, launch + .32f, age)));

    public static int WaveFrame(float age) => Mathf.FloorToInt(Mathf.Max(0, age) * 30f) % 32;

    public static Rect UV(int frame) => new Rect((frame % 8) / 8f, (3 - frame / 8) / 4f, 1f/8, 1f/4);

    public static float Tilt(float age, float launch)
    {
        float gather = Mathf.SmoothStep(0, 1, age / Mathf.Max(.01f, launch));
        float release = Mathf.SmoothStep(0, 1, (age - launch) / .24f);
        return 7f * gather - 11f * release;
    }

    public static Vector3 Elephant(float age, float launch)
    {
        float gather = Mathf.SmoothStep(0, 1, age / Mathf.Max(.01f, launch));
        float release = Mathf.SmoothStep(0, 1, (age - launch) / .24f);
        return new Vector3(.83f + .14f * gather + .10f * release, .77f + .26f * gather - .06f * release, 1);
    }

    public static Vector3 Wave(float travel)
    {
        float crest = Mathf.Sin(Mathf.Clamp01(travel) * Mathf.PI);
        return new Vector3(.82f + .36f * travel, .68f + .48f * crest, 1);
    }
}
