using System;
using System.IO;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class CultivationChat : MonoBehaviour
{
    [SerializeField] private string endpoint = "ws://127.0.0.1:21213/";
    public event Action<string, string, string> CommentReceived;
    public event Action<CultivationGift> GiftReceived;
    public event Action<string, string> GiftSenderSeen;
    public event Action<string, string> FollowReceived;
    public event Action<string, long> LikesReceived;
    public bool Connected { get; private set; }
    private CancellationTokenSource session;

    [Serializable] private sealed class Envelope { public string @event; public EventData data; }
    [Serializable] private sealed class UserData
    {
        public string profilePictureUrl;
        public string avatarUrl;
        public string uniqueId;
        public string displayId;
        public string nickname;
    }
    [Serializable] private sealed class CommonData { public string msgId; public string roomId; }
    [Serializable] private sealed class GiftMetadata
    {
        public string name;
        public string id;
        public long diamondCount;
        public long diamond_count;
        public int type;
        public int gift_type;
    }
    [Serializable] private sealed class EventData
    {
        public string displayId;
        public string profilePictureUrl;
        public string avatarUrl;
        public string uniqueId;
        public string nickname;
        public string comment;
        public string msgId;
        public string groupId;
        public string roomId;
        public string giftId;
        public string giftName;
        public long diamondCount;
        public long repeatCount;
        public long likeCount;
        public int giftType;
        public int repeatEnd;
        public UserData user;
        public CommonData common;
        public GiftMetadata gift;
        public GiftMetadata giftDetails;
        public GiftMetadata extendedGiftInfo;
    }

    private void OnEnable()
    {
        session = new CancellationTokenSource();
        _ = Listen(session);
    }

    private void OnDisable()
    {
        session?.Cancel();
        Connected = false;
    }

    public void Receive(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        Envelope incoming;
        try { incoming = JsonUtility.FromJson<Envelope>(NormalizePayload(json)); }
        catch (ArgumentException) { return; }
        EventData data = incoming?.data;
        if (data == null) return;
        if (incoming.@event == "like")
        {
            if (data.likeCount > 0) LikesReceived?.Invoke(FirstText(data.uniqueId, data.displayId, data.user?.uniqueId, data.user?.displayId)?.Trim(), data.likeCount);
            return;
        }
        string id = FirstText(data.uniqueId, data.displayId, data.user?.uniqueId, data.user?.displayId);
        if (string.IsNullOrWhiteSpace(id)) return;
        id = id.Trim();
        string avatar = FirstText(data.profilePictureUrl, data.avatarUrl,
            data.user?.profilePictureUrl, data.user?.avatarUrl);
        if (Uri.TryCreate(avatar, UriKind.Absolute, out Uri image) && image.Scheme == Uri.UriSchemeHttps)
            PlayerPrefs.SetString("TikTokAvatar:" + id.ToLowerInvariant(), avatar);
        string name = FirstText(data.nickname, data.user?.nickname, id);
        if (incoming.@event == "chat" && !string.IsNullOrWhiteSpace(data.comment))
            CommentReceived?.Invoke(id, name, data.comment.Trim());
        else if (incoming.@event == "follow")
            FollowReceived?.Invoke(id, name);
        else if (incoming.@event == "gift")
        {
            ReceiveGift(data, id, name, json);
            GiftSenderSeen?.Invoke(id, name);
        }
    }

    public void Simulate(string id, string name)
    {
        Receive(JsonUtility.ToJson(new Envelope {
            @event = "chat", data = new EventData { uniqueId = id, nickname = name, comment = "nhapmon" }
        }));
    }

    public void SimulateGift(string id, string name, long totalCoins)
    {
        Receive(JsonUtility.ToJson(new Envelope {
            @event = "gift",
            data = new EventData {
                uniqueId = id, nickname = name, diamondCount = 1, repeatCount = totalCoins,
                repeatEnd = 1, giftType = 1, giftId = "simulated_gift",
                groupId = Guid.NewGuid().ToString("N")
            }
        }));
    }

    private void ReceiveGift(EventData data, string id, string name, string json)
    {
        bool streak = data.giftType == 1 || data.gift?.type == 1 ||
            data.gift?.gift_type == 1 || data.giftDetails?.type == 1;
        if (streak && data.repeatEnd != 1) return;
        long price = data.diamondCount;
        if (price <= 0) price = MetadataPrice(data.gift);
        if (price <= 0) price = MetadataPrice(data.giftDetails);
        if (price <= 0) price = MetadataPrice(data.extendedGiftInfo);
        long count = data.repeatCount == 0 ? 1 : data.repeatCount;
        if (price <= 0 || count < 1 || count > long.MaxValue / price)
        {
            Debug.LogWarning("Không đọc được giá hoặc số lượng quà TikFinity.");
            return;
        }

        string room = FirstText(data.roomId, data.common?.roomId) ?? "";
        string gift = FirstText(data.giftId, data.gift?.id) ?? "";
        string receipt;
        if (!string.IsNullOrEmpty(data.groupId) && data.groupId != "0")
            receipt = "combo:" + room + ":" + id + ":" + gift + ":" + data.groupId;
        else
        {
            string message = FirstText(data.msgId, data.common?.msgId);
            receipt = !string.IsNullOrEmpty(message) && message != "0"
                ? "gift:" + room + ":" + id + ":" + message
                : "payload:" + Hash(json);
        }
        string giftName = FirstText(data.giftName, data.gift?.name, data.giftDetails?.name,
            data.extendedGiftInfo?.name) ?? "";
        bool rose = gift == "5655" || string.Equals(giftName, "Rose", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(giftName, "Hoa hồng", StringComparison.OrdinalIgnoreCase);
        GiftReceived?.Invoke(new CultivationGift {
            userId = id, displayName = name, totalCoins = price * count, receiptId = receipt,
            receivedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            roseCount = rose ? count : 0
        });
    }

    private static long MetadataPrice(GiftMetadata gift)
    {
        return gift == null ? 0 : gift.diamondCount > 0 ? gift.diamondCount : gift.diamond_count;
    }

    private static string FirstText(params string[] values)
    {
        foreach (string value in values)
            if (!string.IsNullOrWhiteSpace(value)) return value;
        return null;
    }

    private static string Hash(string text)
    {
        using var hash = SHA256.Create();
        return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(text)));
    }

    private static string NormalizePayload(string json)
    {
        // TikFinity versions expose boolean or numeric streak flags and numeric or string IDs.
        json = Regex.Replace(json, @"(""repeatEnd""\s*:\s*)(true|false)(?=\s*[,}])",
            match => match.Groups[1].Value + (match.Groups[2].Value == "true" ? "1" : "0"));
        return Regex.Replace(json,
            @"(""(?:msgId|groupId|roomId|giftId|id)""\s*:\s*)([0-9]+)(?=\s*[,}])",
            match => match.Groups[1].Value + "\"" + match.Groups[2].Value + "\"");
    }

    private async Task Listen(CancellationTokenSource source)
    {
        CancellationToken token = source.Token;
        try
        {
            var uri = new Uri(endpoint);
            byte[] buffer = new byte[8192];
            using var message = new MemoryStream();
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using var socket = new ClientWebSocket();
                    await socket.ConnectAsync(uri, token);
                    token.ThrowIfCancellationRequested();
                    Connected = true;
                    while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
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
                            if (message.Length + part.Count > 262144)
                                throw new IOException("Chat event is too large.");
                            message.Write(buffer, 0, part.Count);
                        } while (!part.EndOfMessage);
                        if (part.MessageType == WebSocketMessageType.Text)
                            Receive(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
                    }
                }
                catch (Exception error) when (error is WebSocketException || error is IOException) { }
                finally { if (session == source) Connected = false; }
                await Task.Delay(2000, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) { Debug.LogException(error, this); }
        finally
        {
            if (session == source) session = null;
            source.Dispose();
        }
    }
}
