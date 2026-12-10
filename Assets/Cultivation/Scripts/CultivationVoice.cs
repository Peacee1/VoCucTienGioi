using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class CultivationVoice : MonoBehaviour
{
    private const string LocalVoice = "http://127.0.0.1:21215/";
    private readonly SortedDictionary<int, Queue<string>> pending =
        new SortedDictionary<int, Queue<string>>(Comparer<int>.Create((a, b) => b.CompareTo(a)));
    private readonly HttpClient client = new HttpClient(new HttpClientHandler { UseProxy = false })
        { Timeout = TimeSpan.FromSeconds(3) };
    private CancellationTokenSource playback;

    [Serializable]
    private sealed class Speech
    {
        public string text;
    }

    [Serializable]
    private sealed class Health
    {
        public string status;
        public int queued;
        public string current;
        public string source;
    }

    public bool BattleOnly { get; private set; }
    public void EndBattleMode() => BattleOnly = false;
    public async void BeginBattleMode(string announcement)
    {
        BattleOnly = true;
        playback?.Cancel();
        playback = null;
        pending.Clear();
        interrupting = true;
        try
        {
            using var body = new StringContent("{}", Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(LocalVoice + "siege-start", body);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException) { }
        finally
        {
            interrupting = false;
            Enqueue(announcement, 40, true);
        }
    }
    private bool checkingComment;

    public async void TryReadComment(string text)
    {
        if (BattleOnly || !isActiveAndEnabled || playback != null || pending.Count > 0 || checkingComment ||
            string.IsNullOrWhiteSpace(text) || text.Length > 1000) return;
        checkingComment = true;
        try
        {
            using var body = new StringContent(JsonUtility.ToJson(new Speech { text = text }),
                Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(LocalVoice + "comment", body);
        }
        catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException ||
            error is ObjectDisposedException) { }
        finally { checkingComment = false; }
    }

    public async void TryReadIdleQuote(string text)
    {
        if (BattleOnly || SectBattle.SoloActive || !isActiveAndEnabled || playback != null ||
            pending.Count > 0 || checkingComment) return;
        checkingComment = true;
        try
        {
            using var body = new StringContent(JsonUtility.ToJson(new Speech { text = text }),
                Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(LocalVoice + "idle", body);
        }
        catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is ObjectDisposedException) { }
        finally { checkingComment = false; }
    }

    public async void StopIdleChatter()
    {
        try
        {
            using var body = new StringContent("{}", Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(LocalVoice + "idle-stop", body);
        }
        catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is ObjectDisposedException) { }
    }

    public const int UltimatePriority = 41;
    private bool interrupting;

    public async void AnnounceBossReward(string message)
    {
        interrupting = true;
        playback?.Cancel();
        playback = null;
        pending.Remove(UltimatePriority);
        try
        {
            using var body = new StringContent(JsonUtility.ToJson(new Speech { text = message }),
                Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(LocalVoice + "siege-result", body);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException)
        {
            Enqueue(message, 100, true);
            Debug.LogWarning("Cần khởi động lại Peacee Voice để hỗ trợ ngắt câu đại chiêu.");
        }
        finally
        {
            interrupting = false;
            if (playback == null && pending.Count > 0 && isActiveAndEnabled)
            {
                playback = new CancellationTokenSource();
                _ = SendQueue(playback);
            }
        }
    }

    public void Enqueue(string message, int priority, bool battle = false)
    {
        if(!isActiveAndEnabled)return;
        message=CultivationDisplayNames.Safe(message);
        if ((BattleOnly && !battle) || string.IsNullOrWhiteSpace(message)) return;
        if (!pending.TryGetValue(priority, out Queue<string> queue))
        {
            queue = new Queue<string>();
            pending.Add(priority, queue);
        }
        queue.Enqueue(message);
        if (playback == null && isActiveAndEnabled && !interrupting)
        {
            playback = new CancellationTokenSource();
            _ = SendQueue(playback);
        }
    }

    private async Task SendQueue(CancellationTokenSource run)
    {
        CancellationToken token = run.Token;
        bool reportedOffline = false;
        try
        {
            await Task.Yield();
            while (!token.IsCancellationRequested && pending.Count > 0)
            {
                try
                {
                    using var response = await client.GetAsync(LocalVoice + "health", token);
                    response.EnsureSuccessStatusCode();
                    string json = await response.Content.ReadAsStringAsync();
                    token.ThrowIfCancellationRequested();
                    Health health = JsonUtility.FromJson<Health>(json);
                    reportedOffline = false;
                    if (health != null && (health.source == "Chuyện tu tiên" ||
                        (health.queued == 0 && string.IsNullOrEmpty(health.current) && health.status == "Sẵn sàng")))
                    {
                        KeyValuePair<int, Queue<string>> next;
                        using (var entries = pending.GetEnumerator())
                        {
                            entries.MoveNext();
                            next = entries.Current;
                        }

                        string text = next.Value.Peek();
                        using var body = new StringContent(JsonUtility.ToJson(new Speech { text = text }),
                            Encoding.UTF8, "application/json");
                        using var accepted = await client.PostAsync(LocalVoice + "say", body, token);
                        token.ThrowIfCancellationRequested();
                        accepted.EnsureSuccessStatusCode();
                        next.Value.Dequeue();
                        if (next.Value.Count == 0) pending.Remove(next.Key);
                    }
                    await Task.Delay(350, token);
                }
                catch (Exception error) when (!token.IsCancellationRequested &&
                    (error is HttpRequestException || error is TaskCanceledException))
                {
                    if (!reportedOffline)
                        Debug.LogWarning("Chưa gửi được câu đọc tới Peacee Voice. Kiểm tra web tại " + LocalVoice);
                    reportedOffline = true;
                    await Task.Delay(3000, token);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            if (playback == run) playback = null;
            run.Dispose();
        }
    }

    private void OnDisable()
    {
        playback?.Cancel();
        playback = null;
        pending.Clear();


    }

    private async void StopForHunt()
    {
        try
        {
            using var body=new StringContent("{}",Encoding.UTF8,"application/json");
            using var response=await client.PostAsync(LocalVoice+"siege-start",body);
        }
        catch(Exception error) when(error is HttpRequestException || error is TaskCanceledException || error is ObjectDisposedException) { }
    }

    private void OnDestroy()
    {
        client.Dispose();
    }
}

