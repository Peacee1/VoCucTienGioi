using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public sealed class LiveParty : MonoBehaviour
{
    [SerializeField] private string endpoint = "ws://127.0.0.1:21213/";
    private static readonly string[][] AvatarNames = {
        new[] { "Nam-01-Streetwear", "Nam-02-Toi-gian", "Nam-03-Sporty" },
        new[] { "Nu-01-Denim", "Nu-02-Smart-casual", "Nu-03-Sporty" }
    };
    private static readonly string[] Surnames = { "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Võ" };
    private static readonly string[] Names = { "Minh Anh", "Khánh An", "Gia Hân", "Minh Khang", "Gia Bảo", "Hải Anh", "Tuệ An", "Thanh Bình" };
    [Serializable] private sealed class LiveEvent { public string @event; public Chat data; }
    [Serializable] private sealed class Chat { public string uniqueId; public string nickname; public string comment; }
    private sealed class Guest
    {
        public int Gender;
        public int Side;
        public Transform Root;
        public SpriteRenderer Renderer;
        public Text Label;
        public Vector2 Target;
        public float NextMove;
        public float BaseScale;
        public float IdlePhase;
        public float IdleSpeed;
        public float IdleSway;
        public Sprite[] IdleFrames;
    }
    private readonly Dictionary<string, Guest> guests = new Dictionary<string, Guest>(StringComparer.OrdinalIgnoreCase);
    private readonly Sprite[,] avatars = new Sprite[2, 3];
    private readonly Sprite[][][] idleClips = { new Sprite[3][], new Sprite[3][] };
    private CancellationTokenSource lifetime;
    private Camera partyCamera;
    private Canvas canvas;
    private Font font;
    private Guest matchMale;
    private Guest matchFemale;
    private int demoIndex;
    private bool connected;

    private void Awake()
    {
        partyCamera = Camera.main;
        if (partyCamera == null) partyCamera = new GameObject("Main Camera").AddComponent<Camera>();
        partyCamera.orthographic = true;
        partyCamera.orthographicSize = 8;
        partyCamera.transform.position = new Vector3(0, 0, -10);
        partyCamera.clearFlags = CameraClearFlags.SolidColor;
        partyCamera.backgroundColor = new Color32(26, 19, 43, 255);
        for (int gender = 0; gender < 2; gender++)
            for (int i = 0; i < 3; i++)
            {
                avatars[gender, i] = Resources.Load<Sprite>("PartyAvatars/" + AvatarNames[gender][i]);
                idleClips[gender][i] = LoadIdleFrames(AvatarNames[gender][i]);
            }
        BuildInterface();
        BuildStage();
    }

    private static Sprite[] LoadIdleFrames(string avatarName)
    {
        Texture2D sheet = Resources.Load<Texture2D>("PartyIdle/" + avatarName + "-Idle");
        if (sheet == null) return null;
        const int columns = 4;
        const int rows = 2;
        if (sheet.width < columns || sheet.height < rows)
        {
            Debug.LogError("Idle sheet must use an equal 4 by 2 grid: " + avatarName);
            return null;
        }

        int width = sheet.width / columns;
        int height = sheet.height / rows;
        var frames = new Sprite[columns * rows];
        for (int frame = 0; frame < frames.Length; frame++)
        {
            int x = Mathf.RoundToInt((float)(frame % columns) * sheet.width / columns);
            int y = Mathf.RoundToInt((float)(rows - 1 - frame / columns) * sheet.height / rows);
            var rect = new Rect(x, y, width, height);
            frames[frame] = Sprite.Create(sheet, rect, new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect);
            frames[frame].name = avatarName + "_Idle_" + frame;
        }
        return frames;
    }

    private void OnEnable()
    {
        lifetime = new CancellationTokenSource();
        _ = Listen(lifetime);
    }

    private void OnDisable() { lifetime?.Cancel(); }

    private async Task Listen(CancellationTokenSource session)
    {
        CancellationToken token = session.Token;
        try
        {
            var uri = new Uri(endpoint);
            var buffer = new byte[8192];
            using var message = new MemoryStream();
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using var socket = new ClientWebSocket();
                    await socket.ConnectAsync(uri, token);
                    connected = true;
                    while (socket.State == WebSocketState.Open)
                    {
                        message.SetLength(0);
                        WebSocketReceiveResult part;
                        do
                        {
                            part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                            token.ThrowIfCancellationRequested();
                            if (part.MessageType == WebSocketMessageType.Close)
                            {
                                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token);
                                break;
                            }
                            if (message.Length + part.Count > 262144) throw new IOException("Event too large.");
                            message.Write(buffer, 0, part.Count);
                        } while (!part.EndOfMessage);
                        if (part.MessageType == WebSocketMessageType.Text)
                            AcceptEvent(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
                    }
                }
                catch (Exception error) when (error is WebSocketException || error is IOException) { }
                finally { if (lifetime == session) connected = false; }
                await Task.Delay(2000, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) { Debug.LogException(error, this); }
        finally { session.Dispose(); }
    }

    private void AcceptEvent(string json)
    {
        LiveEvent incoming;
        try { incoming = JsonUtility.FromJson<LiveEvent>(json); }
        catch (ArgumentException) { return; }
        Chat chat = incoming?.data;
        if (incoming?.@event != "chat" || chat == null ||
            string.IsNullOrWhiteSpace(chat.uniqueId) || string.IsNullOrWhiteSpace(chat.comment)) return;
        AddOrChange("live:" + chat.uniqueId.Trim(),
            string.IsNullOrWhiteSpace(chat.nickname) ? chat.uniqueId : chat.nickname,
            string.Equals(chat.comment.Trim(), "gt", StringComparison.OrdinalIgnoreCase));
    }

    private void AddDemo()
    {
        string name = Surnames[UnityEngine.Random.Range(0, Surnames.Length)] + " " +
            Names[UnityEngine.Random.Range(0, Names.Length)];
        var simulatedComment = new LiveEvent
        {
            @event = "chat",
            data = new Chat
            {
                uniqueId = "simulated_guest_" + ++demoIndex,
                nickname = name,
                comment = "Xin chào, cho mình vào tiệc!"
            }
        };
        AcceptEvent(JsonUtility.ToJson(simulatedComment));
    }

    private void AddOrChange(string id, string name, bool swap)
    {
        bool joined = !guests.TryGetValue(id, out Guest guest);
        if (joined)
        {
            var actor = new GameObject("Guest " + id);
            actor.transform.SetParent(transform, false);
            var visual = new GameObject("Avatar Idle");
            visual.transform.SetParent(actor.transform, false);
            guest = new Guest {
                Gender = UnityEngine.Random.Range(0, 2),
                Side = UnityEngine.Random.Range(0, 4),
                Root = actor.transform,
                Renderer = visual.AddComponent<SpriteRenderer>(),
                IdlePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                Label = MakeText("Guest name", "", 19, Vector2.zero, new Vector2(190, 42))
            };
            guest.Renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            guest.Target = PerimeterPoint(guest.Side);
            actor.transform.position = guest.Target;
            guests.Add(id, guest);
        }
        if (swap)
        {
            if (guest == matchMale || guest == matchFemale) ReleasePair();
            guest.Gender = 1 - guest.Gender;
        }
        if (joined || swap)
        {
            int avatarIndex = UnityEngine.Random.Range(0, 3);
            guest.IdleFrames = idleClips[guest.Gender][avatarIndex];
            Sprite sprite = guest.IdleFrames != null
                ? guest.IdleFrames[0] : avatars[guest.Gender, avatarIndex];
            guest.Renderer.sprite = sprite;
            guest.IdleSpeed = 1.5f + avatarIndex * .22f + guest.Gender * .12f;
            guest.IdleSway = .012f + avatarIndex * .004f;
            if (sprite != null)
            {
                guest.BaseScale = 2.475f / sprite.bounds.size.y;
                guest.Renderer.transform.localScale = Vector3.one * guest.BaseScale;
            }
        }
        guest.Label.text = name.Replace('\n', ' ').Replace('\r', ' ').Trim();
        guest.NextMove = Time.time + UnityEngine.Random.Range(3f, 7f);
    }

    private Vector2 PerimeterPoint(int side)
    {
        // Leave the central stage clear. Guests gather along its four sides.
        float halfWidth = Mathf.Min(3.5f, partyCamera.orthographicSize * partyCamera.aspect - .7f);
        halfWidth = Mathf.Max(1.8f, halfWidth);

        if (side < 2)
            return new Vector2(side == 0 ? -halfWidth : halfWidth, UnityEngine.Random.Range(-4.5f, 2.8f));
        return new Vector2(UnityEngine.Random.Range(-halfWidth, halfWidth), side == 2 ? -4.7f : 3.1f);
    }

    private void ReleasePair()
    {
        if (matchMale != null) matchMale.Target = PerimeterPoint(matchMale.Side);
        if (matchFemale != null) matchFemale.Target = PerimeterPoint(matchFemale.Side);
        matchMale = null;
        matchFemale = null;
    }

    private void Match()
    {
        var males = new List<Guest>();
        var females = new List<Guest>();
        foreach (Guest guest in guests.Values)
            (guest.Gender == 0 ? males : females).Add(guest);
        if (males.Count == 0 || females.Count == 0)
        {
            return;
        }
        ReleasePair();
        matchMale = males[UnityEngine.Random.Range(0, males.Count)];
        matchFemale = females[UnityEngine.Random.Range(0, females.Count)];
        matchMale.Target = new Vector2(-.85f, -.25f);
        matchFemale.Target = new Vector2(.85f, -.25f);
    }

    private void Update()
    {
        if (canvas == null) return;
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
            AddDemo();
        foreach (Guest guest in guests.Values)
        {
            bool matched = guest == matchMale || guest == matchFemale;
            if (!matched && Time.time >= guest.NextMove)
            {
                guest.Target = PerimeterPoint(guest.Side);
                guest.NextMove = Time.time + UnityEngine.Random.Range(7f, 14f);
            }
            Transform actor = guest.Root;
            actor.position = Vector2.MoveTowards(actor.position, guest.Target, Time.deltaTime * .65f);
            AnimateIdle(guest);
            guest.Renderer.sortingOrder = Mathf.RoundToInt(-actor.position.y * 100);
            Vector3 head = guest.Renderer.bounds.center + Vector3.up * (guest.Renderer.bounds.extents.y + .12f);
            Vector3 viewport = partyCamera.WorldToViewportPoint(head);
            RectTransform label = guest.Label.rectTransform;
            label.anchorMin = label.anchorMax = new Vector2(viewport.x, viewport.y);
            label.pivot = new Vector2(.5f, 0);
            label.anchoredPosition = Vector2.zero;
        }
    }

    private void AnimateIdle(Guest guest)
    {
        if (guest.IdleFrames != null)
        {
            int frame = Mathf.FloorToInt((Time.time + guest.IdlePhase) * 4f) % guest.IdleFrames.Length;
            guest.Renderer.sprite = guest.IdleFrames[frame];
            guest.Renderer.transform.localPosition = Vector3.zero;
            guest.Renderer.transform.localScale = Vector3.one * guest.BaseScale;
            return;
        }
        Sprite sprite = guest.Renderer.sprite;
        if (sprite == null) return;

        float phase = Time.time * guest.IdleSpeed + guest.IdlePhase;
        float breath = Mathf.Sin(phase) * .004f;
        Transform visual = guest.Renderer.transform;
        visual.localScale = new Vector3(
            guest.BaseScale * (1f - breath * .4f),
            guest.BaseScale * (1f + breath),
            guest.BaseScale);

        // Offset the change in height so the bottom of the sprite stays planted.
        float footCorrection = -sprite.bounds.min.y * guest.BaseScale * breath;
        visual.localPosition = new Vector3(
            Mathf.Sin(phase * .65f) * guest.IdleSway, footCorrection, 0);
    }

    private void BuildInterface()
    {
        font = Font.CreateDynamicFontFromOSFont("Arial", 32);
        canvas = new GameObject("Party Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1280);
        scaler.matchWidthOrHeight = .5f;
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));

        MakeButton("Giả lập tham gia", new Vector2(-165, -508), AddDemo);
        MakeButton("Ghép đôi", new Vector2(165, -508), Match);
    }

    private Text MakeText(string objectName, string value, int size, Vector2 position, Vector2 dimensions)
    {
        var label = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(canvas.transform, false);
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.supportRichText = false;
        label.raycastTarget = false;
        label.text = value;
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = dimensions;
        return label;
    }

    private void MakeButton(string caption, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var button = new GameObject(caption, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        button.transform.SetParent(canvas.transform, false);
        var rect = button.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(300, 66);
        button.GetComponent<Image>().color = new Color32(118, 58, 152, 255);
        button.GetComponent<Button>().onClick.AddListener(action);
        Text label = MakeText(caption + " label", caption, 24, Vector2.zero, rect.sizeDelta);
        label.transform.SetParent(button.transform, false);
        label.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void BuildStage()
    {
        var texture = Texture2D.whiteTexture;
        var stage = new GameObject("Central matchmaking stage", typeof(SpriteRenderer));
        stage.transform.SetParent(transform, false);
        stage.transform.position = new Vector3(0, 0, 1);
        stage.transform.localScale = new Vector3(3.1f, 3.5f, 1);
        var renderer = stage.GetComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), texture.width);
        renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        renderer.color = new Color32(66, 35, 83, 255);
        renderer.sortingOrder = -10000;
    }
}
