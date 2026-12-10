using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
public static class MobilePlayerSettingsSetup
{
    const string SetupKey="VoCuc.PlayerSettings.20261124.v2";
    public const string IconPath="Assets/Resources/GiaoDien/Sprites/AppIcon/AppIcon.png";
    static MobilePlayerSettingsSetup(){EditorApplication.delayCall+=ApplyOnce;}
    static void ApplyOnce()
    {
        if(Application.isBatchMode||EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=ApplyOnce;return;}
        if(SessionState.GetBool(SetupKey,false))return;
        Apply();SessionState.SetBool(SetupKey,true);
    }
    [MenuItem("Tools/Mobile/Configure Player Settings and Icons")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before changing Player Settings.");
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if(!icon)throw new BuildFailedException("Missing mobile icon: "+IconPath);
        PlayerSettings.productName="Vô Cực Tiên Giới";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait=true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=false;
        PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"vn.peacee1.vocuctiengioi");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,"vn.peacee1.vocuctiengioi");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.forceInternetPermission=true;
        PlayerSettings.Android.forceSDCardPermission=false;
        EditorUserBuildSettings.androidCreateSymbols=AndroidCreateSymbols.Public;
        PlayerSettings.iOS.sdkVersion=iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.targetOSVersionString="15.0";
        PlayerSettings.iOS.targetDevice=iOSTargetDevice.iPhoneAndiPad;
        if(!int.TryParse(PlayerSettings.iOS.buildNumber,out var number)||number<1)PlayerSettings.iOS.buildNumber="2";
        if(string.IsNullOrEmpty(PlayerSettings.bundleVersion))PlayerSettings.bundleVersion="1.0";
        ApplyIcons(icon);
        AssetDatabase.SaveAssets();
        Debug.Log("MOBILE_PLAYER_SETTINGS_SAVED: Android/iOS icons, portrait, identifiers, ARM64/IL2CPP, network and iOS15 configured.");
    }
    public static void ApplyIcons(Texture2D icon)
    {
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
        foreach(var target in new[]{NamedBuildTarget.Android,NamedBuildTarget.iOS})
        {
            foreach(var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var slots=PlayerSettings.GetPlatformIcons(target,kind);
                foreach(var slot in slots)
                {
                    int layers=Math.Max(1,slot.minLayerCount);
                    slot.SetTextures(Enumerable.Repeat(icon,layers).ToArray());
                }
                PlayerSettings.SetPlatformIcons(target,kind,slots);
            }
        }
    }
}
