using Screen = UnityEngine.Device.Screen;
using System;

using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.UI;



public sealed partial class MobileGameMenus

{

 int bagPage;string bagFilter="Tất cả";
 RectTransform nativeBag,nativeDesign;Transform nativePopup;RectTransform itemActions;Transform bulkPopup;

 BagGroup? consumableGroup;
 RectTransform bagTypeMenu;
 readonly HashSet<string> loadingBagIcons = new();

 void BuildBagTypeMenu()
 {
  var template=Native<Button>("Filter Tiêu hao");
  bagTypeMenu=new GameObject("Chọn loại vật phẩm",typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<RectTransform>();
  bagTypeMenu.SetParent(nativeDesign,false);
  bagTypeMenu.anchorMin=Vector2.zero;bagTypeMenu.anchorMax=Vector2.one;
  bagTypeMenu.offsetMin=bagTypeMenu.offsetMax=Vector2.zero;
  bagTypeMenu.GetComponent<Image>().color=new Color(0,0,0,.45f);
  bagTypeMenu.GetComponent<Button>().onClick.AddListener(()=>bagTypeMenu.gameObject.SetActive(false));
  BagGroup?[] options={null,BagGroup.Training,BagGroup.Chest,BagGroup.Material,BagGroup.Card};
  for(int i=0;i<options.Length;i++)
  {
   var group=options[i];
   var choice=Instantiate(template,bagTypeMenu);
   var rect=(RectTransform)choice.transform;
   rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
   rect.sizeDelta=new Vector2(188,42);rect.anchoredPosition=new Vector2(0,96-i*48);
   var label=choice.GetComponentInChildren<Text>();
   var labelRect=label.rectTransform;
   labelRect.anchorMin=Vector2.zero;
   labelRect.anchorMax=Vector2.one;
   labelRect.pivot=new Vector2(.5f,.5f);
   labelRect.offsetMin=new Vector2(16,0);
   labelRect.offsetMax=new Vector2(-16,0);
   label.alignment=TextAnchor.MiddleCenter;
   label.horizontalOverflow=HorizontalWrapMode.Overflow;
   label.text=group.HasValue?BagGroupName(group.Value):"Tất cả tiêu hao";
   choice.onClick=new Button.ButtonClickedEvent();
   choice.onClick.AddListener(()=>{
    consumableGroup=group;bagFilter="Tiêu hao";bagPage=0;
    bagTypeMenu.gameObject.SetActive(false);ShowNativeInventory();
   });
  }
  bagTypeMenu.gameObject.SetActive(false);
 }

 readonly Button[] bagSlots = new Button[64];
 readonly RawImage[] bagIcons = new RawImage[64];
 readonly Text[] bagStacks = new Text[64];
 readonly int[] bagFrameTiers = new int[64];

 enum BagGroup { Training, Chest, Material, Card, Armor, Gem }
 static BagGroup GroupOf(Entry item)
 {
  if(item.armor!=null)return BagGroup.Armor;
  if(item.gem!=null)return BagGroup.Gem;
  return item.key switch {
   "ten" or "twenty" or "day" or "pill" => BagGroup.Training,
   "shardGiaoLong" or "shardNganSuongHo" or "shardLoiVanKyLan" or "shardCuuTieuThanhLoan" or "shardHuyenMinhLinhQuy" or "shardThietDan" => BagGroup.Material,
   "herbTuLinhThao" or "herbKimLoSam" or "herbXichDiemChi" or "herbDiaMachDang" or "herbNguyetHoaLien" or "seedTuLinhThao" or "seedKimLoSam" or "seedXichDiemChi" or "seedDiaMachDang" or "seedNguyetHoaLien" or "enhanceStone" => BagGroup.Material,
   "retainerOuterTicket" or "retainerInnerTicket" or "retainerEliteTicket" or "tongQuanUyenInvite" => BagGroup.Card,
   "sectTransfer" => BagGroup.Card,
   _ => BagGroup.Chest
  };
 }
 static string BagGroupName(BagGroup group) => group switch {
  BagGroup.Training => "Đan tu luyện", BagGroup.Chest => "Hộp và rương",
  BagGroup.Material => "Nguyên liệu", BagGroup.Card => "Thẻ và vé",
  BagGroup.Armor => "Trang bị", _ => "Huyền tinh"
 };
 static string BagAction(Entry item) => GroupOf(item) switch {
  BagGroup.Armor => "Mặc", BagGroup.Gem => "Khảm", BagGroup.Material => item.key=="enhanceStone"?"Cường hóa":"Xem",
  BagGroup.Card => item.key=="sectTransfer"?"Chuyển tông":"Chiêu mộ", BagGroup.Training => "Dùng",
  _ => item.key=="outfitChoice"?"Chọn ngoại trang":"Mở"
 };

 Entry[] nativeEntries=new Entry[64];Entry selectedNativeItem;

 T Native<T>(string path) where T:Component
 {
  if(bulkPopup&&(path=="Item Details/Quantity"||path=="Item Details/Max"||path.StartsWith("Item Details/Primary")))path="Bulk Popup/"+path.Substring("Item Details/".Length);
  if(path.StartsWith("Item Details/")&&nativePopup)path=nativePopup.name+path.Substring("Item Details".Length);
  var target=nativeDesign?nativeDesign.Find(path):null;
  if(!target)throw new InvalidOperationException("Missing native inventory UI: "+path);
  var component=target.GetComponent<T>();
  if(!component)throw new InvalidOperationException("Missing "+typeof(T).Name+" at inventory UI: "+path);
  return component;
 }

 void BindNativeInventory()

 {

  foreach(var r in Resources.FindObjectsOfTypeAll<RectTransform>())if(r.name=="Inventory Scene Panel"&&r.gameObject.scene.IsValid()){nativeBag=r;break;}

  if(!nativeBag)return;

  nativeDesign=(RectTransform)nativeBag.Find("Inventory Layout");nativePopup=nativeDesign.Find("Item Details")??nativeDesign.Find("Item Popup");
  if(!nativePopup){Debug.LogError("Inventory item details panel is missing from the scene.");return;}

  var back=Native<Button>("Back button hit area");back.onClick.RemoveAllListeners();back.onClick.AddListener(CloseSceneScreens);back.interactable=true;back.transform.SetAsLastSibling();
  var hit=back.targetGraphic;if(hit)hit.raycastTarget=true;

  string[] filters={"Tất cả","Trang bị","Tiêu hao","Huyền tinh"};

  BuildBagTypeMenu();
  foreach(string f in filters)Native<Button>("Filter "+f).onClick.AddListener(()=>{
   if(f=="Tiêu hao"){bagTypeMenu.SetAsLastSibling();bagTypeMenu.gameObject.SetActive(true);return;}
   bagFilter=f;bagPage=0;ShowNativeInventory();
  });

  Native<Button>("Trước").onClick.AddListener(()=>{bagPage--;ShowNativeInventory();});

  Native<Button>("Sau").onClick.AddListener(()=>{bagPage++;ShowNativeInventory();});

  var template=Native<RectTransform>("Inventory slot 0");
  BindInventorySlotGrid(template, "Crystals", "Crystal Bag", "Gem slot ");
  BindInventorySlotGrid(template, "Enhancement", "Equipment Bag", "Equipment slot ");

  for(int i=0;i<bagSlots.Length;i++)
  {
   int slot=i;
   var button=bagSlots[i]=Native<Button>("Inventory slot "+i);
   bagIcons[i]=button.transform.Find("Item Icon").GetComponent<RawImage>();
   bagStacks[i]=button.transform.Find("Stack").GetComponent<Text>();
   bagFrameTiers[i]=int.MinValue;
   button.onClick.AddListener(()=>{
    if(nativeEntries[slot]==null||busy)return;

    ShowNativeItem(nativeEntries[slot]);
   });
  }

  BindOpenItemsModal();
  itemActions=nativeDesign.Find("Item Actions") as RectTransform;
  if(itemActions)MobileUIPanelMotion.SetVisible(itemActions.gameObject,false,true);
  // Inline item details do not need a Close button.

  Native<Button>("Item Details/Max").onClick.AddListener(()=>Native<InputField>("Item Details/Quantity").text=selectedNativeItem?.amount.ToString()??"1");

  Native<Button>("Item Details/Primary").onClick.AddListener(()=>NativeItemAction(false));

  Native<Button>("Item Details/Secondary").onClick.AddListener(()=>NativeItemAction(true));

  MobileUIPanelMotion.SetVisible(nativePopup.gameObject,false);MobileUIPanelMotion.SetVisible(nativeBag.gameObject,false);

 }

 List<Entry> InventoryEntries()

 {

  var entries=new List<Entry>();if(bag?.items!=null)for(int i=0;i<keys.Length;i++){if(keys[i].StartsWith("ghostBoat",StringComparison.Ordinal))continue;int amount=(int)typeof(Items).GetField(keys[i]).GetValue(bag.items);if(amount>0)entries.Add(new Entry{name=labels[i],image=icons[i],key=keys[i],amount=amount,index=i});}

  foreach(var a in profile?.armor?.items??Array.Empty<ArmorItem>())if(a.stored>0)entries.Add(new Entry{name=a.name+(a.enhancement>0?" +"+a.enhancement:"")+(a.stars>0?" · ★"+a.stars:""),image=a.image,amount=a.stored,armor=a});

  foreach(var g in profile?.gems?.items??Array.Empty<GemItem>())if(g.count>0)entries.Add(new Entry{name=g.name+" · Bậc "+g.tier,image=g.image,amount=g.count,gem=g});

  return entries;

 }

 Texture2D CachedArt(string key)

 {

  if(string.IsNullOrEmpty(key))return null;if(textures.TryGetValue(key,out var cached)&&cached)return cached;

  int waterIndex=key switch {"bichThuyGiao"=>0,"kimLanNgu"=>1,"huyenGiapGiai"=>2,"ngocTraiVanXa"=>3,_=>-1};
  if(waterIndex>=0){
   if(!waterPalaceArt)waterPalaceArt=GameResources.Load<WaterPalaceArt>("Mobile/UI/Mounts/WaterPalaceArt");
   if(waterPalaceArt&&waterPalaceArt.members.Length>waterIndex)return textures[key]=waterPalaceArt.members[waterIndex];
  }
  var t=(key.StartsWith("Mobile/Expedition/Mounts/",StringComparison.Ordinal)?GameResources.Load<Texture2D>(key):null)??MobileDownloadArt.Load<Texture2D>("Mobile/UI/Skills/Banners/"+key)??MobileDownloadArt.Load<Texture2D>("Mobile/UI/Portraits/"+key)??MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/"+key)??MobileDownloadArt.Load<Texture2D>("Mobile/Characters/Wings/"+key)??MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/Mounts/"+key)??MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/Equipment/"+key);

  if(t)textures[key]=t;return t;

 }

 IEnumerator LoadVisibleBagIcon(string key)
 {
  try
  {
   yield return PreloadOne(key);
   if(!nativeBag||!textures.TryGetValue(key,out var art)||!art)yield break;
   for(int i=0;i<nativeEntries.Length;i++)
   {
    if(nativeEntries[i]?.image!=key || nativeEntries[i].gem!=null)continue;
    bagIcons[i].texture=art;
    MobileUIPanelMotion.SetVisible(bagIcons[i].gameObject,true);
   }
   if(selectedNativeItem?.image==key && selectedNativeItem.gem==null)Native<RawImage>("Item Details/Icon").texture=art;
  }
  finally{loadingBagIcons.Remove(key);}
 }
 IEnumerator PreloadOne(string key)
 {
  if(!System.Text.RegularExpressions.Regex.IsMatch(key??"",@"^[A-Za-z0-9_-]{1,100}$"))yield break;
   yield return MobileRemoteTextureCache.Acquire(this,Origin+"/portraits/"+key+".webp",texture=>{if(texture)textures[key]=texture;});
 }
 void ShowNativeInventory()

 {

  if(settingsRoot)MobileUIPanelMotion.SetVisible(settingsRoot.gameObject,false);
  var inventoryCanvas=nativeBag.GetComponentInParent<Canvas>();if(inventoryCanvas){inventoryCanvas.enabled=true;inventoryCanvas.overrideSorting=true;inventoryCanvas.sortingOrder=50;}
  SetHomeChatVisible(false);
  MobileUIPanelMotion.SetVisible(panel.gameObject,false);MobileUIPanelMotion.SetVisible(nativeBag.gameObject,true);Canvas.ForceUpdateCanvases();
  var header=nativeDesign.Find("Header Tui Can Khon");if(header){var art=header.GetComponent<RawImage>();art.texture=MobileDownloadArt.Load<Texture2D>("Mobile/UI/Inventory/Header-TuiCanKhon");art.material=null;art.color=Color.white;art.enabled=art.texture;}

  MobileUILayout.Fit(nativeDesign);

  var entries=InventoryEntries();entries.RemoveAll(e=>bagFilter=="Trang bị"&&e.armor==null||bagFilter=="Tiêu hao"&&(e.key==null||(consumableGroup.HasValue&&GroupOf(e)!=consumableGroup.Value))||bagFilter=="Huyền tinh"&&e.gem==null);

  int pages=Mathf.Max(1,Mathf.CeilToInt(entries.Count/64f));bagPage=Mathf.Clamp(bagPage,0,pages-1);

  Native<Text>("Filter Tiêu hao/Label").text=bagFilter=="Tiêu hao"&&consumableGroup.HasValue?(consumableGroup.Value switch {BagGroup.Training=>"Linh đan",BagGroup.Chest=>"Hộp / rương",BagGroup.Material=>"Nguyên liệu",_=>"Thẻ"}):"Tiêu hao";
  Native<Text>("Page Top").text="Trang "+(bagPage+1)+" / "+pages;Native<Text>("Page Bottom").text=(bagPage+1)+" / "+pages;

  foreach(string f in new[]{"Tất cả","Trang bị","Tiêu hao","Huyền tinh"}){bool selected=f==bagFilter;Native<RawImage>("Filter "+f).texture=MobileDownloadArt.Load<Texture2D>("Mobile/UI/Inventory/"+(selected?"Filter-Selected":"Filter-Normal"));Native<Text>("Filter "+f+"/Label").color=selected?new Color(.22f,.13f,.035f):gold;}

  for(int i=0;i<64;i++)

  {

   int index=bagPage*64+i;var e=index<entries.Count?entries[index]:null;nativeEntries[i]=e;

   bagSlots[i].interactable=e!=null;
   int tier=e==null?0:ItemTier(e,Definition(e));
   if(bagFrameTiers[i]!=tier){ApplyItemRarity(bagSlots[i].transform,tier);bagFrameTiers[i]=tier;}

   var icon=bagIcons[i];DrawBagItemIcon(icon,e);MobileUIPanelMotion.SetVisible(icon.gameObject,icon.texture);
   if(e?.gem==null&&!icon.texture&&!string.IsNullOrEmpty(e?.image)&&loadingBagIcons.Add(e.image))StartCoroutine(LoadVisibleBagIcon(e.image));

   bagStacks[i].text=e!=null?"×"+e.amount:"";

  }

  Native<Button>("Trước").interactable=bagPage>0;Native<Button>("Sau").interactable=bagPage<pages-1;

  Native<Button>("Back button hit area").transform.SetAsLastSibling();
  feedback=Native<Text>("Feedback");

 }

 void BindInventorySlotGrid(RectTransform template,string pageKey,string gridName,string slotPrefix)
 {
  if(!scenePages.TryGetValue(pageKey,out var page)||!page)return;
  var grid=page.Find("Layout/"+gridName);
  if(!grid)return;
  for(int i=0;i<24;i++)
  {
   var placeholder=grid.Find(slotPrefix+i) as RectTransform;
   if(!placeholder)continue;
   var cell=Instantiate(template,grid,false);
   cell.anchorMin=placeholder.anchorMin;
   cell.anchorMax=placeholder.anchorMax;
   cell.pivot=placeholder.pivot;
   cell.anchoredPosition=placeholder.anchoredPosition;
   cell.localScale=placeholder.localScale*(placeholder.rect.width/template.rect.width);
   cell.SetSiblingIndex(placeholder.GetSiblingIndex());
   cell.name=placeholder.name;
   placeholder.name="Replaced slot";
   placeholder.gameObject.SetActive(false);
   Destroy(placeholder.gameObject);
  }
 }

 void DrawBagItemIcon(RawImage icon, Entry entry)
 {
  if(entry?.gem!=null)
  {
   DrawCrystalStone(icon,entry.gem.type,entry.gem.tier);
   return;
  }
  icon.material=null;
  icon.color=Color.white;
  icon.enabled=true;
  var def=entry!=null?Definition(entry):null;
  icon.uvRect=new Rect(0,0,1,1);
  if(def && def.sprite){SetItemSprite(icon,def.sprite);return;}
  icon.texture=def && def.icon?def.icon:entry!=null?CachedArt(entry.image):null;
 }

 void ShowNativeItem(Entry e) => InspectBagItem(nativeDesign,e);
 void LateUpdate()
 {
  LayoutHomeEventRow();
  AnimatePortraitArtifacts();
 }
 void CloseItemModal(){CloseItemInfo();if(bagTypeMenu)bagTypeMenu.gameObject.SetActive(false);CloseOpenItemsModal();if(bulkPopup)MobileUIPanelMotion.SetVisible(bulkPopup.gameObject,false);if(itemActions)MobileUIPanelMotion.SetVisible(itemActions.gameObject,false);if(nativePopup)MobileUIPanelMotion.SetVisible(nativePopup.gameObject,false);if(nativeDesign)MobileUIPanelMotion.SetVisible(nativeDesign.Find("Bag help").gameObject,true);selectedNativeItem=null;}

 IEnumerator MergeAllTier(bool armor,int type,int tier)
 {
  if(busy||tier>=10)yield break;
  MobileRequestJournal.Pending unresolved=null;try{unresolved=MobileRequestJournal.Load(InventoryAccount);}catch(Exception e){RequestNote(e.Message);}
  if(unresolved!=null){yield return Mutate(unresolved.route,unresolved.json);yield break;}
  int available=0;
  if(armor){foreach(var item in profile?.armor?.items??Array.Empty<ArmorItem>())if(item.tier==tier)available+=item.stored;}
  else {foreach(var gem in profile?.gems?.items??Array.Empty<GemItem>())if(gem.type==type&&gem.tier==tier)available+=gem.count;}
  int remaining=available/4;if(remaining<1)yield break;
  string route=armor?"equipment/armor/merge/"+tier:"equipment/gem/merge/"+type+"/"+tier;
  busy=true;
  try{
   bool changed=false;
   while(remaining>0){int quantity=Mathf.Min(1000,remaining);bool ok=false;yield return SendInventoryMutation(route,JsonUtility.ToJson(new Use{quantity=quantity}),value=>ok=value);if(!ok)break;changed=true;remaining-=quantity;}
   if(changed){CloseItemModal();yield return WaitForRefresh();yield return Refresh();}
  }finally{busy=false;}
 }
 bool CanBulkItem(Entry e)
 {
  if(e==null)return false;
  if(e.armor!=null){if(e.armor.tier>=10)return false;int available=0;foreach(var item in profile?.armor?.items??Array.Empty<ArmorItem>())if(item.tier==e.armor.tier)available+=item.stored;return available>=4;}
  if(e.gem!=null)return e.gem.tier<10&&e.amount>=4;
  return e.key!=null&&!e.key.StartsWith("retainer")&&e.key!="tongQuanUyenInvite"&&e.key!="enhanceStone"&&e.key!="sectTransfer"&&e.key!="outfitChoice"&&e.amount>1;
 }
 void DiscardNativeItem()
 {
  if(busy||selectedNativeItem==null)return;
  var e=selectedNativeItem;
  string key=e.armor!=null?"armor-"+e.armor.slot+"-"+e.armor.tier:e.gem!=null?"gem-"+e.gem.type+"-"+e.gem.tier:e.key;
  string id=e.armor!=null?e.armor.storedItemId:e.gem!=null?Guid.NewGuid().ToString("N"):(string)typeof(Heads).GetField(e.key).GetValue(bag.itemHeads);
  if(string.IsNullOrEmpty(id)){feedback.text="Hãy làm mới túi đồ trước khi bỏ vật phẩm.";return;}
  MobileUIPanelMotion.SetVisible(itemActions.gameObject,false);
  StartCoroutine(Mutate("bag/discard/"+key,JsonUtility.ToJson(new Use{quantity=1,itemId=id})));
 }

 void NativeItemAction(bool merge)

 {

  if(busy||selectedNativeItem==null)return;var e=selectedNativeItem;

  if(e.armor!=null)StartCoroutine(Mutate("equipment/armor/equip/"+e.armor.slot+"/"+e.armor.tier));

  else if(e.gem!=null){if(merge)StartCoroutine(MergeAllTier(false,e.gem.type,e.gem.tier));else StartCoroutine(Mutate("equipment/gem/equip/"+e.gem.type+"/"+e.gem.tier));}

  else if(e.key!=null&&e.key.StartsWith("retainer"))UnityEngine.SceneManagement.SceneManager.LoadScene(MobileRetainerHall.Gates);
  else if(e.key=="enhanceStone"){CloseItemModal();Open("Cường Hóa");}
  else if(e.key=="sectTransfer")return;

  else OpenConsumable(e,1);

 }

 const int MaxOpenQuantity=9999, OpenResultsPerPage=6;
 [Serializable] sealed class OpenReward {public string name;public int quantity;}
 [Serializable] sealed class OpenResult {public int usedQuantity;public string stopReason;public OpenReward[] receivedItems;}
 Transform openItemsModal;
 Entry openQuantityItem;
 OpenResult openResult;
 int openResultPage;

 T OpenUI<T>(string node) where T:Component => openItemsModal.Find(node).GetComponent<T>();

 void BindOpenItemsModal()
 {
  openItemsModal=nativeDesign.Find("Open Items Modal");
  if(!openItemsModal)return;
  var quantity=OpenUI<InputField>("Quantity");
  quantity.characterLimit=4;
  quantity.contentType=InputField.ContentType.IntegerNumber;
  OpenUI<Button>("Close").onClick.AddListener(CloseOpenItemsModal);
  OpenUI<Button>("Secondary").onClick.AddListener(()=>{if(openResultPage>0){openResultPage--;DrawOpenResult();}});
  OpenUI<Button>("Max").onClick.AddListener(()=>{if(openQuantityItem!=null)quantity.text=QuantityLimit(openQuantityItem).ToString();});
  OpenUI<Button>("Primary").onClick.AddListener(()=>
  {
   if(openResult!=null)
   {
    if((openResultPage+1)*OpenResultsPerPage<(openResult.receivedItems?.Length??0)){openResultPage++;DrawOpenResult();}
    else CloseOpenItemsModal();
    return;
   }
   if(openQuantityItem!=null&&int.TryParse(quantity.text,out int count))OpenConsumable(openQuantityItem,count);
   else OpenUI<Text>("Amount").text="Hãy nhập số lượng hợp lệ.";
  });
  CloseOpenItemsModal();
 }

 void CloseOpenItemsModal()
 {
  if(openItemsModal)MobileUIPanelMotion.SetVisible(openItemsModal.gameObject,false);
  mergingMountChests=false;
  openQuantityItem=null;
  openResult=null;
 }

 void LayoutOpenItems(bool result)
 {
  foreach(Transform child in openItemsModal)
  {
   string name=child.name;
   bool show=name=="Name"||name=="Amount"||name=="Primary"||name=="Close"
      ||(result?(name=="Description"||name=="Secondary"):(name=="Quantity"||name=="Max"));
   MobileUIPanelMotion.SetVisible(child.gameObject,show);
  }
  openItemsModal.SetAsLastSibling();
  MobileUIPanelMotion.SetVisible(openItemsModal.gameObject,true);
 }

 static readonly string[] MountChestKeys={"mount","alienMount","mountBox3","mountBox4","mountBox5","mountBox6","mountBox7"};
 bool mergingMountChests;
 int QuantityLimit(Entry item)=>Mathf.Min(MaxOpenQuantity,mergingMountChests?item.amount/2:item.amount);

 void ShowOpenQuantity(Entry item,bool merge=false)
 {
  if(!openItemsModal)return;
  mergingMountChests=merge;
  openQuantityItem=item;
  openResult=null;
  LayoutOpenItems(false);
  OpenUI<Text>("Name").text=(GroupOf(item)==BagGroup.Training?"Dùng nhiều · ":"Mở nhiều · ")+item.name;
  OpenUI<Text>("Amount").text="Số lượng tối đa: "+Mathf.Min(item.amount,MaxOpenQuantity);
  OpenUI<Text>("Primary/Label").text=BagAction(item);
  if(merge){
   int tier=Array.IndexOf(MountChestKeys,item.key)+1;
   OpenUI<Text>("Name").text=$"Ghép hòm tọa kỵ {tier} → {tier+1}";
   OpenUI<Text>("Amount").text=$"2 hòm đổi 1 · Số hòm nhận tối đa: {QuantityLimit(item)}";
   OpenUI<Text>("Primary/Label").text="Ghép";
  }
  OpenUI<InputField>("Quantity").text="1";
 }

 void OpenConsumable(Entry item,int count)
 {
  if(busy||count<1||count>QuantityLimit(item))
  {
   if(openQuantityItem!=null)OpenUI<Text>("Amount").text="Nhập từ 1 đến "+QuantityLimit(item)+".";
   return;
  }
  string id=typeof(Heads).GetField(item.key)?.GetValue(bag?.itemHeads??new Heads()) as string;
  if(string.IsNullOrEmpty(id)){RequestNote("Hãy làm mới túi đồ rồi thử lại.");return;}
  if(item.key=="outfitChoice"){
   CloseItemModal();
   Open("Ngoại Trang");
   outfitChoiceItem=id;
   Draw();
   return;
  }
  StartCoroutine(Mutate((mergingMountChests?"bag/merge-mount/":"bag/use/")+item.key,JsonUtility.ToJson(new Use{quantity=count,itemId=id})));
 }

 void ShowOpenResult(OpenResult result)
 {
  if(!openItemsModal||result.usedQuantity<=0||!nativeBag||!MobileUIPanelMotion.IsVisible(nativeBag.gameObject))return;
  openQuantityItem=null;
  openResult=result;
  openResultPage=0;
  LayoutOpenItems(true);
  DrawOpenResult();
 }

 void DrawOpenResult()
 {
  var rewards=openResult.receivedItems??Array.Empty<OpenReward>();
  int pages=Mathf.Max(1,Mathf.CeilToInt(rewards.Length/(float)OpenResultsPerPage));
  OpenUI<Text>("Name").text="Vật phẩm nhận được";
  OpenUI<Text>("Amount").text="Đã mở: "+openResult.usedQuantity+(pages>1?"  ·  "+(openResultPage+1)+"/"+pages:"");
  var lines=new List<string>();
  for(int index=openResultPage*OpenResultsPerPage;index<Mathf.Min(rewards.Length,(openResultPage+1)*OpenResultsPerPage);index++)
   lines.Add(rewards[index].name+"  ×"+rewards[index].quantity);
  if(lines.Count==0)lines.Add("Đã sử dụng vật phẩm.");
  if(!string.IsNullOrEmpty(openResult.stopReason))lines.Add(openResult.stopReason);
  OpenUI<Text>("Description").text=string.Join("\n",lines);
  OpenUI<Button>("Secondary").interactable=openResultPage>0;
  OpenUI<Text>("Secondary/Label").text="Trước";
  OpenUI<Text>("Primary/Label").text=openResultPage+1<pages?"Sau":"Xong";
 }

}

