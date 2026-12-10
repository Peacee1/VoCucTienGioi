using UnityEngine;
using UnityEngine.UI;

public sealed class MountGalleryLayout : MonoBehaviour
{
    RectTransform root, viewport, content, stage;
    RawImage landscape, subject;
    RectTransform captionPlate, statsPlate;
    Texture2D collectionPanel;
    Material shimmer;
    Vector2 lastSize, lastBackgroundSize;
    RectTransform page;
    int lastCount;

    Vector2 footOffset;

    public void Bind(Vector2 previewFootOffset = default)
    {
        footOffset = previewFootOffset;
        if (!root)
        {
            root = (RectTransform)transform;
            page = root.parent.parent as RectTransform;
            viewport = (RectTransform)root.Find("Viewport");
            content = (RectTransform)viewport.Find("Content");
            stage = (RectTransform)root.Find("Inspector");
            subject = stage.Find("Icon").GetComponent<RawImage>();
            var background = new GameObject("Đài triệu hồi", typeof(RectTransform), typeof(RawImage));
            var layout = root.parent;
            background.transform.SetParent(page, false);
            background.transform.SetSiblingIndex(layout.GetSiblingIndex());
            landscape = background.GetComponent<RawImage>();
            landscape.raycastTarget = false;
            landscape.texture = GameResources.Load<Texture2D>("Mobile/UI/Mounts/SummoningCourt");
            collectionPanel = GameResources.Load<Texture2D>("Mobile/UI/Mounts/MountCollectionJade");
            var oldPanel = stage.GetComponent<Graphic>();
            if (oldPanel) oldPanel.enabled = false;
            var plate = new GameObject("Bảng thuộc tính", typeof(RectTransform), typeof(RawImage));
            captionPlate = (RectTransform)plate.transform;
            captionPlate.SetParent(stage,false);
            captionPlate.SetAsFirstSibling();
            var fill = plate.GetComponent<RawImage>();
            fill.texture = GameResources.Load<Texture2D>("Mobile/UI/Mounts/MountInfoPlaque");
            fill.uvRect = new Rect(0f, .10f, 1f, .81f);
            fill.raycastTarget = false;
            var stats = new GameObject("Bảng chỉ số", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            statsPlate = stats.rectTransform;
            statsPlate.SetParent(stage, false);
            statsPlate.SetAsFirstSibling();
            stats.texture = GameResources.Load<Texture2D>("Mobile/UI/Mounts/MountStatsJade");
            stats.raycastTarget = false;
            var shader = GameResources.Load<Shader>("Mobile/UI/Mounts/MountCourt");
            if (shader) landscape.material = shimmer = new Material(shader);
            var rect = landscape.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        Arrange();
    }

    void LateUpdate()
    {
        if (root && (AvailableSize() != lastSize || landscape.rectTransform.rect.size != lastBackgroundSize || content.childCount != lastCount)) Arrange();
    }

    static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    Vector2 AvailableSize()
    {
        if (!page) return root.rect.size;
        Vector3 span = root.InverseTransformVector(page.TransformVector(page.rect.size));
        return new Vector2(Mathf.Abs(span.x), root.rect.height);
    }

    void Arrange()
    {
        lastSize = AvailableSize();
        lastBackgroundSize = landscape.rectTransform.rect.size;
        lastCount = content.childCount;
        float w = lastSize.x - 32f;
        float available = lastSize.y - 142f;
        if (w < 80 || available < 120) return;
        float left = (root.rect.width - w) * .5f;
        float stageTop = 113f;
        float stageHeight = Mathf.Clamp(available * .54f, 165f, 465f);
        if (landscape.texture)
        {
            Vector2 size = landscape.rectTransform.rect.size;
            float imageAspect = (float)landscape.texture.width / landscape.texture.height;
            float ratio = size.x / Mathf.Max(1, size.y) / imageAspect;
            float u = Mathf.Min(1, ratio), v = Mathf.Min(1, 1 / ratio);
            landscape.uvRect = new Rect((1-u)/2, (1-v)/2, u, v);
        }

        float caption = Mathf.Min(96, stageHeight * .34f);
        // The painted landing disc is centered at 47.8% of the source height from the bottom.
        Rect crop = landscape.uvRect;
        RectTransform backdrop = landscape.rectTransform;
        float discY = Mathf.InverseLerp(crop.yMin, crop.yMax, .478f);
        Vector2 discLocal = Rect.NormalizedToPoint(backdrop.rect, new Vector2(.5f, discY));
        float ground = root.rect.yMax - root.InverseTransformPoint(backdrop.TransformPoint(discLocal)).y - stageTop;
        float maxWidth = Mathf.Min(w * .62f, (w * .5f - 4f) / (.5f + Mathf.Abs(footOffset.x)));
        float previewHeight = Mathf.Max(1, ground * .82f);
        float tailSpace = Mathf.Min(60f, previewHeight * .25f);
        float maxHeight = footOffset.y > 0 ? Mathf.Min(previewHeight, tailSpace / footOffset.y) : previewHeight;
        float statsWidth = Mathf.Min(Mathf.Clamp(w * .24f, 102f, 158f), w * .32f, ground / 1.5f);
        float statsLeft = w - statsWidth;
        maxWidth = Mathf.Min(maxWidth, (statsLeft - w * .5f - 4f) / (.5f - footOffset.x));
        FitImage(subject, w * .5f, 0, maxWidth, maxHeight);
        var iconRect = subject.rectTransform;
        var iconSize = iconRect.rect.size;
        iconRect.anchoredPosition = new Vector2(w * .5f - iconSize.x * (.5f + footOffset.x),
            iconSize.y * (1f - footOffset.y) - ground);
        float display = ground + tailSpace + 8f;
        stageHeight = display + caption;
        Place(stage, left, stageTop, w, stageHeight);
        Place(viewport, left, stageTop + stageHeight + 8, w, Mathf.Max(1, available - stageHeight + 6));
        float nameWidth = Mathf.Min(w, caption * 4.2f);
        float rowLeft = (w - nameWidth) * .5f;
        float statsHeight = statsWidth * 1.5f;
        float statsTop = Mathf.Clamp(ground * .64f - statsHeight * .5f, 0f, ground - statsHeight);
        Place(captionPlate, rowLeft, display, nameWidth, caption);
        Place(statsPlate, statsLeft, statsTop, statsWidth, statsHeight);
        statsPlate.localRotation = Quaternion.identity;
        SetLabel(stage, "Name", rowLeft + nameWidth*.15f, display + caption*.13f, nameWidth*.70f, caption*.42f, 23, TextAnchor.MiddleCenter);
        SetLabel(stage, "Stars", rowLeft + nameWidth*.15f, display + caption*.55f, nameWidth*.70f, caption*.28f, 15, TextAnchor.MiddleCenter);
        SetLabel(stage, "Stats", statsLeft + statsWidth*.105f, statsTop + statsHeight*.27f, statsWidth*.79f, statsHeight*.53f, 13, TextAnchor.UpperLeft);

        int columns = w >= 710 ? 2 : 1;
        float slot = (w - (columns-1)*12)/columns;
        const float cardHeight = 182f;
        for (int i=0; i<lastCount; i++)
        {
            var card=(RectTransform)content.GetChild(i);
            card.localScale = Vector3.one;
            Place(card,(i%columns)*(slot+12),(i/columns)*(cardHeight+8),slot,cardHeight);
            var panel=card.GetComponent<RawImage>();
            if (panel && collectionPanel)
            {
                panel.texture = collectionPanel;
                panel.uvRect = new Rect(0, 0, 1, 1);
                panel.color = Color.white;
            }
            SetLabel(card,"Name",12,4,slot-124,27,19,TextAnchor.MiddleLeft);
            SetLabel(card,"Status",12,29,slot-124,20,13,TextAnchor.MiddleLeft);
            Place((RectTransform)card.Find("Equip"),slot-108,11,99,29);
            SetLabel(card.Find("Equip"),"Label",2,0,95,29,13,TextAnchor.MiddleCenter);
            float width=(slot-16)/4;
            for(int m=0;m<4;m++)
            {
                var cell=(RectTransform)card.Find("Member "+m);
                if(!cell) continue;
                Place(cell,8+m*width,53,width,125);
                var icon=cell.Find("Icon").GetComponent<RawImage>();
                bool lotus = card.name == "Set 5" || card.name == "Set 6";
                FitImage(icon,width/2,lotus ? 19 : 35,width-10,lotus ? 36 : 65);
                SetLabel(cell,"Name",1,lotus ? 38 : 68,width-2,lotus ? 20 : 26,14,TextAnchor.MiddleCenter);
                SetLabel(cell,"Stars",2,lotus ? 60 : 94,width-4,lotus ? 60 : 27,12,TextAnchor.MiddleCenter);
                var line=(RectTransform)cell.Find("Selected");
                if(line) Place(line,8,122,width-16,2);
            }
        }
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.CeilToInt((float)lastCount/columns)*(cardHeight+8));
    }

    static void FitImage(RawImage image,float x,float y,float maxWidth,float maxHeight)
    {
        if(!image.texture) return;
        float aspect=image.texture.width*image.uvRect.width/(image.texture.height*image.uvRect.height);
        float h=Mathf.Min(maxHeight,maxWidth/aspect);
        Place(image.rectTransform,x-h*aspect/2,y-h/2,h*aspect,h);
    }

    static void SetLabel(Transform holder,string child,float x,float y,float w,float h,int size,TextAnchor align)
    {
        var label=holder.Find(child).GetComponent<Text>();
        Place(label.rectTransform,x,y,w,h);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.alignment=align;
        label.resizeTextForBestFit=true;
        label.resizeTextMinSize=10;
        label.resizeTextMaxSize=size;
        label.fontSize=size;
        if(holder.name=="Inspector")
        {
            label.color=child=="Stars"?new Color(.65f,.93f,.86f):new Color(1,.88f,.65f);
            var shadow=label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(.015f,.025f,.055f,.95f);
        }
    }

    void OnDestroy() { if (shimmer) Destroy(shimmer); }
}
