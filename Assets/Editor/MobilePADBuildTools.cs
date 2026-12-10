using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class MobilePADOutputGuard : IPostprocessBuildWithReport
{
    public int callbackOrder => 10000;
    public void OnPostprocessBuild(BuildReport report)
    {
        if(report.summary.platform!=BuildTarget.Android||!File.Exists(report.summary.outputPath)||!report.summary.outputPath.EndsWith(".aab",StringComparison.OrdinalIgnoreCase))return;
        using(var zip=ZipFile.OpenRead(report.summary.outputPath))
        {
            var manifest=zip.GetEntry(MobileDownloadArt.AndroidPackName+"/manifest/AndroidManifest.xml");
            if(manifest==null)throw new BuildFailedException("AAB has no MobileDownloadArt pack. Do not upload this build; check PAD initialization and Split Application Binary.");
            using(var stream=manifest.Open())using(var copy=new MemoryStream())
            {
                stream.CopyTo(copy);
                if(!System.Text.Encoding.UTF8.GetString(copy.ToArray()).Contains("on-demand"))
                    throw new BuildFailedException("MobileDownloadArt must be delivered on-demand.");
            }
            long baseBytes=zip.Entries.Where(entry=>entry.FullName.StartsWith("base/",StringComparison.Ordinal)).Sum(entry=>entry.CompressedLength);
            Debug.Log("MOBILE_PAD_AAB_VERIFIED: MobileDownloadArt on-demand; base ZIP estimate "+(baseBytes/1000000d).ToString("F1")+" MB. Check actual device download size in Play Console.");
        }
    }
}

[InitializeOnLoad]
public static class MobilePADBuildTools
{
    const string RequestPath="Temp/MobilePADValidate.request";
    static MobilePADBuildTools(){EditorApplication.update+=ConsumeRequest;}
    static void ConsumeRequest()
    {
        if(!File.Exists(RequestPath)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)return;
        File.Delete(RequestPath);
        BuildContent();
    }
    [MenuItem("Tools/Mobile/Build and Validate Downloadable Art")]
    public static void BuildContent()
    {
        string report="Tools/BuildReports/PAD-Content-Validation.json";
        Directory.CreateDirectory(Path.GetDirectoryName(report));
        try
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)throw new InvalidOperationException("Switch to Android first.");
            MobileDownloadArtInstall.Configure();
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            if(!string.IsNullOrEmpty(result.Error))throw new BuildFailedException(result.Error);
            var configs=Directory.GetFiles("Assets/PlayAssetDeliveryBuild","CustomAssetPacksData.json",SearchOption.AllDirectories);
            if(configs.Length==0)throw new BuildFailedException("PAD metadata was not created.");
            bool found=configs.Any(path=>File.ReadAllText(path).Contains(MobileDownloadArt.AndroidPackName));
            if(!found)throw new BuildFailedException("Generated PAD metadata is missing MobileDownloadArt.");
            File.WriteAllText(report,"{\"ok\":true,\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"pack\":\"MobileDownloadArt\",\"delivery\":\"on-demand\"}");
            Debug.Log("MOBILE_PAD_CONTENT_VALIDATED: "+report);
        }
        catch(Exception exception)
        {
            File.WriteAllText(report,"{\"ok\":false,\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"error\":\""+exception.Message.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\r","\\r")+"\"}");
            Debug.LogException(exception);
        }
    }
}
