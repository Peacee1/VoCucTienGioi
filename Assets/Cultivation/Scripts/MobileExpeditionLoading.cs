using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MobileExpeditionLoading : MonoBehaviour
{
    public const string LoadingScene = "Assets/Scenes/Mobile/LichLuyenLoading.unity";
    private const string ExpeditionScene = "Assets/Scenes/Mobile/LichLuyen.unity";
    [Serializable] private sealed class SpawnState { public float selfX, selfY; public double spawnAt; public EntryEvent huntEvent; }
    [Serializable] private sealed class EntryEvent { public string phase; public bool spectator; public float centerX, centerY; }
    private static Vector2? preparedSpawn;
    private static bool requestAuto, preparedAuto, requestLacTran;
    private static bool requestMine, requestSea;
    internal static void SelectMap(bool lacTran, bool mine=false, bool sea=false) { requestSea = sea; requestLacTran = lacTran; requestMine = mine; }
    internal static void EnableAutoOnEntry() => requestAuto = true;
    internal static bool ConsumeAutoOnEntry()
    {
        bool enabled = preparedAuto;
        preparedAuto = false;
        return enabled;
    }

    internal static Vector2 ConsumeSpawn(Vector2 fallback)
    {
        Vector2 point = preparedSpawn ?? fallback;
        preparedSpawn = null;
        return point;
    }

    private IEnumerator Start()
    {
        preparedSpawn = null;
        preparedAuto = false;
        bool enterWithAuto = requestAuto;
        bool lacTran = requestLacTran;
        requestLacTran = false;
        bool mine = requestMine;
        requestMine = false;
        bool sea = requestSea;
        requestSea = false;
        string scene = sea ? MobileExpeditionMapPicker.SeaScene : mine ? MobileExpeditionMapPicker.MineScene : lacTran ? MobileExpeditionMapPicker.LacTranScene : ExpeditionScene;
        requestAuto = false;
        var fill = transform.Find("Loading-Fill").GetComponent<Image>();
        var status = GetComponentInChildren<Text>(true);
        fill.fillAmount = 0f;
        status.text = "Đang tải bản đồ Yêu Thú…";
        yield return null;
        yield return new WaitForEndOfFrame();

        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            status.text = "Không tìm thấy bản đồ Yêu Thú.";
            yield return new WaitForSecondsRealtime(2);
            SceneManager.LoadSceneAsync(MobileServantArea.SceneName);
            yield break;
        }

        status.text = "Đang chuẩn bị vị trí vào Lịch Luyện…";
        using (var request = UnityWebRequest.Get("https://tutienonline.peacee1.io.vn/api/mobile/expedition/state?x=0&y=7" + (sea ? "&map=" + MobileExpeditionMapPicker.SeaKey : mine ? "&map=" + MobileExpeditionMapPicker.MineKey : lacTran ? "&map=lac-tran" : "")))
        {
            request.SetRequestHeader("Cookie", MobileEntry.SessionCookie ?? "");
            request.timeout = 8;
            yield return request.SendWebRequest();
            SpawnState state = null;
            if (request.result == UnityWebRequest.Result.Success)
                try { state = JsonUtility.FromJson<SpawnState>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            bool spectating = state?.huntEvent?.spectator == true
                && (state.huntEvent.phase == "prepare" || state.huntEvent.phase == "running");
            if (state == null || (!spectating && state.spawnAt <= 0))
            {
                status.text = "Chưa lấy được vị trí vào Lịch Luyện.";
                yield return new WaitForSecondsRealtime(2);
                SceneManager.LoadSceneAsync(MobileServantArea.SceneName);
                yield break;
            }
            preparedSpawn = spectating
                ? new Vector2(state.huntEvent.centerX, state.huntEvent.centerY)
                : new Vector2(state.selfX, state.selfY);
            preparedAuto = enterWithAuto && state.huntEvent?.phase == "running" && !state.huntEvent.spectator;
        }

        if (mine)
        {
            status.text = "Đang đồng bộ các mỏ quặng…";
            using var request = UnityWebRequest.Get(CrystalMinePrompt.StateUrl);
            request.SetRequestHeader("Cookie", MobileEntry.SessionCookie ?? "");
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success ||
                !CrystalMinePrompt.PrepareSnapshot(request.downloadHandler.text))
            {
                preparedSpawn = null;
                status.text = "Chưa tải được trạng thái mỏ. Hãy vào lại Lịch Luyện.";
                yield return new WaitForSecondsRealtime(2);
                SceneManager.LoadSceneAsync(MobileServantArea.SceneName);
                yield break;
            }
        }

        var load = SceneManager.LoadSceneAsync(scene);
        load.allowSceneActivation = false;
        while (load.progress < .9f)
        {
            fill.fillAmount = load.progress / .9f;
            yield return null;
        }

        fill.fillAmount = 1f;
        status.text = "Đang vào Lịch Luyện…";
        yield return null;
        load.allowSceneActivation = true;
    }
}
