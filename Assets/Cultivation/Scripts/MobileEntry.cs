using Screen = UnityEngine.Device.Screen;
using System;

using System.Collections;

using System.Text;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.Networking;

using UnityEngine.EventSystems;

using UnityEngine.InputSystem.UI;



public class MobileEntry : MonoBehaviour

{

    const string Origin="https://tutienonline.peacee1.io.vn";
    const string AndroidStoreUrl="https://play.google.com/store/apps/details?id=vn.peacee1.vocuctiengioi";
    bool updateRequired;

    [Serializable] sealed class AndroidRelease { public int latestVersionCode; }

    public static string SessionCookie { get; private set; }
    const string SessionPreference="MobileEntry.Session";
    public static void ClearSession(){SessionCookie=null;Username=null;PlayerPrefs.DeleteKey(SessionPreference);PlayerPrefs.Save();}
    internal static void RestoreSession()
    {
        if(string.IsNullOrEmpty(SessionCookie))
        {
            var saved=PlayerPrefs.GetString(SessionPreference,"");
            if(System.Text.RegularExpressions.Regex.IsMatch(saved,@"^session=[A-Za-z0-9_-]{20,256}$"))SessionCookie=saved;
            else if(saved.Length>0){PlayerPrefs.DeleteKey(SessionPreference);PlayerPrefs.Save();}
        }
        Username=PlayerPrefs.GetString("MobileEntry.Username","");
    }
    static bool SaveSession(string header)
    {
        var match=System.Text.RegularExpressions.Regex.Match(header??"",@"(?:^|[,;]\s*)session=([A-Za-z0-9_-]{20,256})(?:;|$)");
        if(!match.Success)return false;
        SessionCookie="session="+match.Groups[1].Value;
        PlayerPrefs.SetString(SessionPreference,SessionCookie);PlayerPrefs.Save();return true;
    }

    public static string Username { get; private set; }

    public Camera PreviewCamera { get; private set; }

    Font font; RectTransform safe; GameObject form,loading,success;

    InputField username,password,confirm,invite; Text feedback,loadingText,summary;

    Image fill; Button submit; bool registering,busy; Rect lastSafe; Vector2 lastScreen;

    [Serializable] class Credentials { public string username,password,invite,deviceId; }
    [Serializable] class ExpeditionLoginState { public ExpeditionLoginEvent huntEvent; }
    [Serializable] class ExpeditionLoginEvent { public string phase; public bool spectator; }

    private static string DeviceId()
    {
        const string key = "MobileEntry.DeviceId";
        string id = PlayerPrefs.GetString(key, "");
        if (!Guid.TryParseExact(id, "N", out _))
        {
            id = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(key, id);
            PlayerPrefs.Save();
        }
        return id;
    }

    [Serializable] class Reply { public string username,error,name,sect,character; public int realm; }

    void Awake()=>MobileBackgroundMusic.EnsurePlaying();

    void Start(){bool bound;MobileUIPanelMotion.BeginSetup();try{bound=BindSavedScene();}finally{MobileUIPanelMotion.EndSetup();}if(!bound){Debug.LogError("MobileEntry requires the saved native scene UI.");return;}StartCoroutine(Boot());}

    bool BindSavedScene()

    {

        safe=GetComponentInChildren<Canvas>(true)?.transform.Find("Safe Area") as RectTransform;

        if(!safe)return false;

        font=GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold");

        PreviewCamera=GetComponentInChildren<Camera>(true);

        loading=safe.Find("Loading")?.gameObject;

        form=safe.Find("Login Form")?.gameObject;

        if(!loading||!form)return false;

        fill=loading.transform.Find("Loading-Fill").GetComponent<Image>();loadingText=loading.GetComponentInChildren<Text>(true);

        BindLoginForm();MobileUIPanelMotion.SetVisible(form,false);MobileUIPanelMotion.SetVisible(loading,true);ApplySafeArea();return true;

    }

    void BindLoginForm(){BindNativeForm(false);}
    void BindNativeForm(bool register)
    {
        string remembered=username?username.text:PlayerPrefs.GetString("MobileEntry.Username","");
        registering=register;
        foreach(string name in new[]{"Login Form","Register Form","Signed In"}){var old=safe.Find(name);if(old)MobileUIPanelMotion.SetVisible(old.gameObject,false);}
        form=safe.Find(register?"Register Form":"Login Form").gameObject;
        username=form.transform.Find("Tên đăng nhập").GetComponent<InputField>();username.text=remembered;
        password=form.transform.Find("Mật khẩu").GetComponent<InputField>();password.text="";
        confirm=register?form.transform.Find("Nhập lại mật khẩu").GetComponent<InputField>():null;if(confirm)confirm.text="";
        invite=register?form.transform.Find("Link liên kết nhân vật (nếu có)").GetComponent<InputField>():null;
        feedback=form.transform.Find("Feedback").GetComponent<Text>();feedback.text="";
        submit=form.transform.Find(register?"Button-Register":"Button-Login").GetComponent<Button>();submit.onClick.RemoveAllListeners();submit.onClick.AddListener(()=>StartCoroutine(Authenticate()));
        var switcher=form.transform.Find("Switcher").GetComponent<Button>();switcher.onClick.RemoveAllListeners();switcher.onClick.AddListener(()=>ShowForm(!register));
        MobileUIPanelMotion.SetVisible(form,true);
    }

    void Update(){if(safe&&(lastSafe!=Screen.safeArea||lastScreen!=new Vector2(Screen.width,Screen.height)))ApplySafeArea();}

    public void Build(){if(!BindSavedScene())Debug.LogError("Open the saved MobileEntry scene to edit its native UI.");}

    void ApplySafeArea(){lastSafe=Screen.safeArea;lastScreen=new Vector2(Screen.width,Screen.height);var fitter=safe.GetComponent<MobileSafeArea>();if(fitter)fitter.Apply();}

    IEnumerator Boot()

    {
        while (!PublishedRealms.Ready) yield return null;

        if (Application.platform == RuntimePlatform.Android)
        {
            yield return CheckAndroidVersion();
            if (updateRequired) yield break;
        }
        RestoreSession();
        var task=GameResources.LoadAsync<Texture2D>("Mobile/Entry/Panel-Login");

        while(!task.isDone){fill.fillAmount=task.progress*.7f;yield return null;}

        if(!string.IsNullOrEmpty(SessionCookie))
        {
            loadingText.text="Đang xác thực phiên đăng nhập…";
            using(var deviceRequest=Request("mobile/device",JsonUtility.ToJson(new Credentials{deviceId=DeviceId()})))
            {
                deviceRequest.timeout = 6;
                yield return deviceRequest.SendWebRequest();
                if(deviceRequest.result!=UnityWebRequest.Result.Success)
                {
                    bool sessionRejected = deviceRequest.responseCode == 401 || deviceRequest.responseCode == 409;
                    if(sessionRejected)ClearSession();
                    MobileUIPanelMotion.SetVisible(loading,false,true);
                    MobileUIPanelMotion.SetVisible(form,true);
                    feedback.text=sessionRejected
                        ? "Phiên trên thiết bị này đã kết thúc. Hãy đăng nhập lại."
                        : "Xác thực phiên chưa hoàn tất. Kiểm tra kết nối rồi thử lại.";
                    yield break;
                }
            }
            StartCoroutine(RecordMobileAppLogin());
            MobileUIPanelMotion.SetVisible(loading,false,true);
            yield return FetchProfile();
        }
        else
        {
            MobileUIPanelMotion.SetVisible(loading,false,true);
            MobileUIPanelMotion.SetVisible(form,true);
        }

    }

    IEnumerator CheckAndroidVersion()
    {
        int installed;
        try
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var manager = activity.Call<AndroidJavaObject>("getPackageManager");
            using var package = manager.Call<AndroidJavaObject>("getPackageInfo", activity.Call<string>("getPackageName"), 0);
            installed = package.Get<int>("versionCode");
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("Could not read Android version code: " + error.Message);
            yield break;
        }

        loadingText.text = "Đang kiểm tra phiên bản…";
        using var request = UnityWebRequest.Get(Origin + "/api/mobile/android-release");
        request.timeout = 6;
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success) yield break;

        AndroidRelease release;
        try { release = JsonUtility.FromJson<AndroidRelease>(request.downloadHandler.text); }
        catch (ArgumentException) { yield break; }
        if (release == null || release.latestVersionCode <= 0 || installed == release.latestVersionCode) yield break;

        updateRequired = true;
        MobileUIPanelMotion.SetVisible(loading, false, true);
        success = safe.Find("Signed In").gameObject;
        summary = success.transform.Find("Summary").GetComponent<Text>();
        summary.text = "Cần cập nhật game\n\nHãy tải bản mới nhất từ Google Play để tiếp tục.";
        var store = success.transform.Find("WebButton").GetComponent<Button>();
        store.onClick.RemoveAllListeners();
        store.onClick.AddListener(() => Application.OpenURL(AndroidStoreUrl));
        var label = store.GetComponentInChildren<Text>(true);
        if (label) label.text = "Cập nhật";
        success.transform.Find("SignOutButton").gameObject.SetActive(false);
        MobileUIPanelMotion.SetVisible(success, true);
    }

    IEnumerator RecordMobileAppLogin()
    {
        string platform=Application.platform==RuntimePlatform.Android?"android":Application.platform==RuntimePlatform.IPhonePlayer?"ios":null;
        if(platform==null)yield break;
        using(var request=Request("mobile/app-login","{\"platform\":\""+platform+"\"}"))
        {
            request.timeout = 6;
            request.SetRequestHeader("Cookie",SessionCookie);
            yield return request.SendWebRequest();
            if(request.result!=UnityWebRequest.Result.Success)Debug.LogWarning("Mobile download quest registration failed; retry on next login.");
        }
    }
    public void ShowForm(bool register){if(!busy&&!updateRequired)BindNativeForm(register);}

    IEnumerator Authenticate()

    {

        if(busy||updateRequired)yield break;

        string user=username.text.Trim().ToLowerInvariant(),pass=password.text;

        if(!System.Text.RegularExpressions.Regex.IsMatch(user,@"^[a-z0-9_.-]{3,32}$")||pass.Length<8){feedback.text="Tên đăng nhập 3–32 ký tự; mật khẩu từ 8 ký tự.";yield break;}

        if(registering&&confirm.text!=pass){feedback.text="Mật khẩu nhập lại chưa khớp.";yield break;}

        string token=registering?invite.text.Trim():"";

        if(token.Contains("invite=")){token=token.Substring(token.IndexOf("invite=",StringComparison.Ordinal)+7).Split('&')[0];}

        if(token.Length>0&&!System.Text.RegularExpressions.Regex.IsMatch(token,@"^[A-Za-z0-9_-]{43}$")){feedback.text="Link liên kết không hợp lệ.";yield break;}

        busy=true;submit.interactable=false;feedback.text="Đang kết nối…";
        try
        {

        var payload=new Credentials{username=user,password=pass,invite=token,deviceId=DeviceId()};

        using(var request=Request(registering?(token.Length>0?"claim":"register"):"login",JsonUtility.ToJson(payload)))

        {

            yield return request.SendWebRequest();

            Reply reply=null;try{reply=JsonUtility.FromJson<Reply>(request.downloadHandler.text);}catch{}

            password.text="";if(confirm)confirm.text="";

            if(request.result!=UnityWebRequest.Result.Success){feedback.text=reply!=null&&!string.IsNullOrEmpty(reply.error)?reply.error:"Không kết nối được. Kiểm tra mạng rồi thử lại.";busy=false;submit.interactable=true;yield break;}

            if(!SaveSession(request.GetResponseHeader("Set-Cookie"))){feedback.text="Server chưa cấp phiên đăng nhập. Hãy thử lại.";yield break;}

            Username=reply?.username??user;PlayerPrefs.SetString("MobileEntry.Username",Username);PlayerPrefs.Save();

        }

        StartCoroutine(RecordMobileAppLogin());
        yield return FetchProfile();
        }
        finally{busy=false;if(submit)submit.interactable=true;}

    }

    IEnumerator FetchProfile()

    {

        using(var req=Request("me",null))

        {

            yield return req.SendWebRequest();Reply reply=null;try{reply=JsonUtility.FromJson<Reply>(req.downloadHandler.text);}catch{}

            if(req.responseCode==401){ClearSession();MobileUIPanelMotion.SetVisible(form,true);feedback.text="Phiên đăng nhập hết hạn. Hãy đăng nhập lại.";yield break;}

            if(req.result!=UnityWebRequest.Result.Success&&req.responseCode!=404){MobileUIPanelMotion.SetVisible(form,true);feedback.text="Đã đăng nhập, nhưng chưa tải được nhân vật. Hãy thử lại.";yield break;}

            if(req.responseCode==200)

            {

                using(var characterRequest=Request("mobile/character",null))

                {

                    yield return characterRequest.SendWebRequest();

                    if(characterRequest.result!=UnityWebRequest.Result.Success){MobileUIPanelMotion.SetVisible(form,true);feedback.text="Chưa tải được nhân vật. Hãy thử lại.";yield break;}

                    MobileServantArea.Profile data=null;try{data=JsonUtility.FromJson<MobileServantArea.Profile>(characterRequest.downloadHandler.text);}catch(ArgumentException){}

                    if(data?.character==null||!data.character.IsValid()){MobileUIPanelMotion.SetVisible(form,true);feedback.text="Chưa có dữ liệu nhân vật.";yield break;}

                    MobileServantArea.CurrentProfile=data;
                    MobileUIPanelMotion.SetVisible(form,false);
                    MobileUIPanelMotion.SetVisible(loading,true);
                    loadingText.text="Đang chuẩn bị dữ liệu game…";
                    yield return MobileDownloadArt.Prepare((amount,message)=>{fill.fillAmount=amount;loadingText.text=message;});
                    if(!MobileDownloadArt.Ready){MobileUIPanelMotion.SetVisible(loading,false);MobileUIPanelMotion.SetVisible(form,true);feedback.text=MobileDownloadArt.Error;yield break;}


                    string courtyardPath="Assets/Scenes/Mobile/KhuTapDich.unity";
                    using(var eventRequest=Request("mobile/expedition/state",null))
                    {
                        eventRequest.timeout=4;
                        yield return eventRequest.SendWebRequest();
                        if(eventRequest.responseCode==401)
                        {
                            ClearSession();
                            MobileUIPanelMotion.SetVisible(loading,false);
                            MobileUIPanelMotion.SetVisible(form,true);
                            feedback.text="Phiên đăng nhập đã kết thúc. Hãy đăng nhập lại.";
                            yield break;
                        }
                        ExpeditionLoginState eventState=null;
                        if(eventRequest.result==UnityWebRequest.Result.Success)
                            try{eventState=JsonUtility.FromJson<ExpeditionLoginState>(eventRequest.downloadHandler.text);}
                            catch(ArgumentException){}
                        if(eventState?.huntEvent?.phase=="running"&&!eventState.huntEvent.spectator
                           &&Application.CanStreamedLevelBeLoaded(MobileExpeditionLoading.LoadingScene))
                        {
                            courtyardPath=MobileExpeditionLoading.LoadingScene;
                            MobileExpeditionLoading.EnableAutoOnEntry();
                        }
                    }
                    AsyncOperation sceneLoad=null;
                    loadingText.text=courtyardPath==MobileExpeditionLoading.LoadingScene?"Đang trở lại Yêu Thú Bạo Động…":"Đang vào sân tu luyện…";
                    if(Application.CanStreamedLevelBeLoaded(courtyardPath))
                    {
                        try{sceneLoad=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(courtyardPath);}
                        catch(Exception error){Debug.LogException(error);}
                    }
                    if(sceneLoad==null)
                    {
                        Debug.LogError("MobileEntry could not load "+courtyardPath+". Check the active Build Profile scene list.");
                        MobileUIPanelMotion.SetVisible(loading,false,true);
                        MobileUIPanelMotion.SetVisible(form,true);
                        feedback.text="Không mở được sân tu luyện. Kiểm tra cấu hình scene của bản build.";
                        yield break;
                    }
                    yield return sceneLoad;

                    yield break;

                }

            }

            MobileUIPanelMotion.SetVisible(form,false);success=safe.Find("Signed In").gameObject;MobileUIPanelMotion.SetVisible(success,true);
            summary=success.transform.Find("Summary").GetComponent<Text>();
            summary.text="Đăng nhập thành công\n\n"+Username+"\n\n"+(req.responseCode==404?"Tài khoản chưa liên kết nhân vật.\nDùng link liên kết riêng trên web để kết nối nhân vật.":reply?.name+"\n"+(reply?.sect=="huyetkhe"?"Huyết Khê Tông":reply?.sect=="dankhe"?"Đan Khê Tông":"Linh Khê Tông"));
            var web=success.transform.Find("WebButton").GetComponent<Button>();web.onClick.RemoveAllListeners();web.onClick.AddListener(()=>Application.OpenURL(Origin));
            var logout=success.transform.Find("SignOutButton").GetComponent<Button>();logout.onClick.RemoveAllListeners();logout.onClick.AddListener(()=>StartCoroutine(SignOut()));

        }

    }

    IEnumerator SignOut(){using(var req=Request("logout","{}")){yield return req.SendWebRequest();if(req.result!=UnityWebRequest.Result.Success){summary.text="Chưa đăng xuất được. Kiểm tra kết nối rồi thử lại.";yield break;}}ClearSession();MobileUIPanelMotion.SetVisible(success,false);ShowForm(false);}

    UnityWebRequest Request(string endpoint,string json)

    {

        var req=new UnityWebRequest(Origin+"/api/"+endpoint,json==null?"GET":"POST");req.downloadHandler=new DownloadHandlerBuffer();req.timeout=25;

        if(!string.IsNullOrEmpty(SessionCookie))req.SetRequestHeader("Cookie",SessionCookie);

        if (json != null)
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.SetRequestHeader("Content-Type", "application/json");
#if !UNITY_WEBGL || UNITY_EDITOR
            req.SetRequestHeader("Origin", Origin);
#endif
        }
        return req;

    }

}
