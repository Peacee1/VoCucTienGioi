using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Configure this method as the Unity Build Automation iOS Pre-Export Method.
public static class MobileIOSCloudBuild
{
    public static void PreExport()
    {
        string bundle = Environment.GetEnvironmentVariable("TUTIEN_IOS_BUNDLE_ID");
        string team = Environment.GetEnvironmentVariable("TUTIEN_APPLE_TEAM_ID");
        string number = Environment.GetEnvironmentVariable("TUTIEN_IOS_BUILD_NUMBER");
        if (string.IsNullOrWhiteSpace(bundle) || bundle.Split('.').Length < 2)
            throw new BuildFailedException("Set TUTIEN_IOS_BUNDLE_ID to the App Store Connect Bundle ID.");
        if (string.IsNullOrWhiteSpace(team))
            throw new BuildFailedException("Set TUTIEN_APPLE_TEAM_ID to the Apple Developer Team ID.");
        if (!int.TryParse(number, out int build) || build < 1)
            throw new BuildFailedException("Set TUTIEN_IOS_BUILD_NUMBER to a new positive build number for each upload.");
        string[] scenes = { "Assets/Scenes/Mobile/MobileEntry.unity", "Assets/Scenes/Mobile/KhuTapDich.unity", "Assets/Scenes/Mobile/LichLuyenLoading.unity", "Assets/Scenes/Mobile/LichLuyen.unity", "Assets/Scenes/Mobile/LacTranSonMach.unity", "Assets/Scenes/Mobile/HuyenTinhKhoangMach.unity", "Assets/Scenes/Mobile/TramChauLongCung.unity", MobileFishingPond.ScenePath, MobileHerbGarden.ScenePath };
        foreach (string scene in scenes)
            if (!System.IO.File.Exists(scene)) throw new BuildFailedException("Missing mobile scene: " + scene);
        EditorBuildSettings.scenes = scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
        ConfigureTextureOverrides();
#if UNITY_CLOUD_BUILD
        // Remove automatic Resources/StreamingAssets inclusion on the cloud copy only.
        // Original local livestream/web files are never moved by this helper.
        const string excludedRoot = "Assets/ExcludedFromMobileBuild";
        if (!AssetDatabase.IsValidFolder(excludedRoot)) AssetDatabase.CreateFolder("Assets", "ExcludedFromMobileBuild");
        string[] exclude = { "Assets/Resources/LiveStream", "Assets/Resources/Web", "Assets/StreamingAssets/Cultivation" };
        for (int i = 0; i < exclude.Length; i++)
        {
            if (!AssetDatabase.IsValidFolder(exclude[i])) continue;
            string error = AssetDatabase.MoveAsset(exclude[i], excludedRoot + "/Excluded-" + i);
            if (!string.IsNullOrEmpty(error)) throw new BuildFailedException(error);
        }
#endif
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, bundle.Trim());
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.iOS.appleDeveloperTeamID = team.Trim();
        int.TryParse(PlayerSettings.iOS.buildNumber, out int sourceBuild);
        PlayerSettings.iOS.buildNumber = Math.Max(build, sourceBuild).ToString(System.Globalization.CultureInfo.InvariantCulture);
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.productName = "Vô Cực Tiên Giới";
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(MobilePlayerSettingsSetup.IconPath);
        if (!icon) throw new BuildFailedException("Missing app icon.");
        MobilePlayerSettingsSetup.ApplyIcons(icon);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        Debug.Log($"Mobile iOS export configured for {scenes.Length} scenes, build {PlayerSettings.iOS.buildNumber}.");
    }

    // Normalize legacy hand-authored importer metadata through Unity before validation.
    // A clean macOS import can discard the platform block in these older meta files.
    public static void ConfigureTextureOverrides()
    {
        string[] paths = {
            "Assets/Resources/DongPhu/Sprites/GrassTuft.png",
            "Assets/Resources/DangNhap/Sprites/Servant/SectStonePath.png",
            "Assets/Resources/GiaoDien/Sprites/Taskbar/Taskbar-Background.png",
            "Assets/Resources/LichLuyen/Sprites/UI/FX/Skills/ThaoMocGiaiBinh/SauDayLeoQuat-Selected.png"
        };
        foreach (string path in paths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new BuildFailedException("Missing iOS texture importer: " + path);
            var settings = importer.GetPlatformTextureSettings("iPhone");
            if (settings.overridden && settings.format == TextureImporterFormat.ASTC_4x4) continue;
            settings.name = "iPhone";
            settings.overridden = true;
            settings.format = TextureImporterFormat.ASTC_4x4;
            settings.maxTextureSize = 2048;
            settings.compressionQuality = 100;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
            var saved = ((TextureImporter)AssetImporter.GetAtPath(path)).GetPlatformTextureSettings("iPhone");
            if (!saved.overridden || saved.format != TextureImporterFormat.ASTC_4x4)
                throw new BuildFailedException("Unable to configure iOS texture compression: " + path);
            Debug.Log("Configured iOS ASTC 4x4: " + path);
        }
    }
}
