using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public sealed partial class MobileFishingPond
{
    private Button changeRod;
    private GameObject rodMenu;
    private Text rodMenuNote;
    private readonly Button[] rodChoices = new Button[5];
    private bool loadingRods;
    private static readonly string[] RodNames = { "Cần Gỗ", "Cần Thanh Trúc", "Cần Hàn Ngọc", "Cần Tử Lôi", "Cần Thiên Long" };

    private Button RodButton(RectTransform parent, string caption, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var button = Instantiate(action, parent, false);
        button.name = caption;
        button.onClick = new Button.ButtonClickedEvent();
        button.GetComponentInChildren<Text>(true).text = caption;
        var r = (RectTransform)button.transform;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(.5f,.5f);
        r.sizeDelta = size;
        r.anchoredPosition = position;
        foreach (var art in button.GetComponentsInChildren<RawImage>(true))
        {
            art.rectTransform.anchorMin = Vector2.zero;
            art.rectTransform.anchorMax = Vector2.one;
            art.rectTransform.offsetMin = art.rectTransform.offsetMax = Vector2.zero;
        }
        button.interactable = true;
        return button;
    }

    private void SetupRodMenu()
    {
        var safe = (RectTransform)back.transform.parent;
        changeRod = RodButton(safe, "Đổi cần", Vector2.one, new Vector2(-54,-36), new Vector2(100,43));
        changeRod.onClick.AddListener(() => {
            if (phase != Phase.Ready || loadingRods) return;
            recastAt = float.PositiveInfinity;
            rodMenu.SetActive(true);
            StartCoroutine(RodSelection(0));
        });
        rodMenu = new GameObject("Chọn cần câu", typeof(RectTransform), typeof(Image));
        var overlay = (RectTransform)rodMenu.transform;
        overlay.SetParent(safe,false);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        rodMenu.GetComponent<Image>().color = new Color(.015f,.06f,.08f,.88f);
        rodMenuNote = Instantiate(status,overlay,false);
        var note = rodMenuNote.rectTransform;
        note.anchorMin = note.anchorMax = new Vector2(.5f,.5f);
        note.sizeDelta = new Vector2(310,44);
        note.anchoredPosition = Vector2.up*159;
        for (int i=0;i<rodChoices.Length;i++)
        {
            int level=i+1;
            var button=RodButton(overlay,RodNames[i],new Vector2(.5f,.5f),Vector2.up*(105-i*50),new Vector2(285,47));
            rodChoices[i]=button;
            button.onClick.AddListener(()=>StartCoroutine(RodSelection(level)));
        }
        RodButton(overlay,"Đóng",new Vector2(.5f,.5f),Vector2.down*154,new Vector2(102,43))
            .onClick.AddListener(()=>rodMenu.SetActive(false));
        rodMenu.SetActive(false);
    }

    private IEnumerator RodSelection(int level, bool preload=false)
    {
        if (preload && string.IsNullOrEmpty(MobileEntry.SessionCookie)) yield break;
        if (!preload) loadingRods=true;
        foreach(var b in rodChoices)b.interactable=false;
        rodMenuNote.text=level==0?"Đang tải cần câu…":"Đang đổi cần…";
        const string origin="https://tutienonline.peacee1.io.vn";
        using var req=new UnityWebRequest(origin+"/api/mobile/pond","POST");
        var data=new PondCommand{action=level==0?"rods":"equip",rod=level};
        req.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
        req.downloadHandler=new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type","application/json");
        req.SetRequestHeader("Origin",origin);
        string cookie=MobileEntry.SessionCookie;
        if(!string.IsNullOrEmpty(cookie))req.SetRequestHeader("Cookie",cookie);
        req.timeout=8;
        yield return req.SendWebRequest();
        if (!preload) loadingRods=false;
        if (preload && (rodMenu.activeSelf || loadingRods || phase!=Phase.Ready)) yield break;
        if(leaving || cookie!=MobileEntry.SessionCookie)yield break;
        string body=req.downloadHandler.text;
        if(req.result!=UnityWebRequest.Result.Success || !MobileApiPayload.IsObject(body)){
            rodMenuNote.text=MobileApiPayload.Error(body,"Chưa tải được danh sách cần.");
            yield break;
        }
        var reply=JsonUtility.FromJson<PondReply>(body);
        if(reply.rod<1 || reply.rod>5){rodMenuNote.text="Chưa đọc được cần đang dùng.";yield break;}
        ReadQuota(reply);
        if (phase == Phase.Ready && preload && remainingCasts >= 0) status.text = "Chọn điểm thả câu" + QuotaText;
        rodLevel=reply.rod;
        rodName=reply.rodName;
        rodMenuNote.text="Đang dùng · "+rodName+QuotaText;
        for(int i=0;i<rodChoices.Length;i++){
            int n=i+1;
            rodChoices[i].interactable=n<=reply.unlocked && n!=rodLevel;
            rodChoices[i].GetComponentInChildren<Text>(true).text=RodNames[i]+(n==rodLevel?"  ·  Đang dùng":n>reply.unlocked?"  ·  Chưa sở hữu":"");
        }
    }
}
