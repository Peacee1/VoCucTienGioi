using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MobileGameMenus
{
 Material collectionGrayscale;
 void ApplyCollectionOwnership(RectTransform row,bool owned){
  if(!owned&&!collectionGrayscale)collectionGrayscale=GameResources.Load<Material>("Mobile/UI/CollectionGrayscale");
  foreach(var graphic in row.GetComponentsInChildren<Graphic>(true))graphic.material=owned?null:collectionGrayscale;
 }
 Material portraitExpMaterial;
 readonly Dictionary<string,RectTransform> scenePages=new Dictionary<string,RectTransform>();
 readonly Dictionary<string,int> scenePageNumbers=new Dictionary<string,int>();
 readonly Dictionary<string,Action[]> sceneActions=new Dictionary<string,Action[]>();
 readonly Dictionary<string,Action[]> sceneSecondaryActions=new Dictionary<string,Action[]>();
 readonly string[] wingNames={"Cánh lông tím","Cánh quạ ánh xanh","Cánh dơi đỏ sẫm","Hắc Viêm","Băng Tinh","Ngọc Vũ","Kim Phượng","Ngân Nguyệt","Hắc Lôi","Xích Vũ","Thanh Long Dực","Thu Diệp","Tinh Quang","Bạch Cốt","Lam Điệp","Lục Lân","Hồng Tinh","Mặc Vân","Đồng Cơ","Trân Châu","Tử Uyên","Bạch Liên","Dung Nham","Tử Ngân Dực","Lam Tinh Dực"};
 readonly string[] relicNames={"Thanh Vân Kiếm","Xích Viêm Kiếm","Băng Phách Kiếm","Tử Điện Kiếm","Kim Long Kiếm","Huyền Thiết Đao","Bán Nguyệt Luân","Long Vân Thương","Phong Lôi Chùy","Như Ý Bổng","Tuần Hồn Phiên","Cuồng Phong Phiến","Thanh Ngọc Hồ Lô","Tử Kim Hồ Lô","Ngũ Hành Đỉnh","Cửu Long Tháp","Trấn Sơn Ấn","Linh Khê Lệnh","Huyền Thiên Kính","Kim Cương Chung","Nhiếp Hồn Linh","Thiên Cơ Bàn","Ngọc Giản","Vô Tự Thiên Thư","Sơn Hà Quyển","Huyền Băng Châu","Xích Dương Châu","Thanh Liên Đăng","Tam Bảo Ngọc Như Ý","Cửu Tiết Tiên"};
 readonly string[] sceneTabKeys={"Character","Equipment","Wings","Mounts","Relics","Titles","Outfits","Skills","Enhancement","Sect","Crystals","SpiritRootsPage"};
 readonly string[] sceneTabNames={"Nhân Vật","Trang bị","Cánh","Tọa Kỵ","Pháp Bảo","Danh Hiệu","Ngoại Trang","Kĩ Năng","Cường Hóa","Tông Môn","Huyền Tinh","Linh Căn"};
 static RectTransform SceneRect(string name)
 {foreach(var r in Resources.FindObjectsOfTypeAll<RectTransform>())if(r.name==name&&r.gameObject.scene.IsValid())return r;return null;}
 T Page<T>(RectTransform page,string path) where T:Component {var target=page.Find("Layout/"+path);if(!target&&page.name=="Skills")target=page.Find("Layout/Viewport/Content/"+path);return target.GetComponent<T>();}
 void BindSceneScreens()
 {
  panel=SceneRect("Mobile Menus UI");if(!panel){Debug.LogError("Mobile Menus UI is missing from KhuTapDich scene.");return;}
  for(int n=0;n<sceneTabKeys.Length;n++)
  {
   string key=sceneTabKeys[n];var page=(RectTransform)panel.Find(key);scenePages[key]=page;
   if(key=="SpiritRootsPage"){page.gameObject.SetActive(false);continue;}
   Page<Button>(page,"Back").onClick.RemoveAllListeners();Page<Button>(page,"Back").onClick.AddListener(CloseSceneScreens);
   if(key=="Sect")BindSectScreen(page);
   if(key=="Wings")BindWingSanctum(page);
   if(key!="Character"&&key!="Skills"&&key!="Sect"&&key!="Wings")
   {
    string captured=key;int capacity=Page<RectTransform>(page,"Viewport/Content").childCount;sceneActions[key]=new Action[capacity];sceneSecondaryActions[key]=new Action[capacity];
    Page<Button>(page,"Previous").onClick.RemoveAllListeners();Page<Button>(page,"Previous").onClick.AddListener(()=>{scenePageNumbers[captured]=Mathf.Max(0,PageNumber(captured)-1);ShowScenePage();});
    Page<Button>(page,"Next").onClick.RemoveAllListeners();Page<Button>(page,"Next").onClick.AddListener(()=>{scenePageNumbers[captured]=PageNumber(captured)+1;ShowScenePage();});
    for(int i=0;i<capacity;i++){int row=i;var primary=Page<Button>(page,"Viewport/Content/Row "+i+"/Primary");primary.onClick.RemoveAllListeners();primary.onClick.AddListener(()=>{if(!busy)sceneActions[captured][row]?.Invoke();});var secondary=Page<Button>(page,"Viewport/Content/Row "+i+"/Secondary");secondary.onClick.RemoveAllListeners();secondary.onClick.AddListener(()=>{if(!busy)sceneSecondaryActions[captured][row]?.Invoke();});}
    Page<Button>(page,"Unequip").onClick.RemoveAllListeners();Page<Button>(page,"Unequip").onClick.AddListener(()=>StartCoroutine(Mutate("equipment/"+(captured=="Titles"?"title/none":"outfit/0"))));
   }
   MobileUIPanelMotion.SetVisible(page.gameObject,false);
  }
  var crystalPage=scenePages["Crystals"];
  BindCrystalDesign(crystalPage);
  for(int i=0;i<6;i++){int type=i;var socket=crystalPage.Find("Layout/Crystal Array/Socket "+i);if(socket){var button=socket.GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>{if(!busy&&profile?.gems?.equipped!=null&&type<profile.gems.equipped.Length&&profile.gems.equipped[type]>0){int tier=profile.gems.equipped[type];var gem=Array.Find(profile.gems.items??Array.Empty<GemItem>(),g=>g.type==type&&g.tier==tier);var def=MobileItemDefinition.Find($"gem-{type}-{tier}");ItemInformation(crystalPage.Find("Layout"),new Entry{name=gem?.name??(def?def.displayName:"Huyền Tinh"),key=$"gem-{type}-{tier}",gem=gem},("Tháo",()=>StartCoroutine(Mutate("equipment/gem/remove/"+type+"/"+tier)),true),("Đóng",null,true));}});}}
  var character=scenePages["Character"];
  var characterLayout=character.Find("Layout");
  BindSpiritRoots(characterLayout);
  var rootsButton=characterLayout.Find("SpiritRoots").GetComponent<Button>();
  var guests=Instantiate(rootsButton,characterLayout,false);
  guests.name="MonKhach";
  ((RectTransform)guests.transform).anchoredPosition+=new Vector2(101,0);
  guests.GetComponentInChildren<Text>(true).text="Môn Khách";
  guests.onClick=new Button.ButtonClickedEvent();
  guests.onClick.AddListener(()=>UnityEngine.SceneManagement.SceneManager.LoadScene(MobileRetainerHall.Hall));
  var beasts=Instantiate(guests,characterLayout,false);
  beasts.name="LinhThu";
  beasts.GetComponentInChildren<Text>(true).text="Linh Thú";
  beasts.onClick=new Button.ButtonClickedEvent();
  beasts.onClick.AddListener(()=>UnityEngine.SceneManagement.SceneManager.LoadScene(MobileSpiritBeastHall.SceneName));
  guests.gameObject.SetActive(false);
  var characterActionRow=new[]{(RectTransform)characterLayout.Find("Outfits"),(RectTransform)rootsButton.transform,(RectTransform)beasts.transform};
  var firstColumn=(RectTransform)characterLayout.Find("Titles");
  float spacing=((RectTransform)characterLayout.Find("Wings")).anchoredPosition.x-firstColumn.anchoredPosition.x;
  for(int i=0;i<characterActionRow.Length;i++)characterActionRow[i].anchoredPosition=new Vector2(firstColumn.anchoredPosition.x+i*spacing,characterActionRow[i].anchoredPosition.y);
  string[] characterButtons={"Titles","Wings","Relics","Mounts","Outfits"},characterTabs={"Danh Hiệu","Cánh","Pháp Bảo","Tọa Kỵ","Ngoại Trang"};for(int i=0;i<characterButtons.Length;i++){string tab=characterTabs[i];var target=character.Find("Layout/"+characterButtons[i]);if(!target)continue;var button=target.GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>Open(tab));}
  for(int i=0;i<6;i++){int slot=i;var button=Page<Button>(character,"Portrait stage/Gear "+i);button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>ShowGearRemove(character,slot));}
  var home=SceneRect("Mobile Home UI");string[] dockNames={"Nhân Vật","Túi Đồ","Kĩ Năng","Cường Hóa","Tông Môn","Huyền Tinh"};
  if(home)for(int i=0;i<6;i++){string tab=dockNames[i];var b=home.Find("Safe Area/Taskbar/Task "+i).GetComponent<Button>();b.onClick.RemoveAllListeners();b.onClick.AddListener(()=>Open(tab));}
  MobileUIPanelMotion.SetVisible(panel.gameObject,false);
 }
 int PageNumber(string key)=>scenePageNumbers.TryGetValue(key,out var n)?n:0;
 void SetHomeChatVisible(bool visible)
 {
  if (!visible) MobileChatPreview.ClosePanel();
 }

 [Serializable] private sealed class SpiritRootQuote { public string element; public int level, stones; public long coins; }
 [Serializable] private sealed class SpiritRootResponse { public SpiritRootQuote[] roots; public long balance; public int stoneCount; }
 [Serializable] private sealed class SpiritRootUpgrade { public string element; public int level; }
 private void BindSpiritRoots(Transform layout)
 {
     var page = scenePages["SpiritRootsPage"];
     var oldBackdrop = page.Find("Painted Background");
     oldBackdrop.gameObject.SetActive(false);
     var backdrop = new GameObject("Linh Căn Background", typeof(RectTransform), typeof(MobileCrystalBackdrop))
         .GetComponent<MobileCrystalBackdrop>();
     var backdropRect = backdrop.rectTransform;
     backdropRect.SetParent(page, false);
     backdropRect.SetAsFirstSibling();
     backdropRect.anchorMin = Vector2.zero;
     backdropRect.anchorMax = Vector2.one;
     backdropRect.offsetMin = backdropRect.offsetMax = Vector2.zero;
     backdrop.raycastTarget = false;
     const string backgroundArt = "LinhCan/Sprites/UnifiedBackground";
     backdrop.Configure(backgroundArt, backgroundArt);
     var panelTransform = page.Find("Layout");
     var headerLayout = new GameObject("Spirit Roots Header", typeof(RectTransform), typeof(MobileUILayout))
         .GetComponent<MobileUILayout>();
     var headerRect = (RectTransform)headerLayout.transform;
     headerRect.SetParent(page, false);
     headerRect.sizeDelta = new Vector2(430, 100);
     headerLayout.designSize = panelTransform.GetComponent<MobileUILayout>().designSize;
     headerLayout.alignTop = true;

     var header = panelTransform.Find("Header Linh Can").GetComponent<RawImage>();
     header.rectTransform.SetParent(headerRect, false);
     var title = Resources.Load<Texture2D>("LinhCan/Sprites/Header");
     if (title)
     {
         header.texture = title;
         header.uvRect = new Rect(0,0,1,1);
         header.rectTransform.sizeDelta = new Vector2(275,275f*title.height/title.width);
     }
     header.rectTransform.anchoredPosition = new Vector2(112, -4);

     var backArtwork = (RectTransform)panelTransform.Find("Back Artwork");
     backArtwork.SetParent(headerRect, false);
     CrystalPlace(backArtwork, 53, -43, 84, 64, new Vector2(.5f,.75f));
     var returnButton = panelTransform.Find("Return").GetComponent<Button>();
     returnButton.transform.SetParent(headerRect, false);
     CrystalPlace((RectTransform)returnButton.transform, 53, -40, 88, 42);
     MobileUILayout.Fit(headerRect);
     var footer = panelTransform.Find("Footer Art").GetComponent<RawImage>();
     var panelUv = new Rect(39f/768f,1-307f/480f,690f/768f,303f/480f);
     var footerSize = footer.rectTransform.sizeDelta;
     footer.rectTransform.anchoredPosition += new Vector2(footerSize.x*panelUv.x,-footerSize.y*(1-panelUv.yMax));
     footer.rectTransform.sizeDelta = Vector2.Scale(footerSize,panelUv.size);
     footer.uvRect = panelUv;
     var artwork = Resources.Load<Texture2D>("LinhCan/Sprites/MeridianWheel-Reference");
     if (artwork)
     {
         const float artworkWidth = 410f;
         var wheel = panelTransform.Find("Meditating Silhouette").GetComponent<RawImage>();
         wheel.texture = artwork;
         var dimensions = new Vector2(artworkWidth, artworkWidth * artwork.height / artwork.width);
         var origin = new Vector2((430f - artworkWidth) * .5f, -96f);
         wheel.rectTransform.anchoredPosition = origin;
         wheel.rectTransform.sizeDelta = dimensions;
         Vector2[] positions = { new(.5f,.175f), new(.197f,.354f), new(.808f,.354f), new(.24f,.721f), new(.761f,.731f) };
         for (int i = 0; i < positions.Length; i++)
         {
             var hitArea = (RectTransform)panelTransform.Find("Element " + i);
             hitArea.anchorMin = hitArea.anchorMax = Vector2.up;
             hitArea.pivot = new Vector2(.5f,.5f);
             hitArea.sizeDelta = new Vector2(89f,104f);
             hitArea.anchoredPosition = origin + new Vector2(dimensions.x * positions[i].x, -dimensions.y * positions[i].y);
         }
     }
     var detail = panelTransform.Find("Detail").GetComponent<Text>();
     string[] elements = { "Kim", "Mộc", "Thủy", "Hỏa", "Thổ" };
     string[] stats = { "Tấn công", "HP tối đa", "Giảm sát thương", "Sát thương đại chiêu", "Giảm sát thương từ đòn chí mạng" };
     string[] icons = { "Kim", "Moc", "Thuy", "Hoa", "Tho" };
     decimal[] bonusPerLevel = { 1m, 1m, .25m, .5m, .5m };
     var buttons = new Button[elements.Length];
     var portrait = panelTransform.Find("Selected Portrait").GetComponent<RawImage>();
     var portraitGlow = panelTransform.Find("Portrait Glow").GetComponent<RawImage>();
     Color[] elementGlows = {
         new Color(1f, .83f, .43f, .57f),
         new Color(.18f, 1f, .38f, .57f),
         new Color(.15f, .66f, 1f, .61f),
         new Color(1f, .12f, .08f, .62f),
         new Color(1f, .58f, .14f, .59f)
     };
     const int startingLevel = 1;
     var format = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
     string BonusAtLevel(int index, int level)
     {
         decimal bonus = (level - startingLevel) * bonusPerLevel[index];
         return "+" + bonus.ToString("0.##", format) + "%";
     }
     string[] ids = { "kim", "moc", "thuy", "hoa", "tho" };
     var cultivate = panelTransform.Find("Cultivate").GetComponent<Button>();
     cultivate.interactable = true;
     detail.alignment = TextAnchor.UpperLeft;

     var stoneRow = new GameObject("Chi phí Tụ Linh Thạch", typeof(RectTransform)).GetComponent<RectTransform>();
     stoneRow.SetParent(detail.rectTransform, false);
     stoneRow.anchorMin = Vector2.up;
     stoneRow.anchorMax = Vector2.one;
     stoneRow.offsetMin = new Vector2(0, -122);
     stoneRow.offsetMax = new Vector2(0, -96);
     var stoneIcon = new GameObject("Sprite Tụ Linh Thạch", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
     stoneIcon.rectTransform.SetParent(stoneRow, false);
     stoneIcon.rectTransform.anchorMin = Vector2.zero;
     stoneIcon.rectTransform.anchorMax = Vector2.up;
     stoneIcon.rectTransform.offsetMin = Vector2.zero;
     stoneIcon.rectTransform.offsetMax = new Vector2(26, 0);
     stoneIcon.texture = Resources.Load<Texture2D>("LinhCan/Sprites/TuLinhThach");
     stoneIcon.enabled = stoneIcon.texture;
     stoneIcon.raycastTarget = false;
     var stoneCount = new GameObject("Số lượng đá", typeof(RectTransform), typeof(MobileSharpText)).GetComponent<MobileSharpText>();
     stoneCount.rectTransform.SetParent(stoneRow, false);
     stoneCount.rectTransform.anchorMin = Vector2.zero;
     stoneCount.rectTransform.anchorMax = Vector2.one;
     stoneCount.rectTransform.offsetMin = new Vector2(stoneIcon.enabled ? 31 : 0, 0);
     stoneCount.rectTransform.offsetMax = Vector2.zero;
     stoneCount.font = detail.font;
     stoneCount.fontSize = 14;
     stoneCount.alignment = TextAnchor.MiddleLeft;
     stoneCount.raycastTarget = false;

     var warning = new GameObject("Thông báo Bồi dưỡng", typeof(RectTransform), typeof(MobileSharpText)).GetComponent<MobileSharpText>();
     warning.rectTransform.SetParent(cultivate.transform, false);
     warning.rectTransform.anchorMin = new Vector2(.5f, 1);
     warning.rectTransform.anchorMax = new Vector2(.5f, 1);
     warning.rectTransform.offsetMin = new Vector2(-186, 3);
     warning.rectTransform.offsetMax = new Vector2(186, 30);
     warning.font = detail.font;
     warning.fontSize = 15;
     warning.alignment = TextAnchor.MiddleCenter;
     warning.color = new Color(1f, .38f, .35f);
     warning.raycastTarget = false;
     SpiritRootResponse state = null;
     int selected = 3;
     bool pending = false;
     string status = "";
     SpiritRootQuote Quote() => state?.roots == null ? null
         : Array.Find(state.roots, entry => entry != null && entry.element == ids[selected]);
     void Render()
     {
         var quote = Quote();
         int level = quote?.level ?? startingLevel;
         portrait.texture = Resources.Load<Texture2D>("LinhCan/Sprites/" + icons[selected]);
         portraitGlow.color = elementGlows[selected];
         detail.text = "<b>" + elements[selected] + " Linh Căn · Cấp " + level + "</b>\n"
             + stats[selected] + "\n" + BonusAtLevel(selected, level);
         stoneRow.gameObject.SetActive(quote != null && quote.stones > 0);
         if (quote != null && quote.stones > 0)
         {
             stoneCount.text = $"Tụ Linh Thạch: {state.stoneCount} / {quote.stones}";
             stoneCount.color = state.stoneCount >= quote.stones ? detail.color : warning.color;
         }
         if (quote == null)
             detail.text += pending ? "\nĐang tải chi phí…" : "\nChưa tải được chi phí.";
         else if (quote.coins == 0)
             detail.text += "\nĐã đạt cấp tối đa.";
         else
         {
             detail.text += "  →  <color=#91df85>" + BonusAtLevel(selected, level + 1) + "</color>";
             string cost = "Tiền đồng: " + state.balance.ToString("N0", format) + " / " + quote.coins.ToString("N0", format);
             detail.text += "\n" + (state.balance >= quote.coins ? cost : "<color=#ff6159>" + cost + "</color>");
         }
         warning.text = status;
         for (int n = 0; n < buttons.Length; n++) buttons[n].interactable = n != selected;
     }
     IEnumerator LoadRoots(SpiritRootUpgrade upgrade = null)
     {
         if (pending) yield break;
         pending = true;
         status = "";
         Render();
         try
         {
             var reply = new ApiReply();
             yield return Request("mobile/spirit-roots", upgrade == null ? null : JsonUtility.ToJson(upgrade),
                 json => state = JsonUtility.FromJson<SpiritRootResponse>(json), reply, message => status = message);
             if (upgrade != null && reply.ok)
             {
                 var area = FindAnyObjectByType<MobileServantArea>();
                 if (area) yield return area.ReloadProfile();
             }
             if (upgrade != null && !reply.ok)
             {
                 if (status == "Không đủ tiền đồng." || status == "Không đủ xu." || status == "Thiếu Tụ Linh Thạch.")
                     status = "Không đủ vật liệu";
                 yield return Request("mobile/spirit-roots", null,
                     json => state = JsonUtility.FromJson<SpiritRootResponse>(json), null, _ => { });
             }
         }
         finally { pending = false; Render(); }
     }
     for (int n = 0; n < buttons.Length; n++)
     {
         int index = n;
         buttons[n] = panelTransform.Find("Element " + n).GetComponent<Button>();
         buttons[n].onClick.AddListener(() => { selected = index; status = ""; Render(); });
     }
     cultivate.onClick.AddListener(() => {
         if (pending) return;
         var quote = Quote();
         if (quote == null)
         {
             StartCoroutine(LoadRoots());
             return;
         }
         if (quote.coins == 0)
             status = "Linh căn đã đạt cấp tối đa.";
         else if (state.balance < quote.coins || state.stoneCount < quote.stones)
             status = "Không đủ vật liệu";
         else
         {
             StartCoroutine(LoadRoots(new SpiritRootUpgrade { element = quote.element, level = quote.level }));
             return;
         }
         Render();
     });
     layout.Find("SpiritRoots").GetComponent<Button>().onClick.AddListener(() => {
         state = null;
         selected = 3;
         Open("Linh Căn");
         StartCoroutine(LoadRoots());
     });
     returnButton.onClick.AddListener(() => Open("Nhân Vật"));
 }
 void CloseSceneScreens(){ExitCharacterFocus();CloseMentorship();CloseShop();CloseMailbox();if(panel)MobileUIPanelMotion.SetVisible(panel.gameObject,false);if(nativeBag)MobileUIPanelMotion.SetVisible(nativeBag.gameObject,false);CloseItemModal();SetHomeChatVisible(true);}
 void EnsureCrystalTitle(RectTransform holder)
 {
  const string id="dia-mach-chi-ton";
  if(holder.Find(id))return;
  var prefab=GameResources.Load<GameObject>("Mobile/UI/Titles/"+id);
  if(!prefab)return;
  var rect=(RectTransform)Instantiate(prefab,holder,false).transform;
  rect.name=id;rect.localScale=Vector3.one*(holder.rect.width/284f);
 }
 void ShowScenePage()
 {
  if(!panel)return;
  if(nativeBag)MobileUIPanelMotion.SetVisible(nativeBag.gameObject,false);
  int index=Array.IndexOf(sceneTabNames,current);if(index<0)index=0;string key=sceneTabKeys[index];
  if(key!="Character")ExitCharacterFocus();
  SetHomeChatVisible(false);
  MobileUIPanelMotion.SetVisible(panel.gameObject,true);foreach(var pair in scenePages)MobileUIPanelMotion.SetVisible(pair.Value.gameObject,pair.Key==key);
  Canvas.ForceUpdateCanvases();var page=scenePages[key];var layout=(RectTransform)page.Find("Layout");MobileUILayout.Fit(layout);
  if(key=="SpiritRootsPage"){feedback=null;return;}
  feedback=Page<Text>(page,"Feedback");var subtitle=page.Find("Layout/Subtitle");if(subtitle)MobileUIPanelMotion.SetVisible(subtitle.gameObject,false);
  if(key=="Sect"){DrawSectScreen();return;}
  
  if(profile==null)return;
  if(key=="Character"){var remove=page.Find("Layout/Portrait stage/Gear Remove");if(remove)MobileUIPanelMotion.SetVisible(remove.gameObject,false);UpdateSceneCharacter(page);return;}
  if(key=="Skills"){UpdateSceneSkills(page);return;}
  if(key=="Wings"){DrawWingSanctum();return;}
  UpdateSceneList(page,key);
 }
 void ShowGearRemove(RectTransform page,int slot)
 {
  if(busy)return;
  var item=Array.Find(profile?.armor?.items??Array.Empty<ArmorItem>(),a=>a.slot==slot&&a.equipped);
  if(item!=null)ItemInformation(page.Find("Layout"),new Entry{name=item.name,image=item.image,armor=item},("Tháo",()=>StartCoroutine(Mutate("equipment/armor/unequip/"+slot)),true),("Đóng",null,true));
 }
 static string EquipmentStars(int count){count=Mathf.Clamp(count,0,10);if(count==0)return "";int purple=Mathf.Max(0,count-5),gold=Mathf.Min(count,5);return (gold>0?"<color=#FFD466>"+new string('★',gold)+"</color>":"")+(purple>0?"<color=#CA83FF>"+new string('★',purple)+"</color>":"");}
 void SceneArt(RawImage image,string key)
 {
  key=key??"";key=key.Replace("/portraits/","").Replace(".webp","").Replace(".png","");
  var texture=string.IsNullOrEmpty(key)?null:CultivationAppearances.OutfitTexture(key)??GameResources.Load<Texture2D>(key)??CachedArt(key);image.texture=texture;image.enabled=texture;
  // The authored RectTransform is retained. Runtime only updates the image content.
 }
 Texture2D equipButtonTexture,equippedButtonTexture;
 void ApplyEquipButtonArt(Button button,string label)
 {
  var art=button.targetGraphic as RawImage;if(!art)return;
  bool equip=label=="Mặc",equipped=label=="Đang mặc";
  if(equip&&!equipButtonTexture)equipButtonTexture=GameResources.Load<Texture2D>("Mobile/UI/Buttons/Button-Equip");
  if(equipped&&!equippedButtonTexture)equippedButtonTexture=GameResources.Load<Texture2D>("Mobile/UI/Buttons/Button-Equipped");
  art.texture=equip?equipButtonTexture:equipped?equippedButtonTexture:null;art.uvRect=equip?new Rect(0.0174954f,0.1698895f,0.96040516f,0.68093923f):equipped?new Rect(0.01703499f,0.16712707f,0.96639042f,0.68646409f):new Rect(0,0,1,1);
  art.color=(equip||equipped)?(button.interactable?Color.white:new Color(.55f,.55f,.55f,1)):new Color(.08f,.22f,.26f,1);
  var text=button.transform.Find("Label").GetComponent<Text>();text.enabled=!(equip||equipped)||!art.texture;
 }
 void UpdateSceneCharacter(RectTransform page)
 {
  var p=State;if(p==null)return;
  MobileUIPanelMotion.SetVisible(Page<Text>(page,"Name").gameObject,false);MobileUIPanelMotion.SetVisible(Page<Text>(page,"Realm").gameObject,false);
  // Match the character's existing law-ring progression and style order; never show the whole catalogue.
  var ringStyles=ExpeditionPlayerVisual.RingStyles;
  CultivationArtifactSelection.Ensure(p);
  var selectedRings=new System.Collections.Generic.HashSet<string>();
  int visible=CultivationArtifactSelection.VisibleWheels(p.realm);
  for(int i=0;i<visible;i++)selectedRings.Add(ringStyles[((CultivationArtifactSelection.WheelFor(p,i)%7)+7)%7]);
  foreach(string ring in ringStyles){var holder=page.Find("Layout/Portrait stage/Law Ring "+ring);if(holder){var image=holder.GetComponent<RawImage>();image.texture=GameResources.Load<Texture2D>("Mobile/Characters/LawRings/LawRing-"+ring);image.material=null;image.color=Color.white;MobileUIPanelMotion.SetVisible(holder.gameObject,selectedRings.Contains(ring)&&image.texture);}}

  foreach(string ring in ringStyles){var glow=page.Find("Layout/Portrait stage/Ring Glow "+ring);if(glow){MobileUIPanelMotion.SetVisible(glow.gameObject,selectedRings.Contains(ring));glow.GetComponent<RawImage>().color=profile.sect=="huyetkhe"?new Color(1,.3f,.25f,.38f):profile.sect=="dankhe"?new Color(.3f,1,.65f,.38f):new Color(.3f,.7f,1,.38f);}}
  string path=ExpeditionPlayerVisual.CharacterBodyPath(MobileServantArea.CurrentProfile?.sect??profile.sect,p.Gender);
  var bodyImage=Page<RawImage>(page,"Portrait stage/Body");
  var outfitTexture=CultivationAppearances.OutfitTexture(p.equippedOutfit);
  if(outfitTexture){bodyImage.texture=outfitTexture;bodyImage.enabled=true;}
  else SceneArt(bodyImage,path);
  UpdatePortraitGhostBoat(bodyImage);

  BindPortraitSwords(bodyImage, profile.sect);
  BindPortraitArtifacts(bodyImage,p);
  BindCharacterFocus(page);
  foreach(string side in new[]{"Left","Right"})SceneArt(Page<RawImage>(page,"Portrait stage/Wing "+side),p.wingId>0?"Wing"+p.wingId:"");
  string[] ids={"thien-duyen-hoi-tu","loi-dai-vo-song","van-thu-chi-ton","sect-master","kim-duyen-chi-ton","dia-mach-chi-ton"},arts={"Title-ThienDuyenHoiTu","Title-LoiDaiVoSong","Title-VanThuChiTon","SectMasterTitle","Title-KimDuyenChiTon","Title-DiaMachChiTon"};int ti=Array.IndexOf(ids,p.equippedTitle);string titleImage=!string.IsNullOrEmpty(profile.title?.image)?profile.title.image:(ti>=0?arts[ti]:p.position==SectPosition.SectMaster&&p.equippedTitle!="none"?"SectMasterTitle":"");
  var titleHolder=Page<RawImage>(page,"Portrait stage/Equipped Title");MobileUIPanelMotion.SetVisible(titleHolder.gameObject,true);SceneArt(titleHolder,titleImage);if(titleHolder.texture){float width=titleHolder.rectTransform.rect.width;titleHolder.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,width*titleHolder.texture.height/titleHolder.texture.width);}titleHolder.transform.SetAsLastSibling();string titleId=!string.IsNullOrEmpty(profile.title?.id)?profile.title.id:p.equippedTitle;
  if(titleId=="dia-mach-chi-ton")EnsureCrystalTitle(titleHolder.rectTransform);bool hasTitlePrefabs=false;foreach(string id in ids){var prefab=titleHolder.transform.Find(id);if(prefab){hasTitlePrefabs=true;MobileUIPanelMotion.SetVisible(prefab.gameObject,id==titleId);}}if(hasTitlePrefabs)titleHolder.enabled=false;

  string[] gearNames={"Mũ","Áo giáp","Quần giáp","Giày","Găng tay","Vũ khí"};
  for(int i=0;i<6;i++){int slot=i;var item=Array.Find(profile.armor?.items??Array.Empty<ArmorItem>(),a=>a.slot==slot&&a.equipped);SceneArt(Page<RawImage>(page,"Portrait stage/Gear "+i+"/Icon"),item?.image??"");Page<Text>(page,"Portrait stage/Gear "+i+"/Caption").text=item!=null?"":gearNames[i];var gear=page.Find("Layout/Portrait stage/Gear "+i);ApplyItemRarity(gear,item?.tier??0);int level=Mathf.Max(item?.enhancement??0,profile.armor?.enhancements!=null&&i<profile.armor.enhancements.Length?profile.armor.enhancements[i]:0);level=Mathf.Max(level,p.armorEnhancements!=null&&i<p.armorEnhancements.Length?p.armorEnhancements[i]:0);var glow=gear.Find("Enhance Glow");if(glow){var animatedGlow=glow.GetComponent<MobileEquipmentSlotGlow>();if(animatedGlow)animatedGlow.SetEnhancementLevel(level);var glowImage=glow.GetComponent<RawImage>();glowImage.material=null;glowImage.color=new Color(1,.78f,.23f,1);glowImage.enabled=true;MobileUIPanelMotion.SetVisible(glow.gameObject,level>0);glow.SetAsLastSibling();}var upgrade=gear.Find("Enhancement");if(upgrade){MobileUIPanelMotion.SetVisible(upgrade.gameObject,level>0);upgrade.GetComponent<Text>().text="+"+level;}var caption=gear.Find("Caption").GetComponent<Text>();caption.alignment=item!=null&&item.stars>0?TextAnchor.LowerLeft:TextAnchor.LowerCenter;var stars=gear.Find("Stars");if(stars){MobileUIPanelMotion.SetVisible(stars.gameObject,item!=null&&item.stars>0);stars.GetComponent<Text>().text=item!=null&&item.stars>0?EquipmentStars(item.stars):"";}gear.SetAsLastSibling();}
  var expFrame=Page<RawImage>(page,"EXP");expFrame.texture=GameResources.Load<Texture2D>("Mobile/UI/Character/EXP-Frame");expFrame.color=Color.white;expFrame.enabled=expFrame.texture;
  var xp=Page<RectTransform>(page,"EXP/Fill");float percent=Mathf.Clamp01((profile.experience?.percent??0)/100);var expFill=xp.GetComponent<RawImage>();if(!portraitExpMaterial)portraitExpMaterial=new Material(GameResources.Load<Material>("Mobile/UI/Character/EXPFill"));expFill.material=portraitExpMaterial;portraitExpMaterial.SetFloat("_Progress",percent);
  Page<Text>(page,"EXP/Value").text="EXP tiểu cảnh giới - "+(profile.experience?.percent??0).ToString("0.00")+"%";
  string[] statKeys={"Tài khoản","Tông môn","Cảnh giới","Tỷ lệ bạo kích","Sát thương bạo kích cộng thêm","Giảm sát thương","Tốc độ đánh cộng thêm","Sát thương đại chiêu cộng thêm","ATK","HP tối đa","Lực chiến","Chức vụ"};
  for(int i=0;i<statKeys.Length;i++)
  {
   string key=statKeys[i];
   var characterProfile=MobileServantArea.CurrentProfile;
   Page<Text>(page,"Attributes/Value "+i).text=key=="Lực chiến"&&characterProfile!=null
    ? characterProfile.PowerText : Detail(key);
  }
 }
 void UpdateSceneSkills(RectTransform page)
 {
  var data=JsonUtility.FromJson<Skills>(GameResources.Load<TextAsset>("Mobile/UI/Skills").text);var skills=profile.sect=="dankhe"?data.dankhe:profile.sect=="huyetkhe"?data.huyetkhe:data.linhkhe;
  for(int i=0;i<3;i++){var skill=skills[i];string path="Viewport/Content/Skill "+i;SceneArt(Page<RawImage>(page,path+"/Icon"),skill.image);Page<Text>(page,path+"/Name").text=skill.name;Page<Text>(page,path+"/Description").text=skill.description;Page<Text>(page,path+"/Effect").text=skill.effect;}
 }
 sealed class SceneRow {public string name,image,detail,stars,primary="Hiển thị";public bool enabled=true;public Action action,secondary;public bool canStar,owned=true;public int catalogOrder,quality;}
 System.Collections.IEnumerator ChooseOutfit(int id,string itemId)
 {
  yield return Mutate("bag/use/outfitChoice/"+id,JsonUtility.ToJson(new Use{quantity=1,itemId=itemId}));
  if(bag?.itemHeads?.outfitChoice!=itemId){outfitChoiceItem=null;if(current=="Ngoại Trang")Draw();}
 }
 void UpdateSceneList(RectTransform page,string key)
 {
  if(key=="Mounts"){UpdateSceneMounts(page);return;}
  var rows=new List<SceneRow>();var p=State;
  if(key=="Crystals"){UpdateCrystalSockets(page);UpdateCrystalBag(page);return;}
  if(key=="Equipment"||key=="Enhancement")foreach(var a in profile.armor?.items??Array.Empty<ArmorItem>())
  {if(a.count<1||((key=="Enhancement"||key=="Equipment")&&!a.equipped))continue;var item=a;string route=key=="Enhancement"?"armor/enhance/"+a.slot:a.equipped?"armor/unequip/"+a.slot:"armor/equip/"+a.slot+"/"+a.tier;rows.Add(new SceneRow{name=a.name+(a.enhancement>0?" +"+a.enhancement:"")+(a.stars>0?" · ★"+a.stars:"")+(a.equipped?" · Đang mặc":" ×"+a.count),image=a.image,detail="+"+a.attack+(a.percent?"%":"")+" ATK · +"+a.health+(a.percent?"%":"")+" HP",primary=key=="Enhancement"?"Cường hóa":a.equipped?"Tháo":"Mặc",action=()=>StartCoroutine(Mutate("equipment/"+route))});}
  else if(key=="Titles")
  {
   void AddTitle(string id,string name,string art,string bonus)
   {
    bool owned=p!=null && (id=="sect-master" ? p.position==SectPosition.SectMaster : Array.IndexOf(p.ownedTitles??Array.Empty<string>(),id)>=0);
    bool equipped=profile.title?.id==id;
    rows.Add(new SceneRow{name=name,image=art,detail=(owned?"Đã sở hữu":"Chưa sở hữu")+"\n"+bonus,
     primary=equipped?"Đang mặc":"Mặc",enabled=owned&&!equipped,action=()=>StartCoroutine(Mutate("equipment/title/"+id))});
   }
   AddTitle("thien-duyen-hoi-tu","Thiên Duyên Hội Tụ","Title-ThienDuyenHoiTu","ATK +5% · HP +5%\nTốc độ tu luyện +5%");
   AddTitle("loi-dai-vo-song","Lôi Đài Vô Song","Title-LoiDaiVoSong","ATK +10% · HP +10%\nSát thương bạo kích +5%");
   AddTitle("van-thu-chi-ton","Vạn Thú Chí Tôn","Title-VanThuChiTon","ATK +10% · HP +10%\nSát thương đại chiêu +5%");
   AddTitle("sect-master","Chưởng Môn","SectMasterTitle","ATK +10% · HP +10%\nGiảm sát thương +5%\nTốc độ tu luyện +10%");
   AddTitle("kim-duyen-chi-ton","Kim Duyên Chí Tôn","Title-KimDuyenChiTon","ATK +15% · HP +15%\nTốc độ tu luyện +10%");
   AddTitle("dia-mach-chi-ton","Địa Mạch Chí Tôn","Title-DiaMachChiTon","Sản lượng đào khoáng mạch +20%");
  }
  else if(key=="Outfits"){
   for(int i=1;i<CultivationAppearances.OutfitNames.Length;i++){
    int id=i;
    bool owned=Array.IndexOf(profile.ownedOutfits??Array.Empty<int>(),id)>=0;
    bool equipped=owned&&profile.equippedOutfit==id;
    int stars=id==1?profile.peachOutfitStars:profile.outfitStars!=null&&id<=profile.outfitStars.Length?profile.outfitStars[id-1]:0;
    bool choosing=!string.IsNullOrEmpty(outfitChoiceItem);
    string itemId=outfitChoiceItem;
    var outfitBonus=DiscipleState.OutfitBonus(id);
    var bonuses=new List<string>{$"ATK +{DiscipleState.OutfitStatBonus}% · HP +{DiscipleState.OutfitStatBonus}%"};
    if(outfitBonus.crit>0)bonuses.Add($"Bạo kích +{outfitBonus.crit}%");
    if(outfitBonus.critDamage>0)bonuses.Add($"ST bạo kích +{outfitBonus.critDamage}%");
    if(outfitBonus.ultimate>0)bonuses.Add($"ST đại chiêu +{outfitBonus.ultimate}%");
    if(outfitBonus.reduction>0)bonuses.Add($"Giảm ST +{outfitBonus.reduction}%");
    if(outfitBonus.criticalReduction>0)bonuses.Add($"Giảm ST chí mạng +{outfitBonus.criticalReduction}%");
    if(outfitBonus.shield>0)bonuses.Add($"Giáp đầu trận +{outfitBonus.shield}% HP");
    if(outfitBonus.monsterGold>0)bonuses.Add($"Vàng rơi từ quái +{outfitBonus.monsterGold}%");
    if(outfitBonus.cooldownReduction>0)bonuses.Add($"Giảm hồi chiêu +{outfitBonus.cooldownReduction}%");
    if(outfitBonus.openingExecute>0)bonuses.Add($"{outfitBonus.openingExecute}% kết liễu bằng đòn mở giao tranh PvP/PvE");
    rows.Add(new SceneRow{name=CultivationAppearances.OutfitNames[id],image=CultivationAppearances.OutfitAsset(id),
     detail=(owned?Mathf.Max(1,stars)+" ★":"Chưa sở hữu · 1 ★")+"\n"+string.Join(" · ",bonuses)+"\n"+"Khi mặc",
     primary=choosing?"Chọn":equipped?"Đang mặc":"Mặc",enabled=choosing?stars<10:owned&&!equipped,
     action=()=>{if(choosing){StartCoroutine(ChooseOutfit(id,itemId));}else StartCoroutine(Mutate("equipment/outfit/"+id));}});
   }
  }
  else if(key=="Relics")for(int id=1;id<=30;id++){int index=id-1,rank=(index*17+11)%30;bool owned=Array.IndexOf(profile.gear?.relics??Array.Empty<int>(),id)>=0;int stars=profile.gear?.relicStars!=null&&index<profile.gear.relicStars.Length?profile.gear.relicStars[index]:owned?1:0;int quality=rank>=28?2:rank>=24?1:0;string grade=quality==2?"Phẩm đỏ":quality==1?"Phẩm vàng":"Phẩm thường";rows.Add(new SceneRow{owned=owned,catalogOrder=29-rank,quality=quality,name=relicNames[index],image="Relics"+id.ToString("00"),detail=grade+" · "+(owned?"Đã sở hữu · "+Mathf.Max(1,stars)+" sao":"Chưa sở hữu"),enabled=false});}
  if(key=="Enhancement"||key=="Equipment"){int index=0;foreach(var item in profile.armor?.items??Array.Empty<ArmorItem>()){if(!item.equipped||item.count<1)continue;if(index>=rows.Count)break;var row=rows[index++];row.name=item.name+(item.enhancement>0?" +"+item.enhancement:"");row.stars=EquipmentStars(item.stars);row.canStar=item.tier==10&&item.stars>0&&item.stars<10&&item.count>=2;int starSlot=item.slot;row.secondary=()=>StartCoroutine(Mutate("equipment/armor/star/"+starSlot));var targetRow=page.Find("Layout/Viewport/Content/Row "+(index-1)+"/Icon");if(!targetRow)continue;var slotButton=targetRow.GetComponent<RawImage>();slotButton.raycastTarget=true;var inspect=slotButton.GetComponent<Button>()??slotButton.gameObject.AddComponent<Button>();inspect.onClick.RemoveAllListeners();inspect.onClick.AddListener(()=>ItemInformation(page.Find("Layout"),new Entry{name=item.name,image=item.image,armor=item},(row.primary,row.action,!busy),("Nâng sao",row.secondary,!busy&&row.canStar),("Đóng",null,true)));row.detail="+"+item.attack+(item.percent?"%":"")+" ATK\n+"+item.health+(item.percent?"%":"")+" HP";}}
  if(key=="Wings"||key=="Relics")rows.Sort((a,b)=>a.owned!=b.owned?(a.owned?-1:1):a.catalogOrder.CompareTo(b.catalogOrder));
  bool continuous=key=="Outfits"||key=="Wings"||key=="Titles"||key=="Relics";
  int capacity=sceneActions[key].Length;
  int pages=Mathf.Max(1,Mathf.CeilToInt(rows.Count/12f)),number=continuous?0:(key=="Equipment"||key=="Enhancement")?0:Mathf.Clamp(PageNumber(key),0,pages-1);if(key!="Equipment"&&key!="Enhancement")scenePageNumbers[key]=number;
  foreach(string paging in new[]{"Page","Previous","Next"})MobileUIPanelMotion.SetVisible(Page<RectTransform>(page,paging).gameObject,key!="Enhancement"&&!continuous);
  Page<Text>(page,"Page").text=(number+1)+" / "+pages;Page<Button>(page,"Previous").interactable=number>0;Page<Button>(page,"Next").interactable=number<pages-1;
  bool collection=key=="Wings"||key=="Mounts"||key=="Relics"||key=="Titles"||key=="Outfits";
  for(int i=0;i<capacity;i++)
  {
   string path="Viewport/Content/Row "+i;int index=number*12+i;var holder=Page<RectTransform>(page,path);MobileUIPanelMotion.SetVisible(holder.gameObject,index<rows.Count);sceneActions[key][i]=sceneSecondaryActions[key][i]=null;if(index>=rows.Count)continue;
   var row=rows[index];sceneActions[key][i]=row.action;sceneSecondaryActions[key][i]=row.secondary;SceneArt(Page<RawImage>(page,path+"/Icon"),row.image);if(key=="Titles"){var icon=Page<RawImage>(page,path+"/Icon");icon.enabled=false;string[] titleIds={"thien-duyen-hoi-tu","loi-dai-vo-song","van-thu-chi-ton","sect-master","kim-duyen-chi-ton","dia-mach-chi-ton"};if(titleIds[index]=="dia-mach-chi-ton")EnsureCrystalTitle(icon.rectTransform);foreach(string titleId in titleIds){var preview=icon.transform.Find(titleId);if(preview)MobileUIPanelMotion.SetVisible(preview.gameObject,titleId==titleIds[index]);}}Page<Text>(page,path+"/Name").text=row.name;Page<Text>(page,path+"/Detail").text=row.detail;var starLabel=holder.Find("Stars");if(starLabel){MobileUIPanelMotion.SetVisible(starLabel.gameObject,key=="Enhancement"||key=="Equipment");starLabel.GetComponent<Text>().text=row.stars??"";}var primary=Page<Button>(page,path+"/Primary");primary.interactable=row.enabled&&row.action!=null;MobileUIPanelMotion.SetVisible(primary.gameObject,row.action!=null);Page<Text>(page,path+"/Primary/Label").text=row.primary;if(key=="Wings"||key=="Titles"||(key=="Outfits"&&outfitChoiceItem==null))ApplyEquipButtonArt(primary,row.primary);else if(key=="Outfits")ApplyEquipButtonArt(primary,"Chọn");MobileUIPanelMotion.SetVisible(Page<Button>(page,path+"/Secondary").gameObject,key=="Crystals"||key=="Enhancement");Page<Button>(page,path+"/Secondary").interactable=row.secondary!=null&&(key!="Enhancement"||row.canStar);if(key=="Enhancement")Page<Text>(page,path+"/Secondary/Label").text="Nâng sao";
   if(key=="Titles"){
    var detail=Page<Text>(page,path+"/Detail");
    detail.rectTransform.sizeDelta=new Vector2(230,59);
    detail.rectTransform.anchoredPosition=new Vector2(16,-173);
    detail.alignment=TextAnchor.UpperLeft;
    detail.resizeTextForBestFit=true;detail.resizeTextMinSize=11;detail.resizeTextMaxSize=14;
   }
   if(key=="Relics"){var nameLabel=Page<Text>(page,path+"/Name");nameLabel.color=row.quality==2?new Color(1,.40f,.36f):row.quality==1?new Color(1,.85f,.40f):new Color(.93f,.84f,.68f);}
   if(key=="Wings"||key=="Relics")ApplyCollectionOwnership(holder,row.owned);
  }
  MobileUIPanelMotion.SetVisible(Page<Text>(page,"Empty").gameObject,rows.Count==0);MobileUIPanelMotion.SetVisible(Page<Button>(page,"Unequip").gameObject,key=="Titles"||(key=="Outfits"&&profile.equippedOutfit>0&&outfitChoiceItem==null));
  if((key=="Equipment"||key=="Enhancement")&&page.Find("Layout/Equipment Bag")){foreach(string paging in new[]{"Page","Previous","Next"})MobileUIPanelMotion.SetVisible(Page<RectTransform>(page,paging).gameObject,true);UpdateEquipmentBag(page);return;}
  Page<RectTransform>(page,"Viewport/Content").SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,key=="Outfits"?Mathf.Max(744,((rows.Count+1)/2)*272):key=="Enhancement"?744:Mathf.Max(744,(continuous?rows.Count:Mathf.Min(12,rows.Count-number*12))*(collection?250:144)));
 }
 void UpdatePortraitGhostBoat(RawImage body)
 {
  if(!body)return;
  var parts=bag?.items;
  bool unlocked=parts!=null && parts.ghostBoatProw>0 && parts.ghostBoatHull>0 &&
      parts.ghostBoatStern>0 && parts.ghostBoatOars>0;
  var rider=body.rectTransform;
  var mount=rider.parent.Find("Ghost Boat") as RectTransform;
  bool ray=parts?.jadeRayRiding==1;
  var rayMount=rider.parent.Find("Jade Ray") as RectTransform;
  if(rayMount)rayMount.gameObject.SetActive(ray);
  if(ray){
   if(mount)mount.gameObject.SetActive(false);
   if(!rayMount)rayMount=JadeRayRide.CreatePortrait(rider.parent);
   JadeRayRide.PlacePortrait(rayMount,rider);
   rider.parent.GetComponent<MobilePortraitMotion>()?.FollowRider(rider,rayMount);
   return;
  }
  if(!unlocked || parts?.rideDisabled==1)
  {
   if(mount)mount.gameObject.SetActive(false);
   return;
  }

  if(!mount)
  {
   mount=GhostBoatVisual.CreatePortrait(rider.parent).rectTransform;
  }

  var art=mount.GetComponent<RawImage>().texture;
  var seat=ExpeditionPlayerVisual.GhostBoatSeat;
  mount.anchorMin=mount.anchorMax=rider.anchorMin;
  mount.pivot=new Vector2(seat.x,seat.y);
  float ratio=ExpeditionPlayerVisual.GhostBoatWidth/ExpeditionPlayerVisual.RiderSize;
  float size=Mathf.Max(rider.rect.width,rider.rect.height)*ratio;
  mount.sizeDelta=new Vector2(size,size*art.height/art.width);
  mount.anchoredPosition=rider.anchoredPosition+
      new Vector2((.5f-rider.pivot.x)*rider.rect.width,-rider.pivot.y*rider.rect.height);
  if(mount.GetSiblingIndex()!=rider.GetSiblingIndex()-1)
   mount.SetSiblingIndex(rider.GetSiblingIndex()-(mount.GetSiblingIndex()<rider.GetSiblingIndex()?1:0));
  mount.gameObject.SetActive(true);
  rider.parent.GetComponent<MobilePortraitMotion>()?.FollowRider(rider,mount);
 }
 const string PortraitSwordGroup = "Portrait swords";
 readonly RawImage[] portraitSwords = new RawImage[4];
 RectTransform swordGroup;
 SpiritSwordAura portraitSwordPrefab;
 float portraitSwordHeightScale;

 void BindPortraitSwords(RawImage body,string sect)
 {
  bool dragon = (profile?.gear?.giaoLongLevel ?? 0) > 0;
  var prefab = SpiritSwordAura.For(sect, profile?.gear?.spiritSword, dragon);
  if (!prefab) return;
  bool rebuild = !swordGroup || swordGroup.parent != body.transform.parent || portraitSwordPrefab != prefab;
  if (rebuild)
  {
   if(swordGroup)
   {
    if(Application.isPlaying)Destroy(swordGroup.gameObject);else DestroyImmediate(swordGroup.gameObject);
   }
   swordGroup=(RectTransform)new GameObject(PortraitSwordGroup,typeof(RectTransform)).transform;
   swordGroup.SetParent(body.transform.parent,false);
   var stage=body.transform.parent;
   var leftWing=stage.Find("Wing Left");
   var rightWing=stage.Find("Wing Right");
   int layer=body.transform.GetSiblingIndex();
   if(leftWing)layer=Mathf.Min(layer,leftWing.GetSiblingIndex());
   if(rightWing)layer=Mathf.Min(layer,rightWing.GetSiblingIndex());
   swordGroup.SetSiblingIndex(layer);
   var preview = swordGroup.gameObject.AddComponent<GiaoLongSwordPortrait>();
   preview.Initialize(prefab);
   if (!preview.Frame) return;
   for(int i=0;i<portraitSwords.Length;i++)
   {
    var image=CreatePortraitSwordImage("Phi kiếm "+(i+1),swordGroup,preview.Frame);
    image.rectTransform.pivot=preview.BladePivot;
    portraitSwords[i]=image;
   }
   portraitSwordHeightScale=preview.HeightScale;
   portraitSwordPrefab=prefab;
  }
 }

 RawImage CreatePortraitSwordImage(string name,Transform parent,Texture texture)
 {
  var image=new GameObject(name,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
  image.transform.SetParent(parent,false);
  image.texture=texture;
  image.raycastTarget=false;
  image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);
  image.rectTransform.pivot=new Vector2(.5f,.5f);
  return image;
 }

 void AnimatePortraitSwords(RectTransform body,float units)
 {
  if(!swordGroup)return;
  swordGroup.localPosition=body.localPosition+(Vector3)body.rect.center;
  float height=units*ExpeditionPlayerVisual.SwordHeight*.8f*portraitSwordHeightScale;
  float clock=Time.unscaledTime*2.2f;
  for(int i=0;i<portraitSwords.Length;i++)
  {
   var blade=portraitSwords[i];
   if(!blade)continue;
   var rect=blade.rectTransform;
   rect.sizeDelta=new Vector2(height*blade.texture.width/blade.texture.height,height);
   Vector2 bladePosition=ExpeditionPlayerVisual.IdleSwordPose(i,clock,out float angle)*units;
   rect.anchoredPosition=bladePosition;
   rect.localRotation=Quaternion.Euler(0,0,angle);

  }
 }
 RawImage portraitArtifactBody;
 readonly UnityEngine.UI.Image[] portraitRelics = new UnityEngine.UI.Image[4];
 readonly RectTransform[] portraitWheels = new RectTransform[6];
 int portraitRelicCount;

 void BindPortraitArtifacts(RawImage body, DiscipleState state)
 {
  if(!body)return;
  portraitArtifactBody=body;
  var stage=body.transform.parent;
  int wheels=CultivationArtifactSelection.VisibleWheels(state.realm);
  for(int i=0;i<portraitWheels.Length;i++)
  {
   portraitWheels[i]=null;
   if(i>=wheels)continue;
   int style=CultivationArtifactSelection.WheelFor(state,i);
   portraitWheels[i]=stage.Find("Law Ring "+ExpeditionPlayerVisual.RingStyles[style]) as RectTransform;
  }

  CultivationArtifacts.Load();
  portraitRelicCount=CultivationAdornment.RelicCountForRealm(state.realm);
  for(int i=0;i<portraitRelics.Length;i++)
  {
   var image=portraitRelics[i];
   if(!image)
   {
    image=new GameObject("Portrait Relic "+i,typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
    image.transform.SetParent(stage,false);
    image.raycastTarget=false;
    image.preserveAspect=true;
    portraitRelics[i]=image;
   }
   image.sprite=i<portraitRelicCount?CultivationArtifacts.Relic(state.relicStyles[i]):null;
   image.gameObject.SetActive(image.sprite!=null);
  }

  AnimatePortraitArtifacts();
 }

 void AnimatePortraitArtifacts()
 {
  if(!portraitArtifactBody || !MobileUIPanelMotion.IsVisibleInHierarchy(portraitArtifactBody.gameObject))return;
  var body=portraitArtifactBody.rectTransform;
  float units=Mathf.Max(body.rect.width,body.rect.height)/ExpeditionPlayerVisual.RiderSize;
  AnimatePortraitSwords(body,units);
  for(int i=0;i<portraitWheels.Length;i++)
   if(portraitWheels[i])portraitWheels[i].localRotation=Quaternion.Euler(0,0,ExpeditionPlayerVisual.RingAngle(i));
  for(int i=0;i<portraitRelicCount;i++)
  {
   var image=portraitRelics[i];
   if(!image || !image.sprite)continue;
   float angle=CultivationAdornment.RelicAngle(Time.time,i,portraitRelicCount);
   var rect=image.rectTransform;
   rect.anchorMin=rect.anchorMax=body.anchorMin;
   rect.sizeDelta=Vector2.one*(units*.48f);
   rect.localPosition=body.localPosition+(Vector3)(body.rect.center+CultivationAdornment.RelicOffset(angle)*units);
   rect.localRotation=Quaternion.Euler(0,0,CultivationAdornment.RelicRotation(angle));
   bool front=CultivationAdornment.RelicInFront(angle);
   int bodyIndex=body.GetSiblingIndex(), relicIndex=rect.GetSiblingIndex();
   if(front && relicIndex<bodyIndex)rect.SetSiblingIndex(bodyIndex);
   else if(!front && relicIndex>bodyIndex)rect.SetSiblingIndex(bodyIndex);
  }
 }
 Button characterFocusExit;
 Coroutine characterFocusFade;
 RectTransform characterFocusStage;
 Vector2 characterFocusOrigin;
 Vector2 characterFocusCenter;
 readonly List<(CanvasGroup group,float alpha,bool interactive,bool raycasts)> characterFocusHidden = new();

 void BindCharacterFocus(RectTransform page)
 {
  var image=Page<RawImage>(page,"Portrait stage/Body");
  if(!image)return;
  image.raycastTarget=true;
  if(image.TryGetComponent<Button>(out _))return;
  var button=image.gameObject.AddComponent<Button>();
  button.targetGraphic=image;
  button.transition=Selectable.Transition.None;
  button.onClick.AddListener(()=>EnterCharacterFocus(page));
 }

 void HideForCharacterFocus(Transform target)
 {
  if(!target.TryGetComponent<CanvasGroup>(out var group))group=target.gameObject.AddComponent<CanvasGroup>();
  characterFocusHidden.Add((group,group.alpha,group.interactable,group.blocksRaycasts));
  group.interactable=false;
  group.blocksRaycasts=false;
 }

 void EnterCharacterFocus(RectTransform page)
 {
  if(characterFocusExit && characterFocusExit.gameObject.activeSelf)return;
  var layout=page.Find("Layout");
  var stage=layout?layout.Find("Portrait stage") as RectTransform:null;
  if(!stage)return;
  var body=Page<RawImage>(page,"Portrait stage/Body");
  characterFocusStage=stage;
  characterFocusOrigin=stage.anchoredPosition;
  var parent=stage.parent;
  var bodyRect=body.rectTransform;
  var offset=parent.InverseTransformPoint(page.TransformPoint(page.rect.center))-
   parent.InverseTransformPoint(bodyRect.TransformPoint(bodyRect.rect.center));
  characterFocusCenter=characterFocusOrigin+(Vector2)offset;
  foreach(Transform child in layout)
   if(child!=stage)HideForCharacterFocus(child);
  foreach(Transform child in stage)
  {
   string name=child.name;
   if(name=="Body" || name==PortraitSwordGroup || name=="Equipped Title" || name=="Ghost Boat" || name=="Jade Ray" || name.StartsWith("Wing ",StringComparison.Ordinal) ||
      name.StartsWith("Law Ring ",StringComparison.Ordinal) || name.StartsWith("Ring Glow ",StringComparison.Ordinal) ||
      name.StartsWith("Portrait Relic ",StringComparison.Ordinal))continue;
   HideForCharacterFocus(child);
  }

  if(!characterFocusExit)
  {
   var overlay=new GameObject("Tap anywhere to exit character focus",typeof(RectTransform),typeof(Image),typeof(Button));
   var rect=(RectTransform)overlay.transform;
   rect.SetParent(page,false);
   rect.anchorMin=Vector2.zero;
   rect.anchorMax=Vector2.one;
   rect.offsetMin=rect.offsetMax=Vector2.zero;
   var hit=overlay.GetComponent<Image>();
   hit.color=Color.clear;
   characterFocusExit=overlay.GetComponent<Button>();
   characterFocusExit.targetGraphic=hit;
   characterFocusExit.transition=Selectable.Transition.None;
   characterFocusExit.onClick.AddListener(()=>StartCharacterFocusFade(false));
  }
  characterFocusExit.transform.SetAsLastSibling();
  characterFocusExit.gameObject.SetActive(true);
  StartCharacterFocusFade(true);
 }

 void StartCharacterFocusFade(bool hiding)
 {
  if(characterFocusFade!=null)StopCoroutine(characterFocusFade);
  characterFocusExit.interactable=hiding;
  characterFocusFade=StartCoroutine(FadeCharacterFocus(hiding));
 }

 IEnumerator FadeCharacterFocus(bool hiding)
 {
  const float fadeDuration=.24f;
  const float moveDuration=.65f;
  var stage=characterFocusStage;
  var position=stage?stage.anchoredPosition:Vector2.zero;
  var destination=hiding?characterFocusCenter:characterFocusOrigin;
  var from=new float[characterFocusHidden.Count];
  for(int i=0;i<from.Length;i++)
   if(characterFocusHidden[i].group)from[i]=characterFocusHidden[i].group.alpha;
  for(float elapsed=0;elapsed<moveDuration;elapsed+=Time.unscaledDeltaTime)
  {
   float progress=Mathf.SmoothStep(0,1,elapsed/fadeDuration);
   float moveProgress=Mathf.SmoothStep(0,1,elapsed/moveDuration);
   if(stage)stage.anchoredPosition=Vector2.Lerp(position,destination,moveProgress);
   for(int i=0;i<from.Length;i++)
   {
    var saved=characterFocusHidden[i];
    if(saved.group)saved.group.alpha=Mathf.Lerp(from[i],hiding?0:saved.alpha,progress);
   }
   yield return null;
  }
  characterFocusFade=null;
  if(stage)stage.anchoredPosition=destination;
  if(!hiding)ExitCharacterFocus();
  else foreach(var saved in characterFocusHidden)
   if(saved.group)saved.group.alpha=0;
 }

 void ExitCharacterFocus()
 {
  if(characterFocusFade!=null){StopCoroutine(characterFocusFade);characterFocusFade=null;}
  if(characterFocusStage)characterFocusStage.anchoredPosition=characterFocusOrigin;
  characterFocusStage=null;
  if(characterFocusExit)characterFocusExit.gameObject.SetActive(false);
  foreach(var saved in characterFocusHidden)
  {
   if(!saved.group)continue;
   saved.group.alpha=saved.alpha;
   saved.group.interactable=saved.interactive;
   saved.group.blocksRaycasts=saved.raycasts;
  }
  characterFocusHidden.Clear();
 }
}
