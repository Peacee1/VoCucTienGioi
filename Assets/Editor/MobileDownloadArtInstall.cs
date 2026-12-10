using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Android;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.AddressableAssets.Android;

// One-time project setup; repeated script reloads do not rewrite scene or import assets.
[InitializeOnLoad]
public static class MobileDownloadArtInstall
{
    public const string GroupName = "Mobile Download Art";
    const string SetupVersion = "VoCuc.PAD.Setup.v3";
    static MobileDownloadArtInstall() { EditorApplication.delayCall += ApplyOnce; }
    static void ApplyOnce()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += ApplyOnce; return; }
        if (SessionState.GetBool(SetupVersion, false)) return;
        Configure();
        SessionState.SetBool(SetupVersion, true);
    }

    [MenuItem("Tools/Mobile/Configure Downloadable Art")]
    public static void Configure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before configuring downloadable art.");
        var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        var group = settings.FindGroup(GroupName) ?? settings.CreateGroup(GroupName, false, false, true, null,
            typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema), typeof(PlayAssetDeliverySchema));
        var bundled = group.GetSchema<BundledAssetGroupSchema>() ?? group.AddSchema<BundledAssetGroupSchema>();
        bundled.IncludeInBuild = true;
        bundled.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
        var pad = group.GetSchema<PlayAssetDeliverySchema>() ?? group.AddSchema<PlayAssetDeliverySchema>();
        pad.IncludeInCustomAssetPack = false;
        pad.AssetPackDeliveryType = DeliveryType.OnDemand;
        foreach (var pair in new[] {
            new[] { "Assets/Resources/Mobile/Characters/Wings", "Assets/MobileDownloadContent/Wings" },
            new[] { "Assets/Resources/Shared/Cultivation/Mounts", "Assets/MobileDownloadContent/Mounts" } })
        {
            if (AssetDatabase.IsValidFolder(pair[0]) && !AssetDatabase.IsValidFolder(pair[1]))
            {
                Directory.CreateDirectory("Assets/MobileDownloadContent");
                AssetDatabase.Refresh();
                var error = AssetDatabase.MoveAsset(pair[0], pair[1]);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            if (!AssetDatabase.IsValidFolder(pair[1])) throw new InvalidOperationException("Missing art folder: " + pair[1]);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { pair[1] }))
            {
                var entry = settings.CreateOrMoveEntry(guid, group);
                entry.address = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                entry.SetLabel(MobileDownloadArt.Label, true, true);
            }
        }
        if (!settings.InitializationObjects.Any(item => item is PlayAssetDeliveryInitializationSettings))
        {
            const string path = "Assets/AddressableAssetsData/PlayAssetDeliveryInitializationSettings.asset";
            var init = AssetDatabase.LoadAssetAtPath<PlayAssetDeliveryInitializationSettings>(path);
            if (!init) { init = ScriptableObject.CreateInstance<PlayAssetDeliveryInitializationSettings>(); AssetDatabase.CreateAsset(init, path); }
            settings.AddInitializationObject(init);
        }
        int builderIndex = settings.DataBuilders.FindIndex(item => item is BuildScriptPlayAssetDelivery);
        if (builderIndex < 0)
        {
            var builder = ScriptableObject.CreateInstance<BuildScriptPlayAssetDelivery>();
            AssetDatabase.CreateAsset(builder, "Assets/AddressableAssetsData/BuildScriptPlayAssetDelivery.asset");
            settings.AddDataBuilder(builder);
            builderIndex = settings.DataBuilders.Count - 1;
        }
        settings.ActivePlayerDataBuilderIndex = builderIndex;
        settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
        // PAD needs split binary even for custom OnDemand packs. Without it all bundles fall into base.
        PlayerSettings.Android.splitApplicationBinary = true;

        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(group);
        AssetDatabase.SaveAssets();
        Debug.Log("MOBILE_DOWNLOAD_ART_CONFIGURED_V3: PAD initialized; split binary enabled; art OnDemand; content builds with player.");
    }
}

public sealed class MobileDownloadArtBuildGuard : IPreprocessBuildWithReport
{
    public int callbackOrder => -10000;
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android || !EditorUserBuildSettings.buildAppBundle) return;
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (!EditorUserBuildSettings.buildAppBundle || !PlayerSettings.Android.splitApplicationBinary ||
            !settings || !settings.InitializationObjects.Any(item => item is PlayAssetDeliveryInitializationSettings) ||
            !(settings.ActivePlayerDataBuilder is BuildScriptPlayAssetDelivery))
            throw new BuildFailedException("Play Asset Delivery is incomplete. Run Tools > Mobile > Configure Downloadable Art before building AAB.");
        var group = settings.FindGroup(MobileDownloadArtInstall.GroupName);
        if (!group || group.GetSchema<PlayAssetDeliverySchema>()?.AssetPackDeliveryType != DeliveryType.OnDemand)
            throw new BuildFailedException("Mobile Download Art must use OnDemand delivery.");
        if (settings.BuildAddressablesWithPlayerBuild != AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer)
            throw new BuildFailedException("Build Addressables content on Player Build must be enabled.");
        var moved = group.entries.Select(entry => entry.AssetPath).ToHashSet();
        foreach (var scene in EditorBuildSettings.scenes.Where(scene => scene.enabled))
        {
            var duplicates = AssetDatabase.GetDependencies(scene.path, true).Where(moved.Contains).ToArray();
            if (duplicates.Length > 0) throw new BuildFailedException("Downloadable art is still referenced by scene " + scene.path + ": " + string.Join(", ", duplicates));
        }
    }
}

// Runs before Addressables prepares content, so APKs use embedded bundles and AABs use PAD.
public sealed class MobileAndroidPackaging : BuildPlayerProcessor
{
    public override int callbackOrder => -20000;
    public override void PrepareForBuild(BuildPlayerContext context)
    {
        if (context.BuildPlayerOptions.target != BuildTarget.Android) return;
        bool aab = EditorUserBuildSettings.buildAppBundle;
        PlayerSettings.Android.splitApplicationBinary = aab;
        const string folder = "Assets/Resources/Mobile/Settings";
        System.IO.Directory.CreateDirectory(folder);
        string path = folder + "/AndroidDeliveryMode.txt";
        string mode = aab ? "aab" : "apk";
        if (!System.IO.File.Exists(path) || System.IO.File.ReadAllText(path) != mode)
        {
            System.IO.File.WriteAllText(path, mode);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
