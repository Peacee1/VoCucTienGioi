using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
public sealed class MobileQuestBoard:MonoBehaviour
{
 public Text[] labels;public Button[] claims;public Text compact,feedback;public GameObject details;public Button open,close;
 public Button previous,next,selectionBack,selectionClaim;public Text pageLabel,selectionTitle,selectionDescription,selectionProgress,selectionRewards;public GameObject selection;public RawImage[] rewardIcons;public Text[] rewardLabels;
 readonly System.Collections.Generic.Dictionary<string,Texture2D> rewardTextures=new System.Collections.Generic.Dictionary<string,Texture2D>();int selectionRevision;readonly System.Collections.Generic.Dictionary<RawImage,string> rewardKeys=new System.Collections.Generic.Dictionary<RawImage,string>();
 [Serializable] public class Reward {public string item,name,image;public int quantity;}
 [Serializable] public class Quest {public Reward[] rewards;public string id,title,description,rewardText,repeat,endsAt;public double progress,target;public bool ready,claimed;}
 [Serializable] class Bag {public Quest[] quests;public int questRevision;}
 [Serializable] class Error {public string error;}
 Quest[] OrderedQuests(){var source=bag?.quests??Array.Empty<Quest>();var result=new Quest[source.Length];int at=0;for(int priority=0;priority<3;priority++)foreach(var q in source)if((q.claimed?2:q.ready?0:1)==priority)result[at++]=q;return result;}
 bool busy;Bag bag;int page;string selectedId;
 void ApplySelectionVisuals(){
  if(selection){var image=selection.GetComponent<RawImage>();if(image)image.enabled=false;}
  if(selectionClaim&&selectionBack){var source=selectionBack.targetGraphic as RawImage;var image=selectionClaim.targetGraphic as RawImage;if(source&&image){image.texture=source.texture;image.uvRect=source.uvRect;image.material=null;image.color=Color.white;}var colors=selectionClaim.colors;colors.disabledColor=new Color(.65f,.65f,.65f,1);selectionClaim.colors=colors;}
 }
 void Awake(){ApplySelectionVisuals();
  for(int i=0;i<claims.Length;i++){int index=i;if(claims[i])claims[i].onClick.AddListener(()=>Select(index));var row=labels[i]?labels[i].GetComponent<Button>():null;if(row)row.onClick.AddListener(()=>Select(index));}
  if(open)open.onClick.AddListener(()=>{MobileUIPanelMotion.SetVisible(details,true);details.transform.SetAsLastSibling();if(selection)MobileUIPanelMotion.SetVisible(selection,false);Draw();if(!busy)StartCoroutine(Load("bag",false));});
  if(close)close.onClick.AddListener(()=>MobileUIPanelMotion.SetVisible(details,false));
  if(previous)previous.onClick.AddListener(()=>{page=Mathf.Max(0,page-1);Draw();});
  if(next)next.onClick.AddListener(()=>{page++;Draw();});
  if(selectionBack)selectionBack.onClick.AddListener(()=>{MobileUIPanelMotion.SetVisible(selection,false);Draw();});
  if(selectionClaim)selectionClaim.onClick.AddListener(()=>{var q=Selected();if(!busy&&q!=null&&q.ready&&!q.claimed)StartCoroutine(Load("bag/claim/"+UnityWebRequest.EscapeURL(q.id),true));});
  if(selection)MobileUIPanelMotion.SetVisible(selection,false,true);if(details)MobileUIPanelMotion.SetVisible(details,false,true);
 }
 string Account=>MobileEntry.Username??PlayerPrefs.GetString("MobileEntry.Username","");
 void OnEnable(){busy=false;MobileBagSnapshot.Changed+=AcceptBagSnapshot;if(MobileBagSnapshot.TryGet(Account,45,out string snapshot))AcceptBagSnapshot(snapshot);StartCoroutine(RefreshLoop());}
 void OnDisable(){MobileBagSnapshot.Changed-=AcceptBagSnapshot;StopAllCoroutines();busy=false;foreach(var icon in rewardIcons??Array.Empty<RawImage>())if(icon)MobileRemoteTextureCache.Release(icon);}
 void AcceptBagSnapshot(string json){try{var result=JsonUtility.FromJson<Bag>(json);if(result?.quests==null)return;bag=result;Draw();}catch(ArgumentException){ShowError("Chưa đọc được nhiệm vụ. Đang thử lại…");}}
 IEnumerator RefreshLoop()
 {
  yield return null;
  while(true)
  {
   while(MobileBagSnapshot.IsFetching)yield return null;
   if(MobileBagSnapshot.TryGet(Account,45,out string snapshot))AcceptBagSnapshot(snapshot);else yield return Load("bag",false);
   yield return new WaitForSecondsRealtime(bag==null?10:15);
  }
 }
 void ShowError(string message){if(feedback)feedback.text=message;if(compact&&bag==null)compact.text=message;}
 IEnumerator Load(string route,bool post)
 {
  if(busy)yield break;
  if(!post&&MobileBagSnapshot.TryGet(Account,45,out string cached)){AcceptBagSnapshot(cached);yield break;}
  busy=true;Draw();long sequence=MobileBagSnapshot.Begin();string account=Account,session=MobileEntry.SessionCookie;
  try
  {
   using(var req=new UnityWebRequest("https://tutienonline.peacee1.io.vn/api/"+route,post?"POST":"GET"))
   {
    req.downloadHandler=new DownloadHandlerBuffer();
    if(post){req.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{}"));req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Origin","https://tutienonline.peacee1.io.vn");}
    if(!string.IsNullOrEmpty(session))req.SetRequestHeader("Cookie",session);req.timeout=20;
    var operation=req.SendWebRequest();float deadline=Time.realtimeSinceStartup+23;
    try{while(!operation.isDone&&Time.realtimeSinceStartup<deadline)yield return null;if(!operation.isDone)req.Abort();}finally{if(!operation.isDone)req.Abort();}
    if(session!=MobileEntry.SessionCookie||account!=Account)yield break;
    string body=req.downloadHandler?.text;
    if(req.result==UnityWebRequest.Result.Success&&MobileApiPayload.IsObject(body))
    {
     try{var result=JsonUtility.FromJson<Bag>(body);if(result?.quests==null)ShowError("Server chưa cung cấp danh sách nhiệm vụ.");else{bag=result;MobileBagSnapshot.Publish(account,body,sequence);if(feedback)feedback.text=post?"Đã nhận thưởng vào Túi Đồ.":"";}}catch(ArgumentException){ShowError("Chưa đọc được nhiệm vụ. Đang thử lại…");}
    }
    else ShowError(MobileApiPayload.Error(body,req.responseCode==401||req.responseCode==403?"Đăng nhập và liên kết nhân vật để xem nhiệm vụ.":"Chưa tải được nhiệm vụ. Đang thử lại…"));
   }
  }
  finally{MobileBagSnapshot.End(sequence);busy=false;Draw();}
 }
 Quest Selected(){return Array.Find(bag?.quests??Array.Empty<Quest>(),q=>q.id==selectedId);}
 void Select(int slot){var quests=OrderedQuests();if(quests.Length==0)return;int index=page*labels.Length+slot;if(index<0||index>=quests.Length)return;selectedId=quests[index].id;if(selection)MobileUIPanelMotion.SetVisible(selection,true);Draw();}
 void DrawSelection(){if(!selection)return;ApplySelectionVisuals();var q=Selected();if(q==null){MobileUIPanelMotion.SetVisible(selection,false);return;}
  selectionTitle.text=q.title;selectionDescription.text=q.description;selectionRewards.text="Phần thưởng";
  Canvas.ForceUpdateCanvases();float descHeight=Mathf.Max(70,selectionDescription.preferredHeight+8);selectionDescription.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,descHeight);selectionProgress.rectTransform.anchoredPosition=new Vector2(0,-descHeight-14);selectionRewards.rectTransform.anchoredPosition=new Vector2(0,-descHeight-60);float rewardTop=descHeight+100;var content=selectionDescription.transform.parent as RectTransform;if(content)content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(490,rewardTop+Mathf.CeilToInt((q.rewards?.Length??0)/4f)*84));for(int i=0;i<(rewardIcons?.Length??0);i++){var cell=rewardIcons[i].transform.parent as RectTransform;cell.anchoredPosition=new Vector2((i%4)*87,-rewardTop-(i/4)*84);}
  string repeat=q.repeat=="daily"?" · Hằng ngày":q.repeat=="weekly"?" · Hằng tuần":"";
  selectionProgress.text=(q.claimed?"Đã nhận thưởng":q.ready?"Đã hoàn thành":"Tiến độ: "+q.progress.ToString("N0")+" / "+q.target.ToString("N0"))+repeat;
  int revision=++selectionRevision;
  for(int i=0;i<(rewardIcons?.Length??0);i++){var icon=rewardIcons[i];if(!icon)continue;string next=q.rewards!=null&&i<q.rewards.Length?q.rewards[i].image:null;if(!rewardKeys.TryGetValue(icon,out string previous)||previous!=next){icon.texture=null;MobileRemoteTextureCache.Release(icon);rewardKeys[icon]=next;}}
  for(int i=0;i<(rewardIcons?.Length??0);i++){bool visible=q.rewards!=null&&i<q.rewards.Length;MobileUIPanelMotion.SetVisible(rewardIcons[i].transform.parent.gameObject,visible);if(!visible)continue;var reward=q.rewards[i];var cell=rewardIcons[i].transform.parent;var frame=cell.Find("Frame");if(frame){MobileUIPanelMotion.SetVisible(frame.gameObject,true);var background=frame.GetComponent<RawImage>();string rarity=reward.item=="wing"?"Do":reward.item=="relic"||reward.item=="alienMount"?"Cam":reward.item=="twenty"||reward.item=="mount"?"Tim":"Lam";background.texture=MobileDownloadArt.Load<Texture2D>("Mobile/UI/Inventory/Rarity/InventorySlot-"+rarity);background.uvRect=new Rect(0,0,1,1);background.enabled=true;background.color=q.claimed?new Color(.45f,.45f,.45f,.75f):Color.white;}var claimed=cell.Find("Claimed");if(claimed){MobileUIPanelMotion.SetVisible(claimed.gameObject,q.claimed);claimed.SetAsLastSibling();}rewardLabels[i].color=q.claimed?new Color(.55f,.55f,.55f):new Color(1,.9f,.65f);rewardLabels[i].text=(reward.item=="ten"?"Thập Thời Linh Đan":reward.item=="twenty"?"Nhị Thập Thời Linh Đan":reward.name)+" ×"+reward.quantity;rewardIcons[i].texture=null;rewardIcons[i].enabled=false;StartCoroutine(RewardImage(rewardIcons[i],reward.image,revision));}
  selectionClaim.interactable=!busy&&q.ready&&!q.claimed;var label=selectionClaim.GetComponentInChildren<Text>();if(label)label.text=busy?"Đang tải…":q.claimed?"Đã nhận":q.ready?"Nhận thưởng":"Chưa đạt";
 }
 IEnumerator RewardImage(RawImage image,string key,int revision)
 {
  if(!image||string.IsNullOrEmpty(key))yield break;Texture2D texture=null;
  if(key.StartsWith("/quest-assets/",StringComparison.Ordinal)&&System.Text.RegularExpressions.Regex.IsMatch(key,@"^/quest-assets/[A-Za-z0-9_-]{1,80}\.(png|jpg|jpeg)$"))
   yield return MobileRemoteTextureCache.Acquire(image,"https://tutienonline.peacee1.io.vn"+key,value=>texture=value);
  else if(System.Text.RegularExpressions.Regex.IsMatch(key,@"^[A-Za-z0-9_-]{1,80}$"))
  {
   if(!rewardTextures.TryGetValue(key,out texture)||!texture)
   {
    foreach(var prefix in new[]{"Mobile/UI/Portraits/","Shared/Cultivation/","Shared/Cultivation/Equipment/","Shared/Cultivation/Mounts/"}){texture=MobileDownloadArt.Load<Texture2D>(prefix+key);if(texture)break;}
    if(texture)rewardTextures[key]=texture;
   }
  }
  if(!image||revision!=selectionRevision||!texture)yield break;
  image.texture=texture;image.uvRect=new Rect(0,0,1,1);image.color=Selected()?.claimed==true?new Color(.45f,.45f,.45f,.75f):Color.white;image.enabled=true;
  float ratio=(float)texture.width/texture.height;image.rectTransform.sizeDelta=ratio>=1?new Vector2(42,42/ratio):new Vector2(42*ratio,42);
 }
 void Draw(){if(bag?.quests==null)return;var quests=OrderedQuests();int capacity=Mathf.Max(1,Mathf.Min(labels.Length,claims.Length));int pages=Mathf.Max(1,(quests.Length+capacity-1)/capacity);page=Mathf.Clamp(page,0,pages-1);
  for(int i=0;i<capacity;i++){int index=page*capacity+i;bool valid=index<quests.Length;bool listVisible=!selection||!MobileUIPanelMotion.IsVisible(selection);MobileUIPanelMotion.SetVisible(labels[i].gameObject,valid&&listVisible);MobileUIPanelMotion.SetVisible(claims[i].gameObject,valid&&listVisible);if(!valid)continue;var q=quests[index];var strike=labels[i].GetComponent<MobileQuestTitleStrike>();if(strike)strike.SetClaimed(q.claimed);labels[i].color=q.claimed?new Color(.58f,.58f,.55f):new Color(.94f,.91f,.78f);var stamp=labels[i].transform.Find("Completion Stamp");if(stamp)MobileUIPanelMotion.SetVisible(stamp.gameObject,q.ready||q.claimed);labels[i].supportRichText=false;labels[i].text=q.title+"\n"+(q.claimed?"Đã nhận thưởng":q.ready?"Có thể nhận thưởng":"Tiến độ: "+q.progress.ToString("N0")+" / "+q.target.ToString("N0"));claims[i].interactable=true;claims[i].GetComponentInChildren<Text>().text="Chi tiết";}
  bool showList=!selection||!MobileUIPanelMotion.IsVisible(selection);if(previous)MobileUIPanelMotion.SetVisible(previous.gameObject,showList);if(next)MobileUIPanelMotion.SetVisible(next.gameObject,showList);if(pageLabel)MobileUIPanelMotion.SetVisible(pageLabel.gameObject,showList);
  if(previous)previous.interactable=page>0;if(next)next.interactable=page+1<pages;if(pageLabel)pageLabel.text=(page+1)+" / "+pages;
  string summary="";int count=0;foreach(var q in quests){if(q.claimed)continue;if(count++==2)break;summary+=(summary.Length>0?"\n":"")+q.title+(q.ready?" ✓":"");}if(compact){compact.supportRichText=false;compact.text=summary.Length>0?summary:quests.Length==0?"Chưa có nhiệm vụ mới":"Đã hoàn thành nhiệm vụ";}DrawSelection();
 }
}
