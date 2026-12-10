using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public sealed partial class MobileGameMenus {
 void UpdateCrystalBag(RectTransform page){
  var items=new List<GemItem>();foreach(var gem in profile.gems?.items??Array.Empty<GemItem>())if(gem.count>0)items.Add(gem);
  int pages=Mathf.Max(1,Mathf.CeilToInt(items.Count/24f)),number=Mathf.Clamp(PageNumber("Crystals"),0,pages-1);scenePageNumbers["Crystals"]=number;
  Page<Text>(page,"Page").text=(number+1)+" / "+pages;Page<Button>(page,"Previous").interactable=number>0;Page<Button>(page,"Next").interactable=number<pages-1;
  MobileUIPanelMotion.SetVisible(Page<RectTransform>(page,"Viewport").gameObject,false);MobileUIPanelMotion.SetVisible(Page<RectTransform>(page,"Empty").gameObject,false);MobileUIPanelMotion.SetVisible(Page<RectTransform>(page,"Unequip").gameObject,false);
  var menu=page.Find("Layout/Gem Actions");if(menu)MobileUIPanelMotion.SetVisible(menu.gameObject,false);
  for (int i=0;i<24;i++)
  {
   var slot=page.Find("Layout/Crystal Bag/Gem slot "+i);
   int index=number*24+i;
   var gem=index<items.Count ? items[index] : null;
   var gemDef=gem==null?null:MobileItemDefinition.Find($"gem-{gem.type}-{gem.tier}");
   ApplyItemRarity(slot,gemDef?gemDef.tier:gem?.tier??0);
   var icon=(slot.Find("Item Icon")??slot.Find("Icon")).GetComponent<RawImage>();
   MobileUIPanelMotion.SetVisible(icon.gameObject,gem!=null);
   if(gem!=null)DrawCrystalStone(icon,gem.type,gem.tier);
   slot.Find("Stack").GetComponent<Text>().text=gem!=null ? "×"+gem.count : "";
   var button=slot.GetComponent<Button>();
   button.onClick.RemoveAllListeners();
   button.interactable=gem!=null;
   if(gem!=null)button.onClick.AddListener(()=>ShowCrystalActions(page,gem,(RectTransform)slot));
  }
 }
 void ShowCrystalActions(RectTransform page,GemItem gem,RectTransform anchor)
 {
  if(!busy)InspectBagItem(page.Find("Layout"),new Entry{name=gem.name,image=gem.image,gem=gem,amount=gem.count});
 } void UpdateEquipmentBag(RectTransform page){
  var items=new List<ArmorItem>();foreach(var armor in profile.armor?.items??Array.Empty<ArmorItem>())if(armor.stored>0)items.Add(armor);
  int stones=page.name=="Enhancement"?(bag?.items?.enhanceStone??0):0;bool hasStoneSlot=stones>0;if(hasStoneSlot)items.Insert(0,null);string bagKey=page.name;int pages=Mathf.Max(1,Mathf.CeilToInt(items.Count/24f)),number=Mathf.Clamp(PageNumber(bagKey),0,pages-1);scenePageNumbers[bagKey]=number;
  Page<Text>(page,"Page").text=(number+1)+" / "+pages;Page<Button>(page,"Previous").interactable=number>0;Page<Button>(page,"Next").interactable=number<pages-1;
  var menu=page.Find("Layout/Equipment Actions");if(menu)MobileUIPanelMotion.SetVisible(menu.gameObject,false);
  for(int i=0;i<24;i++){var slot=page.Find("Layout/Equipment Bag/Equipment slot "+i);if(!slot)continue;int index=number*24+i;var item=index<items.Count?items[index]:null;bool stone=hasStoneSlot&&index==0;var def=item!=null?Definition(new Entry{armor=item,image=item.image}):stone?MobileItemDefinition.Find("enhanceStone"):null;ApplyItemRarity(slot,def?def.tier:item?.tier??0);var icon=slot.Find("Item Icon");if(icon){MobileUIPanelMotion.SetVisible(icon.gameObject,item!=null||stone);var art=icon.GetComponent<RawImage>();if(def && def.sprite){SetItemSprite(art,def.sprite);art.enabled=true;}else SceneArt(art,stone?"EnhancementStone":item?.image);}slot.Find("Stack").GetComponent<Text>().text=stone?"×"+stones:item!=null?(page.name=="Enhancement"?"×"+item.stored:"B"+item.tier+"  ×"+item.stored):"";var b=slot.GetComponent<Button>();b.onClick.RemoveAllListeners();b.interactable=item!=null||stone;if(stone){b.onClick.AddListener(()=>{ItemInformation(page.Find("Layout"),new Entry{key="enhanceStone",name="Đá cường hóa",amount=stones},("Đóng",null,true));});}if(item!=null){var selected=item;var anchor=slot as RectTransform;b.onClick.AddListener(()=>ShowEquipmentActions(page,selected,anchor));}}
 }
 void ShowEquipmentActions(RectTransform page,ArmorItem item,RectTransform anchor)
 {
  if(!busy)InspectBagItem(page.Find("Layout"),new Entry{name=item.name,image=item.image,armor=item,amount=item.stored});
 } Texture2D actionButtonTexture;
 void FitPageBagMenu(RectTransform menu,string itemName)
 {
  menu.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,150);
  menu.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,164);
  menu.localScale=Vector3.one;
  if(!actionButtonTexture)actionButtonTexture=GameResources.Load<Texture2D>("Mobile/UI/Inventory/ItemActionJade");
  var heading=menu.Find("Item Name") as RectTransform;
  if(!heading)
  {
   heading=Instantiate((RectTransform)menu.Find("Use/Label"),menu,false);
   heading.name="Item Name";
  }
  heading.anchorMin=new Vector2(0,1);
  heading.anchorMax=Vector2.one;
  heading.pivot=new Vector2(.5f,1);
  heading.anchoredPosition=new Vector2(0,-5);
  heading.sizeDelta=new Vector2(-14,34);
  var title=heading.GetComponent<Text>();
  title.font=GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-Bold");
  title.alignment=TextAnchor.MiddleCenter;
  title.resizeTextForBestFit=true;
  title.resizeTextMinSize=9;
  title.resizeTextMaxSize=14;
  title.horizontalOverflow=HorizontalWrapMode.Wrap;
  title.color=new Color(1,.86f,.60f);
  title.raycastTarget=false;
  title.text=itemName;
  string[] keys={"Use","Bulk","Dismiss"};
  for(int i=0;i<keys.Length;i++)
  {
   var row=(RectTransform)menu.Find(keys[i]);
   row.anchorMin=new Vector2(0,1);
   row.anchorMax=Vector2.one;
   row.pivot=new Vector2(.5f,1);
   row.anchoredPosition=new Vector2(0,-40-i*39);
   row.sizeDelta=new Vector2(-14,36);
   row.localScale=Vector3.one;
   var button=row.GetComponent<Button>();
   if(!row.Find("Jade Face") && actionButtonTexture)
   {
    var face=new GameObject("Jade Face",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
    face.rectTransform.SetParent(row,false);
    face.rectTransform.SetAsFirstSibling();
    face.rectTransform.anchorMin=Vector2.zero;
    face.rectTransform.anchorMax=Vector2.one;
    face.rectTransform.offsetMin=face.rectTransform.offsetMax=Vector2.zero;
    face.texture=actionButtonTexture;
    face.raycastTarget=false;
    var background=row.GetComponent<Graphic>();
    if(background)background.color=Color.clear;
    button.targetGraphic=face;
   }
   var label=(RectTransform)row.Find("Label");
   label.anchorMin=Vector2.zero;
   label.anchorMax=Vector2.one;
   label.offsetMin=new Vector2(5,1);
   label.offsetMax=new Vector2(-5,-1);
   label.localScale=Vector3.one;
   label.GetComponent<Text>().alignment=TextAnchor.MiddleCenter;
  }
 }
}
