using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Fail before exporting an IPA with broken sprite crops or uncompressed new UI.
public sealed class MobileBuildValidation : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder => 900;
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.iOS && report.summary.platform != BuildTarget.Android) return;
        var errors = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) continue;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width < 1 || height < 1) { errors.Add(path + ": invalid source dimensions"); continue; }
            if (report.summary.platform == BuildTarget.iOS)
            {
                var settings = importer.GetPlatformTextureSettings("iPhone");
                if (!settings.overridden || settings.format != TextureImporterFormat.ASTC_4x4)
                    errors.Add(path + ": missing explicit iOS ASTC 4x4 settings");
            }
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Multiple) continue;
#pragma warning disable 0618
            foreach (var sprite in importer.spritesheet)
#pragma warning restore 0618
                if (sprite.rect.x < 0 || sprite.rect.y < 0 || sprite.rect.width <= 0 || sprite.rect.height <= 0 ||
                    sprite.rect.xMax > width || sprite.rect.yMax > height)
                    errors.Add(path + ": sprite rectangle outside source: " + sprite.name);
        }
        if (errors.Count > 0)
            throw new BuildFailedException("Mobile asset validation failed:\n" + string.Join("\n", errors));
    }

    [Serializable] public sealed class AssetRow { public string path; public ulong bytes; }
    [Serializable] public sealed class BuildSizeReport
    {
        public string utc, platform, result;
        public ulong totalBytes;
        public AssetRow[] largestPackedAssets;
    }
    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.iOS && report.summary.platform != BuildTarget.Android) return;
        var sizes = new Dictionary<string, ulong>();
        foreach (var packed in report.packedAssets)
            foreach (var asset in packed.contents)
            {
                if (string.IsNullOrEmpty(asset.sourceAssetPath)) continue;
                sizes.TryGetValue(asset.sourceAssetPath, out ulong previous);
                sizes[asset.sourceAssetPath] = previous + asset.packedSize;
            }
        var output = new BuildSizeReport
        {
            utc = DateTime.UtcNow.ToString("O"), platform = report.summary.platform.ToString(),
            result = report.summary.result.ToString(), totalBytes = report.summary.totalSize,
            largestPackedAssets = sizes.OrderByDescending(pair => pair.Value).Take(100)
                .Select(pair => new AssetRow { path = pair.Key, bytes = pair.Value }).ToArray()
        };
        Directory.CreateDirectory("Tools/BuildReports");
        string path = "Tools/BuildReports/Mobile-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".json";
        File.WriteAllText(path, JsonUtility.ToJson(output, true));
        Debug.Log("Mobile build size report: " + path);
    }
}
