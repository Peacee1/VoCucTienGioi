using System;
using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MobileRetainerHall : MonoBehaviour
{
    public const string Hall="MonKhach", Gates="ChieuHienDai";
    internal static bool ReturnToCharacter;
    [Serializable] class Member { public int id,realm,stars,shards,cost,bonusSpeed; public string name,title,realmName; public double power,attack,hp; public bool main; public int[] equipped,enhanced; }
    [Serializable] class Gear { public int slot,tier,stored; public string name,storedItemId; }
    [Serializable] class Result { public Member[] owned; public Gear[] gear; public int revision,stones,tripId; public long now,ends,freeAt; public double partyPower; public int[] tickets; public string message,error,map; }
    [Serializable] class Command { public string action,map,identity; public int id,replace,gate,slot,tier,revision; }
    static readonly string[] Slots={"Mũ","Áo giáp","Quần giáp","Giày","Găng tay","Vũ khí"};
    static readonly string[] MapNames={"Man Hoang Thảo Nguyên","Lạc Trần Sơn Mạch","Huyền Tinh Địa Uyên","Trầm Châu Long Cung"};
    static readonly string[] MapKeys={"man-hoang","lac-tran","huyen-tinh-dia-uyen","tram-chau-long-cung"};
    static readonly Color Gold=new Color(1,.86f,.52f);
    readonly System.Collections.Generic.List<Material> materials=new System.Collections.Generic.List<Material>();
    RectTransform safe,content;
    ScrollRect scroll;
    Text feedback,timer;
    Font font;
    Result state;
    int selected,slot;
    string page="list",notice="";
    bool busy;
    int gateIndex;
    Material portal, orbit;
    float orbitPhase;
    RectTransform gateway,stage,controls;
    readonly RectTransform[] gates=new RectTransform[3], floatingRings=new RectTransform[3];
    RawImage valleyBackdrop,river;
    Material waterMaterial;
    Vector2 valleyViewSize;
    float gatePosition,dragStart;
    int swipePointer=int.MinValue;
    bool sliding;
    Vector2 lastLayout;
    Member revealed;
    bool duplicate;
    float activated;
    bool gathering;
    static readonly string[] GateNames={"Ngoại Môn","Nội Môn","Tinh Anh"};
    static readonly string[] GateOdds={"Nguyên Anh 85% · Thiên Nhân 15%","Thiên Nhân 80% · Bán Thần 20%","Bán Thần 60% · Thiên Tôn 25% · Thái Cổ 10%\nChúa Tể 4% · Vĩnh Hằng 0,9% · Vô Cực 0,1%"};
    static readonly Color[] GateColors={new Color(.2f,.9f,.78f),new Color(.36f,.68f,1),new Color(.8f,.49f,1)};
    double sync,nextUpdate;
    bool Summoning=>gameObject.scene.name==Gates;
    long Now=>state.now+(long)(Time.realtimeSinceStartupAsDouble-sync);

    void Start()
    {
        if(!Camera.main){var cam=new GameObject("Camera",typeof(Camera)).GetComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.03f,.1f,.12f);cam.cullingMask=0;}
        font=GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-Bold")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(!EventSystem.current)new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        var canvas=new GameObject("Môn Khách",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(480,850);scaler.matchWidthOrHeight=.5f;
        var root=(RectTransform)canvas.transform;
        var bg=Node(root,"Phong cảnh"); Stretch(bg);
        var image=bg.gameObject.AddComponent<RawImage>();image.texture=GameResources.Load<Texture2D>(Summoning?"MonKhach/Sprites/ChieuHienDai/ChieuHienDaiValley":"LinhCan/Sprites/UnifiedBackground");
        image.color=Summoning?new Color(.52f,.64f,.66f):new Color(.48f,.56f,.59f);image.raycastTarget=false;
        if(Summoning)
        {
            valleyBackdrop=image;
            var riverRect=Node(root,"Dòng suối");Stretch(riverRect);riverRect.SetAsFirstSibling();
            river=riverRect.gameObject.AddComponent<RawImage>();
            river.raycastTarget=false;river.color=image.color;
            waterMaterial=new Material(Resources.Load<Shader>("MonKhach/Shaders/ChieuHienDai/ValleyWater"));river.material=waterMaterial;
            PlaceValley();
        }
        if(image.texture && !Summoning){var fit=bg.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=(float)image.texture.width/image.texture.height;}
        safe=Node(root,"Safe Area");Stretch(safe);safe.gameObject.AddComponent<MobileSafeArea>();
        var header=Node(safe,"Header");Band(header,1,0,64);
        var title=Label(header,Summoning?"Chiêu Hiền Đài":"Môn Khách",30);Stretch(title.rectTransform);title.color=Gold;
        var back=ButtonAt(header,"Quay lại",Back);back.anchorMin=back.anchorMax=new Vector2(0,.5f);back.pivot=new Vector2(0,.5f);back.sizeDelta=new Vector2(84,35);back.anchoredPosition=new Vector2(6,0);
        var foot=Node(safe,"Thông báo");Band(foot,0,0,54);
        feedback=Label(foot,"Đang tải…",15);Stretch(feedback.rectTransform);
        if(Summoning)
        {
            content=Node(safe,"Chiêu Hiền Đài");Stretch(content);
            content.offsetMin=new Vector2(6,52);content.offsetMax=new Vector2(-6,-62);
            Send("view");return;
        }
        var viewport=Node(safe,"Viewport");Stretch(viewport);viewport.offsetMin=new Vector2(12,56);viewport.offsetMax=new Vector2(-12,-66);
        viewport.gameObject.AddComponent<Image>().color=new Color(0,.07f,.08f,.65f);viewport.gameObject.AddComponent<RectMask2D>();
        scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.viewport=viewport;
        content=Node(viewport,"Content");content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;
        var group=content.gameObject.AddComponent<VerticalLayoutGroup>();group.spacing=7;group.padding=new RectOffset(12,12,12,16);
        group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandHeight=false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=content;
        Send("view");
    }
    static RectTransform Node(Transform parent,string name){var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.SetParent(parent,false);return r;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    static void Band(RectTransform r,float anchor,float y,float height){r.anchorMin=new Vector2(0,anchor);r.anchorMax=new Vector2(1,anchor);r.pivot=new Vector2(.5f,anchor);r.sizeDelta=new Vector2(0,height);r.anchoredPosition=new Vector2(0,y);}
    Text Label(Transform parent,string value,int size) => Label(parent,value,size,font);
    static Text Label(Transform parent,string value,int size,Font font)
    {
        var r=Node(parent,"Chữ");var t=r.gameObject.AddComponent<MobileSharpText>();t.font=font;t.text=value;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.raycastTarget=false;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=12;t.resizeTextMaxSize=size;return t;
    }
    static void Height(RectTransform r,int h){var e=r.gameObject.AddComponent<LayoutElement>();e.minHeight=e.preferredHeight=h;}
    Text Line(string value,int h=34){var t=Label(content,value,19);Height(t.rectTransform,h);return t;}
    RectTransform ButtonAt(Transform parent,string title,UnityEngine.Events.UnityAction click)
    {
        var r=Node(parent,title);var img=r.gameObject.AddComponent<Image>();img.color=new Color(.08f,.24f,.25f);
        var outline=r.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.65f,.47f,.21f);outline.effectDistance=new Vector2(1,-1);
        var b=r.gameObject.AddComponent<Button>();b.targetGraphic=img;b.onClick.AddListener(click);
        var t=Label(r,title,18);Stretch(t.rectTransform);t.color=Gold;return r;
    }
    void Action(string title,UnityEngine.Events.UnityAction click,bool enabled=true){var r=ButtonAt(content,title,click);Height(r,44);r.GetComponent<Button>().interactable=enabled;}
    void Back()
    {
        if(busy)return;
        if(Summoning){SceneManager.LoadScene(Hall);return;}
        if(page!="list"){Navigate(page=="detail"?"list":"detail");return;}
        ReturnToCharacter=true;SceneManager.LoadScene(MobileServantArea.SceneName);
    }
    void Navigate(string next){page=next;notice="";Render();scroll.verticalNormalizedPosition=1;}
    void Send(string action,int gate=0,int tier=0,string identity="",int replace=0,string map="")
    {
        if(busy)return;
        StartCoroutine(Post(new Command{action=action,id=selected,revision=state?.revision??0,gate=gate,slot=slot,tier=tier,identity=identity,replace=replace,map=map}));
    }
    IEnumerator Post(Command cmd)
    {
        busy=true;
        bool drawing=cmd.action=="draw";
        feedback.text=drawing?"Linh khí đang hội tụ…":"Đang tải…";
        if(drawing)
        {
            activated=Time.unscaledTime;
            gathering=true;
            portal.SetFloat("_Charge",0);
        }
        using var r=new UnityWebRequest("https://tutienonline.peacee1.io.vn/api/mobile/retainers","POST");
        r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(cmd)));r.downloadHandler=new DownloadHandlerBuffer();r.timeout=12;
        r.SetRequestHeader("Content-Type","application/json");r.SetRequestHeader("Origin","https://tutienonline.peacee1.io.vn");
        if(!string.IsNullOrEmpty(MobileEntry.SessionCookie))r.SetRequestHeader("Cookie",MobileEntry.SessionCookie);
        yield return r.SendWebRequest();
        Result result=null;try{result=JsonUtility.FromJson<Result>(r.downloadHandler.text);}catch(ArgumentException){}
        if(drawing && r.result==UnityWebRequest.Result.Success)
        {
            while(Time.unscaledTime-activated<1.35f)yield return null;
        }
        gathering=false;
        busy=false;
        if(r.result==UnityWebRequest.Result.Success && result?.owned!=null)
        {
            if(drawing)
            {
                revealed=result.owned.FirstOrDefault(member=>!state.owned.Any(old=>old.id==member.id));
                duplicate=revealed==null;
                if(duplicate)revealed=result.owned.FirstOrDefault(member=>state.owned.Any(old=>old.id==member.id && member.shards>old.shards));
            }
            state=result;sync=Time.realtimeSinceStartupAsDouble;
            if(cmd.action!="view")notice=result.message;
            if(cmd.action=="send" || cmd.action=="main")page="detail";
        }
        else {notice=result?.error??"Chưa kết nối được máy chủ.";if(cmd.action!="view"){Send("view");yield break;}}
        Render();
        if(drawing && revealed!=null && gateway)
        {
            busy=true;
            var group=gateway.gameObject.AddComponent<CanvasGroup>();
            float start=Time.unscaledTime;
            while(Time.unscaledTime-start<1.1f)
            {
                float elapsed=(Time.unscaledTime-start)/1.1f;
                portal.SetFloat("_Reveal",elapsed);
                float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.78f,elapsed));
                gateway.anchoredPosition=Vector2.down*((1-t)*gateway.rect.height*.12f);
                group.alpha=t;gateway.localScale=Vector3.one*Mathf.Lerp(.75f,1,t);
                yield return null;
            }
            group.alpha=1;gateway.anchoredPosition=Vector2.zero;gateway.localScale=Vector3.one;
            portal.SetFloat("_Reveal",-1);busy=false;
        }
    }
    void Render()
    {
        for(int i=content.childCount-1;i>=0;i--){var g=content.GetChild(i).gameObject;g.SetActive(false);Destroy(g);}
        foreach(var material in materials)Destroy(material);materials.Clear();timer=null;feedback.text=notice;
        if(state==null){if(Summoning)Band(ButtonAt(content,"Tải lại",()=>Send("view")),.5f,0,46);else Action("Tải lại",()=>Send("view"));return;}
        if(Summoning){Portals();return;}
        var main=state.owned.Where(r=>r.main).ToArray();
        if(page=="list")
        {
            Line($"Đội hình {main.Length}/3   ·   +{state.partyPower:N0} lực chiến").color=Gold;
            if(state.tripId!=0)timer=Line("");
            Action("Đến Chiêu Hiền Đài",()=>SceneManager.LoadScene(Gates));
            if(state.owned.Length==0)Line("Đến Chiêu Hiền Đài để mời môn khách đầu tiên.",52);
            foreach(var r in state.owned.OrderByDescending(x=>x.main))
                Action($"{(r.main?"◆ ":"")}{r.name}   ·   {r.realmName}   ·   {r.stars}★",()=>{selected=r.id;Navigate("detail");});
            return;
        }
        var m=state.owned.First(r=>r.id==selected);
        Line(m.name+"  ·  "+m.title).color=Gold;
        if(page=="maps"){for(int i=0;i<MapKeys.Length;i++){int index=i;Action(MapNames[i],()=>Send("send",map:MapKeys[index]));}return;}
        if(page=="replace"){Line("Chọn môn khách rời đội hình");foreach(var r in main)Action(r.name,()=>Send("main",replace:r.id));return;}
        if(page=="gear")
        {
            Line(Slots[slot]+"   ·   Cường hóa +"+m.enhanced[slot]);
            if(m.equipped[slot]>0){Action("Tháo về túi đồ",()=>Send("unequip"));Action($"Cường hóa · 1 đá (có {state.stones})",()=>Send("enhance"),state.stones>0);}
            foreach(var gear in state.gear.Where(g=>g.slot==slot))Action("Lắp "+gear.name+"   ×"+gear.stored,()=>Send("equip",tier:gear.tier,identity:gear.storedItemId));
            if(!state.gear.Any(g=>g.slot==slot))Line("Túi đồ chưa có món trống cho ô này.");
            return;
        }
        var art=Node(content,"Chân dung");Height(art,110);
        var portrait=Node(art,"Sprite").gameObject.AddComponent<RawImage>();
        portrait.texture=Portrait(m);
        portrait.enabled=portrait.texture;
        if(portrait.texture)portrait.rectTransform.sizeDelta=new Vector2(110f*portrait.texture.width/portrait.texture.height,110);
        AttachIdle(portrait,m);
        Line($"{m.realmName} · {m.stars}★ · LC {m.power:N0}\nCông {m.attack:N0}   ·   Máu {m.hp:N0}   ·   Tốc chạy +{m.bonusSpeed}%",60);
        Action($"Tăng sao   ·   {m.shards}/{m.cost} mảnh",()=>Send("star"),m.shards>=m.cost);
        Action(m.main?"Rời đội hình chính":"Vào đội hình chính",()=>{if(!m.main&&main.Length>=3)Navigate("replace");else Send(m.main?"reserve":"main");});
        if(state.tripId!=0)timer=Line("");
        Action("Phái đi lịch luyện",()=>Navigate("maps"),m.main&&state.tripId==0);
        for(int i=0;i<Slots.Length;i++){int k=i;Action(Slots[k]+(m.equipped[k]>0?$" · Bậc {m.equipped[k]}  +{m.enhanced[k]}":" · Ô trống"),()=>{slot=k;Navigate("gear");});}
    }
    void AttachIdle(RawImage portrait,Member member)
    {
        var art = LayeredArt(member);
        if (art != null)
        {
            BindLayeredPortrait(portrait, art, font);
            return;
        }
        if(member.name!="Diệp Tiểu Mãn")return;
        var prefab=Resources.Load<GameObject>("MonKhach/Prefabs/DiepTieuMan/DiepTieuManIdle");
        if(!prefab)return;
        var rig=Instantiate(prefab,portrait.rectTransform,false);
        var motion=rig.GetComponent<RetainerFlightMotion>();
        if(motion)motion.enabled=false;
        var wheel=rig.transform.Find("Pháp luân").GetComponent<SpriteRenderer>();
        var plate=rig.transform.Find("Bảng tên").GetComponent<SpriteRenderer>();
        wheel.enabled=plate.enabled=false;
        rig.GetComponentInChildren<TextMesh>().GetComponent<MeshRenderer>().enabled=false;
        var ring=Node(portrait.rectTransform,"Pháp luân").gameObject.AddComponent<Image>();
        wheel.GetComponent<RetainerWheelSpin>().enabled=false;
        ring.gameObject.AddComponent<RetainerWheelSpin>();
        ring.sprite=wheel.sprite;ring.preserveAspect=true;ring.raycastTarget=false;
        ring.rectTransform.anchorMin=new Vector2(.10f,.22f);
        ring.rectTransform.anchorMax=new Vector2(.90f,.99f);
        ring.rectTransform.offsetMin=ring.rectTransform.offsetMax=Vector2.zero;
        var swords=rig.GetComponentInChildren<RetainerSwordFormation>();
        if(swords)swords.BindPortrait(portrait.rectTransform,rig.transform.Find("BodyAndTiedHair").GetComponent<SpriteRenderer>().sprite);
        foreach(var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r=>r.sortingOrder))
        {
            var sprite=renderer.GetComponent<SpriteRenderer>().sprite;
            renderer.forceRenderingOff=true;
            var layer=Node(portrait.rectTransform,renderer.name);
            Stretch(layer);
            layer.gameObject.AddComponent<RetainerPortraitSkinImage>().Bind(renderer,sprite);
        }
        var badge=Node(portrait.rectTransform,"Bảng tên").gameObject.AddComponent<Image>();
        badge.sprite=plate.sprite;badge.raycastTarget=false;
        badge.rectTransform.anchorMin=new Vector2(.05f,.88f);
        badge.rectTransform.anchorMax=new Vector2(.95f,1.05f);
        badge.rectTransform.offsetMin=badge.rectTransform.offsetMax=Vector2.zero;
        var name=Label(badge.transform,member.name,16);
        Stretch(name.rectTransform);name.color=Gold;name.resizeTextMinSize=8;
        portrait.enabled=false;
    }

    const string TongYenHongArt = "TongYenHong/TongYenHong";

    const string OnChiLanArt = "OnChiLan/OnChiLan";

    static string LayeredArt(Member member)
    {
        if (member.id == 6) return OnChiLanArt;
        if (member.id == 9) return TongYenHongArt;
        if (member.name == "Tống Quân Uyển")
            return "TongQuanUyen/TongQuanUyen";
        return null;
    }

    internal static void BindLayeredPortrait(RawImage portrait, string art, Font font)
    {
        var prefab = Resources.Load<GameObject>("MonKhach/Prefabs/" + art + "Idle");
        if (!prefab) return;
        var rig = Instantiate(prefab, portrait.transform, false);
        rig.GetComponent<RetainerFlightMotion>().enabled = false;
        var parts = rig.GetComponentsInChildren<SpriteRenderer>().OrderBy(r => r.sortingOrder).ToArray();
        var icons = new RectTransform[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            var layer = Node(portrait.transform, part.name);
            icons[i] = layer;
            if (part.TryGetComponent<SkinnedMeshRenderer>(out var skin))
            {
                skin.forceRenderingOff = true;
                layer.gameObject.AddComponent<RetainerPortraitSkinImage>().Bind(skin, part.sprite);
            }
            else
            {
                var image = layer.gameObject.AddComponent<Image>();
                image.sprite = part.sprite;
                image.raycastTarget = false;
                image.color = part.color;
            }
            part.forceRenderingOff = true;
            if (part.name == "Bảng tên")
            {
                var label = Label(layer, rig.GetComponentInChildren<TextMesh>().text, 18,font);
                Stretch(label.rectTransform);
                label.resizeTextMinSize = 6;
                label.color = Gold;
            }
        }
        rig.GetComponentInChildren<TextMesh>().GetComponent<MeshRenderer>().forceRenderingOff = true;
        rig.AddComponent<RetainerLayerPortrait>().Bind(portrait.rectTransform, parts, icons);
        portrait.enabled = false;
    }

    static Texture2D Portrait(Member member)
    {
        var art = LayeredArt(member);
        if (art != null) return Resources.Load<Texture2D>("MonKhach/Sprites/" + art);
        if(member.name=="Diệp Tiểu Mãn")
            return Resources.Load<Texture2D>("MonKhach/Sprites/DiepTieuMan/DiepTieuMan");
        return GameResources.Load<Texture2D>(CultivationAppearances.ResourcePath((member.id%2)*2,member.realm));
    }

    void Portals()
    {
        stage=Node(content,"Sân triệu hồi");Stretch(stage);
        stage.gameObject.AddComponent<Image>().color=Color.clear;
        stage.gameObject.AddComponent<RectMask2D>();
        var gestures=stage.gameObject.AddComponent<EventTrigger>();
        void DragEvent(EventTriggerType type,Action<PointerEventData> callback)
        {
            var entry=new EventTrigger.Entry{eventID=type};
            entry.callback.AddListener(data=>callback((PointerEventData)data));gestures.triggers.Add(entry);
        }
        DragEvent(EventTriggerType.BeginDrag,e=>{
            if(busy||sliding||swipePointer!=int.MinValue)return;
            swipePointer=e.pointerId;dragStart=LocalX(e);
        });
        DragEvent(EventTriggerType.Drag,e=>{
            if(e.pointerId!=swipePointer)return;
            gatePosition=Mathf.Clamp(gateIndex+(dragStart-LocalX(e))/Mathf.Max(1,stage.rect.width),0,2);
            PlaceGates();
        });
        DragEvent(EventTriggerType.EndDrag,e=>{
            if(e.pointerId!=swipePointer)return;
            swipePointer=int.MinValue;
            float delta=gatePosition-gateIndex;
            int next=Mathf.Clamp(gateIndex+(Mathf.Abs(delta)>.12f?(int)Mathf.Sign(delta):0),0,2);
            StartCoroutine(Glide(next));
        });
        var art=Resources.Load<Texture2D>("MonKhach/Sprites/ChieuHienDai/ChieuHienDaiGate");
        var shader=Resources.Load<Shader>("MonKhach/Shaders/ChieuHienDai/RetainerPortal");
        var orbitShader=Resources.Load<Shader>("MonKhach/Shaders/ChieuHienDai/RetainerGateOrbit");
        gateway=null;
        for(int i=0;i<gates.Length;i++)
        {
            int index=i;
            var court=gates[i]=Node(stage,GateNames[i]);
            var floating=floatingRings[i]=Node(court,"Cổng lơ lửng");Stretch(floating);
            var aura=Node(floating,"Quỹ đạo linh khí");Stretch(aura);
            // Center all orbital effects on the painted aperture, offset inside the source sprite.
            aura.anchorMin=new Vector2(-.09f,-.0765f);aura.anchorMax=new Vector2(1.07f,1.0835f);
            aura.offsetMin=aura.offsetMax=Vector2.zero;
            var orbitImage=aura.gameObject.AddComponent<RawImage>();
            orbitImage.raycastTarget=false;
            var orbitMat=new Material(orbitShader);materials.Add(orbitMat);
            orbitMat.SetColor("_Tint",GateColors[i]);orbitImage.material=orbitMat;
            orbitMat.SetFloat("_Phase",orbitPhase);
            if(i==gateIndex)orbit=orbitMat;
            var rim=Node(floating,"Vòng ngọc");Stretch(rim);
            var image=rim.gameObject.AddComponent<RawImage>();image.texture=art;image.raycastTarget=false;
            var aperture=Node(floating,"Mặt cổng");aperture.SetAsFirstSibling();
            aperture.anchorMin=new Vector2(.092f,.105f);aperture.anchorMax=new Vector2(.888f,.902f);
            aperture.offsetMin=aperture.offsetMax=Vector2.zero;
            var surface=aperture.gameObject.AddComponent<RawImage>();
            var mat=new Material(shader);materials.Add(mat);surface.material=mat;mat.SetColor("_Tint",GateColors[i]);
            if(i==gateIndex)portal=mat;
            var trigger=aperture.gameObject.AddComponent<Button>();
            trigger.targetGraphic=surface;trigger.transition=Selectable.Transition.None;
            trigger.onClick.AddListener(()=>{
                if(busy||sliding||swipePointer!=int.MinValue)return;
                if(index!=gateIndex){StartCoroutine(Glide(index));return;}
                if(revealed!=null){revealed=null;notice="";Render();return;}
                if((gateIndex!=0 || Now<state.freeAt) && state.tickets[gateIndex]==0)
                {feedback.text="Cần 1 vé "+GateNames[gateIndex]+" để chiêu mộ.";return;}
                Send("draw",gate:gateIndex);
            });
            if(i!=gateIndex||revealed==null)continue;
            gateway=Node(aperture,"Môn khách xuất hiện");Stretch(gateway);
            var avatar=Node(gateway,"Chân dung").gameObject.AddComponent<RawImage>();Stretch(avatar.rectTransform);
            avatar.texture=Portrait(revealed);
            avatar.raycastTarget=false;avatar.enabled=avatar.texture;
            if(avatar.texture){var aspect=avatar.gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;aspect.aspectRatio=(float)avatar.texture.width/avatar.texture.height;}
            AttachIdle(avatar,revealed);
        }
        controls=Node(content,"Chọn cổng");controls.gameObject.AddComponent<Image>().color=new Color(.035f,.095f,.11f,.91f);
        gatePosition=gateIndex;LayoutGateScene();
        var heading=Label(controls,revealed==null?GateNames[gateIndex]:revealed.name,27);
        Band(heading.rectTransform,0,115,39);heading.color=Gold;
        string freeOrTicket=gateIndex==0 && Now>=state.freeAt?"Lượt miễn phí":"1 vé · Đang có "+state.tickets[gateIndex];
        var hint=Label(controls,revealed==null?"Chạm để chiêu mộ · "+freeOrTicket:
            revealed.realmName+(duplicate?" · Nhận 10 mảnh":" · Đã chiêu mộ"),17);
        Band(hint.rectTransform,0,85,32);
        var odds=Label(controls,GateOdds[gateIndex],14);Band(odds.rectTransform,0,43,41);
        for(int i=0;i<GateNames.Length;i++)
        {
            int index=i;
            var tab=ButtonAt(controls,GateNames[i],()=>{if(!busy&&!sliding&&swipePointer==int.MinValue&&gateIndex!=index)StartCoroutine(Glide(index));});
            tab.anchorMin=new Vector2(i/3f,0);tab.anchorMax=new Vector2((i+1)/3f,0);
            tab.offsetMin=new Vector2(4,0);tab.offsetMax=new Vector2(-4,40);
            var ticket=Node(tab,"Vé "+GateNames[i]).gameObject.AddComponent<RawImage>();
            string ticketIcon=new[]{"RetainerOuterTicket","RetainerInnerTicket","RetainerEliteTicket"}[i];
            ticket.texture=Resources.Load<Texture2D>("MonKhach/Sprites/Tickets/"+ticketIcon);
            ticket.raycastTarget=false;
            ticket.rectTransform.anchorMin=ticket.rectTransform.anchorMax=new Vector2(0,.5f);
            ticket.rectTransform.pivot=new Vector2(0,.5f);ticket.rectTransform.sizeDelta=new Vector2(26,26);
            ticket.rectTransform.anchoredPosition=new Vector2(3,0);
            tab.GetComponentInChildren<Text>().rectTransform.offsetMin=new Vector2(29,0);
            tab.GetComponent<Image>().color=gateIndex==i?new Color(.14f,.32f,.32f):new Color(.04f,.12f,.14f);
        }
        if(string.IsNullOrEmpty(notice))feedback.text="Vuốt ngang để đổi cổng";
        if(revealed!=null)feedback.text="Chạm vào cổng để tiếp tục";
        else if(gateIndex==0 && Now<state.freeAt && string.IsNullOrEmpty(notice))timer=feedback;
    }
    float LocalX(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,e.position,e.pressEventCamera,out var point);
        return point.x;
    }
    IEnumerator Glide(int next)
    {
        sliding=true;
        float from=gatePosition;
        for(float t=0;t<1;t+=Time.unscaledDeltaTime/.32f)
        {
            gatePosition=Mathf.Lerp(from,next,Mathf.SmoothStep(0,1,t));PlaceGates();yield return null;
        }
        sliding=false;gatePosition=next;
        if(next==gateIndex){PlaceGates();yield break;}
        gateIndex=next;revealed=null;notice="";Render();
    }
    void LayoutGateScene()
    {
        lastLayout=content.rect.size;
        bool wide=lastLayout.x>lastLayout.y*1.18f;
        controls.anchorMin=wide?new Vector2(.61f,.5f):Vector2.zero;
        controls.anchorMax=wide?new Vector2(1,.5f):Vector2.right;
        controls.offsetMin=new Vector2(4,wide?-80:0);controls.offsetMax=new Vector2(-4,wide?80:160);
        stage.anchorMax=new Vector2(wide?.60f:1,1);
        stage.offsetMin=new Vector2(0,wide?0:164);stage.offsetMax=Vector2.zero;
        PlaceGates();
    }
    void PlaceValley()
    {
        if(valleyBackdrop && valleyBackdrop.texture)
        {
            var view=valleyBackdrop.rectTransform.rect;
            if(view.width>0 && view.height>0)
            {
                float cropRatio=(view.width/view.height)*valleyBackdrop.texture.height/valleyBackdrop.texture.width;
                float uvWidth=Mathf.Min(1,cropRatio)*.96f, uvHeight=uvWidth/cropRatio;
                float pan=.5f+(gatePosition-1)*.12f;
                valleyViewSize=view.size;
                river.uvRect=valleyBackdrop.uvRect=new Rect((1-uvWidth)*pan,(1-uvHeight)*.5f,uvWidth,uvHeight);
            }
        }
    }
    void PlaceGates()
    {
        PlaceValley();
        var size=stage.rect.size;
        if(size.x<=0||size.y<=0)return;
        var tex=floatingRings[0].Find("Vòng ngọc").GetComponent<RawImage>().texture;
        float ratio=(float)tex.width/tex.height;
        float w=Mathf.Min(size.x*.88f,size.y*.85f*ratio);
        for(int i=0;i<gates.Length;i++)
        {
            var gate=gates[i];float offset=i-gatePosition;
            gate.sizeDelta=new Vector2(w,w/ratio);
            gate.anchoredPosition=new Vector2(offset*size.x,-Mathf.Min(1,Mathf.Abs(offset))*size.y*.025f);
            // Slide and scale uniformly so the circular frame stays face-on.
            gate.localScale=Vector3.one*Mathf.Lerp(1,.83f,Mathf.Clamp01(Mathf.Abs(offset)));
        }
    }
    void LateUpdate()
    {
        if(valleyBackdrop && valleyViewSize!=valleyBackdrop.rectTransform.rect.size)PlaceValley();
        if(!stage || !controls)return;
        if(lastLayout!=content.rect.size)LayoutGateScene();
        if(gathering && portal)portal.SetFloat("_Charge",Mathf.Clamp01((Time.unscaledTime-activated)/1.35f));
        float charge=gathering?Mathf.SmoothStep(0,1,(Time.unscaledTime-activated)/1.35f):0;
        float reveal=busy && revealed!=null && portal?Mathf.Clamp01(1-portal.GetFloat("_Reveal")):0;
        float intensity=Mathf.Max(charge,reveal);
        orbitPhase=Mathf.Repeat(orbitPhase+Time.unscaledDeltaTime*(.32f+1.45f*intensity),2*Mathf.PI);
        if(orbit){orbit.SetFloat("_Phase",orbitPhase);orbit.SetFloat("_Intensity",intensity);}
        float phase=Time.unscaledTime*1.35f;
        for(int i=0;i<floatingRings.Length;i++)
        {
            float amplitude=Mathf.Min(7f,gates[i].rect.height*.014f);
            floatingRings[i].anchoredPosition=Vector2.up*(amplitude*Mathf.Sin(phase+i*.7f));
        }
    }
    void Update()
    {
        if(busy||sliding||swipePointer!=int.MinValue||state==null||Time.realtimeSinceStartupAsDouble<nextUpdate)return;
        nextUpdate=Time.realtimeSinceStartupAsDouble+1;
        if(timer){long end=Summoning?state.freeAt:state.ends;long left=Math.Max(0,end-Now);
            timer.text=(Summoning?"Lượt miễn phí sau ":state.owned.FirstOrDefault(m=>m.id==state.tripId)?.name+" · "+(Array.IndexOf(MapKeys,state.map) is int index && index>=0 ? MapNames[index]:state.map)+" · ")+TimeSpan.FromSeconds(left).ToString(@"hh\:mm\:ss");
            if(left==0&&!busy){nextUpdate+=4;Send("view");}}
    }
    void OnDestroy()
    {
        foreach(var mat in materials)Destroy(mat);
        if(waterMaterial)Destroy(waterMaterial);
    }
}
