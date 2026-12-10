using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public sealed partial class MobileGameMenus {
 [Serializable] sealed class ShopProduct {public string id,name,image,description,unit;public int hours,remaining,weeklyLimit;public long price;}
 [Serializable] sealed class ShopState {public long balance,spiritStones,honor,contributionPoints;public int limit;public string week,resetAt;public ShopProduct[] products,spiritProducts,honorProducts,contributionProducts;}
 [Serializable] sealed class ShopPurchase {public string item,requestId;public int quantity;}
 static readonly CultureInfo shopCulture=CultureInfo.GetCultureInfo("vi-VN");
 readonly string[] shopCurrencies={"Tiền đồng","Linh thạch","Cống hiến","Vinh dự"};
 readonly string[] shopCurrencyArt={"Currency-Copper","Currency-SpiritStone","Currency-Contribution","Currency-Honor"};
 readonly Button[] shopTabs=new Button[4],shopSlots=new Button[12];
 RectTransform shopRoot,shopLayout;GameObject shopDialog;Text shopFeedback;
 ShopState shopState;ShopProduct shopSelected;ShopPurchase shopPending;bool shopBusy;int shopTab,shopQuantity=1;float shopFetchedAt=-100;
 string shopPendingKey;
 bool shopReceiptVisible;
 T ShopUI<T>(string path) where T:Component {var tr=shopLayout?shopLayout.Find(path):null;return tr?tr.GetComponent<T>():null;}
 void BindShop(){
  shopRoot=SceneRect("Shop Scene UI");if(!shopRoot)return;shopLayout=shopRoot.Find("Layout") as RectTransform;if(!shopLayout)return;
  shopFeedback=ShopUI<Text>("Feedback");shopDialog=shopLayout.Find("Purchase").gameObject;
  var home=SceneRect("Mobile Home UI");var icon=home?home.Find("Safe Area/Home Side Icons/Shop Icon"):null;var open=icon?icon.GetComponent<Button>():null;
  if(open){open.onClick.RemoveAllListeners();open.onClick.AddListener(OpenShop);}
  ShopBindButton("Back",CloseShop);ShopBindButton("Refresh",()=>{if(!shopBusy)StartCoroutine(LoadShop());});
  for(int i=0;i<4;i++){int tab=i;shopTabs[i]=ShopUI<Button>("Tabs/Tab "+i);shopTabs[i].onClick.RemoveAllListeners();shopTabs[i].onClick.AddListener(()=>{if(shopBusy)return;shopTab=tab;MobileUIPanelMotion.SetVisible(shopDialog,false);DrawShop();});}
  for(int i=0;i<12;i++)shopSlots[i]=ShopUI<Button>("Viewport/Content/Item "+i);
  ShopBindButton("Purchase/Dialog/Cancel",()=>{if(shopReceiptVisible||!shopBusy)MobileUIPanelMotion.SetVisible(shopDialog,false);});
  ShopBindButton("Purchase/Dialog/Minus",()=>{if(!shopBusy&&shopPending==null){shopQuantity=Mathf.Max(1,shopQuantity-1);DrawShopPurchase();}});
  ShopBindButton("Purchase/Dialog/Plus",()=>{if(!shopBusy&&shopPending==null&&shopSelected!=null){shopQuantity=Mathf.Min(Mathf.Max(1,Mathf.Min(shopSelected.remaining,shopState.limit)),shopQuantity+1);DrawShopPurchase();}});
  ShopBindButton("Purchase/Dialog/Maximum",()=>{if(!shopBusy&&shopPending==null&&shopSelected!=null){long affordable=shopSelected.price>0?ShopBalance(shopSelected)/shopSelected.price:0;shopQuantity=(int)Math.Max(1,Math.Min(Math.Min(shopSelected.remaining,shopState.limit),affordable));DrawShopPurchase();}});
  ShopBindButton("Purchase/Dialog/Confirm",()=>{if(!shopBusy&&shopSelected!=null)StartCoroutine(BuyShopProduct());});
  EnsureShopArt();
  StyleShopQuantityButton("Minus","−");
  StyleShopQuantityButton("Plus","+");
  MobileUIPanelMotion.SetVisible(shopRoot.gameObject,false);
 }
 void StyleShopQuantityButton(string key,string symbol){
  var button=ShopUI<Button>("Purchase/Dialog/"+key);
  if(!button)return;
  if(button.targetGraphic is RawImage art)art.texture=null;
  if(button.targetGraphic)button.targetGraphic.color=Color.clear;
  var label=button.GetComponentInChildren<Text>(true);
  if(!label)return;
  label.text=symbol;
  label.alignment=TextAnchor.MiddleCenter;
 }
 void ShopBindButton(string path,Action action){var button=ShopUI<Button>(path);if(!button)return;button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>action());}
 void OpenShop(){if(!shopRoot)BindShop();if(!shopRoot)return;CloseSceneScreens();if(settingsRoot)MobileUIPanelMotion.SetVisible(settingsRoot.gameObject,false);SetHomeChatVisible(false);MobileUIPanelMotion.SetVisible(shopRoot.gameObject,true);shopRoot.SetAsLastSibling();MobileUIPanelMotion.SetVisible(shopDialog,false);EnsureShopArt();shopTab=0;
  shopPendingKey="Mobile.Shop.Pending."+(State?.characterId??State?.userId??PlayerPrefs.GetString("MobileEntry.Username",""));shopPending=null;string saved=PlayerPrefs.GetString(shopPendingKey,"");if(!string.IsNullOrEmpty(saved)){try{shopPending=JsonUtility.FromJson<ShopPurchase>(saved);}catch(ArgumentException){PlayerPrefs.DeleteKey(shopPendingKey);}}
  DrawShop();if(!shopBusy&&(shopState==null||Time.unscaledTime-shopFetchedAt>30))StartCoroutine(LoadShop());
 }
 void CloseShop(){CloseItemInfo();if(shopRoot)MobileUIPanelMotion.SetVisible(shopRoot.gameObject,false);if(!(panel&&MobileUIPanelMotion.IsVisible(panel.gameObject))&&!(nativeBag&&MobileUIPanelMotion.IsVisible(nativeBag.gameObject))&&!(mailRoot&&MobileUIPanelMotion.IsVisible(mailRoot.gameObject)))SetHomeChatVisible(true);}
 void AcceptShopData(string json){var data=JsonUtility.FromJson<ShopState>(json);if(data?.products==null||data.balance<0||data.limit<0)throw new ArgumentException("Invalid shop state.");shopState=data;walletBalance=data.balance;shopFetchedAt=Time.unscaledTime;if(shopRoot&&MobileUIPanelMotion.IsVisible(shopRoot.gameObject))DrawShop();}
 void ShopNote(string text){if(shopFeedback)shopFeedback.text=text;}
 IEnumerator ShopRequest(string route,ShopPurchase purchase,Action<string> success){
  var reply=new ApiReply();bool post=purchase!=null;
  yield return Request(route,post?JsonUtility.ToJson(purchase):null,success,reply,ShopNote);
  if(post&&!reply.ok&&(reply.status==400||reply.status==404||reply.status==409))ClearShopPending();
 }
 IEnumerator LoadShop(){shopBusy=true;try{ShopNote("Đang tải cửa hàng…");bool ok=false;yield return ShopRequest("shop",null,json=>{AcceptShopData(json);ok=true;});if(ok){DrawShop();ShopNote(shopPending==null?"":"Có giao dịch chưa được xác nhận. Chọn vật phẩm để thử lại.");}}finally{shopBusy=false;DrawShop();}}
 bool IsSpiritProduct(string id)=>id!=null&&Array.Exists(shopState.spiritProducts??Array.Empty<ShopProduct>(),p=>p.id==id);
 bool IsHonorProduct(string id)=>id!=null&&Array.Exists(shopState.honorProducts??Array.Empty<ShopProduct>(),p=>p.id==id);
 bool IsContributionProduct(string id)=>id!=null&&Array.Exists(shopState.contributionProducts??Array.Empty<ShopProduct>(),p=>p.id==id);
 long ShopBalance(ShopProduct item)=>IsContributionProduct(item?.id)?shopState.contributionPoints:IsHonorProduct(item?.id)?shopState.honor:IsSpiritProduct(item?.id)?shopState.spiritStones:shopState.balance;
 void DrawShop(){if(!shopLayout)return;
  for(int i=0;i<4;i++){ShopArt(shopTabs[i].targetGraphic as RawImage,shopTab==i?"Shop-Tab-Selected":"Shop-Tab-Normal");var text=shopTabs[i].GetComponentInChildren<Text>(true);if(text)text.color=shopTab==i?new Color(.13f,.12f,.07f):new Color(.96f,.87f,.66f);}
  ShopArt(ShopUI<RawImage>("Currency Icon"),shopCurrencyArt[shopTab]);var currency=ShopUI<RawImage>("Currency Icon");if(currency&&currency.texture){float ratio=currency.texture.width*currency.uvRect.width/(currency.texture.height*currency.uvRect.height);currency.rectTransform.sizeDelta=ratio>=1?new Vector2(26,26/ratio):new Vector2(26*ratio,26);}
  ShopUI<Text>("Balance").text=shopCurrencies[shopTab]+": "+(shopState==null?"—":(shopTab==2?shopState.contributionPoints:shopTab==3?shopState.honor:shopTab==1?shopState.spiritStones:shopState.balance).ToString("N0",shopCulture));
  var products=shopTab==0?shopState?.products:shopTab==1?shopState?.spiritProducts:shopTab==2?shopState?.contributionProducts:shopState?.honorProducts;
  for(int i=0;i<shopSlots.Length;i++){
   var button=shopSlots[i];if(!button)continue;var tr=button.transform;var item=products!=null&&i<products.Length?products[i]:null;button.onClick.RemoveAllListeners();button.interactable=item!=null&&!shopBusy;
   var icon=tr.Find("Icon").GetComponent<RawImage>();MobileUIPanelMotion.SetVisible(icon.gameObject,item!=null);if(item!=null){var def=Definition(new Entry{key=item.id,image=item.image});icon.uvRect=new Rect(0,0,1,1);if(def && def.sprite){SetItemSprite(icon,def.sprite);icon.enabled=true;}else SceneArt(icon,item.image);}
   var nameLabel=tr.Find("Name").GetComponent<Text>();
   nameLabel.text=item?.name??"";
   nameLabel.color=ConsumableRarityTier(item?.id) switch {
    2=>new Color(.55f,.89f,.57f),4=>new Color(.56f,.8f,1),6=>new Color(.83f,.66f,1),
    8=>new Color(1,.69f,.39f),10=>new Color(1,.82f,.3f),_=>new Color(1,.9f,.65f)
   };
   tr.Find("Price").GetComponent<Text>().text=item!=null?item.price.ToString("N0",shopCulture):"";var coin=tr.Find("Coin");ShopArt(coin.GetComponent<RawImage>(),shopCurrencyArt[shopTab]);MobileUIPanelMotion.SetVisible(coin.gameObject,item!=null);tr.Find("Remaining").GetComponent<Text>().text=item==null?"":item.id.StartsWith("copper")?"Đổi vào ví":item.id.StartsWith("fishingRod")?(item.remaining>0?"Nâng cấp":"Đã sở hữu"):item.remaining>0?"Tuần: còn "+item.remaining:"Đã hết lượt tuần này";
   if(item!=null){var selected=item;button.onClick.AddListener(()=>{if(!shopBusy)ItemInformation(shopLayout,new Entry{key=selected.id,name=selected.name,image=selected.image,description=selected.description},("Mua",()=>SelectShopProduct(selected),true),("Đóng",null,true));});}
  }
  ShopUI<Text>("Unavailable").text="";
  ShopUI<Text>("Hint").text="Chọn vật phẩm để xem chi tiết";
  ShopUI<Button>("Refresh").interactable=!shopBusy;foreach(var tab in shopTabs)if(tab)tab.interactable=!shopBusy;
 }
 void SelectShopProduct(ShopProduct product){if(shopState==null)return;if(shopPending!=null){var pending=Array.Find(IsContributionProduct(shopPending.item)?shopState.contributionProducts:IsHonorProduct(shopPending.item)?shopState.honorProducts:IsSpiritProduct(shopPending.item)?shopState.spiritProducts??Array.Empty<ShopProduct>():shopState.products,p=>p.id==shopPending.item);if(pending==null){ShopNote("Giao dịch trước chưa được xác nhận. Hãy tải lại cửa hàng.");return;}shopSelected=pending;shopQuantity=shopPending.quantity;}else{shopSelected=product;shopQuantity=1;}
  MobileUIPanelMotion.SetVisible(shopDialog,true);DrawShopPurchase();if(shopPending!=null)ShopNote("Bấm Thử lại để xác nhận giao dịch trước; không tạo giao dịch mới.");
 }
 void DrawShopPurchase(){if(shopSelected==null||shopState==null)return;
  SetShopReceiptMode(false);
  ShopUI<Text>("Purchase/Dialog/Name").text=shopSelected.name;SceneArt(ShopUI<RawImage>("Purchase/Dialog/Icon"),shopSelected.image);
  ShopUI<Text>("Purchase/Dialog/Description").text=!string.IsNullOrEmpty(shopSelected.description)?shopSelected.description:shopSelected.hours>0?"Nhận tu vi tương đương "+shopSelected.hours+" giờ tu luyện không buff.":"";
  int weeklyLimit=shopSelected.weeklyLimit>0?shopSelected.weeklyLimit:shopState.limit;
  ShopUI<Text>("Purchase/Dialog/Limit").text=shopSelected.id.StartsWith("copper")?"Đổi trực tiếp vào ví tiền đồng":shopSelected.id.StartsWith("fishingRod")?"Mở khóa vĩnh viễn":"Còn "+shopSelected.remaining+" / "+weeklyLimit+" "+shopSelected.unit+" trong tuần";
  ShopUI<Text>("Purchase/Dialog/Quantity").text=shopQuantity.ToString();long total=shopSelected.price*shopQuantity;var cost=ShopUI<Text>("Purchase/Dialog/Total");cost.text="Tổng: "+total.ToString("N0",shopCulture)+(IsContributionProduct(shopSelected.id)?" Cống Hiến":IsHonorProduct(shopSelected.id)?" Vinh dự":IsSpiritProduct(shopSelected.id)?" Linh thạch":" đồng");cost.color=total>ShopBalance(shopSelected)?new Color(1,.46f,.39f):new Color(1,.87f,.53f);
  var buy=ShopUI<Button>("Purchase/Dialog/Confirm");buy.interactable=!shopBusy&&(shopPending!=null||shopQuantity<=shopSelected.remaining&&total<=ShopBalance(shopSelected));buy.GetComponentInChildren<Text>(true).text=shopBusy?"Đang gửi…":shopPending!=null?"Thử lại":"Mua";
  ShopUI<Button>("Purchase/Dialog/Cancel").interactable=!shopBusy;ShopUI<Button>("Purchase/Dialog/Minus").interactable=!shopBusy&&shopPending==null&&shopQuantity>1;ShopUI<Button>("Purchase/Dialog/Plus").interactable=!shopBusy&&shopPending==null&&shopQuantity<shopSelected.remaining&&shopQuantity<shopState.limit;ShopUI<Button>("Purchase/Dialog/Maximum").interactable=!shopBusy&&shopPending==null;
 }
 void ClearShopPending(){shopPending=null;if(!string.IsNullOrEmpty(shopPendingKey)){PlayerPrefs.DeleteKey(shopPendingKey);PlayerPrefs.Save();}}
 IEnumerator BuyShopProduct(){shopBusy=true;try{if(shopSelected==null)yield break;if(shopPending==null){shopPending=new ShopPurchase{item=shopSelected.id,quantity=shopQuantity,requestId=Guid.NewGuid().ToString("N")};PlayerPrefs.SetString(shopPendingKey,JsonUtility.ToJson(shopPending));PlayerPrefs.Save();}DrawShopPurchase();DrawShop();bool ok=false;
  yield return ShopRequest("shop/buy",shopPending,json=>{AcceptShopData(json);ok=true;});
  if(ok){
   int purchased=shopPending.quantity;
   ClearShopPending();
   if(MobileUIPanelMotion.IsVisible(shopRoot.gameObject)&&MobileUIPanelMotion.IsVisible(shopDialog))
    ShowShopReceipt(purchased);
   DrawShop();ShopNote("");
   yield return WaitForRefresh();
   yield return Refresh();
  }else{DrawShop();DrawShopPurchase();}
 }finally{shopBusy=false;DrawShop();}}
 void SetShopReceiptMode(bool receipt){
  shopReceiptVisible=receipt;
  var dialog=shopLayout.Find("Purchase/Dialog");
  foreach(string name in new[]{"Limit","Minus","Quantity","Plus","Maximum","Total","Confirm"}){
   var control=dialog.Find(name);
   if(control)control.gameObject.SetActive(!receipt);
  }
 }
 void ShowShopReceipt(int quantity){
  SetShopReceiptMode(true);
  ShopUI<Text>("Purchase/Dialog/Name").text="Mua thành công";
  ShopUI<Text>("Purchase/Dialog/Description").text=$"{shopSelected.name} ×{quantity}\n"+(shopSelected.id.StartsWith("copper")?"Đã cộng vào ví tiền đồng.":shopSelected.id.StartsWith("fishingRod")?"Đã trang bị tại hồ câu.":"Đã thêm vào Túi Đồ.");
  ShopUI<Button>("Purchase/Dialog/Cancel").interactable=true;
 }
 void ShopArt(RawImage image,string name){if(!image)return;image.texture=GameResources.Load<Texture2D>("Mobile/UI/Shop/"+name);image.material=null;image.color=Color.white;image.enabled=image.texture!=null;if(shopArtCrops.TryGetValue(name,out var crop))image.uvRect=crop;}
 void EnsureShopArt(){if(!shopRoot)return;foreach(var image in shopRoot.GetComponentsInChildren<RawImage>(true)){if(image.texture&&shopArtCrops.TryGetValue(image.texture.name,out var crop))image.uvRect=crop;else if(image.uvRect.width<=0||image.uvRect.height<=0)image.uvRect=new Rect(0,0,1,1);}}
 static readonly System.Collections.Generic.Dictionary<string,Rect> shopArtCrops=new System.Collections.Generic.Dictionary<string,Rect>{{"Shop-Title",new Rect(0.03360958f,0.27624309f,0.93462247f,0.50966851f)},{"Shop-Item-Card",new Rect(0.03507341f,0.0537802f,0.92985318f,0.90101325f)},{"Shop-Tab-Normal",new Rect(0.0446593f,0.18232044f,0.9106814f,0.63535912f)},{"Shop-Tab-Selected",new Rect(0.03360958f,0.12569061f,0.93186004f,0.75966851f)},{"Currency-Copper",new Rect(0.09489633f,0.09728868f,0.79824561f,0.81499203f)},{"Currency-SpiritStone",new Rect(0.29947917f,0.21289062f,0.39453125f,0.60546875f)},{"Currency-Contribution",new Rect(0.33453562f,0.32135307f,0.32912534f,0.42706131f)},{"Currency-Honor",new Rect(0.14634146f,0.1559633f,0.70045732f,0.68640534f)}};
}
