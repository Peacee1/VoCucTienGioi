using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public sealed partial class MobileHerbGarden
{
    [Serializable] sealed class Plot { public int slot, revision; public string seed; public long ready; }
    [Serializable] sealed class Stock { public string id; public int count, hours; }
    [Serializable] sealed class Garden { public string owner, error; public bool own, enemy; public long now; public Plot[] plots; public Stock[] seeds; }
    [Serializable] sealed class Order { public string action, owner, seed; public int slot, revision; }

    readonly Dictionary<string,GardenSpecimen> templates = new Dictionary<string,GardenSpecimen>();
    Garden garden;
    Button seedButton, workButton;
    InputField address;
    int selected, variety;
    bool busy;
    double synced, nextPoll, nextLabel;
    string notice;
    const string Origin = "https://tutienonline.peacee1.io.vn";

    void OpenGarden()
    {
        foreach (var specimen in plants)
        {
            if (!specimen) continue;
            templates.Add(specimen.Seed.name, specimen);
            specimen.gameObject.SetActive(false);
        }
        plants = new GardenSpecimen[beds.Length];
        for (int i = 0; i < beds.Length; i++) beds[i].GetComponent<GardenBedTouch>().Slot = i;
        var parent = (RectTransform)back.transform.parent;
        var input = new GameObject("ID chủ vườn",typeof(RectTransform),typeof(Image),typeof(InputField));
        var rect = (RectTransform)input.transform;
        rect.SetParent(parent,false);
        Place(rect,true,-110,-134,275,44);
        input.GetComponent<Image>().color = new Color(.04f,.17f,.16f,.95f);
        address = input.GetComponent<InputField>();
        address.characterLimit = 80;
        Text InputLabel(string caption)
        {
            var label = new GameObject("Label",typeof(RectTransform),typeof(MobileSharpText)).GetComponent<Text>();
            label.rectTransform.SetParent(rect,false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(9,0);
            label.rectTransform.offsetMax = new Vector2(-9,0);
            label.font = plantName.font;
            label.fontSize = 18;
            label.alignment = TextAnchor.MiddleLeft;
            label.text = caption;
            label.raycastTarget = false;
            return label;
        }
        address.textComponent = InputLabel("");
        address.placeholder = InputLabel("Nhập ID tu sĩ");
        Button Make(string caption,bool top,float x,float y,float width,UnityEngine.Events.UnityAction click)
        {
            var b = MobileExpeditionMapPicker.AddButton(parent,caption,Vector2.zero,new Vector2(width,44),click);
            Place((RectTransform)b.transform,top,x,y,width,44);
            return b;
        }
        Make("Thăm vườn",true,93,-134,115,()=>Request("view",address.text.Trim().TrimStart('@')));
        Make("Vườn tôi",true,216,-134,110,()=>Request("view",""));
        seedButton = Make("Chọn hạt",false,-111,24,212,()=>{ if (garden==null) return; variety=(variety+1)%garden.seeds.Length; notice=null; Draw(); });
        workButton = Make("Gieo hạt",false,111,24,200,Act);
        Request("view","");
    }

    static void Place(RectTransform r,bool top,float x,float y,float w,float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(.5f,top?1:0);
        r.anchoredPosition = new Vector2(x,y);
        r.sizeDelta = new Vector2(w,h);
    }

    public void SelectBed(int slot) { selected=slot; notice=null; Draw(); }
    long ServerTime => garden.now + (long)(Time.realtimeSinceStartupAsDouble-synced);
    void Update()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (!busy && !leaving && workButton && now>=nextPoll) Request("view",garden?.owner ?? "");
        if (workButton && now>=nextLabel) { nextLabel=now+1; Draw(); }
    }

    void Act()
    {
        if (garden==null) { Request("view",""); return; }
        var plot=garden.plots[selected];
        Request(string.IsNullOrEmpty(plot.seed)?"plant":garden.own?"harvest":"steal",garden.owner);
    }

    void Request(string action,string owner)
    {
        if (busy || leaving) return;
        var order=new Order{action=action,owner=owner,slot=selected};
        if (garden!=null) { order.revision=garden.plots[selected].revision; order.seed=garden.seeds[variety].id; }
        StartCoroutine(Send(order));
    }

    IEnumerator Send(Order order)
    {
        busy=true;
        Draw();
        using var req=new UnityWebRequest(Origin+"/api/mobile/herb-garden","POST");
        req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(order)));
        req.downloadHandler=new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type","application/json");
        req.SetRequestHeader("Origin",Origin);
        if (!string.IsNullOrEmpty(MobileEntry.SessionCookie)) req.SetRequestHeader("Cookie",MobileEntry.SessionCookie);
        req.timeout=10;
        yield return req.SendWebRequest();
        Garden result=null;
        try { result=JsonUtility.FromJson<Garden>(req.downloadHandler.text); } catch (ArgumentException) { }
        busy=false;
        nextPoll=Time.realtimeSinceStartupAsDouble+25;
        if(req.result==UnityWebRequest.Result.Success && result?.plots?.Length==6 && result.seeds?.Length>0)
        {
            bool changed=garden==null || garden.owner!=result.owner;
            garden=result; synced=Time.realtimeSinceStartupAsDouble;
            if(changed) selected=0;
            notice=order.action=="plant"?"Đã gieo hạt.":order.action=="harvest" || order.action=="steal"?"Đã nhận linh dược vào túi đồ.":null;
            for (int i=0;i<plants.Length;i++)
            {
                string id=garden.plots[i].seed;
                if (plants[i] && plants[i].Seed.name==id) continue;
                if (plants[i]) Destroy(plants[i].gameObject);
                plants[i]=null;
                if (string.IsNullOrEmpty(id) || !templates.TryGetValue(id,out var template)) continue;
                var copy=Instantiate(template,template.transform.parent);
                copy.Slot=i; plants[i]=copy;
                copy.gameObject.SetActive(true);
            }
            FitGarden();
        }
        else
        {
            notice=result?.error ?? "Chưa kết nối được với vườn.";
            if(order.action!="view") nextPoll=Time.realtimeSinceStartupAsDouble+1;
        }
        Draw();
    }

    void Draw()
    {
        if(!workButton) return;
        var workLabel=workButton.GetComponentInChildren<Text>();
        if(garden==null)
        {
            plantName.text="Bách Thảo Viên"; seedName.text=notice ?? "Đang tải vườn…";
            seedIcon.enabled=false; seedButton.gameObject.SetActive(false);
            workLabel.text="Tải lại"; workButton.interactable=!busy; return;
        }
        var plot=garden.plots[selected];
        bool empty=string.IsNullOrEmpty(plot.seed);
        var stock=garden.seeds[variety];
        templates.TryGetValue(empty?stock.id:plot.seed,out var model);
        var def=model?model.Seed:null;
        Inspect(def);
        string crop=def?def.displayName.Replace("Hạt ",""):"Linh dược";
        long left=Math.Max(0L,plot.ready-ServerTime);
        plantName.text=(garden.own?"Vườn tôi":garden.owner)+" · Luống "+(selected+1);
        seedName.text=notice ?? (empty ? (garden.own?crop+" ×"+stock.count+" · "+stock.hours+" giờ":"Luống trống") : crop+" · "+(left==0?"Đã chín":TimeSpan.FromSeconds(left).ToString(@"hh\:mm\:ss")));
        seedButton.gameObject.SetActive(empty && garden.own);
        seedButton.interactable=!busy;
        workLabel.text=empty?"Gieo hạt":garden.own?"Thu hoạch":"Cướp cây";
        workButton.gameObject.SetActive(garden.own || (!empty && garden.enemy));
        workButton.interactable=!busy && (empty?garden.own && stock.count>0:left==0);
    }
}