using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public sealed partial class MobileGameMenus {
 [Serializable] sealed class MailPage {public MailMessage[] messages;public int total,unread,page,pages;}
 [Serializable] sealed class MailInvitation {public string requestId;public bool pending;}
 [Serializable] sealed class MailMessage {public string id,title,body,sender;public double created;public bool read,hasAttachments,claimed;public MailInvitation mentorship;}
 [Serializable] sealed class MailClaimResult {public int claimedCount;}
 [Serializable] sealed class MailAttachmentDisplay {public string name,image;}
 [Serializable] sealed class MailMentorAction {public string action,requestId;}
 sealed class MailGift {public string key,name,image;public int count;}
 RectTransform mailRoot,mailLayout,mailListContent,mailDetailContent;
 GameObject mailInbox,mailReading,mailHomeBadge;
 Text mailStatus,mailCount,mailPageText;
 readonly Button[] mailRows=new Button[10];
 MailPage mailPage;MailMessage mailSelected;string mailSelectedJson;bool mailBusy;int mailPageIndex=1;

 T MailUI<T>(string path) where T:Component {var t=mailLayout?mailLayout.Find(path):null;return t?t.GetComponent<T>():null;}
 void BindMailbox(){
  mailRoot=SceneRect("Mail Scene UI");if(!mailRoot)return;mailLayout=mailRoot.Find("Layout") as RectTransform;if(!mailLayout)return;RepairMailboxImageRects();
  var motion=mailRoot.GetComponent<MobileUIPanelMotion>();if(motion)motion.scalePanel=false;
  mailInbox=mailLayout.Find("Inbox").gameObject;mailReading=mailLayout.Find("Reading").gameObject;
  mailListContent=MailUI<RectTransform>("Inbox/Viewport/Content");mailDetailContent=MailUI<RectTransform>("Reading/Viewport/Content");
  mailStatus=MailUI<Text>("Status");mailCount=MailUI<Text>("Inbox/Count");mailPageText=MailUI<Text>("Inbox/Page");
  var home=SceneRect("Mobile Home UI");var opener=home?home.Find("Safe Area/Mail Button"):null;
  if(opener){var button=opener.GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(OpenMailbox);var badge=opener.Find("Unread Badge");if(badge){mailHomeBadge=badge.gameObject;var dot=badge.GetComponent<RawImage>();if(dot){dot.uvRect=new Rect(378f/1254,384f/1254,487f/1254,492f/1254);dot.raycastTarget=false;}var dotRect=badge as RectTransform;dotRect.sizeDelta=new Vector2(20,20);dotRect.anchorMin=dotRect.anchorMax=new Vector2(.7f,.82f);}}
  BindMailButton("Close",CloseMailbox);BindMailButton("Inbox/Claim All",()=>{if(!mailBusy)StartCoroutine(ClaimAllMail());});
  BindMailButton("Inbox/Delete Read",()=>{if(!mailBusy)StartCoroutine(DeleteReadMail());});
  BindMailButton("Inbox/Previous",()=>{if(!mailBusy&&mailPageIndex>1)StartCoroutine(LoadMailPage(mailPageIndex-1));});
  BindMailButton("Inbox/Next",()=>{if(!mailBusy&&mailPage!=null&&mailPageIndex<mailPage.pages)StartCoroutine(LoadMailPage(mailPageIndex+1));});
  BindMailButton("Reading/Back",()=>{if(!mailBusy){MobileUIPanelMotion.SetVisible(mailReading,false,true);MobileUIPanelMotion.SetVisible(mailInbox,true,true);StartCoroutine(LoadMailPage(mailPageIndex));}});
  BindMailButton("Reading/Claim",()=>{if(!mailBusy&&mailSelected!=null)StartCoroutine(ChangeMail("claim"));});
  BindMailButton("Reading/Delete",()=>{if(!mailBusy&&mailSelected!=null)StartCoroutine(ChangeMail("delete"));});
  BindMailButton("Reading/Accept",()=>{if(!mailBusy)StartCoroutine(RespondMailMentor("accept"));});
  BindMailButton("Reading/Reject",()=>{if(!mailBusy)StartCoroutine(RespondMailMentor("reject"));});
  for(int i=0;i<mailRows.Length;i++)mailRows[i]=MailUI<Button>("Inbox/Viewport/Content/Row "+i);
  MobileUIPanelMotion.SetVisible(mailRoot.gameObject,false);StartCoroutine(PollMailBadge());
 }
 void RepairMailboxImageRects(){if(!mailRoot)return;foreach(var raw in mailRoot.GetComponentsInChildren<RawImage>(true)){if(raw.texture&&mailArtCrops.TryGetValue(raw.texture.name,out var crop))raw.uvRect=crop;else if(raw.uvRect.width<=0||raw.uvRect.height<=0)raw.uvRect=new Rect(0,0,1,1);}}
 void BindMailButton(string path,Action action){var button=MailUI<Button>(path);if(!button)return;button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>action());}
 void OpenMailbox(){if(!mailRoot)BindMailbox();if(!mailRoot)return;CloseSceneScreens();if(settingsRoot)MobileUIPanelMotion.SetVisible(settingsRoot.gameObject,false);SetHomeChatVisible(false);mailRoot.SetAsLastSibling();MobileUIPanelMotion.SetVisible(mailInbox,true,true);MobileUIPanelMotion.SetVisible(mailReading,false,true);MobileUIPanelMotion.SetVisible(mailRoot.gameObject,true);if(mailBusy)return;if(prefetchedMailPage!=null&&prefetchedMailSession==MobileEntry.SessionCookie&&Time.realtimeSinceStartup-prefetchedMailAt<30f){mailPage=prefetchedMailPage;DrawMailPage();MailNote(mailPage.total==0?"Chưa có thư.":"");}else StartCoroutine(LoadMailPage(1));}
 void CloseMailbox(){CloseItemInfo();if(mailRoot)MobileUIPanelMotion.SetVisible(mailRoot.gameObject,false);if(!(panel&&MobileUIPanelMotion.IsVisible(panel.gameObject))&&!(nativeBag&&MobileUIPanelMotion.IsVisible(nativeBag.gameObject)))SetHomeChatVisible(true);}
 MailPage prefetchedMailPage;
 string prefetchedMailSession;
 float prefetchedMailAt;
 bool prefetchingMail;
 int mailBusyDepth;
 void BeginMailBusy(){mailBusyDepth++;mailBusy=true;}
 void EndMailBusy(){mailBusyDepth=Mathf.Max(0,mailBusyDepth-1);mailBusy=mailBusyDepth>0;}
 void MailNote(string value){if(mailStatus)mailStatus.text=value;}
 IEnumerator MailRequest(string route,bool post,Action<string> success,bool quiet=false,string body="{}")
 {
  yield return Request(route,post?body:null,success,null,quiet?(Action<string>)(_=>{}):MailNote);
 }
 MailPage ParseMailPage(string json){var value=JsonUtility.FromJson<MailPage>(json);if(value?.messages==null||value.pages<0||value.pages>1000||value.total<0||value.unread<0)throw new ArgumentException("Invalid mailbox.");return value;}
 void MailBadge(int unread){if(mailHomeBadge)MobileUIPanelMotion.SetVisible(mailHomeBadge,unread>0);}
 void CacheFirstMailPage(MailPage page)
 {
  prefetchedMailPage=page;
  prefetchedMailSession=MobileEntry.SessionCookie;
  prefetchedMailAt=Time.realtimeSinceStartup;
 }
 IEnumerator PollMailBadge()
 {
  while(mailRoot)
  {
   if(!mailBusy&&!string.IsNullOrEmpty(MobileEntry.SessionCookie))
   {
    prefetchingMail=true;
    try
    {
     yield return MailRequest("mail?page=1",false,json=>{
      var page=ParseMailPage(json);
      MailBadge(page.unread);
      if(!mailBusy||prefetchedMailPage==null)CacheFirstMailPage(page);
     },true);
    }
    finally{prefetchingMail=false;}
   }
   yield return new WaitForSecondsRealtime(30);
  }
 }
 IEnumerator LoadMailPage(int number){BeginMailBusy();try{MailNote("Đang tải hộp thư…");bool ok=false;
  if(number==1&&prefetchingMail&&mailBusyDepth==1)
  {
   while(prefetchingMail)yield return null;
   if(prefetchedMailPage!=null&&prefetchedMailSession==MobileEntry.SessionCookie&&Time.realtimeSinceStartup-prefetchedMailAt<30f)
   {mailPage=prefetchedMailPage;ok=true;}
  }
  if(!ok)yield return MailRequest("mail?page="+Mathf.Max(1,number),false,json=>{
   mailPage=ParseMailPage(json);
   if(number==1)CacheFirstMailPage(mailPage);
   ok=true;
  });
  if(ok){DrawMailPage();MailNote(mailPage.total==0?"Chưa có thư.":"");}
 }finally{EndMailBusy();}}
 static string MailAge(double created){double age=Math.Max(0,DateTimeOffset.UtcNow.ToUnixTimeSeconds()-created);return age<60?"Vừa xong":age<3600?(int)(age/60)+" phút trước":age<86400?(int)(age/3600)+" giờ trước":(int)(age/86400)+" ngày trước";}
 void DrawMailPage(){
  mailPageIndex=Mathf.Max(1,mailPage.page);MailBadge(mailPage.unread);mailCount.text=mailPage.total+" thư · "+mailPage.unread+" chưa đọc";
  var messages=mailPage.messages??Array.Empty<MailMessage>();
  for(int i=0;i<mailRows.Length;i++){
   var button=mailRows[i];if(!button)continue;if(MobileUIPanelMotion.IsVisible(button.gameObject)!=(i<messages.Length))MobileUIPanelMotion.SetVisible(button.gameObject,i<messages.Length,true);button.onClick.RemoveAllListeners();if(i>=messages.Length)continue;
   var message=messages[i];var row=button.transform;var raw=row.GetComponent<RawImage>();MailArt(raw,message.read?"Mail-Row-Read":"Mail-Row-Unread");
   MailArt(row.Find("Envelope").GetComponent<RawImage>(),message.read?"Mail-Envelope-Read":"Mail-Envelope-Unread");var unread=row.Find("Unread").gameObject;if(MobileUIPanelMotion.IsVisible(unread)==message.read)MobileUIPanelMotion.SetVisible(unread,!message.read,true);
   row.Find("Title").GetComponent<Text>().text=message.title;row.Find("Time").GetComponent<Text>().text=MailAge(message.created);
   row.Find("Attachment").GetComponent<Text>().text=message.hasAttachments?(message.claimed?"Đã nhận quà":"Có quà đính kèm"):"";
   button.onClick.AddListener(()=>{if(!mailBusy)StartCoroutine(ReadMail(message.id));});button.interactable=true;
  }
  mailListContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(550,messages.Length*110));
  var scroll=MailUI<ScrollRect>("Inbox/Viewport");if(scroll)scroll.verticalNormalizedPosition=1;
  mailPageText.text=mailPageIndex+" / "+Mathf.Max(1,mailPage.pages);
  MailUI<Button>("Inbox/Previous").interactable=mailPageIndex>1;MailUI<Button>("Inbox/Next").interactable=mailPageIndex<mailPage.pages;
  foreach(string part in new[]{"Previous","Next","Page"})MobileUIPanelMotion.SetVisible(mailLayout.Find("Inbox/"+part).gameObject,mailPage.pages>1);
  MailUI<Button>("Inbox/Claim All").interactable=mailPage.total>0;MailUI<Button>("Inbox/Delete Read").interactable=mailPage.total>mailPage.unread;
 }
 static readonly Dictionary<string,Rect> mailArtCrops=new Dictionary<string,Rect>{{"Mail-Panel",new Rect(0.02832031f,0.015625f,0.94335938f,0.97721354f)},{"Mail-Title",new Rect(0.02578269f,0.3038674f,0.94797422f,0.4281768f)},{"Settings-Close",new Rect(0.1076555f,0.12200957f,0.76874003f,0.76555024f)},{"Mail-Row-Unread",new Rect(0.03406998f,0.14917127f,0.93186004f,0.74861878f)},{"Mail-Envelope-Unread",new Rect(0.11084719f,0.1035313f,0.77513856f,0.80016051f)},{"Notification-Dot",new Rect(0.30143541f,0.3062201f,0.38835726f,0.3923445f)},{"Button-Previous",new Rect(0.12249762f,0.20026702f,0.75500477f,0.60881175f)},{"Button-Next",new Rect(0.12333333f,0.20160214f,0.75380952f,0.60881175f)},{"Mail-Claim-All",new Rect(0.02854512f,0.18922652f,0.94106814f,0.62154696f)},{"Mail-Delete-Read",new Rect(0.0271639f,0.19060773f,0.94521179f,0.62016575f)},{"Mail-Divider",new Rect(0.02071823f,0.4558011f,0.95810313f,0.08977901f)},{"Filter-Normal",new Rect(0.06695779f,0.16644823f,0.86656963f,0.69200524f)}};
 void MailArt(RawImage image,string name){if(!image)return;image.texture=GameResources.Load<Texture2D>("Mobile/UI/Mail/"+name);image.color=Color.white;image.material=null;image.enabled=image.texture!=null;if(mailArtCrops.TryGetValue(name,out var crop))image.uvRect=crop;}
 IEnumerator ReadMail(string id){BeginMailBusy();try{MailNote("Đang mở thư…");bool ok=false;
  yield return MailRequest("mail/"+id+"/read",true,json=>{var message=JsonUtility.FromJson<MailMessage>(json);if(string.IsNullOrEmpty(message?.id))throw new ArgumentException("Missing mail message.");mailSelectedJson=json;mailSelected=message;ok=true;});
  if(ok){prefetchedMailPage=null;DrawMailDetail();MailNote("");}
 }finally{EndMailBusy();}}
 List<MailGift> MailGifts(string json){var result=new List<MailGift>();var block=Regex.Match(json??"","\"attachments\"\\s*:\\s*\\{([^}]*)\\}");if(!block.Success)return result;
  foreach(Match match in Regex.Matches(block.Groups[1].Value,"\"([^\"]+)\"\\s*:\\s*(\\d+)")){
   string key=match.Groups[1].Value;if(!int.TryParse(match.Groups[2].Value,out int count)||count<1)continue;int index=Array.IndexOf(keys,key);string name=index>=0?labels[index]:"Vật phẩm",image=index>=0?icons[index]:"MountBox";
   if(key=="bossMountBox"){name="Hộp tọa kỵ I–V";image="MountBox";}
   if(key=="copper"){name="Tiền đồng";image="Mobile/UI/Shop/Currency-Copper";}
   if(key=="titleThienDuyen"){name="Thiên Duyên Hội Tụ";image="Title-ThienDuyenHoiTu";}else if(key=="titleVanThu"){name="Vạn Thú Chí Tôn";image="Title-VanThuChiTon";}else if(key=="titleLoiDai"){name="Lôi Đài Vô Song";image="Title-LoiDaiVoSong";}
   if(key.StartsWith("gear-")){var display=Regex.Match(json,"\""+Regex.Escape(key)+"\"\\s*:\\s*\\{([^}]*)\\}");if(display.Success){var info=JsonUtility.FromJson<MailAttachmentDisplay>("{"+display.Groups[1].Value+"}");name=info.name;image=info.image;}}
   result.Add(new MailGift{key=key,name=name,image=image,count=count});
  }return result;
 }
 int MailGiftTier(string key){if(key=="equipment7"||key=="mountBox5")return ConsumableRarityTier(key);if(key=="wing")return 9;if(key.StartsWith("gear-")){var parts=key.Split('-');if(parts.Length==3&&int.TryParse(parts[2],out int tier))return tier;}return key=="relic"||key=="alienMount"?8:key=="mount"||key=="twenty"?6:0;}
 void DrawMailDetail(){
  bool opening=!MobileUIPanelMotion.IsVisible(mailReading);
  MailUI<Text>("Reading/Viewport/Content/Title").text=mailSelected.title;
  MailUI<Text>("Reading/Viewport/Content/Meta").text=mailSelected.sender+" · "+MailAge(mailSelected.created);
  var body=MailUI<Text>("Reading/Viewport/Content/Body");body.text=mailSelected.body?.Replace("xu vàng","tiền đồng");float height=Mathf.Max(120,body.preferredHeight+8);body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
  var gifts=MailGifts(mailSelectedJson);float top=-124-height;
  for(int i=0;i<96;i++){var slot=mailDetailContent.Find("Gift "+i);if(!slot)continue;if(MobileUIPanelMotion.IsVisible(slot.gameObject)!=(i<gifts.Count))MobileUIPanelMotion.SetVisible(slot.gameObject,i<gifts.Count,true);if(i>=gifts.Count)continue;var gift=gifts[i];var entry=new Entry{key=gift.key,name=gift.name,image=gift.image,amount=gift.count};var def=Definition(entry);var rect=slot as RectTransform;rect.anchoredPosition=new Vector2(8+(i%3)*112,top-(i/3)*116);var frame=slot.Find("Frame");if(frame){MobileUIPanelMotion.SetVisible(frame.gameObject,true);ApplyItemRarity(frame,def?def.tier:MailGiftTier(gift.key));var frameImage=frame.GetComponent<RawImage>();if(frameImage)frameImage.enabled=true;}var icon=slot.Find("Icon").GetComponent<RawImage>();DrawBagItemIcon(icon,entry);if(!icon.texture)SceneArt(icon,gift.image);var hit=slot.GetComponent<Button>()??slot.gameObject.AddComponent<Button>();icon.raycastTarget=true;hit.onClick.RemoveAllListeners();hit.onClick.AddListener(()=>ItemInformation(mailReading.transform,entry,("Đóng",null,true)));slot.Find("Label").GetComponent<Text>().text=gift.key=="copper"?gift.count.ToString("N0",shopCulture)+" tiền đồng":gift.name+" ×"+gift.count;}
  mailDetailContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(530,-top+Mathf.CeilToInt(gifts.Count/3f)*116+20));
  var claim=MailUI<Button>("Reading/Claim");MobileUIPanelMotion.SetVisible(claim.gameObject,gifts.Count>0);claim.interactable=!mailSelected.claimed;claim.GetComponentInChildren<Text>(true).text=mailSelected.claimed?"Đã nhận":"Nhận quà";
  bool invitation=mailSelected.mentorship!=null&&mailSelected.mentorship.pending;
  MailUI<Button>("Reading/Delete").interactable=(gifts.Count==0||mailSelected.claimed)&&!invitation;
  MobileUIPanelMotion.SetVisible(MailUI<Button>("Reading/Accept").gameObject,invitation);MobileUIPanelMotion.SetVisible(MailUI<Button>("Reading/Reject").gameObject,invitation);
  if(opening)
  {
   MobileUIPanelMotion.SetVisible(mailInbox,false,true);
   MobileUIPanelMotion.SetVisible(mailReading,true,true);
   var scroll=MailUI<ScrollRect>("Reading/Viewport");
   scroll.StopMovement();
   scroll.verticalNormalizedPosition=1;
  }
 }
 IEnumerator ChangeMail(string action){BeginMailBusy();try{bool ok=false;string id=mailSelected.id;
  yield return MailRequest("mail/"+id+"/"+action,true,json=>{ok=true;if(action=="claim"){mailSelectedJson=json;mailSelected=JsonUtility.FromJson<MailMessage>(json);}});
  if(ok){prefetchedMailPage=null;if(action=="claim"){DrawMailDetail();MailNote("Đã nhận quà.");yield return Refresh();}else{MobileUIPanelMotion.SetVisible(mailReading,false,true);MobileUIPanelMotion.SetVisible(mailInbox,true,true);yield return LoadMailPage(mailPageIndex);MailNote("Đã xóa thư.");}}
 }finally{EndMailBusy();}}
 IEnumerator ClaimAllMail(){BeginMailBusy();try{bool ok=false;int count=0;
  yield return MailRequest("mail/claim-all",true,json=>{ok=true;count=JsonUtility.FromJson<MailClaimResult>(json)?.claimedCount??0;});
  if(ok){prefetchedMailPage=null;yield return LoadMailPage(mailPageIndex);MailNote(count>0?"Đã nhận quà từ "+count+" thư.":"Không có quà chưa nhận.");yield return Refresh();}
 }finally{EndMailBusy();}}
 IEnumerator DeleteReadMail(){BeginMailBusy();try{MailNote("Đang xóa thư đã đọc…");var selected=new List<string>();bool ok=true;int pages=1;
  for(int page=1;page<=pages&&ok;page++){bool fetched=false;yield return MailRequest("mail?page="+page,false,json=>{var data=ParseMailPage(json);pages=Mathf.Max(1,data.pages);foreach(var message in data.messages??Array.Empty<MailMessage>())if(message.read&&(!message.hasAttachments||message.claimed))selected.Add(message.id);fetched=true;});ok=fetched;}
  int removed=0;if(ok)foreach(string id in selected){bool deleted=false;yield return MailRequest("mail/"+id+"/delete",true,_=>deleted=true);if(deleted)removed++;}
  if(ok){prefetchedMailPage=null;yield return LoadMailPage(1);MailNote("Đã xóa "+removed+" thư. Thư còn quà hoặc lời mời chưa xử lý được giữ lại.");}
 }finally{EndMailBusy();}}
 IEnumerator RespondMailMentor(string action){BeginMailBusy();try{if(mailSelected?.mentorship==null)yield break;bool ok=false;
  yield return MailRequest("mentorship",true,_=>ok=true,false,JsonUtility.ToJson(new MailMentorAction{action=action,requestId=mailSelected.mentorship.requestId}));
  if(ok){yield return ReadMail(mailSelected.id);yield return Refresh();}
 }finally{EndMailBusy();}}
}
