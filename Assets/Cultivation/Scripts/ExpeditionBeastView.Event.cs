using System;
using Cultivation.Expedition;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ExpeditionBeastView
{
    [Serializable] private sealed class HuntState
    {
        public string phase, winner;
        public bool spectator;
        public int rank, respawns;
        public long points;
        public float centerX, centerY, radius;
        public double nextBoAt;
        public HuntRank[] leaders;
    }

    [Serializable] private sealed class HuntRank
    {
        public string name, sect, peerId;
        public long points;
        public int kills;
        public bool eliminated;
    }

    private HuntState huntState;
    private RectTransform huntBanner, huntBoardToggle, huntBoard;
    private Text huntStatus;
    private readonly Text[] huntRows = new Text[10];
    private readonly Button[] huntRowButtons = new Button[10];
    private string spectatedPeer;
    private bool wasSpectatingHunt;
    private bool IsHuntSpectator => huntState?.spectator == true
        && (huntState.phase == "prepare" || huntState.phase == "running");
    private LineRenderer huntCircle;
    private Material huntCircleMaterial;
    private float displayedRadius;
    private Vector2 displayedCenter;

    private void ApplyHuntHud(AssemblyCircle assembly)
    {
        if (huntState == null)
        {
            if (huntBanner) huntBanner.gameObject.SetActive(false);
            if (huntBoardToggle) huntBoardToggle.gameObject.SetActive(false);
            if (huntBoard) huntBoard.gameObject.SetActive(false);
            UpdateHuntCircle(assembly != null,assembly);
            if (player) player.SpectatorTarget = null;
            spectatedPeer = null;
            wasSpectatingHunt = false;
            return;
        }
        if (!controls) return;
        if (!huntBanner) BuildHuntHud();
        bool preparing = huntState.phase == "prepare";
        bool running = huntState.phase == "running";
        bool finished = huntState.phase == "finished";
        bool spectating = IsHuntSpectator;
        huntBoardToggle.gameObject.SetActive(running || finished || spectating);
        huntBanner.gameObject.SetActive(preparing && !spectating);
        if (spectating && !wasSpectatingHunt)
        {
            huntBoard.SetAsLastSibling();
            huntBoard.gameObject.SetActive(true);
        }
        wasSpectatingHunt = spectating;
        if (!running && !finished && !spectating) huntBoard.gameObject.SetActive(false);
        string clock = "";
        if (running && huntState.nextBoAt > 0)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(huntState.nextBoAt - lastSnapshot)));
            clock = $" · Bo {seconds / 60:00}:{seconds % 60:00}";
        }
        huntStatus.text = finished
            ? (string.IsNullOrEmpty(huntState.winner) ? "BXH · Đã kết thúc" : "BXH · Thắng " + HuntSect(huntState.winner))
            : "BXH · " + (huntState.spectator ? "Đang xem" : $"Hạng {huntState.rank} · {huntState.points:N0} điểm · Hồi sinh {huntState.respawns}") + clock;
        if (huntBoard.gameObject.activeSelf) RefreshHuntRows(spectating);
        if (spectating && player)
        {
            var target = SpectatorActor(spectatedPeer);
            if (!target)
            {
                spectatedPeer = null;
                foreach (var pair in peers)
                {
                    target = SpectatorActor(pair.Key);
                    if (!target) continue;
                    spectatedPeer = pair.Key;
                    break;
                }
            }
            player.SpectatorTarget = target;
        }
        else if (player)
        {
            player.SpectatorTarget = null;
            spectatedPeer = null;
        }
        UpdateHuntCircle(running || preparing);
    }

    private void RefreshHuntRows(bool spectating)
    {
        for (int i = 0; i < huntRows.Length; i++)
        {
            var row = i < (huntState.leaders?.Length ?? 0) ? huntState.leaders[i] : null;
            huntRowButtons[i].interactable = spectating && row != null && !row.eliminated
                && SpectatorActor(row.peerId) != null;
            huntRows[i].text = row == null ? "" : $"{i + 1:00}   {row.name}   ·   {row.points:N0} điểm   ·   {row.kills} hạ";
            huntRows[i].color = row == null || row.eliminated ? new Color(.55f, .6f, .62f)
                : row.sect == "huyetkhe" ? new Color(1, .48f, .48f)
                : row.sect == "dankhe" ? new Color(.45f, 1, .68f) : new Color(.5f, .83f, 1);
        }
    }

    private Transform SpectatorActor(string peerId)
    {
        if (string.IsNullOrEmpty(peerId) || !peers.TryGetValue(peerId, out var peer)
            || peer.profile == null || peer.profile.hp <= 0 || !peer.body)
            return null;
        return peer.body.transform.parent;
    }

    private void BuildHuntHud()
    {
        huntBanner = HuntBox(controls.transform, "Yêu Thú Bạo Động", new Vector2(.5f, 1),
            new Vector2(0, -146), new Vector2(252, 52), new Color(.07f, .15f, .16f, .95f));
        huntBanner.GetComponent<Image>().raycastTarget = false;
        HuntText(huntBanner, "Tập kết", Vector2.zero, new Vector2(246, 50), 14).text =
            "YÊU THÚ BẠO ĐỘNG\nĐang tập kết";
        huntBoardToggle = HuntBox(controls.transform, "Mở bảng xếp hạng", new Vector2(.5f, 1),
            new Vector2(0, -146), new Vector2(252, 32), new Color(.07f, .15f, .16f, .95f));
        var bannerButton = huntBoardToggle.gameObject.AddComponent<Button>();
        bannerButton.targetGraphic = huntBoardToggle.GetComponent<Image>();
        bannerButton.onClick.AddListener(() =>
        {
            huntBoard.SetAsLastSibling();
            huntBoard.gameObject.SetActive(!huntBoard.gameObject.activeSelf);
            if (huntBoard.gameObject.activeSelf && huntState != null) RefreshHuntRows(IsHuntSpectator);
        });
        huntStatus = HuntText(huntBoardToggle, "Trạng thái", Vector2.zero, new Vector2(246, 30), 13);
        huntBoard = HuntBox(controls.transform, "BXH Yêu Thú Bạo Động", Vector2.one * .5f,
            Vector2.zero, new Vector2(360, 400), new Color(.05f, .11f, .13f, .98f));
        var title = HuntText(huntBoard, "Tiêu đề", new Vector2(0, 169), new Vector2(320, 33), 19);
        title.text = "BXH YÊU THÚ BẠO ĐỘNG";
        for (int i = 0; i < huntRows.Length; i++)
        {
            int rank = i;
            var box = HuntBox(huntBoard, "Hạng " + (i + 1), Vector2.one * .5f,
                new Vector2(0, 133 - i * 29), new Vector2(326, 26),
                i % 2 == 0 ? new Color(.13f, .24f, .25f) : new Color(.08f, .17f, .18f));
            var button = box.gameObject.AddComponent<Button>();
            huntRowButtons[i] = button;
            button.targetGraphic = box.GetComponent<Image>();
            button.onClick.AddListener(() =>
            {
                if (!wasSpectatingHunt || !player || rank >= (huntState?.leaders?.Length ?? 0)) return;
                var row = huntState.leaders[rank];
                if (row == null || row.eliminated) return;
                var actor = SpectatorActor(row.peerId);
                if (!actor) return;
                spectatedPeer = row.peerId;
                player.SpectatorTarget = actor;
                huntBoard.gameObject.SetActive(false);
            });
            huntRows[i] = HuntText(box, "Tu sĩ", Vector2.zero, new Vector2(310, 26), 13);
            huntRows[i].alignment = TextAnchor.MiddleLeft;
        }
        var close = HuntBox(huntBoard, "Đóng BXH", Vector2.one * .5f,
            new Vector2(0, -169), new Vector2(110, 30), new Color(.14f, .28f, .29f));
        var closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = close.GetComponent<Image>();
        closeButton.onClick.AddListener(() => huntBoard.gameObject.SetActive(false));
        HuntText(close, "Đóng", Vector2.zero, new Vector2(100, 28), 14).text = "Đóng";
        huntBoard.gameObject.SetActive(false);
    }

    private void UpdateHuntCircle(bool visible, AssemblyCircle assembly = null)
    {
        if (!visible)
        {
            if (huntCircle) huntCircle.enabled = false;
            return;
        }
        if (!huntCircle)
        {
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return;
            huntCircleMaterial = new Material(shader);
            huntCircle = new GameObject("Vòng bo Yêu Thú Bạo Động", typeof(LineRenderer)).GetComponent<LineRenderer>();
            huntCircle.transform.SetParent(transform, false);
            huntCircle.useWorldSpace = false;
            huntCircle.loop = true;
            huntCircle.positionCount = 192;
            huntCircle.widthMultiplier = .22f;
            huntCircle.sortingOrder = 11000;
            huntCircle.sharedMaterial = huntCircleMaterial;
            huntCircle.startColor = huntCircle.endColor = new Color(1f, .62f, .28f, .85f);
        }
        huntCircle.enabled = true;
        float radius = assembly != null ? assembly.radius : huntState.phase == "prepare" ? MobileExpeditionControls.PreparationRadius : huntState.radius;
        var center = assembly != null ? new Vector2(assembly.x,assembly.y) : new Vector2(huntState.centerX,huntState.centerY);
        if (radius == displayedRadius && center == displayedCenter) return;
        displayedRadius = radius;
        displayedCenter = center;
        for (int i = 0; i < huntCircle.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2 / huntCircle.positionCount;
            huntCircle.SetPosition(i, ExpeditionTerrain.Project(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius));
        }
    }

    private static RectTransform HuntBox(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = anchor;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        image.color = color;
        return image.rectTransform;
    }

    private static Text HuntText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(MobileSharpText)).GetComponent<MobileSharpText>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        label.font = GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold")
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1, .87f, .62f);
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        return label;
    }

    private static string HuntSect(string sect) => sect == "huyetkhe" ? "Huyết Khê"
        : sect == "dankhe" ? "Đan Khê" : "Linh Khê";
}
