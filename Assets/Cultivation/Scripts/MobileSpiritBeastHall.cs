using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(1100)]
public sealed class MobileSpiritBeastHall : MonoBehaviour
{
    public const string SceneName = "LinhThu";

    [Serializable] private class Species
    {
        public string shardKey, beastName;
        public bool previewOnly;
        public ThietDanFireGraphic firePrefab;
        public Sprite shardIcon;
        public Sprite portrait;
        public SpiritSwordAura swordAuraPrefab;
        public Button button;
        public Graphic border;
    }

    [Serializable] private class Bonuses { public float baseAttack, baseHealth, criticalDamage, openingShield, dodge; }
    [Serializable] private class Beast { public Bonuses bonuses; public string shard; public int count, level, required; }
    [Serializable] private class Reply { public Beast[] beasts; public string equippedSword; }
    [Serializable] private class Command { public string action, shard; public int level; }

    [SerializeField] private Species[] species;
    [SerializeField] private Image hero, fragment;
    [SerializeField] private Text title, progress, description;
    [SerializeField] private Button back;
    [SerializeField] private RectTransform giaoLongPrefab;
    private RectTransform giaoLongRig;
    private GiaoLongWaterGraphic dragonWater;
    [SerializeField] private RectTransform lake;
    private GiaoLongPortraitRig dragon;
    [SerializeField] private ThanhLoanFlightGraphic thanhLoanPrefab;
    [SerializeField] private NganSuongHoRig nganSuongPrefab;
    private NganSuongHoRig fox;
    private ThietDanFireGraphic thietDan;
    private ThanhLoanFlightGraphic thanhLoan;
    private bool shaking;
    private SpiritSwordAura orbitPrefab;
    private readonly RawImage[] orbitImages = new RawImage[4];
    private readonly GiaoLongSwordPortrait[] orbitPreviews = new GiaoLongSwordPortrait[4];

    private GameObject dragonTapArea;

    private void SelectOrbitSword(SpiritSwordAura prefab, bool dragonFormation)
    {
        if (orbitPrefab == prefab) return;
        orbitPrefab = prefab;
        Rect area = hero.rectTransform.rect;
        for (int i=0; i<orbitImages.Length; i++)
        {
            if (orbitImages[i])
            {
                orbitImages[i].gameObject.SetActive(false);
                Destroy(orbitImages[i].gameObject);
            }
            orbitImages[i] = null;
            orbitPreviews[i] = null;
            if (!prefab) continue;
            var host = new GameObject("Phi kiếm linh thú " + (i+1),typeof(RectTransform),typeof(RawImage));
            host.transform.SetParent(hero.transform.parent,false);
            host.transform.SetSiblingIndex(hero.transform.GetSiblingIndex());
            var image = orbitImages[i] = host.GetComponent<RawImage>();
            var preview = orbitPreviews[i] = host.AddComponent<GiaoLongSwordPortrait>();
            preview.Initialize(prefab,area.width/Mathf.Max(1f,area.height),i+1,dragonFormation);
            image.raycastTarget = false;
            image.texture = preview.Frame;
            image.enabled = preview.Frame != null;
        }
    }

    private void LaunchDragonSwords()
    {
        double now = Time.unscaledTimeAsDouble;
        foreach (var preview in orbitPreviews)
            if (preview) preview.LaunchDragonSword(now);
    }

    private void AnimateOrbitSword()
    {
        RectTransform stage = hero.rectTransform;
        Rect bounds = stage.rect;
        for (int i=0; i<orbitImages.Length; i++)
        {
            var image = orbitImages[i];
            if (!image || !image.enabled) continue;
            var preview = orbitPreviews[i];
            preview.FlyAround(Time.unscaledDeltaTime);
            var blade = image.rectTransform;
            blade.position = stage.TransformPoint(bounds.center);
            blade.sizeDelta = bounds.size * GiaoLongSwordPortrait.HallFrameScale;
            int stageIndex = stage.GetSiblingIndex();
            if ((blade.GetSiblingIndex()<stageIndex) != preview.BehindBeast)
                blade.SetSiblingIndex(stageIndex);
        }
    }

    void LateUpdate()
    {
        AnimateOrbitSword();
        Vector2 offset = dragon ? dragon.Shake : Vector2.zero;
        if (!shaking && offset == Vector2.zero) return;
        shaking = offset != Vector2.zero;
        // MobileUILayout restores the safe-area position before this callback.
        var layout = (RectTransform)hero.transform.parent;
        Vector2 pixels = offset * layout.localScale.x;
        layout.anchoredPosition += pixels;
        if (lake)
        {
            lake.sizeDelta = shaking ? Vector2.one * (10 * layout.localScale.x) : Vector2.zero;
            lake.anchoredPosition = pixels * .7f + Vector2.Scale(lake.pivot - Vector2.one * .5f, lake.sizeDelta);
        }
    }
    private int selected;
    private Beast[] beasts;
    private Button actionButton;
    private Text actionLabel, swordLabel;
    private Button swordButton;
    private string equippedSword;
    private bool loading;
    private const string Origin = "https://tutienonline.peacee1.io.vn";
    private string status = "Đang tải số mảnh…";

    private IEnumerator Start()
    {
        if (!EventSystem.current)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        back.onClick.AddListener(() => {
            MobileRetainerHall.ReturnToCharacter = true;
            SceneManager.LoadScene(MobileServantArea.SceneName);
        });
        for (int i = 0; i < species.Length; i++)
        {
            int index = i;
            species[i].button.onClick.AddListener(() => {
                Select(index);
                PlaySelectedDisplay();
            });
            if (species[i].shardKey == "shardGiaoLong")
                foreach (var image in species[i].button.GetComponentsInChildren<Image>(true))
                    if (image.sprite && image.sprite == species[i].portrait)
                    {
                        GiaoLongWaterGraphic.Attach(image.rectTransform, true);
                        break;
                    }
        }
        actionButton = MobileExpeditionMapPicker.AddButton((RectTransform)progress.transform.parent,
            "Ghép linh thú", Vector2.zero, new Vector2(162, 32), OnAction);
        var rect = (RectTransform)actionButton.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(32, -590);
        description.resizeTextForBestFit = true;
        swordButton = MobileExpeditionMapPicker.AddButton((RectTransform)progress.transform.parent,
            "Sử dụng kiếm khí", Vector2.zero, new Vector2(184,32), OnSword);
        var swordRect=(RectTransform)swordButton.transform;
        swordRect.anchorMin=swordRect.anchorMax=swordRect.pivot=new Vector2(0,1);
        swordRect.anchoredPosition=new Vector2(214,-590);
        swordLabel=swordButton.GetComponentInChildren<Text>();
        actionLabel = actionButton.GetComponentInChildren<Text>();
        MobileEntry.RestoreSession();
        yield return LoadState(new Command { action = "view" });
    }

    private Beast SelectedBeast() => beasts == null ? null :
        Array.Find(beasts, beast => beast.shard == species[selected].shardKey);

    private void OnSword()
    {
        var beast=SelectedBeast();
        if(loading || beast==null || beast.level<1)return;
        StartCoroutine(LoadState(new Command { action=equippedSword==beast.shard?"unequip":"equip", shard=beast.shard }));
    }

    private void OnAction()
    {
        if (loading) return;
        var beast = SelectedBeast();
        var command = beast == null ? new Command { action = "view" } :
            new Command { action = "advance", shard = beast.shard, level = beast.level };
        StartCoroutine(LoadState(command));
    }

    private IEnumerator LoadState(Command command)
    {
        loading = true;
        status = "Đang tải…";
        Select(selected);
        using var request = new UnityWebRequest(Origin + "/api/mobile/spirit-beasts", "POST");
        request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(command)));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Origin", Origin);
        if (!string.IsNullOrEmpty(MobileEntry.SessionCookie))
            request.SetRequestHeader("Cookie", MobileEntry.SessionCookie);
        request.timeout = 15;
        yield return request.SendWebRequest();
        loading = false;
        beasts = null;
        string body = request.downloadHandler.text;
        if (request.result == UnityWebRequest.Result.Success && MobileApiPayload.IsObject(body))
        {
            try
            {
                var reply = JsonUtility.FromJson<Reply>(body);
                var rows = reply?.beasts;
                if (rows != null && Array.TrueForAll(species, entry =>
                    entry.previewOnly || Array.Exists(rows, row => row != null && row.shard == entry.shardKey && row.required > 0)))
                {
                    beasts = rows;
                    equippedSword = reply.equippedSword;
                }
            }
            catch (ArgumentException) { }
        }
        status = MobileApiPayload.Error(body, "Chưa tải được số mảnh.");
        Select(selected);
        if (command.action == "advance" && species[selected].shardKey == command.shard &&
            SelectedBeast()?.level == command.level + 1)
        {
            PlaySelectedDisplay();
        }
    }

    private void PlaySelectedDisplay()
    {
        if (dragonWater && dragonWater.isActiveAndEnabled) dragonWater.PlayDisplay();
        else if (thanhLoan && thanhLoan.isActiveAndEnabled) thanhLoan.PlayDisplay();
        else if (fox && fox.isActiveAndEnabled) fox.PlayDisplay();
        else if (thietDan && thietDan.isActiveAndEnabled) thietDan.PlayDisplay();
    }

    private void Select(int index)
    {
        selected = index;
        Species entry = species[index];
        bool dragonSelected = entry.shardKey == "shardGiaoLong";
        SelectOrbitSword(entry.swordAuraPrefab, dragonSelected);
        if (dragonSelected && !dragonTapArea)
        {
            dragonTapArea = new GameObject("Chạm Giao Long", typeof(RectTransform), typeof(Image), typeof(Button));
            var hit = (RectTransform)dragonTapArea.transform;
            hit.SetParent(hero.rectTransform,false);
            hit.anchorMin = Vector2.zero;
            hit.anchorMax = Vector2.one;
            hit.offsetMin = hit.offsetMax = Vector2.zero;
            dragonTapArea.GetComponent<Image>().color = Color.clear;
            var tap = dragonTapArea.GetComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(LaunchDragonSwords);
        }
        if (dragonTapArea) dragonTapArea.SetActive(dragonSelected);
        title.text = entry.beastName;
        hero.sprite = entry.portrait;
        bool showRig = entry.shardKey == "shardGiaoLong" && giaoLongPrefab;
        if (showRig && !giaoLongRig)
        {
            giaoLongRig = Instantiate(giaoLongPrefab, hero.rectTransform, false);
            dragon = giaoLongRig.GetComponent<GiaoLongPortraitRig>();
            dragonWater = GiaoLongWaterGraphic.Attach(giaoLongRig, false);
        }
        if (giaoLongRig) giaoLongRig.gameObject.SetActive(showRig);
        bool showBird = entry.shardKey == "shardCuuTieuThanhLoan" && thanhLoanPrefab;
        if (showBird && !thanhLoan) thanhLoan = Instantiate(thanhLoanPrefab,hero.rectTransform,false);
        if (thanhLoan) thanhLoan.gameObject.SetActive(showBird);
        bool showFox = entry.shardKey == "shardNganSuongHo" && nganSuongPrefab;
        if(showFox && !fox) fox=Instantiate(nganSuongPrefab,hero.rectTransform,false);
        if(fox) fox.gameObject.SetActive(showFox);
        if (entry.firePrefab && !thietDan) thietDan = Instantiate(entry.firePrefab, hero.rectTransform, false);
        if (thietDan) thietDan.gameObject.SetActive(entry.firePrefab != null);
        hero.enabled = !showRig && !showBird && !showFox && !entry.firePrefab;
        if (dragonSelected) dragonTapArea.transform.SetAsLastSibling();
        fragment.gameObject.SetActive(!entry.previewOnly);
        progress.gameObject.SetActive(!entry.previewOnly);
        swordButton.gameObject.SetActive(!entry.previewOnly);
        actionButton.gameObject.SetActive(!entry.previewOnly);
        for (int i = 0; i < species.Length; i++) species[i].border.enabled = i == index;
        if (entry.previewOnly)
        {
            description.text = "Linh thú với bờm lửa trắng và đôi sừng tím sẫm.";
            return;
        }
        fragment.sprite = entry.shardIcon;
        var beast = SelectedBeast();
        progress.text = beast == null ? status : $"{beast.count} / {beast.required} mảnh";
        if (beast != null && beast.level > 0) title.text += $" · Cấp {beast.level}";
        swordLabel.text = equippedSword == entry.shardKey ? "Tháo kiếm khí" : "Sử dụng kiếm khí";
        swordButton.interactable = !loading && beast != null && beast.level > 0 && entry.swordAuraPrefab;
        actionLabel.text = loading ? "Đang tải…" : beast == null ? "Tải lại" : beast.level == 0 ? "Ghép linh thú" : "Nâng cấp";
        actionButton.interactable = !loading && (beast == null || beast.count >= beast.required);
        description.text = beast != null && beast.level > 0
            ? $"Dùng {beast.required} mảnh cùng loại để lên cấp {beast.level + 1}."
            : $"Thu thập đủ 100 mảnh để hợp thành linh thú {entry.beastName}.";
        var bonus = beast?.bonuses;
        if (bonus != null && bonus.baseAttack > 0)
        {
            string special = bonus.criticalDamage > 0 ? $"Sát thương bạo kích +{bonus.criticalDamage:0.##}%"
                : bonus.dodge > 0 ? $"Né +{bonus.dodge:0.##}%" : $"Giáp đầu trận +{bonus.openingShield:0.##}%";
            string prefix = beast.level == 0 ? "Cấp 1 · " : "";
            description.text = $"{prefix}ATK gốc +{bonus.baseAttack:0.##}% · HP gốc +{bonus.baseHealth:0.##}%\n{special}";
        }
    }
}
