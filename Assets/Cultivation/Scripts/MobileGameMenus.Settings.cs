using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public sealed partial class MobileGameMenus {
 RectTransform settingsRoot,settingsLayout;
 void BindSettings(){settingsRoot=SceneRect("Settings Scene UI");if(!settingsRoot)return;settingsLayout=settingsRoot.Find("Panel") as RectTransform;var home=SceneRect("Mobile Home UI");var open=home?home.Find("Safe Area/Settings Button"):null;if(open){var b=open.GetComponent<Button>();b.onClick.RemoveAllListeners();b.onClick.AddListener(OpenSettings);}
 settingsLayout.Find("Close").GetComponent<Button>().onClick.AddListener(()=>MobileUIPanelMotion.SetVisible(settingsRoot.gameObject,false));
 foreach(string name in new[]{"Music","Sound"}){string key=name;var slider=settingsLayout.Find(name+"/Slider").GetComponent<Slider>();slider.SetValueWithoutNotify(PlayerPrefs.GetFloat("Mobile."+key+"Volume",.8f));slider.onValueChanged.AddListener(value=>{PlayerPrefs.SetFloat("Mobile."+key+"Volume",value);ApplySettingsAudio();});var toggle=settingsLayout.Find(name+"/Enabled").GetComponent<Toggle>();toggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("Mobile."+key+"Enabled",1)==1);toggle.onValueChanged.AddListener(value=>{PlayerPrefs.SetInt("Mobile."+key+"Enabled",value?1:0);ApplySettingsAudio();});}
 for(int i=0;i<3;i++){int quality=i;var toggle=settingsLayout.Find("Quality "+i).GetComponent<Toggle>();toggle.onValueChanged.RemoveAllListeners();toggle.SetIsOnWithoutNotify(MobileGraphicsSettings.Selected==i);toggle.onValueChanged.AddListener(value=>{if(!value){if(!toggle.group&&MobileGraphicsSettings.Selected==quality)SyncGraphicsToggles();return;}MobileGraphicsSettings.Select(quality);SyncGraphicsToggles();});}
 SyncGraphicsToggles();
 BindDeleteAccount();
 settingsLayout.Find("Logout").GetComponent<Button>().onClick.AddListener(()=>StartCoroutine(SettingsLogout()));settingsLayout.Find("Redeem").GetComponent<Button>().onClick.AddListener(()=>{MobileUIPanelMotion.SetVisible(settingsLayout.Find("Redeem Form").gameObject,true);settingsLayout.Find("Redeem Form/Message").GetComponent<Text>().text="Tính năng đổi mã quà chưa được kết nối máy chủ.";});settingsLayout.Find("Redeem Form/Close").GetComponent<Button>().onClick.AddListener(()=>MobileUIPanelMotion.SetVisible(settingsLayout.Find("Redeem Form").gameObject,false));MobileUIPanelMotion.SetVisible(settingsRoot.gameObject,false);ApplySettingsAudio();}
 void SyncGraphicsToggles(){if(!settingsLayout)return;for(int i=0;i<3;i++){var part=settingsLayout.Find("Quality "+i);var toggle=part?part.GetComponent<Toggle>():null;if(toggle)toggle.SetIsOnWithoutNotify(MobileGraphicsSettings.Selected==i);}}
 void OpenSettings(){if(!settingsRoot)BindSettings();if(!settingsRoot)return;CloseSceneScreens();MobileUIPanelMotion.SetVisible(settingsRoot.gameObject,true);settingsRoot.SetAsLastSibling();SyncGraphicsToggles();Canvas.ForceUpdateCanvases();MobileSafeArea.Fit(settingsLayout,new Vector2(430,680));settingsLayout.Find("Account").GetComponent<Text>().text="ID: "+(State?.userId??"—")+"\nPhiên bản: v"+Application.version;}
 [Serializable] sealed class DeleteAccountRequest { public string password; public bool confirm = true; }
 RectTransform deleteAccountDialog;
 InputField deleteAccountPassword;
 Text deleteAccountMessage;
 Button confirmDeleteAccount, cancelDeleteAccount;
 bool deletingAccount;

 void BindDeleteAccount()
 {
     HuntButton(settingsLayout,"Xóa tài khoản",105,580,180,40,OpenDeleteAccount);
     deleteAccountDialog = HuntRect(settingsLayout,"Xác nhận xóa tài khoản",0,0,390,650);
     deleteAccountDialog.gameObject.AddComponent<Image>().color = HuntInk;
     HuntText(deleteAccountDialog,"Xóa tài khoản",25,95,340,48,24,HuntGold,TextAnchor.MiddleCenter);
     HuntText(deleteAccountDialog,
         "Bạn sẽ được đăng xuất trên mọi thiết bị. Nhân vật và dữ liệu tài khoản được lưu trong 30 ngày, sau đó sẽ bị xóa vĩnh viễn.",
         35,162,320,112,17,Color.white);
     HuntText(deleteAccountDialog,"Nhập mật khẩu hiện tại để xác nhận",35,284,320,36,16,HuntGold);
     var box = HuntRect(deleteAccountDialog,"Mật khẩu",35,326,320,46);
     var background = box.gameObject.AddComponent<Image>();
     background.color = HuntJade;
     deleteAccountPassword = box.gameObject.AddComponent<InputField>();
     deleteAccountPassword.targetGraphic = background;
     deleteAccountPassword.textComponent = HuntText(box,"",10,0,300,46,18,Color.white);
     deleteAccountPassword.contentType = InputField.ContentType.Password;
     deleteAccountPassword.characterLimit = 128;
     deleteAccountMessage = HuntText(deleteAccountDialog,"",35,381,320,68,15,HuntGold);
     cancelDeleteAccount = HuntButton(deleteAccountDialog,"Quay lại",35,470,145,46,CloseDeleteAccount);
     confirmDeleteAccount = HuntButton(deleteAccountDialog,"Xác nhận xóa",202,470,153,46,
         ()=> { if (!deletingAccount) StartCoroutine(SubmitDeleteAccount()); });
     confirmDeleteAccount.targetGraphic.color = new Color(.48f,.17f,.16f);
     deleteAccountDialog.gameObject.SetActive(false);
 }

 void OpenDeleteAccount()
 {
     deleteAccountPassword.text = "";
     deleteAccountMessage.text = "";
     deleteAccountDialog.SetAsLastSibling();
     deleteAccountDialog.gameObject.SetActive(true);
 }

 void CloseDeleteAccount()
 {
     deleteAccountPassword.text = "";
     deleteAccountDialog.gameObject.SetActive(false);
 }

 IEnumerator SubmitDeleteAccount()
 {
     if (deleteAccountPassword.text.Length < 8) {
         deleteAccountMessage.text = "Hãy nhập mật khẩu hiện tại.";
         yield break;
     }
     string payload = JsonUtility.ToJson(new DeleteAccountRequest { password = deleteAccountPassword.text });
     deleteAccountPassword.text = "";
     deletingAccount = true;
     cancelDeleteAccount.interactable = confirmDeleteAccount.interactable = deleteAccountPassword.interactable = false;
     deleteAccountMessage.text = "Đang gửi yêu cầu…";
     bool accepted = false;
     yield return Request("mobile/account-deletion",payload,_=>accepted=true,note:message=>deleteAccountMessage.text=message);
     deletingAccount = false;
     cancelDeleteAccount.interactable = confirmDeleteAccount.interactable = deleteAccountPassword.interactable = true;
     if (accepted) {
         MobileEntry.ClearSession();
         SceneManager.LoadScene("MobileEntry");
     }
 }

 void ApplySettingsAudio()
 {
     foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
     {
         bool music = source.loop || source.name.IndexOf("music", StringComparison.OrdinalIgnoreCase) >= 0;
         ApplyAudioPreferences(source, music);
     }
 }

 internal static void ApplyAudioPreferences(AudioSource source, bool music)
 {
     string key = music ? "Mobile.Music" : "Mobile.Sound";
     source.mute = PlayerPrefs.GetInt(key + "Enabled", 1) != 1;
     source.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(key + "Volume", .8f));
 }
 IEnumerator SettingsLogout(){bool success=false;yield return Request("logout","{}",_=>success=true);if(!success){settingsLayout.Find("Account").GetComponent<Text>().text="Chưa đăng xuất được. Hãy thử lại.";yield break;}PlayerPrefs.Save();MobileEntry.ClearSession();SceneManager.LoadScene("MobileEntry");}
 [System.Serializable]
 sealed class HuntEventStatus { public bool active, crystalSelected; public string crystalPhase, crystalDay; }

 [Serializable]
 sealed class LivestreamEventStatus { public bool enabled; public string url; }

 // Measured opaque bounds of the UI artwork, excluding transparent texture padding.
 const float SettingsDiscFraction = 735f / 1254f, EventDiscFraction = 234f / 256f;
 RectTransform homeEventRow, eventSettings;
 Button eventToggle;
 CanvasGroup liveSlot, huntSlot, crystalSlot;
 RectTransform crystalOverlay, crystalCard;
 MobileHomeSideIcons homeSideIcons;
 bool? huntActive;
 bool liveAvailable, eventsExpanded;

 int huntRequestVersion;
 float eventProgress;

 void BindHomeEventMenu()
 {
  if (homeEventRow) return;
  eventSettings = safe.Find("Settings Button") as RectTransform;
  if (!eventSettings) return;
  homeSideIcons = safe.GetComponentInChildren<MobileHomeSideIcons>(true);
  homeEventRow = new GameObject("Home Event Shortcuts", typeof(RectTransform)).GetComponent<RectTransform>();
  homeEventRow.SetParent(safe, false);
  homeEventRow.anchorMin = homeEventRow.anchorMax = Vector2.one;
  homeEventRow.pivot = new Vector2(.5f, 1);
  homeEventRow.sizeDelta = Vector2.zero;

  var live = MakeEventButton("Livestream Event Button", "Icon-Livestream");
  live.GetComponent<RawImage>().material = GameResources.Load<Material>("Mobile/UI/MenuIcons/LivestreamOrbit");
  liveSlot = live.gameObject.AddComponent<CanvasGroup>();
  live.onClick.AddListener(() => StartCoroutine(UpdateLivestreamButton(live, true)));

  var hunt = MakeEventButton("Hunt Event Button", "Icon-HuntEvent");
  huntSlot = hunt.gameObject.AddComponent<CanvasGroup>();
  hunt.onClick.AddListener(OpenHuntGuide);
  var crystal = MakeEventButton("Huyền Tinh Địa Uyên", "Icon-CrystalEvent");
  crystalSlot = crystal.gameObject.AddComponent<CanvasGroup>();
  crystal.onClick.AddListener(OpenCrystalGuide);

  eventToggle = MakeEventButton("Sự kiện", "Icon-EventMenu");
  eventToggle.onClick.AddListener(() => eventsExpanded = !eventsExpanded);
  LayoutHomeEventRow();
  StartCoroutine(PollLivestreamButton(live));
  StartCoroutine(PollHuntEventShortcut(hunt));
 }

 Button MakeEventButton(string buttonName, string iconName)
 {
  var obj = new GameObject(buttonName, typeof(RectTransform), typeof(RawImage), typeof(Button));
  var rect = (RectTransform)obj.transform;
  rect.SetParent(homeEventRow, false);
  rect.pivot = new Vector2(.5f, 1);
  rect.sizeDelta = Vector2.one * (eventSettings.rect.width * SettingsDiscFraction / EventDiscFraction);
  rect.anchoredPosition = Vector2.zero;
  var art = obj.GetComponent<RawImage>();
  art.texture = GameResources.Load<Texture2D>("Mobile/UI/MenuIcons/" + iconName);
  var button = obj.GetComponent<Button>();
  // Align the painted outer rim with the 232/256 diameter of the LIVE and menu art.
  if (iconName == "Icon-HuntEvent")
  {
   float span = (1216f / 1254f) / (232f / 256f);
   art.uvRect = new Rect(621f/1254f-span*.5f, 626f/1254f-span*.5f, span, span);
  }
  button.targetGraphic = art;
  obj.AddComponent<MobileUIFeedback>();
  return button;
 }

 void LayoutHomeEventRow()
 {
  if (!eventToggle) return;
  if (crystalOverlay && crystalOverlay.gameObject.activeSelf) MobileSafeArea.Fit(crystalCard,new Vector2(420,586),8);
  if(huntOverlay && huntOverlay.gameObject.activeSelf) MobileSafeArea.Fit(huntCard,new Vector2(420,586),8);
  float scale = MobileHomeSideIcons.UseDesktopLayout ? .48f * MobileHomeSideIcons.DesktopHudScale(safe) : 1f;
  float size = ((RectTransform)eventToggle.transform).rect.width;
  var bounds = eventSettings.rect;
  float columnX = eventSettings.anchoredPosition.x + (bounds.xMin + bounds.width * (618f / 1254f)) * scale;
  float captionBottom = eventSettings.anchoredPosition.y + (bounds.yMax - bounds.height * (1075f / 1254f)) * scale;
  float diameter = size * EventDiscFraction * scale;
  float gap = diameter * .18f;
  float padding = (size * scale - diameter) * .5f;
  var position = new Vector2(columnX, captionBottom - gap + padding);
  if (homeEventRow.anchoredPosition != position) homeEventRow.anchoredPosition = position;
  if (homeEventRow.localScale.x != scale) homeEventRow.localScale = Vector3.one * scale;
  if (homeSideIcons)
  {
   homeSideIcons.EventColumnX = columnX;
   homeSideIcons.EventToggleSize = diameter * (512f / 452f);
   homeSideIcons.EventTopInset = -captionBottom + gap * 2 + diameter - (homeSideIcons.EventToggleSize - diameter) * .5f;
  }
  eventProgress = Mathf.MoveTowards(eventProgress, eventsExpanded ? 1f : 0f, Time.unscaledDeltaTime / .28f);
  float eased = Mathf.SmoothStep(0, 1, eventProgress);
  float step = size + 12f;
  LayoutEventSlot(liveSlot, liveAvailable, step, eased);
  LayoutEventSlot(huntSlot, true, liveAvailable ? step * 2 : step, eased);
  LayoutEventSlot(crystalSlot, true, liveAvailable ? step * 3 : step * 2, eased);
 }

 void LayoutEventSlot(CanvasGroup slot, bool available, float distance, float eased)
 {
  bool visible = available && eventProgress > 0;
  if (slot.gameObject.activeSelf != visible) slot.gameObject.SetActive(visible);
  if (!visible) return;
  var rect = (RectTransform)slot.transform;
  var position = new Vector2(-distance * eased, 0f);
  if (rect.anchoredPosition != position) rect.anchoredPosition = position;
  if (slot.alpha != eased) slot.alpha = eased;
  bool input = eventsExpanded && eventProgress >= 1;
  if (slot.blocksRaycasts != input) slot.blocksRaycasts = slot.interactable = input;
 }

 IEnumerator PollLivestreamButton(Button button)
 {
  var interval = new WaitForSecondsRealtime(30);
  while (button)
  {
   if (button.interactable) yield return UpdateLivestreamButton(button, false);
   yield return interval;
  }
 }

 IEnumerator UpdateLivestreamButton(Button button, bool open)
 {
  if (open) button.interactable = false;
  string url = null;
  yield return Request("mobile/livestream-event", null, json =>
  {
   var data = JsonUtility.FromJson<LivestreamEventStatus>(json);
   if (data != null && data.enabled && Uri.TryCreate(data.url, UriKind.Absolute, out var uri)
       && uri.Scheme == Uri.UriSchemeHttps && uri.Host.Length > 0 && uri.UserInfo.Length == 0)
    url = uri.AbsoluteUri;
  }, note: _ => {});
  if (!button || (!open && !button.interactable)) yield break;
  liveAvailable = url != null;
  if (open)
  {
   button.interactable = true;
   if (url != null) Application.OpenURL(url);
  }
 }

 IEnumerator ReadHuntStatus(Button button, bool enter)
 {
  int version = ++huntRequestVersion;
  if (enter) { huntEntering = true; button.interactable = false; }
  HuntEventStatus status = null;
  if (!string.IsNullOrEmpty(MobileEntry.SessionCookie))
   yield return Request("mobile/expedition/event-status", null, json =>
    status = JsonUtility.FromJson<HuntEventStatus>(json), note: _ => {});
  if (!button || version != huntRequestVersion) yield break;
  bool? active = status?.active;
  if (!enter && status != null && status.crystalSelected && !string.IsNullOrEmpty(status.crystalDay)
      && (status.crystalPhase == "prepare" || status.crystalPhase == "running")
      && Application.CanStreamedLevelBeLoaded(MobileExpeditionLoading.LoadingScene))
  {
   string key = "CrystalGathering." + InventoryAccount;
   if (PlayerPrefs.GetString(key) != status.crystalDay)
   {
    MobileExpeditionLoading.SelectMap(false, true);
    if (SceneManager.LoadSceneAsync(MobileExpeditionLoading.LoadingScene) != null)
    {
     PlayerPrefs.SetString(key, status.crystalDay);
     PlayerPrefs.Save();
     huntEntering = true;
     yield break;
    }
   }
  }
  huntActive = active;
  UpdateHuntFooter();
  if (!enter) yield break;
  if (active == true && Application.CanStreamedLevelBeLoaded(MobileExpeditionLoading.LoadingScene))
  {
   MobileExpeditionLoading.SelectMap(false);
   SceneManager.LoadSceneAsync(MobileExpeditionLoading.LoadingScene);
  }
  else { huntEntering = false; UpdateHuntFooter(); }
 }

 IEnumerator PollHuntEventShortcut(Button button)
 {
  var interval = new WaitForSecondsRealtime(15);
  while (button)
  {
   if (!huntEntering) yield return ReadHuntStatus(button, false);
   yield return interval;
  }
 }
 [Serializable] sealed class HuntGuideData { public HuntLeader[] leaders; public HuntReward[] rewards; public long finishedAt; }
 [Serializable] sealed class HuntLeader { public int rank; public string name, points; }
 [Serializable] sealed class HuntReward { public int rank, equipment7, mountBox5, ten, enhanceStone; }
 RectTransform huntOverlay, huntCard, huntContent;
 Text huntFoot;
 Button huntEnter;
 readonly Button[] huntTabs = new Button[3];
 int huntTab, huntLoad;
 bool huntEntering, huntLoading;
 HuntGuideData huntData;
 static readonly Color HuntInk = new Color(.035f,.12f,.14f), HuntJade = new Color(.09f,.30f,.29f);
 static readonly Color HuntGold = new Color(1,.82f,.50f), HuntPaper = new Color(.9f,.95f,.89f);

 RectTransform HuntRect(Transform parent, string label, float x, float y, float w, float h)
 {
  var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
  rect.SetParent(parent,false);
  rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
  rect.anchoredPosition = new Vector2(x,-y);
  rect.sizeDelta = new Vector2(w,h);
  return rect;
 }
 Text HuntText(Transform parent,string value,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
 {
  var text = HuntRect(parent,"Chữ",x,y,w,h).gameObject.AddComponent<MobileSharpText>();
  text.font=font; text.fontSize=size; text.text=value; text.color=color; text.alignment=align;
  text.supportRichText=false; text.raycastTarget=false;
  return text;
 }
 Button HuntButton(Transform parent,string label,float x,float y,float w,float h,UnityEngine.Events.UnityAction click)
 {
  var rect=HuntRect(parent,label,x,y,w,h);
  var bg=rect.gameObject.AddComponent<Image>(); bg.color=HuntJade;
  var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=bg; button.onClick.AddListener(click);
  HuntText(rect,label,2,0,w-4,h,15,HuntGold,TextAnchor.MiddleCenter);
  return button;
 }
 void OpenCrystalGuide()
 {
  if (!crystalOverlay)
  {
   crystalOverlay = HuntRect(safe,"Cẩm nang Huyền Tinh",0,0,0,0);
   crystalOverlay.anchorMin = Vector2.zero;
   crystalOverlay.anchorMax = Vector2.one;
   crystalOverlay.offsetMin = crystalOverlay.offsetMax = Vector2.zero;
   crystalOverlay.gameObject.AddComponent<Image>().color = new Color(.01f,.035f,.045f,.86f);
   crystalCard = HuntRect(crystalOverlay,"Bảng Huyền Tinh",0,0,420,586);
   crystalCard.anchorMin = crystalCard.anchorMax = crystalCard.pivot = Vector2.one * .5f;
   var frame = crystalCard.gameObject.AddComponent<Image>();
   frame.sprite = GameResources.Load<Sprite>("Mobile/UI/Inventory/Item-Description-Scroll");
   if (frame.sprite) { frame.type = Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 6; }
   else frame.color = HuntInk;
   var icon = HuntRect(crystalCard,"Tinh thạch",20,22,60,60).gameObject.AddComponent<RawImage>();
   icon.texture = GameResources.Load<Texture2D>("Mobile/UI/MenuIcons/Icon-CrystalEvent");
   icon.raycastTarget = false;
   HuntText(crystalCard,"Huyền Tinh Địa Uyên",90,23,240,35,22,HuntGold);
   HuntText(crystalCard,"Thứ Ba · Thứ Năm · Thứ Bảy",90,60,243,24,15,HuntPaper);
   HuntButton(crystalCard,"Đóng",337,30,61,36,()=>crystalOverlay.gameObject.SetActive(false));
   string[] titles = {"Cách chơi","BXH kỳ trước","Phần thưởng"};
   for (int i=0;i<3;i++)
   {
    int tab=i;
    crystalTabs[i]=HuntButton(crystalCard,titles[i],20+128*i,101,124,39,()=>ShowCrystalTab(tab));
   }
   var enter = HuntButton(crystalCard,"Vào bản đồ",132,519,156,40,()=>{
    MobileExpeditionLoading.SelectMap(false,true);
    crystalOverlay.gameObject.SetActive(false);
    SceneManager.LoadSceneAsync(MobileExpeditionLoading.LoadingScene);
   });
   enter.interactable = Application.CanStreamedLevelBeLoaded(MobileExpeditionLoading.LoadingScene)
    && Application.CanStreamedLevelBeLoaded(MobileExpeditionMapPicker.MineScene);
  }
  crystalOverlay.gameObject.SetActive(true);
  crystalOverlay.SetAsLastSibling();
  ShowCrystalTab(0);
  MobileSafeArea.Fit(crystalCard,new Vector2(420,586),8);
 }
 [Serializable] sealed class CrystalGuideData { public long finishedAt; public CrystalLeader[] leaders; public Items[] rewards; }
 [Serializable] sealed class CrystalLeader { public string name; public double damage; }
 readonly Button[] crystalTabs=new Button[3];
 RectTransform crystalContent;
 int crystalLoad;
 void ShowCrystalTab(int tab)
 {
  int version=++crystalLoad;
  if(crystalContent){crystalContent.gameObject.SetActive(false);Destroy(crystalContent.gameObject);}
  crystalContent=HuntRect(crystalCard,"Nội dung",26,154,368,350);
  for(int i=0;i<3;i++)crystalTabs[i].targetGraphic.color=i==tab?new Color(.46f,.30f,.13f):HuntJade;
  if(tab!=0){StartCoroutine(LoadCrystalTab(tab,version));return;}
  string[] titles={"20:55 · Tập kết","21:00 · Săn yêu thú","21:15 · Kỳ Lân Trấn Mạch"};
  string[] rules={"Tu sĩ tập trung trong vòng bảo hộ. Suốt sự kiện, các tu sĩ ở chế độ hòa bình.","250 quái xuất hiện khắp địa uyên. Quái tăng viện có 30% cơ hội rơi Hòm Huyền Tinh bậc I–III.","Tu sĩ được dịch chuyển đến siêu boss. Tổng sát thương mỗi người gây lên boss quyết định thứ hạng."};
  for(int i=0;i<3;i++){
   HuntText(crystalContent,titles[i],0,108*i,368,30,19,HuntGold);
   HuntText(crystalContent,rules[i],0,108*i+34,368,72,17,HuntPaper,TextAnchor.UpperLeft);
  }
 }
 IEnumerator LoadCrystalTab(int tab,int version)
 {
  var status=HuntText(crystalContent,"Đang tải…",0,0,368,42,17,HuntPaper);
  CrystalGuideData data=null;
  yield return Request("mobile/expedition/crystal-guide",null,json=>data=JsonUtility.FromJson<CrystalGuideData>(json),note:_=>{});
  if(version!=crystalLoad || !status || !crystalOverlay.gameObject.activeInHierarchy)yield break;
  if(data==null){status.text="Chưa tải được dữ liệu.";HuntButton(crystalContent,"Thử lại",0,55,120,40,()=>ShowCrystalTab(tab));yield break;}
  if(tab==1){
   if(data.leaders==null || data.leaders.Length==0){status.text="Chưa có kết quả kỳ chính thức.";yield break;}
   status.text="Top sát thương · "+DateTimeOffset.FromUnixTimeSeconds(data.finishedAt).ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy");
   for(int i=0;i<Mathf.Min(10,data.leaders.Length);i++){
    var r=data.leaders[i];int y=45+i*29;
    HuntText(crystalContent,"#"+(i+1),0,y,38,28,15,HuntGold);
    var name=HuntText(crystalContent,r.name,40,y,180,28,15,HuntPaper);
    name.resizeTextForBestFit=true;name.resizeTextMinSize=10;name.resizeTextMaxSize=15;
    HuntText(crystalContent,r.damage.ToString("N0"),224,y,144,28,15,HuntPaper,TextAnchor.MiddleRight);
   }
   yield break;
  }
  status.text="Thưởng qua thư theo hạng sát thương";
  string[] cols={"Hạng","Hòm đá V","Hộp pháp bảo","Đan 10 giờ","Đá CH"};
  int[] left={0,49,124,226,312,368};
  for(int i=0;i<5;i++)HuntText(crystalContent,cols[i],left[i],50,left[i+1]-left[i],38,14,HuntGold,TextAnchor.MiddleCenter);
  var rewards=data.rewards??Array.Empty<Items>();
  int yRow=92;
  for(int i=0;i<rewards.Length;i++){
   int end=i;var r=rewards[i];
   while(end+1<rewards.Length && rewards[end+1].gemChest5==r.gemChest5 && rewards[end+1].relic==r.relic && rewards[end+1].ten==r.ten && rewards[end+1].enhanceStone==r.enhanceStone)end++;
   string[] cells={end==i?(i+1).ToString():(i+1)+"–"+(end+1),r.gemChest5.ToString(),r.relic.ToString(),r.ten.ToString(),r.enhanceStone.ToString()};
   for(int j=0;j<5;j++)HuntText(crystalContent,cells[j],left[j],yRow,left[j+1]-left[j],30,16,HuntPaper,TextAnchor.MiddleCenter);
   i=end;yRow+=40;
  }
  var title=GameResources.Load<GameObject>("Mobile/UI/Titles/dia-mach-chi-ton");
  if(title){
   var slot=HuntRect(crystalContent,"Danh hiệu Địa Mạch Chí Tôn",0,yRow,368,48);
   var preview=(RectTransform)Instantiate(title,slot,false).transform;
   preview.localScale=Vector3.one*.70f;
  }
  HuntText(crystalContent,"Kết liễu boss: 100.000 tiền đồng và 5 rương Huyền Tinh bậc III. Lượt thử nghiệm không phát quà.",0,yRow+52,368,54,15,HuntPaper);
 }
 void OpenHuntGuide()
 {
  if (!huntOverlay)
  {
   huntOverlay=HuntRect(safe,"Cẩm nang Yêu Thú",0,0,0,0);
   huntOverlay.anchorMax=Vector2.one; huntOverlay.anchorMin=Vector2.zero;
   huntOverlay.offsetMin=huntOverlay.offsetMax=Vector2.zero;
   huntOverlay.gameObject.AddComponent<Image>().color=new Color(.01f,.035f,.045f,.86f);
   huntCard=HuntRect(huntOverlay,"Bảng sự kiện",0,0,420,586);
   huntCard.anchorMin=huntCard.anchorMax=huntCard.pivot=Vector2.one*.5f;
   var frame=huntCard.gameObject.AddComponent<Image>();
   frame.sprite=GameResources.Load<Sprite>("Mobile/UI/Inventory/Item-Description-Scroll");
   if(frame.sprite){frame.type=Image.Type.Sliced;frame.pixelsPerUnitMultiplier=6;}else frame.color=HuntInk;
   var icon=HuntRect(huntCard,"Yêu Thú",21,24,58,58).gameObject.AddComponent<RawImage>();
   icon.texture=GameResources.Load<Texture2D>("Mobile/UI/MenuIcons/Icon-HuntEvent");icon.raycastTarget=false;
   HuntText(huntCard,"Yêu Thú Bạo Động",88,23,248,38,24,HuntGold);
   HuntText(huntCard,"Man Hoang Thảo Nguyên",89,59,238,23,14,HuntPaper);
   HuntButton(huntCard,"Đóng",338,29,60,37,CloseHuntGuide);
   string[] tabs={"Cách chơi","BXH kỳ trước","Phần thưởng"};
   for(int i=0;i<tabs.Length;i++){int index=i;huntTabs[i]=HuntButton(huntCard,tabs[i],20+128*i,101,124,39,()=>{huntTab=index;DrawHuntGuide();});}
   huntFoot=HuntText(huntCard,"",24,516,217,47,15,HuntPaper);
   huntEnter=HuntButton(huntCard,"Vào sự kiện",251,519,145,42,()=>StartCoroutine(ReadHuntStatus(huntEnter,true)));
  }
  huntOverlay.gameObject.SetActive(true); huntOverlay.SetAsLastSibling();
  huntTab=0; UpdateHuntFooter(); StartCoroutine(LoadHuntGuide());
 }
 void CloseHuntGuide(){huntOverlay.gameObject.SetActive(false);huntLoad++;}
 IEnumerator LoadHuntGuide()
 {
  int version=++huntLoad;huntLoading=true;huntData=null;DrawHuntGuide();
  yield return Request("mobile/expedition/event-guide",null,json=>{
   if(version==huntLoad)huntData=JsonUtility.FromJson<HuntGuideData>(json);
  },note:_=>{});
  if(version!=huntLoad)yield break;
  huntLoading=false;DrawHuntGuide();
 }
 void UpdateHuntFooter()
 {
  if(!huntFoot)return;
  huntFoot.text=huntActive==true?"Sự kiện đang mở":huntActive==false?"Sự kiện chưa diễn ra":"Đang kiểm tra sự kiện…";
  huntEnter.interactable=huntActive==true && !huntEntering;
 }
 void DrawHuntGuide()
 {
  if(!huntCard || !huntOverlay.gameObject.activeSelf)return;
  if(huntContent){huntContent.gameObject.SetActive(false);Destroy(huntContent.gameObject);}
  huntContent=HuntRect(huntCard,"Nội dung",25,153,370,350);
  for(int i=0;i<3;i++)huntTabs[i].targetGraphic.color=i==huntTab?new Color(.46f,.30f,.13f):HuntJade;
  if(huntTab==0)
  {
   string[] headings={"20:55 · Tập kết thứ 2, 4, 6 và CN","21:00 · Săn yêu thú","Tranh điểm giữa các tông","Vòng bo và hồi sinh"};
   string[] rules={"Mỗi tông chọn tối đa 16 tu sĩ theo lực chiến. Tu sĩ ngoài danh sách có thể vào xem.",
    "Khi quái bị hạ, điểm chia theo sát thương đóng góp. Yêu thú vương cho gấp 5 lần điểm.",
    "Hạ tu sĩ khác tông để đoạt 20% điểm của đối thủ. BXH ưu tiên tổng điểm, sau đó đến số lần hạ gục.",
    "Vòng an toàn thu hẹp mỗi 5 phút. Mỗi tu sĩ có 5 lần hồi sinh, sau đó chuyển sang quan chiến."};
   for(int i=0;i<4;i++){HuntText(huntContent,headings[i],0,85*i,370,26,17,HuntGold);HuntText(huntContent,rules[i],0,85*i+28,370,54,15,HuntPaper,TextAnchor.UpperLeft);}
   return;
  }
  if(huntLoading || huntData==null)
  {
   HuntText(huntContent,huntLoading?"Đang tải từ máy chủ…":"Chưa tải được dữ liệu sự kiện.",0,70,370,48,17,HuntPaper,TextAnchor.MiddleCenter);
   if(!huntLoading)HuntButton(huntContent,"Thử lại",122,140,126,40,()=>StartCoroutine(LoadHuntGuide()));
   return;
  }
  if(huntTab==1)
  {
   if(huntData.leaders==null || huntData.leaders.Length==0){HuntText(huntContent,"Chưa có kết quả kỳ trước.",0,70,370,48,17,HuntPaper,TextAnchor.MiddleCenter);return;}
   string date=DateTimeOffset.FromUnixTimeSeconds(huntData.finishedAt).ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy");
   HuntText(huntContent,"Kỳ "+date,0,0,270,28,17,HuntGold);
   HuntText(huntContent,"Điểm",274,0,96,28,15,HuntGold,TextAnchor.MiddleRight);
   int y=36;
   foreach(var row in huntData.leaders)
   {
    HuntText(huntContent,"#"+row.rank,0,y,38,29,15,HuntGold);
    var name=HuntText(huntContent,row.name,40,y,232,29,15,HuntPaper);
    name.horizontalOverflow=HorizontalWrapMode.Wrap; name.resizeTextForBestFit=true;name.resizeTextMinSize=11;name.resizeTextMaxSize=15;
    HuntText(huntContent,long.TryParse(row.points,out long pts)?pts.ToString("N0"):"—",276,y,94,29,15,HuntPaper,TextAnchor.MiddleRight);y+=30;
   }
   return;
  }
  HuntText(huntContent,"Thưởng qua thư khi kết thúc kỳ xếp hạng",0,0,370,28,17,HuntGold);
  HuntText(huntContent,"Hạng",0,41,70,28,14,HuntPaper);
  string[] columns={"Hòm TB VII","Linh thú V","Đan 10 giờ","Đá CH"};
  for(int i=0;i<4;i++)HuntText(huntContent,columns[i],65+76*i,41,76,28,13,HuntPaper,TextAnchor.MiddleCenter);
  int top=76;
  var rewards=huntData.rewards??Array.Empty<HuntReward>();
  for(int i=0;i<rewards.Length;i++)
  {
   var r=rewards[i];int end=i;
   while(end+1<rewards.Length){var n=rewards[end+1];if(n.equipment7!=r.equipment7||n.mountBox5!=r.mountBox5||n.ten!=r.ten||n.enhanceStone!=r.enhanceStone)break;end++;}
   HuntText(huntContent,end==i?"#"+r.rank:"#"+r.rank+"–"+rewards[end].rank,0,top,65,32,16,HuntGold);
   int[] amounts={r.equipment7,r.mountBox5,r.ten,r.enhanceStone};
   for(int j=0;j<4;j++)HuntText(huntContent,"×"+amounts[j],65+76*j,top,76,32,16,HuntPaper,TextAnchor.MiddleCenter);
   top+=36;i=end;
  }
  HuntText(huntContent,"Hạng 1 nhận thêm danh hiệu",0,top+20,370,28,15,HuntPaper);
  var prefab=GameResources.Load<GameObject>("Mobile/UI/Titles/van-thu-chi-ton");
  if(prefab)
  {
   var slot=HuntRect(huntContent,"Danh hiệu hạng 1",0,top+49,370,76);
   var title=(RectTransform)Instantiate(prefab,slot,false).transform;
   title.localScale=Vector3.one*Mathf.Min(300f/title.sizeDelta.x,72f/title.sizeDelta.y);
  }
  else HuntText(huntContent,"Vạn Thú Chí Tôn",0,top+49,370,38,23,HuntGold);
 }
}
