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

    [Serializable] private class Bonuses { public float baseAttack, baseHealth, criticalDamage, openingShield, dodge, moveSpeed, criticalChance, normalDamage; }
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
    [SerializeField] private LoiVanKyLanRig kyLanPrefab;
    private LoiVanKyLanRig kyLan;
    [SerializeField] private HuyenMinhLinhQuyRig linhQuyPrefab;
    private HuyenMinhLinhQuyRig linhQuy;
    private bool shaking;
    private SpiritSwordAura swordPrefab;
    private GiaoLongSwordPortrait swordPreview;
    private RectTransform swordLayer;
    private readonly RawImage[] swords = new RawImage[4];

    private void SelectSwordFormation(SpiritSwordAura prefab)
    {
        if (swordPrefab == prefab) return;
        swordPrefab = prefab;
        if (swordLayer)
        {
            swordLayer.gameObject.SetActive(false);
            Destroy(swordLayer.gameObject);
        }
        swordPreview = null;
        if (!prefab) return;
        swordLayer = (RectTransform)new GameObject("Phi kiếm sau linh thú", typeof(RectTransform)).transform;
        swordLayer.SetParent(hero.transform.parent, false);
        swordLayer.SetSiblingIndex(hero.transform.GetSiblingIndex());
        swordPreview = swordLayer.gameObject.AddComponent<GiaoLongSwordPortrait>();
        swordPreview.Initialize(prefab, showTail: false);
        if (!swordPreview.Frame) return;
        for (int i = 0; i < swords.Length; i++)
        {
            var image = new GameObject("Phi kiếm " + (i+1), typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.rectTransform.SetParent(swordLayer,false);
            image.rectTransform.pivot = swordPreview.BladePivot;
            image.texture = swordPreview.Frame;
            image.raycastTarget = false;
            swords[i] = image;
        }
        PoseSwordFormation();
    }

    private void PoseSwordFormation()
    {
        if (!swordPreview || !swordPreview.Frame) return;
        RectTransform stage = hero.rectTransform;
        swordLayer.position = stage.TransformPoint(stage.rect.center);
        // The fox rig fits its own stage to the portrait. Express blade size in that stage's units.
        float localHeight = swordLayer.parent.InverseTransformVector(stage.TransformVector(Vector3.up)).magnitude;
        float bladeHeight = stage.rect.height * localHeight * .42f;
        float units = bladeHeight / ExpeditionPlayerVisual.SwordHeight;
        float height = bladeHeight * swordPreview.HeightScale;
        var size = new Vector2(height * swordPreview.Frame.width / swordPreview.Frame.height, height);
        float clock = Time.unscaledTime * 2.2f;
        for (int i = 0; i < swords.Length; i++)
        {
            var blade = swords[i].rectTransform;
            blade.anchoredPosition = units * ExpeditionPlayerVisual.IdleSwordPose(i,clock,out float angle);
            blade.localRotation = Quaternion.Euler(0,0,angle);
            blade.sizeDelta = size;
        }
    }

    void LateUpdate()
    {
        PoseSwordFormation();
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
            if (thietDan && thietDan.isActiveAndEnabled)
            {
                var entry = species[selected];
                title.text = entry.beastName + (command.level > 0 ? $" · Cấp {command.level}" : "");
                yield return new WaitForSecondsRealtime(ThietDanFireGraphic.RevealTime);
                if (species[selected].shardKey == command.shard && SelectedBeast()?.level == command.level + 1)
                    title.text = $"{entry.beastName} · Cấp {command.level + 1}";
            }
        }
    }

    private void PlaySelectedDisplay()
    {
        if (dragonWater && dragonWater.isActiveAndEnabled) dragonWater.PlayDisplay();
        else if (thanhLoan && thanhLoan.isActiveAndEnabled) thanhLoan.PlayDisplay();
        else if (linhQuy && linhQuy.isActiveAndEnabled) linhQuy.PlayDisplay();
        else if (kyLan && kyLan.isActiveAndEnabled) kyLan.PlayDisplay();
        else if (fox && fox.isActiveAndEnabled) fox.PlayDisplay();
        else if (thietDan && thietDan.isActiveAndEnabled) thietDan.PlayDisplay();
    }

    private void Select(int index)
    {
        selected = index;
        Species entry = species[index];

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
        bool showLinhQuy = entry.shardKey == "shardHuyenMinhLinhQuy" && linhQuyPrefab;
        if (showLinhQuy && !linhQuy) linhQuy = Instantiate(linhQuyPrefab, hero.rectTransform, false);
        if (linhQuy) linhQuy.gameObject.SetActive(showLinhQuy);
        bool showKyLan = entry.shardKey == "shardLoiVanKyLan" && kyLanPrefab;
        if (showKyLan && !kyLan) kyLan = Instantiate(kyLanPrefab, hero.rectTransform, false);
        if (kyLan) kyLan.gameObject.SetActive(showKyLan);
        bool showFox = entry.shardKey == "shardNganSuongHo" && nganSuongPrefab;
        if(showFox && !fox) fox=Instantiate(nganSuongPrefab,hero.rectTransform,false);
        if(fox) fox.gameObject.SetActive(showFox);
        SelectSwordFormation(entry.swordAuraPrefab);
        if (entry.swordAuraPrefab && swordLayer)
        {
            Transform foreground = showFox && fox.body ? fox.body.transform : hero.transform;
            if (swordLayer.parent != foreground.parent)
                swordLayer.SetParent(foreground.parent, false);
            // Insert immediately before the body, after all nine tail graphics.
            int layerIndex = foreground.GetSiblingIndex();
            if (swordLayer.GetSiblingIndex() < layerIndex) layerIndex--;
            swordLayer.SetSiblingIndex(layerIndex);
        }
        if (entry.firePrefab && !thietDan) thietDan = Instantiate(entry.firePrefab, hero.rectTransform, false);
        if (thietDan) thietDan.gameObject.SetActive(entry.firePrefab != null);
        hero.enabled = !showRig && !showBird && !showKyLan && !showLinhQuy && !showFox && !entry.firePrefab;
        fragment.gameObject.SetActive(!entry.previewOnly);
        progress.gameObject.SetActive(!entry.previewOnly);
        swordButton.gameObject.SetActive(!entry.previewOnly);
        actionButton.gameObject.SetActive(!entry.previewOnly);
        for (int i = 0; i < species.Length; i++) species[i].border.enabled = i == index;
        if (entry.previewOnly)
        {
            description.text = "Linh thú với bờm lửa trắng và đôi sừng tím sẫm.";
            ShowBonuses(SelectedBeast());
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
        ShowBonuses(beast);
    }

    private void ShowBonuses(Beast beast)
    {
        var bonus = beast?.bonuses;
        if (bonus != null && bonus.baseAttack > 0)
        {
            string special = bonus.criticalDamage > 0 ? $"Sát thương bạo kích +{bonus.criticalDamage:0.##}%"
                : bonus.normalDamage > 0 ? $"Sát thương đánh thường +{bonus.normalDamage:0.##}%"
                : bonus.moveSpeed > 0 ? $"Tốc chạy +{bonus.moveSpeed:0.##}%"
                : bonus.criticalChance > 0 ? $"Tỷ lệ bạo kích +{bonus.criticalChance:0.##}%"
                : bonus.dodge > 0 ? $"Né +{bonus.dodge:0.##}%" : $"Giáp đầu trận +{bonus.openingShield:0.##}%";
            string prefix = beast.level == 0 ? "Cấp 1 · " : "";
            description.text = $"{prefix}ATK gốc +{bonus.baseAttack:0.##}% · HP gốc +{bonus.baseHealth:0.##}%\n{special}";
        }
    }
}
