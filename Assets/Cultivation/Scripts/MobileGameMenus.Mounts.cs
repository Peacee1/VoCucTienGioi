using System;using UnityEngine;using UnityEngine.UI;
public sealed partial class MobileGameMenus {
 static string LotusPartBonus(string key, int stars = 1) => key switch
 {
  "ghostBoatProw" or "bichThuyGiao" => $"Công gốc +{5 * stars}%",
  "ghostBoatHull" or "kimLanNgu" => $"Máu gốc +{5 * stars}%",
  "ghostBoatStern" or "huyenGiapGiai" => $"Tỷ lệ bạo kích +{2 * stars}%",
  "ghostBoatOars" or "ngocTraiVanXa" => $"Sát thương bạo kích +{5 * stars}%",
  _ => ""
 };

 [Serializable] sealed class MobileMountMember{public string image,name,description,baseStat;public Vector2 previewFootOffset;public float uvX,uvY,uvWidth=1,uvHeight=1;}
 [Serializable] sealed class MobileMountSet{public int id;public string name;public MobileMountMember[] members;}
 [Serializable] sealed class MobileMountCatalog{public MobileMountSet[] sets;}
 MobileMountCatalog mobileMountCatalog;int selectedMount=-1;
 T MountUI<T>(RectTransform page,string path)where T:Component{var target=page.Find("Layout/Mount Browser/"+path);return target?target.GetComponent<T>():null;}
 void MountImage(RawImage image,MobileMountMember member,float height,float centerX){SceneArt(image,member.image);if(!image||!image.texture)return;image.uvRect=new Rect(member.uvX,member.uvY,member.uvWidth,member.uvHeight);float ratio=image.texture.width*member.uvWidth/(image.texture.height*member.uvHeight);var rect=image.rectTransform;rect.pivot=new Vector2(.5f,1);rect.sizeDelta=new Vector2(height*ratio,height);rect.anchoredPosition=new Vector2(centerX,rect.anchoredPosition.y);}
 int MountStars(int set,int member){var ratings=set==0?profile.gear?.mounts:profile.gear?.extraMounts;int index=set==0?member:(set-1)*4+member;return ratings!=null&&index<ratings.Length?Mathf.Clamp(ratings[index],0,5):0;}
 void UpdateSceneMounts(RectTransform page){
  var browser=page.Find("Layout/Mount Browser");if(!browser){Debug.LogError("Native Mount Browser is missing from scene.");return;}foreach(string name in new[]{"Viewport","Page","Previous","Next","Empty","Unequip"}){var old=page.Find("Layout/"+name);if(old)MobileUIPanelMotion.SetVisible(old.gameObject,false);}MobileUIPanelMotion.SetVisible(browser.gameObject,true);
  if(mobileMountCatalog==null){var asset=GameResources.Load<TextAsset>("Mobile/UI/Mounts/MountSets");if(asset)mobileMountCatalog=JsonUtility.FromJson<MobileMountCatalog>(asset.text);}if(mobileMountCatalog?.sets==null)return;
  if(selectedMount<0){selectedMount=Mathf.Clamp(profile.gear?.mountSet??0,0,4)*4;for(int i=0;i<4;i++)if(MountStars(selectedMount/4,i)>0){selectedMount=selectedMount/4*4+i;break;}}
  foreach(var set in mobileMountCatalog.sets){string path="Viewport/Content/Set "+set.id;var holder=MountUI<RectTransform>(page,path);if(!holder)continue;bool owned=false;int count=0;for(int i=0;i<4;i++)if(MountStars(set.id,i)>0){owned=true;count++;}bool equipped=profile.gear!=null&&profile.gear.mountSet==set.id&&owned;
   MountUI<Text>(page,path+"/Name").text=set.name;MountUI<Text>(page,path+"/Status").text=(equipped?"Đang trang bị":owned?"Đã sở hữu":"Chưa sở hữu")+" · "+count+"/4 linh thú";
   var equip=MountUI<Button>(page,path+"/Equip");equip.interactable=owned&&!equipped&&!busy;equip.GetComponentInChildren<Text>(true).text=equipped?"Đang trang bị":"Trang bị bộ";equip.onClick.RemoveAllListeners();int setId=set.id;equip.onClick.AddListener(()=>{if(!busy)StartCoroutine(Mutate("equipment/equip-mount/"+setId));});
   for(int i=0;i<4&&i<set.members.Length;i++){int index=set.id*4+i;string memberPath=path+"/Member "+i;var member=set.members[i];int stars=MountStars(set.id,i);var cell=MountUI<RectTransform>(page,memberPath);var image=MountUI<RawImage>(page,memberPath+"/Icon");MountImage(image,member,90,88.5f);MountUI<Text>(page,memberPath+"/Name").text=member.name;var starText=MountUI<Text>(page,memberPath+"/Stars");starText.text=stars>0?new string('★',stars)+new string('☆',5-stars):"Chưa sở hữu";starText.color=stars>0?new Color(1,.83f,.34f):new Color(.56f,.61f,.6f);ApplyCollectionOwnership(cell,stars>0);var selected=cell.Find("Selected");if(selected)MobileUIPanelMotion.SetVisible(selected.gameObject,selectedMount==index);var button=cell.GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>{selectedMount=index;UpdateSceneMounts(page);});}
  }
  UpdateGhostBoatCard(page);
  UpdateWaterPalaceCard(page);
  Vector2 previewFootOffset = Vector2.zero;
  if (selectedMount < 20) {
  int selectedSet=Mathf.Clamp(selectedMount/4,0,mobileMountCatalog.sets.Length-1),selectedMember=Mathf.Clamp(selectedMount%4,0,3);var selectedInfo=mobileMountCatalog.sets[selectedSet].members[selectedMember];previewFootOffset=selectedInfo.previewFootOffset;int selectedStars=MountStars(selectedSet,selectedMember);MountImage(MountUI<RawImage>(page,"Inspector/Icon"),selectedInfo,66,49);MountUI<Text>(page,"Inspector/Name").text=selectedInfo.name;MountUI<Text>(page,"Inspector/Stars").text=selectedStars>0?new string('★',selectedStars)+" · "+selectedStars+"/5 sao":"Chưa sở hữu · Xem trước 1 sao";MountUI<Text>(page,"Inspector/Stats").text=string.IsNullOrEmpty(selectedInfo.baseStat)?selectedInfo.description:"+"+(Mathf.Max(1,selectedStars)*5)+"% "+selectedInfo.baseStat+" gốc";
  }
  else if (selectedMount < 24) {
   var part=MountUI<RectTransform>(page,"Viewport/Content/Set 5/Member "+(selectedMount-20));
   var art=MountUI<RawImage>(page,"Inspector/Icon");
   art.texture=part.Find("Icon").GetComponent<RawImage>().texture;art.uvRect=new Rect(0,0,1,1);art.enabled=art.texture;
   MountUI<Text>(page,"Inspector/Name").text="Tử Liên Đài "+part.Find("Name").GetComponent<Text>().text;
   var partDetails=part.Find("Stars").GetComponent<Text>().text.Split(new[]{'\n'},2);
   MountUI<Text>(page,"Inspector/Stars").text=partDetails[0];
   MountUI<Text>(page,"Inspector/Stats").text=(partDetails.Length>1?partDetails[1]+"\n":"")+"Đủ 4 mảnh: +40% tốc chạy khi cưỡi Tử Liên Đài";
  }
  else {
   int index=selectedMount-24;
   var cell=MountUI<RectTransform>(page,"Viewport/Content/Set 6/Member "+index);
   var icon=MountUI<RawImage>(page,"Inspector/Icon");
   icon.texture=cell.Find("Icon").GetComponent<RawImage>().texture;
   icon.enabled=icon.texture; icon.uvRect=new Rect(0,0,1,1);
   MountUI<Text>(page,"Inspector/Name").text=WaterPalaceNames[index];
   MountUI<Text>(page,"Inspector/Stars").text=cell.Find("Stars").GetComponent<Text>().text.Split('\n')[0];
   MountUI<Text>(page,"Inspector/Stats").text=LotusPartBonus(WaterPalaceKeys[index], Mathf.Clamp(WaterPalaceStars(index),1,5))+"\nĐủ 4 mảnh: +45% tốc chạy khi cưỡi Ngọc Hải Diêu.";
  }
  (browser.GetComponent<MountGalleryLayout>() ?? browser.gameObject.AddComponent<MountGalleryLayout>()).Bind(previewFootOffset);
 }
 static readonly string[] WaterPalaceNames={"Bích Thủy Giao","Kim Lân Ngư","Huyền Giáp Giải","Ngọc Trai Vân Xà"};
 static readonly string[] WaterPalaceKeys={"bichThuyGiao","kimLanNgu","huyenGiapGiai","ngocTraiVanXa"};
 int WaterPalaceStars(int index) => index switch {
  0 => bag?.items?.bichThuyGiao ?? 0, 1 => bag?.items?.kimLanNgu ?? 0,
  2 => bag?.items?.huyenGiapGiai ?? 0, 3 => bag?.items?.ngocTraiVanXa ?? 0, _ => 0
 };
 WaterPalaceArt waterPalaceArt;
 void UpdateWaterPalaceCard(RectTransform page)
 {
  var template=MountUI<RectTransform>(page,"Viewport/Content/Set 4");
  if(!template)return;
  var card=template.parent.Find("Set 6") as RectTransform;
  if(!card){card=Instantiate(template,template.parent);card.name="Set 6";}
  if(!waterPalaceArt)waterPalaceArt=GameResources.Load<WaterPalaceArt>("Mobile/UI/Mounts/WaterPalaceArt");
  var items=bag?.items;

  int owned=0;
  for(int i=0;i<WaterPalaceKeys.Length;i++){
   var cell=(RectTransform)card.Find("Member "+i);
   int selection=24+i;
   int stars=Mathf.Clamp(WaterPalaceStars(i),0,5);
   var icon=cell.Find("Icon").GetComponent<RawImage>();
   icon.texture=waterPalaceArt?waterPalaceArt.members[i]:null;
   icon.enabled=icon.texture;icon.uvRect=new Rect(0,0,1,1);
   cell.Find("Name").GetComponent<Text>().text=WaterPalaceNames[i];
   cell.Find("Stars").GetComponent<Text>().text=(stars>0?stars+"/5 sao":"Chưa sở hữu")+"\n"+LotusPartBonus(WaterPalaceKeys[i],Mathf.Max(1,stars));
   if(stars>0)owned++;
   ApplyCollectionOwnership(cell,stars>0);
   MobileUIPanelMotion.SetVisible(cell.Find("Selected").gameObject,selectedMount==selection);
   var button=cell.GetComponent<Button>();
   button.onClick.RemoveAllListeners();
   button.onClick.AddListener(()=>{selectedMount=selection;UpdateSceneMounts(page);});
  }
  card.Find("Name").GetComponent<Text>().text="VII · Thủy Phủ";
  card.Find("Status").GetComponent<Text>().text=owned+"/4 linh thú · +45% tốc chạy khi cưỡi";
  var equip=card.Find("Equip").GetComponent<Button>();
  bool riding=items?.jadeRayRiding==1;
  equip.gameObject.SetActive(true);
  equip.interactable=owned==4 && !busy;
  equip.GetComponentInChildren<Text>(true).text=riding?"Bỏ cưỡi":owned==4?"Cưỡi":"Chưa mở khóa";
  equip.onClick.RemoveAllListeners();
  equip.onClick.AddListener(()=>{if(!busy)StartCoroutine(Mutate("equipment/ride/"+(riding?"none":"jadeRay")));});
 }
 void UpdateGhostBoatCard(RectTransform page)
 {
  var template=MountUI<RectTransform>(page,"Viewport/Content/Set 4");
  if(!template)return;
  var content=(RectTransform)template.parent;
  var card=content.Find("Set 5") as RectTransform;
  if(!card)
  {
   card=Instantiate(template,content);
   card.name="Set 5";
   card.anchoredPosition=template.anchoredPosition-Vector2.up*400f;
   content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
       Mathf.Max(content.rect.height,-card.anchoredPosition.y+card.rect.height+20f));
  }

  var items=bag?.items;
  int[] counts={items?.ghostBoatProw??0,items?.ghostBoatHull??0,items?.ghostBoatStern??0,items?.ghostBoatOars??0};

  string[] suffixes={"Mui","Than","Duoi","Cheo"};
  string[] partKeys={"ghostBoatProw","ghostBoatHull","ghostBoatStern","ghostBoatOars"};
  int collected=0;
  for(int i=0;i<counts.Length;i++)
  {
   bool owned=counts[i]>0;
   if(owned)collected++;
   var member=card.Find("Member "+i);
   member.Find("Name").GetComponent<Text>().text="Mảnh "+(i+1);
   member.Find("Stars").GetComponent<Text>().text=(owned?Mathf.Clamp(counts[i],1,5)+"/5 sao":"Chưa sở hữu")+"\n"+LotusPartBonus(partKeys[i],Mathf.Clamp(counts[i],1,5));
   var icon=member.Find("Icon").GetComponent<RawImage>();
   icon.texture=GameResources.Load<Texture2D>("Mobile/Expedition/Mounts/ThuyenMa-"+suffixes[i]);
   icon.uvRect=new Rect(0,0,1,1);
   icon.enabled=icon.texture!=null;
   ApplyCollectionOwnership((RectTransform)member,owned);
   var selected=member.Find("Selected");if(selected)MobileUIPanelMotion.SetVisible(selected.gameObject,selectedMount==20+i);
   var choose=member.GetComponent<Button>();
   int index=20+i;
   choose.interactable=true;
   choose.onClick.RemoveAllListeners();
   choose.onClick.AddListener(()=>{selectedMount=index;UpdateSceneMounts(page);});
  }
  card.Find("Name").GetComponent<Text>().text="VI · Tử Liên Đài";
  card.Find("Status").GetComponent<Text>().text=collected+"/4 mảnh · +40% tốc chạy khi cưỡi";
  var equip=card.Find("Equip").GetComponent<Button>();
  bool riding=collected==4 && items.rideDisabled==0 && items.jadeRayRiding==0;
  equip.interactable=collected==4 && !busy;
  equip.GetComponentInChildren<Text>(true).text=riding?"Bỏ cưỡi":collected==4?"Cưỡi":"Chưa mở khóa";
  equip.onClick.RemoveAllListeners();
  equip.onClick.AddListener(()=>{if(!busy)StartCoroutine(Mutate("equipment/ride/"+(riding?"none":"lotus")));});
 }
}
