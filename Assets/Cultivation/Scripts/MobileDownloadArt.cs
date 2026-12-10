using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

// Download once at login. Keep the original imported sprites alive while synchronous
// presentation code uses them; the PAD provider must never be forced synchronously.
public static class MobileDownloadArt
{
    public const string Label = "mobile-login-art";
    public const string AndroidPackName = "MobileDownloadArt";
    static readonly Dictionary<string,Sprite> sprites = new Dictionary<string,Sprite>(StringComparer.Ordinal);
    static readonly List<AsyncOperationHandle<Sprite>> retained = new List<AsyncOperationHandle<Sprite>>();
    static bool preparing;
    const float TimeoutSeconds = 900f;
    public static string Error { get; private set; }
    public static bool Ready { get; private set; }

    // Enter Play Mode can preserve static fields after the loading coroutine is stopped.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetLoadingState()
    {
        preparing = false;
        Ready = false;
        Error = null;
        sprites.Clear();
        foreach (var handle in retained)
            if (handle.IsValid()) Addressables.Release(handle);
        retained.Clear();
    }

    static bool DownloadKey(string path,out string key)
    {
        key=null;if(string.IsNullOrEmpty(path))return false;
        string normalized=path.Replace('\\','/');
        const string wing="Mobile/Characters/Wings/",mount="Shared/Cultivation/Mounts/";
        if(normalized.StartsWith(wing,StringComparison.Ordinal))key=normalized.Substring(wing.Length);
        else if(normalized.StartsWith(mount,StringComparison.Ordinal))key=normalized.Substring(mount.Length);
        else if(normalized.IndexOf('/')<0)key=normalized;
        else return false;
        if(key.EndsWith(".png",StringComparison.OrdinalIgnoreCase))key=key.Substring(0,key.Length-4);
        return key.IndexOf('/')<0;
    }
    public static T Load<T>(string path) where T:UnityEngine.Object
    {
        if(DownloadKey(path,out var key)&&sprites.TryGetValue(key,out var sprite)&&sprite)
        {
            if(typeof(T)==typeof(Sprite))return sprite as T;
            if(typeof(T)==typeof(Texture2D))return sprite.texture as T;
        }
        if (path == "Mobile/UI/Portraits/WingBox") return Resources.Load<T>("Canh/Sprites/WingBox");
        const string ticketPrefix = "Mobile/UI/Portraits/Retainer";
        if (path != null && path.StartsWith(ticketPrefix, StringComparison.Ordinal) && path.EndsWith("Ticket", StringComparison.Ordinal))
            return Resources.Load<T>("MonKhach/Sprites/Tickets/Retainer" + path.Substring(ticketPrefix.Length));
        const string shardPortrait = "Mobile/UI/Portraits/Shard-";
        if (path != null && path.StartsWith(shardPortrait, StringComparison.Ordinal))
            return Resources.Load<T>("LinhThu/Sprites/Shards/Shard-" + path.Substring(shardPortrait.Length));
        return GameResources.Load<T>(path);
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    sealed class PackState
    {
        public bool active=true,done,confirmation;
        public float amount;
        public string message="Đang kết nối Google Play…",error;
        public void Updated(UnityEngine.Android.AndroidAssetPackInfo info)
        {
            if(!active)return;
            switch(info.status)
            {
                case UnityEngine.Android.AndroidAssetPackStatus.Completed: done=true;amount=1;break;
                case UnityEngine.Android.AndroidAssetPackStatus.Failed:
                case UnityEngine.Android.AndroidAssetPackStatus.Unknown:
                case UnityEngine.Android.AndroidAssetPackStatus.Canceled:
                    error="Chưa tải được dữ liệu từ Google Play ("+info.error+"). Hãy kiểm tra mạng và thử lại.";done=true;break;
                case UnityEngine.Android.AndroidAssetPackStatus.WaitingForWifi:
                case UnityEngine.Android.AndroidAssetPackStatus.RequiresUserConfirmation:
                    message="Đang chờ xác nhận tải dữ liệu từ Google Play…";
                    if(!confirmation)
                    {
                        confirmation=true;
                        UnityEngine.Android.AndroidAssetPacks.ShowConfirmationDialogAsync(result=>
                        {
                            if(!active)return;
                            if(!result.consentGiven){error="Bạn đã hủy tải dữ liệu. Hãy đăng nhập lại khi sẵn sàng.";done=true;}
                        });
                    }
                    break;
                default:
                    amount=info.size>0?Mathf.Clamp01((float)info.bytesDownloaded/info.size):0;
                    message=info.status==UnityEngine.Android.AndroidAssetPackStatus.Transferring?
                        "Đang cài dữ liệu… "+Mathf.RoundToInt(info.transferProgress*100)+"%":
                        "Đang tải cánh và tọa kỵ… "+Mathf.RoundToInt(amount*100)+"%";
                    break;
            }
        }
    }
    static IEnumerator DownloadAndroidPack(Action<float,string> progress)
    {
        var state=new PackState();
        try
        {
            if(!string.IsNullOrEmpty(UnityEngine.Android.AndroidAssetPacks.GetAssetPackPath(AndroidPackName)))yield break;
            try{UnityEngine.Android.AndroidAssetPacks.DownloadAssetPackAsync(new[]{AndroidPackName},state.Updated);}
            catch(Exception exception){state.error="Không kết nối được Google Play. Hãy cài game qua Google Play và thử lại.";state.done=true;Debug.LogException(exception);}
            float deadline=Time.realtimeSinceStartup+TimeoutSeconds;
            while(!state.done&&Time.realtimeSinceStartup<deadline)
            {progress?.Invoke(state.amount*.8f,state.message);yield return null;}
            if(!state.done)state.error="Tải dữ liệu quá lâu. Kiểm tra kết nối rồi đăng nhập lại để tiếp tục.";
            Error=state.error;
        }
        finally{state.active=false;}
    }
#endif

    public static IEnumerator Prepare(Action<float,string> progress)
    {
        if(Ready){progress?.Invoke(1,"Sẵn sàng");yield break;}
        if(preparing){while(preparing)yield return null;yield break;}
        preparing=true;Error=null;
        AsyncOperationHandle init=default,download=default,locations=default,inFlight=default;
        float deadline=Time.realtimeSinceStartup+TimeoutSeconds;
        try
        {
            progress?.Invoke(0,"Đang kiểm tra dữ liệu game…");
            init=Addressables.InitializeAsync(false);
            while(!init.IsDone&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!init.IsDone||init.Status!=AsyncOperationStatus.Succeeded){Error="Chưa khởi tạo được dữ liệu game. Hãy thử lại.";yield break;}
            Addressables.Release(init);init=default;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Fetch the Play pack explicitly so byte progress and consent are visible.
            var deliveryMode = GameResources.Load<TextAsset>("Mobile/Settings/AndroidDeliveryMode");
            if (deliveryMode && deliveryMode.text.Trim() == "aab")
                yield return DownloadAndroidPack(progress);
            if(Error!=null)yield break;
            deadline=Time.realtimeSinceStartup+TimeoutSeconds;
#endif
            download=Addressables.DownloadDependenciesAsync(Label,false);
            while(!download.IsDone&&Time.realtimeSinceStartup<deadline)
            {
                var status=download.GetDownloadStatus();float amount=status.TotalBytes>0?(float)status.DownloadedBytes/status.TotalBytes:download.PercentComplete;
                progress?.Invoke(Mathf.Clamp01(amount)*.8f,"Đang tải dữ liệu cánh và tọa kỵ… "+Mathf.RoundToInt(Mathf.Clamp01(amount)*100)+"%");yield return null;
            }
            if(!download.IsDone||download.Status!=AsyncOperationStatus.Succeeded){Error="Chưa tải được dữ liệu. Kiểm tra kết nối rồi đăng nhập lại.";yield break;}
            Addressables.Release(download);download=default;
            var query=Addressables.LoadResourceLocationsAsync(Label,typeof(Sprite));locations=query;
            while(!query.IsDone&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!query.IsDone||query.Status!=AsyncOperationStatus.Succeeded||query.Result.Count==0){Error="Gói dữ liệu chưa sẵn sàng. Hãy thử lại.";yield break;}
            int index=0,count=query.Result.Count;
            foreach(var location in query.Result)
            {
                string key=System.IO.Path.GetFileNameWithoutExtension(location.PrimaryKey);
                if(sprites.ContainsKey(key)){Error="Gói dữ liệu có ảnh trùng tên. Hãy cập nhật game.";yield break;}
                var handle=Addressables.LoadAssetAsync<Sprite>(location);inFlight=handle;
                while(!handle.IsDone&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!handle.IsDone||handle.Status!=AsyncOperationStatus.Succeeded||!handle.Result){Error="Chưa đọc được dữ liệu game. Hãy thử lại.";yield break;}
                sprites.Add(key,handle.Result);retained.Add(handle);inFlight=default;
                progress?.Invoke(.8f+.2f*(++index)/count,"Đang chuẩn bị dữ liệu… "+index+"/"+count);
            }
            Ready=true;progress?.Invoke(1,"Sẵn sàng");
        }
        finally
        {
            if(inFlight.IsValid())Addressables.Release(inFlight);
            if(locations.IsValid())Addressables.Release(locations);
            if(download.IsValid())Addressables.Release(download);
            if(init.IsValid())Addressables.Release(init);
            if(!Ready)
            {
                sprites.Clear();foreach(var handle in retained)if(handle.IsValid())Addressables.Release(handle);retained.Clear();
                if(Error==null)Error="Quá trình chuẩn bị dữ liệu bị gián đoạn. Hãy đăng nhập lại.";
            }
            preparing=false;
        }
    }
}
