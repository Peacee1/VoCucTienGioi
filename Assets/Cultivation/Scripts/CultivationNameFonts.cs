using System.Collections.Generic;
using TMPro;
using UnityEngine;

public static class CultivationNameFonts
{
    private static List<TMP_FontAsset> fallbackFonts;

    public static void Apply(TMP_FontAsset target)
    {
        Initialize();
        if(target==null)return;
        if(target.fallbackFontAssetTable==null)target.fallbackFontAssetTable=new List<TMP_FontAsset>();
        foreach(var font in fallbackFonts)
            if(target!=font&&!target.fallbackFontAssetTable.Contains(font))
                target.fallbackFontAssetTable.Add(font);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if(fallbackFonts!=null)return;
        fallbackFonts=new List<TMP_FontAsset>();
        foreach(string file in new[]{"NotoSansTaiViet-Regular","NotoSansNewTaiLue","seguihis","seguisym","seguiemj"})
        {
            Font source=GameResources.Load<Font>("Shared/Cultivation/Fonts/"+file);
            if(source==null)continue;
            TMP_FontAsset asset=TMP_FontAsset.CreateFontAsset(source,90,9,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024,
                AtlasPopulationMode.Dynamic,true);
            if(asset!=null)fallbackFonts.Add(asset);
        }
        if(TMP_Settings.fallbackFontAssets!=null)
            foreach(var font in fallbackFonts)
                if(!TMP_Settings.fallbackFontAssets.Contains(font))
                    TMP_Settings.fallbackFontAssets.Add(font);
    }
}
