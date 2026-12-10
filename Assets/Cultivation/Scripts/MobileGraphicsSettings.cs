using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Applies authored presets, without changing shared material or pipeline asset contents.
public static class MobileGraphicsSettings
{
    public const string PreferenceKey="Mobile.Quality";
    const string ConfigPath="Mobile/Settings/MobileGraphicsConfig";
    static MobileGraphicsConfig config;
    public static event Action<MobileGraphicsConfig.Preset> Changed;
    public static int Selected=>Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey,1),0,2);
    public static MobileGraphicsConfig.Preset Current
    {
        get
        {
            if(!config)config=GameResources.Load<MobileGraphicsConfig>(ConfigPath);
            if(config&&config.Get(Selected)!=null)return config.Get(Selected);
            // A missing config must not break login or disable all effects.
            return Selected switch
            {
                0 => new MobileGraphicsConfig.Preset{qualityLevel="Mobile Low",targetFrameRate=30,spiritStreams=4,ambientDetail=0,expeditionSkills=4,damageLabels=8,coinPickups=3,impactSparks=4,pickupCoins=2},
                1 => new MobileGraphicsConfig.Preset{qualityLevel="Mobile Medium",spiritStreams=6,ambientDetail=1,expeditionSkills=6,damageLabels=12,coinPickups=5,impactSparks=8,pickupCoins=4},
                _ => new MobileGraphicsConfig.Preset{qualityLevel="Mobile High"}
            };
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        config=null;Changed=null;
        Shader.SetGlobalInt("_MobileGraphicsConfigured",0);
        SceneManager.sceneLoaded-=SceneLoaded;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded-=SceneLoaded;
        SceneManager.sceneLoaded+=SceneLoaded;
    }
    static void SceneLoaded(Scene scene,LoadSceneMode mode)
    {
        if(scene.path.StartsWith("Assets/Scenes/Mobile/",StringComparison.Ordinal))ApplySaved();
    }
    public static void Select(int level)
    {
        PlayerPrefs.SetInt(PreferenceKey,Mathf.Clamp(level,0,2));PlayerPrefs.Save();
        ApplySaved();
    }
    public static void ApplySaved()
    {
        var preset=Current;
        int index=Array.IndexOf(QualitySettings.names,preset.qualityLevel);
        if(index>=0&&QualitySettings.GetQualityLevel()!=index)QualitySettings.SetQualityLevel(index,true);
        if(preset.pipeline&&QualitySettings.renderPipeline!=preset.pipeline)QualitySettings.renderPipeline=preset.pipeline;
        QualitySettings.vSyncCount=0;
        var scene=SceneManager.GetActiveScene();
        bool expedition=scene.name=="LichLuyen" || MobileExpeditionMapPicker.MapQuery(scene).Length>0;
        int frameRate=Mathf.Clamp(preset.targetFrameRate,15,120);
        // On mobile, -1 asks Unity for 30 FPS. High uses the display refresh rate.
        if (Selected == 2)
            Application.targetFrameRate = Application.isMobilePlatform
                ? Mathf.Max(30, Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value))
                : -1;
        else
            Application.targetFrameRate = expedition ? Mathf.Min(frameRate,30) : frameRate;
        Shader.SetGlobalInt("_MobileGraphicsQuality",Mathf.Clamp(preset.ambientDetail,0,2));
        Shader.SetGlobalInt("_MobileGraphicsConfigured",1);
        Changed?.Invoke(preset);
    }
}
