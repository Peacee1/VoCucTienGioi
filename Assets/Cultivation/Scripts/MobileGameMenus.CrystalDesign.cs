using UnityEngine;
using UnityEngine.UI;

public sealed partial class MobileGameMenus
{
    private const string CrystalArt = "Mobile/UI/Crystals/JadeObservatory/";
    private static readonly Color CrystalGold = new(1f,.87f,.61f);
    private static readonly Color CrystalInk = new(.028f,.092f,.107f,.97f);
    private static readonly Color CrystalJade = new(.54f,.92f,.82f);
    private static readonly string[] CrystalStats = { "ATK", "HP", "Bạo kích", "ST chí mạng", "Giảm ST", "Tốc đánh" };
    private static readonly Color[] CrystalTints = { Color.white, Color.white, Color.white, Color.white, new(.63f,1f,.83f), Color.white };
    private readonly Texture2D[] crystalStones = new Texture2D[7];
    private Material crystalStoneMaterial;

    private void BindCrystalDesign(RectTransform page)
    {
        var layout = (RectTransform)page.Find("Layout");
        var oldBackground = page.Find("Painted Background");
        if (oldBackground) oldBackground.gameObject.SetActive(false);
        var backdrop = CrystalRect(page,"Thiên Đài").gameObject.AddComponent<MobileCrystalBackdrop>();
        CrystalStretch(backdrop.rectTransform);
        backdrop.transform.SetAsFirstSibling();
        backdrop.raycastTarget = false;
        backdrop.Configure(CrystalArt+"ObservatoryPortrait",CrystalArt+"Observatory");
        var caveMaterial = GameResources.Load<Material>(CrystalArt+"Cave Currents");
        if (caveMaterial)
        {
            var caveFlow = CrystalImage(page,"Luồng linh khí trong động");
            caveFlow.material = caveMaterial;
            CrystalStretch(caveFlow.rectTransform);
            caveFlow.transform.SetSiblingIndex(1);
        }

        EnsureCrystalStoneArt();
        var title = layout.Find("Title");
        if (title) title.gameObject.SetActive(false);
        var headingArt = GameResources.Load<Texture2D>(CrystalArt+"Huyen Tinh Title");
        if (headingArt)
        {
            var heading = CrystalImage(layout,"Sprite Huyền Tinh",headingArt);
            CrystalPlace(heading.rectTransform,215,-68,224,224f*headingArt.height/headingArt.width);
        }
        else
        {
            var heading = CrystalLabel(layout,"Huyền Tinh",34,CrystalGold);
            CrystalPlace(heading.rectTransform,215,-68,224,58);
        }
        var underline = CrystalImage(layout,"Đường viền tiêu đề");
        underline.color = new Color(.72f,.57f,.32f,.85f);
        CrystalPlace(underline.rectTransform,215,-104,140,1);
        var backArtwork = layout.Find("Back Artwork") as RectTransform;
        var back = Page<Button>(page,"Back");
        if (backArtwork)
        {
            CrystalPlace(backArtwork,53,-43,84,64,new Vector2(.5f,.75f));
            CrystalPlace((RectTransform)back.transform,53,-40,88,42);
            var backFeedback = back.GetComponent<MobileUIFeedback>();
            if (backFeedback) backFeedback.visual = backArtwork;
        }
        else CrystalStyleButton(back,"‹  Quay lại",53,-40,88,36);

        var formation = Page<RectTransform>(page,"Crystal Array");
        var oldFormation = formation.GetComponent<RawImage>();
        if (oldFormation) oldFormation.enabled = false;
        foreach (Transform child in formation)
            if (!child.name.StartsWith("Socket ",System.StringComparison.Ordinal))
                child.gameObject.SetActive(false);
        CrystalPlace(formation,215,-301,374,374);
        var flow = CrystalImage(formation,"Trận bàn linh quang",GameResources.Load<Texture2D>(CrystalArt+"Astrolabe"));
        CrystalStretch(flow.rectTransform);
        flow.material = GameResources.Load<Material>(CrystalArt+"Jade Flow");
        flow.enabled = flow.texture && flow.material && flow.material.HasProperty("_Flow");
        flow.transform.SetAsFirstSibling();

        for (int i = 0; i < CrystalStats.Length; i++)
        {
            var socket = (RectTransform)formation.Find("Socket "+i);
            float angle = (90f-i*60f)*Mathf.Deg2Rad;
            CrystalPlace(socket,187+137*Mathf.Cos(angle),-187+137*Mathf.Sin(angle),76,88);
            var button = socket.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            var graphic = button.targetGraphic;
            if (graphic) graphic.color = Color.clear;
            var icon = socket.Find("Icon").GetComponent<RawImage>();
            icon.material = crystalStoneMaterial;
            CrystalPlace(icon.rectTransform,38,-40,76,76);
            icon.raycastTarget = false;
            var caption = socket.Find("Caption").GetComponent<Text>();
            var badge = CrystalImage(socket,"Nền chỉ số");
            badge.color = new Color(.015f,.055f,.07f,.96f);
            CrystalPlace(badge.rectTransform,38,-82,110,20);
            CrystalPlace(caption.rectTransform,38,-82,108,20);
            caption.transform.SetAsLastSibling();
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            caption.verticalOverflow = VerticalWrapMode.Overflow;
            caption.color = CrystalGold;
            caption.fontSize = 12;
            caption.raycastTarget = false;
            caption.alignment = TextAnchor.MiddleCenter;
        }

        var bagHeading = Page<Text>(page,"Bag Heading");
        bagHeading.text = "Túi Huyền Tinh";
        bagHeading.fontSize = 21;
        bagHeading.alignment = TextAnchor.MiddleLeft;
        bagHeading.color = CrystalJade;
        CrystalPlace(bagHeading.rectTransform,215,-524,366,32);
        var bag = Page<RectTransform>(page,"Crystal Bag");
        CrystalPlace(bag,28,-548,374,251,Vector2.up);
        var bagArt = bag.GetComponent<Graphic>();
        if (bagArt)
        {
            if (bagArt is RawImage raw) raw.texture = null;
            bagArt.color = new Color(.013f,.046f,.059f,.85f);
            bagArt.raycastTarget = false;
        }
        for (int i = 0; i < 24; i++)
        {
            var slot = (RectTransform)bag.Find("Gem slot "+i);
            CrystalPlace(slot,7+i%6*61,-7-i/6*60,55,55,Vector2.up);

        }

        CrystalStyleButton(Page<Button>(page,"Previous"),"‹",144,-834,45,32);
        CrystalStyleButton(Page<Button>(page,"Next"),"›",286,-834,45,32);
        var counter = Page<Text>(page,"Page");
        CrystalPlace(counter.rectTransform,215,-834,86,31);
        counter.color = CrystalGold;
        var message = Page<Text>(page,"Feedback");
        CrystalPlace(message.rectTransform,215,-881,376,40);
        message.color = CrystalJade;

        var menu = Page<RectTransform>(page,"Gem Actions");
        if (menu.GetComponent<Graphic>() is Graphic menuArt)
        {
            if (menuArt is RawImage raw) raw.texture = null;
            menuArt.color = CrystalInk;
        }
        foreach (string name in new[] { "Use","Bulk","Dismiss" })
        {
            var button = menu.Find(name).GetComponent<Button>();
            var graphic = button.targetGraphic;
            if (graphic is RawImage raw) raw.texture = null;
            if (graphic) graphic.color = new Color(.08f,.24f,.24f);
            button.transform.Find("Label").GetComponent<Text>().color = CrystalGold;
        }
    }

    private void UpdateCrystalSockets(RectTransform page)
    {
        var equipped = profile.gems?.equipped;
        for (int i = 0; i < CrystalStats.Length; i++)
        {
            int tier = equipped != null && i < equipped.Length ? equipped[i] : 0;
            var socket = page.Find("Layout/Crystal Array/Socket "+i);
            DrawCrystalStone(socket.Find("Icon").GetComponent<RawImage>(),tier > 0 ? i : -1,tier);
            var caption = socket.Find("Caption").GetComponent<Text>();
            caption.text = tier > 0 ? CrystalStats[i]+" · B"+tier : CrystalStats[i];
            caption.color = tier > 0 ? CrystalGold : CrystalJade;
        }
    }

    private void EnsureCrystalStoneArt()
    {
        if (crystalStones[0]) return;
        for (int i = 0; i < crystalStones.Length; i++)
            crystalStones[i] = GameResources.Load<Texture2D>(CrystalArt+"Stone"+(i == 4 ? 5 : i));
        crystalStoneMaterial = GameResources.Load<Material>(CrystalArt+"Socket Cut");
    }

    private void DrawCrystalStone(RawImage icon,int type,int tier)
    {
        int index = type >= 0 && type < CrystalTints.Length ? type : 6;
        EnsureCrystalStoneArt();
        icon.material = crystalStoneMaterial;
        icon.uvRect = new Rect(0,0,1,1);
        icon.texture = crystalStones[index];
        if(index<6)
        {
            var definition=MobileItemDefinition.Find($"gem-{index}-{tier}");
            if(definition && definition.sprite)SetItemSprite(icon,definition.sprite);
        }
        icon.enabled = icon.texture || crystalStoneMaterial;
        icon.color = index == 6 ? Color.white : CrystalTints[index];
    }

    private static RectTransform CrystalRect(Transform parent,string name)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        return rect;
    }

    private static RawImage CrystalImage(Transform parent,string name,Texture texture = null)
    {
        var image = CrystalRect(parent,name).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    private static Text CrystalLabel(Transform parent,string value,int size,Color color)
    {
        var label = CrystalRect(parent,value).gameObject.AddComponent<MobileSharpText>();
        label.font = GameResources.Load<Font>("Shared/Cultivation/Fonts/CombatPower-SerifBold");
        if (!label.font) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = value;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static void CrystalStyleButton(Button button,string caption,float x,float y,float w,float h)
    {
        CrystalPlace((RectTransform)button.transform,x,y,w,h);
        var graphic = button.targetGraphic;
        if (graphic is RawImage raw) raw.texture = null;
        if (graphic is Image image) image.sprite = null;
        if (graphic) graphic.color = CrystalInk;
        var trim = button.gameObject.AddComponent<Outline>();
        trim.effectColor = new Color(.69f,.54f,.30f,.85f);
        trim.effectDistance = new Vector2(1,-1);
        foreach (Transform child in button.transform) child.gameObject.SetActive(false);
        var label = CrystalLabel(button.transform,caption,caption.Length > 1 ? 13 : 23,CrystalGold);
        CrystalStretch(label.rectTransform);
    }

    private static void CrystalStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void CrystalPlace(RectTransform rect,float x,float y,float w,float h,Vector2? pivot = null)
    {
        rect.anchorMin = rect.anchorMax = Vector2.up;
        rect.pivot = pivot ?? new Vector2(.5f,.5f);
        rect.anchoredPosition = new Vector2(x,y);
        rect.sizeDelta = new Vector2(w,h);
    }
}
