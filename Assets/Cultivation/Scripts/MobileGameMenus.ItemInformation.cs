using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MobileGameMenus
{
    RectTransform itemInfoOverlay;

    static MobileItemDefinition Definition(Entry e)
    {
        string id=e.gem!=null ? $"gem-{e.gem.type}-{e.gem.tier}" : e.key;
        if(e.armor!=null || (id!=null && id.StartsWith("gear-",StringComparison.Ordinal)))
            id=System.IO.Path.GetFileNameWithoutExtension(e.image);
        if(id=="spiritShopRootStone")id="spiritRootStone";
        if(id!=null && id.StartsWith("copper",StringComparison.Ordinal))id="copper";
        return MobileItemDefinition.Find(id);
    }

    static int ItemTier(Entry e,MobileItemDefinition def) =>
        def ? def.tier : e.armor?.tier ?? e.gem?.tier ?? Mathf.Max(1,ConsumableRarityTier(e.key));

    static string ItemDescription(Entry e,MobileItemDefinition def)
    {
        if(!string.IsNullOrWhiteSpace(e.description))return e.description;
        string desc=def ? def.description : "";
        if(e.armor!=null){
            string unit=e.armor.percent?"%":"";
            return $"{desc}\nCông +{e.armor.attack}{unit} · Máu +{e.armor.health}{unit}".Trim();
        }
        if(e.gem!=null){
            float value=e.gem.percent ? e.gem.value*100 : e.gem.value;
            return $"{desc}\n{e.gem.stat} +{value:0.##}{(e.gem.percent?"%":"")}".Trim();
        }
        return desc;
    }

    static void SetItemSprite(RawImage icon,Sprite sprite)
    {
        var texture=sprite.texture;
        if(MobileEquipmentIconFit.Apply(icon,texture))return;
        var rect=sprite.textureRect;
        icon.texture=texture;
        icon.uvRect=new Rect(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height);
    }

    void CloseItemInfo()
    {
        if(!itemInfoOverlay)return;
        itemInfoOverlay.gameObject.SetActive(false);
        Destroy(itemInfoOverlay.gameObject);
        itemInfoOverlay=null;
    }

    void ItemInformation(Transform host,Entry e,params (string label, Action action, bool enabled)[] actions)
    {
        if(!itemActions || !host)return;
        CloseItemInfo();
        var def=Definition(e);
        var overlay=itemInfoOverlay=CrystalRect(host,"Thông tin vật phẩm");
        CrystalStretch(overlay);
        var shade=overlay.gameObject.AddComponent<Image>();
        shade.color=new Color(0,.03f,.04f,.52f);
        var outside=overlay.gameObject.AddComponent<Button>();
        outside.transition=Selectable.Transition.None;
        outside.onClick.AddListener(CloseItemInfo);
        var card=Instantiate(itemActions,overlay,false);
        card.name="Khung thông tin vật phẩm";
        MobileUIPanelMotion.SetVisible(card.gameObject,true,true);
        var blocker=card.gameObject.GetComponent<Button>()??card.gameObject.AddComponent<Button>();
        blocker.transition=Selectable.Transition.None;
        var surface=card.GetComponent<Graphic>();
        if(surface)surface.raycastTarget=true;
        card.anchorMin=card.anchorMax=card.pivot=new Vector2(.5f,.5f);
        card.anchoredPosition=Vector2.zero;
        FitPageBagMenu(card,def && e.armor==null && e.gem==null && e.key==def.name ? def.displayName : e.name);
        int count=actions.Length;
        int h=156+count*39;
        card.sizeDelta=new Vector2(260,h);
        var frame=CrystalImage(card,"Khung bậc");
        CrystalPlace(frame.rectTransform,40,-61,50,50);
        ApplyItemRarity(frame.transform,ItemTier(e,def));
        var icon=CrystalImage(frame.transform,"Icon");
        CrystalStretch(icon.rectTransform);
        icon.rectTransform.offsetMin=new Vector2(5,5);
        icon.rectTransform.offsetMax=new Vector2(-5,-5);
        if(e.gem!=null)DrawCrystalStone(icon,e.gem.type,e.gem.tier);
        else if(def && def.sprite)SetItemSprite(icon,def.sprite);
        else if(def && def.icon)icon.texture=def.icon;
        else SceneArt(icon,e.image);
        string type=def ? def.itemType : BagGroupName(GroupOf(e));
        var meta=CrystalLabel(card,$"{type} · Bậc {ItemTier(e,def)}",13,CrystalGold);
        CrystalPlace(meta.rectTransform,158,-61,173,48);
        var description=CrystalLabel(card,ItemDescription(e,def),13,Color.white);
        CrystalPlace(description.rectTransform,130,-116,232,60);
        description.horizontalOverflow=HorizontalWrapMode.Wrap;
        description.resizeTextForBestFit=true;
        description.resizeTextMinSize=10;description.resizeTextMaxSize=13;
        if(count==4)Instantiate(card.Find("Bulk"),card,false).name="Merge";
        string[] rows=count==4?new[]{"Use","Bulk","Merge","Dismiss"}:new[]{"Use","Bulk","Dismiss"};
        for(int i=0;i<rows.Length;i++){
            var button=card.Find(rows[i]).GetComponent<Button>();
            button.gameObject.SetActive(i<count);
            if(i>=count)continue;
            var action=actions[i];
            ((RectTransform)button.transform).anchoredPosition=new Vector2(0,-148-i*39);
            button.GetComponentInChildren<Text>(true).text=action.label;
            button.interactable=action.enabled;
            button.onClick=new Button.ButtonClickedEvent();
            button.onClick.AddListener(()=>{CloseItemInfo();action.action?.Invoke();});
        }
    }

    void InspectBagItem(Transform host,Entry e)
    {
        selectedNativeItem=e;
        var actions=new System.Collections.Generic.List<(string,Action,bool)>();
        if(e.key=="sectTransfer"){
            e.description="Dùng tại Tông Môn → Danh sách tu sĩ → Đổi tông môn. Mỗi lần chuyển cần 1 thẻ.";
            actions.Add(("Bỏ đi",DiscardNativeItem,!busy));
            actions.Add(("Đóng",null,true));
        }else if(GroupOf(e)!=BagGroup.Material || e.key=="enhanceStone"){
            actions.Add((BagAction(e),()=>NativeItemAction(false),!busy));
            if(e.armor!=null || e.gem!=null || CanBulkItem(e)){
                actions.Add((e.armor!=null||e.gem!=null?"Ghép":"Dùng nhiều",()=>{
                    if(e.armor!=null)StartCoroutine(MergeAllTier(true,0,e.armor.tier));
                    else if(e.gem!=null)StartCoroutine(MergeAllTier(false,e.gem.type,e.gem.tier));
                    else ShowOpenQuantity(e);
                },!busy&&CanBulkItem(e)));
            }
            int tier=Array.IndexOf(MountChestKeys,e.key);
            if(tier>=0 && tier<MountChestKeys.Length-1)
                actions.Add(("Ghép",()=>ShowOpenQuantity(e,true),!busy && e.amount>=2));
            actions.Add(("Bỏ đi",DiscardNativeItem,!busy));
        }else actions.Add(("Đóng",null,true));
        ItemInformation(host,e,actions.ToArray());
    }
}
