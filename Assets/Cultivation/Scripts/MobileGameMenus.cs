using System;

using System.Collections;

using System.Collections.Generic;

using System.Reflection;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.Networking;



// Authenticated mobile menus. Progress and item mutations are owned by the server.

public sealed partial class MobileGameMenus : MonoBehaviour

{

 [Serializable] class Gear {public string spiritSword;public int[] wingStars,mounts,extraMounts,relics,relicStars;public int wing,mountSet,giaoLongLevel;}

 [Serializable] class ArmorItem {public int slot,tier,count,stored,stars,enhancement;public string name,image,storedItemId;public float attack,health;public bool percent,equipped;}

 [Serializable] class Armor {public ArmorItem[] items;public int[] enhancements;}

 [Serializable] class GemItem {public int type,tier,count;public string name,stat,image;public float value;public bool percent,equipped;}

 [Serializable] class Gems {public int[] equipped;public GemItem[] items;}

 [Serializable] class Experience {public float percent;}

 [Serializable] class EquippedTitle {public string id,name,image;}
 [Serializable] class Profile {public int[] ownedOutfits,outfitStars;public int equippedOutfit,peachOutfitStars;public EquippedTitle title;public Gems gems;public Gear gear;public Armor armor;public Experience experience;public string name,sect;}

 [Serializable] class Items {public int ten,twenty,day,pill,wing,mount,alienMount,mountBox3,mountBox4,mountBox5,mountBox6,mountBox7,relic,equipment,equipment1,equipment2,equipment3,equipment7,equipment10,outfitBag,outfitChoice,enhanceStone,gemChest1,gemChest2,gemChest3,gemChest5,sectTransfer,retainerOuterTicket,retainerInnerTicket,retainerEliteTicket,ghostBoatProw,ghostBoatHull,ghostBoatStern,ghostBoatOars,bichThuyGiao,kimLanNgu,huyenGiapGiai,ngocTraiVanXa,jadeRayRiding,rideDisabled,seedTuLinhThao,seedKimLoSam,seedXichDiemChi,seedDiaMachDang,seedNguyetHoaLien,herbTuLinhThao,herbKimLoSam,herbXichDiemChi,herbDiaMachDang,herbNguyetHoaLien,shardGiaoLong,shardNganSuongHo,shardLoiVanKyLan,shardCuuTieuThanhLoan,shardHuyenMinhLinhQuy,shardThietDan,tongQuanUyenInvite;}

 [Serializable] class Heads {public string ten,twenty,day,pill,wing,mount,alienMount,mountBox3,mountBox4,mountBox5,mountBox6,mountBox7,relic,equipment,equipment1,equipment2,equipment3,equipment7,equipment10,outfitBag,outfitChoice,enhanceStone,gemChest1,gemChest2,gemChest3,gemChest5,sectTransfer,retainerOuterTicket,retainerInnerTicket,retainerEliteTicket,ghostBoatProw,ghostBoatHull,ghostBoatStern,ghostBoatOars,bichThuyGiao,kimLanNgu,huyenGiapGiai,ngocTraiVanXa,jadeRayRiding,seedTuLinhThao,seedKimLoSam,seedXichDiemChi,seedDiaMachDang,seedNguyetHoaLien,herbTuLinhThao,herbKimLoSam,herbXichDiemChi,herbDiaMachDang,herbNguyetHoaLien,shardGiaoLong,shardNganSuongHo,shardLoiVanKyLan,shardCuuTieuThanhLoan,shardHuyenMinhLinhQuy,shardThietDan,tongQuanUyenInvite;}

 [Serializable] class Bag {public Items items;public Heads itemHeads;}

 [Serializable] class Skill {public string name,image,description,effect;}

 [Serializable] class Skills {public Skill[] linhkhe,huyetkhe,dankhe;}

 [Serializable] class Error {public string error;}

 [Serializable] class Use {public int quantity;public string itemId;}

 

 const string Origin="https://tutienonline.peacee1.io.vn";

 readonly Color gold=new Color(0.85f,.72f,.45f),navy=new Color(.035f,.1f,.14f);

 string profileJson;long? walletBalance;

 [Serializable] class Wallet {public long balance;}

 Font font;RectTransform safe,panel,content;Text feedback;Profile profile;Bag bag;string current="Nhân Vật";bool busy;InputField quantity;readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();

 readonly string[] tabs={"Nhân Vật","Trang bị","Cánh","Tọa Kỵ","Pháp Bảo","Danh Hiệu","Ngoại Trang","Kĩ Năng","Túi Đồ","Cường Hóa","Tông Môn","Huyền Tinh"};

 readonly string[] keys={"ten","twenty","day","pill","wing","mount","alienMount","mountBox3","mountBox4","mountBox5","mountBox6","mountBox7","relic","equipment","equipment1","equipment2","equipment3","equipment10","outfitBag","outfitChoice","enhanceStone","gemChest1","gemChest3","sectTransfer","retainerOuterTicket","retainerInnerTicket","retainerEliteTicket","ghostBoatProw","ghostBoatHull","ghostBoatStern","ghostBoatOars","equipment7","gemChest2","gemChest5","seedTuLinhThao","seedKimLoSam","seedXichDiemChi","seedDiaMachDang","seedNguyetHoaLien","herbTuLinhThao","herbKimLoSam","herbXichDiemChi","herbDiaMachDang","herbNguyetHoaLien","shardGiaoLong","shardNganSuongHo","shardLoiVanKyLan","shardCuuTieuThanhLoan","shardHuyenMinhLinhQuy","shardThietDan","tongQuanUyenInvite"};

 readonly string[] labels={"Thập Thời Linh Đan","Nhị Thập Thời Linh Đan","Đan tu vi 24h","Đan tu vi","Hộp cánh","Hộp Linh Thú I","Hộp Linh Thú II","Hộp Linh Thú III","Hộp Linh Thú IV","Hộp Linh Thú V","Hộp Linh Thú VI","Hộp Tọa Kỵ VII","Hộp pháp bảo","Hộp trang bị","Hòm trang bị bậc 1","Hòm trang bị bậc 2","Hòm trang bị bậc 3","Hộp Trang Bị Bậc 10","Hộp Ngoại Trang Ngẫu Nhiên","Hộp Ngoại Trang Tự Chọn","Đá cường hóa","Rương Huyền Tinh bậc 1","Rương Huyền Tinh bậc 3","Thẻ Chuyển Tông Môn","Vé Ngoại Môn","Vé Nội Môn","Vé Tinh Anh","Tử Liên Đài Mảnh 1","Tử Liên Đài Mảnh 2","Tử Liên Đài Mảnh 3","Tử Liên Đài Mảnh 4","Hòm trang bị bậc 7","Rương Huyền Tinh bậc 2","Rương Huyền Tinh bậc 5","Hạt Tụ Linh Thảo","Hạt Kim Lộ Sâm","Hạt Xích Diệm Chi","Hạt Địa Mạch Đằng","Hạt Nguyệt Hoa Liên","Tụ Linh Thảo","Kim Lộ Sâm","Xích Diệm Chi","Địa Mạch Đằng","Nguyệt Hoa Liên","Mảnh Giao Long","Mảnh Ngân Sương Hồ","Mảnh Lôi Vân Kỳ Lân","Mảnh Cửu Tiêu Thanh Loan","Mảnh Huyền Minh Linh Quy","Mảnh Thiết Đản","Thiệp mời Tống Quân Uyển"};

 readonly string[] icons={"TenHourPill","TwentyHourPill","TenHourPill","TenHourPill","WingBox","MountBox","MountBox","MountBox","MountBox","MountBox","MountBox","MountBox","Relics16","GearBox","GearBox","GearBox2","GearBox3","GearBox3","Random-Outfit-Bag","Choice-Outfit-Box","EnhancementStone","GemChest-Tier1","GemChest-Tier1","SectTransferCard","RetainerOuterTicket","RetainerInnerTicket","RetainerEliteTicket","Mobile/Expedition/Mounts/ThuyenMa-Mui","Mobile/Expedition/Mounts/ThuyenMa-Than","Mobile/Expedition/Mounts/ThuyenMa-Duoi","Mobile/Expedition/Mounts/ThuyenMa-Cheo","GearBox3","GemChest-Tier1","GemChest-Tier1","Seed-TuLinhThao","Seed-KimLoSam","Seed-XichDiemChi","Seed-DiaMachDang","Seed-NguyetHoaLien","Seed-TuLinhThao","Seed-KimLoSam","Seed-XichDiemChi","Seed-DiaMachDang","Seed-NguyetHoaLien","Shard-GiaoLong","Shard-NganSuongHo","Shard-LoiVanKyLan","Shard-CuuTieuThanhLoan","Shard-HuyenMinhLinhQuy","Shard-ThietDan","MonKhach/Sprites/Tickets/TongQuanUyenInvite"};

 public bool IsOpen=>(mentorRoot&&MobileUIPanelMotion.IsVisible(mentorRoot.gameObject))||(shopRoot&&MobileUIPanelMotion.IsVisible(shopRoot.gameObject))||(mailRoot&&MobileUIPanelMotion.IsVisible(mailRoot.gameObject))||(settingsRoot&&MobileUIPanelMotion.IsVisible(settingsRoot.gameObject))||(panel&&MobileUIPanelMotion.IsVisible(panel.gameObject))||(nativeBag&&MobileUIPanelMotion.IsVisible(nativeBag.gameObject));

 string InventoryAccount=>MobileEntry.Username??PlayerPrefs.GetString("MobileEntry.Username","");
 sealed class ApiReply {public bool ok;public long status;}
 public void Initialize(RectTransform area)
 {
  safe=area;font=GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold");
  MobileUIPanelMotion.BeginSetup();try{BindSceneScreens();BindNativeInventory();BindSettings();BindMailbox();BindShop();BindMentorship();}finally{MobileUIPanelMotion.EndSetup();}
  StartCoroutine(LoadInitialMenus());StartCoroutine(KeepInventoryFresh());BindHomeEventMenu();RestoreSectGarden();
  if(MobileRetainerHall.ReturnToCharacter){MobileRetainerHall.ReturnToCharacter=false;Open("Nhân Vật");}
 }
 IEnumerator LoadInitialMenus(){yield return Refresh();MobileRequestJournal.Pending pending=null;try{pending=MobileRequestJournal.Load(InventoryAccount);}catch(Exception e){RequestNote(e.Message);}if(pending!=null)yield return Mutate(pending.route,pending.json);}
 string outfitChoiceItem;
 public void Open(string tab){outfitChoiceItem=null;CloseMentorship();CloseShop();CloseMailbox();if(!panel)BindSceneScreens();if(!nativeBag)BindNativeInventory();current=tab;if(tab=="Tông Môn")ResetSectScreen();Draw();if(!busy&&!refreshing&&Time.unscaledTime-lastMenuRead>=30)StartCoroutine(Refresh());if(tab=="Nhân Vật")StartCoroutine(RefreshPortraitTitle());}
 IEnumerator RefreshPortraitTitle()
 {
  yield return Request("me/stats",null,j=>{var latest=JsonUtility.FromJson<Profile>(j);if(latest==null)throw new ArgumentException("Missing profile.");if(profile!=null)profile.title=latest.title;if(current=="Nhân Vật"&&panel&&MobileUIPanelMotion.IsVisible(panel.gameObject))ShowScenePage();});
 }
 void RequestNote(string message){if(feedback)feedback.text=message;}
 IEnumerator Request(string route,string json,Action<string> success,ApiReply reply=null,Action<string> note=null)
 {
  if(note==null)note=RequestNote;string session=MobileEntry.SessionCookie;
  using(var req=new UnityWebRequest(Origin+"/api/"+route,json==null?"GET":"POST"))
  {
   req.downloadHandler=new DownloadHandlerBuffer();
   if(json!=null){req.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Origin",Origin);}
   if(route=="mobile/sect-transfer-card")req.SetRequestHeader("X-Cultivation-Client","native");
   if(!string.IsNullOrEmpty(MobileEntry.SessionCookie))req.SetRequestHeader("Cookie",MobileEntry.SessionCookie);
   req.timeout=20;var operation=req.SendWebRequest();float deadline=Time.realtimeSinceStartup+23;
   try
   {
    while(!operation.isDone&&Time.realtimeSinceStartup<deadline)yield return null;
    if(!operation.isDone)req.Abort();
    if(session!=MobileEntry.SessionCookie)yield break;
    if(reply!=null)reply.status=req.responseCode;
    string body=req.downloadHandler?.text;
    if(req.result!=UnityWebRequest.Result.Success){note(MobileApiPayload.Error(body,"Không kết nối được. Hãy thử lại."));yield break;}
    if(!MobileApiPayload.IsObject(body)){note("Máy chủ chưa trả về dữ liệu hợp lệ. Hãy thử lại.");yield break;}
    string error=MobileApiPayload.Error(body,null);if(error!=null){note(error);yield break;}
    bool accepted=false;
    try{success?.Invoke(body);accepted=true;}catch(Exception e){Debug.LogWarning("Mobile response rejected for "+route+": "+e.GetType().Name);note("Chưa đọc được dữ liệu. Hãy thử lại.");}
    if(reply!=null)reply.ok=accepted;
   }
   finally{if(!operation.isDone)req.Abort();}
  }
 }
 float lastMenuRead = float.NegativeInfinity;
 bool refreshing;int refreshGeneration;
 IEnumerator Refresh()
 {
  if(refreshing)yield break;refreshing=true;int generation=++refreshGeneration;int pending=3;long bagSequence=MobileBagSnapshot.Begin();
  try
  {
   StartCoroutine(FetchCached("me",j=>{if(generation!=refreshGeneration)return;var value=JsonUtility.FromJson<Profile>(j);if(value?.armor==null||value.gear==null)throw new ArgumentException("Incomplete character profile.");profileJson=j;profile=value;},()=>pending--));
   StartCoroutine(FetchCached("bag",j=>{if(generation!=refreshGeneration)return;var value=JsonUtility.FromJson<Bag>(j);if(value?.items==null)throw new ArgumentException("Missing inventory.");bag=value;MobileBagSnapshot.Publish(InventoryAccount,j,bagSequence);},()=>{MobileBagSnapshot.End(bagSequence);pending--;}));
   StartCoroutine(FetchCached("shop",j=>{if(generation!=refreshGeneration)return;var value=JsonUtility.FromJson<Wallet>(j);if(value==null)throw new ArgumentException("Missing wallet.");walletBalance=value.balance;AcceptShopData(j);},()=>pending--));
   float deadline=Time.realtimeSinceStartup+26;
   while(pending>0&&Time.realtimeSinceStartup<deadline)yield return null;
   if(pending>0){refreshGeneration++;refreshing=false;RequestNote("Tải dữ liệu quá lâu. Hãy thử lại.");yield break;}
   lastMenuRead=Time.unscaledTime;
  }
  finally{if(generation==refreshGeneration)refreshing=false;}
  if((panel&&MobileUIPanelMotion.IsVisible(panel.gameObject))||(nativeBag&&MobileUIPanelMotion.IsVisible(nativeBag.gameObject)))Draw();
 }
 IEnumerator FetchCached(string route,Action<string> success,Action done){try{yield return Request(route,null,success);}finally{done?.Invoke();}}
 IEnumerator WaitForRefresh(){float deadline=Time.realtimeSinceStartup+28;while(refreshing&&Time.realtimeSinceStartup<deadline)yield return null;if(refreshing){refreshGeneration++;refreshing=false;}}
 IEnumerator KeepInventoryFresh(){while(true){yield return new WaitForSecondsRealtime(30);if(MenuVisible&&!busy&&!refreshing)yield return Refresh();}}
 IEnumerator SendInventoryMutation(string route,string json,Action<bool> finished,Action<string> accepted=null)
 {
  string account=InventoryAccount;MobileRequestJournal.Pending pending=null;
  try{pending=MobileRequestJournal.Prepare(account,route,json);}catch(Exception e){RequestNote(e.Message);}
  if(pending==null){finished(false);yield break;}
  var result=new ApiReply();yield return Request(pending.route,MobileRequestJournal.Body(pending),body=>accepted?.Invoke(body),result);
  if(result.ok||MobileRequestJournal.IsDefinitiveRejection(result.status))MobileRequestJournal.Complete(account,pending);
  if(!result.ok&&!MobileRequestJournal.IsDefinitiveRejection(result.status))RequestNote("Thao tác chưa được xác nhận. Bấm lại để kiểm tra cùng giao dịch; vật phẩm sẽ không bị trừ hai lần.");
  finished(result.ok);
 }
 [Serializable] sealed class MutationSnapshot
 {
  public Profile profile;
  public Items items;
  public Heads itemHeads;
 }
 bool MenuVisible => (panel && MobileUIPanelMotion.IsVisible(panel.gameObject)) ||
                     (nativeBag && MobileUIPanelMotion.IsVisible(nativeBag.gameObject));

 bool ApplyMutationSnapshot(string body)
 {
  if(string.IsNullOrEmpty(body))return false;
  var result=JsonUtility.FromJson<MutationSnapshot>(body);
  if(result?.profile?.armor==null || result.profile.gear==null || result.items==null || result.itemHeads==null)return false;
  // A GET started before this write may still be in flight.
  if(refreshing){refreshGeneration++;refreshing=false;}
  profileJson=body;profile=result.profile;
  bag=new Bag{items=result.items,itemHeads=result.itemHeads};
  long sequence=MobileBagSnapshot.Begin();
  try{MobileBagSnapshot.Publish(InventoryAccount,body,sequence);}
  finally{MobileBagSnapshot.End(sequence);}
  return true;
 }

 bool menuSyncRunning,menuSyncNeeded;
 void QueueMenuSync()
 {
  menuSyncNeeded=true;
  if(!menuSyncRunning)StartCoroutine(SyncMenuPresentation());
 }
 IEnumerator SyncMenuPresentation()
 {
  menuSyncRunning=true;
  try
  {
   do
   {
    menuSyncNeeded=false;
    var area=FindAnyObjectByType<MobileServantArea>();
    if(area)yield return area.ReloadProfile();
   }while(menuSyncNeeded);
   if(MenuVisible&&!busy&&(current=="Nhân Vật"||current=="Ngoại Trang"||current=="Danh Hiệu"||current=="Túi Đồ"))Draw();
  }
  finally{menuSyncRunning=false;}
 }

 IEnumerator Mutate(string route,string json="{}")
 {
  if(busy)yield break;
  busy=true;
  bool applied=false;
  try
  {
   bool ok=false;
   string body=null;
   if(MobileRequestJournal.Supports(route))
    yield return SendInventoryMutation(route,json,value=>ok=value,response=>body=response);
   else yield return Request(route,json,response=>{body=response;ok=true;});
   if(!ok)yield break;
   CloseItemModal();
   try{applied=ApplyMutationSnapshot(body);}
   catch(ArgumentException){applied=false;}
   if(!applied){yield return WaitForRefresh();yield return Refresh();}
   busy=false;
   if(MenuVisible)Draw();
   if(route.StartsWith("bag/use/",StringComparison.Ordinal))
   {
    var opened=JsonUtility.FromJson<OpenResult>(body);
    if(route.StartsWith("bag/use/outfitChoice/"))Open("Túi Đồ");
    if(opened!=null)ShowOpenResult(opened);
   }
   QueueMenuSync();
  }
  finally{busy=false;}
 }
 void Draw(){if(current=="Túi Đồ"){if(nativeBag)ShowNativeInventory();}else ShowScenePage();}

 DiscipleState State=>MobileServantArea.CurrentProfile?.character;

 static string SectName(string s)=>s=="dankhe"?"Đan Khê Tông":s=="huyetkhe"?"Huyết Khê Tông":"Linh Khê Tông";

 static bool HasAny(int[] a,int start=0,int length=int.MaxValue){if(a==null)return false;for(int i=start;i<a.Length&&i-start<length;i++)if(a[i]>0)return true;return false;}
}
