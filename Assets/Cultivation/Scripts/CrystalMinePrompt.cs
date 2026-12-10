using System.Collections;
using UnityEngine.Networking;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class CrystalMinePrompt : MonoBehaviour
{
    const float Range = 6f;
    readonly List<(Vector2 position, bool purple)> ores = new();
    readonly List<TextMesh> ownerLabels = new();
    OreStatus[] statuses;
    float[] deadlines;
    ExpeditionPlayerVisual player;
    ExpeditionBeastView expedition;
    Button dig;
    MobileCompetitionPanel duel;
    Text caption;
    int nearby = -1;
    bool busy;
    float nextPoll;
    int lastLabelTick = -1;
    [System.Serializable] sealed class MineSnapshot { public OreStatus[] nodes; }
    internal const string StateUrl = "https://tutienonline.peacee1.io.vn/api/mobile/expedition/mines";
    static MineSnapshot prepared;
    static float preparedAt;

    internal static bool PrepareSnapshot(string json)
    {
        prepared = ReadSnapshot(json);
        preparedAt = Time.realtimeSinceStartup;
        return prepared != null && prepared.nodes != null && prepared.nodes.Length > 0;
    }

    static MineSnapshot ReadSnapshot(string json)
    {
        try { return JsonUtility.FromJson<MineSnapshot>(json); }
        catch (System.ArgumentException) { return null; }
    }

    [System.Serializable]
    sealed class OreStatus
    {
        public string owner, error;
        public float x, y;
        public bool mine, purple;
        public int remaining;
    }

    void Start()
    {
        CrystalMineTerrain terrain = null;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (!player) player = root.GetComponentInChildren<ExpeditionPlayerVisual>();
            if (!expedition) expedition = root.GetComponentInChildren<ExpeditionBeastView>();
            if (!terrain) terrain = root.GetComponentInChildren<CrystalMineTerrain>();
        }
        if (!terrain || !player) return;

        foreach (var renderer in terrain.transform.parent.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!renderer.sprite) continue;
            bool purple = renderer.sprite.name.StartsWith("Amethyst", System.StringComparison.Ordinal);
            if (!purple && !renderer.sprite.name.StartsWith("Jade", System.StringComparison.Ordinal)) continue;
            ores.Add((new Vector2(renderer.bounds.center.x, renderer.bounds.min.y), purple));
            var label = new GameObject("Chủ mỏ", typeof(TextMesh)).GetComponent<TextMesh>();
            label.transform.SetParent(renderer.transform.parent, true);
            label.transform.position = new Vector3(renderer.bounds.center.x, renderer.bounds.max.y + 1.35f, 0f);
            label.anchor = TextAnchor.LowerCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 48;
            label.characterSize = .12f;
            label.color = new Color(1f,.89f,.62f);
            label.richText = false;
            label.GetComponent<MeshRenderer>().sortingOrder = renderer.sortingOrder + 2;
            ownerLabels.Add(label);
        }

        statuses = new OreStatus[ores.Count];
        deadlines = new float[ores.Count];
        dig = MobileExpeditionMapPicker.AddButton((RectTransform)transform, "Đào",
            Vector2.zero, new Vector2(200,48), BeginDig);
        var rect = (RectTransform)dig.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f,0);
        rect.anchoredPosition = new Vector2(0,184);
        caption = dig.GetComponentInChildren<Text>();
        dig.gameObject.SetActive(false);
        if (prepared != null)
        {
            ApplySnapshot(prepared, Time.realtimeSinceStartup - preparedAt);
            prepared = null;
            RefreshOwnerLabels(Mathf.FloorToInt(Time.unscaledTime));
            nextPoll = Time.unscaledTime + 3;
        }
    }

    void Update()
    {
        if (!dig) return;
        int closest = -1;
        float distance = Range * Range;
        if (player && player.TryGetGround(out var position))
        {
            for (int i = 0; i < ores.Count; i++)
            {
                float candidate = (ores[i].position - position).sqrMagnitude;
                if (candidate > distance) continue;
                closest = i;
                distance = candidate;
            }
        }
        nearby = closest;
        dig.gameObject.SetActive(nearby >= 0);
        if (!busy && Time.unscaledTime >= nextPoll)
            StartCoroutine(RequestOre(-1));

        int tick = Mathf.FloorToInt(Time.unscaledTime);
        if (tick != lastLabelTick) RefreshOwnerLabels(tick);

        if (nearby < 0) return;
        var state = statuses[nearby];
        bool protectedMine = expedition && expedition.CrystalPeace && state != null && !state.mine && !string.IsNullOrEmpty(state.owner);
        dig.interactable = !busy && state != null && !state.mine && !protectedMine;
        caption.text = state == null ? "Đang kiểm tra mỏ…" :
            !string.IsNullOrEmpty(state.error) ? state.error :
            string.IsNullOrEmpty(state.owner) ? "Đào" : state.mine ? "Đang khai thác" : protectedMine ? "Đình chiến" : "Cướp";
    }

    void RefreshOwnerLabels(int tick)
    {
        lastLabelTick = tick;
        for (int i = 0; i < statuses.Length; i++)
        {
            var entry = statuses[i];
            string label = "";
            if (entry != null && !string.IsNullOrEmpty(entry.owner))
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt(deadlines[i] - Time.unscaledTime));
                label = entry.owner + "\n" + System.TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
            }
            if (ownerLabels[i].text != label) ownerLabels[i].text = label;
        }

    }

    void BeginDig()
    {
        if (busy || nearby < 0) return;
        var state = statuses[nearby];
        if (state == null || state.mine) return;
        if (string.IsNullOrEmpty(state.owner))
        {
            StartCoroutine(RequestOre(nearby));
            return;
        }
        if (!duel) duel = MobileCompetitionPanel.Create(transform);
        duel.OpenMineDuel(state.owner, new Vector2(state.x, state.y));
    }

    IEnumerator RequestOre(int index)
    {
        busy = true;
        bool start = index >= 0;
        const string endpoint = "https://tutienonline.peacee1.io.vn/api/mobile/expedition/";
        string path = "mines";
        if (start)
        {
            var ore = statuses[index];
            path = System.FormattableString.Invariant($"mine?x={ore.x:F3}&y={ore.y:F3}");
        }
        using var request = new UnityWebRequest(endpoint + path, start ? "POST" : "GET");
        request.downloadHandler = new DownloadHandlerBuffer();
        if (start) request.uploadHandler = new UploadHandlerRaw(System.Array.Empty<byte>());
        request.SetRequestHeader("Cookie", MobileEntry.SessionCookie ?? "");
        request.SetRequestHeader("Origin", "https://tutienonline.peacee1.io.vn");
        request.timeout = 5;
        yield return request.SendWebRequest();
        busy = false;
        nextPoll = Time.unscaledTime + 3;
        if (request.result != UnityWebRequest.Result.Success) yield break;
        if (start)
        {
            var result = JsonUtility.FromJson<OreStatus>(request.downloadHandler.text);
            result.x = statuses[index].x;
            result.y = statuses[index].y;
            SetStatus(index, result);
            yield break;
        }
        ApplySnapshot(ReadSnapshot(request.downloadHandler.text), 0);
    }

    void ApplySnapshot(MineSnapshot snapshot, float elapsed)
    {
        if (snapshot?.nodes == null) return;
        foreach (var node in snapshot.nodes)
        {
            Vector2 point = new Vector2(node.x, node.y);
            for (int i = 0; i < ores.Count; i++)
            {
                if (ores[i].purple != node.purple || (ores[i].position - point).sqrMagnitude > .01f) continue;
                SetStatus(i, node);
                deadlines[i] -= elapsed;
                break;
            }
        }
    }

    void SetStatus(int index, OreStatus status)
    {
        lastLabelTick = -1;
        statuses[index] = status;
        deadlines[index] = Time.unscaledTime + status.remaining;
    }
}