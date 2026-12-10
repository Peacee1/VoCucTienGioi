using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MobileGameMenus
{
    private const int WingPageSize = 8;
    private readonly Button[] wingSlots = new Button[WingPageSize];
    private readonly RawImage[] wingIcons = new RawImage[WingPageSize];
    private readonly Text[] wingSlotLabels = new Text[WingPageSize];
    private RawImage wingPreview;
    private Material wingEdgeSweep;
    private RawImage wingLeft, wingRight;
    private RawImage[] wingMotes;
    private ParticleSystem wingDust;
    private readonly ParticleSystem.Particle[] wingDustParticles = new ParticleSystem.Particle[MobileWorldWingRig.DustCapacity];
    private int dustWingId;
    private Button wingEquip, wingPrevious, wingNext;
    private Text wingName, wingDetails, wingBonus, wingPageLabel;
    private int wingSelection, wingPageIndex;

    private void BindWingSanctum(RectTransform page)
    {
        var layout = (RectTransform)page.Find("Layout");
        var backdropPath = "Canh/Sprites/JadeSanctum";
        var backdrop = CrystalRect(page, "Vân Đài").gameObject.AddComponent<MobileCrystalBackdrop>();
        CrystalStretch(backdrop.rectTransform);
        backdrop.transform.SetAsFirstSibling();
        backdrop.raycastTarget = false;
        backdrop.Configure(backdropPath, backdropPath);

        foreach (Transform child in page)
            if (child != layout && child != backdrop.transform)
                child.gameObject.SetActive(false);
        foreach (string name in new[] { "Viewport", "Previous", "Next", "Unequip", "Page", "Subtitle", "Empty" })
        {
            var legacy = layout.Find(name);
            if (legacy) legacy.gameObject.SetActive(false);
        }

        wingPreview = CrystalImage(layout, "Cánh đang xem");
        wingLeft = CreateWingHalf("Wing Left", true);
        wingRight = CreateWingHalf("Wing Right", false);
        wingPreview.gameObject.AddComponent<MobileWingCardMotion>();
        wingEdgeSweep = MobileWorldWingRig.CreatePreviewEdgeSweep();
        wingPreview.material = wingEdgeSweep;
        var moteTexture = MobileWorldWingRig.LoadMoteTexture();
        wingDust = MobileWorldWingRig.CreatePreviewDust(wingPreview.transform);
        wingMotes = new RawImage[MobileWorldWingRig.DustCapacity];
        for (int i = 0; i < wingMotes.Length; i++)
        {
            var mote = wingMotes[i] = CrystalImage(wingPreview.transform, "Bụi linh quang", moteTexture);
            mote.material = MobileWorldWingRig.DustMaterial();
            mote.enabled = false;
        }
        CrystalPlace(wingPreview.rectTransform, 215, -263, 290, 150);

        wingName = WingSanctumLabel(layout, "", 25, CrystalGold);
        CrystalPlace(wingName.rectTransform, 215, -399, 362, 38);
        wingDetails = WingSanctumLabel(layout, "", 15, CrystalJade);
        CrystalPlace(wingDetails.rectTransform, 215, -434, 364, 31);
        wingBonus = WingSanctumLabel(layout, "", 16, CrystalGold);
        CrystalPlace(wingBonus.rectTransform, 215, -462, 380, 27);
        foreach (var label in new[] { wingName, wingDetails, wingBonus })
        {
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.015f, .045f, .055f, .98f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }
        wingEquip = WingSanctumButton(layout, "Mặc", 215, -504, 160, 45, () =>
        {
            if (!busy && wingSelection > 0 && WingStarsAt(wingSelection) > 0)
                StartCoroutine(Mutate("equipment/equip-wing/" + wingSelection));
        });

        var collection = CrystalImage(layout, "Khung bộ sưu tập", Resources.Load<Texture2D>("Canh/Sprites/Wing-Card"));
        CrystalPlace(collection.rectTransform, 215, -700, 406, 333);
        collection.raycastTarget = false;
        var title = WingSanctumLabel(collection.transform, "Bộ sưu tập cánh", 19, CrystalGold);
        CrystalPlace(title.rectTransform, 203, -30, 360, 28);
        for (int i = 0; i < wingSlots.Length; i++)
        {
            int slot = i;
            wingSlots[i] = WingSanctumButton(collection.transform, "", 61 + i % 4 * 95, -104 - i / 4 * 100, 86, 88, () =>
            {
                var catalog = WingCatalog();
                int index = wingPageIndex * WingPageSize + slot;
                if (index >= catalog.Length) return;
                wingSelection = catalog[index];
                DrawWingSanctum();
            });
            wingIcons[i] = CrystalImage(wingSlots[i].transform, "Cánh");
            CrystalPlace(wingIcons[i].rectTransform, 43, -34, 77, 54);
            wingSlotLabels[i] = WingSanctumLabel(wingSlots[i].transform, "", 11, CrystalGold);
            CrystalPlace(wingSlotLabels[i].rectTransform, 43, -71, 84, 27);
        }
        wingPrevious = WingSanctumButton(collection.transform, "‹", 125, -297, 48, 38, () =>
        {
            wingPageIndex--;
            DrawWingSanctum();
        });
        wingNext = WingSanctumButton(collection.transform, "›", 281, -297, 48, 38, () =>
        {
            wingPageIndex++;
            DrawWingSanctum();
        });
        wingPageLabel = WingSanctumLabel(collection.transform, "", 15, CrystalGold);
        CrystalPlace(wingPageLabel.rectTransform, 203, -297, 95, 34);

        var note = Page<Text>(page, "Feedback");
        if (font) note.font = font;
        CrystalPlace(note.rectTransform, 215, -897, 389, 43);
        note.transform.SetAsLastSibling();
        StartCoroutine(AnimateWingSanctum(page));
    }

    private Text WingSanctumLabel(Transform parent, string caption, int size, Color color)
    {
        var label = CrystalLabel(parent, caption, size, color);
        if (font) label.font = font;
        return label;
    }

    private Button WingSanctumButton(Transform parent, string caption, float x, float y,
        float width, float height, UnityEngine.Events.UnityAction click)
    {
        var root = CrystalImage(parent, "Nút " + caption);
        root.raycastTarget = true;
        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = root;
        CrystalStyleButton(button, caption, x, y, width, height);
        if (font) button.GetComponentInChildren<Text>().font = font;
        button.onClick.AddListener(click);
        return button;
    }

    private int WingStarsAt(int id)
    {
        var stars = profile?.gear?.wingStars;
        int ownedStars = stars != null && id > 0 && id <= stars.Length ? stars[id - 1] : 0;
        return Mathf.Clamp(Mathf.Max(ownedStars, profile?.gear?.wing == id ? 1 : 0), 0, 10);
    }

    private int[] WingCatalog() => Enumerable.Range(1, wingNames.Length)
        .OrderByDescending(id => WingStarsAt(id) > 0).ToArray();

    private void DrawWingSanctum()
    {
        if (!wingPreview) return;
        var catalog = WingCatalog();
        int equipped = profile?.gear?.wing ?? 0;
        if (wingSelection == 0)
            wingSelection = equipped > 0 && equipped <= wingNames.Length ? equipped : catalog[0];
        int pages = Mathf.CeilToInt(catalog.Length / (float)WingPageSize);
        wingPageIndex = Mathf.Clamp(wingPageIndex, 0, pages - 1);
        int stars = WingStarsAt(wingSelection);
        UpdateWingPreview();
        wingName.text = wingNames[wingSelection - 1];
        wingDetails.text = stars > 0 ? (wingSelection == equipped ? "Đang mặc" : "Đã sở hữu") + "  ·  " + stars + " sao" : "Chưa sở hữu";
        // Match the server's collection bonus: each owned wing star adds 10% to base ATK and HP.
        int bonus = stars * 10;
        wingBonus.text = stars > 0
            ? $"Công gốc +{bonus}%  ·  Máu gốc +{bonus}%"
            : "Ở 1 sao: Công gốc +10%  ·  Máu gốc +10%";
        wingEquip.interactable = stars > 0 && wingSelection != equipped;
        wingEquip.GetComponentInChildren<Text>().text = wingSelection == equipped ? "Đang mặc" : "Mặc";

        for (int i = 0; i < wingSlots.Length; i++)
        {
            int index = wingPageIndex * WingPageSize + i;
            wingSlots[i].gameObject.SetActive(index < catalog.Length);
            if (index >= catalog.Length) continue;
            int id = catalog[index];
            SceneArt(wingIcons[i], "Wing" + id);
            FitWingArt(wingIcons[i], 77, 54);
            wingIcons[i].color = WingStarsAt(id) > 0 ? Color.white : new Color(.55f, .62f, .65f, .85f);
            wingSlotLabels[i].text = wingNames[id - 1];
            wingSlots[i].targetGraphic.color = id == wingSelection ? new Color(.10f, .34f, .31f) : CrystalInk;
        }
        wingPageLabel.text = (wingPageIndex + 1) + " / " + pages;
        wingPrevious.interactable = wingPageIndex > 0;
        wingNext.interactable = wingPageIndex + 1 < pages;
    }

    private RawImage CreateWingHalf(string name, bool left)
    {
        var image = CrystalImage(wingPreview.transform, name);
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(left ? 1 : 0, .5f);
        rect.anchoredPosition = Vector2.zero;
        return image;
    }

    private void UpdateWingPreview()
    {
        string art = "Wing" + wingSelection;
        SceneArt(wingPreview, art);
        MobileWorldWingRig.SetPreviewSweepTint(wingEdgeSweep, wingSelection);
        wingPreview.enabled = false;
        if (!wingPreview.texture) return;

        float width = wingPreview.texture.width;
        float height = wingPreview.texture.height;
        float scale = Mathf.Min(290 / width, 150 / height);
        var halfSize = new Vector2(width * .5f, height) * scale;
        wingLeft.rectTransform.sizeDelta = wingRight.rectTransform.sizeDelta = halfSize;
    }

    private static void FitWingArt(RawImage image, float maxWidth, float maxHeight)
    {
        if (!image.texture) return;
        float scale = Mathf.Min(maxWidth / image.texture.width, maxHeight / image.texture.height);
        image.rectTransform.sizeDelta = new Vector2(image.texture.width, image.texture.height) * scale;
    }

    private void DrawPreviewDust()
    {
        if (!wingDust) return;
        if (dustWingId != wingSelection)
        {
            dustWingId = wingSelection;
            wingDust.Clear();
            MobileWorldWingRig.SetDustTint(wingDust, wingSelection);
        }
        if (!wingDust.isPlaying)
        {
            wingDust.Simulate(Mathf.Repeat(Time.unscaledTime, wingDust.main.duration), withChildren: false);
            wingDust.Play();
        }
        int count = wingDust.GetParticles(wingDustParticles);
        float halfWidth = wingLeft.rectTransform.rect.width;
        for (int i = 0; i < wingMotes.Length; i++)
        {
            var mote = wingMotes[i];
            mote.enabled = i < count && wingPreview.texture && mote.texture;
            if (!mote.enabled) continue;
            var particle = wingDustParticles[i];
            mote.color = particle.GetCurrentColor(wingDust);
            mote.rectTransform.anchoredPosition = (Vector2)particle.position * halfWidth;
            mote.rectTransform.sizeDelta = Vector2.one * (particle.GetCurrentSize(wingDust) * halfWidth);
        }
    }

    private IEnumerator AnimateWingSanctum(RectTransform page)
    {
        while (page)
        {
            if (panel && MobileUIPanelMotion.IsVisible(panel.gameObject)
                && MobileUIPanelMotion.IsVisible(page.gameObject))
            {
                MobileWorldWingRig.ApplyPreviewEdgeSweep(wingEdgeSweep, Time.unscaledTime);
                DrawPreviewDust();
                yield return null;
            }
            else
            {
                if (wingDust && wingDust.isPlaying) wingDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                yield return new WaitForSecondsRealtime(.2f);
            }
        }
    }
}
