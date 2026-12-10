using UnityEditor;
// Kept as a menu action for old workflows; no import work runs on every script reload.
public static class AndroidTextureCompressionRefresh
{
    [MenuItem("Tools/Mobile/Apply Downloadable Art Android Compression")]
    static void Apply()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/MobileDownloadContent" }))
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (!importer) continue;
            var settings = importer.GetPlatformTextureSettings("Android");
            if (settings.overridden && settings.format == TextureImporterFormat.ASTC_4x4 && settings.maxTextureSize == 2048) continue;
            settings.overridden = true; settings.format = TextureImporterFormat.ASTC_4x4; settings.maxTextureSize = 2048; settings.compressionQuality = 100;
            importer.SetPlatformTextureSettings(settings); importer.SaveAndReimport();
        }
    }
}
