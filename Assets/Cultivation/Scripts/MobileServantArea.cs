using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.InputSystem;

public sealed class MobileServantArea : MonoBehaviour
{
    public const string SceneName="KhuTapDich";
    [Serializable] public class Profile
    {
        public string sect;
        public DiscipleState character;
        public double power;
        public bool HasServerPower => power > 0 && !double.IsInfinity(power);
        public string PowerText => HasServerPower ? FormatPower(power) : "—";
    }
    public static Profile CurrentProfile;
    const int CultivatorSortingOrder=12000;
    MobileGameMenus menus;Transform player;SpriteRenderer body;Camera cam;Text status;
    readonly Vector2 ground=Vector2.zero;Material material;readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
    Transform caveBackground;
    RawImage avatarImage;
    bool focused;
    int focusEnteredFrame;
    Vector3 homeCamera=new Vector3(0,14,-18);
    float homeZoom=8.5f;
    Canvas returnCanvas;
    readonly List<Canvas> hiddenUi=new List<Canvas>();
    readonly List<RaycastResult> focusUiHits = new();
    const float ProfilePollSeconds=10f;
    readonly MobileXpPresentation xpPresentation=new MobileXpPresentation();
    bool reloading;
    TextMeshPro xpLabel;
    readonly List<UnityEngine.Object> characterOwned=new List<UnityEngine.Object>();
    TMP_FontAsset xpFont;
    Coroutine powerTween;
    double displayedPower, powerTarget;
    static string FormatPower(double value) =>
        value.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    bool powerInitialized;
    void OnEnable()
    {
        // Reset transient focus state after Play or a script reload, never capture a zoomed camera as home.
        cam=Camera.main;if(!cam)return;
        homeCamera=new Vector3(0,14,-18);homeZoom=8.5f;
        cam.transform.position=homeCamera;cam.transform.rotation=Quaternion.Euler(35,0,0);
        cam.orthographic=true;cam.orthographicSize=homeZoom;cam.fieldOfView=60;
        focused=false;
        foreach(var canvas in hiddenUi)if(canvas)canvas.enabled=true;
        hiddenUi.Clear();
        var oldReturn=GameObject.Find("Focus Return");if(oldReturn){returnCanvas=oldReturn.GetComponent<Canvas>();if(returnCanvas)returnCanvas.enabled=false;}
        var background=GameObject.Find("Cave Background");
        if(background)
        {
            caveBackground=background.transform;caveBackground.SetParent(cam.transform,false);
            caveBackground.localPosition=new Vector3(0,0,40);caveBackground.localRotation=Quaternion.identity;
            FitCaveBackground();
        }
    }
    void SetPower(double target,bool animate)
    {
        var go=GameObject.Find("Combat Power Value");if(!go)return;
        var label=go.GetComponent<Text>();if(!label)return;
        if(target<=0||double.IsNaN(target)||double.IsInfinity(target))
        {
            if(powerTween!=null){StopCoroutine(powerTween);powerTween=null;}
            powerInitialized=false;
            label.text="—";
            return;
        }
        if(powerInitialized&&animate&&target==powerTarget)return;
        powerTarget=target;
        if(powerTween!=null){StopCoroutine(powerTween);powerTween=null;}
        if(!powerInitialized||!animate){displayedPower=target;powerInitialized=true;label.text=FormatPower(target);return;}
        powerTween=StartCoroutine(AnimatePower(label,target));
    }
    IEnumerator AnimatePower(Text label,double target)
    {
        double from=displayedPower;float elapsed=0;
        while(elapsed<2f)
        {
            elapsed+=Time.unscaledDeltaTime;
            displayedPower=from+(target-from)*Mathf.Clamp01(elapsed/2f);
            if(!label)yield break;
            label.text=FormatPower(displayedPower);
            yield return null;
        }
        displayedPower=target;
        if(label)label.text=FormatPower(target);
        powerTween=null;
    }
    void FitCaveBackground()
    {
        if(!cam)return;
        if(!caveBackground)caveBackground=cam.transform.Find("Cave Background");
        if(!caveBackground)return;
        if(!cam.orthographic)return;
        float height=cam.orthographicSize*2;
        float scale=Mathf.Max(height,height*cam.aspect/(3f/4f));
        caveBackground.localScale=new Vector3(scale*.75f,scale,1);
    }
    IEnumerator Start()
    {
        Screen.orientation=ScreenOrientation.Portrait;cam=Camera.main;
        FitCaveBackground();
        // The saved scene defines the tilted 2.5D camera and horizontal courtyard.
        material=new Material(Shader.Find("Sprites/Default"));owned.Add(material);BuildControls();
        if(CurrentProfile==null){yield return ReloadProfile();}
        if(CurrentProfile?.character==null){status.text="Hãy đăng nhập và liên kết nhân vật trước.";yield break;}
        BuildCharacter(CurrentProfile);status.text="SÂN VIỆN TU TIÊN · "+CurrentProfile.character.displayName;
        StartCoroutine(PresentConfirmedXp());
        while(true){yield return new WaitForSecondsRealtime(ProfilePollSeconds);if(Application.isFocused)yield return ReloadProfile();}
    }
    void OnApplicationFocus(bool hasFocus)
    {
        if(hasFocus&&player&&!reloading)StartCoroutine(ReloadProfile());
    }

    // Shared by the courtyard poll and menu mutations; concurrent callers join one request.
    public IEnumerator ReloadProfile()
    {
        if(reloading)
        {
            float deadline=Time.realtimeSinceStartup+22;
            while(reloading&&Time.realtimeSinceStartup<deadline)yield return null;
            yield break;
        }
        reloading=true;
        try
        {
            using(var req=UnityWebRequest.Get("https://tutienonline.peacee1.io.vn/api/mobile/character"))
            {
                string session=MobileEntry.SessionCookie;
                if(!string.IsNullOrEmpty(session))req.SetRequestHeader("Cookie",session);
                req.timeout=20;
                yield return req.SendWebRequest();
                if(session!=MobileEntry.SessionCookie)yield break;
                if(req.responseCode==401){SceneManager.LoadScene("MobileEntry");yield break;}
                if(req.result!=UnityWebRequest.Result.Success)
                {if(status)status.text="Chưa đồng bộ được nhân vật. Đang thử lại…";yield break;}
                Profile fresh=null;
                try{fresh=JsonUtility.FromJson<Profile>(req.downloadHandler.text);}catch(ArgumentException){}
                if(fresh?.character==null||!fresh.character.IsValid()||
                   (fresh.sect!="linhkhe"&&fresh.sect!="huyetkhe"&&fresh.sect!="dankhe"))yield break;
                xpPresentation.Observe(fresh.character.mobileEarnedXp,Time.realtimeSinceStartupAsDouble);
                SetPower(fresh.power,true);
                var realm=GameObject.Find("HUD Realm");if(realm)realm.GetComponent<Text>().text=fresh.character.Rank;
                bool changed=VisualKey(fresh)!=VisualKey(CurrentProfile);
                CurrentProfile=fresh;
                if(player&&(changed||VisualKey(fresh)!=renderedVisual))BuildCharacter(fresh);
            }
        }
        finally{reloading=false;}
    }
    IEnumerator PresentConfirmedXp()
    {
        if(CurrentProfile?.character!=null)
            xpPresentation.Observe(CurrentProfile.character.mobileEarnedXp,Time.realtimeSinceStartupAsDouble);
        while(true)
        {
            yield return new WaitForSecondsRealtime(2);
            // Do not spend the presentation queue while the character is obscured.
            if(!Application.isFocused||!player||(menus&&menus.IsOpen))continue;
            double amount=xpPresentation.TakePulse(2);
            if(amount>0)StartCoroutine(FloatXp(amount,CurrentProfile.sect));
        }
    }

    string renderedVisual;

    IEnumerator FloatXp(double amount,string sect)
    {
        if(!xpFont){xpFont=TMP_FontAsset.CreateFontAsset(GameResources.Load<Font>("Shared/Cultivation/Fonts/CombatPower-Brush"));owned.Add(xpFont);}
        if(!xpLabel)
        {
            xpLabel=new GameObject("EXP nhận thực tế",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            owned.Add(xpLabel.gameObject);
        }
        var label=xpLabel;label.gameObject.SetActive(true);
        label.font=xpFont;label.text="+"+amount.ToString("0.#")+" EXP";label.fontSize=3;label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(5,.6f);label.sortingOrder=31000;label.transform.rotation=cam.transform.rotation;label.outlineColor=Color.black;label.outlineWidth=.15f;
        Color expColor=sect=="huyetkhe"?new Color(1f,.32f,.38f):sect=="dankhe"?new Color(.28f,1f,.68f):new Color(.28f,.72f,1f);
        Vector3 start=player.position+cam.transform.up*1.7f;
        for(float elapsed=0;elapsed<1.8f;elapsed+=Time.unscaledDeltaTime){if(!label)yield break;label.transform.position=start+cam.transform.up*(elapsed*.7f);label.color=new Color(expColor.r,expColor.g,expColor.b,1-Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-.8f)/1f)));yield return null;}
        if(label)label.gameObject.SetActive(false);
    }
    static string VisualKey(Profile p)
    {
        if(p?.character==null)return "";var s=p.character;
        return p.sect+":"+s.realm+":"+s.appearance+":"+s.equippedOutfit+":"+s.wingId+":"+s.mountSet+":"+s.wheelStyle+":"+s.displayName+":"+s.equippedTitle+":"+string.Join(",",s.mountStars??Array.Empty<int>())+":"+string.Join(",",s.extraMountStars??Array.Empty<int>())+":"+string.Join(",",s.relicStyles??Array.Empty<int>());
    }
    Sprite LoadArt(string path)
    {
        var sprite=GameResources.Load<Sprite>(path);if(sprite)return sprite;
        var texture=GameResources.Load<Texture2D>(path);if(!texture)return null;
        sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100);characterOwned.Add(sprite);return sprite;
    }
    SpriteRenderer Part(Transform parent,string name,Sprite sprite,float size,int order,Vector3 position)
    {
        var sr=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();sr.transform.SetParent(parent,false);sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingOrder=order;sr.transform.localPosition=position;
        if(sprite)sr.transform.localScale=Vector3.one*(size/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));return sr;
    }
    void BuildCharacter(Profile data)
    {
        renderedVisual=VisualKey(data);
        if(avatarImage)
        {
            var avatarRoot=avatarImage.transform.parent;
            var backdrop=avatarRoot.Find("Sect Avatar Background");
            var background=backdrop?backdrop.GetComponent<Image>():null;if(background){background.raycastTarget=false;
            background.color=data.sect=="huyetkhe"?new Color(.30f,.045f,.075f):data.sect=="dankhe"?new Color(.035f,.29f,.21f):new Color(.035f,.16f,.34f);}
        }
        var sectLabel=GameObject.Find("HUD Sect");if(sectLabel)sectLabel.GetComponent<Text>().text=data.sect=="huyetkhe"?"Huyết Khê Tông":data.sect=="dankhe"?"Đan Khê Tông":"Linh Khê Tông";
        var handle=GameObject.Find("HUD Name");if(handle)handle.GetComponent<Text>().text=data.character.displayName;
        var realmLabel=GameObject.Find("HUD Realm");if(realmLabel)realmLabel.GetComponent<Text>().text=data.character.Rank;

        SetPower(data.power,powerInitialized);
        if(player)Destroy(player.gameObject);
        foreach(var asset in characterOwned)if(asset)Destroy(asset);
        characterOwned.Clear();
        player=new GameObject("Nhân vật · "+data.character.displayName).transform;var s=data.character;
        string path="Mobile/Characters/"+(data.sect=="huyetkhe"?"HuyetKhe/HuyetKhe-":data.sect=="dankhe"?"DanKhe/DanKhe-":"LinhKhe/LinhKhe-")+(s.Gender==0?"Male":"Female")+(data.sect=="huyetkhe"||data.sect=="dankhe"?"":"-LuyenKhi");
        body=Part(player,"Tu sĩ",CultivationAppearances.Outfit(s)??LoadArt(path),1.75f,CultivatorSortingOrder,Vector3.up*.8f);
        if(avatarImage&&body.sprite)
        {
            var sprite=body.sprite;var rect=sprite.rect;var tex=sprite.texture;
            avatarImage.texture=tex;
            avatarImage.uvRect=new Rect((rect.x+rect.width*.24f)/tex.width,(rect.y+rect.height*.48f)/tex.height,rect.width*.52f/tex.width,rect.height*.52f/tex.height);
        }
        // Outdoor mobile portrait keeps its cultivation array/energy, with accessories only in the Character tab.
        MovePlayer();
        BuildCultivationFx();

    }
    void BuildCultivationFx()
    {
        string[] shaders={"LinhKheArray","LinhKheSpiritFlow"};
        for(int i=0;i<shaders.Length;i++)
        {
            var shader=GameResources.Load<Shader>("Mobile/Entry/"+shaders[i]);if(!shader)continue;
            var mat=new Material(shader);characterOwned.Add(mat);
            mat.SetColor("_Tint",CurrentProfile.sect=="huyetkhe"?new Color(1,.12f,.20f):CurrentProfile.sect=="dankhe"?new Color(.12f,1,.57f):new Color(.12f,.58f,1));
            if(i==0)mat.mainTexture=GameResources.Load<Texture2D>("Mobile/Entry/LinhKheArray-Art");
            var fx=GameObject.CreatePrimitive(PrimitiveType.Quad);fx.name=shaders[i];
            Destroy(fx.GetComponent<Collider>());fx.transform.SetParent(player,false);
            fx.transform.localPosition=i==0?new Vector3(0,-.35f,-.02f):new Vector3(0,.65f,-.03f);
            fx.transform.localScale=i==0?new Vector3(4.6f,1.24f,1):new Vector3(3.4f,2.8f,1);
            var renderer=fx.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;if(i==1){var flow=fx.AddComponent<MobileSpiritFlowPaths>();flow.Initialize(mat);flow.SetFocused(true);}renderer.sortingOrder=i==0?11990:12005;
        }
    }
    void Update()
    {
        UpdateFocus();
        FitCaveBackground();
        if(!player)return;if(menus&&menus.IsOpen)return;
        // Mobile characters remain at their assigned position; retain idle visual animation.
        MovePlayer();
    }
    void UpdateFocus()
    {
        if(!cam||!player)return;
        bool touched = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool pressed = touched || clicked;
        Vector2 point = !pressed ? Vector2.zero : touched
            ? Touchscreen.current.primaryTouch.position.ReadValue() : Mouse.current.position.ReadValue();
        bool worldPress = pressed && !(menus && menus.IsOpen) && !BlocksFocus(point);
        if(focused)
        {
            if(Time.frameCount>focusEnteredFrame&&worldPress){ExitFocus();return;}
            Vector3 center=player.position+cam.transform.up*.65f;
            float focusDistance=2.5f/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
            Vector3 desired=center-cam.transform.forward*focusDistance;
            cam.transform.position=Vector3.Lerp(cam.transform.position,desired,1-Mathf.Exp(-6*Time.unscaledDeltaTime));
            return;
        }
        cam.transform.position=Vector3.Lerp(cam.transform.position,homeCamera,1-Mathf.Exp(-7*Time.unscaledDeltaTime));
        if(!cam.orthographic&&Vector3.Distance(cam.transform.position,homeCamera)<.02f)
        {
            cam.transform.position=homeCamera;cam.orthographic=true;cam.orthographicSize=homeZoom;SetCultivationFocus(false);
            if(caveBackground){caveBackground.SetParent(cam.transform,true);caveBackground.localPosition=new Vector3(0,0,40);caveBackground.localRotation=Quaternion.identity;}
            FitCaveBackground();
        }
        if(!worldPress)return;
        if(caveBackground){var furnace=caveBackground.Find("Furnace Tap Region");if(furnace){var hitBox=furnace.GetComponent<Collider>();if(hitBox&&hitBox.Raycast(cam.ScreenPointToRay(point),out var furnaceHit,1000)){if(menus)menus.Open("Cường Hóa");return;}}}
        if(!body||!body.sprite)return;
        var bounds=body.sprite.bounds;
        Vector3 low=cam.WorldToScreenPoint(body.transform.TransformPoint(bounds.min));
        Vector3 high=cam.WorldToScreenPoint(body.transform.TransformPoint(bounds.max));
        float padding=Mathf.Max(18,Screen.height*.012f);
        var region=Rect.MinMaxRect(Mathf.Min(low.x,high.x)-padding,Mathf.Min(low.y,high.y)-padding,Mathf.Max(low.x,high.x)+padding,Mathf.Max(low.y,high.y)+padding);
        if(!region.Contains(point))return;
        if(cam.orthographic)
        {
            Vector3 center=player.position+cam.transform.up*.65f;
            float depth=Vector3.Dot(center-cam.transform.position,cam.transform.forward);
            cam.fieldOfView=2*Mathf.Atan(homeZoom/Mathf.Max(.1f,depth))*Mathf.Rad2Deg;
            if(caveBackground)
            {
                // This is a layered 2D illustration. Put the scenery at the same
                // depth as the actor before dollying, so both enlarge together.
                // Preserve orthographic screen placement and size at the switch.
                Vector3 relative=caveBackground.position-cam.transform.position;
                Vector3 lateral=relative-cam.transform.forward*Vector3.Dot(relative,cam.transform.forward);
                caveBackground.position=cam.transform.position+lateral+cam.transform.forward*depth;
                caveBackground.SetParent(null,true);
            }
            cam.orthographic=false;
        }
        focused=true;SetCultivationFocus(true);focusEnteredFrame=Time.frameCount;hiddenUi.Clear();
        foreach(var canvas in FindObjectsByType<Canvas>())if(canvas.isRootCanvas&&canvas.renderMode==RenderMode.ScreenSpaceOverlay&&canvas.enabled){hiddenUi.Add(canvas);canvas.enabled=false;}
        if(!returnCanvas){var root=GameObject.Find("Focus Return");if(root)returnCanvas=root.GetComponent<Canvas>();}
        if(!returnCanvas)return;
        returnCanvas.enabled=false;
    }
    private bool BlocksFocus(Vector2 point)
    {
        var events = EventSystem.current;
        if (!events) return false;
        focusUiHits.Clear();
        events.RaycastAll(new PointerEventData(events) { position = point }, focusUiHits);
        foreach (var hit in focusUiHits)
        {
            if (!(hit.module is GraphicRaycaster)) continue;
            var target = hit.gameObject;
            if (target.GetComponentInParent<Selectable>() || target.GetComponentInParent<ScrollRect>()
                || target.GetComponentInParent<MobileUIPanelMotion>()) return true;
        }
        return false;
    }
    void SetCultivationFocus(bool value)
    {
        if(!player)return;
        foreach(var flow in player.GetComponentsInChildren<MobileSpiritFlowPaths>(true))flow.SetFocused(value);
    }
    void ExitFocus()
    {
        if(!focused)return;
        focused=false;
        foreach(var canvas in hiddenUi)if(canvas)canvas.enabled=true;
        hiddenUi.Clear();
        if(returnCanvas)returnCanvas.enabled=false;
    }
    void MovePlayer()
    {
        // Approved placement from the Unity Inspector.
        player.position=new Vector3(.78f,-1f,-4f);
        player.rotation=cam.transform.rotation;
        if(body)body.transform.localPosition=Vector3.up*(.8f+Mathf.Sin(Time.time*2)*.08f);
    }
    void BuildControls()
    {
        var home=GameObject.Find("Mobile Home UI");
        if(!home){Debug.LogError("Mobile Home UI is missing. Open the saved KhuTapDich scene.");return;}
        var safe=(RectTransform)home.transform.Find("Safe Area");
        var fitter=safe.GetComponent<MobileSafeArea>();if(fitter)fitter.Apply();
        var nativeAvatar=GameObject.Find("HUD Avatar");if(nativeAvatar)avatarImage=nativeAvatar.GetComponent<RawImage>();
        status=safe.Find("Mobile Status").GetComponent<Text>();
        menus=home.GetComponent<MobileGameMenus>();menus.Initialize(safe);
        var back=GameObject.Find("Focus Return");if(back){returnCanvas=back.GetComponent<Canvas>();var button=back.GetComponentInChildren<Button>(true);if(button){button.onClick.RemoveAllListeners();button.onClick.AddListener(ExitFocus);}returnCanvas.enabled=false;}
    }
    void OnDestroy(){if(xpFont){if(xpFont.material)Destroy(xpFont.material);foreach(var atlas in xpFont.atlasTextures)if(atlas)Destroy(atlas);}foreach(var asset in characterOwned)if(asset)Destroy(asset);foreach(var asset in owned)if(asset)Destroy(asset);}
}
